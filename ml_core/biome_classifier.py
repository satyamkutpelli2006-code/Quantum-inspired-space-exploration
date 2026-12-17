"""
Supervised Planet Biome Classifier
Deep Neural Network and Random Forest models predicting planetary biomes from partial noisy sensor readings.
"""

import os
import sys
from pathlib import Path

project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import torch
import torch.nn as nn
import torch.optim as optim
import numpy as np
from sklearn.ensemble import RandomForestClassifier
from sklearn.metrics import accuracy_score, classification_report, confusion_matrix, log_loss
from typing import Tuple, Dict, Any, List

try:
    from ml_core.simulator import SENSOR_MEANS, BIOME_NAMES, SENSOR_NAMES
except ImportError:
    from simulator import SENSOR_MEANS, BIOME_NAMES, SENSOR_NAMES



class BiomeClassifierNet(nn.Module):
    """Deep Multi-Layer Perceptron with Batch Normalization and Dropout for Biome Classification."""
    def __init__(self, input_dim: int = 8, hidden_dim: int = 64, num_classes: int = 4):
        super(BiomeClassifierNet, self).__init__()
        # Input features: 4 sensor readings + 4 binary masks indicating whether sensor is observed
        self.net = nn.Sequential(
            nn.Linear(input_dim, hidden_dim),
            nn.BatchNorm1d(hidden_dim),
            nn.ReLU(),
            nn.Dropout(0.2),
            nn.Linear(hidden_dim, hidden_dim // 2),
            nn.BatchNorm1d(hidden_dim // 2),
            nn.ReLU(),
            nn.Linear(hidden_dim // 2, num_classes)
        )

    def forward(self, x: torch.Tensor) -> torch.Tensor:
        return self.net(x)

    def predict_proba(self, x: torch.Tensor) -> np.ndarray:
        self.eval()
        with torch.no_grad():
            logits = self.forward(x)
            probs = torch.softmax(logits, dim=-1)
            return probs.cpu().numpy()


def generate_synthetic_dataset(
    n_samples: int = 6000,
    noise_sigma: float = 0.14,
    min_scans: int = 1,
    max_scans: int = 4,
    seed: int = 42
) -> Tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    """
    Generates synthetic planet sensor dataset with partial readings and noise.
    Returns: (X_train, y_train, X_test, y_test)
    X shape: [N, 8] (4 readings + 4 observed masks)
    y shape: [N] (ground truth biome 0..3)
    """
    rng = np.random.RandomState(seed)
    num_biomes = len(BIOME_NAMES)
    num_sensors = len(SENSOR_NAMES)

    X = np.zeros((n_samples, 8), dtype=np.float32)
    y = rng.randint(0, num_biomes, size=n_samples)

    for i in range(n_samples):
        biome = y[i]
        # Choose random number of scans performed
        k = rng.randint(min_scans, max_scans + 1)
        active_sensors = rng.choice(num_sensors, size=k, replace=False)

        readings = np.full(num_sensors, -1.0, dtype=np.float32)
        masks = np.zeros(num_sensors, dtype=np.float32)

        for s in active_sensors:
            mean = SENSOR_MEANS[biome, s]
            noise = rng.normal(0.0, noise_sigma)
            val = np.clip(mean + noise, 0.0, 1.0)
            readings[s] = val
            masks[s] = 1.0

        X[i, :4] = readings
        X[i, 4:] = masks

    split = int(0.8 * n_samples)
    return X[:split], y[:split], X[split:], y[split:]


def train_biome_classifier(
    n_samples: int = 8000,
    epochs: int = 40,
    batch_size: int = 64,
    lr: float = 0.003,
    save_path: str = "saved_models/biome_classifier.pt"
) -> Dict[str, Any]:
    if not os.path.isabs(save_path):
        save_path = os.path.join(project_root, save_path)
    os.makedirs(os.path.dirname(save_path), exist_ok=True)
    X_train, y_train, X_test, y_test = generate_synthetic_dataset(n_samples=n_samples, noise_sigma=0.14)

    # PyTorch Tensors
    X_tr_t = torch.tensor(X_train, dtype=torch.float32)
    y_tr_t = torch.tensor(y_train, dtype=torch.long)
    X_te_t = torch.tensor(X_test, dtype=torch.float32)
    y_te_t = torch.tensor(y_test, dtype=torch.long)

    train_dataset = torch.utils.data.TensorDataset(X_tr_t, y_tr_t)
    train_loader = torch.utils.data.DataLoader(train_dataset, batch_size=batch_size, shuffle=True)

    model = BiomeClassifierNet(input_dim=8, hidden_dim=64, num_classes=4)
    criterion = nn.CrossEntropyLoss()
    optimizer = optim.AdamW(model.parameters(), lr=lr, weight_decay=1e-4)
    scheduler = optim.lr_scheduler.StepLR(optimizer, step_size=15, gamma=0.5)

    history = {"train_loss": [], "test_acc": []}

    for epoch in range(epochs):
        model.train()
        epoch_loss = 0.0
        for batch_x, batch_y in train_loader:
            optimizer.zero_grad()
            outputs = model(batch_x)
            loss = criterion(outputs, batch_y)
            loss.backward()
            optimizer.step()
            epoch_loss += loss.item() * batch_x.size(0)

        scheduler.step()
        epoch_loss /= len(train_dataset)

        # Evaluate on test set
        model.eval()
        with torch.no_grad():
            test_logits = model(X_te_t)
            preds = torch.argmax(test_logits, dim=-1).cpu().numpy()
            acc = accuracy_score(y_test, preds)

        history["train_loss"].append(epoch_loss)
        history["test_acc"].append(acc)

    # Save PyTorch weights
    torch.save(model.state_dict(), save_path)

    # Final evaluation
    model.eval()
    with torch.no_grad():
        test_logits = model(X_te_t)
        test_probs = torch.softmax(test_logits, dim=-1).cpu().numpy()
        test_preds = np.argmax(test_probs, axis=1)

    nn_acc = accuracy_score(y_test, test_preds)
    nn_loss = log_loss(y_test, test_probs)
    conf_matrix = confusion_matrix(y_test, test_preds)
    report = classification_report(y_test, test_preds, target_names=BIOME_NAMES, output_dict=True)

    # Random Forest Benchmark
    rf = RandomForestClassifier(n_estimators=100, random_state=42)
    rf.fit(X_train, y_train)
    rf_preds = rf.predict(X_test)
    rf_acc = accuracy_score(y_test, rf_preds)

    # Evaluate accuracy by number of scans available (1..4)
    scans_available_acc = {}
    for num_scans in range(1, 5):
        mask_idx = np.where(np.sum(X_test[:, 4:], axis=1) == num_scans)[0]
        if len(mask_idx) > 0:
            sub_preds = test_preds[mask_idx]
            sub_y = y_test[mask_idx]
            scans_available_acc[f"{num_scans}_scans"] = float(accuracy_score(sub_y, sub_preds))

    return {
        "model": model,
        "rf_model": rf,
        "history": history,
        "nn_accuracy": float(nn_acc),
        "nn_log_loss": float(nn_loss),
        "rf_accuracy": float(rf_acc),
        "confusion_matrix": conf_matrix.tolist(),
        "classification_report": report,
        "scans_available_acc": scans_available_acc
    }


if __name__ == "__main__":
    print("=" * 60)
    print("Training Supervised Planet Biome Classifier...")
    print("=" * 60)
    results = train_biome_classifier(n_samples=5000, epochs=25)
    print(f"Deep NN Classifier Accuracy: {results['nn_accuracy'] * 100:.2f}%")
    print(f"Random Forest Accuracy: {results['rf_accuracy'] * 100:.2f}%")
    print("Classifier trained and evaluated successfully!")


"""
Unsupervised Anomaly Detection for Quantum Rifts & Exotic Planets
Deep Autoencoder and Isolation Forest models detecting non-standard planetary physics.
"""

import os
import sys
from pathlib import Path

# Add project root and ml_core to sys.path for direct script execution
project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import torch
import torch.nn as nn
import torch.optim as optim
import numpy as np
from sklearn.ensemble import IsolationForest
from sklearn.metrics import roc_auc_score, precision_recall_curve, roc_curve, classification_report
from typing import Tuple, Dict, Any

try:
    from ml_core.simulator import SENSOR_MEANS, ANOMALY_SENSOR_MEANS
except ImportError:
    from simulator import SENSOR_MEANS, ANOMALY_SENSOR_MEANS



class PlanetAutoencoder(nn.Module):
    """Deep Autoencoder for reconstructing normal planetary sensor signatures."""
    def __init__(self, input_dim: int = 4, latent_dim: int = 2):
        super(PlanetAutoencoder, self).__init__()
        self.encoder = nn.Sequential(
            nn.Linear(input_dim, 8),
            nn.ReLU(),
            nn.Linear(8, latent_dim)
        )
        self.decoder = nn.Sequential(
            nn.Linear(latent_dim, 8),
            nn.ReLU(),
            nn.Linear(8, input_dim),
            nn.Sigmoid()
        )

    def forward(self, x: torch.Tensor) -> Tuple[torch.Tensor, torch.Tensor]:
        latent = self.encoder(x)
        reconstructed = self.decoder(latent)
        return reconstructed, latent

    def reconstruction_error(self, x: torch.Tensor) -> np.ndarray:
        self.eval()
        with torch.no_grad():
            reconstructed, _ = self.forward(x)
            mse = torch.mean((x - reconstructed) ** 2, dim=-1)
            return mse.cpu().numpy()


def generate_anomaly_dataset(
    n_normal: int = 3000,
    n_anomalies: int = 300,
    noise_sigma: float = 0.14,
    seed: int = 42
) -> Tuple[np.ndarray, np.ndarray, np.ndarray]:
    """Generates synthetic dataset of normal planets vs exotic quantum anomalies."""
    rng = np.random.RandomState(seed)
    num_biomes = 4

    # Normal planets
    X_normal = np.zeros((n_normal, 4), dtype=np.float32)
    for i in range(n_normal):
        b = rng.randint(0, num_biomes)
        noise = rng.normal(0.0, noise_sigma, size=4)
        X_normal[i] = np.clip(SENSOR_MEANS[b] + noise, 0.0, 1.0)

    # Anomaly planets (Quantum rifts, dark matter cores, unstable exotic planets)
    X_anom = np.zeros((n_anomalies, 4), dtype=np.float32)
    for i in range(n_anomalies):
        # Type 1: Extreme singularity (all sensors maxed except bio)
        if rng.rand() < 0.5:
            base = ANOMALY_SENSOR_MEANS
        else:
            # Type 2: Inverted physics (high bio with extreme volcanic thermal)
            base = np.array([0.92, 0.95, 0.10, 0.96], dtype=np.float32)
        noise = rng.normal(0.0, noise_sigma, size=4)
        X_anom[i] = np.clip(base + noise, 0.0, 1.0)

    # Train on 80% normal only (unsupervised semi-supervised setting)
    split_norm = int(0.8 * n_normal)
    X_train_normal = X_normal[:split_norm]

    # Test set contains both normal and anomalies
    X_test_normal = X_normal[split_norm:]
    X_test = np.vstack([X_test_normal, X_anom])
    y_test = np.concatenate([np.zeros(len(X_test_normal), dtype=int), np.ones(n_anomalies, dtype=int)])

    return X_train_normal, X_test, y_test


def train_anomaly_detectors(
    epochs: int = 60,
    batch_size: int = 32,
    lr: float = 0.005,
    save_path: str = "saved_models/autoencoder.pt"
) -> Dict[str, Any]:
    """Trains Deep Autoencoder and Isolation Forest on planetary signatures."""
    if not os.path.isabs(save_path):
        save_path = os.path.join(project_root, save_path)
    os.makedirs(os.path.dirname(save_path), exist_ok=True)
    X_train_norm, X_test, y_test = generate_anomaly_dataset()

    # Train Autoencoder
    X_tr_t = torch.tensor(X_train_norm, dtype=torch.float32)
    X_te_t = torch.tensor(X_test, dtype=torch.float32)

    train_loader = torch.utils.data.DataLoader(X_tr_t, batch_size=batch_size, shuffle=True)
    model = PlanetAutoencoder(input_dim=4, latent_dim=2)
    criterion = nn.MSELoss()
    optimizer = optim.Adam(model.parameters(), lr=lr)

    loss_history = []
    for epoch in range(epochs):
        model.train()
        ep_loss = 0.0
        for batch_x in train_loader:
            optimizer.zero_grad()
            reconstructed, _ = model(batch_x)
            loss = criterion(reconstructed, batch_x)
            loss.backward()
            optimizer.step()
            ep_loss += loss.item() * batch_x.size(0)

        ep_loss /= len(X_train_norm)
        loss_history.append(ep_loss)

    torch.save(model.state_dict(), save_path)

    # Evaluate Autoencoder
    ae_errors = model.reconstruction_error(X_te_t)
    ae_auc = roc_auc_score(y_test, ae_errors)
    ae_fpr, ae_tpr, _ = roc_curve(y_test, ae_errors)

    # Train Isolation Forest
    iso_forest = IsolationForest(contamination=0.1, random_state=42)
    iso_forest.fit(X_train_norm)
    iso_scores = -iso_forest.score_samples(X_test)  # higher = more anomalous
    iso_auc = roc_auc_score(y_test, iso_scores)
    iso_fpr, iso_tpr, _ = roc_curve(y_test, iso_scores)

    return {
        "autoencoder_model": model,
        "isolation_forest": iso_forest,
        "ae_auc": float(ae_auc),
        "iso_auc": float(iso_auc),
        "ae_fpr": ae_fpr.tolist(),
        "ae_tpr": ae_tpr.tolist(),
        "iso_fpr": iso_fpr.tolist(),
        "iso_tpr": iso_tpr.tolist(),
        "loss_history": loss_history,
        "test_errors": ae_errors.tolist(),
        "y_test": y_test.tolist()
    }


if __name__ == "__main__":
    print("=" * 60)
    print("Training Unsupervised Anomaly Detectors (Quantum Rifts)...")
    print("=" * 60)
    results = train_anomaly_detectors(epochs=40)
    print(f"Deep Autoencoder ROC-AUC: {results['ae_auc']:.4f}")
    print(f"Isolation Forest ROC-AUC: {results['iso_auc']:.4f}")
    print("Anomaly detector trained and evaluated successfully!")


"""
Isolation Forest Training & Unity Export for QuantumVerse
Trains real Isolation Forest on 6D planetary environmental sensor signatures
and exports tree weights directly to JSON for native C# Unity inference.
"""

import os
import json
import math
import numpy as np
from sklearn.ensemble import IsolationForest
from sklearn.metrics import roc_auc_score, classification_report

def calculate_c(n):
    """Average path length of unsuccessful search in BST."""
    if n > 2:
        euler_gamma = 0.5772156649
        return 2.0 * (math.log(n - 1) + euler_gamma) - (2.0 * (n - 1) / n)
    elif n == 2:
        return 1.0
    else:
        return 0.0

def generate_sensor_dataset(n_normal=6000, n_anomalies=600, seed=42):
    rng = np.random.RandomState(seed)
    
    # Feature names: [temperature, oxygen, radiation, energy, atmosphericPressure, humidity]
    # All normalized [0.0, 1.0]
    
    # Normal biomes:
    # 0: Temperate / Forest
    # 1: Frozen / Tundra
    # 2: Ocean / Marine
    # 3: Volcanic / Geothermal
    biome_centers = [
        [0.52, 0.72, 0.12, 0.32, 0.50, 0.65],  # Forest
        [0.18, 0.60, 0.15, 0.20, 0.48, 0.22],  # Frozen
        [0.48, 0.68, 0.08, 0.28, 0.56, 0.90],  # Ocean
        [0.85, 0.25, 0.55, 0.70, 0.78, 0.30]   # Volcanic
    ]
    
    biome_cov = [0.08, 0.07, 0.05, 0.08, 0.06, 0.09]
    
    X_normal = []
    for _ in range(n_normal):
        b = rng.randint(0, len(biome_centers))
        center = biome_centers[b]
        noise = rng.normal(0.0, biome_cov)
        sample = np.clip(np.array(center) + noise, 0.0, 1.0)
        X_normal.append(sample)
    X_normal = np.array(X_normal, dtype=np.float32)
    
    # Anomalies:
    # 1. Quantum Singularity: extreme radiation + energy + vacuum pressure
    # 2. Inverted Cryo-Thermal: ultra-high thermal + oxygen spike + zero pressure
    # 3. Tachyon Rift: extreme energy flux + negative radiation decay inversion
    # 4. Alien Bio-Resonance Leak: atmospheric pressure spike + anomalous energy oscillation
    anomaly_patterns = [
        [0.10, 0.02, 0.96, 0.94, 0.05, 0.05],  # Quantum singularity
        [0.98, 0.92, 0.12, 0.88, 0.08, 0.15],  # Inverted Cryo-Thermal
        [0.05, 0.10, 0.98, 0.99, 0.92, 0.95],  # Tachyon rift
        [0.65, 0.95, 0.88, 0.92, 0.98, 0.10]   # Alien facility resonance leak
    ]
    
    X_anom = []
    for _ in range(n_anomalies):
        pat = anomaly_patterns[rng.randint(0, len(anomaly_patterns))]
        noise = rng.normal(0.0, 0.06, size=6)
        sample = np.clip(np.array(pat) + noise, 0.0, 1.0)
        X_anom.append(sample)
    X_anom = np.array(X_anom, dtype=np.float32)
    
    return X_normal, X_anom

def train_and_export():
    print("=" * 65)
    print("Training Real Scikit-Learn Isolation Forest for QuantumVerse...")
    print("=" * 65)
    
    X_normal, X_anom = generate_sensor_dataset()
    
    # Split normal data: 80% train, 20% validation
    n_train = int(0.8 * len(X_normal))
    X_train = X_normal[:n_train]
    X_val_norm = X_normal[n_train:]
    
    # Evaluation set: normal validation + true anomalies
    X_eval = np.vstack([X_val_norm, X_anom])
    y_eval = np.concatenate([np.zeros(len(X_val_norm)), np.ones(len(X_anom))])
    
    # Train Isolation Forest
    n_estimators = 32
    max_samples = 256
    iso = IsolationForest(
        n_estimators=n_estimators,
        max_samples=max_samples,
        contamination=0.08,
        random_state=42
    )
    iso.fit(X_train)
    
    # Calculate anomaly scores (-score_samples from sklearn)
    # Note: sklearn score_samples is -2^(-E(h)/c(n)).
    # We also evaluate standard isolation path length:
    scores = -iso.score_samples(X_eval)
    auc = roc_auc_score(y_eval, scores)
    print(f"Trained Isolation Forest: {n_estimators} trees, max_samples={max_samples}")
    print(f"Validation ROC-AUC: {auc:.4f}")
    
    # Calibrate decision threshold:
    # 95th percentile of normal samples
    normal_scores = -iso.score_samples(X_val_norm)
    calibrated_threshold = float(np.percentile(normal_scores, 95))
    print(f"Calibrated 95% Normal Threshold: {calibrated_threshold:.4f}")
    
    # Export trees structure to JSON for Unity
    feature_names = ["temperature", "oxygen", "radiation", "energy", "atmosphericPressure", "humidity"]
    normal_means = np.mean(X_train, axis=0).tolist()
    normal_stds = np.std(X_train, axis=0).tolist()
    
    exported_trees = []
    for estimator in iso.estimators_:
        t = estimator.tree_
        features = t.feature.tolist()
        thresholds = t.threshold.tolist()
        left_children = t.children_left.tolist()
        right_children = t.children_right.tolist()
        node_samples = t.n_node_samples.tolist()
        
        exported_trees.append({
            "features": features,
            "thresholds": thresholds,
            "leftChildren": left_children,
            "rightChildren": right_children,
            "nodeSamples": node_samples
        })
        
    c_subsample = calculate_c(max_samples)
    
    model_payload = {
        "modelType": "sklearn.ensemble.IsolationForest",
        "trainingSeed": 42,
        "nEstimators": n_estimators,
        "maxSamples": max_samples,
        "cSubsample": c_subsample,
        "anomalyThreshold": calibrated_threshold,
        "rocAuc": float(auc),
        "featureNames": feature_names,
        "normalMeans": normal_means,
        "normalStds": normal_stds,
        "trees": exported_trees
    }
    
    target_path = r"c:\Users\tusha\OneDrive\Desktop\space exploration\Assets\QuantumVerse\Resources\ML\IsolationForestModel.json"
    os.makedirs(os.path.dirname(target_path), exist_ok=True)
    with open(target_path, "w") as f:
        json.dump(model_payload, f, separators=(',', ':'))
        
    print(f"Successfully exported IsolationForestModel.json to {target_path} (Size: {os.path.getsize(target_path)} bytes)")

if __name__ == "__main__":
    train_and_export()

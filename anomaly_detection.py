"""
Anomaly Detection Alias / Wrapper for QuantumVerse
Enables direct invocation via `python anomaly_detection.py` or `python ml_core/anomaly_detection.py`.
"""

import sys
from pathlib import Path

# Add project root and ml_core to sys.path
project_root = str(Path(__file__).resolve().parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

from ml_core.anomaly_detector import *

if __name__ == "__main__":
    print("=" * 60)
    print("Running QuantumVerse Anomaly Detection Suite...")
    print("=" * 60)
    results = train_anomaly_detectors(epochs=40)
    print(f"Deep Autoencoder ROC-AUC: {results['ae_auc']:.4f}")
    print(f"Isolation Forest ROC-AUC: {results['iso_auc']:.4f}")
    print("Anomaly detector trained and evaluated successfully!")

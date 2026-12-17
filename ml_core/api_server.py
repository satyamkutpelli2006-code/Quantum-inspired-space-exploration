"""
Lightweight REST API Bridge connecting Python ML Models with Unity / External Clients.
Provides endpoints for real-time inference: biome prediction, RL action selection, and anomaly detection.
"""

import os
import sys
from pathlib import Path

project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import torch
import numpy as np
from flask import Flask, request, jsonify

try:
    from ml_core.simulator import SENSOR_NAMES, BIOME_NAMES, ACTION_NAMES
    from ml_core.biome_classifier import BiomeClassifierNet
    from ml_core.rl_dqn import DQNAgent, DQNNetwork
    from ml_core.rl_ppo import PPOAgent, ActorCritic
    from ml_core.anomaly_detector import PlanetAutoencoder
except ImportError:
    from simulator import SENSOR_NAMES, BIOME_NAMES, ACTION_NAMES
    from biome_classifier import BiomeClassifierNet
    from rl_dqn import DQNAgent, DQNNetwork
    from rl_ppo import PPOAgent, ActorCritic
    from anomaly_detector import PlanetAutoencoder


app = Flask("QuantumVerseML")

# Load models if weights exist
device = torch.device("cpu")
models_dir = os.path.join(project_root, "saved_models")

classifier_model = None
clf_path = os.path.join(models_dir, "biome_classifier.pt")
if os.path.exists(clf_path):
    classifier_model = BiomeClassifierNet()
    classifier_model.load_state_dict(torch.load(clf_path, map_location=device))
    classifier_model.eval()

dqn_model = None
dqn_path = os.path.join(models_dir, "dqn_agent.pt")
if os.path.exists(dqn_path):
    dqn_model = DQNAgent()
    dqn_model.load(dqn_path)

ppo_model = None
ppo_path = os.path.join(models_dir, "ppo_agent.pt")
if os.path.exists(ppo_path):
    ppo_model = PPOAgent()
    ppo_model.load(ppo_path)

autoencoder_model = None
ae_path = os.path.join(models_dir, "autoencoder.pt")
if os.path.exists(ae_path):
    autoencoder_model = PlanetAutoencoder()
    autoencoder_model.load_state_dict(torch.load(ae_path, map_location=device))
    autoencoder_model.eval()


@app.route("/health", methods=["GET"])
def health():
    return jsonify({
        "status": "online",
        "models_loaded": {
            "classifier": classifier_model is not None,
            "dqn": dqn_model is not None,
            "ppo": ppo_model is not None,
            "autoencoder": autoencoder_model is not None
        }
    })


@app.route("/predict_biome", methods=["POST"])
def predict_biome():
    data = request.json or {}
    readings = np.array(data.get("readings", [-1.0, -1.0, -1.0, -1.0]), dtype=np.float32)
    masks = np.array([1.0 if r >= 0.0 else 0.0 for r in readings], dtype=np.float32)

    feat = np.concatenate([readings, masks]).astype(np.float32)
    feat_t = torch.tensor(feat, dtype=torch.float32).unsqueeze(0)

    if classifier_model is not None:
        with torch.no_grad():
            logits = classifier_model(feat_t)
            probs = torch.softmax(logits, dim=-1).squeeze(0).numpy()
    else:
        probs = np.array([0.25, 0.25, 0.25, 0.25])

    top_biome = int(np.argmax(probs))
    return jsonify({
        "probabilities": {BIOME_NAMES[i]: float(probs[i]) for i in range(4)},
        "top_biome": BIOME_NAMES[top_biome],
        "confidence": float(probs[top_biome])
    })


@app.route("/select_action", methods=["POST"])
def select_action():
    data = request.json or {}
    state = np.array(data.get("state", [0.25]*4 + [1.0] + [-1.0]*4 + [0.0]*4 + [1.0, 0.0]), dtype=np.float32)
    agent_type = data.get("agent_type", "ppo")

    if agent_type == "ppo" and ppo_model is not None:
        action, log_prob, val = ppo_model.select_action(state, evaluate=True)
        action_probs = ppo_model.get_action_probs(state)
    elif dqn_model is not None:
        action = dqn_model.select_action(state, evaluate=True)
        q_vals = dqn_model.get_q_values(state)
        action_probs = (np.exp(q_vals) / np.sum(np.exp(q_vals))).tolist()
    else:
        action = 4
        action_probs = [0.2] * 5

    return jsonify({
        "action_index": action,
        "action_name": ACTION_NAMES[action],
        "action_probabilities": [float(p) for p in action_probs] if isinstance(action_probs, np.ndarray) else action_probs
    })


@app.route("/detect_anomaly", methods=["POST"])
def detect_anomaly():
    data = request.json or {}
    readings = np.array(data.get("readings", [0.5, 0.5, 0.5, 0.5]), dtype=np.float32)
    readings_t = torch.tensor(readings, dtype=torch.float32).unsqueeze(0)

    if autoencoder_model is not None:
        with torch.no_grad():
            rec_error = float(autoencoder_model.reconstruction_error(readings_t)[0])
        is_anomaly = rec_error > 0.08
    else:
        rec_error = 0.0
        is_anomaly = False

    return jsonify({
        "reconstruction_error": rec_error,
        "is_anomaly": is_anomaly,
        "anomaly_threshold": 0.08
    })


if __name__ == "__main__":
    app.run(host="0.0.0.0", port=5000, debug=False)

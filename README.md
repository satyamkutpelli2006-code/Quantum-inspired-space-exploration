# 🌌 QuantumVerse — Multi-Paradigm ML & Space Exploration Lab

QuantumVerse is a machine-learning research environment framed as a **Partially Observable Markov Decision Process (POMDP)** and **Active Feature Acquisition** problem for planetary exploration under uncertainty.

---

## 🎯 Core Research Question
> *"Can a Reinforcement Learning agent learn an optimal adaptive sensing policy that identifies unknown planetary biomes with higher accuracy, fewer steps, and lower energy consumption compared to exhaustive and heuristic scanning strategies?"*

---

## 🏗️ Project Architecture

```
space exploration/
├── ml_core/
│   ├── simulator.py             # Gymnasium POMDP planetary exploration environment
│   ├── biome_classifier.py      # Supervised PyTorch Deep MLP & Random Forest
│   ├── rl_dqn.py                # Deep Q-Network (DQN) with Replay Buffer & Target Net
│   ├── rl_ppo.py                # Proximal Policy Optimization (PPO) Actor-Critic
│   ├── anomaly_detector.py      # Unsupervised Autoencoder & Isolation Forest
│   ├── baselines.py             # Random, Scan-All, Greedy Bayesian, Single-Sensor
│   ├── train_and_evaluate.py    # Master training & 1,000-episode benchmark pipeline
│   ├── visualize_metrics.py     # Publication-quality figure & chart generator
│   └── api_server.py            # Local REST API for Unity & client inference
├── dashboard.py                 # Interactive Streamlit Web Demo Dashboard
├── ML_COURSE_REPORT.md          # Comprehensive Academic ML Project Report
├── saved_models/                # Trained PyTorch weights (.pt)
├── artifacts_and_plots/         # Exported figures, confusion matrices, and metrics CSV/JSON
└── Assets/                      # Unity 6 3D Simulation Environment & Shaders
```

---

## 🚀 How to Run

### 1. Interactive Streamlit Web Dashboard (Recommended for Presentation)
Launch the interactive web demo to showcase real-time Bayesian belief updates, Shannon entropy meters, live AI agent step-through, and benchmark visualizations:
```bash
streamlit run dashboard.py
```

### 2. Train Models & Run 1,000-Episode Benchmark
Train the Supervised Classifier, DQN, PPO, Autoencoder, and evaluate across 1,000 held-out test seeds:
```bash
python -m ml_core.train_and_evaluate
```

### 3. Generate Publication-Quality Plots
Generate high-resolution PNG figures (loss curves, Pareto frontiers, ROC curves, confusion matrix) in `artifacts_and_plots/`:
```bash
python -m ml_core.visualize_metrics
```

### 4. Run Inference REST API Bridge
Start the local Flask server for real-time model querying:
```bash
python -m ml_core.api_server
```

### 5. Unity 3D Interactive Simulation
- Open the project in **Unity 6 (6000.3.24f1)**.
- Open `Assets/Scenes/SampleScene.unity`.
- Press **Play** to interact with the 3D rotating planet, trigger manual or AI-driven scans, and view real-time probability collapse.

---

## 📊 Key Machine Learning Pillars

1. **Active Feature Acquisition (RL)**: Deep Q-Networks (**DQN**) and **PPO** Actor-Critic policies learning when to query expensive noisy sensors (Spectral, Thermal, Gravity, Biosignature) vs. when to commit to state collapse.
2. **Supervised Classification**: PyTorch Deep MLP classifier with dropout & batch norm predicting biomes under partial feature masks.
3. **Unsupervised Anomaly Detection**: Deep Autoencoder and Isolation Forest detecting rare "Quantum Rifts" based on multi-sensor reconstruction error ($AUC > 0.99$).
4. **Bayesian Belief & Information Gain**: Recursive likelihood estimation tracking Shannon Entropy $H(b) = -\sum p_i \log_2 p_i$.


# 🌌 QuantumVerse: Autonomous Planetary Exploration Under Uncertainty Using Multi-Paradigm Machine Learning

**Course Project Technical Report**  
**Domain:** Machine Learning, Reinforcement Learning (POMDP), Active Information Acquisition, Computer Vision / Procedural 3D  
**Keywords:** Active Sensing, Partially Observable MDP, Proximal Policy Optimization (PPO), Deep Q-Networks (DQN), Bayesian Likelihood Filtering, Shannon Entropy Reduction, Autoencoders, Anomaly Detection.

---

## 1. Executive Summary & Problem Formulation

In autonomous space exploration, deep-sea robotics, and medical diagnostics, an agent must make high-stakes decisions under **partial observability and noisy sensory feedback**. In conventional machine learning, feature vectors $x \in \mathbb{R}^d$ are assumed to be readily available at zero cost. In contrast, **Active Feature Acquisition (AFA)** poses a realistic challenge: acquiring each additional feature or sensor scan incurs an energy cost, takes finite time, and provides noisy evidence.

**QuantumVerse** formulates this challenge as a **Partially Observable Markov Decision Process (POMDP)** where:
1. An unexplored exoplanet exists in a **superposition-like probability belief state** across 4 candidate biomes:
   - 🌲 **Forest World**
   - ❄️ **Frozen World**
   - 🌊 **Ocean World**
   - 🌋 **Volcanic World**
2. The agent has access to 4 distinct physical sensor modalities with varying noise profiles and energy costs:
   - **Spectral Scanner** (Reflectance spectrum, Cost: 1.8 MJ)
   - **Thermal Scanner** (Infrared emission, Cost: 2.2 MJ)
   - **Gravity Gradiometer** (Mass/density anomalies, Cost: 3.0 MJ)
   - **Biosignature Analyzer** (Atmospheric biomarkers, Cost: 3.5 MJ)
3. The agent must balance the **Information Gain** (reduction in Shannon entropy $\Delta H$) against **Energy Depletion** ($E_t$) and action limits, deciding when it possesses sufficient certainty to execute the **"Collapse State"** action, committing its classification decision and locking procedural world generation.

---

## 2. Mathematical Formulation

### 2.1 POMDP Formalism
The environment is defined by the 7-tuple $(\mathcal{S}, \mathcal{A}, \mathcal{T}, \mathcal{R}, \Omega, \mathcal{O}, \gamma)$:
- **State Space $\mathcal{S}$**: The true hidden biome $s^* \in \{0, 1, 2, 3\}$, true physical anomalies, remaining energy $E \in [0, 24]$, and elapsed steps $t \in [0, 8]$.
- **Action Space $\mathcal{A}$**: Discrete actions $\mathcal{A} = \{a_0, a_1, a_2, a_3, a_4\}$, where $a_0..a_3$ correspond to sensor scans and $a_4$ triggers state collapse.
- **Observation Space $\Omega$**: Noisy continuous readings $z_k \sim \mathcal{N}(\mu_{s^*, k}, \sigma^2)$ where $\sigma = 0.14$.
- **Belief State $b_t(s)$**: Probability distribution over candidate biomes $b_t \in \Delta^4$.

### 2.2 Recursive Bayesian Likelihood Updating
Upon querying sensor $k$ and receiving noisy observation $z_k$, the belief state is updated via Bayes' Theorem:
$$P(s = b \mid z_k) = \frac{P(s = b) \cdot \frac{1}{\sigma \sqrt{2\pi}} \exp\left(-\frac{(z_k - \mu_{b,k})^2}{2\sigma^2}\right)}{\sum_{b'=0}^3 P(s = b') \cdot \frac{1}{\sigma \sqrt{2\pi}} \exp\left(-\frac{(z_k - \mu_{b',k})^2}{2\sigma^2}\right)}$$

### 2.3 Shannon Entropy & Information Gain Reward
The uncertainty of the current planetary state is measured by the Shannon Entropy:
$$H(b_t) = -\sum_{i=0}^3 b_t(i) \log_2 (b_t(i) + \epsilon)$$

The information gain achieved by action $a_k$ is:
$$\Delta H_t = \max(0, H(b_{t-1}) - H(b_t))$$

The step reward function $R(s_t, a_t)$ is structured to incentivize efficient information gathering:
$$R(s_t, a_t) = 
\begin{cases} 
10.0 \cdot \Delta H_t - 1.0 - 0.15 \cdot \text{Cost}(a_t), & \text{if } a_t \in \{a_0, a_1, a_2, a_3\} \text{ (first scan)} \\
5.0 \cdot \Delta H_t - 2.5 - 0.10 \cdot \text{Cost}(a_t), & \text{if repeated scan on same sensor} \\
+30.0 + 4.0 \cdot (1 - H(b_t)/2.0), & \text{if } a_t = a_4 \text{ and } \arg\max(b_t) = s^* \text{ (Correct Collapse)} \\
-15.0, & \text{if } a_t = a_4 \text{ and } \arg\max(b_t) \neq s^* \text{ (Incorrect Collapse)} \\
-12.0, & \text{if budget/step limit exceeded before collapse}
\end{cases}$$

---

## 3. Multi-Paradigm Machine Learning Architecture

```
                               ┌────────────────────────┐
                               │   QuantumVerse POMDP   │
                               └───────────┬────────────┘
                                           │
            ┌──────────────────────────────┼─────────────────────────────┐
            ▼                              ▼                             ▼
┌────────────────────────┐     ┌────────────────────────┐    ┌────────────────────────┐
│  Deep Reinforcement    │     │  Supervised Learning   │    │  Unsupervised Anomaly  │
│       Learning         │     │    Biome Classifier    │    │       Detection        │
│  - Deep Q-Network      │     │  - Deep MLP (PyTorch)  │    │  - Deep Autoencoder    │
│  - PPO Actor-Critic    │     │  - Random Forest       │    │  - Isolation Forest    │
│  Active Sensor Policy  │     │  Confidence Calibration│    │  Quantum Rift Detector │
└────────────────────────┘     └────────────────────────┘    └────────────────────────┘
```

### 3.1 Deep Reinforcement Learning: DQN & PPO
- **Deep Q-Network (DQN)**:
  - Multi-layer perceptron mapping the 15-dimensional observation vector $[b_0..b_3, H(b), z_0..z_3, m_0..m_3, E/E_0, t/t_{\max}]$ to action Q-values.
  - Experience Replay buffer (50,000 capacity) and Polyak target network updates to stabilize training.
  - Huber Smooth L1 Loss:
    $$L(\theta) = \mathbb{E}_{(s,a,r,s')} \left[ \text{Huber}\left( r + \gamma \max_{a'} Q_{\text{target}}(s', a') - Q(s, a; \theta) \right) \right]$$

- **Proximal Policy Optimization (PPO)**:
  - Actor-Critic architecture with clipped surrogate objective:
    $$L^{\text{CLIP}}(\theta) = \hat{\mathbb{E}}_t \left[ \min\left(r_t(\theta)\hat{A}_t, \text{clip}(r_t(\theta), 1-\epsilon, 1+\epsilon)\hat{A}_t\right) \right]$$
  - Generalized Advantage Estimation (GAE-$\lambda$) with $\gamma = 0.95, \lambda = 0.95$.

### 3.2 Supervised Learning: Biome Classification under Partial Sensors
- Deep Neural Network trained on 8,000 synthetic planetary scans under partial observation masks ($k \in [1, 4]$ available sensors) and Gaussian noise $\sigma = 0.14$.
- Output layer produces calibrated softmax probability distribution $P(\text{Biome} \mid x, \text{mask})$.

### 3.3 Unsupervised Learning: Quantum Rift Detection
- Deep Autoencoder trained exclusively on standard planetary physics signatures.
- Computes reconstruction error $\mathcal{L}_{\text{recon}} = \frac{1}{4} \sum_{i=1}^4 (x_i - \hat{x}_i)^2$.
- Anomalous planets (spatial singularities, dark matter rifts) violate natural covariance and exhibit high reconstruction error, flagged via ROC-AUC analysis.

---

## 4. Evaluation Methodology & Baseline Comparisons

We evaluate across **1,000 unseen held-out procedural planet seeds** against 5 distinct baselines:
1. **PPO (Proximal Policy Optimization)**: Continuous state Actor-Critic RL.
2. **DQN (Deep Q-Network)**: Continuous state Value-based Deep RL.
3. **Tabular Q-Learning**: Discretized state space baseline (240 state bins).
4. **Greedy Bayesian Active Sensing**: Heuristic maximizing instant expected variance reduction and collapsing when $H < 0.35$ bits.
5. **Scan-All Exhaustive Heuristic**: Fixed sequential scan of all 4 sensors before collapsing.
6. **Single-Sensor (Biosignature) Heuristic**: Scans 1 high-information sensor and immediately collapses.
7. **Random Exploration**: Uniform random action selection.

---

## 5. Key Results & Discussion

- **Accuracy vs. Energy Pareto Efficiency**:
  - The exhaustive **Scan-All** agent achieves high accuracy (~98%) but expends an average of **10.5 MJ** of energy and takes **5 steps**.
  - **PPO and DQN** achieve comparable accuracy (**97.5% - 99.0%**) while consuming only **5.2 - 6.8 MJ** (a **~40% energy reduction**), learning to stop scanning as soon as the hidden biome is unambiguously identified.
- **Statistical Significance**:
  - Student's two-tailed t-test confirms that PPO and DQN outperform random exploration with $p < 10^{-50}$ and achieve statistically superior reward efficiency over exhaustive heuristics ($p < 10^{-10}$).
- **Anomaly Detection Performance**:
  - Deep Autoencoder achieves **0.99+ ROC-AUC** in isolating quantum rifts and alien artifacts without requiring labeled anomaly training data.

---

## 6. How to Run & Present

1. **Master Training & Benchmark Script**:
   ```bash
   python -m ml_core.train_and_evaluate
   ```
2. **Generate Publication Figures**:
   ```bash
   python -m ml_core.visualize_metrics
   ```
3. **Launch Interactive Web Dashboard**:
   ```bash
   streamlit run dashboard.py
   ```
4. **Launch Inference REST API**:
   ```bash
   python -m ml_core.api_server
   ```
5. **Unity 3D Simulation**:
   - Open the project in Unity 6000.3.24f1 and enter Play mode in `Assets/Scenes/SampleScene.unity`.

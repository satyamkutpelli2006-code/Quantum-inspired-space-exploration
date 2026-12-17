"""
QuantumVerse Planetary Exploration POMDP Simulator
Gymnasium-compatible environment for active feature acquisition and POMDP planning.
"""

import numpy as np
from typing import Tuple, Dict, Any, Optional

BIOME_NAMES = ["Forest", "Frozen", "Ocean", "Volcanic"]
SENSOR_NAMES = ["Spectral", "Thermal", "Gravity", "Biosignature"]
ACTION_NAMES = ["Spectral Scan", "Thermal Scan", "Gravity Scan", "Biosignature Scan", "Collapse State"]

# Ground truth sensor mean values across biomes (Rows: Biomes, Cols: Sensors)
SENSOR_MEANS = np.array([
    [0.85, 0.48, 0.38, 0.88],  # Forest
    [0.30, 0.14, 0.48, 0.18],  # Frozen
    [0.63, 0.44, 0.66, 0.72],  # Ocean
    [0.42, 0.91, 0.81, 0.09],  # Volcanic
], dtype=np.float32)

# Sensor energy costs (MJ)
SENSOR_ENERGY_COSTS = np.array([1.8, 2.2, 3.0, 3.5], dtype=np.float32)

# Anomaly sensor profile (Quantum Rift / Spatial Singularity)
ANOMALY_SENSOR_MEANS = np.array([0.95, 0.98, 0.99, 0.01], dtype=np.float32)


class QuantumVerseEnv:
    """
    Partially Observable Markov Decision Process (POMDP) Environment for Planetary Exploration.
    
    Observation Space: 15-dimensional continuous vector:
      - [0:4]   Belief distribution over biomes (sums to 1.0)
      - [4]     Current Shannon Entropy in bits [0.0, 2.0]
      - [5:9]   Sensor readings (or -1.0 if not yet scanned)
      - [9:13]  Binary mask of used sensors [0.0 or 1.0]
      - [13]    Normalized remaining energy [0.0, 1.0]
      - [14]    Normalized step counter [0.0, 1.0]
      
    Action Space: Discrete(5)
      - 0: Spectral Scan
      - 1: Thermal Scan
      - 2: Gravity Scan
      - 3: Biosignature Scan
      - 4: Collapse State (Commit prediction & terminate)
    """

    def __init__(
        self,
        starting_energy: float = 24.0,
        max_steps: int = 8,
        sensor_noise_sigma: float = 0.14,
        anomaly_probability: float = 0.08,
        seed: Optional[int] = None
    ):
        self.starting_energy = starting_energy
        self.max_steps = max_steps
        self.sensor_noise_sigma = sensor_noise_sigma
        self.anomaly_probability = anomaly_probability
        self.rng = np.random.RandomState(seed)

        self.num_biomes = len(BIOME_NAMES)
        self.num_sensors = len(SENSOR_NAMES)
        self.action_space_n = 5
        self.observation_dim = 15

        # State tracking
        self.hidden_biome = 0
        self.is_anomaly = False
        self.belief = np.zeros(self.num_biomes, dtype=np.float32)
        self.readings = np.full(self.num_sensors, -1.0, dtype=np.float32)
        self.scans_used = np.zeros(self.num_sensors, dtype=bool)
        self.energy = starting_energy
        self.steps = 0
        self.episode_finished = False
        self.has_collapsed = False
        self.total_reward = 0.0
        self.history = []

    def reset(self, seed: Optional[int] = None, options: Optional[Dict[str, Any]] = None) -> Tuple[np.ndarray, Dict[str, Any]]:
        if seed is not None:
            self.rng = np.random.RandomState(seed)

        # Draw hidden true biome and whether it's an anomaly
        if options and "forced_biome" in options:
            self.hidden_biome = options["forced_biome"]
            self.is_anomaly = options.get("is_anomaly", False)
        else:
            self.is_anomaly = (self.rng.rand() < self.anomaly_probability)
            self.hidden_biome = self.rng.randint(0, self.num_biomes)

        # Initial prior belief (uniform or slight natural prior)
        self.belief = np.array([0.35, 0.25, 0.20, 0.20], dtype=np.float32)
        self.readings = np.full(self.num_sensors, -1.0, dtype=np.float32)
        self.scans_used = np.zeros(self.num_sensors, dtype=bool)
        self.energy = self.starting_energy
        self.steps = 0
        self.episode_finished = False
        self.has_collapsed = False
        self.total_reward = 0.0
        self.history = []

        obs = self._get_observation()
        info = {
            "hidden_biome": self.hidden_biome,
            "biome_name": BIOME_NAMES[self.hidden_biome],
            "is_anomaly": self.is_anomaly,
            "entropy": self._calculate_entropy(),
            "energy": self.energy
        }
        return obs, info

    def step(self, action: int) -> Tuple[np.ndarray, float, bool, bool, Dict[str, Any]]:
        if self.episode_finished:
            return self._get_observation(), 0.0, True, False, {"message": "Episode already finished"}

        entropy_before = self._calculate_entropy()
        reward = 0.0
        info: Dict[str, Any] = {"action": action, "action_name": ACTION_NAMES[action]}

        if action == 4:  # Collapse State
            self.has_collapsed = True
            self.episode_finished = True
            predicted_biome = int(np.argmax(self.belief))
            correct = (predicted_biome == self.hidden_biome)

            if correct:
                # Big reward for correct collapse + confidence bonus
                confidence_bonus = float(np.clip((1.0 - entropy_before / 2.0) * 4.0, 0.0, 4.0))
                reward = 30.0 + confidence_bonus
                info["result"] = "Success: Correct biome identified"
            else:
                reward = -15.0
                info["result"] = "Failure: Incorrect biome identified"

            info["predicted_biome"] = predicted_biome
            info["predicted_biome_name"] = BIOME_NAMES[predicted_biome]
            info["correct"] = correct
            info["information_gain"] = 0.0

        elif 0 <= action < 4:  # Sensor Scans
            sensor_idx = action
            cost = SENSOR_ENERGY_COSTS[sensor_idx]
            self.energy -= cost

            # Draw noisy sensor observation
            if self.is_anomaly:
                mean_val = ANOMALY_SENSOR_MEANS[sensor_idx]
            else:
                mean_val = SENSOR_MEANS[self.hidden_biome, sensor_idx]

            noise = self.rng.normal(0.0, self.sensor_noise_sigma)
            reading = float(np.clip(mean_val + noise, 0.0, 1.0))

            self.readings[sensor_idx] = reading
            is_repeated = self.scans_used[sensor_idx]
            self.scans_used[sensor_idx] = True

            # Update Bayesian belief
            self._update_belief(sensor_idx, reading)

            entropy_after = self._calculate_entropy()
            info_gain = max(0.0, entropy_before - entropy_after)

            # Reward calculation: Info gain reward with small cost penalty
            if is_repeated:
                # Penalty for repeated scan on same sensor
                reward = (info_gain * 5.0) - 2.5 - (0.1 * cost)
            else:
                reward = (info_gain * 10.0) - 1.0 - (0.15 * cost)

            info["reading"] = reading
            info["information_gain"] = info_gain
            info["is_repeated"] = is_repeated

        else:
            raise ValueError(f"Invalid action index: {action}")

        self.steps += 1
        self.total_reward += reward

        # Check termination constraints (budget exhausted or max steps)
        terminated = self.episode_finished
        truncated = False

        if not terminated:
            if self.energy <= 0.0 or self.steps >= self.max_steps:
                terminated = True
                self.episode_finished = True
                reward -= 12.0  # Penalty for running out of budget without collapsing
                self.total_reward -= 12.0
                info["result"] = "Failed: Energy or step limit reached before collapse"
                predicted_biome = int(np.argmax(self.belief))
                info["correct"] = (predicted_biome == self.hidden_biome) and self.has_collapsed

        info["total_reward"] = self.total_reward
        info["entropy"] = self._calculate_entropy()
        info["energy_remaining"] = self.energy
        info["steps"] = self.steps

        self.history.append(info)
        return self._get_observation(), reward, terminated, truncated, info

    def _get_observation(self) -> np.ndarray:
        entropy = self._calculate_entropy()
        energy_ratio = max(0.0, self.energy / self.starting_energy)
        step_ratio = min(1.0, self.steps / self.max_steps)

        obs = np.concatenate([
            self.belief,                               # 4
            np.array([entropy / 2.0], dtype=np.float32), # 1 (normalized to [0, 1])
            self.readings,                             # 4
            self.scans_used.astype(np.float32),       # 4
            np.array([energy_ratio], dtype=np.float32),# 1
            np.array([step_ratio], dtype=np.float32)   # 1
        ]).astype(np.float32)

        return obs

    def _calculate_entropy(self) -> float:
        """Shannon Entropy in bits: H(b) = - sum(p * log2(p))"""
        p = np.clip(self.belief, 1e-12, 1.0)
        return float(-np.sum(p * np.log2(p)))

    def _update_belief(self, sensor_idx: int, reading: float) -> None:
        """Recursive Bayesian Likelihood Updating for Gaussian Sensor Noise."""
        sigma = self.sensor_noise_sigma
        likelihoods = np.zeros(self.num_biomes, dtype=np.float32)

        for b in range(self.num_biomes):
            mean = SENSOR_MEANS[b, sensor_idx]
            diff = reading - mean
            likelihoods[b] = np.exp(-(diff ** 2) / (2.0 * sigma ** 2))

        unnormalized = self.belief * likelihoods
        total = np.sum(unnormalized)

        if total > 1e-8:
            self.belief = (unnormalized / total).astype(np.float32)
        else:
            self.belief = np.full(self.num_biomes, 1.0 / self.num_biomes, dtype=np.float32)

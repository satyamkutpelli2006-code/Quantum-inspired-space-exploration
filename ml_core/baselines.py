"""
Benchmark Baseline Agents for Planetary Exploration
Includes Random, Heuristic (Scan-All), Greedy Bayesian, Single-Sensor, and Tabular Q-Learning.
"""

import numpy as np
from typing import Dict, Any, List

from ml_core.simulator import QuantumVerseEnv, ACTION_NAMES, SENSOR_MEANS, BIOME_NAMES


class RandomAgent:
    """Selects exploration and collapse actions completely at random."""
    def __init__(self, action_dim: int = 5, seed: int = 42):
        self.action_dim = action_dim
        self.rng = np.random.RandomState(seed)

    def select_action(self, env: QuantumVerseEnv) -> int:
        return self.rng.randint(0, self.action_dim)


class ScanAllHeuristicAgent:
    """Exhaustively scans all 4 sensors in fixed order, then triggers collapse."""
    def __init__(self):
        pass

    def select_action(self, env: QuantumVerseEnv) -> int:
        for sensor_idx in range(4):
            if not env.scans_used[sensor_idx]:
                return sensor_idx
        return 4  # Collapse


class SingleSensorHeuristicAgent:
    """Scans only one high-yield sensor (e.g., Biosignature or Thermal), then collapses."""
    def __init__(self, primary_sensor: int = 3):
        self.primary_sensor = primary_sensor

    def select_action(self, env: QuantumVerseEnv) -> int:
        if not env.scans_used[self.primary_sensor]:
            return self.primary_sensor
        return 4  # Collapse


class GreedyBayesianAgent:
    """
    Greedy Active Sensing:
    Picks the unmeasured sensor that provides the highest expected information gain.
    Collapses when entropy falls below confidence threshold or energy is low.
    """
    def __init__(self, entropy_threshold: float = 0.35, energy_safety_margin: float = 4.0):
        self.entropy_threshold = entropy_threshold
        self.energy_safety_margin = energy_safety_margin

    def select_action(self, env: QuantumVerseEnv) -> int:
        current_entropy = env._calculate_entropy()

        # If already confident or running low on energy, collapse!
        if current_entropy <= self.entropy_threshold or env.energy <= self.energy_safety_margin or env.steps >= 4:
            return 4  # Collapse

        # Find unmeasured sensors
        unmeasured = [i for i in range(4) if not env.scans_used[i]]
        if not unmeasured:
            return 4

        # Choose sensor with highest variance across likely biomes
        best_sensor = unmeasured[0]
        max_distinction = -1.0

        for s in unmeasured:
            means = SENSOR_MEANS[:, s]
            weighted_var = np.sum(env.belief * ((means - np.dot(env.belief, means)) ** 2))
            if weighted_var > max_distinction:
                max_distinction = weighted_var
                best_sensor = s

        return best_sensor


class TabularQAgent:
    """Tabular Q-learning agent with discretized state space representation."""
    def __init__(
        self,
        num_states: int = 240,
        action_dim: int = 5,
        lr: float = 0.16,
        gamma: float = 0.93,
        epsilon: float = 0.0
    ):
        self.q_table = np.zeros((num_states, action_dim), dtype=np.float32)
        self.lr = lr
        self.gamma = gamma
        self.epsilon = epsilon

    def encode_state(self, env: QuantumVerseEnv) -> int:
        top_biome = int(np.argmax(env.belief))
        entropy = env._calculate_entropy()
        entropy_bucket = int(np.clip(np.floor((entropy / 2.0) * 4.0), 0, 3))
        energy_bucket = 2 if env.energy > 15.0 else (1 if env.energy > 7.0 else 0)
        scan_bucket = int(np.clip(env.steps, 0, 4))
        return (((top_biome * 4 + entropy_bucket) * 3 + energy_bucket) * 5 + scan_bucket)

    def select_action(self, env: QuantumVerseEnv) -> int:
        state = self.encode_state(env)
        if np.random.rand() < self.epsilon:
            return np.random.randint(0, 5)
        return int(np.argmax(self.q_table[state]))

    def update(self, state: int, action: int, reward: float, next_state: int, done: bool):
        target = reward if done else reward + self.gamma * np.max(self.q_table[next_state])
        self.q_table[state, action] += self.lr * (target - self.q_table[state, action])

    def train(self, env: QuantumVerseEnv, episodes: int = 2000):
        self.epsilon = 0.22
        for _ in range(episodes):
            env.reset()
            done = False
            while not done:
                state = self.encode_state(env)
                action = self.select_action(env)
                _, reward, terminated, truncated, _ = env.step(action)
                done = terminated or truncated
                next_state = self.encode_state(env)
                self.update(state, action, reward, next_state, done)
        self.epsilon = 0.0

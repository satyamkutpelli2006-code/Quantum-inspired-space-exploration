"""
Deep Q-Network (DQN) Agent for Adaptive Planetary Exploration
Implements Deep Reinforcement Learning with Experience Replay and Target Network.
"""

import os
import sys
from pathlib import Path

project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import random
import numpy as np
import torch
import torch.nn as nn
import torch.optim as optim
from collections import deque
from typing import Tuple, List, Dict, Any, Optional

try:
    from ml_core.simulator import QuantumVerseEnv, ACTION_NAMES
except ImportError:
    from simulator import QuantumVerseEnv, ACTION_NAMES



class DQNNetwork(nn.Module):
    """Deep Q-Network mapping 15-dim state observations to action Q-values."""
    def __init__(self, state_dim: int = 15, action_dim: int = 5, hidden_dim: int = 128):
        super(DQNNetwork, self).__init__()
        self.net = nn.Sequential(
            nn.Linear(state_dim, hidden_dim),
            nn.LayerNorm(hidden_dim),
            nn.ReLU(),
            nn.Linear(hidden_dim, hidden_dim),
            nn.LayerNorm(hidden_dim),
            nn.ReLU(),
            nn.Linear(hidden_dim, 64),
            nn.ReLU(),
            nn.Linear(64, action_dim)
        )

    def forward(self, state: torch.Tensor) -> torch.Tensor:
        return self.net(state)


class ReplayBuffer:
    """Experience Replay Buffer for off-policy transition storage."""
    def __init__(self, capacity: int = 50000):
        self.buffer = deque(maxlen=capacity)

    def push(self, state: np.ndarray, action: int, reward: float, next_state: np.ndarray, done: bool):
        self.buffer.append((state, action, reward, next_state, done))

    def sample(self, batch_size: int) -> Tuple[torch.Tensor, torch.Tensor, torch.Tensor, torch.Tensor, torch.Tensor]:
        batch = random.sample(self.buffer, batch_size)
        states, actions, rewards, next_states, dones = zip(*batch)

        return (
            torch.tensor(np.array(states), dtype=torch.float32),
            torch.tensor(actions, dtype=torch.long),
            torch.tensor(rewards, dtype=torch.float32),
            torch.tensor(np.array(next_states), dtype=torch.float32),
            torch.tensor(dones, dtype=torch.float32)
        )

    def __len__(self) -> int:
        return len(self.buffer)


class DQNAgent:
    """Deep Q-Learning Agent with Target Network and Epsilon-Greedy Exploration."""
    def __init__(
        self,
        state_dim: int = 15,
        action_dim: int = 5,
        hidden_dim: int = 128,
        lr: float = 0.0005,
        gamma: float = 0.95,
        epsilon_start: float = 1.0,
        epsilon_min: float = 0.03,
        epsilon_decay: float = 0.996,
        target_update_freq: int = 200,
        buffer_capacity: int = 40000,
        batch_size: int = 64
    ):
        self.state_dim = state_dim
        self.action_dim = action_dim
        self.gamma = gamma
        self.epsilon = epsilon_start
        self.epsilon_min = epsilon_min
        self.epsilon_decay = epsilon_decay
        self.target_update_freq = target_update_freq
        self.batch_size = batch_size
        self.total_steps = 0

        self.policy_net = DQNNetwork(state_dim, action_dim, hidden_dim)
        self.target_net = DQNNetwork(state_dim, action_dim, hidden_dim)
        self.target_net.load_state_dict(self.policy_net.state_dict())
        self.target_net.eval()

        self.optimizer = optim.AdamW(self.policy_net.parameters(), lr=lr, weight_decay=1e-4)
        self.criterion = nn.SmoothL1Loss()
        self.memory = ReplayBuffer(buffer_capacity)

    def select_action(self, state: np.ndarray, evaluate: bool = False) -> int:
        """Select action via epsilon-greedy policy (or purely greedy during evaluation)."""
        if not evaluate and random.random() < self.epsilon:
            return random.randint(0, self.action_dim - 1)

        with torch.no_grad():
            state_tensor = torch.tensor(state, dtype=torch.float32).unsqueeze(0)
            q_values = self.policy_net(state_tensor)
            return int(torch.argmax(q_values, dim=1).item())

    def get_q_values(self, state: np.ndarray) -> np.ndarray:
        """Returns Q-values for all actions given a state."""
        with torch.no_grad():
            state_tensor = torch.tensor(state, dtype=torch.float32).unsqueeze(0)
            q_values = self.policy_net(state_tensor)
            return q_values.squeeze(0).cpu().numpy()

    def update(self) -> Optional[float]:
        """Perform one gradient descent step on a sampled batch."""
        if len(self.memory) < self.batch_size:
            return None

        states, actions, rewards, next_states, dones = self.memory.sample(self.batch_size)

        current_q_values = self.policy_net(states).gather(1, actions.unsqueeze(1)).squeeze(1)

        with torch.no_grad():
            max_next_q_values = self.target_net(next_states).max(1)[0]
            target_q_values = rewards + (1.0 - dones) * self.gamma * max_next_q_values

        loss = self.criterion(current_q_values, target_q_values)

        self.optimizer.zero_grad()
        loss.backward()
        torch.nn.utils.clip_grad_norm_(self.policy_net.parameters(), 1.0)
        self.optimizer.step()

        self.total_steps += 1
        if self.total_steps % self.target_update_freq == 0:
            self.target_net.load_state_dict(self.policy_net.state_dict())

        return float(loss.item())

    def decay_epsilon(self):
        self.epsilon = max(self.epsilon_min, self.epsilon * self.epsilon_decay)

    def save(self, filepath: str):
        os.makedirs(os.path.dirname(filepath), exist_ok=True)
        torch.save({
            "policy_net": self.policy_net.state_dict(),
            "target_net": self.target_net.state_dict(),
            "optimizer": self.optimizer.state_dict(),
            "epsilon": self.epsilon
        }, filepath)

    def load(self, filepath: str):
        checkpoint = torch.load(filepath, map_location=torch.device('cpu'))
        self.policy_net.load_state_dict(checkpoint["policy_net"])
        self.target_net.load_state_dict(checkpoint["target_net"])
        if "optimizer" in checkpoint:
            self.optimizer.load_state_dict(checkpoint["optimizer"])
        if "epsilon" in checkpoint:
            self.epsilon = checkpoint["epsilon"]
        self.policy_net.eval()
        self.target_net.eval()


def train_dqn(
    episodes: int = 1500,
    save_path: str = "saved_models/dqn_agent.pt"
) -> Tuple[DQNAgent, Dict[str, Any]]:
    """Trains DQN Agent on the QuantumVerse environment."""
    if not os.path.isabs(save_path):
        save_path = os.path.join(project_root, save_path)
    env = QuantumVerseEnv()
    agent = DQNAgent()

    episode_rewards = []
    episode_lengths = []
    success_history = []
    loss_history = []

    for ep in range(episodes):
        state, _ = env.reset()
        done = False
        ep_reward = 0.0
        ep_loss = []

        while not done:
            action = agent.select_action(state, evaluate=False)
            next_state, reward, terminated, truncated, info = env.step(action)
            done = terminated or truncated

            agent.memory.push(state, action, reward, next_state, done)
            loss = agent.update()
            if loss is not None:
                ep_loss.append(loss)

            state = next_state
            ep_reward += reward

        agent.decay_epsilon()
        episode_rewards.append(ep_reward)
        episode_lengths.append(env.steps)
        success_history.append(1 if info.get("correct", False) else 0)
        if ep_loss:
            loss_history.append(np.mean(ep_loss))

    agent.save(save_path)

    # Compute rolling averages
    window = 100
    rolling_rewards = [np.mean(episode_rewards[max(0, i - window):i + 1]) for i in range(len(episode_rewards))]
    rolling_success = [np.mean(success_history[max(0, i - window):i + 1]) * 100 for i in range(len(success_history))]

    return agent, {
        "episode_rewards": episode_rewards,
        "rolling_rewards": rolling_rewards,
        "episode_lengths": episode_lengths,
        "success_history": success_history,
        "rolling_success": rolling_success,
        "loss_history": loss_history
    }


if __name__ == "__main__":
    print("=" * 60)
    print("Training Deep Q-Network (DQN) on QuantumVerse POMDP...")
    print("=" * 60)
    agent, metrics = train_dqn(episodes=500)
    print(f"Final 100-Ep Rolling Reward: {metrics['rolling_rewards'][-1]:.2f}")
    print(f"Final 100-Ep Success Rate: {metrics['rolling_success'][-1]:.1f}%")
    print("DQN trained and saved successfully!")


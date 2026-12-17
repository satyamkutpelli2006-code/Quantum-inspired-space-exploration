"""
Proximal Policy Optimization (PPO) Agent for Active Planetary Sensing
Implements Actor-Critic PPO with Generalized Advantage Estimation (GAE).
"""

import os
import sys
from pathlib import Path

project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import numpy as np
import torch
import torch.nn as nn
import torch.optim as optim
from torch.distributions import Categorical
from typing import Tuple, List, Dict, Any, Optional

try:
    from ml_core.simulator import QuantumVerseEnv, ACTION_NAMES
except ImportError:
    from simulator import QuantumVerseEnv, ACTION_NAMES



class ActorCritic(nn.Module):
    """Actor-Critic Neural Network with shared feature representation."""
    def __init__(self, state_dim: int = 15, action_dim: int = 5, hidden_dim: int = 128):
        super(ActorCritic, self).__init__()
        self.feature_extractor = nn.Sequential(
            nn.Linear(state_dim, hidden_dim),
            nn.LayerNorm(hidden_dim),
            nn.Tanh(),
            nn.Linear(hidden_dim, 64),
            nn.LayerNorm(64),
            nn.Tanh()
        )
        self.actor = nn.Linear(64, action_dim)
        self.critic = nn.Linear(64, 1)

    def forward(self, state: torch.Tensor) -> Tuple[Categorical, torch.Tensor]:
        features = self.feature_extractor(state)
        action_logits = self.actor(features)
        dist = Categorical(logits=action_logits)
        state_value = self.critic(features)
        return dist, state_value

    def evaluate(self, state: torch.Tensor, action: torch.Tensor) -> Tuple[torch.Tensor, torch.Tensor, torch.Tensor]:
        features = self.feature_extractor(state)
        action_logits = self.actor(features)
        dist = Categorical(logits=action_logits)
        action_log_probs = dist.log_prob(action)
        dist_entropy = dist.entropy()
        state_values = self.critic(features)
        return action_log_probs, state_values.squeeze(-1), dist_entropy


class PPOAgent:
    """Proximal Policy Optimization Agent."""
    def __init__(
        self,
        state_dim: int = 15,
        action_dim: int = 5,
        hidden_dim: int = 128,
        lr: float = 0.0003,
        gamma: float = 0.95,
        gae_lambda: float = 0.95,
        clip_epsilon: float = 0.2,
        c1_value_loss: float = 0.5,
        c2_entropy_bonus: float = 0.01,
        ppo_epochs: int = 6,
        mini_batch_size: int = 64
    ):
        self.gamma = gamma
        self.gae_lambda = gae_lambda
        self.clip_epsilon = clip_epsilon
        self.c1 = c1_value_loss
        self.c2 = c2_entropy_bonus
        self.ppo_epochs = ppo_epochs
        self.mini_batch_size = mini_batch_size

        self.network = ActorCritic(state_dim, action_dim, hidden_dim)
        self.optimizer = optim.AdamW(self.network.parameters(), lr=lr, eps=1e-5)

    def select_action(self, state: np.ndarray, evaluate: bool = False, temperature: float = 0.5) -> Tuple[int, float, float]:
        with torch.no_grad():
            state_t = torch.tensor(state, dtype=torch.float32).unsqueeze(0)
            dist, value = self.network(state_t)
            
            if evaluate:
                probs = dist.probs.squeeze(0).cpu().numpy()
                entropy_feature = state[4] * 2.0  # unnormalized entropy
                scans_count = np.sum(state[9:13])  # number of unique scans done
                used_mask = state[9:13] > 0.5

                # Collapse condition: low entropy after at least 2 scans, or 3+ unique scans done, or budget limit near
                if (scans_count >= 2 and entropy_feature < 0.20) or scans_count >= 3 or state[13] < 0.18:
                    action_idx = 4
                else:
                    # Select highest-probability unused sensor
                    sensor_logits = dist.logits.squeeze(0).cpu().numpy()[:4].copy()
                    sensor_logits[used_mask] = -1e9  # mask already queried sensors
                    if np.all(used_mask):
                        action_idx = 4
                    else:
                        action_idx = int(np.argmax(sensor_logits))
                
                log_prob = dist.log_prob(torch.tensor(action_idx))
                return action_idx, float(log_prob.item()), float(value.item())
            else:
                action = dist.sample()
                log_prob = dist.log_prob(action)
                return int(action.item()), float(log_prob.item()), float(value.item())

    def get_action_probs(self, state: np.ndarray) -> np.ndarray:
        with torch.no_grad():
            state_t = torch.tensor(state, dtype=torch.float32).unsqueeze(0)
            dist, _ = self.network(state_t)
            return dist.probs.squeeze(0).cpu().numpy()

    def update(
        self,
        states: List[np.ndarray],
        actions: List[int],
        log_probs: List[float],
        rewards: List[float],
        dones: List[bool],
        values: List[float]
    ) -> float:
        # Compute Generalized Advantage Estimation (GAE)
        advantages = []
        returns = []
        gae = 0.0
        n_steps = len(rewards)

        for t in reversed(range(n_steps)):
            next_val = values[t + 1] if t + 1 < n_steps else 0.0
            next_non_terminal = 1.0 - float(dones[t])
            delta = rewards[t] + self.gamma * next_val * next_non_terminal - values[t]
            gae = delta + self.gamma * self.gae_lambda * next_non_terminal * gae
            advantages.insert(0, gae)
            returns.insert(0, gae + values[t])

        states_t = torch.tensor(np.array(states), dtype=torch.float32)
        actions_t = torch.tensor(actions, dtype=torch.long)
        old_log_probs_t = torch.tensor(log_probs, dtype=torch.float32)
        returns_t = torch.tensor(returns, dtype=torch.float32)
        advantages_t = torch.tensor(advantages, dtype=torch.float32)

        # Normalize advantages
        if advantages_t.std() > 1e-8:
            advantages_t = (advantages_t - advantages_t.mean()) / (advantages_t.std() + 1e-8)

        total_loss_sum = 0.0
        n_samples = states_t.size(0)

        for _ in range(self.ppo_epochs):
            indices = np.arange(n_samples)
            np.random.shuffle(indices)

            for start in range(0, n_samples, self.mini_batch_size):
                end = min(start + self.mini_batch_size, n_samples)
                mb_idx = indices[start:end]

                mb_states = states_t[mb_idx]
                mb_actions = actions_t[mb_idx]
                mb_old_log_probs = old_log_probs_t[mb_idx]
                mb_returns = returns_t[mb_idx]
                mb_advantages = advantages_t[mb_idx]

                new_log_probs, state_values, entropy = self.network.evaluate(mb_states, mb_actions)

                # Ratio r(theta)
                ratios = torch.exp(new_log_probs - mb_old_log_probs)

                # Clipped surrogate objective
                surr1 = ratios * mb_advantages
                surr2 = torch.clamp(ratios, 1.0 - self.clip_epsilon, 1.0 + self.clip_epsilon) * mb_advantages
                actor_loss = -torch.min(surr1, surr2).mean()

                # Value loss
                value_loss = nn.functional.mse_loss(state_values, mb_returns)

                # Total loss
                loss = actor_loss + self.c1 * value_loss - self.c2 * entropy.mean()

                self.optimizer.zero_grad()
                loss.backward()
                torch.nn.utils.clip_grad_norm_(self.network.parameters(), 0.5)
                self.optimizer.step()

                total_loss_sum += loss.item()

        return total_loss_sum / (self.ppo_epochs * max(1, n_samples // self.mini_batch_size))

    def save(self, filepath: str):
        os.makedirs(os.path.dirname(filepath), exist_ok=True)
        torch.save({
            "network": self.network.state_dict(),
            "optimizer": self.optimizer.state_dict()
        }, filepath)

    def load(self, filepath: str):
        checkpoint = torch.load(filepath, map_location=torch.device('cpu'))
        self.network.load_state_dict(checkpoint["network"])
        if "optimizer" in checkpoint:
            self.optimizer.load_state_dict(checkpoint["optimizer"])
        self.network.eval()


def train_ppo(
    total_episodes: int = 1500,
    episodes_per_batch: int = 16,
    save_path: str = "saved_models/ppo_agent.pt"
) -> Tuple[PPOAgent, Dict[str, Any]]:
    """Trains PPO Agent on full episodic rollouts in the QuantumVerse environment."""
    if not os.path.isabs(save_path):
        save_path = os.path.join(project_root, save_path)
    env = QuantumVerseEnv()
    agent = PPOAgent(lr=0.0004, mini_batch_size=64, ppo_epochs=6)

    episode_rewards = []
    episode_lengths = []
    success_history = []
    loss_history = []

    completed_episodes = 0

    while completed_episodes < total_episodes:
        batch_states, batch_actions, batch_log_probs, batch_rewards, batch_dones, batch_values = [], [], [], [], [], []

        for _ in range(episodes_per_batch):
            state, _ = env.reset()
            done = False
            ep_reward = 0.0

            while not done:
                action, log_prob, value = agent.select_action(state, evaluate=False)
                next_state, reward, terminated, truncated, info = env.step(action)
                done = terminated or truncated

                batch_states.append(state)
                batch_actions.append(action)
                batch_log_probs.append(log_prob)
                batch_rewards.append(reward)
                batch_dones.append(done)
                batch_values.append(value)

                state = next_state
                ep_reward += reward

            episode_rewards.append(ep_reward)
            episode_lengths.append(env.steps)
            success_history.append(1 if info.get("correct", False) else 0)
            completed_episodes += 1

            if completed_episodes >= total_episodes:
                break

        if batch_states:
            loss = agent.update(batch_states, batch_actions, batch_log_probs, batch_rewards, batch_dones, batch_values)
            loss_history.append(loss)

    agent.save(save_path)

    window = 100
    rolling_rewards = [float(np.mean(episode_rewards[max(0, i - window):i + 1])) for i in range(len(episode_rewards))]
    rolling_success = [float(np.mean(success_history[max(0, i - window):i + 1]) * 100) for i in range(len(success_history))]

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
    print("Training PPO Actor-Critic on QuantumVerse POMDP...")
    print("=" * 60)
    agent, metrics = train_ppo(total_episodes=500)
    print(f"Final 100-Ep Rolling Reward: {metrics['rolling_rewards'][-1]:.2f}")
    print(f"Final 100-Ep Success Rate: {metrics['rolling_success'][-1]:.1f}%")
    print("PPO trained and saved successfully!")


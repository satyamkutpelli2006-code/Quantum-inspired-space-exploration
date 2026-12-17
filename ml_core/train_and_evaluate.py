"""
Master Training, Benchmarking & Statistical Evaluation Pipeline
Trains Supervised, Deep RL (DQN/PPO), and Anomaly models, then evaluates on 1,000 unseen test seeds.
"""

import os
import sys
from pathlib import Path

project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import json
import numpy as np
import pandas as pd
from scipy import stats
from typing import Dict, Any, List

try:
    from ml_core.simulator import QuantumVerseEnv, BIOME_NAMES, SENSOR_NAMES
    from ml_core.biome_classifier import train_biome_classifier
    from ml_core.rl_dqn import train_dqn, DQNAgent
    from ml_core.rl_ppo import train_ppo, PPOAgent
    from ml_core.anomaly_detector import train_anomaly_detectors
    from ml_core.baselines import (
        RandomAgent, ScanAllHeuristicAgent, SingleSensorHeuristicAgent,
        GreedyBayesianAgent, TabularQAgent
    )
except ImportError:
    from simulator import QuantumVerseEnv, BIOME_NAMES, SENSOR_NAMES
    from biome_classifier import train_biome_classifier
    from rl_dqn import train_dqn, DQNAgent
    from rl_ppo import train_ppo, PPOAgent
    from anomaly_detector import train_anomaly_detectors
    from baselines import (
        RandomAgent, ScanAllHeuristicAgent, SingleSensorHeuristicAgent,
        GreedyBayesianAgent, TabularQAgent
    )



def evaluate_agent(
    agent_name: str,
    agent_obj: Any,
    agent_type: str,
    n_episodes: int = 1000,
    base_seed: int = 100000
) -> Dict[str, Any]:
    """
    Evaluates an agent on n_episodes with fixed deterministic seeds.
    Tracks success rate, reward, steps, energy spent, info gain, and final entropy.
    """
    env = QuantumVerseEnv()
    successes = []
    rewards = []
    steps_list = []
    energy_spent_list = []
    final_entropies = []
    biomes_true = []
    biomes_pred = []

    for i in range(n_episodes):
        seed = base_seed + i
        state, info = env.reset(seed=seed)
        done = False
        ep_reward = 0.0

        while not done:
            if agent_type == "dqn":
                action = agent_obj.select_action(state, evaluate=True)
            elif agent_type == "ppo":
                action, _, _ = agent_obj.select_action(state, evaluate=True)
            elif agent_type == "tabular":
                action = agent_obj.select_action(env)
            elif agent_type == "policy_class":
                action = agent_obj.select_action(env)
            else:
                action = 4

            next_state, reward, terminated, truncated, step_info = env.step(action)
            done = terminated or truncated
            state = next_state
            ep_reward += reward

        is_correct = 1 if step_info.get("correct", False) else 0
        successes.append(is_correct)
        rewards.append(ep_reward)
        steps_list.append(env.steps)
        energy_spent_list.append(env.starting_energy - env.energy)
        final_entropies.append(env._calculate_entropy())
        biomes_true.append(env.hidden_biome)
        biomes_pred.append(int(np.argmax(env.belief)))

    success_rate = float(np.mean(successes) * 100.0)
    avg_reward = float(np.mean(rewards))
    std_reward = float(np.std(rewards))
    avg_steps = float(np.mean(steps_list))
    avg_energy = float(np.mean(energy_spent_list))
    avg_entropy = float(np.mean(final_entropies))

    return {
        "agent_name": agent_name,
        "success_rate": success_rate,
        "avg_reward": avg_reward,
        "std_reward": std_reward,
        "avg_steps": avg_steps,
        "avg_energy": avg_energy,
        "avg_final_entropy": avg_entropy,
        "raw_rewards": rewards,
        "raw_successes": successes,
        "raw_steps": steps_list,
        "raw_energy": energy_spent_list,
        "biomes_true": biomes_true,
        "biomes_pred": biomes_pred
    }


def run_full_pipeline(
    train_episodes_rl: int = 1500,
    test_episodes: int = 1000,
    output_dir: str = "artifacts_and_plots"
) -> Dict[str, Any]:
    """Executes full training and statistical benchmark."""
    if not os.path.isabs(output_dir):
        output_dir = os.path.join(project_root, output_dir)
    os.makedirs(output_dir, exist_ok=True)
    os.makedirs(os.path.join(project_root, "saved_models"), exist_ok=True)

    print("=" * 60)
    print("Step 1: Training Supervised Planet Biome Classifier...")
    print("=" * 60)
    classifier_results = train_biome_classifier(n_samples=8000, epochs=35)
    print(f"Deep NN Classifier Test Accuracy: {classifier_results['nn_accuracy'] * 100:.2f}%")
    print(f"Random Forest Baseline Accuracy: {classifier_results['rf_accuracy'] * 100:.2f}%")
    print(f"Accuracy by Scans Available: {classifier_results['scans_available_acc']}")

    print("\n" + "=" * 60)
    print("Step 2: Training Unsupervised Anomaly Detectors (Quantum Rifts)...")
    print("=" * 60)
    anomaly_results = train_anomaly_detectors(epochs=45)
    print(f"Autoencoder ROC-AUC: {anomaly_results['ae_auc']:.4f}")
    print(f"Isolation Forest ROC-AUC: {anomaly_results['iso_auc']:.4f}")

    print("\n" + "=" * 60)
    print("Step 3: Training Deep Q-Network (DQN) Exploration Policy...")
    print("=" * 60)
    dqn_agent, dqn_metrics = train_dqn(episodes=train_episodes_rl)
    print(f"DQN Training Finished! Final 100-ep Avg Reward: {dqn_metrics['rolling_rewards'][-1]:.2f}")
    print(f"DQN Final 100-ep Success Rate: {dqn_metrics['rolling_success'][-1]:.1f}%")

    print("\n" + "=" * 60)
    print("Step 4: Training Proximal Policy Optimization (PPO) Actor-Critic...")
    print("=" * 60)
    ppo_agent, ppo_metrics = train_ppo(total_episodes=train_episodes_rl)
    print(f"PPO Training Finished! Final 100-ep Avg Reward: {ppo_metrics['rolling_rewards'][-1]:.2f}")
    print(f"PPO Final 100-ep Success Rate: {ppo_metrics['rolling_success'][-1]:.1f}%")

    print("\n" + "=" * 60)
    print("Step 5: Training Tabular Q-Learning Baseline...")
    print("=" * 60)
    tabular_agent = TabularQAgent()
    tabular_agent.train(QuantumVerseEnv(), episodes=2000)
    print("Tabular Q-learning trained on 2,000 episodes.")

    # Initialize rule-based and random baselines
    random_agent = RandomAgent(seed=999)
    scan_all_agent = ScanAllHeuristicAgent()
    single_sensor_agent = SingleSensorHeuristicAgent(primary_sensor=3)
    greedy_agent = GreedyBayesianAgent()

    print("\n" + "=" * 60)
    print(f"Step 6: Running Rigorous 1,000-Episode Evaluation on Unseen Test Seeds...")
    print("=" * 60)

    agents_to_evaluate = [
        ("Proximal Policy Opt (PPO)", ppo_agent, "ppo"),
        ("Deep Q-Network (DQN)", dqn_agent, "dqn"),
        ("Tabular Q-Learning", tabular_agent, "tabular"),
        ("Greedy Bayesian InfoGain", greedy_agent, "policy_class"),
        ("Scan-All Heuristic", scan_all_agent, "policy_class"),
        ("Single-Sensor (Bio) Heuristic", single_sensor_agent, "policy_class"),
        ("Random Exploration", random_agent, "policy_class"),
    ]

    evaluation_summary = []
    eval_details = {}

    for name, agent_obj, agent_type in agents_to_evaluate:
        print(f"Evaluating: {name} over {test_episodes} held-out episodes...")
        res = evaluate_agent(name, agent_obj, agent_type, n_episodes=test_episodes)
        eval_details[name] = res

        summary_row = {
            "Agent": name,
            "Success Rate (%)": round(res["success_rate"], 2),
            "Avg Reward": round(res["avg_reward"], 2),
            "Std Reward": round(res["std_reward"], 2),
            "Avg Steps": round(res["avg_steps"], 2),
            "Avg Energy (MJ)": round(res["avg_energy"], 2),
            "Final Entropy (bits)": round(res["avg_final_entropy"], 3)
        }
        evaluation_summary.append(summary_row)

    # Statistical significance t-tests (PPO & DQN vs Baselines)
    ppo_rewards = eval_details["Proximal Policy Opt (PPO)"]["raw_rewards"]
    dqn_rewards = eval_details["Deep Q-Network (DQN)"]["raw_rewards"]
    random_rewards = eval_details["Random Exploration"]["raw_rewards"]
    scan_all_rewards = eval_details["Scan-All Heuristic"]["raw_rewards"]

    t_stat_ppo_rnd, p_val_ppo_rnd = stats.ttest_ind(ppo_rewards, random_rewards)
    t_stat_ppo_sa, p_val_ppo_sa = stats.ttest_ind(ppo_rewards, scan_all_rewards)
    t_stat_dqn_rnd, p_val_dqn_rnd = stats.ttest_ind(dqn_rewards, random_rewards)

    stat_tests = {
        "PPO_vs_Random": {"t_statistic": float(t_stat_ppo_rnd), "p_value": float(p_val_ppo_rnd)},
        "PPO_vs_ScanAll": {"t_statistic": float(t_stat_ppo_sa), "p_value": float(p_val_ppo_sa)},
        "DQN_vs_Random": {"t_statistic": float(t_stat_dqn_rnd), "p_value": float(p_val_dqn_rnd)},
    }

    # Format DataFrame & export
    df_summary = pd.DataFrame(evaluation_summary)
    csv_path = os.path.join(output_dir, "benchmark_results.csv")
    df_summary.to_csv(csv_path, index=False)
    print("\n" + "=" * 60)
    print("FINAL BENCHMARK SUMMARY TABLE:")
    print("=" * 60)
    print(df_summary.to_string(index=False))

    def to_serializable(val):
        if isinstance(val, (np.float32, np.float64, np.floating)):
            return float(val)
        if isinstance(val, (np.int32, np.int64, np.integer)):
            return int(val)
        if isinstance(val, np.ndarray):
            return [to_serializable(x) for x in val]
        if isinstance(val, dict):
            return {k: to_serializable(v) for k, v in val.items()}
        if isinstance(val, list):
            return [to_serializable(x) for x in val]
        return val

    # Save comprehensive JSON results
    full_output = {
        "summary_table": to_serializable(evaluation_summary),
        "statistical_tests": to_serializable(stat_tests),
        "classifier_metrics": {
            "nn_accuracy": float(classifier_results["nn_accuracy"]),
            "nn_log_loss": float(classifier_results["nn_log_loss"]),
            "rf_accuracy": float(classifier_results["rf_accuracy"]),
            "scans_available_acc": to_serializable(classifier_results["scans_available_acc"]),
            "confusion_matrix": to_serializable(classifier_results["confusion_matrix"]),
            "training_loss": to_serializable(classifier_results["history"]["train_loss"]),
            "test_acc_curve": to_serializable(classifier_results["history"]["test_acc"])
        },
        "anomaly_metrics": {
            "ae_auc": float(anomaly_results["ae_auc"]),
            "iso_auc": float(anomaly_results["iso_auc"]),
            "ae_fpr": to_serializable(anomaly_results["ae_fpr"]),
            "ae_tpr": to_serializable(anomaly_results["ae_tpr"]),
            "iso_fpr": to_serializable(anomaly_results["iso_fpr"]),
            "iso_tpr": to_serializable(anomaly_results["iso_tpr"])
        },
        "rl_training_curves": {
            "dqn_rewards": to_serializable(dqn_metrics["rolling_rewards"]),
            "dqn_success": to_serializable(dqn_metrics["rolling_success"]),
            "ppo_rewards": to_serializable(ppo_metrics["rolling_rewards"]),
            "ppo_success": to_serializable(ppo_metrics["rolling_success"])
        },
        "eval_details": {
            k: {
                "success_rate": float(v["success_rate"]),
                "avg_reward": float(v["avg_reward"]),
                "avg_steps": float(v["avg_steps"]),
                "avg_energy": float(v["avg_energy"]),
                "avg_final_entropy": float(v["avg_final_entropy"]),
                "biomes_true": to_serializable(v["biomes_true"]),
                "biomes_pred": to_serializable(v["biomes_pred"])
            } for k, v in eval_details.items()
        }
    }

    json_path = os.path.join(output_dir, "benchmark_results.json")
    with open(json_path, "w") as f:
        json.dump(full_output, f, indent=2)

    print(f"\nAll benchmark results exported to {csv_path} and {json_path}!")
    return full_output


if __name__ == "__main__":
    run_full_pipeline()

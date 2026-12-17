"""
Publication-Quality Figure & Metric Visualization Generator
Generates high-resolution figures for report, presentation slides, and paper submission.
"""

import os
import sys
from pathlib import Path

project_root = str(Path(__file__).resolve().parent.parent)
if project_root not in sys.path:
    sys.path.insert(0, project_root)

import json
import numpy as np
import matplotlib.pyplot as plt
import seaborn as sns
from sklearn.metrics import confusion_matrix

try:
    from ml_core.simulator import BIOME_NAMES, SENSOR_NAMES
except ImportError:
    from simulator import BIOME_NAMES, SENSOR_NAMES


# Plot aesthetic configuration
plt.style.use("seaborn-v0_8-whitegrid" if "seaborn-v0_8-whitegrid" in plt.style.available else "default")
plt.rcParams.update({
    "font.family": "sans-serif",
    "font.size": 11,
    "axes.titlesize": 13,
    "axes.labelsize": 12,
    "xtick.labelsize": 10,
    "ytick.labelsize": 10,
    "figure.titlesize": 15,
    "figure.dpi": 300
})


def generate_all_plots(
    json_path: str = "artifacts_and_plots/benchmark_results.json",
    output_dir: str = "artifacts_and_plots"
):
    if not os.path.isabs(json_path):
        json_path = os.path.join(project_root, json_path)
    if not os.path.isabs(output_dir):
        output_dir = os.path.join(project_root, output_dir)

    if not os.path.exists(json_path):
        print(f"File {json_path} not found. Please run train_and_evaluate.py first.")
        return

    with open(json_path, "r") as f:
        data = json.load(f)

    os.makedirs(output_dir, exist_ok=True)

    # -------------------------------------------------------------
    # 1. RL Training Curves (DQN vs PPO)
    # -------------------------------------------------------------
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(14, 5))

    rl_curves = data["rl_training_curves"]
    episodes = range(len(rl_curves["dqn_rewards"]))

    ax1.plot(episodes, rl_curves["dqn_rewards"], label="Deep Q-Network (DQN)", color="#1f77b4", linewidth=2)
    ax1.plot(episodes, rl_curves["ppo_rewards"], label="Proximal Policy Opt (PPO)", color="#2ca02c", linewidth=2)
    ax1.set_title("Reinforcement Learning Reward Convergence (100-Ep Rolling Mean)")
    ax1.set_xlabel("Training Episodes")
    ax1.set_ylabel("Average Episode Reward")
    ax1.legend(loc="lower right")
    ax1.grid(True, linestyle="--", alpha=0.6)

    ax2.plot(episodes, rl_curves["dqn_success"], label="Deep Q-Network (DQN)", color="#1f77b4", linewidth=2)
    ax2.plot(episodes, rl_curves["ppo_success"], label="Proximal Policy Opt (PPO)", color="#2ca02c", linewidth=2)
    ax2.set_title("Exploration Success Rate (%) Over Training")
    ax2.set_xlabel("Training Episodes")
    ax2.set_ylabel("Success Rate (%)")
    ax2.legend(loc="lower right")
    ax2.grid(True, linestyle="--", alpha=0.6)

    plt.tight_layout()
    plot1_path = os.path.join(output_dir, "rl_training_curves.png")
    plt.savefig(plot1_path, dpi=300)
    plt.close()
    print(f"Saved: {plot1_path}")

    # -------------------------------------------------------------
    # 2. Agent Comparison Bar Charts
    # -------------------------------------------------------------
    summary = data["summary_table"]
    agent_names = [row["Agent"] for row in summary]
    success_rates = [row["Success Rate (%)"] for row in summary]
    rewards = [row["Avg Reward"] for row in summary]
    energies = [row["Avg Energy (MJ)"] for row in summary]
    steps = [row["Avg Steps"] for row in summary]

    # Color mapping for agents
    colors = ["#2ca02c", "#1f77b4", "#9467bd", "#ff7f0e", "#17becf", "#bcbd22", "#d62728"]

    fig, ((ax1, ax2), (ax3, ax4)) = plt.subplots(2, 2, figsize=(15, 10))

    # Success Rate
    bars1 = ax1.barh(agent_names, success_rates, color=colors)
    ax1.set_title("Identification Success Rate on 1,000 Unseen Planets (%)")
    ax1.set_xlabel("Success Rate (%)")
    ax1.set_xlim(0, 105)
    for bar in bars1:
        ax1.text(bar.get_width() + 1.5, bar.get_y() + bar.get_height() / 2,
                 f"{bar.get_width():.1f}%", va="center", fontsize=9, fontweight="bold")

    # Average Reward
    bars2 = ax2.barh(agent_names, rewards, color=colors)
    ax2.set_title("Average Episode Reward (Efficiency + Accuracy)")
    ax2.set_xlabel("Mean Total Reward")
    for bar in bars2:
        val = bar.get_width()
        ax2.text(val + (0.5 if val >= 0 else -3.0), bar.get_y() + bar.get_height() / 2,
                 f"{val:.1f}", va="center", fontsize=9, fontweight="bold")

    # Energy Consumption
    bars3 = ax3.barh(agent_names, energies, color=colors)
    ax3.set_title("Average Energy Consumption (MJ) per Mission")
    ax3.set_xlabel("Energy Spent (MJ) [Lower is Better]")
    for bar in bars3:
        ax3.text(bar.get_width() + 0.2, bar.get_y() + bar.get_height() / 2,
                 f"{bar.get_width():.2f}", va="center", fontsize=9)

    # Average Steps
    bars4 = ax4.barh(agent_names, steps, color=colors)
    ax4.set_title("Average Exploration Steps per Mission")
    ax4.set_xlabel("Actions Taken [Lower is Better]")
    for bar in bars4:
        ax4.text(bar.get_width() + 0.05, bar.get_y() + bar.get_height() / 2,
                 f"{bar.get_width():.2f}", va="center", fontsize=9)

    plt.tight_layout()
    plot2_path = os.path.join(output_dir, "agent_comparison_bar.png")
    plt.savefig(plot2_path, dpi=300)
    plt.close()
    print(f"Saved: {plot2_path}")

    # -------------------------------------------------------------
    # 3. Accuracy vs Energy Pareto Frontier Plot
    # -------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(10, 6))

    for i, name in enumerate(agent_names):
        ax.scatter(energies[i], success_rates[i], s=220, color=colors[i], edgecolors="black", linewidth=1.5, zorder=5)
        # Annotation offset
        offset_y = 1.2 if i % 2 == 0 else -2.2
        ax.annotate(name, (energies[i], success_rates[i]),
                    textcoords="offset points", xytext=(8, offset_y),
                    fontsize=10, fontweight="bold",
                    bbox=dict(boxstyle="round,pad=0.2", fc="white", ec="gray", alpha=0.7))

    ax.set_title("Pareto Trade-off: Accuracy (%) vs Energy Consumption (MJ)", fontsize=14, fontweight="bold")
    ax.set_xlabel("Energy Consumed (MJ) → [Lower is Better]", fontsize=12)
    ax.set_ylabel("Identification Success Rate (%) → [Higher is Better]", fontsize=12)
    ax.set_ylim(15, 105)
    ax.grid(True, linestyle="--", alpha=0.7)

    # Highlight optimal region (Top-Left)
    ax.axvspan(0, 7.5, ymin=0.8, ymax=1.0, color="green", alpha=0.08, label="Optimal Policy Zone")
    ax.legend(loc="lower right")

    plt.tight_layout()
    plot3_path = os.path.join(output_dir, "pareto_accuracy_energy.png")
    plt.savefig(plot3_path, dpi=300)
    plt.close()
    print(f"Saved: {plot3_path}")

    # -------------------------------------------------------------
    # 4. Supervised Biome Confusion Matrix
    # -------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(7, 6))
    cm = np.array(data["classifier_metrics"]["confusion_matrix"])
    cm_norm = cm.astype('float') / cm.sum(axis=1)[:, np.newaxis]

    sns.heatmap(cm_norm, annot=True, fmt=".2%", cmap="Blues",
                xticklabels=BIOME_NAMES, yticklabels=BIOME_NAMES, ax=ax, cbar=True)
    ax.set_title("Supervised Deep Biome Classifier (Partial Noisy Scans)", fontsize=13, fontweight="bold")
    ax.set_xlabel("Predicted Biome", fontsize=11)
    ax.set_ylabel("True Hidden Biome", fontsize=11)

    plt.tight_layout()
    plot4_path = os.path.join(output_dir, "biome_confusion_matrix.png")
    plt.savefig(plot4_path, dpi=300)
    plt.close()
    print(f"Saved: {plot4_path}")

    # -------------------------------------------------------------
    # 5. Anomaly Detection ROC-AUC Curves
    # -------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(8, 6))
    anom = data["anomaly_metrics"]

    ax.plot(anom["ae_fpr"], anom["ae_tpr"], color="#d62728", linewidth=2.5,
            label=f"Deep Autoencoder (AUC = {anom['ae_auc']:.3f})")
    ax.plot(anom["iso_fpr"], anom["iso_tpr"], color="#1f77b4", linewidth=2.5, linestyle="--",
            label=f"Isolation Forest (AUC = {anom['iso_auc']:.3f})")
    ax.plot([0, 1], [0, 1], color="gray", linestyle=":", label="Random Chance (AUC = 0.500)")

    ax.set_title("Anomaly Detection ROC Curves (Quantum Rifts & Exotic Planets)", fontsize=13, fontweight="bold")
    ax.set_xlabel("False Positive Rate (1 - Specificity)", fontsize=11)
    ax.set_ylabel("True Positive Rate (Sensitivity)", fontsize=11)
    ax.legend(loc="lower right")
    ax.grid(True, linestyle="--", alpha=0.7)

    plt.tight_layout()
    plot5_path = os.path.join(output_dir, "anomaly_roc_curve.png")
    plt.savefig(plot5_path, dpi=300)
    plt.close()
    print(f"Saved: {plot5_path}")

    # -------------------------------------------------------------
    # 6. Accuracy vs Available Scans
    # -------------------------------------------------------------
    fig, ax = plt.subplots(figsize=(8, 5))
    scans_acc = data["classifier_metrics"]["scans_available_acc"]
    x_scans = [1, 2, 3, 4]
    y_acc = [scans_acc[f"{k}_scans"] * 100 for k in x_scans]

    ax.plot(x_scans, y_acc, marker="o", color="#9467bd", linewidth=2.5, markersize=8)
    ax.set_title("Classifier Accuracy vs. Number of Acquired Sensor Scans", fontsize=13, fontweight="bold")
    ax.set_xlabel("Number of Scans Conducted Prior to Prediction", fontsize=11)
    ax.set_ylabel("Classification Accuracy (%)", fontsize=11)
    ax.set_xticks(x_scans)
    ax.set_ylim(40, 105)
    ax.grid(True, linestyle="--", alpha=0.7)

    for x, y in zip(x_scans, y_acc):
        ax.annotate(f"{y:.1f}%", (x, y), textcoords="offset points", xytext=(0, 10),
                    ha="center", fontweight="bold")

    plt.tight_layout()
    plot6_path = os.path.join(output_dir, "accuracy_by_scans.png")
    plt.savefig(plot6_path, dpi=300)
    plt.close()
    print(f"Saved: {plot6_path}")

    print("All publication figures generated successfully!")


if __name__ == "__main__":
    generate_all_plots()

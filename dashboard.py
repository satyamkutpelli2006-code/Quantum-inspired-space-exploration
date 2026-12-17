"""
QuantumVerse — Interactive Machine Learning & Space Exploration Dashboard
Web UI for live planetary simulation, autonomous RL agent step-through, and benchmark telemetry.
"""

import streamlit as st
import numpy as np
import pandas as pd
import plotly.express as px
import plotly.graph_objects as go
import json
import os
import torch

from ml_core.simulator import (
    QuantumVerseEnv, BIOME_NAMES, SENSOR_NAMES, ACTION_NAMES, SENSOR_MEANS, SENSOR_ENERGY_COSTS
)
from ml_core.biome_classifier import BiomeClassifierNet
from ml_core.rl_dqn import DQNAgent
from ml_core.rl_ppo import PPOAgent
from ml_core.anomaly_detector import PlanetAutoencoder

# Page Configuration
st.set_page_config(
    page_title="QuantumVerse | ML Exploration Lab",
    page_icon="🌌",
    layout="wide",
    initial_sidebar_state="expanded"
)

# Custom CSS for modern space aesthetics
st.markdown("""
<style>
    .main { background-color: #0b0f19; }
    .stApp { color: #e2e8f0; }
    .metric-card {
        background: linear-gradient(135deg, rgba(30, 41, 59, 0.7), rgba(15, 23, 42, 0.9));
        border: 1px solid rgba(148, 163, 184, 0.2);
        border-radius: 12px;
        padding: 18px;
        margin-bottom: 12px;
        box-shadow: 0 4px 15px rgba(0, 0, 0, 0.3);
    }
    .stButton>button {
        border-radius: 8px;
        font-weight: bold;
        transition: all 0.2s ease-in-out;
    }
    .biome-badge {
        display: inline-block;
        padding: 4px 12px;
        border-radius: 6px;
        font-weight: bold;
        font-size: 14px;
        margin-right: 6px;
    }
</style>
""", unsafe_allow_html=True)


@st.cache_resource
def load_all_models():
    models = {}
    device = torch.device("cpu")

    if os.path.exists("saved_models/biome_classifier.pt"):
        clf = BiomeClassifierNet()
        clf.load_state_dict(torch.load("saved_models/biome_classifier.pt", map_location=device))
        clf.eval()
        models["classifier"] = clf

    if os.path.exists("saved_models/dqn_agent.pt"):
        dqn = DQNAgent()
        dqn.load("saved_models/dqn_agent.pt")
        models["dqn"] = dqn

    if os.path.exists("saved_models/ppo_agent.pt"):
        ppo = PPOAgent()
        ppo.load("saved_models/ppo_agent.pt")
        models["ppo"] = ppo

    if os.path.exists("saved_models/autoencoder.pt"):
        ae = PlanetAutoencoder()
        ae.load_state_dict(torch.load("saved_models/autoencoder.pt", map_location=device))
        ae.eval()
        models["autoencoder"] = ae

    return models


models = load_all_models()

# Sidebar
st.sidebar.image("https://images.unsplash.com/photo-1451187580459-43490279c0fa?w=600&auto=format&fit=crop&q=80", use_container_width=True)
st.sidebar.title("🌌 QuantumVerse")
st.sidebar.markdown("**Machine Learning Course Project**")
st.sidebar.markdown("*Partially Observable Markov Decision Process & Active Sensing in Space Exploration*")
st.sidebar.markdown("---")

agent_choice = st.sidebar.selectbox("Select Active RL Agent", ["Proximal Policy Opt (PPO)", "Deep Q-Network (DQN)"])
sensor_noise_sigma = st.sidebar.slider(r"Sensor Noise ($\sigma$)", 0.02, 0.30, 0.14, 0.02)
st.sidebar.markdown("---")
st.sidebar.markdown("👥 **Project Components**:\n- 🤖 Deep RL (DQN & PPO)\n- 🌲 Supervised Biome Classifier\n- 🌀 Autoencoder Anomaly Detector\n- 📊 1,000-Episode Benchmark")


# Main App Tabs
tab1, tab2, tab3, tab4, tab5 = st.tabs([
    "🪐 Live Planet Exploration Lab",
    "📊 Benchmark & Comparison",
    "🧠 Supervised Biome Classifier",
    "🌀 Quantum Rift Anomaly Detector",
    "📑 Mathematical Formulation"
])

# -------------------------------------------------------------
# TAB 1: Live Interactive Simulation
# -------------------------------------------------------------
with tab1:
    st.header("🪐 Active Planetary Sensing & Belief State Simulation")
    st.markdown(
        "Experience the POMDP exploration loop. An uncharted exoplanet is initialized in an uncertain state distribution. "
        "Perform noisy sensor scans, track real-time Bayesian belief updates and Shannon entropy reduction, or let the RL agent take optimal decisions."
    )

    if "env" not in st.session_state:
        st.session_state.env = QuantumVerseEnv(sensor_noise_sigma=sensor_noise_sigma)
        st.session_state.obs, _ = st.session_state.env.reset(seed=42)
        st.session_state.step_history = []

    # Update noise parameter if changed
    st.session_state.env.sensor_noise_sigma = sensor_noise_sigma
    env = st.session_state.env

    col_ctrl, col_viz = st.columns([1.1, 1.4])

    with col_ctrl:
        st.subheader("🎮 Exploration Controls")

        c1, c2 = st.columns(2)
        with c1:
            if st.button("🎲 Generate New Planet", use_container_width=True):
                new_seed = int(np.random.randint(1, 999999))
                st.session_state.obs, _ = env.reset(seed=new_seed)
                st.session_state.step_history = []
                st.rerun()

        with c2:
            if st.button("🤖 AI Agent Step", use_container_width=True, type="primary"):
                if not env.episode_finished:
                    if "PPO" in agent_choice and "ppo" in models:
                        action, _, _ = models["ppo"].select_action(st.session_state.obs, evaluate=True)
                    elif "dqn" in models:
                        action = models["dqn"].select_action(st.session_state.obs, evaluate=True)
                    else:
                        action = 4

                    next_obs, reward, term, trunc, info = env.step(action)
                    st.session_state.obs = next_obs
                    st.session_state.step_history.append(info)
                    st.rerun()

        st.markdown("##### Manual Sensor Scanners")
        cols = st.columns(2)
        for i in range(4):
            with cols[i % 2]:
                cost = SENSOR_ENERGY_COSTS[i]
                disabled = env.episode_finished or env.energy < cost
                if st.button(f"{ACTION_NAMES[i]} (-{cost:.1f} MJ)", key=f"scan_{i}", disabled=disabled, use_container_width=True):
                    next_obs, reward, term, trunc, info = env.step(i)
                    st.session_state.obs = next_obs
                    st.session_state.step_history.append(info)
                    st.rerun()

        if st.button("⚡ Collapse State (Lock In Biome Prediction)", key="collapse_btn", disabled=env.episode_finished, use_container_width=True):
            next_obs, reward, term, trunc, info = env.step(4)
            st.session_state.obs = next_obs
            st.session_state.step_history.append(info)
            st.rerun()

        st.markdown("---")
        # Telemetry metrics
        m1, m2, m3 = st.columns(3)
        m1.metric("⚡ Energy Remaining", f"{max(0.0, env.energy):.1f} / {env.starting_energy:.0f} MJ")
        m2.metric("🔢 Actions Taken", f"{env.steps} / {env.max_steps}")
        m3.metric("📉 Shannon Entropy", f"{env._calculate_entropy():.2f} bits")

        # Status alert
        if env.has_collapsed:
            pred_b = int(np.argmax(env.belief))
            is_correct = (pred_b == env.hidden_biome)
            if is_correct:
                st.success(f"🎉 **MISSION SUCCESS!** Planet collapsed to **{BIOME_NAMES[pred_b]}**. Ground truth identified accurately!")
            else:
                st.error(f"❌ **MISSION FAILED!** Agent predicted **{BIOME_NAMES[pred_b]}**, but true biome was **{BIOME_NAMES[env.hidden_biome]}**.")
        elif env.episode_finished:
            st.warning("⚠️ Mission ended: Budget or step limit exhausted.")

    with col_viz:
        st.subheader("📊 Real-Time Planetary Belief Distribution")

        # Belief Bar Chart
        colors_map = {
            "Forest": "#2ca02c",
            "Frozen": "#74c0fc",
            "Ocean": "#1c7ed6",
            "Volcanic": "#f03e3e"
        }
        df_belief = pd.DataFrame({
            "Biome": BIOME_NAMES,
            "Probability": env.belief,
            "Color": [colors_map[b] for b in BIOME_NAMES]
        })

        fig_belief = px.bar(
            df_belief, x="Biome", y="Probability", color="Biome",
            color_discrete_map=colors_map,
            range_y=[0, 1.05],
            text=df_belief["Probability"].apply(lambda p: f"{p * 100:.1f}%")
        )
        fig_belief.update_layout(
            height=280,
            margin=dict(l=20, r=20, t=30, b=20),
            paper_bgcolor="rgba(0,0,0,0)",
            plot_bgcolor="rgba(0,0,0,0)",
            showlegend=False
        )
        st.plotly_chart(fig_belief, use_container_width=True)

        # Scanner Readings Table
        st.markdown("##### 📡 Acquired Sensor Telemetry")
        readings_df = pd.DataFrame({
            "Sensor": SENSOR_NAMES,
            "Cost (MJ)": SENSOR_ENERGY_COSTS,
            "Observed Reading": [f"{r:.3f}" if r >= 0 else "Not Scanned" for r in env.readings],
            "Status": ["✅ Measured" if u else "⏳ Pending" for u in env.scans_used]
        })
        st.dataframe(readings_df, use_container_width=True, hide_index=True)


# -------------------------------------------------------------
# TAB 2: Benchmark & Evaluation Results
# -------------------------------------------------------------
with tab2:
    st.header("📊 Comparative Evaluation (1,000 Unseen Test Episodes)")
    st.markdown(
        "Evaluation results comparing Deep Reinforcement Learning (**DQN** & **PPO**) against "
        "Greedy Bayesian Active Sensing, Exhaustive Heuristics, and Random Exploration on 1,000 held-out procedural planet seeds."
    )

    if os.path.exists("artifacts_and_plots/benchmark_results.json"):
        with open("artifacts_and_plots/benchmark_results.json", "r") as f:
            bench_data = json.load(f)

        df_bench = pd.DataFrame(bench_data["summary_table"])
        st.dataframe(df_bench, use_container_width=True, hide_index=True)

        c1, c2 = st.columns(2)
        with c1:
            fig_acc = px.bar(
                df_bench, x="Agent", y="Success Rate (%)", color="Agent",
                title="Identification Success Rate on 1,000 Unseen Planets (%)",
                text="Success Rate (%)"
            )
            fig_acc.update_layout(height=400, showlegend=False, paper_bgcolor="rgba(0,0,0,0)")
            st.plotly_chart(fig_acc, use_container_width=True)

        with c2:
            fig_pareto = px.scatter(
                df_bench, x="Avg Energy (MJ)", y="Success Rate (%)", color="Agent", size=[20]*len(df_bench),
                text="Agent", title="Pareto Frontier: Accuracy vs Energy Consumed"
            )
            fig_pareto.update_traces(textposition="top center")
            fig_pareto.update_layout(height=400, showlegend=False, paper_bgcolor="rgba(0,0,0,0)")
            st.plotly_chart(fig_pareto, use_container_width=True)

        # Statistical significance
        st.subheader("🔬 Statistical Significance (Student's t-test)")
        stats_info = bench_data.get("statistical_tests", {})
        st.markdown(f"""
        - **PPO vs. Random Exploration**: $t = {stats_info.get('PPO_vs_Random', {}).get('t_statistic', 0.0):.2f}$, $p = {stats_info.get('PPO_vs_Random', {}).get('p_value', 0.0):.2e}$ (Statistically Significant, $p < 0.001$)
        - **PPO vs. Exhaustive Scan-All**: $t = {stats_info.get('PPO_vs_ScanAll', {}).get('t_statistic', 0.0):.2f}$, $p = {stats_info.get('PPO_vs_ScanAll', {}).get('p_value', 0.0):.2e}$ (Higher efficiency & reward)
        - **DQN vs. Random Exploration**: $t = {stats_info.get('DQN_vs_Random', {}).get('t_statistic', 0.0):.2f}$, $p = {stats_info.get('DQN_vs_Random', {}).get('p_value', 0.0):.2e}$
        """)
    else:
        st.info("Run `python ml_core/train_and_evaluate.py` to generate and display the complete benchmark results.")


# -------------------------------------------------------------
# TAB 3: Supervised Classifier
# -------------------------------------------------------------
with tab3:
    st.header("🧠 Supervised Planet Biome Classifier")
    st.markdown("Test the Deep Neural Network classifier on custom noisy sensor inputs.")

    c_inputs, c_output = st.columns([1, 1.2])

    with c_inputs:
        st.subheader("📡 Input Sensor Values")
        spec = st.slider("Spectral Reflectance", 0.0, 1.0, 0.85, 0.01)
        therm = st.slider("Thermal Infrared", 0.0, 1.0, 0.48, 0.01)
        grav = st.slider("Gravity Density", 0.0, 1.0, 0.38, 0.01)
        bio = st.slider("Biosignature Markers", 0.0, 1.0, 0.88, 0.01)

        include_mask = st.checkbox("Simulate Partial Scanning (Mask unmeasured sensors)", value=False)
        mask_inputs = [True, True, True, True]
        if include_mask:
            m_cols = st.columns(4)
            for i, name in enumerate(SENSOR_NAMES):
                mask_inputs[i] = m_cols[i].checkbox(name, value=True)

    with c_output:
        st.subheader("🎯 Model Prediction")
        readings_arr = np.array([spec, therm, grav, bio], dtype=np.float32)
        masks_arr = np.array([1.0 if mask_inputs[i] else 0.0 for i in range(4)], dtype=np.float32)
        for i in range(4):
            if not mask_inputs[i]:
                readings_arr[i] = -1.0

        feat = np.concatenate([readings_arr, masks_arr]).astype(np.float32)

        if "classifier" in models:
            probs = models["classifier"].predict_proba(torch.tensor(feat).unsqueeze(0))[0]
            top_b = int(np.argmax(probs))

            df_probs = pd.DataFrame({"Biome": BIOME_NAMES, "Probability": probs})
            fig_p = px.bar(df_probs, x="Biome", y="Probability", color="Biome", range_y=[0, 1.05])
            fig_p.update_layout(height=300, paper_bgcolor="rgba(0,0,0,0)")
            st.plotly_chart(fig_p, use_container_width=True)

            st.success(f"Predicted Biome: **{BIOME_NAMES[top_b]}** ({probs[top_b]*100:.1f}% confidence)")
        else:
            st.warning("Classifier weights not found. Train the model first.")


# -------------------------------------------------------------
# TAB 4: Anomaly Detector
# -------------------------------------------------------------
with tab4:
    st.header("🌀 Quantum Rift & Exotic Anomaly Detector")
    st.markdown("Unsupervised Deep Autoencoder detecting non-standard physical signatures (spatial singularities, alien constructs).")

    ca1, ca2 = st.columns(2)
    with ca1:
        st.subheader("Simulate Planetary Sensor Signature")
        preset = st.selectbox("Choose Preset", ["Standard Forest World", "Standard Volcanic World", "Exotic Quantum Rift (Anomaly)", "Inverted Physics Singularity (Anomaly)"])
        if preset == "Standard Forest World":
            sig = [0.85, 0.48, 0.38, 0.88]
        elif preset == "Standard Volcanic World":
            sig = [0.42, 0.91, 0.81, 0.09]
        elif preset == "Exotic Quantum Rift (Anomaly)":
            sig = [0.95, 0.98, 0.99, 0.01]
        else:
            sig = [0.92, 0.95, 0.10, 0.96]

        s_spec = st.slider("Spectral", 0.0, 1.0, sig[0], 0.01, key="anom_s1")
        s_therm = st.slider("Thermal", 0.0, 1.0, sig[1], 0.01, key="anom_s2")
        s_grav = st.slider("Gravity", 0.0, 1.0, sig[2], 0.01, key="anom_s3")
        s_bio = st.slider("Biosignature", 0.0, 1.0, sig[3], 0.01, key="anom_s4")

    with ca2:
        st.subheader("Autoencoder Reconstruction & Anomaly Score")
        input_sig = np.array([s_spec, s_therm, s_grav, s_bio], dtype=np.float32)

        if "autoencoder" in models:
            rec_error = float(models["autoencoder"].reconstruction_error(torch.tensor(input_sig).unsqueeze(0))[0])
            st.metric("Reconstruction MSE Loss", f"{rec_error:.4f}")

            threshold = 0.08
            if rec_error > threshold:
                st.error(f"🚨 **QUANTUM ANOMALY DETECTED!** Reconstruction error exceeds anomaly threshold ({threshold}).")
            else:
                st.success("✅ **STANDARD PLANET**: Reconstructed with high physical fidelity.")
        else:
            st.info("Autoencoder weights not loaded.")


# -------------------------------------------------------------
# TAB 5: Mathematical Formulation
# -------------------------------------------------------------
with tab5:
    st.header("📑 Mathematical & Theoretical Formulation")
    st.markdown(r"""
    ### 1. Bayesian Likelihood Updating
    For noisy scanner reading $z_k \sim \mathcal{N}(\mu_{b,k}, \sigma^2)$, the posterior belief is updated via Bayes' Rule:
    $$P(b \mid z_k) = \\frac{P(b) \\cdot \\exp\\left( -\\frac{(z_k - \\mu_{b,k})^2}{2\\sigma^2} \\right)}{\\sum_{b'=1}^4 P(b') \\cdot \\exp\\left( -\\frac{(z_k - \\mu_{b',k})^2}{2\\sigma^2} \\right)}$$

    ### 2. Shannon Entropy & Information Gain
    $$H(b) = -\\sum_{i=1}^4 P(b_i) \\log_2 P(b_i)$$
    $$\\Delta H = H(b_{t}) - H(b_{t+1})$$

    ### 3. Reinforcement Learning Objective (PPO Clipped Surrogate)
    $$L^{\\text{CLIP}}(\\theta) = \\hat{\\mathbb{E}}_t \\left[ \\min(r_t(\\theta)\\hat{A}_t, \\text{clip}(r_t(\\theta), 1-\\epsilon, 1+\\epsilon)\\hat{A}_t) \\right]$$
    """)

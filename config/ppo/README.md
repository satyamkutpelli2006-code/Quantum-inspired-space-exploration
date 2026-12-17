# QuantumVerse PPO training status

The Unity environment is prepared for Unity ML-Agents PPO training, but no PPO model has been
trained or assigned to the Player. The behavior name is `QuantumVerseExplorationPPO`, with a
17-value vector observation and one discrete action branch containing 8 actions.

During ordinary Play Mode the existing human-controlled game remains active. Number keys 1-8
exercise the eight high-level environment actions for debugging. Automatic decisions are requested
only while an ML-Agents Python trainer is connected.

Training requires the Python package version paired with `com.unity.ml-agents@4.0.0` and uses:

```text
mlagents-learn config/ppo/QuantumVersePPO.yaml --run-id=QuantumVersePPO_v1
```

Then press Play in Unity. A trained model should only be reported after that run produces and
evaluates a model artifact.

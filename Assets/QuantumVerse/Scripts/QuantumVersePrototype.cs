using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuantumVerse
{
    /// <summary>
    /// First ML-oriented QuantumVerse prototype.
    /// A hidden planet biome produces noisy scanner observations. A tabular Q-learning
    /// agent learns which scanner to use and when to collapse its exploration mission.
    /// </summary>
    public sealed class QuantumVersePrototype : MonoBehaviour
    {
        private const int BiomeCount = 4;
        private const int ActionCount = 5;
        private const int CollapseAction = 4;
        private const float StartingEnergy = 24f;
        private const int MaximumSteps = 8;

        private static readonly string[] BiomeNames = { "Forest", "Frozen", "Ocean", "Volcanic" };
        private static readonly string[] ActionNames =
        {
            "Spectral scan", "Thermal scan", "Gravity scan", "Biosignature scan", "Collapse state"
        };

        // Rows are hidden biomes; columns are Spectral, Thermal, Gravity, Biosignature.
        private static readonly float[,] SensorMeans =
        {
            { 0.85f, 0.48f, 0.38f, 0.88f },
            { 0.30f, 0.14f, 0.48f, 0.18f },
            { 0.63f, 0.44f, 0.66f, 0.72f },
            { 0.42f, 0.91f, 0.81f, 0.09f }
        };

        private readonly System.Random random = new System.Random(20260921);
        private readonly float[,] qValues = new float[240, ActionCount];
        private readonly List<float> trainingRewards = new List<float>();

        private readonly float[] belief = new float[BiomeCount];
        private readonly float[] readings = new float[CollapseAction];
        private readonly bool[] scansUsed = new bool[CollapseAction];

        private int hiddenBiome;
        private int steps;
        private float energy;
        private float episodeReward;
        private float latestInformationGain;
        private bool episodeFinished;
        private bool hasCollapsed;
        private string latestEvent = "Mission initialized. The planet is in a quantum-inspired superposition.";
        private string latestAgentDecision = "Waiting for training.";

        private int trainingEpisodes;
        private float averageTrainingReward;
        private EvaluationResult learnedResult;
        private EvaluationResult randomResult;
        private EvaluationResult heuristicResult;

        private GameObject planetVisual;
        private Material planetMaterial;
        private GUIStyle titleStyle;
        private GUIStyle panelTitleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;
        private GUIStyle buttonStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // Keep the original ML lab isolated to its prototype scene. The playable
            // surface scene has its own camera, lighting, player, and world objects.
            if (!string.Equals(SceneManager.GetActiveScene().name, "SampleScene", StringComparison.Ordinal))
            {
                return;
            }

            if (FindFirstObjectByType<QuantumVersePrototype>() != null)
            {
                return;
            }

            var root = new GameObject("QuantumVerse ML Prototype");
            root.AddComponent<QuantumVersePrototype>();
            DontDestroyOnLoad(root);
        }

        private void Start()
        {
            ConfigureScene();
            ResetEpisode(true);
        }

        private void Update()
        {
            if (planetVisual != null)
            {
                planetVisual.transform.Rotate(0f, 7f * Time.deltaTime, 0f, Space.World);
            }
        }

        private void ConfigureScene()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                var cameraObject = new GameObject("QuantumVerse Camera");
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
            }

            camera.transform.position = new Vector3(0f, 0.1f, -11f);
            camera.transform.LookAt(new Vector3(0f, 0f, 2.25f));
            camera.backgroundColor = new Color(0.01f, 0.018f, 0.06f);
            camera.clearFlags = CameraClearFlags.SolidColor;

            if (FindFirstObjectByType<Light>() == null)
            {
                var lightObject = new GameObject("QuantumVerse Key Light");
                var keyLight = lightObject.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                keyLight.intensity = 1.5f;
                lightObject.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
            }

            planetVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            planetVisual.name = "Kepler-Superposition-01";
            planetVisual.transform.position = new Vector3(0f, 0f, 2.25f);
            planetVisual.transform.localScale = Vector3.one * 3.6f;

            var renderer = planetVisual.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            planetMaterial = new Material(shader);
            renderer.material = planetMaterial;
            SetPlanetColour(new Color(0.45f, 0.20f, 0.85f));
        }

        private void ResetEpisode(bool firstEpisode = false)
        {
            hiddenBiome = random.Next(BiomeCount);
            belief[0] = 0.35f;
            belief[1] = 0.25f;
            belief[2] = 0.20f;
            belief[3] = 0.20f;

            for (var i = 0; i < CollapseAction; i++)
            {
                readings[i] = -1f;
                scansUsed[i] = false;
            }

            steps = 0;
            energy = StartingEnergy;
            episodeReward = 0f;
            latestInformationGain = 0f;
            episodeFinished = false;
            hasCollapsed = false;
            latestEvent = firstEpisode
                ? "New mission: scan the unknown planet or train the exploration policy."
                : "New seeded planet generated. Its true biome is hidden from the agent.";
            latestAgentDecision = "Awaiting an exploration action.";
            SetPlanetColour(new Color(0.45f, 0.20f, 0.85f));
        }

        private StepResult ApplyAction(int action)
        {
            if (episodeFinished)
            {
                return new StepResult(0f, true);
            }

            var entropyBefore = Entropy();
            float reward;

            if (action == CollapseAction)
            {
                var predictedBiome = ArgMax(belief);
                var correct = predictedBiome == hiddenBiome;
                reward = correct ? 30f : -15f;
                reward += Mathf.Clamp((1f - entropyBefore / 2f) * 4f, 0f, 4f);
                episodeFinished = true;
                hasCollapsed = true;
                latestInformationGain = 0f;
                latestEvent = correct
                    ? "Collapse successful: the agent identified the planet correctly."
                    : "Collapse complete: the evidence was insufficient or misleading.";
                SetPlanetColour(BiomeColour(hiddenBiome));
            }
            else
            {
                var reading = Mathf.Clamp01(SensorMeans[hiddenBiome, action] + Gaussian() * 0.14f);
                readings[action] = reading;
                scansUsed[action] = true;
                UpdateBeliefFromReading(action, reading);
                latestInformationGain = Mathf.Max(0f, entropyBefore - Entropy());
                reward = latestInformationGain * 10f - 1.1f;
                energy -= 2.4f;
                latestEvent = $"{ActionNames[action]} returned {reading:0.00}; uncertainty changed by {latestInformationGain:0.00} bits.";
            }

            steps++;
            if (!episodeFinished && (energy <= 0f || steps >= MaximumSteps))
            {
                episodeFinished = true;
                reward -= 12f;
                latestEvent = energy <= 0f
                    ? "Mission failed: the exploration budget was exhausted."
                    : "Mission ended: the action budget was exhausted.";
            }

            episodeReward += reward;
            return new StepResult(reward, episodeFinished);
        }

        private void UpdateBeliefFromReading(int sensor, float reading)
        {
            var total = 0f;
            const float sigma = 0.14f;

            for (var biome = 0; biome < BiomeCount; biome++)
            {
                var difference = reading - SensorMeans[biome, sensor];
                var likelihood = Mathf.Exp(-(difference * difference) / (2f * sigma * sigma));
                belief[biome] *= likelihood;
                total += belief[biome];
            }

            for (var biome = 0; biome < BiomeCount; biome++)
            {
                belief[biome] = total > 0.0001f ? belief[biome] / total : 1f / BiomeCount;
            }
        }

        private void Train(int episodes)
        {
            const float learningRate = 0.16f;
            const float discount = 0.93f;
            const float explorationRate = 0.22f;

            var rewardSum = 0f;
            for (var episode = 0; episode < episodes; episode++)
            {
                ResetEpisode();
                while (!episodeFinished)
                {
                    var state = EncodeState();
                    var action = ChooseLearningAction(state, explorationRate);
                    var step = ApplyAction(action);
                    var nextBest = step.Done ? 0f : MaxQ(EncodeState());
                    qValues[state, action] += learningRate * (step.Reward + discount * nextBest - qValues[state, action]);
                }

                rewardSum += episodeReward;
                trainingRewards.Add(episodeReward);
            }

            trainingEpisodes += episodes;
            averageTrainingReward = rewardSum / episodes;
            latestAgentDecision = $"Q-learning completed {episodes:N0} new training episodes.";
            ResetEpisode();
        }

        private void CompareAgents(int episodes)
        {
            learnedResult = Evaluate(AgentMode.Learned, episodes);
            randomResult = Evaluate(AgentMode.Random, episodes);
            heuristicResult = Evaluate(AgentMode.Heuristic, episodes);
            latestAgentDecision = $"Evaluation completed on {episodes:N0} fresh planet episodes.";
            ResetEpisode();
        }

        private EvaluationResult Evaluate(AgentMode mode, int episodes)
        {
            var successes = 0;
            var rewardSum = 0f;
            var stepSum = 0f;
            var energySum = 0f;

            for (var episode = 0; episode < episodes; episode++)
            {
                ResetEpisode();
                while (!episodeFinished)
                {
                    var action = mode switch
                    {
                        AgentMode.Learned => ChooseLearningAction(EncodeState(), 0f),
                        AgentMode.Random => random.Next(ActionCount),
                        _ => ChooseHeuristicAction()
                    };
                    ApplyAction(action);
                }

                if (hasCollapsed && ArgMax(belief) == hiddenBiome)
                {
                    successes++;
                }

                rewardSum += episodeReward;
                stepSum += steps;
                energySum += StartingEnergy - energy;
            }

            return new EvaluationResult(
                successes * 100f / episodes,
                rewardSum / episodes,
                stepSum / episodes,
                energySum / episodes);
        }

        private int ChooseLearningAction(int state, float epsilon)
        {
            if (steps >= 5 || energy <= 3f)
            {
                return CollapseAction;
            }

            if (random.NextDouble() < epsilon)
            {
                return random.Next(ActionCount);
            }

            var bestAction = 0;
            var bestValue = qValues[state, 0];
            for (var action = 1; action < ActionCount; action++)
            {
                if (qValues[state, action] > bestValue)
                {
                    bestValue = qValues[state, action];
                    bestAction = action;
                }
            }

            return bestAction;
        }

        private int ChooseHeuristicAction()
        {
            for (var action = 0; action < CollapseAction; action++)
            {
                if (!scansUsed[action])
                {
                    return action;
                }
            }

            return CollapseAction;
        }

        private int EncodeState()
        {
            var topBiome = ArgMax(belief);
            var entropyBucket = Mathf.Clamp(Mathf.FloorToInt(Entropy() / 2f * 4f), 0, 3);
            var energyBucket = energy > 15f ? 2 : energy > 7f ? 1 : 0;
            var scanBucket = Mathf.Clamp(steps, 0, 4);
            return (((topBiome * 4 + entropyBucket) * 3 + energyBucket) * 5 + scanBucket);
        }

        private float Entropy()
        {
            var entropy = 0f;
            for (var biome = 0; biome < BiomeCount; biome++)
            {
                if (belief[biome] > 0.0001f)
                {
                    entropy -= belief[biome] * Mathf.Log(belief[biome], 2f);
                }
            }

            return entropy;
        }

        private float MaxQ(int state)
        {
            var maximum = qValues[state, 0];
            for (var action = 1; action < ActionCount; action++)
            {
                maximum = Mathf.Max(maximum, qValues[state, action]);
            }

            return maximum;
        }

        private float Gaussian()
        {
            var u1 = Mathf.Max(0.0001f, (float)random.NextDouble());
            var u2 = (float)random.NextDouble();
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }

        private static int ArgMax(float[] values)
        {
            var index = 0;
            for (var i = 1; i < values.Length; i++)
            {
                if (values[i] > values[index])
                {
                    index = i;
                }
            }

            return index;
        }

        private void SetPlanetColour(Color colour)
        {
            if (planetMaterial == null)
            {
                return;
            }

            planetMaterial.color = colour;
            planetMaterial.SetColor("_BaseColor", colour);
            planetMaterial.SetColor("_EmissionColor", colour * 0.12f);
        }

        private static Color BiomeColour(int biome)
        {
            return biome switch
            {
                0 => new Color(0.13f, 0.55f, 0.24f),
                1 => new Color(0.53f, 0.80f, 0.96f),
                2 => new Color(0.07f, 0.38f, 0.80f),
                _ => new Color(0.87f, 0.22f, 0.05f)
            };
        }

        private void BuildStyles()
        {
            if (titleStyle != null)
            {
                return;
            }

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 25,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.74f, 0.86f, 1f) }
            };
            panelTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.50f, 0.84f, 1f) }
            };
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.88f, 0.92f, 1f) }
            };
            smallStyle = new GUIStyle(bodyStyle) { fontSize = 11 };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                fixedHeight = 30
            };
        }

        private void OnGUI()
        {
            BuildStyles();
            var scale = Mathf.Clamp(Screen.width / 1500f, 0.72f, 1f);
            var originalMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);

            DrawHeader();
            DrawBeliefPanel();
            DrawControlPanel();
            DrawMetricsPanel();

            GUI.matrix = originalMatrix;
        }

        private void DrawHeader()
        {
            GUI.Box(new Rect(24f, 18f, 1100f, 70f), string.Empty);
            GUI.Label(new Rect(44f, 27f, 700f, 32f), "QUANTUMVERSE  |  ML EXPLORATION LAB", titleStyle);
            GUI.Label(new Rect(46f, 58f, 850f, 22f),
                "Hidden-state exploration • Bayesian belief update • entropy reduction • tabular Q-learning", smallStyle);
        }

        private void DrawBeliefPanel()
        {
            const float x = 24f;
            const float y = 108f;
            GUI.Box(new Rect(x, y, 352f, 390f), string.Empty);
            GUI.Label(new Rect(x + 18f, y + 15f, 300f, 25f), "Planetary belief state", panelTitleStyle);
            GUI.Label(new Rect(x + 18f, y + 47f, 300f, 20f), "Target: KEPLER-SUPERPOSITION-01", smallStyle);
            GUI.Label(new Rect(x + 18f, y + 70f, 300f, 20f), $"Entropy: {Entropy():0.00} bits", bodyStyle);
            GUI.Label(new Rect(x + 18f, y + 94f, 300f, 20f), $"Energy: {Mathf.Max(0f, energy):0.0} / {StartingEnergy:0}", bodyStyle);
            GUI.Label(new Rect(x + 18f, y + 118f, 300f, 20f), $"Mission actions: {steps} / {MaximumSteps}", bodyStyle);

            for (var biome = 0; biome < BiomeCount; biome++)
            {
                var rowY = y + 155f + biome * 43f;
                GUI.Label(new Rect(x + 18f, rowY, 95f, 20f), BiomeNames[biome], smallStyle);
                var oldColor = GUI.backgroundColor;
                GUI.backgroundColor = BiomeColour(biome);
                GUI.Box(new Rect(x + 112f, rowY + 2f, belief[biome] * 190f, 16f), string.Empty);
                GUI.backgroundColor = oldColor;
                GUI.Label(new Rect(x + 310f, rowY, 45f, 20f), $"{belief[biome] * 100f:0}%", smallStyle);
            }

            var status = hasCollapsed
                ? $"Observed state: {BiomeNames[hiddenBiome]}"
                : "True biome remains hidden from the agent.";
            GUI.Label(new Rect(x + 18f, y + 338f, 315f, 40f), status, bodyStyle);
        }

        private void DrawControlPanel()
        {
            const float x = 748f;
            const float y = 108f;
            GUI.Box(new Rect(x, y, 376f, 390f), string.Empty);
            GUI.Label(new Rect(x + 18f, y + 15f, 320f, 25f), "Exploration controls", panelTitleStyle);

            for (var action = 0; action < CollapseAction; action++)
            {
                if (GUI.Button(new Rect(x + 18f, y + 52f + action * 36f, 160f, 30f), ActionNames[action], buttonStyle))
                {
                    ApplyAction(action);
                }
                var readingText = readings[action] < 0f ? "not scanned" : readings[action].ToString("0.00");
                GUI.Label(new Rect(x + 190f, y + 58f + action * 36f, 155f, 20f), readingText, smallStyle);
            }

            if (GUI.Button(new Rect(x + 18f, y + 202f, 160f, 30f), "Collapse state", buttonStyle))
            {
                ApplyAction(CollapseAction);
            }
            if (GUI.Button(new Rect(x + 198f, y + 202f, 160f, 30f), "New planet", buttonStyle))
            {
                ResetEpisode();
            }

            if (GUI.Button(new Rect(x + 18f, y + 246f, 160f, 30f), "Agent takes next step", buttonStyle))
            {
                var action = ChooseLearningAction(EncodeState(), 0f);
                latestAgentDecision = $"Policy selected: {ActionNames[action]}.";
                ApplyAction(action);
            }
            if (GUI.Button(new Rect(x + 198f, y + 246f, 160f, 30f), "Train 2,000 episodes", buttonStyle))
            {
                Train(2000);
            }

            if (GUI.Button(new Rect(x + 18f, y + 290f, 340f, 30f), "Compare learned vs. random vs. heuristic (250 episodes)", buttonStyle))
            {
                CompareAgents(250);
            }

            GUI.Label(new Rect(x + 18f, y + 333f, 335f, 44f), latestAgentDecision, smallStyle);
        }

        private void DrawMetricsPanel()
        {
            const float x = 24f;
            const float y = 514f;
            GUI.Box(new Rect(x, y, 1100f, 180f), string.Empty);
            GUI.Label(new Rect(x + 18f, y + 14f, 600f, 25f), "Training and evaluation telemetry", panelTitleStyle);
            GUI.Label(new Rect(x + 18f, y + 45f, 505f, 40f), latestEvent, bodyStyle);
            GUI.Label(new Rect(x + 548f, y + 47f, 500f, 20f), $"Training episodes: {trainingEpisodes:N0}", bodyStyle);
            GUI.Label(new Rect(x + 548f, y + 71f, 500f, 20f), $"Latest training-batch reward: {averageTrainingReward:0.00}", bodyStyle);
            GUI.Label(new Rect(x + 548f, y + 95f, 500f, 20f), $"Current mission reward: {episodeReward:0.00}", bodyStyle);
            GUI.Label(new Rect(x + 548f, y + 119f, 500f, 20f), $"Last information gain: {latestInformationGain:0.00} bits", bodyStyle);

            DrawResultRow("Learned Q-policy", learnedResult, x + 18f, y + 102f, new Color(0.30f, 0.92f, 0.70f));
            DrawResultRow("Random baseline", randomResult, x + 18f, y + 126f, new Color(0.96f, 0.48f, 0.48f));
            DrawResultRow("Scan-all heuristic", heuristicResult, x + 18f, y + 150f, new Color(0.55f, 0.72f, 1f));
        }

        private void DrawResultRow(string label, EvaluationResult result, float x, float y, Color colour)
        {
            if (!result.HasValue)
            {
                GUI.Label(new Rect(x, y, 505f, 20f), $"{label}: run the comparison to populate held-out metrics.", smallStyle);
                return;
            }

            var oldColor = GUI.contentColor;
            GUI.contentColor = colour;
            GUI.Label(new Rect(x, y, 500f, 20f),
                $"{label}: success {result.SuccessRate:0.0}% | reward {result.AverageReward:0.0} | steps {result.AverageSteps:0.0} | energy {result.AverageEnergy:0.0}",
                smallStyle);
            GUI.contentColor = oldColor;
        }

        private readonly struct StepResult
        {
            public StepResult(float reward, bool done)
            {
                Reward = reward;
                Done = done;
            }

            public float Reward { get; }
            public bool Done { get; }
        }

        private readonly struct EvaluationResult
        {
            public EvaluationResult(float successRate, float averageReward, float averageSteps, float averageEnergy)
            {
                SuccessRate = successRate;
                AverageReward = averageReward;
                AverageSteps = averageSteps;
                AverageEnergy = averageEnergy;
                HasValue = true;
            }

            public bool HasValue { get; }
            public float SuccessRate { get; }
            public float AverageReward { get; }
            public float AverageSteps { get; }
            public float AverageEnergy { get; }
        }

        private enum AgentMode
        {
            Learned,
            Random,
            Heuristic
        }
    }
}

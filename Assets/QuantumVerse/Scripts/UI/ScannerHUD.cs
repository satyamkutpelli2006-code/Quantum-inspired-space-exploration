using QuantumVerse.Gameplay;
using QuantumVerse.ML;
using UnityEngine;

namespace QuantumVerse.UI
{
    public sealed class ScannerHUD : MonoBehaviour
    {
        [SerializeField] private PlanetScannerController scanner;
        [SerializeField] private UnityEngine.UI.Text scannerText;

        public void Configure(PlanetScannerController targetScanner, UnityEngine.UI.Text targetText)
        {
            scanner = targetScanner;
            scannerText = targetText;
        }

        private void Awake()
        {
            if (scanner == null) scanner = FindFirstObjectByType<PlanetScannerController>();
            if (scannerText == null) scannerText = GetComponentInChildren<UnityEngine.UI.Text>();
        }

        private void Update()
        {
            if (FindFirstObjectByType<QuantumVerseMasterHUD>() != null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas != null) canvas.gameObject.SetActive(false);
                else gameObject.SetActive(false);
                return;
            }

            if (scanner == null || scannerText == null)
            {
                return;
            }

            if (scanner.IsOffline)
            {
                scannerText.text =
                    "<b><color=#FF5A5A>OBSERVATION SCANNER</color></b>\n\n" +
                    "SCANNER OFFLINE — PLAYER DECEASED\n\n" +
                    "NO FURTHER OBSERVATIONS AVAILABLE";
                return;
            }

            if (!scanner.HasScan || scanner.LastPrediction == null)
            {
                scannerText.text =
                    "<b><color=#65E8FF>OBSERVATION SCANNER</color></b>\n\n" +
                    $"{scanner.StatusMessage}\n\n" +
                    "<b>[F] RUN FULL PLANET SCAN</b>\n\n" +
                    "• Random Forest Biome Classifier\n" +
                    "• Isolation Forest Anomaly Detection\n" +
                    "Sensors: Temp, Gravity, Rad, Energy, Pressure, Humidity";
                return;
            }

            var data = scanner.LastObservations;
            var result = scanner.LastPrediction;
            var anom = scanner.LastAnomalyResult;

            var anomSection = string.Empty;
            if (anom != null)
            {
                var anomColor = anom.isAnomaly ? "#FF4444" : "#2DFFA0";
                var anomWord = anom.isAnomaly ? "CRITICAL ANOMALY" : "NORMAL BIOSPHERE";
                anomSection =
                    $"\n\n<b><color=#65E8FF>ISOLATION FOREST ANOMALY DETECTION</color></b>\n" +
                    $"STATUS: <color={anomColor}><b>[{anomWord}]</b></color>\n" +
                    $"ANOMALY SCORE: <b>{anom.anomalyScore:F3}</b> (Threshold: {anom.threshold:F3})\n" +
                    $"DOMINANT FACTOR: {anom.dominantFeature}\n" +
                    $"<i><color=#FFE066>{anom.explanation}</color></i>";
            }

            scannerText.text =
                "<b><color=#65E8FF>RANDOM FOREST BIOME ANALYSIS</color></b>\n\n" +
                $"<b>PREDICTED BIOME: {result.predictedBiome}</b>\n" +
                $"CONFIDENCE: {result.confidence:P0}\n\n" +
                $"FOREST:    {result.Probability(0):P0}\n" +
                $"FROZEN:    {result.Probability(1):P0}\n" +
                $"OCEAN:     {result.Probability(2):P0}\n" +
                $"VOLCANIC:  {result.Probability(3):P0}\n\n" +
                "<b>ENVIRONMENTAL READINGS</b>\n" +
                $"TEMP: {Mathf.Lerp(-120f, 350f, data.temperature):0}°C | " +
                $"GRAV: {Mathf.Lerp(0.1f, 2.5f, data.gravity):0.00}g\n" +
                $"RAD: {data.radiation * 10f:0.1} mSv/h | " +
                $"ATM: {data.atmosphericDensity * 2f:0.00} atm" +
                anomSection +
                "\n\n<b>[F] RE-SCAN ENVIRONMENT</b>";
        }
    }
}

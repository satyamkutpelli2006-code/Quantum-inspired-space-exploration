using UnityEngine;
using QuantumVerse.Exploration;
using QuantumVerse.Planets;
using QuantumVerse.Persistence;
using QuantumVerse.Quantum;

namespace QuantumVerse.UI
{
    /// <summary>Self-contained sci-fi HUD. No prefabs or editor setup required.</summary>
    public class QuantumHUDController : MonoBehaviour
    {
        private SpacecraftController _ship;
        private PlanetScanner _scanner;
        private JsonSaveService _save;
        private Texture2D _pixel;
        private GUIStyle _title, _body, _small, _mono, _center;
        private string _notice = "SYSTEM ONLINE // QUANTUM DRIVE STABLE";
        private float _noticeTime = 3f;
        private readonly Color _cyan = new Color(0.12f, 0.9f, 1f);
        private readonly Color _violet = new Color(0.62f, 0.32f, 1f);
        private readonly Color _green = new Color(0.2f, 1f, 0.5f);

        private void Awake()
        {
            _ship = FindFirstObjectByType<SpacecraftController>();
            _scanner = FindFirstObjectByType<PlanetScanner>();
            _save = FindFirstObjectByType<JsonSaveService>() ?? gameObject.AddComponent<JsonSaveService>();
            if (_scanner != null) _scanner.OnStateCollapsed += OnCollapsed;
        }

        private void OnDestroy()
        {
            if (_scanner != null) _scanner.OnStateCollapsed -= OnCollapsed;
            if (_pixel != null) Destroy(_pixel);
        }

        private void Update()
        {
            if (_noticeTime > 0f) _noticeTime -= Time.deltaTime;
            if (Input.GetKeyDown(KeyCode.L)) Reload();
        }

        private void OnCollapsed(QuantumStateDefinition state)
        {
            if (_scanner != null && _scanner.CurrentTarget != null && _save != null)
            {
                _save.SavePlanet(_scanner.CurrentTarget);
                Notify("WAVE-FUNCTION COLLAPSED // STATE COMMITTED");
            }
        }

        private void Reload()
        {
            if (_scanner == null || _scanner.CurrentTarget == null || _save == null) return;
            Notify(_save.LoadAndApplyPlanet(_scanner.CurrentTarget) ? "ARCHIVED STATE RESTORED" : "NO ARCHIVED STATE FOUND");
        }

        private void Notify(string text) { _notice = text; _noticeTime = 3.5f; }

        private void Init()
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1);
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _body = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            _mono = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            _center = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        }

        private void OnGUI()
        {
            if (PlanetaryExpeditionController.Instance != null && PlanetaryExpeditionController.Instance.IsOnSurface)
                return;

            Init();
            DrawTopBar(); DrawMission(); DrawFlight(); DrawTarget(); DrawCrosshair(); DrawNotice(); DrawControls(); DrawLandingAlert();
        }

        private void DrawTopBar()
        {
            Fill(new Rect(0, 0, Screen.width, 44), new Color(0.01f, 0.02f, 0.055f, 0.94f));
            Fill(new Rect(0, 43, Screen.width, 1), _cyan);
            Text(new Rect(22, 8, 260, 28), "Q U A N T U M V E R S E", _title, _cyan);
            Text(new Rect(Screen.width - 290, 12, 270, 20), "DEEP-SPACE EXPLORATION // ONLINE", _small, new Color(0.5f, 0.7f, 0.85f));
        }

        private void DrawMission()
        {
            Rect r = new Rect(20, 62, 305, 160); Panel(r, "ACTIVE EXPEDITION", _violet);
            Text(new Rect(r.x + 15, r.y + 38, 275, 20), "01 // OBSERVE & LAND", _mono, Color.white);
            Text(new Rect(r.x + 15, r.y + 60, 275, 18), "▣ Acquire planetary target", _small, _scanner != null && _scanner.HasTarget ? _green : Color.gray);
            Text(new Rect(r.x + 15, r.y + 78, 275, 18), "▣ Perform multi-spectrum scan [F]", _small, _scanner != null && _scanner.ScanProgress > 0.05f ? _green : Color.gray);
            Text(new Rect(r.x + 15, r.y + 96, 275, 18), "▣ Collapse wave-function [Enter]", _small, _scanner != null && _scanner.CurrentTarget != null && _scanner.CurrentTarget.QuantumController.IsCollapsed ? _green : Color.gray);
            Text(new Rect(r.x + 15, r.y + 114, 275, 18), "▣ Land on planetary surface [E]", _small, _scanner != null && _scanner.HasTarget && _scanner.CurrentTarget.QuantumController.IsCollapsed ? _cyan : Color.gray);
            Text(new Rect(r.x + 15, r.y + 132, 275, 18), "▣ Explore surface & survive [Weapons 1-6]", _small, new Color(0.6f, 0.75f, 0.85f));
        }

        private void DrawFlight()
        {
            float speed = _ship != null ? _ship.CurrentSpeed : 0f;
            float max = _ship != null ? Mathf.Max(1f, _ship.MaxSpeed) : 100f;
            Rect r = new Rect(20, Screen.height - 160, 305, 130); Panel(r, "SPACECRAFT // AURORA-01", _cyan);
            Text(new Rect(r.x + 15, r.y + 42, 270, 22), $"VELOCITY   {speed:000.0} m/s", _mono, Color.white);
            Text(new Rect(r.x + 15, r.y + 68, 270, 20), $"THRUST     {Mathf.Clamp01(speed / max) * 100f:000}%", _small, new Color(0.65f, 0.8f, 0.9f));
            Bar(new Rect(r.x + 15, r.y + 91, 270, 9), speed / max, _cyan);
            Text(new Rect(r.x + 15, r.y + 107, 275, 18), "WASD / SPACE / CTRL • SHIFT BOOST", _small, new Color(0.5f, 0.65f, 0.75f));
        }

        private void DrawTarget()
        {
            Rect r = new Rect(Screen.width - 390, 62, 365, 375);
            if (_scanner == null || !_scanner.HasTarget)
            {
                Panel(r, "LONG-RANGE SCANNER", _violet);
                Text(new Rect(r.x + 16, r.y + 55, 330, 30), "NO QUANTUM SIGNATURE", _mono, new Color(0.7f, 0.75f, 0.85f));
                Text(new Rect(r.x + 16, r.y + 92, 330, 50), "Fly toward the highlighted planet to acquire a target.", _body, new Color(0.45f, 0.5f, 0.6f));
                return;
            }
            PlanetInstance p = _scanner.CurrentTarget; QuantumStateController q = p.QuantumController;
            float dist = _ship != null ? Vector3.Distance(_ship.transform.position, p.transform.position) : 0f;
            Color accent = q.IsCollapsed ? _green : _cyan;
            Panel(r, q.IsCollapsed ? "TARGET // STATE RESOLVED" : "TARGET // SUPERPOSITION", accent);
            Text(new Rect(r.x + 16, r.y + 42, 335, 28), p.PlanetName, _title, Color.white);
            Text(new Rect(r.x + 16, r.y + 70, 335, 18), $"{p.PlanetId} • RANGE {dist:000}m • SEED {p.Seed}", _small, new Color(0.55f, 0.7f, 0.8f));

            if (q.IsCollapsed)
            {
                QuantumStateDefinition s = q.CollapsedState;
                Text(new Rect(r.x + 16, r.y + 104, 335, 24), "WAVE-FUNCTION COLLAPSED", _mono, _green);
                Text(new Rect(r.x + 16, r.y + 130, 335, 26), s != null ? s.DisplayName.ToUpperInvariant() : "UNKNOWN", _title, s != null ? s.ThemeColor : _green);
                Text(new Rect(r.x + 16, r.y + 160, 330, 48), s != null ? s.Description : "Environment resolved.", _body, new Color(0.7f, 0.78f, 0.85f));
                Text(new Rect(r.x + 16, r.y + 218, 330, 24), "DATA ARCHIVE: COMMITTED", _small, new Color(0.45f, 0.9f, 0.65f));

                Fill(new Rect(r.x + 16, r.y + 252, 330, 42), new Color(0.04f, 0.15f, 0.22f, 0.9f));
                Fill(new Rect(r.x + 16, r.y + 252, 330, 2), _cyan);
                Text(new Rect(r.x + 16, r.y + 260, 330, 26), "→ PRESS [E] TO INITIATE LANDING", _center, _cyan);

                Text(new Rect(r.x + 16, r.y + 308, 330, 35), "[L] RESTORE SAVED STATE\n[Q] RETURNS TO ORBIT WHILE EXPLORING", _small, new Color(0.65f, 0.75f, 0.85f));
                return;
            }

            Text(new Rect(r.x + 16, r.y + 104, 330, 22), $"ENTROPY   {q.CurrentEntropy:F2} bits", _mono, new Color(0.8f, 0.85f, 1f));
            float y = r.y + 136;
            foreach (var e in q.State.Entries)
            {
                Text(new Rect(r.x + 16, y, 125, 20), e.Definition.DisplayName, _small, Color.white);
                Text(new Rect(r.x + 142, y, 55, 20), $"{e.Probability * 100f:00.0}%", _small, e.Definition.ThemeColor);
                Bar(new Rect(r.x + 205, y + 3, 125, 10), e.Probability, e.Definition.ThemeColor); y += 31;
            }
            Bar(new Rect(r.x + 16, r.y + 280, 314, 8), _scanner.ScanProgress, _violet);
            Text(new Rect(r.x + 16, r.y + 298, 335, 18), "HOLD LMB / F  SCAN + MODULATE PROBABILITIES", _small, _cyan);
            Text(new Rect(r.x + 16, r.y + 318, 335, 18), "ENTER / R  COLLAPSE QUANTUM STATE", _small, _green);
            Text(new Rect(r.x + 16, r.y + 338, 335, 18), "E  INITIATE ATMOSPHERIC LANDING", _small, new Color(0.2f, 1f, 0.7f));
        }

        private void DrawLandingAlert()
        {
            if (_scanner != null && _scanner.HasTarget && _ship != null)
            {
                PlanetInstance p = _scanner.CurrentTarget;
                float dist = Vector3.Distance(_ship.transform.position, p.transform.position);
                bool canLand = p.QuantumController.IsCollapsed || _scanner.ScanProgress > 0.05f;

                if (canLand && dist <= 160f)
                {
                    float width = 480f;
                    float x = (Screen.width - width) * 0.5f;
                    float y = Screen.height - 110f;

                    Fill(new Rect(x, y, width, 38), new Color(0.02f, 0.06f, 0.12f, 0.94f));
                    Fill(new Rect(x, y, width, 2), _cyan);
                    Fill(new Rect(x, y + 36, width, 2), _cyan);

                    string txt = p.QuantumController.IsCollapsed
                        ? "▼ LANDING VECTOR ACQUIRED // PRESS [E] TO LAND ON PLANET ▼"
                        : "▼ PLANET SCANNED // PRESS [E] TO COLLAPSE & LAND ON PLANET ▼";

                    Text(new Rect(x, y + 8, width, 24), txt, _center, new Color(0.2f, 1f, 0.6f));
                }
            }
        }

        private void DrawCrosshair()
        {
            float x = Screen.width * .5f, y = Screen.height * .5f;
            Fill(new Rect(x - 12, y, 9, 1), _cyan); Fill(new Rect(x + 3, y, 9, 1), _cyan);
            Fill(new Rect(x, y - 12, 1, 9), _cyan); Fill(new Rect(x, y + 3, 1, 9), _cyan);
            Text(new Rect(x - 70, y + 14, 140, 18), "NAV / SCAN RETICLE", _small, new Color(0.35f, 0.65f, 0.75f));
        }

        private void DrawNotice()
        {
            if (_noticeTime <= 0f) return;
            Rect r = new Rect(Screen.width * .5f - 250, 55, 500, 30); Fill(r, new Color(0.02f, 0.08f, 0.12f, .9f)); Border(r, _cyan, 1); Text(r, _notice, _center, _cyan);
        }

        private void DrawControls()
        {
            Rect r = new Rect(Screen.width * .5f - 240, Screen.height - 48, 480, 28); Fill(r, new Color(0.01f, 0.02f, 0.05f, .78f));
            Text(r, "WASD FLIGHT • MOUSE AIM • SHIFT BOOST • F SCAN • ENTER COLLAPSE • E LAND", _center, new Color(0.55f, 0.7f, 0.8f));
        }

        private void Panel(Rect r, string title, Color accent) { Fill(r, new Color(0.008f, 0.018f, 0.045f, .88f)); Border(r, accent, 1); Fill(new Rect(r.x, r.y, r.width, 3), accent); Text(new Rect(r.x + 15, r.y + 10, r.width - 30, 24), title, _mono, accent); }
        private void Bar(Rect r, float value, Color c) { Fill(r, new Color(.08f, .12f, .2f, .9f)); Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), c); }
        private void Border(Rect r, Color c, float t) { Fill(new Rect(r.x, r.y, r.width, t), c); Fill(new Rect(r.x, r.yMax - t, r.width, t), c); Fill(new Rect(r.x, r.y, t, r.height), c); Fill(new Rect(r.xMax - t, r.y, t, r.height), c); }
        private void Fill(Rect r, Color c) { Color old = GUI.color; GUI.color = c; GUI.DrawTexture(r, _pixel); GUI.color = old; }
        private void Text(Rect r, string s, GUIStyle style, Color c) { Color old = style.normal.textColor; style.normal.textColor = c; GUI.Label(r, s, style); style.normal.textColor = old; }
    }
}

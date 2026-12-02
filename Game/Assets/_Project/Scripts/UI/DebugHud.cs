using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// M1 debug HUD. Deliberately IMGUI so it costs zero art and can be replaced wholesale
    /// once the drift instrument design is settled.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public SimRunner runner;
        public RaceProgress race;

        static readonly Color Cyan = new Color(0.25f, 0.85f, 0.88f);
        static readonly Color Amber = new Color(0.94f, 0.63f, 0.13f);
        static readonly Color Magenta = new Color(0.88f, 0.28f, 0.75f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.45f);

        GUIStyle _label;

        // Strings are rebuilt 10x per second instead of every OnGUI call. OnGUI runs several
        // times per frame (layout + repaint) and interpolation allocates, which produces
        // regular GC spikes — one of the stutter sources.
        float _hudTimer;
        string _lSpeed = "", _lSlip = "", _lTier = "", _lFlow = "", _lBoost = "", _lUlt = "", _lMode = "", _lRace = "";

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();
            if (race == null) race = FindFirstObjectByType<RaceProgress>();
        }

        void Update()
        {
            if (runner == null) return;

            _hudTimer -= Time.unscaledDeltaTime;
            if (_hudTimer > 0f) return;
            _hudTimer = 0.1f;

            PlaneState s = runner.Current;

            _lSpeed = $"<b>SPEED</b>   {s.Speed * 3.6f:0} km/h";
            _lSlip = $"<b>SLIP</b>    {runner.SlipDeg:0}°";
            _lTier = $"<b>TIER</b>    {s.tier}";
            _lFlow = $"<b>FLOW</b>    {s.flow}  (peak {s.peakFlow})";
            _lBoost = "<b>BOOST</b>   " + (s.IsBoosting ? s.boostTimer.ToString("0.00") + "s" : "—");
            _lUlt = $"<b>ULT</b>     {s.ultimateMeter:0}%";
            _lMode = s.pivoting ? "<color=#ffcc44><b>REVERSAL</b></color>"
                                : (s.wasBraking ? "<color=#88ccff><b>BRAKE</b></color>" : "");

            _lRace = race == null
                ? ""
                : $"<b>LAP</b>     {Mathf.Min(race.Lap + 1, race.TotalLaps)}/{race.TotalLaps}" +
                  $"   CP {race.Checkpoint}/{Mathf.Max(1, race.GateCount)}" +
                  (race.Finished ? "   <color=#ffcc44>FINISH</color>" : "");
        }

        static void Fill(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void OnGUI()
        {
            if (runner == null) return;

            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    richText = true
                };
                _label.normal.textColor = Color.white;
            }

            PlaneState s = runner.Current;

            GUILayout.BeginArea(new Rect(16f, 16f, 330f, 320f), GUI.skin.box);

            if (_lRace.Length > 0) GUILayout.Label(_lRace, _label);
            GUILayout.Label(_lSpeed, _label);
            GUILayout.Label(_lSlip, _label);
            GUILayout.Label(_lTier, _label);
            GUILayout.Label(_lFlow, _label);
            GUILayout.Label(_lBoost, _label);
            GUILayout.Label(_lUlt, _label);
            if (_lMode.Length > 0) GUILayout.Label(_lMode, _label);

            GUILayout.Space(8f);

            // Charge bar.
            Rect bar = GUILayoutUtility.GetRect(300f, 16f);
            Fill(bar, new Color(0f, 0f, 0f, 0.55f));

            float maxCharge = runner.profile.tier3Threshold;
            float fill = Mathf.Clamp01(s.charge / maxCharge);
            Fill(new Rect(bar.x, bar.y, bar.width * fill, bar.height), ChargeColor(s.tier));

            for (int i = 1; i <= 3; i++)
            {
                float mx = bar.x + bar.width *
                           Mathf.Clamp01(runner.profile.ThresholdForTier(i) / maxCharge);
                Fill(new Rect(mx, bar.y - 3f, 1f, bar.height + 6f), new Color(1f, 1f, 1f, 0.6f));
            }

            GUILayout.Space(6f);

            // Chain window.
            Rect chain = GUILayoutUtility.GetRect(300f, 6f);
            Fill(chain, new Color(0f, 0f, 0f, 0.55f));
            float chainFrac = Mathf.Clamp01(s.chainTimer /
                (runner.profile.chainWindowMs / 1000f));
            Fill(new Rect(chain.x, chain.y, chain.width * chainFrac, chain.height), Dim);

            GUILayout.Space(8f);
            GUILayout.Label("A/D turn · W/S climb · Shift hard turn · Space brake · R reset", _label);

            GUILayout.EndArea();

            DrawSlipRing();
        }

        /// <summary>
        /// The verification instrument: slip angle around a ring, with the sweet-spot band lit.
        /// If this does not read while looking at the corner, the whole drift design fails.
        /// </summary>
        void DrawSlipRing()
        {
            PlaneState s = runner.Current;
            PlaneProfile p = runner.profile;

            float slip = runner.SlipDeg;
            float min = Mathf.Max(0f, p.sweetPeakDeg - p.sweetWidthDeg);
            float max = p.sweetPeakDeg + p.sweetWidthDeg;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float r = 70f;

            // Ring, drawn as small blocks. 180° maps to the right half; mirrored left for readability.
            // 6° steps, not 3°: half the draw calls for the same readability.
            for (int deg = 0; deg <= 180; deg += 6)
            {
                float rad = deg * Mathf.Deg2Rad;
                bool inSweet = deg >= min && deg <= max;

                Color c = inSweet
                    ? new Color(1f, 1f, 1f, 0.40f)
                    : new Color(1f, 1f, 1f, 0.10f);

                float x = cx + Mathf.Cos(rad) * r;
                float y = cy - Mathf.Sin(rad) * r;
                Fill(new Rect(x - 2f, y - 2f, 4f, 4f), c);
            }

            // Current slip marker on the same arc.
            float a = Mathf.Clamp(slip, 0f, 180f) * Mathf.Deg2Rad;
            float mx = cx + Mathf.Cos(a) * (r + 9f);
            float my = cy - Mathf.Sin(a) * (r + 9f);
            Fill(new Rect(mx - 4f, my - 4f, 8f, 8f), ChargeColor(s.tier));

            // Sweet-spot labels.
            Fill(new Rect(cx + r + 6f, cy - 3f, 26f, 2f), Dim);

            // Boost flash.
            if (s.IsBoosting)
                Fill(new Rect(0f, Screen.height - 4f,
                    Screen.width * Mathf.Clamp01(s.boostTimer / 2.4f), 4f),
                    ChargeColor(Mathf.Max(1, s.tier)));
        }

        static Color ChargeColor(int tier) => tier switch
        {
            0 => new Color(1f, 1f, 1f, 0.7f),
            1 => Cyan,
            2 => Amber,
            3 => Magenta,
            _ => Color.white
        };
    }
}

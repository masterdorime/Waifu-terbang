using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// M1 debug HUD. IMGUI so it costs zero art.
    /// <para>Uses explicit rects rather than GUILayout: a GUILayout area silently clips its
    /// top rows when the game view is letterboxed, which is how the LAP and SPEED lines
    /// disappeared.</para>
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        public SimRunner runner;
        public RaceProgress race;
        public CorridorCourse course;

        static readonly Color Cyan = new Color(0.25f, 0.85f, 0.88f);
        static readonly Color Amber = new Color(0.94f, 0.63f, 0.13f);
        static readonly Color Magenta = new Color(0.88f, 0.28f, 0.75f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.45f);

        const float PanelX = 16f;
        const float PanelY = 16f;
        const float PanelW = 340f;
        const float LineH = 18f;

        GUIStyle _label;
        GUIStyle _comboStyle;
        GUIStyle _startStyle;
        GUIStyle _hintStyle;

        int _shownFlow;
        float _comboPunch;

        string _comboName = "";
        string _comboNameShown = "";
        float _comboNameTimer;

        // Rebuilt at 10 Hz, not per OnGUI call: interpolation in OnGUI allocates and
        // produced a regular GC stutter.
        float _hudTimer;
        string _lSpeed = "", _lAlt = "", _lSlip = "", _lTier = "", _lFlow = "", _lBoost = "", _lUlt = "", _lMode = "", _lRace = "", _lPattern = "";

        /// <summary>D = drift, R = reversal, N = nitro. Newest action on the right.</summary>
        static string Pattern(int history)
        {
            var sb = new System.Text.StringBuilder(6);
            for (int i = 2; i >= 0; i--)
            {
                int action = (history >> (i * 2)) & 3;
                if (action == 0) continue;
                if (sb.Length > 0) sb.Append('·');
                sb.Append(action switch { 1 => 'D', 2 => 'R', 3 => 'N', _ => '?' });
            }
            return sb.ToString();
        }

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();
            if (race == null) race = FindFirstObjectByType<RaceProgress>();
            if (course == null) course = FindFirstObjectByType<CorridorCourse>();
        }

        void Update()
        {
            if (runner == null) return;

            // Combo punch is animated every frame; the text cache is only rebuilt at 10 Hz.
            int flowNow = runner.Current.flow;
            if (flowNow > _shownFlow) _comboPunch = 1f;
            _shownFlow = flowNow;
            _comboPunch = Mathf.MoveTowards(_comboPunch, 0f, Time.unscaledDeltaTime * 3.5f);

            _hudTimer -= Time.unscaledDeltaTime;
            if (_hudTimer > 0f) return;
            _hudTimer = 0.1f;

            PlaneState s = runner.Current;

            // Parked on the grid the state still carries the spawn velocity, so report zero
            // rather than showing 288 km/h with the wheels chocked.
            float shownSpeed = runner.Racing ? s.Speed : 0f;
            _lSpeed = $"<b>SPEED</b>   {shownSpeed * 3.6f:0} km/h";

            // Height above the local floor, not above sea level: the circuit climbs now, and
            // an absolute altitude number would change meaning every corner.
            float floorY = course != null ? course.FloorHeightAt(s.position) : 0f;
            _lAlt = $"<b>ALT</b>     {Mathf.Max(0f, s.position.y - floorY):0} m";

            _lSlip = $"<b>SLIP</b>    {runner.SlipDeg:0}°";
            _lTier = $"<b>TIER</b>    {s.tier}";
            _lFlow = $"<b>FLOW</b>    {s.flow}  (peak {s.peakFlow})";
            _lBoost = "<b>BOOST</b>   " + (s.IsBoosting ? s.boostTimer.ToString("0.00") + "s" : "—");
            _lUlt = $"<b>ULT</b>     {s.ultimateMeter:0}%";
            _lMode = s.pivoting ? "<color=#ffcc44><b>REVERSAL</b></color>"
                                : s.barrelTimer > 0f ? "<color=#88ffcc><b>ROLL</b></color>"
                                : (s.wasBraking ? "<color=#88ccff><b>BRAKE</b></color>" : "");

            _lPattern = Pattern(s.comboHistory);

            // Name the pattern when it changes. The name is the point: it gives players
            // something to say out loud, which is how a technique spreads.
            _comboName = ComboNames.For(s.comboHistory, DriftModel.Variety(s));
            if (_comboName != _comboNameShown && _comboName.Length > 0)
            {
                _comboNameShown = _comboName;
                _comboNameTimer = 1.4f;
            }
            _comboNameTimer = Mathf.Max(0f, _comboNameTimer - 0.1f);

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
                _label = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
                _label.normal.textColor = Color.white;

                _comboStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 40,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };

                _startStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 76,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    richText = true
                };

                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter,
                    richText = true
                };
            }

            PlaneState s = runner.Current;

            float height = 12f + LineH * 7f + 104f;
            Fill(new Rect(PanelX, PanelY, PanelW, height), new Color(0f, 0f, 0f, 0.55f));

            float y = PanelY + 8f;
            float x = PanelX + 12f;
            float textW = PanelW - 24f;

            void Line(string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                GUI.Label(new Rect(x, y, textW, LineH), text, _label);
                y += LineH;
            }

            Line(_lRace);
            Line(_lSpeed);
            Line(_lAlt);
            Line(_lSlip);
            Line(_lTier);
            Line(_lFlow);
            Line(_lBoost);
            Line(_lUlt);
            Line(_lMode);

            y += 4f;

            // Charge bar with tier ticks.
            Rect bar = new Rect(x, y, textW, 14f);
            Fill(bar, new Color(0f, 0f, 0f, 0.6f));

            float maxCharge = runner.profile.tier3Threshold;
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(s.charge / maxCharge), bar.height),
                 ChargeColor(s.tier));

            for (int i = 1; i <= 3; i++)
            {
                float mx = bar.x + bar.width *
                           Mathf.Clamp01(runner.profile.ThresholdForTier(i) / maxCharge);
                Fill(new Rect(mx, bar.y - 3f, 1f, bar.height + 6f), new Color(1f, 1f, 1f, 0.6f));
            }

            y += bar.height + 6f;

            // Nitro gauge: the banked resource. Glows when it is ready to spend.
            Rect nitro = new Rect(x, y, textW, 12f);
            Fill(nitro, new Color(0f, 0f, 0f, 0.6f));

            float nitroFrac = Mathf.Clamp01(s.ultimateMeter / Mathf.Max(runner.profile.nitroMax, 1f));
            bool ready = nitroFrac >= 1f;
            Color nitroColor = ready
                ? new Color(0.94f + 0.06f * Mathf.Sin(Time.time * 9f), 0.63f, 0.13f)
                : new Color(0.45f, 0.40f, 0.55f);

            Fill(new Rect(nitro.x, nitro.y, nitro.width * nitroFrac, nitro.height), nitroColor);

            if (s.nitroTimer > 0f)
                Fill(new Rect(nitro.x, nitro.y, nitro.width, nitro.height),
                     new Color(1f, 1f, 1f, 0.25f * Mathf.PingPong(Time.time * 8f, 1f)));

            y += nitro.height + 2f;

            GUI.Label(new Rect(x, y, textW, LineH),
                      ready
                          ? "<color=#ffcc44><b>NITRO READY — press E</b></color>"
                          : $"NITRO  {nitroFrac * 100f:0}%   (press E when full)",
                      _label);

            y += LineH + 4f;

            // Chain window.
            Rect chain = new Rect(x, y, textW, 5f);
            Fill(chain, new Color(0f, 0f, 0f, 0.6f));
            float chainFrac = Mathf.Clamp01(s.chainTimer / (runner.profile.chainWindowMs / 1000f));
            Fill(new Rect(chain.x, chain.y, chain.width * chainFrac, chain.height), Dim);

            y += chain.height + 8f;

            GUI.Label(new Rect(x, y, textW, LineH),
                      "A/D turn · W/S climb · Shift hard turn · Space brake · E nitro · R reset", _label);

            DrawCombo();
            DrawStart();
            DrawSlipRing();
            DrawResults();
        }

        /// <summary>
        /// The start: 3-2-1, then GO. A press inside the last fraction of a second before GO
        /// buys the launch boost, so the countdown is a skill check rather than a wait.
        /// </summary>
        void DrawStart()
        {
            if (runner.Racing && runner.RaceClock > 1.0f) return;

            string text;
            string colour;

            if (!runner.Racing)
            {
                int n = Mathf.CeilToInt(runner.Countdown);
                text = n <= 0 ? "GO" : n.ToString();
                colour = n <= 1 ? "#ffcc44" : "#ffffff";
            }
            else
            {
                text = runner.PerfectStart ? "PERFECT START" : "GO";
                colour = runner.PerfectStart ? "#66ff99" : "#ffcc44";
                _startStyle.fontSize = runner.PerfectStart ? 54 : 76;
            }

            GUI.Label(new Rect(0f, Screen.height * 0.18f, Screen.width, 110f),
                      $"<color={colour}>{text}</color>", _startStyle);

            if (!runner.Racing)
            {
                GUI.Label(new Rect(0f, Screen.height * 0.18f + 104f, Screen.width, 30f),
                          "<color=#dddddd>press E when the lights go out</color>", _hintStyle);
            }
        }

        static string Fmt(float t) =>
            t <= 0f || t >= float.MaxValue
                ? "—"
                : $"{Mathf.FloorToInt(t / 60f)}:{(t % 60f):00.00}";

        /// <summary>
        /// The race result. Without this a three-lap race on an 8 km circuit simply ends and
        /// says nothing, which removes every reason to try the next lap better.
        /// </summary>
        void DrawResults()
        {
            if (race == null || !race.Finished) return;

            float w = 460f;
            float h = 230f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            Fill(new Rect(x, y, w, h), new Color(0f, 0f, 0f, 0.78f));
            Fill(new Rect(x, y, w, 3f), new Color(0.94f, 0.63f, 0.13f, 0.9f));

            GUI.Label(new Rect(x + 24f, y + 18f, w - 48f, 40f),
                      "<color=#ffcc44><b>FINISH</b></color>", _comboStyle);

            float lineY = y + 70f;
            const float step = 26f;

            GUI.Label(new Rect(x + 24f, lineY, w - 48f, 22f),
                      $"<b>TOTAL</b>      {Fmt(race.RaceTime)}", _label);
            lineY += step;

            GUI.Label(new Rect(x + 24f, lineY, w - 48f, 22f),
                      $"<b>BEST LAP</b>   {Fmt(race.BestLap)}", _label);
            lineY += step;

            GUI.Label(new Rect(x + 24f, lineY, w - 48f, 22f),
                      $"<b>PEAK COMBO</b> ×{runner.Current.peakFlow}", _label);
            lineY += step + 10f;

            GUI.Label(new Rect(x + 24f, lineY, w - 48f, 22f),
                      "<color=#9a9a9a>R to run it again</color>", _label);
        }

        static Color FlowColor(int flow) => flow switch
        {
            1 => Cyan,
            2 => Amber,
            3 => new Color(0.95f, 0.45f, 0.12f),
            4 => Magenta,
            _ => new Color(0.92f, 0.92f, 0.92f)
        };

        /// <summary>
        /// The combo counter. This is the "am I flying well" instrument: it must be readable
        /// from peripheral vision while looking at the next corner, so it sits top-centre and
        /// scales up when it increments.
        /// </summary>
        void DrawCombo()
        {
            PlaneState s = runner.Current;
            if (s.flow <= 0 && s.chainTimer <= 0f) return;

            float cx = Screen.width * 0.5f;
            const float top = 72f;
            var area = new Rect(cx - 200f, top, 400f, 46f);

            Color colour = FlowColor(s.flow);

            if (s.flow > 0)
            {
                var prevMatrix = GUI.matrix;
                var prevColor = _comboStyle.normal.textColor;

                float scale = 1f + 0.30f * _comboPunch;
                GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(cx, top + 23f));

                _comboStyle.normal.textColor = colour;
                GUI.Label(area, $"×{s.flow}", _comboStyle);
                _comboStyle.normal.textColor = prevColor;
                GUI.matrix = prevMatrix;
            }

            // The pattern itself: D = drift, R = reversal, N = nitro. This is what makes a
            // combo learnable instead of a number that happens to be high.
            if (_lPattern.Length > 0)
                GUI.Label(new Rect(cx - 110f, top + 50f, 220f, 20f),
                          $"<color=#ffffff>{_lPattern}</color>", _label);

            // Chain window draining beneath the counter.
            float frac = Mathf.Clamp01(s.chainTimer / (runner.profile.chainWindowMs / 1000f));
            Fill(new Rect(cx - 100f, top + 74f, 200f * frac, 4f),
                 new Color(colour.r, colour.g, colour.b, 0.85f));

            // The pattern's name, fading in when it is first recognised.
            if (_comboNameTimer > 0f && _comboNameShown.Length > 0)
            {
                float a = Mathf.Clamp01(_comboNameTimer / 0.6f);
                GUI.Label(new Rect(cx - 160f, top + 82f, 320f, 22f),
                          $"<color=#ffffff><b>{_comboNameShown}</b></color>", _label);
                Fill(new Rect(cx - 60f, top + 104f, 120f * a, 2f),
                     new Color(1f, 1f, 1f, 0.5f * a));
            }
        }

        /// <summary>
        /// Slip angle around a ring, with the sweet-spot band lit. If this does not read while
        /// looking at the corner, the drift design fails — it is the verification instrument.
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

            for (int deg = 0; deg <= 180; deg += 6)
            {
                float rad = deg * Mathf.Deg2Rad;
                bool inSweet = deg >= min && deg <= max;
                Color c = inSweet ? new Color(1f, 1f, 1f, 0.45f) : new Color(1f, 1f, 1f, 0.12f);

                Fill(new Rect(cx + Mathf.Cos(rad) * r - 2f, cy - Mathf.Sin(rad) * r - 2f, 4f, 4f), c);
            }

            float a = Mathf.Clamp(slip, 0f, 180f) * Mathf.Deg2Rad;
            Fill(new Rect(cx + Mathf.Cos(a) * (r + 10f) - 4f,
                          cy - Mathf.Sin(a) * (r + 10f) - 4f, 8f, 8f),
                 ChargeColor(s.tier));

            if (s.IsBoosting)
                Fill(new Rect(0f, Screen.height - 4f,
                              Screen.width * Mathf.Clamp01(s.boostTimer / 2.4f), 4f),
                     ChargeColor(Mathf.Max(1, s.tier)));
        }

        static Color ChargeColor(int tier) => tier switch
        {
            0 => new Color(1f, 1f, 1f, 0.75f),
            1 => Cyan,
            2 => Amber,
            3 => Magenta,
            _ => Color.white
        };
    }
}

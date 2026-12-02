using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// Sells the boost. The simulation change alone is invisible at speed — you need a flash,
    /// radial speed lines, a camera kick and wingtip flare to register "that was a boost".
    /// <para>All procedural: one generated texture, two draw calls, no assets. Attaches itself
    /// from <see cref="ChaseCamera"/> so generated scenes need no rewiring.</para>
    /// </summary>
    public class BoostFeedback : MonoBehaviour
    {
        public SimRunner runner;

        [Header("Intensity")]
        [Tooltip("Peak alpha of the radial speed lines while boosting.")]
        [Range(0f, 1f)] public float lineAlpha = 0.55f;
        [Tooltip("Peak alpha of the instant white flash on boost start.")]
        [Range(0f, 1f)] public float flashAlpha = 0.30f;
        public float flashDuration = 0.16f;
        public float lineFadeIn = 0.06f;
        public float lineFadeOut = 0.25f;

        Texture2D _lines;
        float _line01;       // 0..1 speed-line intensity
        float _flash;        // 0..1 flash remaining
        float _spin;
        bool _wasBoosting;

        static readonly Color Cyan = new Color(0.25f, 0.85f, 0.88f);
        static readonly Color Amber = new Color(0.94f, 0.63f, 0.13f);
        static readonly Color Magenta = new Color(0.88f, 0.28f, 0.75f);

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();
            _lines = GenerateSpeedLines(384);
        }

        void OnDestroy()
        {
            if (_lines != null) Destroy(_lines);
        }

        void Update()
        {
            if (runner == null) return;

            PlaneState s = runner.Current;
            bool boosting = s.IsBoosting;

            if (boosting && !_wasBoosting)
                _flash = 1f;                       // start-of-boost hit
            _wasBoosting = boosting;

            // Lines track boost, with a fast attack and a slower release.
            float target = boosting ? 1f : 0f;
            float rate = target > _line01
                ? 1f / Mathf.Max(lineFadeIn, 0.01f)
                : 1f / Mathf.Max(lineFadeOut, 0.01f);
            _line01 = Mathf.MoveTowards(_line01, target, rate * Time.deltaTime);

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime / Mathf.Max(flashDuration, 0.01f));
            _spin += Time.deltaTime * 14f;
        }

        void OnGUI()
        {
            if (runner == null || _lines == null) return;

            PlaneState state = runner.Current;

            // A high combo makes the boost read *bigger*: same effect, escalating presence.
            Color tint = state.flow > 0 ? FlowTint(state.flow) : TierColor(state.tier);
            float flowScale = 1f + 0.10f * state.flow;

            float w = Screen.width;
            float h = Screen.height;

            // Radial speed lines, rotated slightly so they never look like a static decal.
            if (_line01 > 0.01f)
            {
                var prev = GUI.matrix;
                var prevColor = GUI.color;

                GUIUtility.RotateAroundPivot(_spin, new Vector2(w * 0.5f, h * 0.5f));

                // Oversize so the rotation never exposes a corner.
                float scale = 1.35f;
                GUI.color = new Color(tint.r, tint.g, tint.b,
                                      Mathf.Clamp01(lineAlpha * _line01 * flowScale));
                GUI.DrawTexture(new Rect(
                    -w * (scale - 1f) * 0.5f,
                    -h * (scale - 1f) * 0.5f,
                    w * scale, h * scale), _lines, ScaleMode.StretchToFill, true);

                GUI.color = prevColor;
                GUI.matrix = prev;
            }

            // Instant flash on activation.
            if (_flash > 0.01f)
            {
                Color prevColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, flashAlpha * _flash * _flash);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = prevColor;
            }
        }

        static Color TierColor(int tier) => tier switch
        {
            1 => Cyan,
            2 => Amber,
            3 => Magenta,
            _ => Color.white
        };

        static Color FlowTint(int flow) => flow switch
        {
            1 => Cyan,
            2 => Amber,
            3 => new Color(0.95f, 0.45f, 0.12f),
            4 => Magenta,
            _ => new Color(0.92f, 0.92f, 0.92f)
        };

        /// <summary>
        /// Generates a radial streak texture once. Deterministic, so the look is stable
        /// between runs.
        /// </summary>
        static Texture2D GenerateSpeedLines(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "BoostSpeedLines"
            };

            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            const int rays = 110;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float rad = Mathf.Sqrt(dx * dx + dy * dy);

                    // Hollow centre: the aircraft must stay readable.
                    float radial = Mathf.InverseLerp(0.42f, 1.15f, rad);
                    if (radial <= 0f || rad > 1.25f)
                    {
                        px[y * size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float ang = Mathf.Atan2(dy, dx) + Mathf.PI;
                    float bucket = ang / (Mathf.PI * 2f) * rays;

                    // Deterministic per-ray hash: most angles are empty, a few are bright.
                    float h = Mathf.Abs(Mathf.Sin(Mathf.Floor(bucket) * 12.9898f) * 43758.5453f);
                    h -= Mathf.Floor(h);

                    float streak = h > 0.82f ? 1f : 0f;
                    if (streak <= 0f)
                    {
                        px[y * size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    byte a = (byte)(Mathf.Clamp01(radial * radial) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}

using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// Makes the drift visible. Without this the slip angle exists only in the HUD numbers,
    /// which is why the first playtest reported "it doesn't feel like drifting".
    /// <para>Builds everything at runtime so the generated scene needs no wiring.</para>
    /// </summary>
    public class DriftVisuals : MonoBehaviour
    {
        public SimRunner runner;

        [Header("Trails")]
        public float wingOffset = 3.4f;
        public float trailTime = 0.55f;
        public float trailWidth = 0.9f;

        TrailRenderer[] _trails;
        Material _trailMaterial;
        Transform _exhaust;
        Vector3 _exhaustBaseScale = Vector3.one;

        static readonly Color Cyan = new Color(0.25f, 0.85f, 0.88f);
        static readonly Color Amber = new Color(0.94f, 0.63f, 0.13f);
        static readonly Color Magenta = new Color(0.88f, 0.28f, 0.75f);

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();

            Shader shader = Shader.Find("Sprites/Default");
            _trailMaterial = new Material(shader) { name = "DriftTrail" };

            _trails = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(i == 0 ? "TrailL" : "TrailR");
                go.transform.SetParent(transform, false);

                float side = i == 0 ? -wingOffset : wingOffset;
                go.transform.localPosition = new Vector3(side, 0f, 0.6f);

                var trail = go.AddComponent<TrailRenderer>();
                trail.material = _trailMaterial;
                trail.time = trailTime;
                trail.widthMultiplier = trailWidth;
                trail.minVertexDistance = 0.4f;
                trail.emitting = false;
                trail.numCapVertices = 2;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                _trails[i] = trail;
            }

            _exhaust = FindChild(transform, "Exhaust");
            if (_exhaust != null) _exhaustBaseScale = _exhaust.localScale;
        }

        void Update()
        {
            if (runner == null) return;

            PlaneState s = runner.Interpolated;
            bool drifting = s.wasDrifting || runner.SlipDeg > 12f;

            Color c = s.tier switch
            {
                1 => Cyan,
                2 => Amber,
                3 => Magenta,
                _ => new Color(1f, 1f, 1f, 0.45f)
            };

            foreach (var trail in _trails)
            {
                if (trail == null) continue;
                trail.emitting = drifting;
                trail.startColor = new Color(c.r, c.g, c.b, 0.85f);
                trail.endColor = new Color(c.r, c.g, c.b, 0f);
            }

            // Exhaust flare grows with boost and tier: the Flow read-out at distance.
            if (_exhaust != null)
            {
                float flare = s.IsBoosting ? 1.7f : (drifting ? 1.15f : 1f);
                _exhaust.localScale = Vector3.Lerp(_exhaust.localScale,
                    _exhaustBaseScale * flare, 12f * Time.deltaTime);
            }
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}

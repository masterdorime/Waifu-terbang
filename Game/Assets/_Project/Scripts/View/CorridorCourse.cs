using System.Collections.Generic;
using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    public enum CourseShape { Circle, Stadium }

    /// <summary>
    /// M1 graybox course. Two shapes:
    /// <list type="bullet">
    /// <item><b>Circle</b> — constant curvature, for tuning the drift.</item>
    /// <item><b>Stadium</b> — long straights plus 180° hairpins tight enough that normal
    /// flight cannot hold the line. That is the post-stall reversal's exam.</item>
    /// </list>
    /// <para>The mesh is a frame sweep along the path, which is the same operation the real
    /// track compiler will use — only the path source changes.</para>
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class CorridorCourse : MonoBehaviour
    {
        [Header("Shape")]
        public CourseShape shape = CourseShape.Circle;
        public float radius = 600f;
        public float straightLength = 900f;
        public float halfWidth = 110f;
        public float wallHeight = 70f;
        public int segments = 320;
        public int pylonEvery = 12;

        [Header("Curvature reference")]
        public float mediumCornerRadius = 350f;

        struct Sample
        {
            public Vector3 position;
            public Vector3 tangent;
            public Vector3 lateral;
            public float curvature;   // 1/m, 0 on straights
        }

        Sample[] _samples;
        float _perimeter;

        public MeshFilter Filter => GetComponent<MeshFilter>();

        void Awake() => Build();

        // ---- Path -------------------------------------------------------------

        public float Perimeter => _perimeter;

        Sample SampleAtDistance(float s)
        {
            if (shape == CourseShape.Circle)
            {
                float a = s / radius;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var tan = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                return new Sample
                {
                    position = dir * radius,
                    tangent = tan,
                    lateral = Vector3.Cross(Vector3.up, tan).normalized,
                    curvature = 1f / radius
                };
            }

            // Stadium: right straight (+Z), top arc, left straight (-Z), bottom arc.
            float straight = straightLength;
            float arc = Mathf.PI * radius;
            float d = Mathf.Repeat(s, straight * 2f + arc * 2f);

            if (d < straight)
            {
                var p = new Vector3(radius, 0f, -straight * 0.5f + d);
                return Straight(p);
            }
            d -= straight;

            if (d < arc)
            {
                float th = d / radius;                 // 0..PI, top semicircle
                Vector3 c = new Vector3(0f, 0f, straight * 0.5f);
                return Arc(c, th, radius);
            }
            d -= arc;

            if (d < straight)
            {
                var p = new Vector3(-radius, 0f, straight * 0.5f - d);
                return Straight(p);
            }
            d -= straight;

            {
                float th = Mathf.PI + d / radius;       // PI..2PI, bottom semicircle
                Vector3 c = new Vector3(0f, 0f, -straight * 0.5f);
                return Arc(c, th, radius);
            }
        }

        static Sample Straight(Vector3 p) => new Sample
        {
            position = p,
            tangent = Vector3.forward,
            lateral = Vector3.right,
            curvature = 0f
        };

        static Sample Arc(Vector3 center, float theta, float r)
        {
            var pos = center + new Vector3(Mathf.Cos(theta) * r, 0f, Mathf.Sin(theta) * r);
            var tan = new Vector3(-Mathf.Sin(theta), 0f, Mathf.Cos(theta));
            return new Sample
            {
                position = pos,
                tangent = tan,
                lateral = Vector3.Cross(Vector3.up, tan).normalized,
                curvature = 1f / r
            };
        }

        public Vector3 PointAt(float s) => SampleAtDistance(s).position;

        public Quaternion RotationAt(float s) =>
            Quaternion.LookRotation(SampleAtDistance(s).tangent, Vector3.up);

        public Vector3 SpawnPoint => PointAt(0f) + Vector3.up * 34f;

        static float CornerFactorFor(float curvature, float mediumCornerRadius)
        {
            if (curvature <= 0.0001f) return 0.55f;
            float ratio = (1f / curvature) / Mathf.Max(mediumCornerRadius, 1f);
            return Mathf.Clamp(0.55f + 0.90f / Mathf.Max(ratio, 0.01f), 0.55f, 1.45f);
        }

        public float CornerFactorAt(Vector3 worldPosition)
        {
            int i = NearestIndex(worldPosition);
            return CornerFactorFor(_samples[i].curvature, mediumCornerRadius);
        }

        int NearestIndex(Vector3 worldPosition)
        {
            if (_samples == null || _samples.Length == 0) return 0;

            var flat = new Vector3(worldPosition.x, 0f, worldPosition.z);
            int best = 0;
            float bestSq = float.MaxValue;

            for (int i = 0; i < _samples.Length; i++)
            {
                float sq = (_samples[i].position - flat).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        // ---- Collision --------------------------------------------------------

        public void Resolve(ref PlaneState s, PlaneProfile p)
        {
            if (_samples == null || _samples.Length == 0) return;

            int i = NearestIndex(s.position);
            Sample sm = _samples[i];

            float lateral = Vector3.Dot(s.position - sm.position, sm.lateral);

            FlightSim.ResolveCorridor(ref s, halfWidth, lateral, sm.lateral,
                                      floorY: 0f, ceilingY: wallHeight, p: p);
        }

        // ---- Mesh -------------------------------------------------------------

        public void Build()
        {
            _perimeter = shape == CourseShape.Circle
                ? 2f * Mathf.PI * radius
                : 2f * straightLength + 2f * Mathf.PI * radius;

            int segs = Mathf.Max(48, segments);
            _samples = new Sample[segs];

            for (int i = 0; i < segs; i++)
                _samples[i] = SampleAtDistance(_perimeter * i / segs);

            var verts = new List<Vector3>(segs * 4);
            var tris = new List<int>(segs * 18);
            var colors = new List<Color>(segs * 4);

            Color floor = new Color(0.62f, 0.44f, 0.32f);
            Color wallLow = new Color(0.72f, 0.38f, 0.28f);
            Color wallHigh = new Color(0.45f, 0.22f, 0.19f);
            Color pylon = new Color(0.20f, 0.14f, 0.13f);

            for (int i = 0; i <= segs; i++)
            {
                Sample sm = _samples[i % segs];
                Vector3 l = sm.lateral * halfWidth;
                Vector3 up = Vector3.up * wallHeight;

                int b = verts.Count;
                verts.Add(sm.position - l);          // 0 right floor
                verts.Add(sm.position + l);          // 1 left floor
                verts.Add(sm.position + l + up);     // 2 left top
                verts.Add(sm.position - l + up);     // 3 right top

                colors.Add(floor); colors.Add(floor); colors.Add(wallHigh); colors.Add(wallHigh);

                if (i == segs) break;

                int n = b + 4;
                // floor
                tris.AddRange(new[] { b + 0, n + 0, n + 1, b + 0, n + 1, b + 1 });
                // left wall (outward)
                tris.AddRange(new[] { b + 1, n + 2, n + 1, b + 1, b + 2, n + 2 });
                // right wall (outward)
                tris.AddRange(new[] { b + 0, n + 0, n + 3, b + 0, n + 3, b + 3 });
            }

            // Chunky pylons: the speed cue. No thin geometry — it shimmers under pixelation.
            for (int i = 0; i < segs; i += Mathf.Max(1, pylonEvery))
            {
                Sample sm = _samples[i];
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 foot = sm.position + sm.lateral * sign * (halfWidth - 3f);
                    AddBox(verts, tris, colors, foot * 1f,
                           sm.lateral * 3f, Vector3.up * 26f, sm.tangent * 3f, pylon);
                }
            }

            var mesh = new Mesh { name = "GrayboxCorridor" };
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetColors(colors);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static void AddBox(List<Vector3> v, List<int> t, List<Color> c,
                           Vector3 center, Vector3 right, Vector3 up, Vector3 fwd, Color col)
        {
            Vector3[] p =
            {
                center + (right + up + fwd) * 0.5f,
                center + (-right + up + fwd) * 0.5f,
                center + (-right - up + fwd) * 0.5f,
                center + (right - up + fwd) * 0.5f,
                center + (right + up - fwd) * 0.5f,
                center + (-right + up - fwd) * 0.5f,
                center + (-right - up - fwd) * 0.5f,
                center + (right - up - fwd) * 0.5f
            };

            int b = v.Count;
            for (int i = 0; i < 8; i++) { v.Add(p[i]); c.Add(col); }

            int[] idx =
            {
                0,1,2, 0,2,3,
                5,4,7, 5,7,6,
                4,0,3, 4,3,7,
                1,5,6, 1,6,2,
                4,5,1, 4,1,0,
                3,2,6, 3,6,7
            };

            foreach (int i in idx) t.Add(b + i);
        }
    }
}

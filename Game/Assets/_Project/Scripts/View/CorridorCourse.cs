using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// M1 graybox course: a closed ring corridor generated from a circle.
    /// <para>This is deliberately the same shape as the real track compiler will take —
    /// spline in, corridor out, analytic collision, curvature-derived corner factor —
    /// but with the spline reduced to a constant radius so it can be built today.</para>
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class CorridorCourse : MonoBehaviour
    {
        [Header("Corridor")]
        public float radius = 600f;
        public float halfWidth = 110f;
        public float wallHeight = 70f;
        public int segments = 256;
        public int pylonEvery = 16;

        [Header("Curvature reference")]
        [Tooltip("Radius treated as a 'medium corner' for charge purposes.")]
        public float mediumCornerRadius = 350f;

        public MeshFilter Filter => GetComponent<MeshFilter>();
        public MeshRenderer Renderer => GetComponent<MeshRenderer>();

        void Awake() => Build();

        // ---- Spline equivalent -------------------------------------------------

        public Vector3 PointAt(float s)
        {
            float a = s / radius;
            return new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
        }

        public Quaternion RotationAt(float s)
        {
            float a = s / radius;
            Vector3 forward = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            return Quaternion.LookRotation(forward, Vector3.up);
        }

        /// <summary>0.55 on a straight .. 1.45 on a hairpin, matching the drift design doc.</summary>
        public float CornerFactorAt(Vector3 worldPosition)
        {
            Vector3 flat = new Vector3(worldPosition.x, 0f, worldPosition.z);
            float r = Mathf.Max(flat.magnitude, 1f);

            // κ = 1/r; κ_ref = 1/mediumCornerRadius
            float ratio = mediumCornerRadius / r;
            return Mathf.Clamp(0.55f + 0.90f * ratio, 0.55f, 1.45f);
        }

        // ---- Collision --------------------------------------------------------

        public void Resolve(ref PlaneState s, PlaneProfile p)
        {
            Vector3 flat = new Vector3(s.position.x, 0f, s.position.z);
            float r = flat.magnitude;

            if (r < 0.001f) return;

            Vector3 radial = flat / r;
            float lateral = r - radius;

            FlightSim.ResolveWall(ref s, halfWidth, lateral, radial, p);

            // Ceiling: keep the plane below the canyon rim.
            float ceiling = wallHeight - p.planeRadius;
            if (s.position.y > ceiling)
            {
                s.position.y = ceiling;
                if (s.velocity.y > 0f) s.velocity.y *= -0.2f;
                DriftModel.BreakChain(ref s);
            }
        }

        // ---- Mesh -------------------------------------------------------------

        public void Build()
        {
            int segs = Mathf.Max(24, segments);
            var verts = new System.Collections.Generic.List<Vector3>(segs * 8);
            var tris = new System.Collections.Generic.List<int>(segs * 24);
            var colors = new System.Collections.Generic.List<Color>(segs * 8);

            Color floor = new Color(0.62f, 0.44f, 0.32f);
            Color wallLow = new Color(0.72f, 0.38f, 0.28f);
            Color wallHigh = new Color(0.45f, 0.22f, 0.19f);
            Color pylon = new Color(0.20f, 0.14f, 0.13f);

            for (int i = 0; i <= segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 up = Vector3.up;

                Vector3 innerFloor = dir * (radius - halfWidth);
                Vector3 outerFloor = dir * (radius + halfWidth);
                Vector3 innerTop = innerFloor + up * wallHeight;
                Vector3 outerTop = outerFloor + up * wallHeight;

                int baseIdx = verts.Count;
                verts.Add(innerFloor); verts.Add(outerFloor);         // 0,1 floor
                verts.Add(outerTop);   verts.Add(outerFloor);         // 2,3 outer wall
                verts.Add(innerTop);   verts.Add(innerFloor);         // 4,5 inner wall

                colors.Add(floor); colors.Add(floor);
                colors.Add(wallHigh); colors.Add(wallLow);
                colors.Add(wallHigh); colors.Add(wallLow);

                if (i < segs)
                {
                    int next = baseIdx + 6;
                    // floor
                    tris.AddRange(new[] { baseIdx + 0, next + 0, next + 1, baseIdx + 0, next + 1, baseIdx + 1 });
                    // outer wall
                    tris.AddRange(new[] { baseIdx + 3, next + 3, next + 2, baseIdx + 3, next + 2, baseIdx + 2 });
                    // inner wall
                    tris.AddRange(new[] { baseIdx + 5, next + 4, next + 5, baseIdx + 5, baseIdx + 4, next + 4 });
                }
            }

            // Chunky pylons on both walls: the speed cue. No thin geometry (it shimmers).
            for (int i = 0; i < segs; i += Mathf.Max(1, pylonEvery))
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;

                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 foot = dir * (radius + sign * (halfWidth - 2f));
                    AddBox(verts, tris, colors, foot, side * 3f, Vector3.up * 26f, dir * 3f, pylon);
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

            Filter.sharedMesh = mesh;
        }

        static void AddBox(System.Collections.Generic.List<Vector3> v,
                           System.Collections.Generic.List<int> t,
                           System.Collections.Generic.List<Color> c,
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
                0,1,2, 0,2,3,        // +fwd
                5,4,7, 5,7,6,        // -fwd
                4,0,3, 4,3,7,        // +right
                1,5,6, 1,6,2,        // -right
                4,5,1, 4,1,0,        // +up
                3,2,6, 3,6,7         // -up
            };

            foreach (int i in idx) t.Add(b + i);
        }
    }
}

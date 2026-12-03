using System.Collections.Generic;
using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    public enum CourseShape { Circle, Stadium, Circuit }

    /// <summary>
    /// M1 graybox course. Two shapes:
    /// <list type="bullet">
    /// <item><b>Circle</b> — constant curvature, for tuning.</item>
    /// <item><b>Stadium</b> — long straights plus 180° hairpins tight enough that normal
    /// flight cannot hold the line.</item>
    /// </list>
    /// <para>The mesh is a frame sweep along the path. Materials are per-submesh, NOT vertex
    /// colours: URP/Lit ignores mesh.colors, which is why everything previously rendered as
    /// one flat brown.</para>
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class CorridorCourse : MonoBehaviour
    {
        [Header("Shape")]
        public CourseShape shape = CourseShape.Circle;
        public float radius = 600f;
        public float straightLength = 900f;

        [Tooltip("Closed loop of XZ waypoints. Used by CourseShape.Circuit: the corridor, " +
                 "gates, curvature and collision are all compiled from these points.")]
        public Vector2[] waypoints = System.Array.Empty<Vector2>();
        [Tooltip("Dense samples per waypoint segment when building the spline.")]
        public int splineResolution = 24;
        public float halfWidth = 55f;
        public float wallHeight = 140f;
        public int segments = 320;
        public int pylonEvery = 12;
        [Tooltip("Metres between gates. Gates are the rhythm of a race and the checkpoints.")]
        public float gateSpacing = 280f;

        [Header("Curvature reference")]
        public float mediumCornerRadius = 350f;

        // Submesh order — the renderer is given one material per entry, in this order.
        const int SubFloor = 0;
        const int SubWall = 1;
        const int SubStripe = 2;
        const int SubPylon = 3;
        const int SubGatePost = 4;
        const int SubGateBeam = 5;
        const int SubCount = 6;

        /// <summary>
        /// Corridor cross-section, as (lateral ±1 of halfWidth, height ±1 of wallHeight).
        /// Stepped ledges rather than a flat wall: this is what makes it read as stratified
        /// rock instead of a corridor. Sneak a slight dip in the floor so it is not a plane.
        /// </summary>
        static readonly Vector2[] Profile =
        {
            new Vector2(-1.00f, 1.00f),
            new Vector2(-1.00f, 0.66f),
            new Vector2(-0.88f, 0.64f),
            new Vector2(-0.88f, 0.34f),
            new Vector2(-0.74f, 0.32f),
            new Vector2(-0.74f, 0.02f),
            new Vector2(0.00f, -0.04f),
            new Vector2(0.74f, 0.02f),
            new Vector2(0.74f, 0.32f),
            new Vector2(0.88f, 0.34f),
            new Vector2(0.88f, 0.64f),
            new Vector2(1.00f, 0.66f),
            new Vector2(1.00f, 1.00f)
        };

        static bool IsFloor(Vector2 p) => Mathf.Abs(p.x) <= 0.8f && p.y <= 0.1f;

        /// <summary>Half-width of the drivable floor as a fraction of the profile's outer edge.</summary>
        const float FloorHalf = 0.74f;

        static readonly Color FloorColor = new Color(0.62f, 0.44f, 0.32f);
        static readonly Color WallColor = new Color(0.50f, 0.25f, 0.20f);
        static readonly Color StripeColor = new Color(0.88f, 0.82f, 0.68f);
        static readonly Color PylonColor = new Color(0.20f, 0.14f, 0.13f);
        static readonly Color GatePostColor = new Color(0.24f, 0.16f, 0.16f);
        static readonly Color GateBeamColor = new Color(0.94f, 0.63f, 0.13f);

        struct Sample
        {
            public Vector3 position;
            public Vector3 tangent;
            public Vector3 lateral;
            public float curvature;
        }

        Sample[] _samples;
        float _perimeter;
        float[] _gateArc = System.Array.Empty<float>();

        public float Perimeter => _perimeter;
        public float[] GateArcLengths => _gateArc;

        public float ArcLengthAt(Vector3 worldPosition)
        {
            if (_samples == null || _samples.Length == 0) return 0f;
            int i = NearestIndex(worldPosition);
            return _perimeter * i / _samples.Length;
        }

        void Awake() => Build();

        // ---- Path -------------------------------------------------------------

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

            float straight = straightLength;
            float arc = Mathf.PI * radius;
            float d = Mathf.Repeat(s, straight * 2f + arc * 2f);

            if (d < straight)
            {
                // Right straight: travels +Z.
                return Straight(new Vector3(radius, 0f, -straight * 0.5f + d), Vector3.forward);
            }
            d -= straight;

            if (d < arc)
                return Arc(new Vector3(0f, 0f, straight * 0.5f), d / radius, radius);
            d -= arc;

            if (d < straight)
            {
                // Left straight: travels -Z. The tangent MUST be -Z or the swept frame flips
                // and the corridor twists inside out along this segment.
                return Straight(new Vector3(-radius, 0f, straight * 0.5f - d), Vector3.back);
            }
            d -= straight;

            return Arc(new Vector3(0f, 0f, -straight * 0.5f), Mathf.PI + d / radius, radius);
        }

        static Sample Straight(Vector3 p, Vector3 tangent) => new Sample
        {
            position = p,
            tangent = tangent,
            lateral = Vector3.Cross(Vector3.up, tangent).normalized,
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

        public Vector3 PointAt(float s) => Interpolate(s).position;

        public Quaternion RotationAt(float s) =>
            Quaternion.LookRotation(Interpolate(s).tangent, Vector3.up);

        /// <summary>Interpolates the baked sample table, so every shape shares one lookup.</summary>
        Sample Interpolate(float s)
        {
            if (_samples == null || _samples.Length == 0) return default;

            float t = Mathf.Repeat(s / Mathf.Max(_perimeter, 0.001f), 1f) * _samples.Length;
            int i = (int)t % _samples.Length;
            int j = (i + 1) % _samples.Length;
            float f = t - (int)t;

            Sample a = _samples[i];
            Sample b = _samples[j];

            a.position = Vector3.Lerp(a.position, b.position, f);
            a.tangent = Vector3.Slerp(a.tangent, b.tangent, f).normalized;
            a.lateral = Vector3.Cross(Vector3.up, a.tangent).normalized;
            a.curvature = Mathf.Lerp(a.curvature, b.curvature, f);
            return a;
        }

        static Vector3 ToWorld(Vector2 v) => new Vector3(v.x, 0f, v.y);

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) +
                           (-p0 + p2) * t +
                           (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// Bakes the sample table. Circle and Stadium are analytic; Circuit walks a closed
        /// Catmull-Rom spline through the waypoints and resamples it by arc length, so the
        /// corridor spacing stays uniform however the points are laid out.
        /// </summary>
        void BuildSamples(int segs)
        {
            _samples = new Sample[segs];

            if (shape == CourseShape.Circuit && waypoints != null && waypoints.Length >= 3)
            {
                var dense = new List<Vector3>();
                int n = waypoints.Length;

                for (int i = 0; i < n; i++)
                {
                    Vector3 p0 = ToWorld(waypoints[(i - 1 + n) % n]);
                    Vector3 p1 = ToWorld(waypoints[i]);
                    Vector3 p2 = ToWorld(waypoints[(i + 1) % n]);
                    Vector3 p3 = ToWorld(waypoints[(i + 2) % n]);

                    for (int k = 0; k < splineResolution; k++)
                        dense.Add(CatmullRom(p0, p1, p2, p3, k / (float)splineResolution));
                }
                dense.Add(dense[0]);

                var cum = new float[dense.Count];
                for (int i = 1; i < dense.Count; i++)
                    cum[i] = cum[i - 1] + Vector3.Distance(dense[i - 1], dense[i]);

                _perimeter = cum[cum.Length - 1];

                for (int i = 0; i < segs; i++)
                {
                    float s = _perimeter * i / segs;

                    int lo = 0;
                    int hi = cum.Length - 1;
                    while (lo < hi - 1)
                    {
                        int mid = (lo + hi) / 2;
                        if (cum[mid] <= s) lo = mid; else hi = mid;
                    }

                    float span = Mathf.Max(cum[hi] - cum[lo], 1e-4f);
                    float f = (s - cum[lo]) / span;

                    Vector3 position = Vector3.Lerp(dense[lo], dense[hi], f);
                    Vector3 tangent = (dense[Mathf.Min(hi + 1, dense.Count - 1)] -
                                       dense[Mathf.Max(lo - 1, 0)]).normalized;

                    Vector3 ta = (dense[lo] - dense[Mathf.Max(lo - 1, 0)]).normalized;
                    Vector3 tb = (dense[Mathf.Min(hi + 1, dense.Count - 1)] - dense[lo]).normalized;
                    float turn = Vector3.Angle(ta, tb) * Mathf.Deg2Rad;
                    float ds = Mathf.Max(Vector3.Distance(dense[lo], dense[hi]), 0.01f);

                    _samples[i] = new Sample
                    {
                        position = position,
                        tangent = tangent,
                        lateral = Vector3.Cross(Vector3.up, tangent).normalized,
                        curvature = turn / ds
                    };
                }
                return;
            }

            _perimeter = shape == CourseShape.Circle
                ? 2f * Mathf.PI * radius
                : 2f * straightLength + 2f * Mathf.PI * radius;

            for (int i = 0; i < segs; i++)
                _samples[i] = SampleAtDistance(_perimeter * i / segs);
        }

        public Vector3 SpawnPoint => PointAt(0f) + Vector3.up * 34f;

        public float CornerFactorAt(Vector3 worldPosition)
        {
            if (_samples == null || _samples.Length == 0) return 1f;
            float curvature = _samples[NearestIndex(worldPosition)].curvature;
            if (curvature <= 0.0001f) return 0.55f;
            float ratio = (1f / curvature) / Mathf.Max(mediumCornerRadius, 1f);
            return Mathf.Clamp(0.55f + 0.90f / Mathf.Max(ratio, 0.01f), 0.55f, 1.45f);
        }

        int NearestIndex(Vector3 worldPosition)
        {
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

            Sample sm = _samples[NearestIndex(s.position)];
            float lateral = Vector3.Dot(s.position - sm.position, sm.lateral);

            // Collide against the FLOOR edge, not the outer profile edge — the wall bases
            // start at FloorHalf, so using halfWidth would let the plane inside the rock.
            FlightSim.ResolveCorridor(ref s, halfWidth * FloorHalf, lateral, sm.lateral,
                                      floorY: 0f, ceilingY: wallHeight, p: p);
        }

        // ---- Mesh -------------------------------------------------------------

        public void Build()
        {
            int segs = Mathf.Max(48, segments);
            BuildSamples(segs);

            var verts = new List<Vector3>(segs * 16);
            var subs = new List<int>[SubCount];
            for (int i = 0; i < SubCount; i++) subs[i] = new List<int>(segs * 6);

            // Corridor: the cross-section profile swept along the path.
            int ringSize = Profile.Length;
            for (int i = 0; i <= segs; i++)
            {
                Sample sm = _samples[i % segs];
                for (int k = 0; k < ringSize; k++)
                {
                    Vector2 pr = Profile[k];
                    verts.Add(sm.position
                              + sm.lateral * (pr.x * halfWidth)
                              + Vector3.up * (pr.y * wallHeight));
                }
            }

            for (int i = 0; i < segs; i++)
            {
                Sample sm = _samples[i];
                int ringA = i * ringSize;
                int ringB = (i + 1) * ringSize;

                for (int k = 0; k < ringSize - 1; k++)
                {
                    Vector2 mid = (Profile[k] + Profile[k + 1]) * 0.5f;
                    bool floor = IsFloor(mid);

                    // Surface faces the corridor interior: up for the floor, inward for walls.
                    Vector3 desired = floor
                        ? Vector3.up
                        : -sm.lateral * Mathf.Sign(mid.x == 0f ? 1f : mid.x);

                    AddQuad(verts, subs[floor ? SubFloor : SubWall],
                            ringA + k, ringA + k + 1,
                            ringB + k + 1, ringB + k,
                            desired);
                }
            }

            // Centreline.
            for (int i = 0; i < segs; i++)
            {
                Sample a = _samples[i];
                Sample b = _samples[(i + 1) % segs];

                Vector3 a0 = a.position - a.lateral * 1.4f + Vector3.up * 0.08f;
                Vector3 a1 = a.position + a.lateral * 1.4f + Vector3.up * 0.08f;
                Vector3 b0 = b.position - b.lateral * 1.4f + Vector3.up * 0.08f;
                Vector3 b1 = b.position + b.lateral * 1.4f + Vector3.up * 0.08f;

                int s0 = verts.Count;
                verts.AddRange(new[] { a0, a1, b0, b1 });
                subs[SubStripe].AddRange(new[] { s0 + 0, s0 + 2, s0 + 3, s0 + 0, s0 + 3, s0 + 1 });
            }

            // Pylons.
            for (int i = 0; i < segs; i += Mathf.Max(1, pylonEvery))
            {
                Sample sm = _samples[i];
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 foot = sm.position
                                   + sm.lateral * sign * (halfWidth * FloorHalf - 3f)
                                   + Vector3.up * 17f;
                    AddBox(verts, subs[SubPylon], foot,
                           sm.lateral * 5f, Vector3.up * 34f, sm.tangent * 5f);
                }
            }

            // Gates. Placed at perimeter*(g+1)/count so the last sits on the start line.
            int gateCount = Mathf.Max(2, Mathf.RoundToInt(_perimeter / Mathf.Max(50f, gateSpacing)));
            _gateArc = new float[gateCount];
            for (int g = 0; g < gateCount; g++)
                _gateArc[g] = _perimeter * (g + 1) / gateCount;

            for (int g = 0; g < gateCount; g++)
            {
                int idx = Mathf.RoundToInt((float)(g + 1) / gateCount * segs) % segs;
                Sample sm = _samples[idx];

                float postOffset = Mathf.Max(halfWidth * FloorHalf - 4f, 6f);
                float postHeight = wallHeight * 0.7f;

                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 post = sm.position + sm.lateral * sign * postOffset
                                   + Vector3.up * (postHeight * 0.5f);
                    AddBox(verts, subs[SubGatePost], post,
                           sm.lateral * 7f, Vector3.up * postHeight, sm.tangent * 7f);
                }

                Vector3 beam = sm.position + Vector3.up * (postHeight + 3f);
                AddBox(verts, subs[SubGateBeam], beam,
                       sm.lateral * (postOffset * 2f), Vector3.up * 6f, sm.tangent * 7f);
            }

            var mesh = new Mesh { name = "GrayboxCorridor" };
            mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.subMeshCount = SubCount;
            for (int i = 0; i < SubCount; i++)
                mesh.SetTriangles(subs[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;

            // One material per submesh. This is what actually carries the colour — vertex
            // colours are ignored by URP/Lit.
            var renderer = GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[]
            {
                MakeMaterial(FloorColor), MakeMaterial(WallColor), MakeMaterial(StripeColor),
                MakeMaterial(PylonColor), MakeMaterial(GatePostColor), MakeMaterial(GateBeamColor)
            };
        }

        static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Standard");

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            return mat;
        }

        /// <summary>
        /// Emits a quad, choosing the winding so the face points along <paramref name="desired"/>.
        /// Winding-by-hand is how both of this file's geometry bugs happened; this makes it
        /// impossible to author a back-facing surface.
        /// </summary>
        static void AddQuad(List<Vector3> v, List<int> t,
                            int a, int b, int c, int d, Vector3 desired)
        {
            Vector3 normal = Vector3.Cross(v[b] - v[a], v[c] - v[a]);

            if (Vector3.Dot(normal, desired) >= 0f)
                t.AddRange(new[] { a, b, c, a, c, d });
            else
                t.AddRange(new[] { a, c, b, a, d, c });
        }

        static void AddBox(List<Vector3> v, List<int> t,
                           Vector3 center, Vector3 right, Vector3 up, Vector3 fwd)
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
            for (int i = 0; i < 8; i++) v.Add(p[i]);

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

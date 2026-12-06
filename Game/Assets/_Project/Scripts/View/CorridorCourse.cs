using System.Collections.Generic;
using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    public enum CourseShape { Circle, Stadium, Circuit }

    /// <summary>Look of the course: a rock canyon, or a floating archipelago in open sky.</summary>
    public enum CourseTheme { Canyon, Sky }

    /// <summary>
    /// One authored stretch of lap, as fractions of the perimeter. Wide and shallow opens the
    /// horizon; narrow and tall closes it. Values are blended into the sample table, so the
    /// boundaries are never hard steps.
    /// </summary>
    [System.Serializable]
    public struct CourseSection
    {
        [Range(0f, 1f)] public float start;
        [Range(0f, 1f)] public float end;

        [Tooltip("Half-width of the corridor at the rim.")]
        public float halfWidth;

        [Tooltip("Wall height above the local floor.")]
        public float wallHeight;
        [Tooltip("Roof the corridor along this stretch — a tunnel.")]
        public bool roof;
    }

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
    [DefaultExecutionOrder(-200)]   // build the sample table before SimRunner (-100) asks for SpawnPoint
    public class CorridorCourse : MonoBehaviour
    {
        [Header("Theme")]
        public CourseTheme theme = CourseTheme.Canyon;

        [Tooltip("Sky theme: height of the bank at the track edge. The collision fence is " +
                 "separate, because the barrier has to be visible at flight altitude.")]
        public float skyBankHeight = 7f;

        [Header("Shape")]
        public CourseShape shape = CourseShape.Circle;
        public float radius = 600f;
        public float straightLength = 900f;

        [Tooltip("Closed loop of XZ waypoints. Used by CourseShape.Circuit: the corridor, " +
                 "gates, curvature and collision are all compiled from these points.")]
        public Vector2[] waypoints = System.Array.Empty<Vector2>();

        [Tooltip("Per-waypoint height in metres, parallel to waypoints. Empty keeps the " +
                 "circuit flat. The cross-section stays vertical, so collision is unchanged.")]
        public float[] waypointHeights = System.Array.Empty<float>();

        [Tooltip("Authored sections along the lap. Anything not covered uses halfWidth and " +
                 "wallHeight above.")]
        public CourseSection[] sections = System.Array.Empty<CourseSection>();

        [Header("Fillet path")]
        [Tooltip("Build the path from a control polygon with a circular fillet at every " +
                 "corner, and hold the road at a fixed total width split by the corner. " +
                 "Off keeps the spline-and-blur path the canyon circuit uses.")]
        public bool filletPath = false;

        [Tooltip("Radius per waypoint. An entry of 0 or less uses filletMaxRadius.")]
        public float[] cornerRadii = System.Array.Empty<float>();

        [Tooltip("Corner radius every corner must reach. A corner that cannot is reported " +
                 "and fails the probe rather than narrowing the road.")]
        public float filletMinRadius = 45f;

        [Tooltip("Radius used for corners with no explicit one.")]
        public float filletMaxRadius = 150f;

        [Tooltip("Metres between path samples. Wide roads on tight corners need a fine table.")]
        public float sampleSpacing = 10f;

        [Header("Road width (fillet path)")]
        [Tooltip("Collision edge to collision edge. This never narrows.")]
        public float roadWidth = 120f;

        [Tooltip("Metres kept between the inside edge and the centre of curvature.")]
        public float innerClearance = 20f;

        [Tooltip("The narrowest either side of the road may ever get.")]
        public float minSide = 25f;

        [Tooltip("Distance over which an edge ramps into a corner.")]
        public float edgeSmoothing = 80f;

        [Header("Altitude band")]
        [Tooltip("Height of the flyable floor above the road. The road is scenery; the " +
                 "aircraft is contained in a band above it.")]
        public float flyFloor = 15f;

        [Tooltip("Height of the ceiling above the road.")]
        public float ceilingHeight = 80f;

        [Tooltip("Altitude above the road the assist holds when there is no pitch input.")]
        public float targetAltitude = 40f;

        [Tooltip("Metres between fence posts along the boundary.")]
        public float fenceSpacing = 150f;

        [Header("Start grid")]
        [Tooltip("How many grid slots the start line holds. Five abreast is what the 120 m " +
                 "road is for, and this is where a multiplayer field is placed.")]
        public int gridSlots = 5;

        [Tooltip("Metres between lanes in a grid row.")]
        public float gridLaneSpacing = 24f;

        [Tooltip("Metres between the front and back grid rows.")]
        public float gridRowSpacing = 35f;

        [Tooltip("Metres behind the start line the front row sits.")]
        public float gridFirstRowBack = 25f;

        [Header("Boost rings")]
        [Tooltip("Metres between speed rings. 0 disables them.")]
        public float ringSpacing = 700f;

        [Tooltip("Radius of the hoop. Clamped so it always fits inside the road.")]
        public float ringRadius = 32f;

        public float ringBoostSeconds = 1.2f;
        public float ringBoostBonus = 0.25f;
        public float ringBoostAccel = 55f;

        [Header("Path relaxation")]
        [Tooltip("Corner radius the relaxed path aims for, in metres.")]
        public float relaxTargetRadius = 150f;

        [Tooltip("Samples either side of each point in one blur pass. It has to span the " +
                 "widest cusp you want removed: 4 suits clean nodes, 12 suits messy ones.")]
        public int relaxWindow = 4;

        [Tooltip("Blur passes. Stops early once the target radius is met.")]
        public int relaxRounds = 80;

        [Tooltip("How far the path may move from the source before a pass is undone.")]
        public float relaxMaxDrift = 120f;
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

        [Header("Rock")]
        [Tooltip("Metres of coherent noise applied to wall vertices. Without this every wall " +
                 "quad is one huge flat plane and the canyon reads as a corridor, not rock.")]
        public float wallNoise = 4f;
        public float wallNoiseScale = 0.012f;
        [Tooltip("Vertical subdivisions per wall. Two points over a 140 m wall gives one " +
                 "30 m facet that fills the screen; 7 gives rock.")]
        public int wallSteps = 7;

        // Submesh order — the renderer is given one material per entry, in this order.
        const int SubFloor = 0;
        const int SubWall = 1;
        const int SubStripe = 2;
        const int SubPylon = 3;
        const int SubGatePost = 4;
        const int SubGateBeam = 5;
        const int SubKerbWhite = 6;
        const int SubKerbRed = 7;
        const int SubWallBand = 8;      // alternating strata band
        const int SubChevron = 9;       // corner signage
        const int SubMesa = 10;         // distant silhouettes
        const int SubCount = 11;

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
            // Flat floor at y=0: the collision plane, the centreline and the kerbs all assume
            // it, and a dip here buried the kerbs 2.8 m under the floor.
            new Vector2(-0.74f, 0.00f),
            new Vector2(0.00f, 0.00f),
            new Vector2(0.74f, 0.00f),
            new Vector2(0.74f, 0.32f),
            new Vector2(0.88f, 0.34f),
            new Vector2(0.88f, 0.64f),
            new Vector2(1.00f, 0.66f),
            new Vector2(1.00f, 1.00f)
        };

        static bool IsFloor(Vector2 p) => p.y <= 0.02f;

        /// <summary>
        /// Cross-section generated from <see cref="wallSteps"/> so the walls are subdivided
        /// into readable facets: rim → wall → floor → wall → rim.
        /// </summary>
        Vector2[] BuildProfile()
        {
            int steps = Mathf.Clamp(wallSteps, 1, 24);
            var pts = new List<Vector2>(steps * 2 + 3);

            // Near-vertical wall with a slight outward lean. Leaning all the way to 1.0 made
            // a 14 m-over-140 m ramp, which reads as a smooth slope rather than a cliff.
            const float rimX = 0.84f;

            // Left side, rim first, walking down to the floor edge.
            for (int i = steps; i >= 1; i--)
            {
                float t = i / (float)steps;
                pts.Add(new Vector2(-Mathf.Lerp(FloorHalf, rimX, t), t));
            }

            pts.Add(new Vector2(-FloorHalf, 0f));
            pts.Add(new Vector2(0f, 0f));
            pts.Add(new Vector2(FloorHalf, 0f));

            // Right side, floor edge up to the rim.
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                pts.Add(new Vector2(Mathf.Lerp(FloorHalf, rimX, t), t));
            }

            return pts.ToArray();
        }

        /// <summary>Half-width of the drivable floor as a fraction of the profile's outer edge.</summary>
        const float FloorHalf = 0.74f;

        /// <summary>Metres of world space per texture tile. Constant texel density everywhere.</summary>
        const float SurfaceUvScale = 5f;

        // Sampled from the project's reference art (2026-12-03): saturated terracotta and
        // maroon rock, cool mint atmosphere. Flat colour, no textures.
        static readonly Color FloorColor = Hex(0x3F4148);   // asphalt — the reference road is grey
        static readonly Color WallColor = Hex(0xA85E30);    // terracotta
        static readonly Color StripeColor = Hex(0xF0EEE6);  // white road marking
        static readonly Color PylonColor = Hex(0x581830);   // deep maroon
        static readonly Color GatePostColor = Hex(0x281810); // near black
        static readonly Color GateBeamColor = Hex(0xE8A030); // amber
        static readonly Color KerbWhite = Hex(0xF0EDE4);
        static readonly Color KerbRed = Hex(0xC03028);
        static readonly Color WallBandColor = Hex(0x8F4A26);   // darker stratum
        static readonly Color ChevronColor = Hex(0xF0E8E0);
        static readonly Color MesaColor = Hex(0xB06A44);

        static Color Hex(int rgb) => new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f);

        // Baked light direction, matching the sun's rotation so the vertex-shaded canyon and
        // the lit props agree.
        static readonly Vector3 BakedLight = new Vector3(-0.36f, 0.74f, -0.57f).normalized;

        /// <summary>
        /// Directional shading baked into the vertex colour. Flat faces keep hard edges because
        /// every quad owns its vertices, and the canyon needs no realtime lights or shadows.
        /// </summary>
        static Color Shade(Color baseColor, Vector3 normal)
        {
            float lambert = Mathf.Clamp01(Vector3.Dot(normal.normalized, BakedLight));
            float v = 0.42f + 0.58f * lambert;
            return new Color(baseColor.r * v, baseColor.g * v, baseColor.b * v, 1f);
        }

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
        float[] _halfWidth = System.Array.Empty<float>();
        float[] _wallHeight = System.Array.Empty<float>();
        float[] _roof = System.Array.Empty<float>();

        // Fillet path only: the two collision edges in metres from the centreline, and what
        // the builder found wrong with them.
        float[] _edgeLeft = System.Array.Empty<float>();
        float[] _edgeRight = System.Array.Empty<float>();
        float _filletMinRadius;
        CoursePath.TightCorner[] _tooTight = System.Array.Empty<CoursePath.TightCorner>();
        int _geometryViolations;
        BoostRing[] _rings = System.Array.Empty<BoostRing>();
        float _startStraightMetres;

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

        Vector3 WaypointAt(int i)
        {
            Vector3 p = ToWorld(waypoints[i]);
            if (waypointHeights != null && i < waypointHeights.Length)
                p.y = waypointHeights[i];
            return p;
        }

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
                    Vector3 p0 = WaypointAt((i - 1 + n) % n);
                    Vector3 p1 = WaypointAt(i);
                    Vector3 p2 = WaypointAt((i + 1) % n);
                    Vector3 p3 = WaypointAt((i + 2) % n);

                    for (int k = 0; k < splineResolution; k++)
                        dense.Add(CatmullRom(p0, p1, p2, p3, k / (float)splineResolution));
                }
                dense.Add(dense[0]);

                // The source nodes sit unevenly, and a spline through them leaves kinks with
                // almost no radius. Sweeping a 100 m corridor round a 1 m kink folds the mesh
                // inside out and buries the road in its own walls, so the path is relaxed
                // until every corner can actually be flown.
                RelaxPath(dense, targetRadius: relaxTargetRadius, window: relaxWindow,
                          maxRounds: relaxRounds, maxDrift: relaxMaxDrift,
                          out float minRadius, out float drift);

                Debug.Log($"[Sora] path relaxed: min radius {minRadius:0} m, " +
                          $"max drift from source {drift:0} m");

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

        /// <summary>
        /// Resolves the authored sections into per-sample width/height, then smooths them.
        /// Two wide box passes put roughly 450 m between a wide valley and a narrow slot:
        /// at 400 km/h a hard edge would be an invisible wall, not a design choice.
        /// </summary>
        void BuildSections(int segs)
        {
            _halfWidth = new float[segs];
            _wallHeight = new float[segs];
            _roof = new float[segs];

            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)segs;
                float w = halfWidth;
                float h = wallHeight;
                float r = 0f;

                for (int z = 0; z < sections.Length; z++)
                {
                    CourseSection sec = sections[z];
                    float a = Mathf.Min(sec.start, sec.end);
                    float b = Mathf.Max(sec.start, sec.end);
                    if (t >= a && t < b)
                    {
                        w = sec.halfWidth;
                        h = sec.wallHeight;
                        r = sec.roof ? 1f : 0f;
                    }
                }

                _halfWidth[i] = w;
                _wallHeight[i] = h;
                _roof[i] = r;
            }

            SmoothCircular(_halfWidth, 30);
            SmoothCircular(_halfWidth, 30);
            SmoothCircular(_wallHeight, 30);
            SmoothCircular(_wallHeight, 30);

            // A corridor wider than the corner it is cutting folds over itself on the inside
            // edge and shows sky through the floor. Cap the width against the local radius,
            // then smooth the cap so the track narrows into tight corners instead of snapping.
            float[] radius = WindowRadius(_samples, 6);
            for (int i = 0; i < segs; i++)
                _halfWidth[i] = Mathf.Min(_halfWidth[i], Mathf.Max(radius[i] * 0.7f, 8f));

            SmoothCircular(_halfWidth, 6);
            SmoothCircular(_halfWidth, 6);
        }

        static void SmoothCircular(float[] values, int radius)
        {
            int n = values.Length;
            var copy = new float[n];

            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int k = -radius; k <= radius; k++)
                    sum += values[((i + k) % n + n) % n];
                copy[i] = sum / (2 * radius + 1);
            }

            System.Array.Copy(copy, values, n);
        }

        /// <summary>
        /// Smooths a closed polyline (whose last point duplicates the first) one box-blur pass
        /// at a time until no corner is tighter than <paramref name="targetRadius"/>. A box
        /// blur leaves straights exactly where they are and only rounds corners, so the layout
        /// keeps its shape while the kinks disappear.
        /// </summary>
        static void RelaxPath(List<Vector3> dense, float targetRadius, int window,
                              int maxRounds, float maxDrift,
                              out float minRadius, out float drift)
        {
            int n = dense.Count - 1;
            minRadius = 0f;
            drift = 0f;
            if (n < 8) return;

            var original = new Vector3[n];
            for (int i = 0; i < n; i++) original[i] = dense[i];

            var next = new Vector3[n];
            var prev = new Vector3[n];
            int k = Mathf.Clamp(window, 1, 8);

            for (int round = 0; round < maxRounds; round++)
            {
                for (int i = 0; i < n; i++) prev[i] = dense[i];

                bool movedAny = false;

                for (int i = 0; i < n; i++)
                {
                    int a = ((i - k) % n + n) % n;
                    int c = (i + k) % n;

                    // Wide enough already: leave it exactly where the author put it. This is
                    // the whole difference from a blur — untouched corners keep the turn count.
                    if (CornerRadius(dense[a], dense[i], dense[c]) >= targetRadius)
                    {
                        next[i] = dense[i];
                        continue;
                    }

                    int p = ((i - 1) % n + n) % n;
                    int q = (i + 1) % n;

                    // A wide local average: corner cutting toward the immediate neighbours
                    // cannot bridge a 4 m cusp at 2.4 m sample spacing, it just stalls. The
                    // kernel is only applied where the radius is too small, so wide corners
                    // keep their exact authored shape.
                    int w = Mathf.Clamp(k * 2, 2, 16);
                    Vector3 sum = Vector3.zero;
                    for (int j = -w; j <= w; j++)
                        sum += dense[((i + j) % n + n) % n];

                    Vector3 smoothed = sum / (2 * w + 1);
                    next[i] = Vector3.Lerp(dense[i], smoothed, 0.6f);
                    movedAny = true;
                }

                for (int i = 0; i < n; i++) dense[i] = next[i];

                float moved = 0f;
                for (int i = 0; i < n; i++)
                    moved = Mathf.Max(moved, Vector3.Distance(original[i], dense[i]));

                // Past the drift budget it has stopped rounding corners and started redrawing
                // the circuit: undo the pass and stop.
                if (moved > maxDrift)
                {
                    for (int i = 0; i < n; i++) dense[i] = prev[i];
                    break;
                }

                if (!movedAny) break;
            }

            drift = 0f;
            for (int i = 0; i < n; i++)
                drift = Mathf.Max(drift, Vector3.Distance(original[i], dense[i]));

            minRadius = 99999f;
            for (int i = 0; i < n; i++)
            {
                int a = ((i - k) % n + n) % n;
                int c = (i + k) % n;
                minRadius = Mathf.Min(minRadius, CornerRadius(dense[a], dense[i], dense[c]));
            }

            dense[n] = dense[0];
        }

        /// <summary>
        /// Corner radius from the turn angle between two segments. The circumradius formula
        /// fails here: a 180 degree reversal and a straight line both have zero triangle area,
        /// so a cusp reads as infinitely wide and is never rounded.
        /// </summary>
        static float CornerRadius(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 v1 = b - a;
            Vector3 v2 = c - b;

            float l1 = v1.magnitude;
            float l2 = v2.magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return 99999f;

            float angle = Vector3.Angle(v1, v2) * Mathf.Deg2Rad;
            if (angle < 1e-4f) return 99999f;

            return (0.5f * (l1 + l2)) / angle;
        }

        /// <summary>
        /// Counts distinct corners on the baked path, measured the same way as the hand count:
        /// a run of turning samples (gaps of two allowed) whose total turn reaches 20 degrees.
        /// Printed in the build log so "how many turns" is never a guess.
        /// </summary>
        static int CountTurns(Sample[] samples, out float tightest)
        {
            int n = samples == null ? 0 : samples.Length;
            tightest = 99999f;
            if (n < 8) return 0;

            int corners = 0;
            int i = 0;
            const float turnThreshold = 1.9f;   // deg per 10 m ~= a 300 m radius

            while (i < n)
            {
                if (Mathf.Abs(TurnRate(samples, i)) < turnThreshold) { i++; continue; }

                float sum = 0f;
                int gap = 0;
                int j = i;

                while (j < n)
                {
                    float rate = TurnRate(samples, j);

                    if (Mathf.Abs(rate) >= turnThreshold)
                    {
                        gap = 0;
                        sum += rate;
                        float radius = 10f / (Mathf.Abs(rate) * Mathf.Deg2Rad);
                        if (radius < tightest) tightest = radius;
                    }
                    else if (++gap > 2) break;

                    j++;
                }

                if (Mathf.Abs(sum) >= 20f) corners++;
                i = Mathf.Max(j, i + 1);
            }

            return corners;
        }

        static float TurnRate(Sample[] s, int i)
        {
            int n = s.Length;
            Vector3 a = s[(i - 1 + n) % n].position;
            Vector3 b = s[i].position;
            Vector3 c = s[(i + 1) % n].position;

            Vector3 v1 = b - a;
            Vector3 v2 = c - b;

            float cross = v1.x * v2.z - v1.z * v2.x;
            float dot = v1.x * v2.x + v1.z * v2.z;
            float angle = Mathf.Atan2(cross, dot) * Mathf.Rad2Deg;

            float segment = 0.5f * (v1.magnitude + v2.magnitude);
            return angle * (10f / Mathf.Max(segment, 0.01f));
        }

        /// <summary>Smallest corner radius anywhere on a closed polyline, measured over a window.</summary>
        static float MinRadius(List<Vector3> pts, int k)
        {
            int n = pts.Count - 1;
            if (n < 8) return 99999f;

            float min = 99999f;

            for (int i = 0; i < n; i++)
            {
                Vector3 a = pts[((i - k) % n + n) % n];
                Vector3 b = pts[i];
                Vector3 c = pts[((i + k) % n + n) % n];

                float la = Vector3.Distance(a, b);
                float lb = Vector3.Distance(b, c);
                float lc = Vector3.Distance(a, c);

                float area2 = Mathf.Abs((b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x));
                if (area2 < 1e-3f) continue;

                float r = (la * lb * lc) / (2f * area2);
                if (r < min) min = r;
            }

            return min;
        }

        /// <summary>Per-sample corner radius over a window, for the width clamp.</summary>
        static float[] WindowRadius(Sample[] samples, int k)
        {
            int n = samples.Length;
            var radii = new float[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 a = samples[((i - k) % n + n) % n].position;
                Vector3 b = samples[i].position;
                Vector3 c = samples[((i + k) % n + n) % n].position;

                radii[i] = CornerRadius(a, b, c);
            }

            return radii;
        }

        // Read-only access for tooling: the footprint dump and the overlap probe.
        public int SegmentCount => _samples == null ? 0 : _samples.Length;
        public Vector3 SamplePosition(int i) => _samples[i].position;
        public float SampleHalfWidth(int i) => _halfWidth.Length > i ? _halfWidth[i] : halfWidth;
        public float SampleWallHeight(int i) => _wallHeight.Length > i ? _wallHeight[i] : wallHeight;

        /// <summary>Metres from the centreline to the left collision edge (fillet path).</summary>
        public float SampleLeftEdge(int i) =>
            _edgeLeft.Length > i ? _edgeLeft[i] : SampleCollisionEdge(i);

        /// <summary>Metres from the centreline to the right collision edge (fillet path).</summary>
        public float SampleRightEdge(int i) =>
            _edgeRight.Length > i ? _edgeRight[i] : SampleCollisionEdge(i);

        /// <summary>The spline path's collision edge: the profile's floor, not its rim.</summary>
        float SampleCollisionEdge(int i) =>
            _halfWidth.Length > i ? _halfWidth[i] * FloorHalf : halfWidth;

        /// <summary>Collision edge to collision edge at a sample.</summary>
        public float RoadWidthAt(int i) => SampleLeftEdge(i) + SampleRightEdge(i);

        public bool UsesFilletPath => filletPath;
        public float MinFilletRadius => _filletMinRadius;
        public CoursePath.TightCorner[] TooTightCorners => _tooTight;

        /// <summary>Speed gates on the course, in lap order.</summary>
        public BoostRing[] Rings => _rings;

        /// <summary>Length of the straight the start line was moved to.</summary>
        public float StartStraightMetres => _startStraightMetres;

        public int GridSlotCount => Mathf.Max(1, gridSlots);

        /// <summary>
        /// Where grid slot <paramref name="slot"/> sits, on the road behind the start line.
        /// This is the hook a multiplayer field is placed through.
        /// </summary>
        public Vector3 GridSlotPosition(int slot)
        {
            StartGrid.SlotOffset(slot, gridSlots, gridLaneSpacing, gridRowSpacing, gridFirstRowBack,
                                 out float lateral, out float back);

            Sample s = Interpolate(-back);

            // The grid sits in the air, at the altitude the race is flown at — not on the road.
            return s.position + s.lateral * lateral + Vector3.up * SpawnAltitude;
        }

        public Quaternion GridSlotRotation(int slot)
        {
            StartGrid.SlotOffset(slot, gridSlots, gridLaneSpacing, gridRowSpacing, gridFirstRowBack,
                                 out _, out float back);

            return RotationAt(-back);
        }

        /// <summary>Emitted geometry that landed inside the flyable corridor. Must be zero.</summary>
        public int GeometryViolations => _geometryViolations;

        public Vector3 SpawnPoint => PointAt(0f) + Vector3.up * (filletPath ? targetAltitude : 34f);

        /// <summary>Height above the local road the aircraft starts at, and the altitude the
        /// assist holds when the player gives no pitch input.</summary>
        public float SpawnAltitude => filletPath ? targetAltitude : 34f;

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
            int best = 0;
            float bestSq = float.MaxValue;

            for (int i = 0; i < _samples.Length; i++)
            {
                // XZ only: the samples now carry height, so a flat plane must not be matched
                // by its vertical offset.
                float dx = _samples[i].position.x - worldPosition.x;
                float dz = _samples[i].position.z - worldPosition.z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Floor height at a world position, interpolated along the segment so it is continuous
        /// rather than stepping once per sample. Used by collision and by the chase camera.
        /// </summary>
        public float FloorHeightAt(Vector3 worldPosition)
        {
            if (_samples == null || _samples.Length == 0) return 0f;

            int i = NearestIndex(worldPosition);
            int j = (i + 1) % _samples.Length;

            Vector3 a = _samples[i].position;
            Vector3 b = _samples[j].position;

            float dx = b.x - a.x;
            float dz = b.z - a.z;
            float lenSq = dx * dx + dz * dz;

            if (lenSq < 1e-4f) return a.y;

            float f = Mathf.Clamp01(((worldPosition.x - a.x) * dx +
                                     (worldPosition.z - a.z) * dz) / lenSq);
            return Mathf.Lerp(a.y, b.y, f);
        }

        /// <summary>Local wall height at a world position, for the camera clamp.</summary>
        public float WallHeightAt(Vector3 worldPosition)
        {
            if (filletPath) return ceilingHeight;
            if (_wallHeight == null || _wallHeight.Length == 0) return wallHeight;
            return _wallHeight[NearestIndex(worldPosition)];
        }

        /// <summary>
        /// True when a world point sits inside the flyable corridor, plus a margin. This is the
        /// check that keeps posts, rails and scenery out of the space the aircraft occupies —
        /// the corridor's collision edge is the boundary, not the visible bank.
        /// </summary>
        public bool InsideCorridor(Vector3 p, float margin)
        {
            if (_samples == null || _samples.Length == 0) return false;

            int i = NearestIndex(p);
            Sample s = _samples[i];
            float lat = Vector3.Dot(p - s.position, s.lateral);
            float floorY = FloorHeightAt(p);

            float left, right, bottom, top;

            if (filletPath && _edgeLeft.Length > i)
            {
                left = _edgeLeft[i];
                right = _edgeRight[i];
                bottom = floorY + flyFloor;
                top = floorY + ceilingHeight;
            }
            else
            {
                float edge = _halfWidth.Length > i ? _halfWidth[i] * FloorHalf : halfWidth;
                left = right = edge;
                bottom = floorY;
                top = floorY + (_wallHeight.Length > i ? _wallHeight[i] : wallHeight);
            }

            return Mathf.Abs(lat) < (lat >= 0f ? right : left) + margin &&
                   p.y >= bottom - 0.5f && p.y <= top + 0.5f;
        }

        // ---- Collision --------------------------------------------------------

        public void Resolve(ref PlaneState s, PlaneProfile p)
        {
            if (_samples == null || _samples.Length == 0) return;

            int i = NearestIndex(s.position);
            Sample sm = _samples[i];
            float lateral = Vector3.Dot(s.position - sm.position, sm.lateral);

            // The floor climbs and falls with the circuit; the ceiling rides above it.
            float floorY = FloorHeightAt(s.position);

            if (filletPath)
            {
                // The two edges are not mirror images, and the aircraft flies in a band above
                // the road rather than on it.
                FlightSim.ResolveCorridor(ref s, _edgeLeft[i], _edgeRight[i], lateral, sm.lateral,
                                          floorY + flyFloor, floorY + ceilingHeight, p);
                return;
            }

            // Collide against the FLOOR edge, not the outer profile edge — the wall bases
            // start at FloorHalf, so using halfWidth would let the plane inside the rock.
            FlightSim.ResolveCorridor(ref s, _halfWidth[i] * FloorHalf, lateral, sm.lateral,
                                      floorY, floorY + _wallHeight[i], p);
        }

        // ---- Mesh -------------------------------------------------------------

        public void Build()
        {
            if (filletPath)
            {
                BuildFillet();
                return;
            }

            int segs = Mathf.Max(48, segments);
            BuildSamples(segs);
            BuildSections(segs);

            float tightestTurn;
            int turns = CountTurns(_samples, out tightestTurn);
            Debug.Log($"[Sora] layout: {turns} turns, tightest radius {tightestTurn:0} m");

            var verts = new List<Vector3>(segs * 16);
            var colors = new List<Color>(segs * 16);
            var subs = new List<int>[SubCount];
            for (int i = 0; i < SubCount; i++) subs[i] = new List<int>(segs * 6);

            // Corridor: the cross-section profile swept along the path.
            // Vertices are NOT shared between quads — that is what produces the faceted
            // flat-shaded look of the reference art. Sharing them would average the normals
            // and turn the canyon back into a smooth tube.
            Vector2[] profile = BuildProfile();
            int ringSize = profile.Length;

            Vector3 Point(int si, int k)
            {
                Sample s = _samples[si];
                Vector2 pr = profile[k];

                float lateral = pr.x * _halfWidth[si];
                float height = pr.y * _wallHeight[si];

                if (theme == CourseTheme.Sky)
                    height = pr.y * Mathf.Min(_wallHeight[si], skyBankHeight);

                // Only displace rock, never the drivable floor: noise on the floor would
                // break the analytic collision bounds.
                bool wall = !IsFloor(pr);

                if (wall && wallNoise > 0.01f)
                {
                    float n = Mathf.PerlinNoise(
                        s.position.x * wallNoiseScale + k * 7.31f,
                        s.position.z * wallNoiseScale + k * 2.17f);

                    lateral += (n - 0.5f) * wallNoise;
                    height += (n - 0.5f) * wallNoise * 0.6f;
                }

                return s.position + s.lateral * lateral + Vector3.up * height;
            }

            for (int i = 0; i < segs; i++)
            {
                Sample a = _samples[i];
                Sample b = _samples[(i + 1) % segs];

                for (int k = 0; k < ringSize - 1; k++)
                {
                    Vector2 mid = (profile[k] + profile[k + 1]) * 0.5f;
                    bool floor = IsFloor(mid);

                    Vector3 desired = floor
                        ? Vector3.up
                        : -a.lateral * Mathf.Sign(mid.x == 0f ? 1f : mid.x);

                    // Alternate strata bands up the wall: horizontal colour banding is the
                    // cheapest way to read a rock face as layered geology rather than a slab.
                    int sub = floor
                        ? SubFloor
                        : ((k % 2 == 0) ? SubWall : SubWallBand);

                    AddQuadFlat(verts, subs[sub],
                                Point(i, k), Point(i, k + 1),
                                Point((i + 1) % segs, k + 1), Point((i + 1) % segs, k),
                                desired);
                }

                // Tunnel roof: one slab from rim to rim, facing down into the corridor.
                if (theme == CourseTheme.Canyon && _roof[i] > 0.5f && _roof[(i + 1) % segs] > 0.5f)
                {
                    int rim = ringSize - 1;
                    AddQuadFlat(verts, subs[SubWallBand],
                                Point(i, 0), Point(i, rim),
                                Point((i + 1) % segs, rim), Point((i + 1) % segs, 0),
                                Vector3.down);
                }
            }

            // ---- Plateau --------------------------------------------------------
            // The canyon is cut into high ground, not floating in it. Bands run outward from
            // each rim and stop short of any other stretch of lap, so they can never cover a
            // road, then drop off a cliff so the world ends in a drop rather than a line.
            // Skipped in the sky theme: there is no ground to cut into.
            if (theme == CourseTheme.Canyon)
            {
                float cap = Mathf.Max(1300f, CircuitRadius() * 1.5f);
                const float step = 60f;
                const int arcGap = 15;
                const float margin = 30f;
                int rimIndex = ringSize - 1;
                int violations = 0;

                bool InsideRoad(Vector3 p)
                {
                    int m = NearestIndex(p);
                    Sample s = _samples[m];
                    float lat = Mathf.Abs((p.x - s.position.x) * s.lateral.x +
                                          (p.z - s.position.z) * s.lateral.z);
                    return lat < _halfWidth[m] * FloorHalf;
                }

                float Reach(int si, float sign)
                {
                    Sample s = _samples[si];
                    float reach = 0f;

                    for (float d = step; d <= cap; d += step)
                    {
                        Vector3 p = s.position + s.lateral * sign * (_halfWidth[si] + d);
                        bool blocked = false;

                        for (int other = 0; other < segs; other++)
                        {
                            int gap = Mathf.Min(Mathf.Abs(si - other), segs - Mathf.Abs(si - other));
                            if (gap < arcGap) continue;

                            Vector3 q = _samples[other].position;
                            float limit = _halfWidth[other] + margin;
                            float dx = p.x - q.x;
                            float dz = p.z - q.z;

                            if (dx * dx + dz * dz < limit * limit) { blocked = true; break; }
                        }

                        if (blocked) break;
                        reach = d;
                    }

                    return reach;
                }

                Vector3 Extend(Vector3 rim, Vector3 dir, float d)
                {
                    Vector3 p = rim + dir * d;
                    float n = Mathf.PerlinNoise(p.x * 0.004f, p.z * 0.004f);
                    p.y += (n - 0.5f) * 70f * Mathf.Clamp01(d / 350f);
                    return p;
                }

                float[] rings = { 0.35f, 0.7f, 1f };

                for (int i = 0; i < segs; i++)
                {
                    int j = (i + 1) % segs;

                    for (int side = 0; side < 2; side++)
                    {
                        float sign = side == 0 ? -1f : 1f;
                        int k = side == 0 ? 0 : rimIndex;

                        float reachA = Reach(i, sign);
                        float reachB = Reach(j, sign);
                        if (reachA < step || reachB < step) continue;

                        Vector3 rimA = Point(i, k);
                        Vector3 rimB = Point(j, k);
                        Vector3 dirA = _samples[i].lateral * sign;
                        Vector3 dirB = _samples[j].lateral * sign;

                        Vector3 prevA = rimA;
                        Vector3 prevB = rimB;

                        for (int r = 0; r < rings.Length; r++)
                        {
                            Vector3 nextA = Extend(rimA, dirA, reachA * rings[r]);
                            Vector3 nextB = Extend(rimB, dirB, reachB * rings[r]);

                            if (InsideRoad(nextA)) violations++;
                            if (InsideRoad(nextB)) violations++;

                            AddQuadFlat(verts, subs[SubMesa], prevA, prevB, nextB, nextA, Vector3.up);

                            prevA = nextA;
                            prevB = nextB;
                        }

                        AddQuadFlat(verts, subs[SubMesa], prevA, prevB,
                                    prevB + Vector3.down * 260f, prevA + Vector3.down * 260f,
                                    (dirA + dirB).normalized);
                    }
                }

                if (violations > 0)
                    Debug.LogWarning($"[Sora] plateau: {violations} vertices landed on the road — " +
                                     "the reach check is too loose for this layout");
                else
                    Debug.Log("[Sora] plateau: clear of the road");
            }

            // Red/white kerbs along both floor edges — the reference's readability trick,
            // and the thing that makes the racing line legible at speed.
            const float kerbWidth = 5f;
            const int kerbRun = 6;
            for (int i = 0; i < segs; i++)
            {
                Sample a = _samples[i];
                Sample b = _samples[(i + 1) % segs];
                bool white = (i / kerbRun) % 2 == 0;

                foreach (float side in new[] { -1f, 1f })
                {
                    int j = (i + 1) % segs;
                    float edgeA = _halfWidth[i] * FloorHalf;
                    float edgeB = _halfWidth[j] * FloorHalf;

                    Vector3 ai = a.position + a.lateral * side * (edgeA - kerbWidth) + Vector3.up * 0.09f;
                    Vector3 ao = a.position + a.lateral * side * edgeA + Vector3.up * 0.09f;
                    Vector3 bi = b.position + b.lateral * side * (edgeB - kerbWidth) + Vector3.up * 0.09f;
                    Vector3 bo = b.position + b.lateral * side * edgeB + Vector3.up * 0.09f;

                    AddQuadFlat(verts, subs[white ? SubKerbWhite : SubKerbRed],
                                ai, ao, bo, bi, Vector3.up);
                }
            }

            // Centreline, dashed so it reads as a road at speed rather than a painted stripe.
            for (int i = 0; i < segs; i++)
            {
                if ((i / 4) % 2 != 0) continue;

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
                                   + sm.lateral * sign * (_halfWidth[i] * FloorHalf - 3f)
                                   + Vector3.up * 17f;
                    AddBox(verts, subs[SubPylon], foot,
                           sm.lateral * 5f, Vector3.up * 34f, sm.tangent * 5f);
                }
            }

            // Chevron signage on the outside of every real turn. This is the reference's
            // "dynamic corners": the track tells you which way it goes before you reach it.
            int chevronStride = Mathf.Max(6, segs / 60);
            for (int i = 0; i < segs; i += chevronStride)
            {
                Sample a = _samples[i];
                Sample next = _samples[(i + 1) % segs];

                float curvature = a.curvature;
                if (curvature < 1f / 320f) continue;      // straights get none

                // Turn direction from the lateral change of the tangent.
                float side = Mathf.Sign(Vector3.Dot(
                    Vector3.Cross(a.tangent, next.tangent), Vector3.up));
                if (side == 0f) side = 1f;

                // Outside of the corner.
                Vector3 outward = a.lateral * side;
                Vector3 basePos = a.position + outward * (_halfWidth[i] * FloorHalf - 1.5f)
                                  + Vector3.up * (_wallHeight[i] * 0.18f);

                for (int c = 0; c < 3; c++)
                {
                    Vector3 p = basePos + a.tangent * (c * 7f);
                    AddBox(verts, subs[SubChevron], p,
                           outward * 1.0f, Vector3.up * 7f, a.tangent * 5f);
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

                float postOffset = Mathf.Max(_halfWidth[idx] * FloorHalf - 4f, 6f);
                float postHeight = _wallHeight[idx] * 0.7f;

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

            // The world beyond the rim.
            if (theme == CourseTheme.Canyon)
                BuildWilderness(verts, subs);

            BuildStructures(verts, subs);

            // A tunnel belongs to the canyon; in the open sky the same section is just low bank.
            if (theme == CourseTheme.Canyon)
                BuildTunnel(verts, subs);

            if (theme == CourseTheme.Sky)
            {
                BuildSkyFences(verts, subs);
                BuildCloudSea(verts, subs);
                BuildFloatingIslands(verts, subs);
            }

            CommitMesh(verts, subs);
        }

        /// <summary>
        /// The fillet corridor: an exact-arc path, a fixed road width split by the corner, and
        /// a band of sky the aircraft is contained in.
        /// <para>Nothing here narrows the road to fit a corner. A corner that cannot hold the
        /// width is reported in <see cref="TooTightCorners"/>, and any emitted geometry that
        /// lands inside the flyable corridor is counted in <see cref="GeometryViolations"/>,
        /// so the probe can fail the build instead of shipping a map that looks wide and
        /// flies narrow.</para>
        /// </summary>
        void BuildFillet()
        {
            _geometryViolations = 0;

            CoursePath.Path path = CoursePath.Build(waypoints, waypointHeights, cornerRadii,
                                                    filletMinRadius, filletMaxRadius, sampleSpacing);

            int segs = path.positions.Length;
            if (segs == 0)
            {
                Debug.LogError("[Sora] fillet path: needs at least three waypoints");
                return;
            }

            _samples = new Sample[segs];
            for (int i = 0; i < segs; i++)
            {
                Vector3 t = path.tangents[i];
                _samples[i] = new Sample
                {
                    position = path.positions[i],
                    tangent = t,
                    lateral = Vector3.Cross(Vector3.up, t).normalized,
                    curvature = path.curvature[i]
                };
            }

            _perimeter = path.perimeter;
            _filletMinRadius = path.minRadius;
            _tooTight = path.tooTight;

            CourseEdges.Build(path.curvature, roadWidth, innerClearance, minSide,
                              edgeSmoothing, path.spacing, out _edgeLeft, out _edgeRight);

            // The start line goes in the middle of the longest straight, so the grid is never
            // laid out in a corner. Everything downstream is relative to arc 0.
            MoveStartToStraight();

            SmoothProfile();

            // Kept meaningful for tooling that still reads the old tables.
            _halfWidth = new float[segs];
            _wallHeight = new float[segs];
            _roof = new float[segs];
            for (int i = 0; i < segs; i++)
            {
                _halfWidth[i] = roadWidth * 0.5f;
                _wallHeight[i] = ceilingHeight;
            }

            var verts = new List<Vector3>(segs * 16);
            var subs = new List<int>[SubCount];
            for (int i = 0; i < SubCount; i++) subs[i] = new List<int>(segs * 6);

            BuildFilletRoad(verts, subs);
            BuildStartLine(verts, subs);
            BuildFilletGates(verts, subs);
            BuildFilletFences(verts, subs);
            BuildBoostRings(verts, subs);
            BuildCloudSea(verts, subs);
            BuildFloatingIslands(verts, subs);

            CommitMesh(verts, subs);

            Debug.Log($"[Sora] fillet course: {segs} samples, perimeter {_perimeter:0} m, " +
                      $"road {roadWidth:0} m, min corner radius {_filletMinRadius:0.0} m, " +
                      $"{_tooTight.Length} corners under the {filletMinRadius:0} m floor, " +
                      $"{_geometryViolations} geometry violations, " +
                      $"{_rings.Length} boost rings, start on a {_startStraightMetres:0} m straight");

            for (int i = 0; i < _tooTight.Length; i++)
                Debug.LogWarning($"[Sora] corner {_tooTight[i].node} cannot reach " +
                                 $"{filletMinRadius:0} m: it got {_tooTight[i].radius:0.0} m " +
                                 $"on a {_tooTight[i].turnDeg:0} degree turn");
        }

        /// <summary>
        /// Rounds the vertical profile. Node heights are interpolated linearly along the path,
        /// which leaves a crease at every node; two wide box passes turn that into a road.
        /// </summary>
        void SmoothProfile()
        {
            int n = _samples.Length;
            if (n < 8) return;

            int radius = Mathf.Max(1, Mathf.RoundToInt(120f / Mathf.Max(_perimeter / n, 0.01f) * 0.5f));

            for (int pass = 0; pass < 2; pass++)
            {
                var y = new float[n];
                for (int i = 0; i < n; i++) y[i] = _samples[i].position.y;

                for (int i = 0; i < n; i++)
                {
                    float sum = 0f;
                    for (int k = -radius; k <= radius; k++)
                        sum += y[((i + k) % n + n) % n];

                    Vector3 p = _samples[i].position;
                    p.y = sum / (2 * radius + 1);
                    _samples[i].position = p;
                }
            }
        }

        /// <summary>
        /// Rotates the sample table so arc 0 sits in the middle of the longest straight. The
        /// source trace starts wherever its author started, which on this layout was an 89
        /// degree corner — no place to put a grid.
        /// </summary>
        void MoveStartToStraight()
        {
            int n = _samples.Length;
            if (n == 0) return;

            var curvature = new float[n];
            for (int i = 0; i < n; i++) curvature[i] = _samples[i].curvature;

            int start = StartGrid.BestStartIndex(curvature, _perimeter / n, 300f,
                                                 out float straight);
            _startStraightMetres = straight;

            if (start <= 0) return;

            Rotate(_samples, start);
            Rotate(_edgeLeft, start);
            Rotate(_edgeRight, start);

            Debug.Log($"[Sora] start line moved {start} samples to the middle of a " +
                      $"{straight:0} m straight");
        }

        static void Rotate<T>(T[] values, int by)
        {
            int n = values.Length;
            if (n == 0 || by <= 0) return;

            var copy = new T[n];
            for (int i = 0; i < n; i++) copy[i] = values[(i + by) % n];
            System.Array.Copy(copy, values, n);
        }

        /// <summary>
        /// The start line: a chequered band across the road at arc 0, and a painted box for
        /// every grid slot behind it.
        /// </summary>
        void BuildStartLine(List<Vector3> verts, List<int>[] subs)
        {
            int segs = _samples.Length;
            if (segs == 0) return;

            const int columns = 24;
            const float bandDepth = 6f;
            const float lift = 0.1f;

            Sample a = Interpolate(0f);
            Sample b = Interpolate(bandDepth);

            float width = _edgeLeft[0] + _edgeRight[0];
            float column = width / columns;

            for (int c = 0; c < columns; c++)
            {
                float x0 = -_edgeLeft[0] + c * column;
                float x1 = x0 + column;
                int sub = (c % 2 == 0) ? SubStripe : SubGatePost;

                AddQuadFlat(verts, subs[sub],
                            a.position + a.lateral * x0 + Vector3.up * lift,
                            a.position + a.lateral * x1 + Vector3.up * lift,
                            b.position + b.lateral * x1 + Vector3.up * lift,
                            b.position + b.lateral * x0 + Vector3.up * lift,
                            Vector3.up);
            }

            // Slot boxes. The grid is the multiplayer field's parking spaces, so they are
            // painted where the planes actually go rather than implied by the band.
            const float halfWidth = 9f;
            const float halfLength = 13f;
            const float lineWidth = 0.6f;

            for (int slot = 0; slot < GridSlotCount; slot++)
            {
                StartGrid.SlotOffset(slot, gridSlots, gridLaneSpacing, gridRowSpacing,
                                     gridFirstRowBack, out float lateral, out float back);

                Sample s = Interpolate(-back);
                Vector3 centre = s.position + s.lateral * lateral + Vector3.up * lift;
                Vector3 right = s.lateral;
                Vector3 fwd = s.tangent;

                AddBox(verts, subs[SubStripe], centre + fwd * halfLength,
                       right * (2f * halfWidth), Vector3.up * 0.12f, fwd * lineWidth);
                AddBox(verts, subs[SubStripe], centre - fwd * halfLength,
                       right * (2f * halfWidth), Vector3.up * 0.12f, fwd * lineWidth);
                AddBox(verts, subs[SubStripe], centre - right * halfWidth,
                       right * lineWidth, Vector3.up * 0.12f, fwd * (2f * halfLength));
                AddBox(verts, subs[SubStripe], centre + right * halfWidth,
                       right * lineWidth, Vector3.up * 0.12f, fwd * (2f * halfLength));
            }
        }

        /// <summary>
        /// Speed rings along the lap. Each one is placed on the flattest sample near its slot,
        /// so a ring is never planted in the middle of a corner where it cannot be taken.
        /// </summary>
        void BuildBoostRings(List<Vector3> verts, List<int>[] subs)
        {
            int segs = _samples.Length;
            if (segs == 0 || ringSpacing <= 1f) return;

            int count = Mathf.Max(1, Mathf.RoundToInt(_perimeter / ringSpacing));
            var rings = new List<BoostRing>(count);

            float radius = Mathf.Min(ringRadius, roadWidth * 0.5f - 4f);
            int search = Mathf.Max(1, Mathf.RoundToInt(60f / (_perimeter / segs)));

            for (int k = 0; k < count; k++)
            {
                int idx = Mathf.RoundToInt(_perimeter * (k + 0.5f) / count / (_perimeter / segs)) % segs;

                int best = idx;
                for (int d = -search; d <= search; d++)
                {
                    int j = ((idx + d) % segs + segs) % segs;
                    if (Mathf.Abs(_samples[j].curvature) < Mathf.Abs(_samples[best].curvature))
                        best = j;
                }

                Sample s = _samples[best];
                Vector3 centre = s.position + Vector3.up * targetAltitude;

                rings.Add(new BoostRing { centre = centre, forward = s.tangent, radius = radius });

                BuildRingMesh(verts, subs[SubGateBeam], centre, s.tangent, s.lateral, radius);
            }

            _rings = rings.ToArray();
        }

        /// <summary>A hoop of boxes: 28 segments, so it reads as a ring rather than a polygon.</summary>
        static void BuildRingMesh(List<Vector3> verts, List<int> tris, Vector3 centre,
                                  Vector3 forward, Vector3 lateral, float radius)
        {
            const int segments = 28;
            Vector3 up = Vector3.Cross(forward, lateral).normalized;

            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;

                Vector3 p0 = centre + (lateral * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * radius;
                Vector3 p1 = centre + (lateral * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * radius;

                Vector3 mid = (p0 + p1) * 0.5f;
                Vector3 outward = (mid - centre).normalized;

                AddBox(verts, tris, mid, p1 - p0, outward * 2.2f, forward * 2.2f);
            }
        }

        void BuildFilletRoad(List<Vector3> verts, List<int>[] subs)
        {
            int segs = _samples.Length;
            const float bankRun = 14f;
            const float lipRun = 6f;
            float bank = skyBankHeight;
            const float kerbWidth = 5f;
            const int kerbRun = 6;

            Vector3 P(int si, float lateral, float height)
            {
                Sample s = _samples[si];
                return s.position + s.lateral * lateral + Vector3.up * height;
            }

            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % segs;
                float li = _edgeLeft[i], ri = _edgeRight[i];
                float lj = _edgeLeft[j], rj = _edgeRight[j];

                // The road itself: one quad edge to edge, so the floor can never be narrower
                // than the collision edges say it is.
                AddQuadFlat(verts, subs[SubFloor],
                            P(i, -li, 0f), P(i, ri, 0f), P(j, rj, 0f), P(j, -lj, 0f),
                            Vector3.up);

                // Banks rise outward from the edges, so nothing solid stands inside them.
                AddQuadFlat(verts, subs[SubWall],
                            P(i, -li, 0f), P(j, -lj, 0f),
                            P(j, -(lj + bankRun), bank), P(i, -(li + bankRun), bank),
                            Vector3.up);
                AddQuadFlat(verts, subs[SubWall],
                            P(i, ri, 0f), P(j, rj, 0f),
                            P(j, rj + bankRun, bank), P(i, ri + bankRun, bank),
                            Vector3.up);

                // A lip on top of each bank, so the boundary reads as ground and not as a
                // paper edge against the sky.
                AddQuadFlat(verts, subs[SubWallBand],
                            P(i, -(li + bankRun), bank), P(j, -(lj + bankRun), bank),
                            P(j, -(lj + bankRun + lipRun), bank), P(i, -(li + bankRun + lipRun), bank),
                            Vector3.up);
                AddQuadFlat(verts, subs[SubWallBand],
                            P(i, ri + bankRun, bank), P(j, rj + bankRun, bank),
                            P(j, rj + bankRun + lipRun, bank), P(i, ri + bankRun + lipRun, bank),
                            Vector3.up);

                bool white = (i / kerbRun) % 2 == 0;
                AddQuadFlat(verts, subs[white ? SubKerbWhite : SubKerbRed],
                            P(i, -li, 0.09f), P(i, -li + kerbWidth, 0.09f),
                            P(j, -lj + kerbWidth, 0.09f), P(j, -lj, 0.09f),
                            Vector3.up);
                AddQuadFlat(verts, subs[white ? SubKerbWhite : SubKerbRed],
                            P(i, ri - kerbWidth, 0.09f), P(i, ri, 0.09f),
                            P(j, rj, 0.09f), P(j, rj - kerbWidth, 0.09f),
                            Vector3.up);

                if ((i / 4) % 2 == 0)
                {
                    int s0 = verts.Count;
                    verts.Add(P(i, -1.4f, 0.08f));
                    verts.Add(P(i, 1.4f, 0.08f));
                    verts.Add(P(j, -1.4f, 0.08f));
                    verts.Add(P(j, 1.4f, 0.08f));
                    subs[SubStripe].AddRange(new[] { s0 + 0, s0 + 2, s0 + 3, s0 + 0, s0 + 3, s0 + 1 });
                }
            }
        }

        void BuildFilletGates(List<Vector3> verts, List<int>[] subs)
        {
            int segs = _samples.Length;
            if (segs == 0) return;

            int gateCount = Mathf.Max(2, Mathf.RoundToInt(_perimeter / Mathf.Max(50f, gateSpacing)));
            _gateArc = new float[gateCount];
            for (int g = 0; g < gateCount; g++)
                _gateArc[g] = _perimeter * (g + 1) / gateCount;

            const float postMargin = 8f;
            float postTop = ceilingHeight + 6f;

            for (int g = 0; g < gateCount; g++)
            {
                int idx = Mathf.RoundToInt((float)(g + 1) / gateCount * segs) % segs;
                Sample sm = _samples[idx];

                float left = _edgeLeft[idx] + postMargin;
                float right = _edgeRight[idx] + postMargin;

                foreach (float sign in new[] { -1f, 1f })
                {
                    float offset = sign < 0f ? left : right;
                    Vector3 post = sm.position + sm.lateral * sign * offset +
                                   Vector3.up * (postTop * 0.5f);

                    AddBox(verts, subs[SubGatePost], post,
                           sm.lateral * 7f, Vector3.up * postTop, sm.tangent * 7f);

                    if (InsideCorridor(post, 0f)) _geometryViolations++;
                }

                // The beam rides above the ceiling, so the aircraft passes under it and it can
                // never cross the chase view.
                Vector3 beam = sm.position +
                               sm.lateral * ((right - left) * 0.5f) +
                               Vector3.up * (postTop + 3f);

                AddBox(verts, subs[SubGateBeam], beam,
                       sm.lateral * (left + right), Vector3.up * 6f, sm.tangent * 7f);

                // The gate on the line is the start/finish gantry, not the hundredth
                // checkpoint, so it gets a chequered banner.
                if (g == gateCount - 1)
                    AddStartBanner(verts, subs, sm, left, right, postTop);
            }
        }

        void AddStartBanner(List<Vector3> verts, List<int>[] subs, Sample s,
                            float left, float right, float postTop)
        {
            const int panels = 12;
            const float depth = 8f;

            float panel = (left + right) / panels;

            for (int i = 0; i < panels; i++)
            {
                float x = -left + (i + 0.5f) * panel;
                Vector3 centre = s.position + s.lateral * x + Vector3.up * (postTop + 2f);
                int sub = (i % 2 == 0) ? SubStripe : SubGatePost;

                AddBox(verts, subs[sub], centre,
                       s.lateral * panel, Vector3.up * depth, s.tangent * 1.2f);
            }
        }

        void BuildFilletFences(List<Vector3> verts, List<int>[] subs)
        {
            int segs = _samples.Length;
            if (segs == 0) return;

            const float margin = 6f;
            float top = ceilingHeight + 6f;
            float step = _perimeter / segs;

            int postStride = Mathf.Max(1, Mathf.RoundToInt(fenceSpacing / step));
            int railStride = Mathf.Max(1, Mathf.RoundToInt(30f / step));

            for (int i = 0; i < segs; i += postStride)
            {
                Sample s = _samples[i];
                foreach (float sign in new[] { -1f, 1f })
                {
                    float offset = (sign < 0f ? _edgeLeft[i] : _edgeRight[i]) + margin;
                    Vector3 foot = s.position + s.lateral * sign * offset;

                    AddBox(verts, subs[SubGateBeam], foot + Vector3.up * (top * 0.5f),
                           s.tangent * 1.2f, Vector3.up * top, s.lateral * 1.2f);

                    if (InsideCorridor(foot + Vector3.up * (top * 0.5f), 0f))
                        _geometryViolations++;
                }
            }

            // Rails are laid in short chords rather than post to post: a long chord across the
            // outside of a corner cuts back inside the collision edge.
            // Only the top rail exists. A low rail at bank height is redundant with the bank
            // itself, and when the aircraft is banked near the edge it cuts straight across the
            // chase view — the exact defect this corridor was rebuilt to remove.
            foreach (float rail in new[] { top })
            {
                for (int i = 0; i < segs; i += railStride)
                {
                    int j = (i + railStride) % segs;
                    Sample a = _samples[i];
                    Sample b = _samples[j];

                    foreach (float sign in new[] { -1f, 1f })
                    {
                        float oa = (sign < 0f ? _edgeLeft[i] : _edgeRight[i]) + margin;
                        float ob = (sign < 0f ? _edgeLeft[j] : _edgeRight[j]) + margin;

                        Vector3 ra = a.position + a.lateral * sign * oa + Vector3.up * rail;
                        Vector3 rb = b.position + b.lateral * sign * ob + Vector3.up * rail;

                        AddBox(verts, subs[SubChevron], (ra + rb) * 0.5f,
                               rb - ra, Vector3.up * 0.7f, a.lateral * 0.45f);

                        if (InsideCorridor((ra + rb) * 0.5f, 0f)) _geometryViolations++;
                    }
                }
            }
        }

        /// <summary>Uploads the generated geometry and gives every submesh its material.</summary>
        void CommitMesh(List<Vector3> verts, List<int>[] subs)
        {
            var mesh = new Mesh { name = "GrayboxCorridor" };
            // Unshared vertices made this exceed 65k on the long circuit.
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);

            // World-space UVs: every quad is projected along its own dominant axis, so texel
            // density is constant however the mesh was generated and tiling follows metres.
            // This is what lets textured materials work on procedural geometry with no UV work.
            var uvs = new List<Vector2>(verts.Count);

            for (int i = 0; i + 3 < verts.Count; i += 4)
            {
                Vector3 n = Vector3.Cross(verts[i + 1] - verts[i], verts[i + 2] - verts[i]);
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);

                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = verts[i + k] / SurfaceUvScale;

                    if (ay >= ax && ay >= az) uvs.Add(new Vector2(p.x, p.z));
                    else if (ax >= az) uvs.Add(new Vector2(p.z, p.y));
                    else uvs.Add(new Vector2(p.x, p.y));
                }
            }

            if (uvs.Count == verts.Count) mesh.SetUVs(0, uvs);
            else Debug.LogWarning($"[Sora] UV mismatch: {uvs.Count} uvs for {verts.Count} vertices");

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
                MakeTexturedMaterial(new Color(0.88f, 0.89f, 0.93f), "asphalt_albedo", "asphalt_normal"),
                MakeTexturedMaterial(new Color(1.00f, 0.80f, 0.66f), "rock_albedo", "rock_normal"),
                MakeMaterial(StripeColor),
                MakeMaterial(PylonColor), MakeMaterial(GatePostColor), MakeMaterial(GateBeamColor),
                MakeMaterial(KerbWhite), MakeMaterial(KerbRed),
                MakeTexturedMaterial(new Color(0.80f, 0.54f, 0.42f), "rock_albedo", "rock_normal"),
                MakeMaterial(ChevronColor),
                MakeTexturedMaterial(new Color(1.00f, 0.84f, 0.70f), "rock_albedo", "rock_normal")
            };
        }

        /// <summary>
        /// Textured material for procedural geometry. Textures live in Resources so they ship in
        /// the player build, and UVs are world-projected, so tiling is in metres.
        /// </summary>
        static Material MakeTexturedMaterial(Color tint, string albedo, string normal)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Standard");

            var mat = new Material(shader) { name = albedo };

            Texture2D albedoMap = Resources.Load<Texture2D>("Textures/" + albedo);
            if (albedoMap != null && mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", albedoMap);

            Texture2D normalMap = Resources.Load<Texture2D>("Textures/" + normal);
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);

            return mat;
        }

        /// <summary>
        /// How far the sampled path reaches from its own centre. Everything outside the circuit
        /// — mesas, the plateau's outward reach — is sized from this, so a longer track does
        /// not end up with scenery landing on the road.
        /// </summary>
        float CircuitRadius()
        {
            if (_samples == null || _samples.Length == 0) return 600f;

            Vector3 centre = Vector3.zero;
            for (int i = 0; i < _samples.Length; i++) centre += _samples[i].position;
            centre /= _samples.Length;

            float radius = 0f;
            for (int i = 0; i < _samples.Length; i++)
            {
                float dx = _samples[i].position.x - centre.x;
                float dz = _samples[i].position.z - centre.z;
                radius = Mathf.Max(radius, Mathf.Sqrt(dx * dx + dz * dz));
            }

            return Mathf.Max(radius, 200f);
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
        /// Sky theme boundary: a visible fence at the exact radius the collision uses. The
        /// collision clamps laterally at any altitude, so a low bank alone would be an
        /// invisible wall — the fence is what makes the barrier honest.
        /// </summary>
        void BuildSkyFences(List<Vector3> verts, List<int>[] subs)
        {
            int n = _samples.Length;
            if (n == 0) return;

            int stride = Mathf.Max(6, n / 70);
            const float postHeight = 48f;

            for (int i = 0; i < n; i += stride)
            {
                int j = (i + stride) % n;
                Sample s = _samples[i];
                Sample t = _samples[j];

                float edgeA = _halfWidth[i] * FloorHalf;
                float edgeB = _halfWidth[j] * FloorHalf;

                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 a = s.position + s.lateral * (sign * edgeA);
                    Vector3 b = t.position + t.lateral * (sign * edgeB);

                    AddBox(verts, subs[SubGateBeam], a + Vector3.up * (postHeight * 0.5f),
                           s.tangent * 1.2f, Vector3.up * postHeight, s.lateral * 1.2f);

                    // Only two rails: one on the bank top and one overhead. Beams at eye level
                    // (14/28/42 m) cut straight across the chase view.
                    foreach (float rail in new[] { 8f, 44f })
                    {
                        Vector3 ra = a + Vector3.up * rail;
                        Vector3 rb = b + Vector3.up * rail;

                        AddBox(verts, subs[SubChevron], (ra + rb) * 0.5f,
                               rb - ra, Vector3.up * 0.7f, s.lateral * 0.45f);
                    }
                }
            }
        }

        /// <summary>The cloud sea far below the circuit: a faceted layer, not a flat plane.</summary>
        void BuildCloudSea(List<Vector3> verts, List<int>[] subs)
        {
            Vector3 centre = PathCentre();
            const float size = 9000f;
            const int cells = 7;
            float cell = size * 2f / cells;
            const float y = -260f;

            for (int x = 0; x < cells; x++)
            {
                for (int z = 0; z < cells; z++)
                {
                    float x0 = centre.x - size + x * cell;
                    float z0 = centre.z - size + z * cell;
                    float h = y + Mathf.PerlinNoise(x0 * 0.0008f, z0 * 0.0008f) * 55f;

                    AddQuadFlat(verts, subs[SubChevron],
                                new Vector3(x0, h, z0),
                                new Vector3(x0 + cell, h, z0),
                                new Vector3(x0 + cell, h, z0 + cell),
                                new Vector3(x0, h, z0 + cell),
                                Vector3.up);
                }
            }
        }

        /// <summary>Floating islands: a flat top and an inverted base, scattered outside the lap.</summary>
        void BuildFloatingIslands(List<Vector3> verts, List<int>[] subs)
        {
            Vector3 centre = PathCentre();
            float radius = CircuitRadius();
            const int count = 26;
            int dropped = 0;
            int kept = 0;

            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.5f) / count * Mathf.PI * 2f;
                float distance = radius * 0.55f + radius * 1.0f * Hash01(i * 17 + 5);

                var c = new Vector3(
                    centre.x + Mathf.Cos(angle) * distance,
                    200f + 150f * Hash01(i * 29 + 7),
                    centre.z + Mathf.Sin(angle) * distance);

                float w = 90f + 130f * Hash01(i * 31 + 11);
                float d = 90f + 130f * Hash01(i * 37 + 13);
                float top = c.y + 26f + 34f * Hash01(i * 41 + 3);
                float bottom = c.y - 130f - 170f * Hash01(i * 43 + 9);

                // Islands are scattered by angle around the centre, and the circuit is not a
                // circle, so some of them used to hang straight over the road. Test the whole
                // footprint, not a handful of points: an island is 90-220 m across and the road
                // is 120 m wide, so sample points let the road slip between them.
                if (IslandHitsCorridor(c, w, d, bottom, top, 40f))
                {
                    dropped++;
                    continue;
                }

                kept++;

                AddMesa(verts, subs[SubMesa], c, w, d, w * 0.9f, d * 0.9f, c.y, top);
                AddMesa(verts, subs[SubMesa], c, w, d, w * 0.16f, d * 0.16f, c.y, bottom);
            }

            if (dropped > 0)
                Debug.Log($"[Sora] islands: kept {kept}, dropped {dropped} that reached the corridor");
        }

        /// <summary>
        /// True when an island's footprint rectangle reaches into the flyable corridor. Exact
        /// rather than sampled, so a road cannot slip between probe points.
        /// </summary>
        bool IslandHitsCorridor(Vector3 centre, float halfX, float halfZ,
                                float bottom, float top, float margin)
        {
            int n = _samples.Length;
            if (n == 0) return false;

            for (int i = 0; i < n; i++)
            {
                Sample s = _samples[i];
                float floorY = s.position.y;

                bool fillet = filletPath && _edgeLeft.Length > i;
                float low = floorY + (fillet ? flyFloor : 0f);
                float high = floorY + (fillet ? ceilingHeight : SampleWallHeight(i));

                if (top < low || bottom > high) continue;

                float reach = Mathf.Max(SampleLeftEdge(i), SampleRightEdge(i)) + margin;

                float dx = Mathf.Max(0f, Mathf.Abs(s.position.x - centre.x) - halfX);
                float dz = Mathf.Max(0f, Mathf.Abs(s.position.z - centre.z) - halfZ);

                if (dx * dx + dz * dz < reach * reach) return true;
            }

            return false;
        }

        Vector3 PathCentre()
        {
            Vector3 centre = Vector3.zero;
            for (int i = 0; i < _samples.Length; i++) centre += _samples[i].position;
            centre /= Mathf.Max(1, _samples.Length);
            centre.y = 0f;
            return centre;
        }

        /// <summary>
        /// The built world: a start gantry, a rock arch, a landmark mast and low-poly clouds.
        /// Everything is built from the same flat-shaded kit as the canyon, so it cannot look
        /// pasted in, and none of it collides. No crowds — the circuit stays wilderness.
        /// </summary>
        void BuildStructures(List<Vector3> verts, List<int>[] subs)
        {
            int n = _samples.Length;
            if (n == 0) return;

            // ---- Start gantry with "01" ----------------------------------------
            // Just ahead of the grid, not on it: the aircraft spawns on the start line, so a
            // gantry there sits behind the camera and is never seen.
            int gantryIdx = Mathf.Clamp((int)(n * 0.03f), 0, n - 1);
            Sample start = _samples[gantryIdx];
            float edge = _halfWidth[gantryIdx] * FloorHalf;
            const float gantryHeight = 70f;

            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 post = start.position + start.lateral * sign * (edge + 8f)
                               + Vector3.up * (gantryHeight * 0.5f);
                AddBox(verts, subs[SubGatePost], post,
                       start.lateral * 9f, Vector3.up * gantryHeight, start.tangent * 9f);
            }

            Vector3 beam = start.position + Vector3.up * (gantryHeight + 7f);
            AddBox(verts, subs[SubGateBeam], beam,
                   start.lateral * (edge * 2f + 26f), Vector3.up * 14f, start.tangent * 10f);

            // "01" on the face the aircraft approaches from. lateral is the viewer's right,
            // so laying the digits out along +lateral reads left to right.
            Vector3 face = start.position + Vector3.up * (gantryHeight + 7f) - start.tangent * 6f;
            AddDigit(verts, subs[SubStripe], face - start.lateral * 7f,
                     start.lateral, Vector3.up, start.tangent, 0, 9f);
            AddDigit(verts, subs[SubStripe], face + start.lateral * 7f,
                     start.lateral, Vector3.up, start.tangent, 1, 9f);

            // ---- Rock arch over the track -------------------------------------
            int archIdx = Mathf.Clamp((int)(n * 0.30f), 0, n - 1);
            Sample a = _samples[archIdx];
            float legOut = _halfWidth[archIdx] + 40f;
            float archTop = _wallHeight[archIdx] + 90f;

            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 foot = a.position + a.lateral * sign * legOut
                               + Vector3.up * (_wallHeight[archIdx] - 10f);
                Vector3 tip = a.position + a.lateral * sign * (legOut * 0.42f)
                              + Vector3.up * archTop;

                AddBox(verts, subs[SubMesa], (foot + tip) * 0.5f,
                       a.tangent * 26f, tip - foot, a.lateral * 22f);
            }

            AddBox(verts, subs[SubMesa], a.position + Vector3.up * (archTop + 10f),
                   a.lateral * (legOut * 1.05f), Vector3.up * 24f, a.tangent * 28f);

            // ---- Landmark mast with a dish ------------------------------------
            int towerIdx = Mathf.Clamp((int)(n * 0.62f), 0, n - 1);
            Sample tw = _samples[towerIdx];
            Vector3 mastBase = tw.position + tw.lateral * (_halfWidth[towerIdx] + 180f);

            AddBox(verts, subs[SubGatePost], mastBase + Vector3.up * 140f,
                   new Vector3(12f, 0f, 0f), Vector3.up * 280f, new Vector3(0f, 0f, 12f));

            AddBox(verts, subs[SubMesa], mastBase + Vector3.up * 292f + tw.tangent * 12f,
                   tw.lateral * 84f,
                   (Vector3.up * 0.5f + tw.tangent * 0.86f) * 10f,
                   tw.tangent * 84f);
        }

        /// <summary>A seven-segment style digit from boxes, laid out in the (right, up) plane.</summary>
        static void AddDigit(List<Vector3> v, List<int> t, Vector3 centre,
                             Vector3 right, Vector3 up, Vector3 depth, int digit, float h)
        {
            float w = h * 0.6f;
            float bar = h * 0.14f;
            Vector3 d = depth * 1.2f;

            void Bar(float ox, float oy, float rw, float uh)
            {
                AddBox(v, t, centre + right * ox + up * oy, right * rw, up * uh, d);
            }

            if (digit == 1)
            {
                Bar(0f, 0f, bar, h);
                return;
            }

            Bar(-w * 0.5f, 0f, bar, h);
            Bar(w * 0.5f, 0f, bar, h);
            Bar(0f, h * 0.5f - bar * 0.5f, w, bar);
            Bar(0f, -h * 0.5f + bar * 0.5f, w, bar);
        }

        /// <summary>
        /// Tunnel dressing: a portal frame at each mouth and amber light strips along the
        /// walls. The roof itself is emitted by the corridor sweep.
        /// </summary>
        void BuildTunnel(List<Vector3> verts, List<int>[] subs)
        {
            int n = _samples.Length;
            if (n == 0 || _roof.Length != n) return;

            for (int i = 0; i < n; i++)
            {
                bool on = _roof[i] > 0.5f;
                bool before = _roof[(i - 1 + n) % n] > 0.5f;
                bool after = _roof[(i + 1) % n] > 0.5f;

                if (on && !before) AddPortal(verts, subs, i, 1f);
                if (on && !after) AddPortal(verts, subs, i, -1f);

                // Light strips every few samples: the tunnel has to read as lit from inside.
                if (on && i % 6 == 0)
                {
                    Sample s = _samples[i];
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        Vector3 p = s.position
                                    + s.lateral * sign * (_halfWidth[i] * 0.88f)
                                    + Vector3.up * (_wallHeight[i] * 0.55f);

                        AddBox(verts, subs[SubGateBeam], p,
                               s.lateral * 2f, Vector3.up * 2.5f, s.tangent * 14f);
                    }
                }
            }
        }

        void AddPortal(List<Vector3> verts, List<int>[] subs, int i, float facing)
        {
            Sample s = _samples[i];
            float half = _halfWidth[i];
            float h = _wallHeight[i];
            Vector3 offset = s.tangent * (facing * 6f);

            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 post = s.position + s.lateral * sign * (half + 5f)
                               + Vector3.up * (h * 0.5f) + offset;

                AddBox(verts, subs[SubGatePost], post,
                       s.lateral * 12f, Vector3.up * (h + 8f), s.tangent * 14f);
            }

            Vector3 lintel = s.position + Vector3.up * (h + 4f) + offset;
            AddBox(verts, subs[SubGateBeam], lintel,
                   s.lateral * (half * 2f + 24f), Vector3.up * 14f, s.tangent * 14f);
        }

        /// <summary>
        /// The world outside the corridor: giant mesas on the horizon and monoliths hanging
        /// over the track. None of it collides — the aircraft is contained by the corridor —
        /// so it exists purely to give the canyon somewhere to be.
        /// </summary>
        void BuildWilderness(List<Vector3> verts, List<int>[] subs)
        {
            Vector3 centre = Vector3.zero;
            for (int i = 0; i < _samples.Length; i++)
                centre += _samples[i].position;
            centre /= _samples.Length;

            // Mesas on the horizon, tall enough to clear the rim from the wide sections.
            const int mesaCount = 20;
            for (int m = 0; m < mesaCount; m++)
            {
                float angle = (m + 0.5f) / mesaCount * Mathf.PI * 2f;
                float distance = CircuitRadius() + 350f + 900f * Hash01(m * 17 + 3);

                var c = new Vector3(centre.x + Mathf.Cos(angle) * distance, 0f,
                                    centre.z + Mathf.Sin(angle) * distance);

                float bw = 150f + 220f * Hash01(m * 31 + 7);
                float bd = 150f + 220f * Hash01(m * 53 + 11);
                float top = 320f + 480f * Hash01(m * 97 + 13);

                AddMesa(verts, subs[SubMesa], c, bw, bd, bw * 0.62f, bd * 0.62f, -70f, top);
            }

            // Monoliths hanging just above the rim, not in orbit: from the chase camera a
            // rock at 300 m is out of frame, but one clearing the wall by 60 m is dead ahead.
            const int shardCount = 7;
            for (int s = 0; s < shardCount; s++)
            {
                // The first is pinned further down the opening straight so it is inside the
                // camera's vertical field of view, not above it.
                int idx = s == 0
                    ? 68 % _samples.Length
                    : Mathf.FloorToInt(Hash01(s * 13 + 5) * _samples.Length) % _samples.Length;

                Sample sm = _samples[idx];

                float lateral = (Hash01(s * 7 + 1) - 0.5f) * 220f;
                float altitude = _wallHeight[idx] + 45f + 95f * Hash01(s * 29 + 9);

                Vector3 c = sm.position + sm.lateral * lateral + Vector3.up * altitude;

                Quaternion rot = Quaternion.Euler(
                    Hash01(s * 41 + 2) * 360f,
                    Hash01(s * 43 + 4) * 360f,
                    Hash01(s * 47 + 6) * 360f);

                float w = s == 0 ? 110f : 60f + 90f * Hash01(s * 59 + 8);
                float h = s == 0 ? 70f : 35f + 55f * Hash01(s * 61 + 10);
                float d = s == 0 ? 90f : 60f + 90f * Hash01(s * 67 + 12);

                AddBox(verts, subs[SubMesa], c,
                       rot * Vector3.right * w, rot * Vector3.up * h, rot * Vector3.forward * d);
            }
        }

        /// <summary>Truncated four-sided mesa: four sloped faces and a flat cap.</summary>
        static void AddMesa(List<Vector3> v, List<int> t, Vector3 centre,
                            float bx, float bz, float tx, float tz, float baseY, float topY)
        {
            Vector3 b0 = new Vector3(centre.x - bx, baseY, centre.z - bz);
            Vector3 b1 = new Vector3(centre.x + bx, baseY, centre.z - bz);
            Vector3 b2 = new Vector3(centre.x + bx, baseY, centre.z + bz);
            Vector3 b3 = new Vector3(centre.x - bx, baseY, centre.z + bz);

            Vector3 t0 = new Vector3(centre.x - tx, topY, centre.z - tz);
            Vector3 t1 = new Vector3(centre.x + tx, topY, centre.z - tz);
            Vector3 t2 = new Vector3(centre.x + tx, topY, centre.z + tz);
            Vector3 t3 = new Vector3(centre.x - tx, topY, centre.z + tz);

            AddQuadFlat(v, t, b0, b1, t1, t0, Vector3.back);
            AddQuadFlat(v, t, b1, b2, t2, t1, Vector3.right);
            AddQuadFlat(v, t, b2, b3, t3, t2, Vector3.forward);
            AddQuadFlat(v, t, b3, b0, t0, t3, Vector3.left);
            AddQuadFlat(v, t, t0, t1, t2, t3, Vector3.up);
        }

        /// <summary>Deterministic 0..1 hash — baked meshes must not use UnityEngine.Random.</summary>
        static float Hash01(int n)
        {
            n = (n << 13) ^ n;
            int h = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
            return h / 2147483647f;
        }

        /// <summary>
        /// Emits a quad with its own four vertices — unshared, so RecalculateNormals produces
        /// a per-face normal and the surface reads as faceted rock.
        /// <para>Winding is chosen against <paramref name="desired"/>, so a back-facing surface
        /// cannot be authored by hand — the cause of this file's two earlier geometry bugs.</para>
        /// </summary>
        static void AddQuadFlat(List<Vector3> v, List<int> t,
                                Vector3 ai, Vector3 bi, Vector3 bj, Vector3 aj,
                                Vector3 desired)
        {
            int b = v.Count;
            v.Add(ai); v.Add(bi); v.Add(bj); v.Add(aj);

            Vector3 normal = Vector3.Cross(bi - ai, bj - ai);

            if (Vector3.Dot(normal, desired) >= 0f)
                t.AddRange(new[] { b + 0, b + 1, b + 2, b + 0, b + 2, b + 3 });
            else
                t.AddRange(new[] { b + 0, b + 2, b + 1, b + 0, b + 3, b + 2 });
        }

        static void AddBox(List<Vector3> v, List<int> t,
                           Vector3 center, Vector3 right, Vector3 up, Vector3 fwd)
        {
            Vector3 r = right * 0.5f, u = up * 0.5f, f = fwd * 0.5f;

            AddQuadFlat(v, t, center - r - u + f, center + r - u + f,
                        center + r + u + f, center - r + u + f, f);
            AddQuadFlat(v, t, center + r - u - f, center - r - u - f,
                        center - r + u - f, center + r + u - f, -f);
            AddQuadFlat(v, t, center + r - u - f, center + r - u + f,
                        center + r + u + f, center + r + u - f, r);
            AddQuadFlat(v, t, center - r - u + f, center - r - u - f,
                        center - r + u - f, center - r + u + f, -r);
            AddQuadFlat(v, t, center - r + u + f, center + r + u + f,
                        center + r + u - f, center - r + u - f, u);
            AddQuadFlat(v, t, center - r - u - f, center + r - u - f,
                        center + r - u + f, center - r - u + f, -u);
        }
    }
}

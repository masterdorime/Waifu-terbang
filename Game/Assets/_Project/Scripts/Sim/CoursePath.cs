using System.Collections.Generic;
using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// A closed racing line built from a control polygon with a circular fillet at every
    /// corner: straights joined by exact arcs, so the corner radius is guaranteed by
    /// construction rather than hoped for from a blur.
    /// <para>A corner gets the radius it was asked for, or the largest one the neighbouring
    /// legs allow. Any corner that still cannot reach <c>minRadius</c> is reported in
    /// <see cref="Path.tooTight"/>, which is the signal to re-author the layout rather than
    /// to let the corridor quietly narrow.</para>
    /// <para>Pure maths on value types: no scene, no assets, identical on every peer.</para>
    /// </summary>
    public static class CoursePath
    {
        /// <summary>A corner that could not reach the radius floor.</summary>
        public struct TightCorner
        {
            public int node;
            public float radius;
            public float turnDeg;
        }

        public sealed class Path
        {
            /// <summary>Arc-length-uniform samples, including height.</summary>
            public Vector3[] positions;

            /// <summary>Unit direction of travel at each sample.</summary>
            public Vector3[] tangents;

            /// <summary>Signed curvature in 1/m. Positive is a right turn.</summary>
            public float[] curvature;

            public float perimeter;
            public float spacing;

            /// <summary>Smallest radius any corner actually got.</summary>
            public float minRadius;

            /// <summary>Corners below the requested floor, in node order.</summary>
            public TightCorner[] tooTight;
        }

        struct Segment
        {
            public bool arc;
            public Vector2 a;          // line start / arc start
            public Vector2 b;          // line end
            public Vector2 centre;     // arc only
            public float radius;       // arc only
            public float phi0;         // arc only: angle of the start point about the centre
            public float dir;          // arc only: +1 anticlockwise in XZ, -1 clockwise
            public float length;
            public float station;      // arc length at the start of the segment
            public float curvature;    // signed, 0 on a line
        }

        struct Corner
        {
            public bool fillet;
            public float radius;
            public float theta;        // turn angle, radians
            public float sign;         // +1 right turn, -1 left turn
            public Vector2 v1, v2;     // unit directions in and out
            public Vector2 arcStart, arcEnd;
            public Vector2 centre;
            public float phi0;
            public float dir;
        }

        const float Epsilon = 1e-4f;

        /// <param name="nodes">Closed control polygon in the XZ plane.</param>
        /// <param name="heights">Height per node, or null for a flat path.</param>
        /// <param name="radii">Radius per node; an entry of 0 or less uses
        /// <paramref name="maxRadius"/>.</param>
        /// <param name="minRadius">The floor every corner must reach.</param>
        /// <param name="maxRadius">Radius used for corners with no explicit one. 0 keeps the
        /// polygon sharp.</param>
        /// <param name="spacing">Target metres between samples.</param>
        public static Path Build(Vector2[] nodes, float[] heights, float[] radii,
                                 float minRadius, float maxRadius, float spacing)
        {
            int n = nodes != null ? nodes.Length : 0;
            if (n < 3) return new Path
            {
                positions = System.Array.Empty<Vector3>(),
                tangents = System.Array.Empty<Vector3>(),
                curvature = System.Array.Empty<float>(),
                tooTight = System.Array.Empty<TightCorner>()
            };

            var corners = new Corner[n];
            var legs = new float[n];

            for (int i = 0; i < n; i++)
            {
                Vector2 prev = nodes[(i - 1 + n) % n];
                Vector2 cur = nodes[i];
                Vector2 next = nodes[(i + 1) % n];

                Vector2 d1 = cur - prev;
                Vector2 d2 = next - cur;
                float l1 = d1.magnitude;
                float l2 = d2.magnitude;
                legs[i] = l2;

                var c = new Corner { v1 = Vector2.up, v2 = Vector2.up };
                if (l1 < Epsilon || l2 < Epsilon)
                {
                    corners[i] = c;
                    continue;
                }

                c.v1 = d1 / l1;
                c.v2 = d2 / l2;

                // In this project's XZ convention a turn from +Z toward +X is a right turn and
                // has a negative 2D cross product.
                float cross = c.v1.x * c.v2.y - c.v1.y * c.v2.x;
                float dot = c.v1.x * c.v2.x + c.v1.y * c.v2.y;
                float theta = Mathf.Atan2(Mathf.Abs(cross), dot);

                // A perfect double-back has an infinite tangent length; clamping the angle
                // keeps the fit finite and lets the corner be reported instead of dividing by
                // zero.
                theta = Mathf.Min(theta, Mathf.PI - 1e-3f);

                c.theta = theta;
                c.sign = cross < 0f ? 1f : -1f;
                c.fillet = theta > 1e-3f;
                c.radius = c.fillet
                    ? (radii != null && i < radii.Length && radii[i] > 0f ? radii[i] : maxRadius)
                    : 0f;
                corners[i] = c;
            }

            FitRadii(corners, legs);

            var tooTight = new List<TightCorner>();
            float minFitted = float.MaxValue;

            for (int i = 0; i < n; i++)
            {
                Corner c = corners[i];
                if (!c.fillet) continue;

                minFitted = Mathf.Min(minFitted, c.radius);
                if (c.radius < minRadius - 1e-3f)
                    tooTight.Add(new TightCorner
                    {
                        node = i,
                        radius = c.radius,
                        turnDeg = c.theta * Mathf.Rad2Deg
                    });
            }

            for (int i = 0; i < n; i++) Layout(corners, nodes, i);

            var segments = new List<Segment>(n * 2);
            var nodeStation = new float[n];
            float station = 0f;

            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Corner c = corners[i];

                if (c.fillet && c.radius > Epsilon)
                {
                    float length = c.radius * c.theta;
                    segments.Add(new Segment
                    {
                        arc = true,
                        a = c.arcStart,
                        b = c.arcEnd,
                        centre = c.centre,
                        radius = c.radius,
                        phi0 = c.phi0,
                        dir = c.dir,
                        length = length,
                        station = station,
                        curvature = c.sign / c.radius
                    });
                    nodeStation[i] = station + length * 0.5f;
                    station += length;
                }
                else
                {
                    nodeStation[i] = station;
                }

                Vector2 from = c.fillet && c.radius > Epsilon ? c.arcEnd : nodes[i];
                Vector2 to = corners[j].fillet && corners[j].radius > Epsilon
                    ? corners[j].arcStart
                    : nodes[j];

                float straight = Vector2.Distance(from, to);
                if (straight > Epsilon)
                {
                    segments.Add(new Segment
                    {
                        arc = false,
                        a = from,
                        b = to,
                        length = straight,
                        station = station
                    });
                    station += straight;
                }
            }

            float perimeter = station;
            int count = Mathf.Max(16, Mathf.RoundToInt(perimeter / Mathf.Max(spacing, 0.01f)));
            float step = perimeter / count;

            var positions = new Vector3[count];
            var tangents = new Vector3[count];
            var curvature = new float[count];

            int cursor = 0;
            for (int i = 0; i < count; i++)
            {
                float s = step * i;
                while (cursor < segments.Count - 1 && segments[cursor].station + segments[cursor].length <= s)
                    cursor++;

                Segment seg = segments[cursor];
                float u = Mathf.Clamp(s - seg.station, 0f, seg.length);

                Vector2 p;
                Vector2 t;

                if (seg.arc)
                {
                    float phi = seg.phi0 + seg.dir * (u / seg.radius);
                    p = seg.centre + new Vector2(Mathf.Cos(phi), Mathf.Sin(phi)) * seg.radius;
                    t = new Vector2(-Mathf.Sin(phi), Mathf.Cos(phi)) * seg.dir;
                }
                else
                {
                    p = Vector2.Lerp(seg.a, seg.b, seg.length > Epsilon ? u / seg.length : 0f);
                    t = (seg.b - seg.a).normalized;
                }

                positions[i] = new Vector3(p.x, HeightAt(nodeStation, heights, s, perimeter), p.y);
                tangents[i] = new Vector3(t.x, 0f, t.y);
                curvature[i] = seg.curvature;
            }

            return new Path
            {
                positions = positions,
                tangents = tangents,
                curvature = curvature,
                perimeter = perimeter,
                spacing = step,
                minRadius = minFitted == float.MaxValue ? 0f : minFitted,
                tooTight = tooTight.ToArray()
            };
        }

        /// <summary>
        /// Shrinks radii until every leg can hold both of its fillets. Tangent length grows
        /// with radius, so scaling the two corners of an over-subscribed leg by the same factor
        /// always converges.
        /// </summary>
        static void FitRadii(Corner[] corners, float[] legs)
        {
            int n = corners.Length;

            for (int pass = 0; pass < 64; pass++)
            {
                bool changed = false;

                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    float ti = Tangent(corners[i]);
                    float tj = Tangent(corners[j]);
                    float sum = ti + tj;
                    if (sum <= legs[i] - Epsilon || sum <= Epsilon) continue;

                    float scale = Mathf.Max(legs[i] - Epsilon, 0f) / sum;
                    corners[i].radius *= scale;
                    corners[j].radius *= scale;
                    changed = true;
                }

                if (!changed) return;
            }
        }

        static float Tangent(Corner c) =>
            c.fillet ? c.radius * Mathf.Tan(c.theta * 0.5f) : 0f;

        /// <summary>Works out where the fillet of one corner starts, ends and turns about.</summary>
        static void Layout(Corner[] corners, Vector2[] nodes, int i)
        {
            Corner c = corners[i];
            if (!c.fillet || c.radius <= Epsilon) return;

            float t = c.radius * Mathf.Tan(c.theta * 0.5f);
            Vector2 cur = nodes[i];

            c.arcStart = cur - c.v1 * t;
            c.arcEnd = cur + c.v2 * t;

            // "Right" of a direction (x, z) in this project is (z, -x): the same lateral the
            // corridor sweep uses.
            Vector2 right = new Vector2(c.v1.y, -c.v1.x);
            c.centre = c.arcStart + right * (c.radius * c.sign);

            Vector2 fromCentre = c.arcStart - c.centre;
            c.phi0 = Mathf.Atan2(fromCentre.y, fromCentre.x);

            // A right turn walks the angle down, a left turn walks it up.
            c.dir = c.sign > 0f ? -1f : 1f;

            corners[i] = c;
        }

        /// <summary>Piecewise-linear height between the stations of the authored nodes.</summary>
        static float HeightAt(float[] station, float[] heights, float s, float perimeter)
        {
            if (heights == null || heights.Length == 0) return 0f;

            int n = station.Length;
            int m = Mathf.Min(n, heights.Length);
            if (m == 0) return 0f;

            for (int i = 0; i < m; i++)
            {
                float a = station[i];
                float b = i + 1 < m ? station[i + 1] : station[0] + perimeter;
                float sa = s < a ? s + perimeter : s;

                if (sa >= a && sa <= b)
                {
                    float span = b - a;
                    float f = span > Epsilon ? (sa - a) / span : 0f;
                    float ha = heights[i];
                    float hb = heights[(i + 1) % m];
                    return Mathf.Lerp(ha, hb, f);
                }
            }

            return heights[0];
        }
    }
}

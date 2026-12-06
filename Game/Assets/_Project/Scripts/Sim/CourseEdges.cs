using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Splits a fixed road width between the two sides of the corridor according to the
    /// corner it is in.
    /// <para>The total width never changes. In a corner the inside edge pulls in to
    /// <c>radius - innerClearance</c> so it can never fold over itself, and the outside edge
    /// takes the remainder. On a straight both sides are half the width.</para>
    /// <para>This is what lets a wide road run through a hairpin: the two legs of the hairpin
    /// face each other with their inside edges, which are the small ones.</para>
    /// </summary>
    public static class CourseEdges
    {
        /// <param name="curvature">Signed curvature per sample, positive for a right turn.</param>
        /// <param name="totalWidth">Collision edge to collision edge, in metres.</param>
        /// <param name="innerClearance">Metres kept between the inside edge and the centre of
        /// curvature, i.e. the radius of the inner edge itself.</param>
        /// <param name="minSide">The narrowest either side may ever get.</param>
        /// <param name="smoothMetres">Distance over which the edge ramps into a corner.</param>
        /// <param name="spacing">Metres between samples.</param>
        /// <param name="left">Distance from the centreline to the left collision edge.</param>
        /// <param name="right">Distance from the centreline to the right collision edge.</param>
        public static void Build(float[] curvature, float totalWidth, float innerClearance,
                                 float minSide, float smoothMetres, float spacing,
                                 out float[] left, out float[] right)
        {
            int n = curvature != null ? curvature.Length : 0;
            left = new float[n];
            right = new float[n];
            if (n == 0) return;

            float half = totalWidth * 0.5f;
            var inside = new float[n];

            for (int i = 0; i < n; i++)
                inside[i] = RawInside(curvature[i], half, innerClearance, minSide);

            // Smooth so the edge ramps into a corner instead of stepping, then re-apply the
            // fold limit. Ending on the limit is what keeps the inside edge honest: the ramp
            // happens on the straights, where the limit does not bind.
            int radius = Mathf.Max(1, Mathf.RoundToInt(smoothMetres / Mathf.Max(spacing, 0.01f) * 0.5f));

            for (int pass = 0; pass < 3; pass++)
            {
                inside = SmoothCircular(inside, radius);

                for (int i = 0; i < n; i++)
                    inside[i] = Mathf.Min(inside[i],
                                          RawInside(curvature[i], half, innerClearance, minSide));
            }

            for (int i = 0; i < n; i++)
            {
                bool rightTurn = curvature[i] > 0f;
                right[i] = rightTurn ? inside[i] : totalWidth - inside[i];
                left[i] = rightTurn ? totalWidth - inside[i] : inside[i];
            }
        }

        static float RawInside(float curvature, float half, float innerClearance, float minSide)
        {
            if (Mathf.Abs(curvature) < 1e-6f) return half;

            float radius = 1f / Mathf.Abs(curvature);
            return Mathf.Clamp(radius - innerClearance, minSide, half);
        }

        static float[] SmoothCircular(float[] values, int radius)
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

            return copy;
        }
    }
}

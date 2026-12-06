using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// How much room there is between two separate stretches of the same lap.
    /// <para>The corridor's edges are not symmetric, so the gap has to be measured against the
    /// edge on the side that actually faces the other stretch — a hairpin's legs face each
    /// other with their inside edges, which are the narrow ones.</para>
    /// <para>Measured centre to centre minus the two facing edges. That over-reads the gap for
    /// stretches that cross at a shallow angle, so it is an approximation; the exact guarantee
    /// that nothing folds is the inside-edge cap in <see cref="CourseEdges"/>.</para>
    /// </summary>
    public static class CourseClearance
    {
        /// <param name="positions">Path samples.</param>
        /// <param name="tangents">Unit direction of travel per sample.</param>
        /// <param name="left">Left collision edge per sample.</param>
        /// <param name="right">Right collision edge per sample.</param>
        /// <param name="perimeter">Total lap length.</param>
        /// <param name="arcGapMetres">Stretches closer than this along the lap are the two
        /// sides of one corner and are not compared.</param>
        /// <returns>The smallest gap in metres; negative means the corridors overlap.</returns>
        public static float Worst(Vector3[] positions, Vector3[] tangents,
                                  float[] left, float[] right, float perimeter,
                                  float arcGapMetres, out int a, out int b)
        {
            a = -1;
            b = -1;

            int n = positions != null ? positions.Length : 0;
            if (n < 4) return float.MaxValue;

            float step = perimeter / n;
            int gap = Mathf.Max(2, Mathf.RoundToInt(arcGapMetres / Mathf.Max(step, 0.01f)));
            float worst = float.MaxValue;

            for (int i = 0; i < n; i++)
            {
                Vector3 pi = positions[i];
                Vector3 li = Vector3.Cross(Vector3.up, tangents[i]);

                for (int j = i + 1; j < n; j++)
                {
                    int span = j - i;
                    if (Mathf.Min(span, n - span) < gap) continue;

                    Vector3 d = positions[j] - pi;
                    d.y = 0f;
                    float distance = d.magnitude;
                    if (distance <= 0f) continue;

                    float sideI = Vector3.Dot(d, li) >= 0f ? right[i] : left[i];

                    Vector3 lj = Vector3.Cross(Vector3.up, tangents[j]);
                    float sideJ = Vector3.Dot(-d, lj) >= 0f ? right[j] : left[j];

                    float clearance = distance - sideI - sideJ;
                    if (clearance < worst)
                    {
                        worst = clearance;
                        a = i;
                        b = j;
                    }
                }
            }

            return worst;
        }
    }
}

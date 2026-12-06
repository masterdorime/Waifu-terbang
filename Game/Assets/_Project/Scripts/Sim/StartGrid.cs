using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Where the start line goes, and how the grid behind it is laid out.
    /// <para>The line belongs in the middle of the longest straight, not at whatever node the
    /// source trace happened to start on — the original start sat on an 89 degree corner.</para>
    /// <para>Pure geometry, so it is testable without a scene and identical on every peer.</para>
    /// </summary>
    public static class StartGrid
    {
        /// <summary>Curvature below this is a straight: a radius over 10 km.</summary>
        const float StraightCurvature = 1e-4f;

        /// <summary>
        /// The sample in the middle of the longest run of straight samples. Returns 0 when
        /// there is no straight at all, so the caller always has a legal index.
        /// </summary>
        /// <param name="straightMetres">Length of the straight that was found.</param>
        public static int BestStartIndex(float[] curvature, float spacing, float minStraightMetres,
                                         out float straightMetres)
        {
            straightMetres = 0f;

            int n = curvature != null ? curvature.Length : 0;
            if (n == 0) return 0;

            int bestLength = 0;
            int bestStart = 0;
            int length = 0;
            int start = 0;

            // Walk twice round so a straight that straddles the seam is seen whole.
            for (int i = 0; i < 2 * n; i++)
            {
                if (Mathf.Abs(curvature[i % n]) < StraightCurvature)
                {
                    if (length == 0) start = i;
                    length++;

                    if (length > bestLength && length <= n)
                    {
                        bestLength = length;
                        bestStart = start;
                    }
                }
                else
                {
                    length = 0;
                }
            }

            if (bestLength == 0) return 0;

            straightMetres = bestLength * spacing;
            return (bestStart + bestLength / 2) % n;
        }

        /// <summary>How many slots sit in the front row. Odd counts get the extra one.</summary>
        public static int FrontRowCount(int count) => (Mathf.Max(1, count) + 1) / 2;

        /// <summary>
        /// Where a grid slot sits: <paramref name="lateral"/> metres right of the centreline
        /// (negative is left) and <paramref name="back"/> metres behind the start line.
        /// </summary>
        public static void SlotOffset(int slot, int count, float laneSpacing, float rowSpacing,
                                      float firstRowBack, out float lateral, out float back)
        {
            count = Mathf.Max(1, count);
            int front = FrontRowCount(count);

            int index;
            int rowCount;

            if (slot < front)
            {
                index = slot;
                rowCount = front;
                back = firstRowBack;
            }
            else
            {
                index = slot - front;
                rowCount = Mathf.Max(1, count - front);
                back = firstRowBack + rowSpacing;
            }

            lateral = (index - (rowCount - 1) * 0.5f) * laneSpacing;
        }
    }
}

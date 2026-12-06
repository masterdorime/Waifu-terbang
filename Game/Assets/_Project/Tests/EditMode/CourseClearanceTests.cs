using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// The gap between two stretches of the same lap, measured against the edges that face
    /// each other. A hairpin's legs face each other with their inside edges, so a symmetric
    /// half-width check would report a gap that is not there.
    /// </summary>
    public class CourseClearanceTests
    {
        /// <summary>Two parallel straights, 300 m apart, running along +Z.</summary>
        static (Vector3[] pos, Vector3[] tan, float[] left, float[] right) ParallelLegs()
        {
            var pos = new Vector3[4];
            var tan = new Vector3[4];
            var left = new float[4];
            var right = new float[4];

            // Samples 0 and 1 are the first leg, 2 and 3 the second.
            pos[0] = new Vector3(0f, 0f, 0f);
            pos[1] = new Vector3(0f, 0f, 100f);
            pos[2] = new Vector3(300f, 0f, 0f);
            pos[3] = new Vector3(300f, 0f, 100f);

            for (int i = 0; i < 4; i++) tan[i] = Vector3.forward;

            // Leg one is narrow on its right (the side facing leg two), wide on its left.
            left[0] = left[1] = 95f;
            right[0] = right[1] = 25f;

            // Leg two is narrow on its left, which faces leg one.
            left[2] = left[3] = 25f;
            right[2] = right[3] = 95f;

            return (pos, tan, left, right);
        }

        [Test]
        public void MeasuresTheGapAgainstTheFacingEdges()
        {
            var (pos, tan, left, right) = ParallelLegs();

            float worst = CourseClearance.Worst(pos, tan, left, right, perimeter: 800f,
                                                arcGapMetres: 100f, out int a, out int b);

            // 300 m apart, minus 25 m on each facing side.
            Assert.AreEqual(250f, worst, 0.01f);
            Assert.AreEqual(0, a);
            Assert.AreEqual(2, b);
        }

        [Test]
        public void ReportsOverlapAsANegativeGap()
        {
            var (pos, tan, left, right) = ParallelLegs();
            pos[2] = new Vector3(40f, 0f, 0f);
            pos[3] = new Vector3(40f, 0f, 100f);

            float worst = CourseClearance.Worst(pos, tan, left, right, perimeter: 800f,
                                                arcGapMetres: 100f, out _, out _);

            Assert.Less(worst, 0f, "40 m apart with 25 m on each side must overlap");
        }

        [Test]
        public void IgnoresStretchesThatAreCloseAlongTheLap()
        {
            var (pos, tan, left, right) = ParallelLegs();

            // 600 m of lap is more than half the circuit, so no pair of samples qualifies as
            // two separate stretches.
            float worst = CourseClearance.Worst(pos, tan, left, right, perimeter: 800f,
                                                arcGapMetres: 600f, out int a, out int b);

            Assert.AreEqual(float.MaxValue, worst);
            Assert.AreEqual(-1, a);
            Assert.AreEqual(-1, b);
        }
    }
}

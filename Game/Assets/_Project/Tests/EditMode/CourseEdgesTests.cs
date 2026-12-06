using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// The corridor is a fixed total width that is split between the two sides by the corner:
    /// the inside edge pulls in so it can never fold, the outside edge takes the remainder.
    /// These tests pin that split and the two invariants the mesh and the collision rely on —
    /// the total never changes, and the inside edge never reaches the centre of curvature.
    /// </summary>
    public class CourseEdgesTests
    {
        const float Width = 120f;
        const float Clearance = 20f;
        const float MinSide = 25f;
        const float Spacing = 10f;

        /// <summary>Zero curvature with one arc of the given radius, in the middle.</summary>
        static float[] Curvature(int n, int from, int to, float radius, float sign)
        {
            var k = new float[n];
            for (int i = from; i < to; i++) k[i] = sign / radius;
            return k;
        }

        static void Build(float[] curvature, out float[] left, out float[] right,
                          float smoothMetres = 80f) =>
            CourseEdges.Build(curvature, Width, Clearance, MinSide, smoothMetres, Spacing,
                              out left, out right);

        [Test]
        public void Straight_SplitsTheWidthEvenly()
        {
            Build(new float[40], out float[] left, out float[] right);

            for (int i = 0; i < left.Length; i++)
            {
                Assert.AreEqual(60f, left[i], 0.01f);
                Assert.AreEqual(60f, right[i], 0.01f);
            }
        }

        [Test]
        public void RightTurn_PullsTheRightEdgeIn()
        {
            Build(Curvature(40, 10, 30, 45f, 1f), out float[] left, out float[] right);

            Assert.AreEqual(25f, right[20], 0.01f, "a 45 m corner leaves 45 - 20 = 25 m inside");
            Assert.AreEqual(95f, left[20], 0.01f, "the outside takes the rest of the 120 m");
        }

        [Test]
        public void LeftTurn_PullsTheLeftEdgeIn()
        {
            Build(Curvature(40, 10, 30, 45f, -1f), out float[] left, out float[] right);

            Assert.AreEqual(25f, left[20], 0.01f);
            Assert.AreEqual(95f, right[20], 0.01f);
        }

        [Test]
        public void WideCorner_StaysSymmetric()
        {
            // A corner wide enough to keep both sides at half width must not be narrowed.
            Build(Curvature(40, 10, 30, 200f, 1f), out float[] left, out float[] right);

            Assert.AreEqual(60f, right[20], 0.01f);
            Assert.AreEqual(60f, left[20], 0.01f);
        }

        [Test]
        public void TotalWidth_IsExactEverywhere()
        {
            Build(Curvature(60, 12, 40, 45f, 1f), out float[] left, out float[] right);

            for (int i = 0; i < left.Length; i++)
                Assert.AreEqual(Width, left[i] + right[i], 0.01f);
        }

        [Test]
        public void InsideEdge_NeverReachesTheCentreOfCurvature()
        {
            foreach (float radius in new[] { 45f, 60f, 90f, 150f })
            {
                float[] k = Curvature(60, 12, 40, radius, 1f);
                Build(k, out float[] left, out float[] right);

                for (int i = 0; i < k.Length; i++)
                {
                    if (Mathf.Abs(k[i]) < 1e-6f) continue;
                    float inside = Mathf.Sign(k[i]) > 0f ? right[i] : left[i];
                    Assert.Less(inside, radius,
                        $"the inside edge folded at R {radius} m (offset {inside:0.0} m)");
                }
            }
        }

        [Test]
        public void InsideEdge_RampsInOverTheSmoothingDistance()
        {
            // Without smoothing the edge would step from 60 m to 25 m on the first arc sample.
            float[] k = Curvature(60, 20, 40, 45f, 1f);
            Build(k, out float[] left, out float[] right);

            Assert.Greater(right[18], 30f,
                "the edge should still be wide two samples before the corner starts");
            Assert.AreEqual(25f, right[30], 0.01f, "and fully narrowed once inside the corner");
        }

        [Test]
        public void NarrowingNeverDropsBelowTheMinimumSide()
        {
            Build(Curvature(60, 12, 40, 45f, 1f), out float[] left, out float[] right);

            for (int i = 0; i < left.Length; i++)
            {
                Assert.GreaterOrEqual(left[i], MinSide - 0.01f);
                Assert.GreaterOrEqual(right[i], MinSide - 0.01f);
            }
        }
    }
}

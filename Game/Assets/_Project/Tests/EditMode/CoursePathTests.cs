using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// The corridor's shape is built from a control polygon with a circular fillet at every
    /// corner, so the radius is guaranteed by construction instead of hoped for by a blur.
    /// These tests pin the geometry that guarantee: exact lengths, exact radii, and a loud
    /// report for any corner that cannot reach the floor.
    /// </summary>
    public class CoursePathTests
    {
        static Vector2[] Rectangle(float w, float h) => new[]
        {
            new Vector2(0f, 0f),
            new Vector2(0f, h),
            new Vector2(w, h),
            new Vector2(w, 0f)
        };

        static float MaxStep(CoursePath.Path p)
        {
            float worst = 0f;
            int n = p.positions.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = p.positions[i];
                Vector3 b = p.positions[(i + 1) % n];
                worst = Mathf.Max(worst, Vector3.Distance(a, b));
            }
            return worst;
        }

        [Test]
        public void ZeroRadius_ReproducesThePolygonPerimeter()
        {
            var p = CoursePath.Build(Rectangle(1000f, 500f), null, null,
                                     minRadius: 0f, maxRadius: 0f, spacing: 10f);

            Assert.AreEqual(3000f, p.perimeter, 0.5f);
        }

        [Test]
        public void Fillets_ShortenThePathByExactlyTheArcGeometry()
        {
            // Four 90 degree corners at R = 100: each leg loses 100 m at each end, and each
            // corner gains a quarter circle.
            var p = CoursePath.Build(Rectangle(1000f, 500f), null, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            float expected = 2200f + 4f * (100f * Mathf.PI * 0.5f);
            Assert.AreEqual(expected, p.perimeter, 0.5f);
        }

        [Test]
        public void ArcSamples_CarryTheRequestedRadius()
        {
            var p = CoursePath.Build(Rectangle(1000f, 500f), null, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            float worst = 0f;
            int curved = 0;
            for (int i = 0; i < p.curvature.Length; i++)
            {
                float k = Mathf.Abs(p.curvature[i]);
                if (k < 1e-5f) continue;
                curved++;
                worst = Mathf.Max(worst, Mathf.Abs(1f / k - 100f));
            }

            Assert.Greater(curved, 8, "the arcs should be sampled");
            Assert.Less(worst, 0.5f, "every curved sample should sit on the 100 m arc");
        }

        [Test]
        public void Straights_CarryNoCurvature()
        {
            var p = CoursePath.Build(Rectangle(1000f, 500f), null, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            int straight = 0;
            for (int i = 0; i < p.curvature.Length; i++)
                if (Mathf.Abs(p.curvature[i]) < 1e-6f) straight++;

            Assert.Greater(straight, 100, "the straights should be sampled");
        }

        [Test]
        public void RightTurn_HasPositiveCurvature()
        {
            // +Z then +X is a right turn in this project's XZ convention.
            var p = CoursePath.Build(Rectangle(1000f, 500f), null, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            for (int i = 0; i < p.curvature.Length; i++)
                Assert.GreaterOrEqual(p.curvature[i], -1e-6f, "a clockwise loop is all right turns");
        }

        [Test]
        public void LeftTurn_HasNegativeCurvature()
        {
            var nodes = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1000f, 0f),
                new Vector2(1000f, 500f),
                new Vector2(0f, 500f)
            };

            var p = CoursePath.Build(nodes, null, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            for (int i = 0; i < p.curvature.Length; i++)
                Assert.LessOrEqual(p.curvature[i], 1e-6f, "an anticlockwise loop is all left turns");
        }

        [Test]
        public void TightLeg_ClampsTheRadiusToWhatFits()
        {
            // Nodes 1 and 2 are 90 degree corners 100 m apart, so their two fillets share the
            // leg: 2 * R * tan(45) <= 100, so R <= 50 however large the request.
            var nodes = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1000f),
                new Vector2(100f, 1000f),
                new Vector2(100f, 0f)
            };

            var p = CoursePath.Build(nodes, null, null,
                                     minRadius: 0f, maxRadius: 200f, spacing: 10f);

            Assert.AreEqual(50f, p.minRadius, 0.5f);
        }

        [Test]
        public void CornerThatCannotReachTheFloor_IsReported()
        {
            // Both 100 m legs constrain their two corners, so all four end up at 50 m — under
            // the 60 m floor. The report has to name them, not silently narrow the road.
            var nodes = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1000f),
                new Vector2(100f, 1000f),
                new Vector2(100f, 0f)
            };

            var p = CoursePath.Build(nodes, null, null,
                                     minRadius: 60f, maxRadius: 200f, spacing: 10f);

            var reported = new System.Collections.Generic.List<int>();
            foreach (CoursePath.TightCorner t in p.tooTight) reported.Add(t.node);

            Assert.Contains(1, reported, "the corner on the short leg was not reported");
            Assert.Contains(2, reported, "the corner on the short leg was not reported");

            foreach (CoursePath.TightCorner t in p.tooTight)
                Assert.Less(t.radius, 60f, "a reported corner should be under the floor");
        }

        [Test]
        public void Reversal_IsReportedAsTooTight()
        {
            // A double-back: no fillet can ever fit, so the node has to be re-authored.
            var nodes = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1000f),
                new Vector2(0f, 500f)
            };

            var p = CoursePath.Build(nodes, null, null,
                                     minRadius: 45f, maxRadius: 150f, spacing: 10f);

            Assert.GreaterOrEqual(p.tooTight.Length, 1);
            Assert.Less(p.tooTight[0].radius, 1f);
        }

        [Test]
        public void Samples_NeverLeaveAGap()
        {
            var p = CoursePath.Build(Rectangle(1000f, 500f), null, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            Assert.AreEqual(Mathf.RoundToInt(p.perimeter / 10f), p.positions.Length);
            Assert.LessOrEqual(MaxStep(p), 10f * 1.001f, "including the seam back to sample 0");
        }

        [Test]
        public void Heights_StayBetweenTheAuthoredNodes()
        {
            var heights = new[] { 0f, 0f, 100f, 100f };

            var p = CoursePath.Build(Rectangle(1000f, 500f), heights, null,
                                     minRadius: 100f, maxRadius: 100f, spacing: 10f);

            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < p.positions.Length; i++)
            {
                lo = Mathf.Min(lo, p.positions[i].y);
                hi = Mathf.Max(hi, p.positions[i].y);
            }

            Assert.GreaterOrEqual(lo, -0.01f);
            Assert.LessOrEqual(hi, 100.01f);
            Assert.Less(lo, 1f);
            Assert.Greater(hi, 99f);
        }

        [Test]
        public void PerNodeRadius_OverridesTheCourseDefault()
        {
            var radii = new[] { 0f, 40f, 0f, 0f };

            var p = CoursePath.Build(Rectangle(1000f, 500f), null, radii,
                                     minRadius: 10f, maxRadius: 150f, spacing: 10f);

            Assert.AreEqual(40f, p.minRadius, 0.5f);
        }
    }
}

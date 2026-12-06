using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// The start line goes in the middle of the longest straight, and the grid behind it is
    /// laid out as staggered rows. Both are pure geometry, so they are pinned here rather than
    /// checked by looking at a screenshot.
    /// </summary>
    public class StartGridTests
    {
        const float Spacing = 10f;

        /// <summary>Curvature with straight runs at the given [from, to) ranges.</summary>
        static float[] Curvature(int n, params (int from, int to)[] straights)
        {
            var k = new float[n];
            for (int i = 0; i < n; i++) k[i] = 1f / 100f;   // a 100 m corner everywhere

            foreach ((int from, int to) in straights)
                for (int i = from; i < to; i++) k[(i % n + n) % n] = 0f;

            return k;
        }

        [Test]
        public void BestStartIndex_PicksTheMiddleOfTheLongestStraight()
        {
            // A 20-sample straight at 5..25 and a 40-sample straight at 60..100.
            float[] k = Curvature(120, (5, 25), (60, 100));

            int index = StartGrid.BestStartIndex(k, Spacing, 200f, out float metres);

            Assert.AreEqual(80, index, "the middle of the 40-sample straight");
            Assert.AreEqual(400f, metres, 0.01f);
        }

        [Test]
        public void BestStartIndex_WrapsAroundTheSeam()
        {
            // The longest straight straddles sample 0: 110..120 and 0..10.
            float[] k = Curvature(120, (110, 120), (0, 10));

            int index = StartGrid.BestStartIndex(k, Spacing, 200f, out float metres);

            Assert.AreEqual(200f, metres, 0.01f);
            Assert.AreEqual(0, index, "the middle of a straight that wraps lands on the seam");
        }

        [Test]
        public void BestStartIndex_FallsBackToTheLongestRunWhenNothingIsLongEnough()
        {
            float[] k = Curvature(60, (10, 20));

            int index = StartGrid.BestStartIndex(k, Spacing, 500f, out float metres);

            Assert.AreEqual(100f, metres, 0.01f);
            Assert.AreEqual(15, index);
        }

        [Test]
        public void SlotOffset_CentresTheFrontRowBehindTheLine()
        {
            StartGrid.SlotOffset(0, 5, 24f, 35f, 25f, out float l0, out float b0);
            StartGrid.SlotOffset(1, 5, 24f, 35f, 25f, out float l1, out float b1);
            StartGrid.SlotOffset(2, 5, 24f, 35f, 25f, out float l2, out float b2);

            Assert.AreEqual(-24f, l0, 0.01f);
            Assert.AreEqual(0f, l1, 0.01f);
            Assert.AreEqual(24f, l2, 0.01f);
            Assert.AreEqual(25f, b0, 0.01f);
            Assert.AreEqual(25f, b1, 0.01f);
            Assert.AreEqual(25f, b2, 0.01f);
        }

        [Test]
        public void SlotOffset_StaggersTheBackRowAndPutsItFurtherBack()
        {
            StartGrid.SlotOffset(3, 5, 24f, 35f, 25f, out float l3, out float b3);
            StartGrid.SlotOffset(4, 5, 24f, 35f, 25f, out float l4, out float b4);

            Assert.AreEqual(-12f, l3, 0.01f);
            Assert.AreEqual(12f, l4, 0.01f);
            Assert.AreEqual(60f, b3, 0.01f);
            Assert.AreEqual(60f, b4, 0.01f);
        }

        [Test]
        public void SlotOffset_KeepsEverySlotInsideTheRoad()
        {
            const float roadHalf = 60f;
            const float halfSpan = 8f;      // half a 15.7 m wingspan

            for (int slot = 0; slot < 5; slot++)
            {
                StartGrid.SlotOffset(slot, 5, 24f, 35f, 25f, out float lateral, out _);
                Assert.Less(Mathf.Abs(lateral) + halfSpan, roadHalf,
                    $"slot {slot} puts a wingtip outside the road");
            }
        }

        [Test]
        public void SlotOffset_WorksForAnEvenCount()
        {
            StartGrid.SlotOffset(0, 4, 24f, 35f, 25f, out float l0, out float b0);
            StartGrid.SlotOffset(1, 4, 24f, 35f, 25f, out float l1, out _);
            StartGrid.SlotOffset(2, 4, 24f, 35f, 25f, out float l2, out float b2);

            Assert.AreEqual(-12f, l0, 0.01f);
            Assert.AreEqual(12f, l1, 0.01f);
            Assert.AreEqual(25f, b0, 0.01f);
            Assert.AreEqual(-12f, l2, 0.01f, "the back row starts again from the left");
            Assert.AreEqual(60f, b2, 0.01f);
        }

        [Test]
        public void LapTracker_StartingBehindTheLine_CompletesAtTheLine()
        {
            // A grid slot sits 25 m behind the line, so the aircraft starts at arc 975 of a
            // 1000 m lap. Without the offset the lap is credited 25 m early, every lap.
            const float perimeter = 1000f;
            var gates = new[] { 250f, 500f, 750f, 1000f };

            var tracker = new LapTracker(1, startOffset: -25f);

            float lapAt = float.NaN;
            for (int step = 0; step <= 210 && float.IsNaN(lapAt); step++)
            {
                float s = Mathf.Repeat(975f + step * 5f, perimeter);

                if (tracker.Advance(s, perimeter, gates, out bool done) && done)
                    lapAt = s;
            }

            Assert.IsFalse(float.IsNaN(lapAt), "the lap never completed");
            Assert.Less(Mathf.Min(lapAt, perimeter - lapAt), 6f,
                $"the lap was credited at arc {lapAt:0}, not at the line");
        }
    }
}

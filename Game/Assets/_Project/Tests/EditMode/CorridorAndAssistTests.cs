using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// The corridor's two edges are no longer mirror images: a corner pulls its inside edge in
    /// and gives the width to the outside. Containment has to clamp against each edge
    /// separately, and the assist has to hold an altitude instead of merely cancelling
    /// vertical speed.
    /// </summary>
    public class CorridorAndAssistTests
    {
        const float Dt = FlightSim.FixedDelta;

        static PlaneProfile P() => PlaneProfile.CreateDefault();

        // ---------------------------------------------------------------------
        // Sided containment
        // ---------------------------------------------------------------------

        [Test]
        public void SidedCorridor_ClampsAgainstTheRightEdgeOnly()
        {
            var p = P();
            var s = FlightSim.CreateAt(new Vector3(60f, 30f, 0f), Quaternion.identity, 0f, p);

            bool hit = FlightSim.ResolveCorridor(ref s, left: 100f, right: 25f, lateral: 60f,
                                                 lateralAxis: Vector3.right,
                                                 floorY: 0f, ceilingY: 80f, p: p);

            Assert.IsTrue(hit, "the narrow right edge was not detected");
            Assert.AreEqual(25f - p.planeRadius, s.position.x, 0.01f);
        }

        [Test]
        public void SidedCorridor_LeavesTheWideSideAlone()
        {
            var p = P();
            var s = FlightSim.CreateAt(new Vector3(-60f, 30f, 0f), Quaternion.identity, 0f, p);

            bool hit = FlightSim.ResolveCorridor(ref s, left: 100f, right: 25f, lateral: -60f,
                                                 lateralAxis: Vector3.right,
                                                 floorY: 0f, ceilingY: 80f, p: p);

            Assert.IsFalse(hit, "the wide left edge should have room to spare");
            Assert.AreEqual(-60f, s.position.x, 0.01f);
        }

        [Test]
        public void SidedCorridor_ClampsAgainstTheLeftEdgeOnly()
        {
            var p = P();
            var s = FlightSim.CreateAt(new Vector3(-60f, 30f, 0f), Quaternion.identity, 0f, p);

            bool hit = FlightSim.ResolveCorridor(ref s, left: 25f, right: 100f, lateral: -60f,
                                                 lateralAxis: Vector3.right,
                                                 floorY: 0f, ceilingY: 80f, p: p);

            Assert.IsTrue(hit);
            Assert.AreEqual(-(25f - p.planeRadius), s.position.x, 0.01f);
        }

        [Test]
        public void SidedCorridor_StillContainsTheFloorAndTheCeiling()
        {
            var p = P();
            var low = FlightSim.CreateAt(new Vector3(0f, -50f, 0f), Quaternion.identity, 0f, p);
            var high = FlightSim.CreateAt(new Vector3(0f, 400f, 0f), Quaternion.identity, 0f, p);

            FlightSim.ResolveCorridor(ref low, left: 60f, right: 60f, lateral: 0f,
                                      lateralAxis: Vector3.right, floorY: 15f, ceilingY: 80f, p: p);
            FlightSim.ResolveCorridor(ref high, left: 60f, right: 60f, lateral: 0f,
                                      lateralAxis: Vector3.right, floorY: 15f, ceilingY: 80f, p: p);

            Assert.GreaterOrEqual(low.position.y, 15f + p.planeRadius - 0.01f);
            Assert.LessOrEqual(high.position.y, 80f - p.planeRadius + 0.01f);
        }

        // ---------------------------------------------------------------------
        // Altitude hold — the aircraft used to drift down into the fence line
        // because nothing held a height, it only cancelled vertical speed.
        // ---------------------------------------------------------------------

        [Test]
        public void Assist_ConvergesOnTheTargetAltitude_WhenBelowIt()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, p.liftReferenceSpeed, p);
            var raw = new FlightInput { throttle = 1f };

            for (int t = 0; t < 600; t++)
            {
                float error = 40f - s.position.y;
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg, p.assistSteerGain,
                                               p.assistPitchGain, targetClimbRate: 0f,
                                               altitudeError: error,
                                               altitudeGain: p.assistAltitudeGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Assert.AreEqual(40f, s.position.y, 6f,
                $"the assist did not climb to the target (ended at {s.position.y:0.0} m)");
        }

        [Test]
        public void Assist_ConvergesOnTheTargetAltitude_WhenAboveIt()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, p.liftReferenceSpeed, p);
            var raw = new FlightInput { throttle = 1f };

            for (int t = 0; t < 600; t++)
            {
                float error = -40f - s.position.y;
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg, p.assistSteerGain,
                                               p.assistPitchGain, targetClimbRate: 0f,
                                               altitudeError: error,
                                               altitudeGain: p.assistAltitudeGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Assert.AreEqual(-40f, s.position.y, 6f,
                $"the assist did not descend to the target (ended at {s.position.y:0.0} m)");
        }

        [Test]
        public void Assist_HoldsTheTargetAltitude_OnceThere()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, p.liftReferenceSpeed, p);
            var raw = new FlightInput { throttle = 1f };

            for (int t = 0; t < 600; t++)
            {
                float error = 0f - s.position.y;
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg, p.assistSteerGain,
                                               p.assistPitchGain, targetClimbRate: 0f,
                                               altitudeError: error,
                                               altitudeGain: p.assistAltitudeGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Assert.AreEqual(0f, s.position.y, 2f,
                $"the aircraft drifted {s.position.y:0.0} m off the target with no input");
        }

        [Test]
        public void Assist_StillFollowsTheTerrain_WhenNoAltitudeTargetIsGiven()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);
            var raw = new FlightInput { throttle = 1f };

            for (int t = 0; t < 120; t++)
            {
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg, p.assistSteerGain,
                                               p.assistPitchGain, targetClimbRate: 12f);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Assert.Greater(s.velocity.y, 3f, "the existing terrain-following behaviour regressed");
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// Guards on the flight core. These are the tests that make the M1 "is it fun" gate
    /// meaningful: real numbers, determinism, and the anti-snake rule.
    /// </summary>
    public class FlightSimTests
    {
        const float Dt = FlightSim.FixedDelta;

        static PlaneProfile P() => PlaneProfile.CreateDefault();

        static PlaneState Fresh(PlaneProfile p) =>
            FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 90f, p);

        /// <summary>
        /// Deterministic scripted input that banks into a turn and then holds the bank while
        /// drifting — which is how a player actually flies. Holding the roll axis forever would
        /// roll the aircraft continuously and never settle into a slip.
        /// </summary>
        static FlightInput DriftInput(int tick) => new FlightInput
        {
            throttle = 1f,
            roll = tick < 45 ? 0.6f : 0f,
            steer = 0.6f,
            pitch = Mathf.Sin(tick * 0.05f) * 0.08f,
            drift = true
        };

        // ---------------------------------------------------------------------
        // Determinism — the property that makes ghosts, replays and host
        // re-simulation possible.
        // ---------------------------------------------------------------------

        [Test]
        public void SameInputTwice_ProducesIdenticalStateHash()
        {
            var p = P();

            ulong RunOnce()
            {
                var s = Fresh(p);
                for (int t = 0; t < 900; t++)
                    FlightSim.Step(ref s, DriftInput(t), p, Dt, 1.0f);
                return s.Hash();
            }

            Assert.AreEqual(RunOnce(), RunOnce(), "simulation is not deterministic");
        }

        [Test]
        public void Step_NeverProducesNaN()
        {
            var p = P();
            var s = Fresh(p);

            for (int t = 0; t < 2000; t++)
            {
                var input = new FlightInput
                {
                    throttle = Mathf.Abs(Mathf.Sin(t * 0.11f)),
                    roll = Mathf.Sin(t * 0.37f),
                    pitch = Mathf.Cos(t * 0.23f),
                    drift = (t / 40) % 2 == 0
                };

                FlightSim.Step(ref s, input, p, Dt, 1.0f);

                Assert.IsFalse(float.IsNaN(s.position.x) || float.IsNaN(s.velocity.x),
                    $"NaN at tick {t}");
                Assert.IsFalse(float.IsInfinity(s.velocity.magnitude), $"infinite speed at tick {t}");
            }
        }

        [Test]
        public void Speed_StaysBounded_ByDragModel()
        {
            var p = P();
            var s = Fresh(p);

            var level = new FlightInput { throttle = 1f };
            for (int t = 0; t < 60 * 30; t++)
                FlightSim.Step(ref s, level, p, Dt, 1f);

            // Drag should cap forward speed near topSpeedReference rather than growing forever.
            Assert.Less(s.Speed, p.topSpeedReference * 1.25f,
                "drag did not bound the top speed");
        }

        // ---------------------------------------------------------------------
        // Drift charge
        // ---------------------------------------------------------------------

        [Test]
        public void SweetSpot_PeaksAtConfiguredAngle_AndFallsOffBothSides()
        {
            var p = P();

            float atPeak = DriftModel.SweetSpot(p.sweetPeakDeg, p);
            float tooShallow = DriftModel.SweetSpot(p.sweetPeakDeg - p.sweetWidthDeg, p);
            float tooDeep = DriftModel.SweetSpot(p.sweetPeakDeg + p.sweetWidthDeg, p);

            Assert.AreEqual(1f, atPeak, 1e-3f);
            Assert.Less(tooShallow, atPeak);
            Assert.Less(tooDeep, atPeak);
            Assert.GreaterOrEqual(tooShallow, p.sweetFloor);
            Assert.GreaterOrEqual(tooDeep, p.sweetFloor);
        }

        [Test]
        public void Drifting_AccumulatesCharge_StraightFlyingDoesNot()
        {
            var p = P();

            var straight = Fresh(p);
            var level = new FlightInput { throttle = 1f };
            for (int t = 0; t < 120; t++)
                FlightSim.Step(ref straight, level, p, Dt, 1f);
            Assert.AreEqual(0f, straight.charge, 1e-4f, "flying level charged a boost");

            var drift = Fresh(p);
            for (int t = 0; t < 120; t++)
                FlightSim.Step(ref drift, DriftInput(t), p, Dt, 1f);
            Assert.Greater(drift.charge, 0f, "drifting produced no charge");
        }

        [Test]
        public void Drift_ReachesTierOne_WithinThreeSeconds()
        {
            var p = P();
            var s = Fresh(p);

            int ticks = 0;
            while (s.tier < 1 && ticks < 60 * 6)
            {
                FlightSim.Step(ref s, DriftInput(ticks), p, Dt, 1f);
                ticks++;
            }

            Assert.GreaterOrEqual(s.tier, 1, "could not reach tier 1 by drifting");
            Assert.Less(ticks, 60 * 3, "tier 1 took longer than 3 seconds");
        }

        // ---------------------------------------------------------------------
        // Perfect release
        // ---------------------------------------------------------------------

        [Test]
        public void PerfectRelease_GivesLongerBoostThanLateRelease()
        {
            var p = P();

            float BoostAfterRelease(int extraTicksAfterTier)
            {
                var s = Fresh(p);
                int t = 0;

                while (s.tier < 1 && t < 60 * 6)
                {
                    FlightSim.Step(ref s, DriftInput(t), p, Dt, 1f);
                    t++;
                }

                for (int i = 0; i < extraTicksAfterTier; i++)
                {
                    FlightSim.Step(ref s, DriftInput(t), p, Dt, 1f);
                    t++;
                }

                var release = new FlightInput { throttle = 1f, drift = false };
                FlightSim.Step(ref s, release, p, Dt, 1f);
                return s.boostTimer;
            }

            float perfect = BoostAfterRelease(1);   // ~17ms after the tier boundary
            float late = BoostAfterRelease(20);     // ~330ms after the boundary

            Assert.Greater(perfect, late,
                "perfect release did not out-pay a late release");
        }

        // ---------------------------------------------------------------------
        // Anti-snake: the economic defence, encoded as a regression guard.
        // ---------------------------------------------------------------------

        [Test]
        public void SameDrift_OnStraight_ChargesLessThanOnCorner()
        {
            // Tests the charge model's corner scaling directly. The button now drives the
            // post-stall reversal, so this guards the economics rather than the binding.
            var p = P();

            float ChargeForCorner(float cornerFactor)
            {
                var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 90f, p);
                Vector3 localVel = Quaternion.Inverse(s.orientation) * s.velocity;

                for (int t = 0; t < 90; t++)
                    DriftModel.Accumulate(ref s, p, localVel, Dt, cornerFactor);

                return s.charge;
            }

            float onStraight = ChargeForCorner(0.55f);
            float onHairpin = ChargeForCorner(1.45f);

            Assert.Less(onStraight, onHairpin,
                "straight-line charging is not penalised — snaking would be viable");
            Assert.Less(onStraight, onHairpin * 0.7f,
                "straight penalty is too small to discourage snaking");
        }

        // ---------------------------------------------------------------------
        // Flow chain
        // ---------------------------------------------------------------------

        [Test]
        public void ConsecutiveBoosts_RaiseFlowLevel()
        {
            var p = P();
            var s = Fresh(p);

            for (int boost = 0; boost < 2; boost++)
            {
                DriftToTier(ref s, p, ref _tick, 1);
                FlightSim.Step(ref s, new FlightInput { throttle = 1f, drift = false }, p, Dt, 1f);
            }

            Assert.GreaterOrEqual(s.flow, 1, "chaining two boosts did not raise Flow");
            Assert.Greater(s.peakFlow, 0);
        }

        int _tick;

        [Test]
        public void WallContact_BreaksChainAndClearsCharge()
        {
            var p = P();
            var s = Fresh(p);

            DriftToTier(ref s, p, ref _tick, 1);
            FlightSim.Step(ref s, new FlightInput { throttle = 1f, drift = false }, p, Dt, 1f);
            Assert.Greater(s.flow + s.boostTimer, 0f, "precondition: chain should be alive");

            bool hit = FlightSim.ResolveWall(ref s, halfWidth: 50f, lateral: 4000f,
                                             lateralAxis: Vector3.right, p: p);

            Assert.IsTrue(hit, "wall was not detected");
            Assert.AreEqual(0, s.flow, "wall contact did not break the chain");
            Assert.AreEqual(0f, s.boostTimer, "wall contact did not cancel the boost");
            Assert.AreEqual(0f, s.charge, 1e-4f, "wall contact left charge");
        }

        // ---------------------------------------------------------------------
        // Corridor containment — the bug that let you fall through the floor
        // ---------------------------------------------------------------------

        [Test]
        public void CorridorClamp_PreventsFallingThroughTheFloor()
        {
            var p = P();
            var s = FlightSim.CreateAt(new Vector3(600f, -50f, 0f), Quaternion.identity, 0f, p);

            bool hit = FlightSim.ResolveCorridor(ref s, halfWidth: 110f, lateral: 0f,
                                                 lateralAxis: Vector3.right,
                                                 floorY: 0f, ceilingY: 70f, p: p);

            Assert.IsTrue(hit, "falling through the floor was not detected");
            Assert.GreaterOrEqual(s.position.y, p.planeRadius, "plane ended up below the floor");
        }

        [Test]
        public void CorridorClamp_PreventsRisingThroughTheRim()
        {
            var p = P();
            var s = FlightSim.CreateAt(new Vector3(600f, 400f, 0f), Quaternion.identity, 0f, p);

            FlightSim.ResolveCorridor(ref s, halfWidth: 110f, lateral: 0f,
                                      lateralAxis: Vector3.right,
                                      floorY: 0f, ceilingY: 70f, p: p);

            Assert.LessOrEqual(s.position.y, 70f - p.planeRadius, "plane escaped over the rim");
        }

        // ---------------------------------------------------------------------
        // Lift — level flight must be neutral, or the plane cannot be controlled
        // ---------------------------------------------------------------------

        [Test]
        public void LevelFlight_AtReferenceSpeed_DoesNotSink()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, p.liftReferenceSpeed, p);

            var level = new FlightInput { throttle = 1f };
            for (int t = 0; t < 120; t++)
                FlightSim.Step(ref s, level, p, Dt, 1f);

            Assert.Greater(s.position.y, -2f,
                "level flight sank — the plane has no usable lift");
        }

        // ---------------------------------------------------------------------
        // Drift must be felt, not just simulated: real slip angle, real speed cost
        // ---------------------------------------------------------------------

        [Test]
        public void Drifting_ProducesAVisibleSlipAngle()
        {
            var p = P();
            var s = Fresh(p);

            for (int t = 0; t < 90; t++)
                FlightSim.Step(ref s, DriftInput(t), p, Dt, 1f);

            Vector3 local = Quaternion.Inverse(s.orientation) * s.velocity;
            float slip = DriftModel.SlipYawDeg(local);

            Assert.Greater(slip, 25f,
                $"slip angle only {slip:0}° — the drift is invisible");
        }

        [Test]
        public void Drifting_CostsForwardSpeed_ComparedWithLevelFlight()
        {
            var p = P();

            float SpeedAfter(bool drifting)
            {
                var s = Fresh(p);
                for (int t = 0; t < 90; t++)
                {
                    var input = drifting
                        ? DriftInput(t)
                        : new FlightInput { throttle = 1f, roll = 0.55f };
                    FlightSim.Step(ref s, input, p, Dt, 1f);
                }
                return s.Speed;
            }

            float level = SpeedAfter(false);
            float drift = SpeedAfter(true);

            Assert.Less(drift, level - 1.5f,
                $"drifting cost {level - drift:0.0} m/s — not enough to feel like a trade");
        }

        [Test]
        public void ReleasingADrift_AddsSpeed()
        {
            var p = P();
            var s = Fresh(p);

            int t = 0;
            while (s.tier < 1 && t < 60 * 6)
            {
                FlightSim.Step(ref s, DriftInput(t), p, Dt, 1f);
                t++;
            }

            Assert.GreaterOrEqual(s.tier, 1, "could not charge tier 1");

            float before = s.Speed;
            var release = new FlightInput { throttle = 1f, drift = false };

            for (int i = 0; i < 45; i++)
                FlightSim.Step(ref s, release, p, Dt, 1f);

            Assert.Greater(s.Speed, before,
                "boost did not add speed on release");
        }

        // ---------------------------------------------------------------------
        // Post-stall reversal (Herbst / J-turn): the Shift mechanic
        // ---------------------------------------------------------------------

        /// <summary>Bank into a turn, then hold the reversal while the bank is held.</summary>
        static FlightInput PivotInput(int tick) => new FlightInput
        {
            throttle = 1f,
            roll = tick < 30 ? 0.5f : 0f,
            steer = 0.7f,
            pitch = 0f,
            drift = true
        };

        [Test]
        public void Reversal_BleedsSpeedSubstantially()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            // Deliberately not "towards zero": the brake fades out at pivotBrakeFloor so a
            // held reversal settles at a controllable speed instead of stopping you dead.
            for (int t = 0; t < 200; t++)
                FlightSim.Step(ref s, PivotInput(t), p, Dt, 1f);

            Assert.Less(s.Speed, 65f,
                $"reversal only came down to {s.Speed:0} m/s — the airframe is not braking");
            Assert.Greater(s.Speed, 15f,
                $"reversal dropped to {s.Speed:0} m/s — the brake floor is not working");
        }

        [Test]
        public void Reversal_SweepsTheHeadingSharply()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            Vector3 startHeadingRaw = s.orientation * Vector3.right;

            for (int t = 0; t < 150; t++)
                FlightSim.Step(ref s, PivotInput(t), p, Dt, 1f);

            // Measure heading with the aircraft's RIGHT vector, not its nose: pitch rotates
            // the nose into the vertical (making its ground projection meaningless) but
            // leaves the right vector horizontal, so it tracks yaw exactly.
            Vector3 startHeading = Vector3.ProjectOnPlane(startHeadingRaw, Vector3.up);
            Vector3 endHeading = Vector3.ProjectOnPlane(s.orientation * Vector3.right, Vector3.up);

            float swept = Vector3.Angle(startHeading, endHeading);

            Assert.Greater(s.headingSweptDeg, 120f,
                $"only {s.headingSweptDeg:0}° of heading was integrated");
            Assert.Greater(swept, 90f,
                $"geometric heading only swept {swept:0}° — this is not a reversal");

            Assert.Greater(swept, 90f,
                $"heading only swept {swept:0}° — this is not a reversal");
            Assert.Greater(s.headingSweptDeg, 90f,
                "the sim did not record the swept heading used for charge");
        }

        [Test]
        public void HardTurn_TapKeepsSpeed_UnlikeAHeldReversal()
        {
            // A 90 degree corner must be possible without stopping. A short engagement of the
            // reversal is a hard turn; a long one is the post-stall stop.
            var p = P();

            float SpeedAfterPivot(int ticks)
            {
                var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);
                for (int t = 0; t < ticks; t++)
                    FlightSim.Step(ref s, PivotInput(t), p, Dt, 1f);
                return s.Speed;
            }

            float tapped = SpeedAfterPivot(30);    // 0.5 s
            float held = SpeedAfterPivot(200);     // 3.3 s

            Assert.Greater(tapped, 55f,
                $"a tap cost too much speed ({tapped:0} m/s) — 90 degree corners would be impossible");

            // A hold must cost substantially more than a tap, but it must NOT kill the
            // aircraft: pivotBrakeFloor keeps it flyable. This is the counterbalance.
            Assert.Less(held, tapped - 20f,
                $"holding cost only {tapped - held:0} m/s more than a tap — the brake is too weak");
            Assert.Greater(held, 20f,
                $"holding dropped to {held:0} m/s — the brake floor is not working");
        }

        [Test]
        public void NormalTurn_CanHoldARoughlyHundredMetreRadius()
        {
            // 90 degree corners must be makeable by steering alone.
            var p = P();

            float yawRate = p.yawFromBank * p.assistMaxBankDeg;   // deg/s at full bank
            float radius = 100f / (yawRate * Mathf.Deg2Rad);       // at 100 m/s

            Assert.Less(radius, 130f,
                $"full-bank turn radius at 100 m/s is {radius:0} m — too wide for a 90 degree corner");
        }

        // ---------------------------------------------------------------------
        // Barrel roll
        // ---------------------------------------------------------------------

        [Test]
        public void BarrelRoll_CoversAFullTurn()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            Vector3 up0 = s.orientation * Vector3.up;

            // Trigger, then step through the roll.
            FlightSim.Step(ref s, new FlightInput { throttle = 1f, barrel = true }, p, Dt, 1f);

            int half = Mathf.CeilToInt(p.barrelDuration * 0.5f / Dt);
            for (int t = 0; t < half; t++)
                FlightSim.Step(ref s, new FlightInput { throttle = 1f }, p, Dt, 1f);

            Vector3 upMid = s.orientation * Vector3.up;

            for (int t = 0; t < half; t++)
                FlightSim.Step(ref s, new FlightInput { throttle = 1f }, p, Dt, 1f);

            Vector3 upEnd = s.orientation * Vector3.up;

            Assert.Less(Vector3.Dot(upMid, up0), -0.5f,
                "halfway through, the aircraft should be inverted");
            Assert.Greater(Vector3.Dot(upEnd, up0), 0.7f,
                "the roll did not return the aircraft upright");
        }

        [Test]
        public void BarrelRoll_CostsAlmostNoSpeed()
        {
            var p = P();

            float SpeedAfter(bool roll)
            {
                var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);
                FlightSim.Step(ref s, new FlightInput { throttle = 1f, barrel = roll }, p, Dt, 1f);
                for (int t = 0; t < 90; t++)
                    FlightSim.Step(ref s, new FlightInput { throttle = 1f }, p, Dt, 1f);
                return s.Speed;
            }

            float rolled = SpeedAfter(true);
            float level = SpeedAfter(false);

            Assert.Greater(rolled, level - 6f,
                $"a barrel roll cost {level - rolled:0.0} m/s — it should be nearly free");
        }

        [Test]
        public void BarrelRoll_CannotBeSpammedMidRoll()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, barrel = true }, p, Dt, 1f);
            for (int t = 0; t < 5; t++)
                FlightSim.Step(ref s, new FlightInput { throttle = 1f }, p, Dt, 1f);

            float midRoll = s.barrelTimer;

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, barrel = true }, p, Dt, 1f);

            Assert.LessOrEqual(s.barrelTimer, midRoll + 1e-3f,
                "a second trigger restarted the roll mid-spin");
        }

        // ---------------------------------------------------------------------
        // Nitro gauge: the banked resource
        // ---------------------------------------------------------------------

        [Test]
        public void Nitro_FillsFromDriftReleases()
        {
            var p = P();
            var s = Fresh(p);

            int tick = 0;
            DriftToTier(ref s, p, ref tick, 2);
            float before = s.ultimateMeter;

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, drift = false }, p, Dt, 1f);

            Assert.Greater(s.ultimateMeter, before, "a charged drift did not fill the nitro gauge");
        }

        [Test]
        public void Combo_IncreasesNitroFillPerChainLevel()
        {
            var p = P();

            var s = Fresh(p);
            s.charge = 2.5f;
            s.tier = 3;
            s.chainTimer = 0f;

            DriftModel.Release(ref s, p);          // first boost, Flow 0
            float firstFill = s.ultimateMeter;

            s.charge = 2.5f;
            s.tier = 3;
            DriftModel.Release(ref s, p);          // chained, Flow 1+
            float secondFill = s.ultimateMeter - firstFill;

            Assert.Greater(secondFill, firstFill,
                "chaining did not increase the nitro earned");
        }

        [Test]
        public void Combo_VarietyBeatsRepetition()
        {
            // drift -> drift is one type; drift -> nitro is two. The mixed chain must pay more.
            var p = P();

            var repeated = Fresh(p);
            repeated.chainTimer = 0f;
            DriftModel.Register(ref repeated, p, ComboAction.Drift);
            repeated.chainTimer = 5f;
            DriftModel.Register(ref repeated, p, ComboAction.Drift);

            var mixed = Fresh(p);
            mixed.chainTimer = 0f;
            DriftModel.Register(ref mixed, p, ComboAction.Drift);
            mixed.chainTimer = 5f;
            DriftModel.Register(ref mixed, p, ComboAction.Nitro);

            Assert.AreEqual(DriftModel.Variety(repeated), 1, "repetition should count one type");
            Assert.AreEqual(DriftModel.Variety(mixed), 2, "mixing should count two types");

            Assert.Greater(DriftModel.VarietyMultiplier(mixed, p),
                           DriftModel.VarietyMultiplier(repeated, p),
                           "a varied combo paid the same as a repeated one");
        }

        [Test]
        public void Combo_RecordsTheActionPattern()
        {
            var p = P();
            var s = Fresh(p);

            s.chainTimer = 0f;
            DriftModel.Register(ref s, p, ComboAction.Drift);
            s.chainTimer = 5f;
            DriftModel.Register(ref s, p, ComboAction.Nitro);
            s.chainTimer = 5f;
            DriftModel.Register(ref s, p, ComboAction.Drift);

            // Newest action is the lowest 2 bits: D(1), N(3), D(1) -> history 0b01_11_01
            Assert.AreEqual(0b011101, s.comboHistory & 0x3F);
        }

        [Test]
        public void ComboNames_RecogniseThePatterns()
        {
            int Pack(params int[] actions)
            {
                int h = 0;
                foreach (int a in actions) h = ((h << 2) | (a & 3)) & 0x3F;
                return h;
            }

            // D -> N -> D
            Assert.AreEqual("NITRO CHAIN",
                ComboNames.For(Pack(1, 3, 1), 2));

            // R -> D
            Assert.AreEqual("SNAP",
                ComboNames.For(Pack(2, 1), 2));

            // D -> D -> D
            Assert.AreEqual("TRIPLE",
                ComboNames.For(Pack(1, 1, 1), 1));

            // all three types
            Assert.AreEqual("TRIAD",
                ComboNames.For(Pack(2, 3, 1), 3));
        }

        [Test]
        public void Combo_RaisesTheSpeedFloor()
        {
            var p = P();

            float SpeedAfter(float flow)
            {
                var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 70f, p);
                s.flow = 0; // set below
                for (int t = 0; t < 120; t++)
                {
                    s.flow = (int)flow;
                    FlightSim.Step(ref s, new FlightInput { throttle = 1f }, p, Dt, 1f);
                }
                return s.Speed;
            }

            Assert.Greater(SpeedAfter(5f), SpeedAfter(0f) + 3f,
                "a high combo did not raise the sustained speed");
        }

        [Test]
        public void NitroGauge_SurvivesAWallHit()
        {
            var p = P();
            var s = Fresh(p);
            s.ultimateMeter = 60f;

            FlightSim.ResolveWall(ref s, halfWidth: 50f, lateral: 4000f,
                                  lateralAxis: Vector3.right, p: p);

            Assert.AreEqual(60f, s.ultimateMeter, 1e-3f,
                "a wall hit drained the banked nitro gauge");
        }

        [Test]
        public void Nitro_FiresWhenTheGaugeIsFull()
        {
            var p = P();
            var s = Fresh(p);
            s.ultimateMeter = p.nitroMax;

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, nitro = true }, p, Dt, 1f);

            Assert.Greater(s.nitroTimer, 0f, "nitro did not fire at a full gauge");
            Assert.AreEqual(0f, s.ultimateMeter, 1e-3f, "firing did not spend the gauge");
        }

        [Test]
        public void Nitro_RefusesToFireOnAPartialGauge()
        {
            var p = P();
            var s = Fresh(p);
            s.ultimateMeter = p.nitroMax * 0.5f;

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, nitro = true }, p, Dt, 1f);

            Assert.AreEqual(0f, s.nitroTimer, 1e-3f, "nitro fired on a half-full gauge");
        }

        [Test]
        public void Nitro_SpendsTheGaugeAndBeatsTheBoost()
        {
            var p = P();

            float SpeedAfter(FlightInput input, float meter)
            {
                var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, p.topSpeedReference, p);
                s.ultimateMeter = meter;
                for (int t = 0; t < 90; t++)
                    FlightSim.Step(ref s, input, p, Dt, 1f);
                return s.Speed;
            }

            float withNitro = SpeedAfter(new FlightInput { throttle = 1f, nitro = true }, p.nitroMax);
            float without = SpeedAfter(new FlightInput { throttle = 1f }, p.nitroMax);

            Assert.Greater(withNitro, without + 12f,
                $"nitro gained only {withNitro - without:0.0} m/s over cruise");
        }

        [Test]
        public void Boost_PushesSpeedWellPastTheNormalTopSpeed()
        {
            // The whole point of the boost: it must be visibly faster than cruise.
            // Reference: Speed Drifters grants ~1.4x top speed; we require at least +10%.
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, p.topSpeedReference, p);

            s.boostTimer = 1.2f;
            s.boostAccel = p.boostAccel[2];
            s.boostBonus = p.boostSpeedBonus[2];

            var level = new FlightInput { throttle = 1f };
            for (int t = 0; t < 60; t++)
                FlightSim.Step(ref s, level, p, Dt, 1f);

            Assert.Greater(s.Speed, p.topSpeedReference * 1.10f,
                $"boost only reached {s.Speed * 3.6f:0} km/h from a {p.topSpeedReference * 3.6f:0} km/h cruise");
        }

        [Test]
        public void Reversal_RecoversSpeedAfterRelease()
        {
            // The counterbalance: however expensive the manoeuvre, you must be able to
            // accelerate out of it. If this fails the move is a trap, not a technique.
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            for (int t = 0; t < 120; t++)
                FlightSim.Step(ref s, PivotInput(t), p, Dt, 1f);

            float afterReversal = s.Speed;

            var release = new FlightInput { throttle = 1f };
            for (int t = 0; t < 120; t++)
                FlightSim.Step(ref s, release, p, Dt, 1f);

            Assert.Greater(s.Speed, afterReversal + 15f,
                $"could not recover speed: {afterReversal:0} -> {s.Speed:0} m/s");
        }

        [Test]
        public void Reversal_LeavesSomeSpeed()
        {
            // A full stop felt broken. A committed reversal should cost most, not all, of it.
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            for (int t = 0; t < 120; t++)
                FlightSim.Step(ref s, PivotInput(t), p, Dt, 1f);

            Assert.Greater(s.Speed, 15f, $"reversal dropped to {s.Speed:0} m/s — effectively a stop");
        }

        [Test]
        public void Reversal_CannotStartBelowMinimumSpeed()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 20f, p);

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, drift = true }, p, Dt, 1f);

            Assert.IsFalse(s.pivoting,
                "reversal engaged below the minimum entry speed");
        }

        [Test]
        public void Reversal_PaysTierThreeOnAFullTurn()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);

            int t = 0;
            while (s.headingSweptDeg < 175f && t < 240)
            {
                FlightSim.Step(ref s, PivotInput(t), p, Dt, 1f);
                t++;
            }

            Assert.GreaterOrEqual(s.tier, 2,
                $"after {s.headingSweptDeg:0}° of sweep the tier is only {s.tier}");
        }

        // ---------------------------------------------------------------------
        // Racing assist: one input, one result
        // ---------------------------------------------------------------------

        [Test]
        public void Assist_SteerRight_BanksRight()
        {
            var p = P();
            var s = Fresh(p);

            var raw = new FlightInput { throttle = 1f, roll = 1f };  // D
            for (int t = 0; t < 60; t++)
            {
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg, p.assistSteerGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Vector3 forward = s.orientation * Vector3.forward;
            Vector3 up = s.orientation * Vector3.up;
            float bank = Vector3.SignedAngle(Vector3.up, up, forward);

            Assert.Less(bank, -20f,
                $"steering right produced a bank of {bank:0}° (negative = right)");
        }

        [Test]
        public void Assist_ReturnsToWingsLevel_WhenSteerReleased()
        {
            var p = P();
            var s = Fresh(p);

            var steer = new FlightInput { throttle = 1f, roll = 1f };
            for (int t = 0; t < 45; t++)
            {
                var input = RacingAssist.Apply(steer, s, p.assistMaxBankDeg, p.assistSteerGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            var release = new FlightInput { throttle = 1f, roll = 0f };
            for (int t = 0; t < 180; t++)
            {
                var input = RacingAssist.Apply(release, s, p.assistMaxBankDeg, p.assistSteerGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Vector3 forward = s.orientation * Vector3.forward;
            Vector3 up = s.orientation * Vector3.up;
            float bank = Mathf.Abs(Vector3.SignedAngle(Vector3.up, up, forward));

            Assert.Less(bank, 15f, $"bank stayed at {bank:0}° after releasing steer");
        }

        [Test]
        public void Assist_SteeringActuallyChangesHeading()
        {
            var p = P();
            var s = Fresh(p);

            Vector3 start = Vector3.ProjectOnPlane(s.orientation * Vector3.forward, Vector3.up);

            var raw = new FlightInput { throttle = 1f, roll = 1f };
            for (int t = 0; t < 120; t++)
            {
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg, p.assistSteerGain);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Vector3 end = Vector3.ProjectOnPlane(s.orientation * Vector3.forward, Vector3.up);
            float turned = Vector3.Angle(start, end);

            Assert.Greater(turned, 20f, $"steering only turned the aircraft {turned:0}°");
        }

        // ---------------------------------------------------------------------
        // Speed brake
        // ---------------------------------------------------------------------

        [Test]
        public void Brake_SlowsTheAircraftComparedWithFullThrottle()
        {
            var p = P();

            float SpeedAfter(bool brake)
            {
                var s = Fresh(p);
                var input = new FlightInput { throttle = 1f, brake = brake };
                for (int t = 0; t < 90; t++)
                    FlightSim.Step(ref s, input, p, Dt, 1f);
                return s.Speed;
            }

            float coasting = SpeedAfter(false);
            float braking = SpeedAfter(true);

            Assert.Less(braking, coasting - 5f,
                $"brake only cost {coasting - braking:0.0} m/s");
        }

        [Test]
        public void Brake_BreaksTheFlowChain()
        {
            var p = P();
            var s = Fresh(p);

            int tick = 0;
            DriftToTier(ref s, p, ref tick, 1);
            FlightSim.Step(ref s, new FlightInput { throttle = 1f, drift = false }, p, Dt, 1f);
            Assert.Greater(s.flow + s.boostTimer, 0f, "precondition: chain should be alive");

            FlightSim.Step(ref s, new FlightInput { throttle = 1f, brake = true }, p, Dt, 1f);

            Assert.AreEqual(0, s.flow, "braking did not break the chain");
            Assert.AreEqual(0f, s.boostTimer, "braking did not cancel the boost");
        }

        [Test]
        public void Brake_OverridesTheFlowSpeedFloor()
        {
            var p = P();
            var s = Fresh(p);

            // Pin a high Flow level with low speed: the floor would normally accelerate us.
            s.flow = p.maxFlow;
            s.velocity = (s.orientation * Vector3.forward) * 40f;

            float start = s.Speed;
            var brake = new FlightInput { throttle = 1f, brake = true };

            for (int t = 0; t < 45; t++)
            {
                s.flow = p.maxFlow; // keep the chain alive for the test
                FlightSim.Step(ref s, brake, p, Dt, 1f);
            }

            Assert.Less(s.Speed, start, "the speed floor overrode the brake");
        }

        // ---------------------------------------------------------------------
        // Lap tracking
        // ---------------------------------------------------------------------

        static readonly float[] Gates4 = { 250f, 500f, 750f, 1000f };

        [Test]
        public void Lap_CompletesOnlyAfterCrossingTheFinishLine()
        {
            var t = new LapTracker(3);

            // Walk the full 1000 m loop in 10 m steps.
            for (float s = 0f; s <= 1000f; s += 10f)
                t.Advance(s % 1000f, 1000f, Gates4, out _);

            // Crossing 750 m passes the last checkpoint but must NOT count as a lap.
            var atCheckpoints = new LapTracker(3);
            for (float s = 0f; s <= 760f; s += 10f)
                atCheckpoints.Advance(s % 1000f, 1000f, Gates4, out _);
            Assert.AreEqual(0, atCheckpoints.lap,
                "a lap was counted before the finish line");

            Assert.AreEqual(1, t.lap, "crossing the finish line did not complete a lap");
        }

        [Test]
        public void Lap_DoesNotAdvanceWhenFlyingBackwards()
        {
            var t = new LapTracker(3);

            for (float s = 0f; s <= 500f; s += 10f)
                t.Advance(s % 1000f, 1000f, Gates4, out _);

            int lapBefore = t.lap;
            int cpBefore = t.checkpoint;

            for (float s = 500f; s >= 0f; s -= 10f)
                t.Advance(s % 1000f, 1000f, Gates4, out _);

            Assert.AreEqual(lapBefore, t.lap, "flying backwards completed a lap");
            Assert.LessOrEqual(t.checkpoint, cpBefore, "flying backwards advanced a checkpoint");
        }

        [Test]
        public void Lap_ThreeLapsFinishesTheRace()
        {
            var t = new LapTracker(3);

            for (int lap = 0; lap < 3; lap++)
                for (float s = 0f; s <= 1000f; s += 10f)
                    t.Advance(s % 1000f, 1000f, Gates4, out _);

            Assert.GreaterOrEqual(t.lap, 3, "three laps did not complete the race");
            Assert.IsTrue(t.Finished);
        }

        // ---------------------------------------------------------------------
        // Start line: the countdown and the perfect-launch window
        // ---------------------------------------------------------------------

        [Test]
        public void LaunchWindow_AcceptsPressJustBeforeGo()
        {
            Assert.IsTrue(RaceStart.IsPerfect(0f, 0.35f), "on the GO frame must count");
            Assert.IsTrue(RaceStart.IsPerfect(0.20f, 0.35f));
            Assert.IsTrue(RaceStart.IsPerfect(0.35f, 0.35f), "the window edge is inclusive");
        }

        [Test]
        public void LaunchWindow_RejectsEarlyOrLate()
        {
            Assert.IsFalse(RaceStart.IsPerfect(0.36f, 0.35f), "too early is not a perfect start");
            Assert.IsFalse(RaceStart.IsPerfect(1.5f, 0.35f), "a second early is a wasted press");
            Assert.IsFalse(RaceStart.IsPerfect(-0.01f, 0.35f), "after GO is late");
            Assert.IsFalse(RaceStart.IsPerfect(-1f, 0.35f), "never pressed");
        }

        // ---------------------------------------------------------------------
        // Attitude: bank must not be confused with pitch
        // ---------------------------------------------------------------------

        [Test]
        public void PitchedAircraft_HasNoBank()
        {
            // Climbing is not rolling. The old formula returned the pitch angle here, with a
            // sign that flipped every frame — the cause of the 60 Hz camera judder.
            for (int degrees = -40; degrees <= 40; degrees += 10)
            {
                var orientation = Quaternion.Euler(-degrees, 0f, 0f);
                float bank = Attitude.BankDeg(orientation * Vector3.forward,
                                              orientation * Vector3.up);

                Assert.AreEqual(0f, bank, 0.05f,
                    $"pitched {degrees} degrees was reported as {bank:0.0} degrees of bank");
            }
        }

        [Test]
        public void BankedAircraft_ReportsItsBank()
        {
            foreach (float degrees in new[] { -45f, -20f, 20f, 45f })
            {
                var orientation = Quaternion.Euler(0f, 0f, degrees);
                float bank = Attitude.BankDeg(orientation * Vector3.forward,
                                              orientation * Vector3.up);

                Assert.AreEqual(degrees, bank, 0.5f,
                    $"bank of {degrees} read back as {bank:0.0}");
            }
        }

        [Test]
        public void BankedAndPitched_ReportsBankNotPitch()
        {
            var orientation = Quaternion.Euler(-30f, 0f, 25f);

            float bank = Attitude.BankDeg(orientation * Vector3.forward,
                                          orientation * Vector3.up);
            float pitch = Attitude.PitchDeg(orientation * Vector3.forward);

            Assert.AreEqual(25f, bank, 0.6f, $"bank read as {bank:0.0}");
            Assert.AreEqual(30f, pitch, 0.6f, $"pitch read as {pitch:0.0}");
        }

        // ---------------------------------------------------------------------
        // Terrain following — the circuit is no longer flat, so altitude hold
        // must track the climb rather than cancel vertical velocity outright.
        // ---------------------------------------------------------------------

        [Test]
        public void RacingAssist_ClimbsWithTheTerrain()
        {
            var p = P();
            var s = FlightSim.CreateAt(Vector3.zero, Quaternion.identity, 100f, p);
            var raw = new FlightInput { throttle = 1f };

            for (int t = 0; t < 120; t++)
            {
                var input = RacingAssist.Apply(raw, s, p.assistMaxBankDeg,
                                               p.assistSteerGain, p.assistPitchGain,
                                               targetClimbRate: 12f);
                FlightSim.Step(ref s, input, p, Dt, 1f);
            }

            Assert.Greater(s.velocity.y, 3f,
                $"the assist ignored the terrain's climb rate (vy {s.velocity.y:0.0} m/s)");
        }

        static void DriftToTier(ref PlaneState s, PlaneProfile p, ref int tick, int tier)
        {
            int guard = 0;
            while (s.tier < tier && guard < 60 * 8)
            {
                FlightSim.Step(ref s, DriftInput(tick), p, Dt, 1f);
                tick++;
                guard++;
            }
        }
    }
}

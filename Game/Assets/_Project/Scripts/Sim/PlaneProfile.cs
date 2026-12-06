using System;
using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Every tunable value for one aircraft. Characters are different instances of this,
    /// not different code paths.
    /// <para>Pure data: no UnityEngine object references, so the simulation stays testable
    /// and deterministic without a scene or an asset.</para>
    /// </summary>
    [Serializable]
    public class PlaneProfile
    {
        // -- Propulsion -------------------------------------------------------
        [Header("Propulsion")]
        public float maxThrust = 55f;          // m/s^2 at full throttle
        public float dragLinear = 0.03f;       // c1 * v
        public float dragQuadratic = 0.00412f; // c2 * v^2  -> top speed ~112 m/s (~403 km/h)
        public float gravityScale = 0.55f;

        [Header("Lift")]
        [Tooltip("Multiplier on gravity. At liftReferenceSpeed this exactly cancels gravity.")]
        public float liftScale = 1f;
        [Tooltip("Speed at which level flight is neutral: no climb, no sink.")]
        public float liftReferenceSpeed = 95f;

        // -- Control ----------------------------------------------------------
        [Header("Control")]
        public float pitchRate = 105f;         // deg/s
        public float rollRate = 170f;          // deg/s
        [Tooltip("deg/s of yaw per deg of bank. At 1.0 and 55 deg of bank this gives ~55 deg/s, " +
                 "which is a ~104 m radius at 100 m/s — tight enough for a 90 degree corner.")]
        public float yawFromBank = 1.0f;
        public float maxYawRate = 62f;         // deg/s ceiling in normal flight
        public float angularResponse = 6.5f;   // 1/s smoothing toward target rate
        public float autoLevelStrength = 1.6f;

        // -- Grip / drift -----------------------------------------------------
        [Header("Grip")]
        public float normalGrip = 8f;          // 1/s lateral decay
        public float driftGrip = 1.1f;
        public float gripRampOut = 0.12f;      // seconds to reach driftGrip
        public float gripRampIn = 0.18f;       // seconds to return to normalGrip

        [Tooltip("Yaw authority multiplier while drifting — this is what makes the nose swing.")]
        public float driftYawMultiplier = 2.2f;
        [Tooltip("Yaw ceiling while drifting, so the nose can lead much further than in normal flight.")]
        public float driftMaxYawRate = 70f;
        [Tooltip("Extra deceleration along the velocity while sliding, in m/s^2 per radian of slip. " +
                 "Makes a drift cost speed so a boost feels like recovery.")]
        public float driftScrub = 7f;

        [Header("Racing assist")]
        [Tooltip("Bank angle a full steer input commands. 55 is a committed racing turn.")]
        public float assistMaxBankDeg = 55f;
        [Tooltip("How hard the roll chases the commanded bank. Higher = snappier steering.")]
        public float assistSteerGain = 0.05f;
        [Tooltip("Altitude hold strength when no pitch input is given.")]
        public float assistPitchGain = 0.55f;
        [Tooltip("Metres per second of climb commanded per metre away from the target " +
                 "altitude. 0 leaves the aircraft free to drift down into the fence line.")]
        public float assistAltitudeGain = 0.5f;

        // -- Barrel roll -------------------------------------------------------
        [Header("Barrel roll")]
        [Tooltip("Seconds for one full 360 degree roll. 0.45 reads as a flourish rather than a spin.")]
        public float barrelDuration = 0.45f;
        [Tooltip("Lateral dodge impulse, m/s. Small — it is a shimmy, not a strafe.")]
        public float barrelImpulse = 12f;
        [Tooltip("Minimum speed to start a roll.")]
        public float barrelMinSpeed = 40f;

        [Header("Brake")]
        [Tooltip("Deceleration applied while the speed brake is held, m/s^2.")]
        public float brakeDecel = 24f;
        [Tooltip("Braking breaks the Flow chain. Off would make it free.")]
        public bool brakeBreaksChain = true;

        // -- Post-stall reversal (Herbst / J-turn), held on the drift button -------------
        [Header("Post-stall reversal")]
        [Tooltip("How far the nose pitches up. A real Herbst reaches ~70°, but in a chase-cam " +
                 "racer that reads as 'the plane launches upward'. 30 keeps the brake attitude " +
                 "visible without the vertical rocket feel.")]
        public float pivotAlphaDeg = 30f;
        [Tooltip("Seconds to reach that alpha.")]
        public float pivotPitchTime = 0.35f;
        [Tooltip("Proportional gain holding alpha at the target. Without damping the nose " +
                 "overshoots past vertical and the boost starts pushing backwards.")]
        public float pivotAlphaGain = 12f;
        [Tooltip("Yaw ceiling while pivoting, deg/s. 85 is a committed hard turn you can still " +
                 "steer; higher values spin the aircraft faster than the camera can follow.")]
        public float pivotYawRate = 85f;
        [Tooltip("Seconds after engaging before the air brake starts to bite. Below this, the " +
                 "reversal behaves as a hard turn that keeps its speed — so a tap rotates you " +
                 "through a 90 degree corner, a hold slows you for a 180.")]
        public float pivotBrakeDelay = 0.35f;
        [Tooltip("Seconds to ramp the brake to full after the delay.")]
        public float pivotBrakeRamp = 0.6f;
        [Tooltip("Yaw authority multiplier applied while pivoting.")]
        public float pivotYawMultiplier = 4f;
        [Tooltip("Lateral grip while pivoting: near zero, so the velocity keeps its heading.")]
        public float pivotGrip = 0.5f;
        [Tooltip("Thrust retained while pivoting. Keep this near 1: cutting the engine made " +
                 "drag alone stop the aircraft, which is not what a post-stall turn does.")]
        public float pivotThrustScale = 1f;
        [Tooltip("The reversal's brake fades out at this speed, so holding it slows you to a " +
                 "controllable rate instead of stopping you dead. This is the counterbalance.")]
        public float pivotBrakeFloor = 40f;
        [Tooltip("Constant deceleration while pivoting, m/s^2 — the airframe as an air brake. " +
                 "38 bleeds roughly half your speed over a full committed reversal, which is " +
                 "punishing but recoverable; 60 stopped the aircraft dead and felt broken.")]
        public float pivotBrake = 38f;
        [Tooltip("Gravity scale while pivoting. Real post-stall flight sinks; we soften it so the move stays usable.")]
        public float pivotGravityScale = 0.25f;
        [Tooltip("Below this entry speed the reversal cannot be initiated.")]
        public float pivotMinEntrySpeed = 55f;
        [Tooltip("Degrees of heading swept per charge unit. 60 -> a 180 degree reversal is tier 3.")]
        public float pivotChargeDegPerUnit = 60f;

        // -- Drift charge (see docs/superpowers/specs/...-drift-and-flow-design.md) --
        [Header("Drift charge")]
        public float sweetPeakDeg = 34f;
        public float sweetWidthDeg = 34f;
        public float sweetFloor = 0.15f;
        [Tooltip("Tier units accumulated per second at a perfect sweet-spot hold on a medium corner.")]
        public float tierTime = 0.6f;
        public float tier1Threshold = 0.8f;
        public float tier2Threshold = 1.6f;
        public float tier3Threshold = 2.6f;
        [Tooltip("Charge rate multiplier once the player is past tier 3.")]
        public float overholdDecay = 0.5f;
        public float perfectWindowMs = 120f;
        public float verticalDriftChargeMult = 0.8f;
        public float verticalDriftThresholdDeg = 15f;

        // -- Boost payout -----------------------------------------------------
        // Reference: Speed Drifters grants ~1.4x top speed for ~1.2 s on a nitro.
        // Mario Kart 8's boosts last 0.62 / 1.67 / 2.63 s.
        // A boost must raise the SPEED CAP, not merely add acceleration: at top speed the
        // drag is already ~44 m/s^2, so +36 m/s^2 of thrust was still a net deceleration.
        [Header("Boost payout")]
        public float[] boostDuration = { 0.8f, 1.1f, 1.4f };
        [Tooltip("Acceleration while boosting. Clamped further by the remaining headroom to the boosted cap.")]
        public float[] boostAccel = { 45f, 60f, 75f };
        [Tooltip("Fractional increase in top speed per tier. Tier 3 = +40%, matching Speed Drifters' ~1.4x.")]
        public float[] boostSpeedBonus = { 0.15f, 0.26f, 0.40f };

        // -- Nitro gauge (banked, spend manually) -----------------------------
        // Speed Drifters' second resource: drifting fills a bar, and pressing the button
        // spends the whole thing on one long, very fast thrust.
        [Header("Nitro gauge")]
        public float nitroMax = 100f;
        [Tooltip("Gauge earned by one fully-charged (tier 3) drift release. 50 means two great corners buy one nitro.")]
        public float nitroPerFullCharge = 50f;
        [Tooltip("Extra nitro fill per Flow level. Chaining is what makes the gauge arrive faster, " +
                 "which is how the combo loop feeds itself.")]
        public float flowNitroBonusPerLevel = 0.15f;

        [Header("Combo variety")]
        [Tooltip("Bonus per DISTINCT move type in the chain (drift / reversal / nitro). " +
                 "Repeating one move never beats mixing them, which is what makes the combo a " +
                 "pattern rather than a rhythm.")]
        public float varietyBonusPerType = 0.10f;
        [Tooltip("Fractional top-speed increase while nitro burns. 0.50 = 605 km/h at 403 cruise.")]
        public float nitroSpeedBonus = 0.50f;
        public float nitroDuration = 3f;
        public float nitroAccel = 95f;

        // -- Flow chain -------------------------------------------------------
        [Header("Flow")]
        public float chainWindowMs = 1600f;
        public int maxFlow = 5;
        public float flowFloorPerLevel = 0.025f;     // +2.5% speed floor per level
        public float flowDurationPerLevel = 0.08f;   // +8% boost duration per level
        public float floorRecoveryRate = 2f;         // 1/s toward the floor

        // -- Collision / handling ---------------------------------------------
        [Header("Collision")]
        public float planeRadius = 5f;
        public float wallFriction = 0.85f;

        // -- Reference --------------------------------------------------------
        [Tooltip("Nominal top speed used to normalise charge and the Flow floor. Derived from thrust/drag at authoring time.")]
        public float topSpeedReference = 112f;

        public float ThresholdForTier(int tier) => tier switch
        {
            1 => tier1Threshold,
            2 => tier2Threshold,
            3 => tier3Threshold,
            _ => tier3Threshold
        };

        public static PlaneProfile CreateDefault() => new PlaneProfile();
    }
}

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
        public float yawFromBank = 0.55f;      // deg/s of yaw per deg of bank
        public float maxYawRate = 45f;         // deg/s — stops full-bank turns from snapping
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
        [Header("Boost payout")]
        public float[] boostDuration = { 1.0f, 1.6f, 2.4f };
        public float[] boostAccel = { 18f, 26f, 36f };

        // -- Flow chain -------------------------------------------------------
        [Header("Flow")]
        public float chainWindowMs = 1600f;
        public int maxFlow = 5;
        public float flowFloorPerLevel = 0.025f;     // +2.5% speed floor per level
        public float flowDurationPerLevel = 0.08f;   // +8% boost duration per level
        public float floorRecoveryRate = 2f;         // 1/s toward the floor

        // -- Collision / handling ---------------------------------------------
        [Header("Collision")]
        public float planeRadius = 3f;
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

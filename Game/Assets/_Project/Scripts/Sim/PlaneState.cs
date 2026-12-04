using UnityEngine;

namespace Sora.Sim
{
    /// <summary>Player input for one simulation tick. Analog axes are -1..1.</summary>
    public struct FlightInput
    {
        public float pitch;   // +1 nose up
        public float roll;    // +1 roll right
        public float throttle; // 0..1
        public float steer;   // -1 left, +1 right. Raw intent, used by the reversal.
        public bool drift;
        public bool brake;    // speed brake: cuts thrust, adds deceleration, breaks Flow
        public bool nitro;    // spend the banked nitro gauge
        public bool barrel;   // trigger a barrel roll (edge-triggered)
    }

    /// <summary>
    /// Complete simulation state for one aircraft. Everything the next tick depends on
    /// lives here — no hidden caches, no Unity component state, no Time.deltaTime.
    /// </summary>
    public struct PlaneState
    {
        // Pose
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion orientation;
        public Vector3 angularVelocity; // body space, deg/s

        // Drift
        public float gripCurrent;       // smoothed grip used this tick
        public bool wasDrifting;
        public bool wasBraking;
        public bool pivoting;           // post-stall reversal active
        public float pivotTime;         // seconds since the reversal engaged
        public float alphaDeg;          // current angle between nose and velocity vector
        public float headingSweptDeg;   // heading change accumulated in this reversal

        // Charge accumulator, in "tier units" (1.0 == tier 1)
        public float charge;
        public int tier;                // 0..3, achieved tier for the current drift
        public float timeSinceTierCross;

        // Boost
        public float boostTimer;
        public float boostAccel;
        public float boostBonus;   // temporary increase in top speed, e.g. 0.40 = +40%
        public float nitroTimer;   // banked nitro currently firing
        public float barrelTimer;  // barrel roll in progress
        public float barrelDirection; // +1 right, -1 left

        // Flow / combo
        public int flow;
        public float chainTimer;
        public float peakFlow;
        public int comboMask;      // bitmask of action types used in this chain
        public int comboHistory;   // last 3 actions, 2 bits each, newest lowest

        // Progression
        public float ultimateMeter;

        public float Speed => velocity.magnitude;
        public bool IsBoosting => boostTimer > 0f;

        /// <summary>Deterministic hash of simulation state, for replay and netcode comparisons.</summary>
        public readonly ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            void Mix(float f)
            {
                // Quantise before hashing so render-only float noise cannot cause false mismatches.
                int q = Mathf.RoundToInt(f * 1000f);
                h = (h ^ (uint)q) * 1099511628211UL;
            }

            Mix(position.x); Mix(position.y); Mix(position.z);
            Mix(velocity.x); Mix(velocity.y); Mix(velocity.z);
            Mix(orientation.x); Mix(orientation.y); Mix(orientation.z); Mix(orientation.w);
            Mix(angularVelocity.x); Mix(angularVelocity.y); Mix(angularVelocity.z);
            Mix(charge); Mix(tier); Mix(boostTimer); Mix(flow); Mix(chainTimer); Mix(ultimateMeter);
            return h;
        }
    }
}

using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Drift charge, tier release and the Flow chain.
    /// <para>Implements docs/superpowers/specs/2026-11-29-drift-and-flow-design.md.
    /// Pure arithmetic over slip angle, speed and course curvature — no physics, no state
    /// outside <see cref="PlaneState"/>, so it is deterministic and replayable.</para>
    /// </summary>
    public static class DriftModel
    {
        public static float SlipYawDeg(Vector3 localVelocity) =>
            Mathf.Abs(Mathf.Atan2(localVelocity.x, localVelocity.z)) * Mathf.Rad2Deg;

        public static float SlipPitchDeg(Vector3 localVelocity) =>
            Mathf.Abs(Mathf.Atan2(localVelocity.y, localVelocity.z)) * Mathf.Rad2Deg;

        /// <summary>
        /// Charge multiplier by slip angle. Peaks at <see cref="PlaneProfile.sweetPeakDeg"/>
        /// and falls off both sides, flooring at <see cref="PlaneProfile.sweetFloor"/>.
        /// </summary>
        public static float SweetSpot(float slipDeg, PlaneProfile p)
        {
            float d = (slipDeg - p.sweetPeakDeg) / Mathf.Max(p.sweetWidthDeg, 0.001f);
            return Mathf.Clamp(1f - d * d, p.sweetFloor, 1f);
        }

        /// <summary>
        /// Accumulate charge for this tick. <paramref name="cornerFactor"/> comes from course
        /// curvature (0.55 straight .. 1.45 hairpin) and is the anti-snake mechanism.
        /// </summary>
        public static void Accumulate(ref PlaneState s, in PlaneProfile p, Vector3 localVelocity,
                                      float dt, float cornerFactor)
        {
            float slipYaw = SlipYawDeg(localVelocity);
            float slipPitch = SlipPitchDeg(localVelocity);

            float sweet = SweetSpot(slipYaw, p);
            float speedFactor = Mathf.Clamp(s.Speed / Mathf.Max(p.topSpeedReference, 1f), 0.5f, 1.15f);
            float vertical = slipPitch > p.verticalDriftThresholdDeg ? p.verticalDriftChargeMult : 1f;

            float rate = sweet * Mathf.Max(cornerFactor, 0f) * speedFactor * vertical
                         / Mathf.Max(p.tierTime, 0.001f);

            if (s.charge > p.tier3Threshold) rate *= p.overholdDecay;

            s.charge += rate * dt;

            int reached = 0;
            if (s.charge >= p.tier3Threshold) reached = 3;
            else if (s.charge >= p.tier2Threshold) reached = 2;
            else if (s.charge >= p.tier1Threshold) reached = 1;

            if (reached > s.tier)
            {
                s.tier = reached;
                s.timeSinceTierCross = 0f; // perfect window opens here
            }
            else
            {
                s.timeSinceTierCross += dt;
            }
        }

        /// <summary>
        /// Player let go of drift. Pays out the achieved tier, applies the perfect-release
        /// upgrade, advances the Flow chain. Returns true if a boost was granted.
        /// </summary>
        public static bool Release(ref PlaneState s, in PlaneProfile p)
        {
            if (s.tier <= 0 || s.charge < p.tier1Threshold)
            {
                ResetDrift(ref s);
                return false;
            }

            int tier = s.tier;

            bool perfect = s.timeSinceTierCross <= p.perfectWindowMs / 1000f;
            if (perfect) tier = Mathf.Min(tier + 1, 3);

            // Flow: continuing a chain raises the level, otherwise it restarts.
            s.flow = s.chainTimer > 0f ? Mathf.Min(s.flow + 1, p.maxFlow) : 0;

            int idx = Mathf.Clamp(tier - 1, 0, p.boostDuration.Length - 1);
            float duration = p.boostDuration[idx] * (1f + p.flowDurationPerLevel * s.flow);

            int tierIndex = Mathf.Clamp(idx, 0, p.boostSpeedBonus.Length - 1);
            s.boostTimer = Mathf.Max(s.boostTimer, duration);
            s.boostAccel = p.boostAccel[idx];
            s.boostBonus = Mathf.Max(s.boostBonus, p.boostSpeedBonus[tierIndex]);

            // Chain window begins when this boost ends.
            s.chainTimer = duration + p.chainWindowMs / 1000f;

            // Spending charge feeds the banked nitro gauge: a full tier-3 release earns
            // nitroPerFullCharge, so roughly 2-3 great corners buy one nitro.
            // Chaining multiplies the fill, which is what makes the combo loop self-feeding:
            // more combo -> more nitro -> more speed -> more corners to chain.
            float fill = (s.charge / Mathf.Max(p.tier3Threshold, 0.001f)) * p.nitroPerFullCharge;
            fill *= 1f + p.flowNitroBonusPerLevel * s.flow;

            s.ultimateMeter = Mathf.Min(p.nitroMax, s.ultimateMeter + fill);

            s.peakFlow = Mathf.Max(s.peakFlow, s.flow);
            ResetDrift(ref s);
            return true;
        }

        /// <summary>
        /// Charge earned by a post-stall reversal: paid for <em>heading swept</em>, not time,
        /// so a full 180° J-turn reaches tier 3 exactly when the nose has come all the way round.
        /// </summary>
        public static void AccumulateReversal(ref PlaneState s, in PlaneProfile p,
                                              float sweptDeg, float dt)
        {
            s.charge += sweptDeg / Mathf.Max(p.pivotChargeDegPerUnit, 1f);

            int reached = 0;
            if (s.charge >= p.tier3Threshold) reached = 3;
            else if (s.charge >= p.tier2Threshold) reached = 2;
            else if (s.charge >= p.tier1Threshold) reached = 1;

            if (reached > s.tier)
            {
                s.tier = reached;
                s.timeSinceTierCross = 0f;
            }
            else
            {
                s.timeSinceTierCross += dt;
            }
        }

        /// <summary>Advance the chain timer; expiry breaks the chain.</summary>
        public static void Tick(ref PlaneState s, in PlaneProfile p, float dt)
        {
            if (s.chainTimer <= 0f) return;

            s.chainTimer -= dt;
            if (s.chainTimer <= 0f)
            {
                s.chainTimer = 0f;
                s.flow = 0;
            }
        }

        /// <summary>
        /// Wall contact, hard braking, or a reset. Loses the chain and the pending boost.
        /// <para>The banked nitro gauge is deliberately NOT drained: it is a resource you earn
        /// over several corners, and having it shaved by a scrape made hitting a wall feel
        /// like losing progress you had already paid for.</para>
        /// </summary>
        public static void BreakChain(ref PlaneState s)
        {
            s.flow = 0;
            s.chainTimer = 0f;
            s.boostTimer = 0f;
            s.boostAccel = 0f;
            s.boostBonus = 0f;
            ResetDrift(ref s);
        }

        static void ResetDrift(ref PlaneState s)
        {
            s.charge = 0f;
            s.tier = 0;
            s.timeSinceTierCross = 0f;
        }
    }
}

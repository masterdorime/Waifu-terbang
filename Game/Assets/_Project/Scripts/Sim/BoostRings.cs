using UnityEngine;

namespace Sora.Sim
{
    /// <summary>One speed gate on the course: a hoop to fly through for a shove.</summary>
    public struct BoostRing
    {
        public Vector3 centre;

        /// <summary>Unit direction of travel through the ring.</summary>
        public Vector3 forward;

        public float radius;
    }

    /// <summary>
    /// Detects the aircraft passing through a boost ring.
    /// <para>Tested as a segment crossing the ring's plane, not as a proximity check: at
    /// 400 km/h a catch-up step can move the aircraft 10 m, and a proximity test would either
    /// miss the ring or fire while merely flying past it.</para>
    /// </summary>
    public static class BoostRings
    {
        /// <summary>
        /// Index of the first ring the segment <paramref name="prev"/> to
        /// <paramref name="cur"/> passed through, or -1. Only a forward pass counts, so a ring
        /// cannot be farmed by reversing through it.
        /// </summary>
        public static int Crossed(BoostRing[] rings, Vector3 prev, Vector3 cur)
        {
            if (rings == null) return -1;

            for (int i = 0; i < rings.Length; i++)
            {
                BoostRing ring = rings[i];
                Vector3 forward = ring.forward.sqrMagnitude > 0f
                    ? ring.forward.normalized
                    : Vector3.forward;

                float before = Vector3.Dot(prev - ring.centre, forward);
                float after = Vector3.Dot(cur - ring.centre, forward);

                // Behind the ring to in front of it: a forward pass.
                if (before >= 0f || after < 0f) continue;

                float t = before / (before - after);
                Vector3 point = Vector3.Lerp(prev, cur, t);

                Vector3 offset = point - ring.centre;
                offset -= forward * Vector3.Dot(offset, forward);

                if (offset.sqrMagnitude <= ring.radius * ring.radius) return i;
            }

            return -1;
        }
    }
}

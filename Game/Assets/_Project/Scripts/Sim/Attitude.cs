using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Attitude helpers that stay correct when the aircraft is pitched.
    /// <para>The naive bank formula — <c>SignedAngle(up, planeUp, forward)</c> — measures the
    /// full 3D angle between the two up vectors, which is the <em>pitch</em> when the aircraft
    /// climbs, and its sign comes from a dot product that is mathematically zero for a pure
    /// pitch. The result flips sign every frame, so anything using it rolls at 60 Hz.</para>
    /// </summary>
    public static class Attitude
    {
        /// <summary>Roll about the nose axis. Zero when the wings are level, whatever the pitch.</summary>
        public static float BankDeg(Vector3 forward, Vector3 up)
        {
            Vector3 f = forward.normalized;

            Vector3 worldUp = Vector3.ProjectOnPlane(Vector3.up, f);
            Vector3 planeUp = Vector3.ProjectOnPlane(up, f);

            if (worldUp.sqrMagnitude < 1e-5f || planeUp.sqrMagnitude < 1e-5f)
                return 0f;

            return Vector3.SignedAngle(worldUp, planeUp, f);
        }

        /// <summary>Nose elevation in degrees; positive is climbing.</summary>
        public static float PitchDeg(Vector3 forward) =>
            Mathf.Asin(Mathf.Clamp(forward.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
    }
}

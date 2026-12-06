using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Turns "car-style" racing input into aircraft control.
    /// <para>Every arcade racer gives you one input per result: push left, you go left.
    /// Ace Combat's <em>Expert</em> scheme instead asks you to roll, then pitch — which is
    /// accurate and unplayable with a keyboard at 400 km/h. Ace Combat's <em>Standard</em>
    /// scheme, SkyDrift and Wipeout all hide the roll: the aircraft banks for you.</para>
    /// <para>This layer sits between the player and <see cref="FlightSim"/>. The simulation
    /// still receives angular rates and stays netcode-clean; only the mapping changes.</para>
    /// </summary>
    public static class RacingAssist
    {
        /// <summary>
        /// Convert racing input into flight input.
        /// </summary>
        /// <param name="raw">roll = steer (-1 left, +1 right), pitch = climb (-1 dive, +1 climb)</param>
        /// <param name="pitchAssistGain">0 disables altitude hold; 1 is aggressive.</param>
        /// <param name="targetClimbRate">Climb rate the floor ahead asks for, m/s.</param>
        /// <param name="altitudeError">Metres from the altitude the aircraft should be at;
        /// positive means it is too low.</param>
        /// <param name="altitudeGain">Metres per second of climb commanded per metre of error.
        /// 0 leaves the old behaviour, which only cancels vertical speed.</param>
        public static FlightInput Apply(in FlightInput raw, in PlaneState s,
                                        float maxBankDeg, float steerGain,
                                        float pitchAssistGain = 0.55f,
                                        float targetClimbRate = 0f,
                                        float altitudeError = 0f,
                                        float altitudeGain = 0f)
        {
            Vector3 forward = s.orientation * Vector3.forward;
            Vector3 up = s.orientation * Vector3.up;

            // Signed bank about the nose axis: negative = rolled right, positive = rolled left.
            // The old formula returned the PITCH when climbing and flipped sign every frame.
            float bankDeg = Attitude.BankDeg(forward, up);

            // Steer commands a bank angle; the rate is whatever closes the error.
            float desiredBank = -raw.roll * maxBankDeg;
            float rollCommand = Mathf.Clamp((bankDeg - desiredBank) * steerGain, -1f, 1f);

            // Altitude hold: the climb rate the floor asks for, plus a correction for how far
            // the aircraft is from the band it should be flying in. Cancelling vertical
            // velocity alone (target 0) only stops the drift — it never brings the aircraft
            // back up, which is why it used to settle into the fence line.
            float pitch = raw.pitch;
            if (Mathf.Abs(pitch) < 0.1f)
            {
                float desiredClimb = targetClimbRate + altitudeError * altitudeGain;
                pitch = Mathf.Clamp((desiredClimb - s.velocity.y) / 25f, -0.6f, 0.6f) * pitchAssistGain;
            }

            return new FlightInput
            {
                pitch = Mathf.Clamp(pitch, -1f, 1f),
                roll = rollCommand,
                steer = Mathf.Clamp(raw.roll, -1f, 1f),
                throttle = raw.throttle,
                drift = raw.drift,
                brake = raw.brake,
                nitro = raw.nitro,
                barrel = raw.barrel
            };
        }
    }
}

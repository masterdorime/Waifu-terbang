using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// The whole flight simulation. One pure function per tick.
    /// <para>Rules that must not be broken (they are what make ghosts, replays and host
    /// re-simulation possible):</para>
    /// <list type="bullet">
    /// <item>no Time.deltaTime — the caller supplies <c>dt</c></item>
    /// <item>no UnityEngine.Random</item>
    /// <item>no Rigidbody / PhysX</item>
    /// <item>no rendering, no scene lookups</item>
    /// </list>
    /// </summary>
    public static class FlightSim
    {
        public const float TickRate = 60f;
        public const float FixedDelta = 1f / TickRate;

        public static PlaneState CreateAt(Vector3 position, Quaternion orientation,
                                          float forwardSpeed, PlaneProfile p)
        {
            Vector3 forward = orientation * Vector3.forward;
            return new PlaneState
            {
                position = position,
                orientation = orientation,
                velocity = forward * forwardSpeed,
                angularVelocity = Vector3.zero,
                gripCurrent = p.normalGrip
            };
        }

        /// <summary>Advance one fixed tick.</summary>
        /// <param name="cornerFactor">Course curvature 0.55 (straight) .. 1.45 (hairpin).</param>
        public static void Step(ref PlaneState s, in FlightInput input, PlaneProfile p,
                                float dt, float cornerFactor = 1f)
        {
            float speedIn = s.velocity.magnitude;

            Vector3 forward = s.orientation * Vector3.forward;
            Vector3 up = s.orientation * Vector3.up;

            float alphaDeg = speedIn > 1f ? Vector3.Angle(forward, s.velocity) : 0f;

            // ---- 0a. Nitro: spend the banked gauge ---------------------------------
            // A second resource alongside the per-drift boost: drifting fills it, and the
            // player spends the whole bar deliberately on one long thrust.
            if (input.nitro && s.nitroTimer <= 0f && s.ultimateMeter >= p.nitroMax)
            {
                s.ultimateMeter = 0f;
                s.nitroTimer = p.nitroDuration;

                // Nitro counts as a combo action, and keeping the chain alive through it is
                // what enables drift -> nitro -> drift sequences.
                DriftModel.Register(ref s, p, ComboAction.Nitro);
                s.chainTimer = Mathf.Max(s.chainTimer,
                                         p.nitroDuration + p.chainWindowMs / 1000f);
            }

            if (s.nitroTimer > 0f)
                s.nitroTimer = Mathf.Max(0f, s.nitroTimer - dt);

            // ---- 0b. Barrel roll -------------------------------------------------
            // Triggered on the edge, locked out while a roll or reversal is running.
            if (input.barrel && s.barrelTimer <= 0f && !s.pivoting && speedIn >= p.barrelMinSpeed)
            {
                s.barrelDirection = Mathf.Abs(input.steer) > 0.1f
                    ? Mathf.Sign(input.steer)
                    : (input.roll >= 0f ? 1f : -1f);

                s.barrelTimer = p.barrelDuration;

                // A shimmy sideways: the roll is a dodge, not just a spin.
                s.velocity += (s.orientation * Vector3.right) * (s.barrelDirection * p.barrelImpulse);
            }

            // ---- 0c. Post-stall reversal (Herbst / J-turn) -----------------------
            // Once engaged it stays engaged until the button is released, even as speed
            // collapses — otherwise the move would cancel itself halfway.
            bool pivoting = input.drift && (s.pivoting || speedIn >= p.pivotMinEntrySpeed);

            if (pivoting && !s.pivoting)
            {
                s.headingSweptDeg = 0f;
                s.pivotTime = 0f;
                s.charge = 0f;
                s.tier = 0;
            }

            if (pivoting)
                s.pivotTime += dt;

            // ---- 1. Orientation -------------------------------------------------
            // Bank about the nose axis. The naive SignedAngle(up, planeUp, forward) returns the
            // PITCH when the aircraft climbs, with a sign that flips every frame — which fed a
            // 60 Hz yaw oscillation straight into the flight model.
            float bankDeg = Attitude.BankDeg(forward, up);
            float yawApplied;
            Vector3 targetAngular;

            if (pivoting)
            {
                // Hold alpha with a proportional controller, not a threshold switch: a plain
                // "stop pitching at 70 degrees" lets momentum carry the nose past vertical,
                // after which forward points backwards and the boost decelerates the aircraft.
                // Guard on speed: at near-zero velocity the angle measurement is meaningless.
                float maxPitchRate = p.pivotAlphaDeg / Mathf.Max(p.pivotPitchTime, 0.05f);
                float pitchCmd = 0f;

                if (speedIn > 8f)
                {
                    float alphaError = p.pivotAlphaDeg - alphaDeg;   // + = need more alpha
                    float command = Mathf.Clamp(alphaError * p.pivotAlphaGain,
                                                -maxPitchRate, maxPitchRate);
                    pitchCmd = -command;                              // negative X = nose up
                }

                // Yaw is applied later as a rotation about the WORLD vertical axis, not the
                // aircraft's local Y. At 72° of alpha the body Y axis is tilted almost into
                // the horizontal, so a body-space yaw mostly rolls the aircraft and barely
                // changes heading. Rotating about the velocity vector is what the real
                // manoeuvre does — "rolls around its velocity vector while almost stopped".
                yawApplied = Mathf.Clamp(input.steer * p.pivotYawRate,
                                         -p.pivotYawRate, p.pivotYawRate);

                targetAngular = new Vector3(pitchCmd, 0f, -input.roll * p.rollRate * 0.5f);
            }
            else
            {
                float yawAuthority = input.drift ? p.driftYawMultiplier : 1f;
                float yawCeiling = input.drift ? p.driftMaxYawRate : p.maxYawRate;

                yawApplied = Mathf.Clamp(-bankDeg * p.yawFromBank * yawAuthority,
                                         -yawCeiling, yawCeiling);

                targetAngular = new Vector3(-input.pitch * p.pitchRate, yawApplied,
                                            -input.roll * p.rollRate);

                // Gentle auto-level: torque back toward world-up when not drifting.
                if (!input.drift)
                {
                    Vector3 worldUpInBody = Quaternion.Inverse(s.orientation) * Vector3.up;
                    float rollError = Mathf.Atan2(worldUpInBody.x,
                                                  Mathf.Max(worldUpInBody.y, 0.0001f)) * Mathf.Rad2Deg;
                    targetAngular.z -= rollError * p.autoLevelStrength;
                }
            }

            float response = 1f - Mathf.Exp(-p.angularResponse * dt);
            s.angularVelocity = Vector3.Lerp(s.angularVelocity, targetAngular, response);
            s.orientation = s.orientation * Quaternion.Euler(s.angularVelocity * dt);

            // Velocity-vector rotation for the reversal: a world-axis yaw, so the heading
            // actually sweeps no matter how far the nose is pitched up.
            if (pivoting)
                s.orientation = Quaternion.AngleAxis(yawApplied * dt, Vector3.up) * s.orientation;

            // Barrel roll: applied as a scripted rotation rather than a rate command, so it
            // lands exactly on 360 degrees in the stated time regardless of angular response.
            if (s.barrelTimer > 0f)
            {
                float barrelRate = 360f / Mathf.Max(p.barrelDuration, 0.05f);
                s.orientation = s.orientation * Quaternion.Euler(0f, 0f, -barrelRate * s.barrelDirection * dt);
                s.barrelTimer = Mathf.Max(0f, s.barrelTimer - dt);
            }

            s.orientation.Normalize();

            forward = s.orientation * Vector3.forward;
            up = s.orientation * Vector3.up;

            // ---- 2. Forces -------------------------------------------------------
            float speed = s.velocity.magnitude;

            float thrustScale = pivoting ? p.pivotThrustScale : 1f;
            float gravityScale = pivoting ? p.pivotGravityScale : p.gravityScale;

            Vector3 accel = forward * (input.throttle * p.maxThrust * thrustScale);

            if (speed > 0.001f)
            {
                float drag = p.dragLinear * speed + p.dragQuadratic * speed * speed;
                accel -= (s.velocity / speed) * drag;

                // Post-stall brake, ramped in after a short delay. A tap of the button is
                // therefore a hard turn that keeps its speed (a 90° corner); holding it
                // brings the air brake in and stops you (a 180° hairpin).
                if (pivoting)
                {
                    float ramp = Mathf.InverseLerp(p.pivotBrakeDelay,
                                                   p.pivotBrakeDelay + Mathf.Max(p.pivotBrakeRamp, 0.01f),
                                                   s.pivotTime);
                    ramp = ramp * ramp * (3f - 2f * ramp);   // smoothstep

                    // Fade the brake out near the floor so the manoeuvre settles at a
                    // controllable speed rather than stopping the aircraft dead.
                    float aboveFloor = Mathf.Clamp01((speed - p.pivotBrakeFloor) / 15f);

                    accel -= (s.velocity / speed) * (p.pivotBrake * ramp * aboveFloor);
                }

                // Speed brake: against the direction of travel, independent of the pivot.
                if (input.brake)
                    accel -= (s.velocity / speed) * p.brakeDecel;
            }

            // The speed brake cuts thrust entirely.
            if (input.brake)
                accel -= forward * (input.throttle * p.maxThrust * thrustScale);

            accel += Vector3.down * (9.81f * gravityScale);

            // Lift vanishes past the stall. At cruising alpha it cancels gravity.
            if (!pivoting)
            {
                float liftRatio = Mathf.Clamp01(speed / Mathf.Max(p.liftReferenceSpeed, 1f));
                accel += up * (9.81f * p.gravityScale * p.liftScale * liftRatio);
            }

            // Boost raises the SPEED CAP and pushes you toward it. Adding acceleration alone
            // was invisible: at top speed drag (~44 m/s^2) exceeded a tier-3 boost (36).
            if (s.boostTimer > 0f)
            {
                float boostedTop = p.topSpeedReference * (1f + s.boostBonus);
                if (speed < boostedTop)
                    accel += forward * Mathf.Min(s.boostAccel, (boostedTop - speed) * 8f);
            }

            // Nitro overrides the boost cap with a much higher one — this is the big thrust.
            if (s.nitroTimer > 0f)
            {
                float nitroTop = p.topSpeedReference * (1f + p.nitroSpeedBonus);
                if (speed < nitroTop)
                    accel += forward * Mathf.Min(p.nitroAccel, (nitroTop - speed) * 10f);
            }

            // Flow speed floor only exists while a chain is alive, and braking defeats it.
            if (s.flow > 0 && !input.brake)
            {
                float floorSpeed = p.topSpeedReference * (1f + p.flowFloorPerLevel * s.flow);
                if (speed < floorSpeed)
                    accel += forward * ((floorSpeed - speed) * p.floorRecoveryRate);
            }

            s.velocity += accel * dt;

            // ---- 3. Grip: lateral velocity decays, nose leads ---------------------
            float targetGrip = pivoting ? p.pivotGrip
                                        : (input.drift ? p.driftGrip : p.normalGrip);
            float tau = Mathf.Max(input.drift ? p.gripRampOut : p.gripRampIn, 1e-4f);
            s.gripCurrent = Mathf.Lerp(s.gripCurrent, targetGrip, 1f - Mathf.Exp(-dt / tau));

            Vector3 localVelocity = Quaternion.Inverse(s.orientation) * s.velocity;
            Vector3 lateral = new Vector3(localVelocity.x, localVelocity.y, 0f) *
                              Mathf.Exp(-s.gripCurrent * dt);
            localVelocity = lateral + Vector3.forward * localVelocity.z;
            s.velocity = s.orientation * localVelocity;

            // Banked-drift scrub. Not applied while pivoting: the reversal has its own brake.
            if (input.drift && !pivoting)
            {
                float slipRad = Mathf.Atan2(Mathf.Abs(localVelocity.x),
                                            Mathf.Max(localVelocity.z, 0.01f));
                if (slipRad > 0.15f)
                {
                    float current = s.velocity.magnitude;
                    if (current > 1f)
                        s.velocity -= (s.velocity / current) * (slipRad * p.driftScrub * dt);
                }
            }

            // ---- 4. Integrate ----------------------------------------------------
            s.position += s.velocity * dt;

            // ---- 5. Charge and Flow ---------------------------------------------
            bool drifting = input.drift && localVelocity.z > 5f;

            if (pivoting)
            {
                float swept = Mathf.Abs(yawApplied) * dt;
                s.headingSweptDeg += swept;
                DriftModel.AccumulateReversal(ref s, p, swept, dt);
            }
            else if (drifting)
            {
                DriftModel.Accumulate(ref s, p, localVelocity, dt, cornerFactor);
            }

            if (s.wasDrifting && !input.drift)
                DriftModel.Release(ref s, p);

            s.wasDrifting = input.drift;
            s.pivoting = pivoting;
            s.alphaDeg = alphaDeg;

            // Speed brake breaks the chain on the rising edge only, so holding it does not
            // spam the reset every tick.
            if (input.brake && !s.wasBraking && p.brakeBreaksChain)
                DriftModel.BreakChain(ref s);
            s.wasBraking = input.brake;

            DriftModel.Tick(ref s, p, dt);

            // ---- 6. Timers -------------------------------------------------------
            if (s.boostTimer > 0f)
            {
                s.boostTimer -= dt;
                if (s.boostTimer <= 0f)
                {
                    s.boostTimer = 0f;
                    s.boostAccel = 0f;
                    s.boostBonus = 0f;
                }
            }
        }

        /// <summary>
        /// Full corridor containment: walls, floor and ceiling. Pure arithmetic on the plane's
        /// position in corridor space, so it is testable without a scene and identical on every peer.
        /// </summary>
        public static bool ResolveCorridor(ref PlaneState s, float halfWidth, float lateral,
                                           Vector3 lateralAxis, float floorY, float ceilingY,
                                           PlaneProfile p) =>
            ResolveCorridor(ref s, halfWidth, halfWidth, lateral, lateralAxis, floorY, ceilingY, p);

        /// <summary>
        /// Corridor containment with a different limit on each side. A corner pulls its inside
        /// edge in and gives the width to the outside, so the two edges are no longer mirror
        /// images and cannot be collapsed into one half-width.
        /// </summary>
        public static bool ResolveCorridor(ref PlaneState s, float left, float right, float lateral,
                                           Vector3 lateralAxis, float floorY, float ceilingY,
                                           PlaneProfile p)
        {
            bool hit = ResolveWall(ref s, left, right, lateral, lateralAxis, p);

            float floorLimit = floorY + p.planeRadius;
            if (s.position.y < floorLimit)
            {
                s.position.y = floorLimit;
                if (s.velocity.y < 0f) s.velocity.y *= -0.15f;
                DriftModel.BreakChain(ref s);
                hit = true;
            }

            float ceilingLimit = ceilingY - p.planeRadius;
            if (s.position.y > ceilingLimit)
            {
                s.position.y = ceilingLimit;
                if (s.velocity.y > 0f) s.velocity.y *= -0.2f;
                DriftModel.BreakChain(ref s);
                hit = true;
            }

            return hit;
        }

        /// <summary>
        /// Analytic wall collision. No mesh, no PhysX: clamp lateral offset against the
        /// wall at this arc-length, kill the normal component, break the chain.
        /// </summary>
        public static bool ResolveWall(ref PlaneState s, float halfWidth, float lateral,
                                       Vector3 lateralAxis, PlaneProfile p) =>
            ResolveWall(ref s, halfWidth, halfWidth, lateral, lateralAxis, p);

        /// <summary>
        /// Analytic wall collision against two independent edges. No mesh, no PhysX: clamp the
        /// lateral offset against the edge on the side the aircraft is on, kill the normal
        /// component, break the chain.
        /// </summary>
        public static bool ResolveWall(ref PlaneState s, float left, float right, float lateral,
                                       Vector3 lateralAxis, PlaneProfile p)
        {
            float limit = (lateral >= 0f ? right : left) - p.planeRadius;
            if (Mathf.Abs(lateral) <= limit) return false;

            float clamped = Mathf.Sign(lateral) * limit;
            s.position += lateralAxis * (clamped - lateral);

            float normalSpeed = Vector3.Dot(s.velocity, lateralAxis);
            if (Mathf.Sign(normalSpeed) == Mathf.Sign(lateral))
                s.velocity -= lateralAxis * (normalSpeed * p.wallFriction);

            DriftModel.BreakChain(ref s);
            s.pivoting = false;
            return true;
        }
    }
}

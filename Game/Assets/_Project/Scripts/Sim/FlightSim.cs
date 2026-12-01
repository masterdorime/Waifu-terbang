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

        /// <summary>
        /// Advance one fixed tick.
        /// </summary>
        /// <param name="cornerFactor">Course curvature 0.55 (straight) .. 1.45 (hairpin).
        /// Supplied by the course so the sim never reads the track itself.</param>
        public static void Step(ref PlaneState s, in FlightInput input, PlaneProfile p,
                                float dt, float cornerFactor = 1f)
        {
            Vector3 forward = s.orientation * Vector3.forward;
            Vector3 up = s.orientation * Vector3.up;

            // ---- 1. Orientation -------------------------------------------------
            // Bank angle, signed around the nose. Positive when the plane is rolled left.
            float bankDeg = Vector3.SignedAngle(Vector3.up, up, forward);

            // Yaw is driven by bank, not by a raw axis — this is what makes it read as flight.
            // Drifting raises both the authority and the ceiling so the nose can lead far
            // enough to actually read as a slip angle.
            float yawAuthority = input.drift ? p.driftYawMultiplier : 1f;
            float yawCeiling = input.drift ? p.driftMaxYawRate : p.maxYawRate;
            float yawRate = Mathf.Clamp(-bankDeg * p.yawFromBank * yawAuthority,
                                        -yawCeiling, yawCeiling);

            Vector3 targetAngular = new Vector3(
                -input.pitch * p.pitchRate,   // +pitch input = nose up
                yawRate,                      // bank right (bankDeg<0) = yaw right
                -input.roll * p.rollRate);    // +roll input = roll right

            // Gentle auto-level: torque back toward world-up when not drifting.
            if (!input.drift)
            {
                Vector3 worldUpInBody = Quaternion.Inverse(s.orientation) * Vector3.up;
                float rollError = Mathf.Atan2(worldUpInBody.x, Mathf.Max(worldUpInBody.y, 0.0001f))
                                  * Mathf.Rad2Deg;
                targetAngular.z -= rollError * p.autoLevelStrength;
            }

            float response = 1f - Mathf.Exp(-p.angularResponse * dt);
            s.angularVelocity = Vector3.Lerp(s.angularVelocity, targetAngular, response);
            s.orientation = s.orientation * Quaternion.Euler(s.angularVelocity * dt);
            s.orientation.Normalize();

            // Recompute body axes after rotating, so thrust and lift act on the current pose.
            forward = s.orientation * Vector3.forward;
            up = s.orientation * Vector3.up;

            // ---- 2. Forces -------------------------------------------------------
            float speed = s.velocity.magnitude;

            Vector3 accel = forward * (input.throttle * p.maxThrust);

            if (speed > 0.001f)
            {
                float drag = p.dragLinear * speed + p.dragQuadratic * speed * speed;
                accel -= (s.velocity / speed) * drag;
            }

            float gravityStrength = 9.81f * p.gravityScale;
            accel += Vector3.down * gravityStrength;

            // Lift along the plane's own up axis. At liftReferenceSpeed this cancels gravity,
            // so level flight is neutral and banking is what makes you sink — the core of
            // the energy economy without a stall model.
            float liftRatio = Mathf.Clamp01(speed / Mathf.Max(p.liftReferenceSpeed, 1f));
            accel += up * (gravityStrength * p.liftScale * liftRatio);

            if (s.boostTimer > 0f)
                accel += forward * s.boostAccel;

            // Flow speed floor: only exists while a chain is alive. At Flow 0 there is no floor
            // at all, otherwise throttle would be meaningless and the plane would be pinned at
            // top speed — which is exactly what made it feel uncontrollable.
            if (s.flow > 0)
            {
                float floorSpeed = p.topSpeedReference * (1f + p.flowFloorPerLevel * s.flow);
                if (speed < floorSpeed)
                    accel += forward * ((floorSpeed - speed) * p.floorRecoveryRate);
            }

            s.velocity += accel * dt;

            // ---- 3. Grip: lateral velocity decays, nose leads ---------------------
            float targetGrip = input.drift ? p.driftGrip : p.normalGrip;
            float tau = Mathf.Max(input.drift ? p.gripRampOut : p.gripRampIn, 1e-4f);
            s.gripCurrent = Mathf.Lerp(s.gripCurrent, targetGrip, 1f - Mathf.Exp(-dt / tau));

            Vector3 localVelocity = Quaternion.Inverse(s.orientation) * s.velocity;
            Vector3 lateral = new Vector3(localVelocity.x, localVelocity.y, 0f) *
                              Mathf.Exp(-s.gripCurrent * dt);
            localVelocity = lateral + Vector3.forward * localVelocity.z;
            s.velocity = s.orientation * localVelocity;

            // Drift scrub: holding a slip costs forward speed. Without this, drifting is free
            // turning and the boost has nothing to recover.
            if (input.drift)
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

            // ---- 5. Drift charge and Flow ---------------------------------------
            bool drifting = input.drift && localVelocity.z > 5f;

            if (drifting)
                DriftModel.Accumulate(ref s, p, localVelocity, dt, cornerFactor);

            if (s.wasDrifting && !input.drift)
                DriftModel.Release(ref s, p);

            s.wasDrifting = input.drift;
            DriftModel.Tick(ref s, p, dt);

            // ---- 6. Timers -------------------------------------------------------
            if (s.boostTimer > 0f)
            {
                s.boostTimer -= dt;
                if (s.boostTimer <= 0f)
                {
                    s.boostTimer = 0f;
                    s.boostAccel = 0f;
                }
            }
        }

        /// <summary>
        /// Full corridor containment: walls, floor and ceiling. Pure arithmetic on the plane's
        /// position in corridor space, so it is testable without a scene and identical on every peer.
        /// </summary>
        /// <param name="lateral">Plane's lateral offset from the corridor centreline.</param>
        /// <param name="lateralAxis">Unit lateral axis in world space.</param>
        /// <param name="floorY">World Y of the corridor floor.</param>
        /// <param name="ceilingY">World Y of the corridor rim.</param>
        public static bool ResolveCorridor(ref PlaneState s, float halfWidth, float lateral,
                                           Vector3 lateralAxis, float floorY, float ceilingY,
                                           PlaneProfile p)
        {
            bool hit = ResolveWall(ref s, halfWidth, lateral, lateralAxis, p);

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
        /// Analytic corridor collision. No mesh, no PhysX: clamp lateral offset against the
        /// wall at this arc-length, kill the normal component, break the chain.
        /// </summary>
        /// <param name="s">State to correct.</param>
        /// <param name="halfWidth">Corridor half-width at the plane's arc-length position.</param>
        /// <param name="lateral">Plane's lateral offset in corridor space.</param>
        /// <param name="lateralAxis">Unit vector of the corridor's lateral axis in world space.</param>
        /// <param name="p">Profile.</param>
        /// <returns>True if the wall was hit this tick.</returns>
        public static bool ResolveWall(ref PlaneState s, float halfWidth, float lateral,
                                       Vector3 lateralAxis, PlaneProfile p)
        {
            float limit = halfWidth - p.planeRadius;
            if (Mathf.Abs(lateral) <= limit) return false;

            float clamped = Mathf.Sign(lateral) * limit;
            s.position += lateralAxis * (clamped - lateral);

            float normalSpeed = Vector3.Dot(s.velocity, lateralAxis);
            if (Mathf.Sign(normalSpeed) == Mathf.Sign(lateral))
                s.velocity -= lateralAxis * (normalSpeed * p.wallFriction);

            DriftModel.BreakChain(ref s);
            return true;
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// Drives <see cref="FlightSim"/> at a fixed 60 Hz and interpolates the visual transform.
    /// This is the only place where real time meets simulated time.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // simulate before the camera and HUD read state
    public class SimRunner : MonoBehaviour
    {
        public PlaneProfile profile = PlaneProfile.CreateDefault();
        public CorridorCourse course;

        [Tooltip("Ignore the tuning values serialized into the scene and use the code defaults. " +
                 "During M1 tuning this is what lets a code change take effect on recompile " +
                 "instead of requiring a scene rebuild.")]
        public bool useDefaultProfile = true;

        [Tooltip("Auto throttle during the M1 feel test.")]
        [Range(0f, 1f)] public float throttle = 1f;

        [Header("Race start")]
        [Tooltip("Seconds of countdown before control is released.")]
        public float countdownSeconds = 3f;

        [Tooltip("A launch press this close to GO earns the start boost. Any earlier and it is " +
                 "just a wasted press.")]
        public float perfectWindow = 0.35f;

        [Tooltip("Length of the perfect-start boost, in seconds.")]
        public float launchBoostSeconds = 1.6f;

        [Tooltip("Extra top speed of the perfect-start boost.")]
        public float launchBoostBonus = 0.30f;

        [Tooltip("Acceleration of the perfect-start boost, m/s^2.")]
        public float launchBoostAccel = 55f;

        float _countdown;
        bool _racing;
        float _launchDelta = -1f;
        float _raceClock;

        public bool Racing => _racing;
        public float Countdown => _countdown;
        public bool PerfectStart { get; private set; }
        public float RaceClock => _raceClock;

        PlaneState _current;
        PlaneState _previous;
        float _accumulator;
        float[] _ringCooldown = System.Array.Empty<float>();

        public PlaneState Current => _current;
        public PlaneState Previous => _previous;

        /// <summary>Simulation steps run during the last Update, for the timing diagnostic.</summary>
        public int LastSteps { get; private set; }

        /// <summary>
        /// The state the aircraft is actually drawn at this frame. The mesh uses exactly this
        /// interpolation, so anything that follows the aircraft must use it too — tracking
        /// <see cref="Current"/> instead means following a 60 Hz step function while the
        /// aircraft moves smoothly, which is what made the plane judder on screen.
        /// </summary>
        public PlaneState Interpolated
        {
            get
            {
                float t = Mathf.Clamp01(_accumulator / FlightSim.FixedDelta);

                var s = _current;
                s.position = Vector3.Lerp(_previous.position, _current.position, t);
                s.orientation = Quaternion.Slerp(_previous.orientation, _current.orientation, t);
                s.velocity = Vector3.Lerp(_previous.velocity, _current.velocity, t);
                return s;
            }
        }

        /// <summary>Slip angle of the current state, for the HUD.</summary>
        public float SlipDeg
        {
            get
            {
                Vector3 local = Quaternion.Inverse(_current.orientation) * _current.velocity;
                return DriftModel.SlipYawDeg(local);
            }
        }

        void Awake()
        {
            if (useDefaultProfile) profile = PlaneProfile.CreateDefault();
            if (course == null) course = FindFirstObjectByType<CorridorCourse>();

            // Drift is invisible without the trail; add it automatically so a generated scene
            // cannot end up with a silent drift.
            if (GetComponent<DriftVisuals>() == null)
            {
                var visuals = gameObject.AddComponent<DriftVisuals>();
                visuals.runner = this;
            }

            // -diag records per-frame timing and camera-space motion, then quits by itself.
            if (LaunchArgs.Has("-diag") && GetComponent<MotionDiagnostics>() == null)
                gameObject.AddComponent<MotionDiagnostics>();

            ResetToStart();
        }

        public void ResetToStart()
        {
            // Belt and braces: if the course has not baked its samples yet (execution order,
            // or a course added at runtime), SpawnPoint would be meaningless and the aircraft
            // would start inside the rock.
            if (course != null && course.GateArcLengths.Length == 0)
                course.Build();

            // -start 0.7 drops the aircraft 70% of the way round. Purely a development aid:
            // it is the only way to look at a section without flying the whole lap to it.
            float fraction = LaunchArgs.Float("-start", 0f);
            float arc = fraction * (course != null ? course.Perimeter : 0f);

            Vector3 start;
            Quaternion rot;

            if (course != null && course.UsesFilletPath && fraction <= 0f)
            {
                // The grid is the multiplayer field's parking: -grid picks a slot, so four or
                // five aircraft can be placed on the line without the sim knowing about it.
                int slot = Mathf.Clamp(LaunchArgs.Int("-grid", 0), 0, course.GridSlotCount - 1);
                start = course.GridSlotPosition(slot);
                rot = course.GridSlotRotation(slot);
            }
            else
            {
                start = course != null
                    ? course.PointAt(arc) + Vector3.up * course.SpawnAltitude
                    : new Vector3(0f, 34f, -40f);
                rot = course != null ? course.RotationAt(arc) : Quaternion.identity;
            }

            _current = FlightSim.CreateAt(start, rot, 80f, profile);
            _previous = _current;
            _accumulator = 0f;
            _ringCooldown = course != null ? new float[course.Rings.Length] : System.Array.Empty<float>();
            ApplyVisual(1f);

            _countdown = countdownSeconds;
            _racing = false;
            _launchDelta = -1f;
            PerfectStart = false;
            _raceClock = 0f;

            // R / race restart also resets lap progress.
            var race = FindFirstObjectByType<RaceProgress>();
            if (race != null) race.ResetProgress();
        }

        void Start()
        {
            // Frame pacing is a command-line knob during development: a fixed-step game at the
            // same rate as the display has no interpolation headroom, and that is the first
            // thing to rule out when the picture judders.
            Application.targetFrameRate = LaunchArgs.Int("-fps", 60);
            QualitySettings.vSyncCount = LaunchArgs.Int("-vsync", 0);
        }

        void Update()
        {
            if (!_racing)
            {
                // -launch <seconds> simulates a press that many seconds before GO, so the
                // perfect-start state can be captured without pressing a key.
                float auto = LaunchArgs.Float("-launch", -1f);
                if (_launchDelta < 0f && auto >= 0f && _countdown <= auto)
                    _launchDelta = Mathf.Max(_countdown, 0f);

                // Sample the press before the countdown ticks, so a press on the GO frame counts
                // rather than landing one frame late.
                if (_launchDelta < 0f && LaunchPressed())
                    _launchDelta = Mathf.Max(_countdown, 0f);

                _countdown -= Time.deltaTime;

                if (_countdown <= 0f)
                {
                    _countdown = 0f;
                    _racing = true;
                    ApplyLaunchBoost();
                }

                // Held on the grid: no simulation, but the aircraft is still drawn.
                ApplyVisual(0f);
                return;
            }

            _raceClock += Time.deltaTime;

            var raw = ReadInput();

            _accumulator += Time.deltaTime;

            // Cap catch-up so a frame hitch cannot freeze the game in a long catch-up loop.
            int maxSteps = 5;
            int steps = 0;

            while (_accumulator >= FlightSim.FixedDelta && steps < maxSteps)
            {
                _accumulator -= FlightSim.FixedDelta;
                steps++;

                _previous = _current;

                // RacingAssist converts steer/pitch into aircraft attitude so that one input
                // produces one result, like every other racer. The climb-rate target comes
                // from the floor ahead, so altitude hold tracks the circuit instead of
                // pinning the aircraft to sea level, and the altitude error pulls it back to
                // the band when it has drifted out of it.
                float targetClimb = 0f;
                float altitudeError = 0f;
                if (course != null)
                {
                    Vector3 fwd = _current.orientation * Vector3.forward;
                    float here = course.FloorHeightAt(_current.position);
                    float ahead = course.FloorHeightAt(_current.position + fwd * 70f);
                    float horizontal = new Vector3(_current.velocity.x, 0f, _current.velocity.z).magnitude;
                    targetClimb = (ahead - here) / 70f * horizontal;
                    altitudeError = here + course.SpawnAltitude - _current.position.y;
                }

                FlightInput input = RacingAssist.Apply(raw, _current,
                                                       profile.assistMaxBankDeg,
                                                       profile.assistSteerGain,
                                                       profile.assistPitchGain,
                                                       targetClimb,
                                                       altitudeError,
                                                       profile.assistAltitudeGain);

                float cornerFactor = course != null ? course.CornerFactorAt(_current.position) : 1f;
                FlightSim.Step(ref _current, input, profile, FlightSim.FixedDelta, cornerFactor);

                if (course != null)
                    course.Resolve(ref _current, profile);

                TickBoostRings(_previous.position, _current.position);
            }

            // If we hit the catch-up cap, drop only the excess. Zeroing the accumulator
            // entirely makes the next frame interpolate from a stale state — a visible hitch.
            if (steps == maxSteps)
                _accumulator = Mathf.Min(_accumulator, FlightSim.FixedDelta);

            LastSteps = steps;

            ApplyVisual(Mathf.Clamp01(_accumulator / FlightSim.FixedDelta));
        }

        /// <summary>
        /// Speed rings: fly through the hoop and get a shove. Tested against the segment the
        /// aircraft actually travelled this step, so a catch-up step cannot skip a ring and a
        /// slow pass cannot fire one twice.
        /// </summary>
        void TickBoostRings(Vector3 from, Vector3 to)
        {
            if (course == null) return;

            BoostRing[] rings = course.Rings;
            if (rings.Length == 0) return;

            if (_ringCooldown.Length != rings.Length)
            {
                _ringCooldown = new float[rings.Length];
            }
            else
            {
                for (int i = 0; i < _ringCooldown.Length; i++)
                    _ringCooldown[i] = Mathf.Max(0f, _ringCooldown[i] - FlightSim.FixedDelta);
            }

            int hit = BoostRings.Crossed(rings, from, to);
            if (hit < 0 || _ringCooldown[hit] > 0f) return;

            _ringCooldown[hit] = 3f;
            _current.boostTimer = Mathf.Max(_current.boostTimer, course.ringBoostSeconds);
            _current.boostBonus = Mathf.Max(_current.boostBonus, course.ringBoostBonus);
            _current.boostAccel = Mathf.Max(_current.boostAccel, course.ringBoostAccel);
        }

        /// <summary>
        /// The launch gauge: one press inside the window before GO buys a short boost. It reuses
        /// the drift boost fields, so there is only one boost model in the game.
        /// </summary>
        void ApplyLaunchBoost()
        {
            if (!RaceStart.IsPerfect(_launchDelta, perfectWindow)) return;

            PerfectStart = true;
            _current.boostTimer = launchBoostSeconds;
            _current.boostBonus = launchBoostBonus;
            _current.boostAccel = launchBoostAccel;
        }

        /// <summary>E / RightShift / gamepad west or north — the same keys as nitro, pressed once.</summary>
        static bool LaunchPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame))
                return true;

            var gp = Gamepad.current;
            return gp != null &&
                   (gp.buttonWest.wasPressedThisFrame || gp.buttonNorth.wasPressedThisFrame);
        }

        void ApplyVisual(float t)
        {
            transform.position = Vector3.Lerp(_previous.position, _current.position, t);
            transform.rotation = Quaternion.Slerp(_previous.orientation, _current.orientation, t);
        }

        FlightInput ReadInput()
        {
            float pitch = 0f;
            float roll = 0f;
            bool drift = false;
            bool brake = false;
            bool nitro = false;
            bool barrel = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) pitch += 1f;
                if (kb.sKey.isPressed) pitch -= 1f;
                if (kb.dKey.isPressed) roll += 1f;
                if (kb.aKey.isPressed) roll -= 1f;
                drift |= kb.leftShiftKey.isPressed;
                brake |= kb.spaceKey.isPressed;
                nitro |= kb.eKey.isPressed || kb.rightShiftKey.isPressed;
                barrel |= kb.qKey.wasPressedThisFrame;

                if (kb.rKey.wasPressedThisFrame && course != null)
                    ResetToStart();
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                Vector2 stick = gp.leftStick.ReadValue();
                roll += stick.x;
                pitch += stick.y;
                drift |= gp.rightTrigger.ReadValue() > 0.35f
                         || gp.buttonSouth.isPressed
                         || gp.leftShoulder.isPressed;
                brake |= gp.leftTrigger.ReadValue() > 0.35f || gp.buttonEast.isPressed;
                nitro |= gp.buttonWest.isPressed || gp.buttonNorth.isPressed;
                barrel |= gp.buttonNorth.wasPressedThisFrame;
            }

            return new FlightInput
            {
                pitch = Mathf.Clamp(pitch, -1f, 1f),
                roll = Mathf.Clamp(roll, -1f, 1f),
                steer = Mathf.Clamp(roll, -1f, 1f),
                throttle = throttle,
                drift = drift,
                brake = brake,
                nitro = nitro,
                barrel = barrel
            };
        }
    }
}

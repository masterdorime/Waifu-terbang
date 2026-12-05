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

        PlaneState _current;
        PlaneState _previous;
        float _accumulator;

        public PlaneState Current => _current;
        public PlaneState Previous => _previous;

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
            float fraction = StartFraction();
            float arc = fraction * (course != null ? course.Perimeter : 0f);

            Vector3 start = course != null
                ? course.PointAt(arc) + Vector3.up * 34f
                : new Vector3(0f, 34f, -40f);
            Quaternion rot = course != null ? course.RotationAt(arc) : Quaternion.identity;

            _current = FlightSim.CreateAt(start, rot, 80f, profile);
            _previous = _current;
            _accumulator = 0f;
            ApplyVisual(1f);

            // R / race restart also resets lap progress.
            var race = FindFirstObjectByType<RaceProgress>();
            if (race != null) race.ResetProgress();
        }

        void Start()
        {
            // Stable frame pacing. Without a target, the editor renders as fast as it can and
            // the fixed-step accumulator sees wildly uneven frame times.
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        void Update()
        {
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
                // pinning the aircraft to sea level.
                float targetClimb = 0f;
                if (course != null)
                {
                    Vector3 fwd = _current.orientation * Vector3.forward;
                    float here = course.FloorHeightAt(_current.position);
                    float ahead = course.FloorHeightAt(_current.position + fwd * 70f);
                    float horizontal = new Vector3(_current.velocity.x, 0f, _current.velocity.z).magnitude;
                    targetClimb = (ahead - here) / 70f * horizontal;
                }

                FlightInput input = RacingAssist.Apply(raw, _current,
                                                       profile.assistMaxBankDeg,
                                                       profile.assistSteerGain,
                                                       profile.assistPitchGain,
                                                       targetClimb);

                float cornerFactor = course != null ? course.CornerFactorAt(_current.position) : 1f;
                FlightSim.Step(ref _current, input, profile, FlightSim.FixedDelta, cornerFactor);

                if (course != null)
                    course.Resolve(ref _current, profile);
            }

            // If we hit the catch-up cap, drop only the excess. Zeroing the accumulator
            // entirely makes the next frame interpolate from a stale state — a visible hitch.
            if (steps == maxSteps)
                _accumulator = Mathf.Min(_accumulator, FlightSim.FixedDelta);

            ApplyVisual(Mathf.Clamp01(_accumulator / FlightSim.FixedDelta));
        }

        static float StartFraction()
        {
            var args = System.Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-start") continue;

                if (float.TryParse(args[i + 1],
                                   System.Globalization.NumberStyles.Float,
                                   System.Globalization.CultureInfo.InvariantCulture,
                                   out float value))
                    return Mathf.Clamp01(value);
            }

            return 0f;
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

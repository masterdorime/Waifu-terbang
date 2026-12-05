using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// Chase camera. Roll is steering feedback, so the camera shows it rather than fighting it;
    /// FOV is speed-driven with a single boost punch.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]   // after SimRunner (-100)
    public class ChaseCamera : MonoBehaviour
    {
        public SimRunner target;
        public CorridorCourse course;

        [Header("Rig")]
        public float distance = 17f;
        public float height = 5.5f;
        public float positionDamping = 6f;
        public float rotationDamping = 8f;

        [Header("FOV")]
        public float fovMin = 62f;
        public float fovMax = 94f;
        public float fovAtSpeed = 112f;
        [Tooltip("FOV kick on boost. 6 was invisible; 14 reads as a shove.")]
        public float boostPunch = 14f;
        [Tooltip("How fast the kick arrives. High attack = a hit, not a drift.")]
        public float punchAttack = 400f;
        public float punchRelease = 45f;

        [Header("Boost shake")]
        public float shakeAmplitude = 0.35f;

        [Header("Roll")]
        [Range(0f, 1f)] public float rollFollow = 0.7f;

        Camera _cam;
        float _boostPunch;
        float _diagTimer;
        bool _diagLogged;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (target == null) target = FindFirstObjectByType<SimRunner>();

            // Boost feedback lives on the camera so generated scenes need no extra wiring.
            if (GetComponent<BoostFeedback>() == null)
            {
                var feedback = gameObject.AddComponent<BoostFeedback>();
                feedback.runner = target;
            }
        }

        void Start() => Snap();

        public void Snap()
        {
            if (target == null) return;

            var s = target.Interpolated;
            Vector3 forward = s.Speed > 1f ? s.velocity.normalized : s.orientation * Vector3.forward;
            transform.position = s.position - forward * distance + Vector3.up * height;
            transform.rotation = Quaternion.LookRotation(s.position - transform.position, Vector3.up);
        }

        void LateUpdate()
        {
            if (target == null) return;

            var s = target.Interpolated;

            // One-shot evidence for the interpolation fix: how far the old camera target (the
            // raw 60 Hz state) sat from the aircraft that is actually drawn, against the
            // target the camera uses now.
            if (!_diagLogged)
            {
                _diagTimer += Time.deltaTime;
                if (_diagTimer > 3f)
                {
                    _diagLogged = true;
                    float rawGap = (target.Current.position - target.transform.position).magnitude;
                    float interpolatedGap = (s.position - target.transform.position).magnitude;
                    Debug.Log($"[Sora] camera target offset — raw state {rawGap:0.000} m, " +
                              $"interpolated {interpolatedGap:0.000} m");
                }
            }

            Vector3 forward = s.Speed > 1f ? s.velocity.normalized : s.orientation * Vector3.forward;

            // Lateral offset opposite the slip keeps the drift silhouette readable.
            Vector3 localVel = Quaternion.Inverse(s.orientation) * s.velocity;
            float slipSign = Mathf.Sign(localVel.x);
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;

            Vector3 desired = s.position
                              - forward * distance
                              + Vector3.up * height
                              - side * slipSign * 1.2f;

            transform.position = Vector3.Lerp(transform.position, desired,
                1f - Mathf.Exp(-positionDamping * Time.deltaTime));

            // Never let the camera drop through the canyon floor or rise past the rim. Both
            // are local now: the floor climbs, and the wall height changes by section.
            float floorY = course != null ? course.FloorHeightAt(s.position) : 0f;
            float wall = course != null ? course.WallHeightAt(s.position) : 70f;
            float rim = floorY + Mathf.Max(wall - 8f, 12f);
            transform.position = new Vector3(
                transform.position.x,
                Mathf.Clamp(transform.position.y, floorY + 3f, rim),
                transform.position.z);

            // If the camera ever finds itself far from the aircraft — first frame, a reset,
            // or a long hitch — snap instead of crawling back. Without this the aircraft
            // renders as a distant speck for the first several seconds of every run.
            if ((transform.position - desired).sqrMagnitude > 80f * 80f)
            {
                transform.position = desired;
                transform.rotation = Quaternion.LookRotation(
                    (s.position + forward * 12f - desired).normalized, Vector3.up);
            }

            float bankDeg = Vector3.SignedAngle(Vector3.up, s.orientation * Vector3.up,
                                                s.orientation * Vector3.forward);

            Quaternion look = Quaternion.LookRotation(
                (s.position + forward * 12f - transform.position).normalized, Vector3.up);
            // During a barrel roll the horizon tilts but the camera does not spin with the
            // aircraft — otherwise a 360 turns into a full-screen rotation and you lose the track.
            float follow = s.barrelTimer > 0f ? rollFollow * 0.5f : rollFollow;
            look *= Quaternion.Euler(0f, 0f, -bankDeg * follow);

            transform.rotation = Quaternion.Slerp(transform.rotation, look,
                1f - Mathf.Exp(-rotationDamping * Time.deltaTime));

            // Boost shake: view-only jitter. Small and high-frequency, so it reads as engine
            // violence rather than a broken camera.
            if (s.IsBoosting)
            {
                float shakeT = Time.time;
                transform.position += new Vector3(
                    Mathf.Sin(shakeT * 53f), Mathf.Cos(shakeT * 67f), 0f) * shakeAmplitude;
            }

            // FOV: speed base plus one decaying punch on boost. Fast attack, slow release.
            _boostPunch = s.IsBoosting
                ? Mathf.MoveTowards(_boostPunch, boostPunch, punchAttack * Time.deltaTime)
                : Mathf.MoveTowards(_boostPunch, 0f, punchRelease * Time.deltaTime);

            float t = Mathf.Clamp01(s.Speed / fovAtSpeed);
            _cam.fieldOfView = Mathf.Lerp(fovMin, fovMax, t) + _boostPunch;
        }
    }
}

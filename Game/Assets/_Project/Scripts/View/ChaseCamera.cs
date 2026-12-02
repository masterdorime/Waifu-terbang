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
        public float boostPunch = 6f;

        [Header("Roll")]
        [Range(0f, 1f)] public float rollFollow = 0.7f;

        Camera _cam;
        float _boostPunch;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (target == null) target = FindFirstObjectByType<SimRunner>();
        }

        void Start() => Snap();

        public void Snap()
        {
            if (target == null) return;

            var s = target.Current;
            Vector3 forward = s.Speed > 1f ? s.velocity.normalized : s.orientation * Vector3.forward;
            transform.position = s.position - forward * distance + Vector3.up * height;
            transform.rotation = Quaternion.LookRotation(s.position - transform.position, Vector3.up);
        }

        void LateUpdate()
        {
            if (target == null) return;

            var s = target.Current;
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

            // Never let the camera drop through the canyon floor or rise past the rim.
            float rim = course != null ? course.wallHeight - 8f : 62f;
            transform.position = new Vector3(
                transform.position.x,
                Mathf.Clamp(transform.position.y, 3f, rim),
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
            look *= Quaternion.Euler(0f, 0f, -bankDeg * rollFollow);

            transform.rotation = Quaternion.Slerp(transform.rotation, look,
                1f - Mathf.Exp(-rotationDamping * Time.deltaTime));

            // FOV: speed base plus one decaying punch on boost.
            _boostPunch = s.IsBoosting
                ? Mathf.MoveTowards(_boostPunch, boostPunch, 60f * Time.deltaTime)
                : Mathf.MoveTowards(_boostPunch, 0f, 25f * Time.deltaTime);

            float t = Mathf.Clamp01(s.Speed / fovAtSpeed);
            _cam.fieldOfView = Mathf.Lerp(fovMin, fovMax, t) + _boostPunch;
        }
    }
}

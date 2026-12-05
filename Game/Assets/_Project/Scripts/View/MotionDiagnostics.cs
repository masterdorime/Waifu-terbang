using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// Records per-frame timing and the aircraft's position in camera space so judder can be
    /// measured rather than argued about. Only runs with <c>-diag</c>; writes motion.csv and
    /// quits after the sample window, so a test run needs no manual timing.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class MotionDiagnostics : MonoBehaviour
    {
        public SimRunner runner;
        public Camera view;
        public int sampleFrames = 900;

        readonly StringBuilder _csv = new StringBuilder();
        int _frame;

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();
            if (view == null) view = Camera.main;

            _csv.AppendLine("frame,time,dt,steps,px,py,pz,pitch,roll,heading,cx,cy,cz");
        }

        void LateUpdate()
        {
            if (runner == null || view == null) return;

            float dt = Time.unscaledDeltaTime;

            Transform plane = runner.transform;
            Vector3 p = plane.position;
            Vector3 forward = plane.forward;
            float pitch = Sora.Sim.Attitude.PitchDeg(forward);
            float roll = Sora.Sim.Attitude.BankDeg(forward, plane.up);
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            Vector3 cam = view.transform.position;

            _csv.Append(_frame.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(Time.unscaledTime.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(dt.ToString("0.00000", CultureInfo.InvariantCulture)).Append(',')
                .Append(runner.LastSteps).Append(',')
                .Append(p.x.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(p.y.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(p.z.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(pitch.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(roll.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(heading.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(cam.x.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(cam.y.ToString("0.0000", CultureInfo.InvariantCulture)).Append(',')
                .Append(cam.z.ToString("0.0000", CultureInfo.InvariantCulture))
                .AppendLine();

            _frame++;
            if (_frame < sampleFrames) return;

            string dir = Path.Combine(Path.GetTempPath(), "opencode");
            Directory.CreateDirectory(dir);

            string path = Path.Combine(dir, $"motion_fps{Application.targetFrameRate}_vs{QualitySettings.vSyncCount}.csv");
            File.WriteAllText(path, _csv.ToString());

            Debug.Log($"[Sora] diag: {sampleFrames} frames -> {path} " +
                      $"(target {Application.targetFrameRate} fps, vsync {QualitySettings.vSyncCount})");

            Application.Quit();
        }
    }
}

using UnityEngine;
using Sora.Sim;

namespace Sora.Gameplay
{
    /// <summary>
    /// Wires the pure <see cref="LapTracker"/> to the scene: reads the plane's arc-length
    /// position each frame and reports laps and checkpoints to the HUD.
    /// </summary>
    public class RaceProgress : MonoBehaviour
    {
        public SimRunner runner;
        public CorridorCourse course;
        public int totalLaps = 3;

        LapTracker _tracker;

        readonly System.Collections.Generic.List<float> _laps = new System.Collections.Generic.List<float>();
        float _lapStart;
        float _speedIntegral;
        float _speedTime;
        bool _completed;

        public int Lap => _tracker.lap;
        public int Checkpoint => _tracker.checkpoint;
        public int GateCount => course != null ? course.GateArcLengths.Length : 0;
        public int TotalLaps => totalLaps;
        public bool Finished => _tracker.Finished;
        public RaceResult LatestResult { get; private set; }

        /// <summary>Race clock, paused once the final lap is complete.</summary>
        public float RaceTime { get; private set; }
        public float BestLap { get; private set; } = float.MaxValue;
        public float LastLap { get; private set; }
        public float TopSpeed { get; private set; }
        public float AverageSpeed { get; private set; }
        public float DriftTime { get; private set; }
        public int PeakFlow { get; private set; }
        public System.Collections.Generic.IReadOnlyList<float> LapTimes => _laps;

        /// <summary>Fired with the new lap number when a lap is completed.</summary>
        public event System.Action<int> LapCompleted;

        /// <summary>Fired once when the final lap is crossed, with the finished run.</summary>
        public event System.Action<RaceResult> Completed;

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();
            if (course == null) course = FindFirstObjectByType<CorridorCourse>();
            ResetProgress();
        }

        public void ResetProgress()
        {
            // A grid slot sits behind the line, so progress has to start negative: otherwise
            // the lap is credited 25 m short of the line on every lap.
            float startOffset = 0f;

            if (runner != null && course != null && course.GateArcLengths.Length > 0)
            {
                float s = course.ArcLengthAt(runner.Current.position);
                startOffset = s > course.Perimeter * 0.5f ? s - course.Perimeter : s;
            }

            _tracker = new LapTracker(totalLaps, startOffset);
            _laps.Clear();
            RaceTime = 0f;
            _lapStart = 0f;
            BestLap = float.MaxValue;
            LastLap = 0f;
            TopSpeed = 0f;
            AverageSpeed = 0f;
            DriftTime = 0f;
            PeakFlow = 0;
            _speedIntegral = 0f;
            _speedTime = 0f;
            _completed = false;
            LatestResult = null;
        }

        void Update()
        {
            if (runner == null || course == null) return;
            if (course.GateArcLengths.Length == 0) return;

            float dt = Time.deltaTime;
            if (!_tracker.Finished && runner.Racing)
            {
                RaceTime += dt;
                _speedTime += dt;
                float speed = runner.Current.Speed;
                _speedIntegral += speed * dt;
                TopSpeed = Mathf.Max(TopSpeed, speed);
                AverageSpeed = _speedTime > 0f ? _speedIntegral / _speedTime : 0f;
                PeakFlow = Mathf.Max(PeakFlow, Mathf.RoundToInt(runner.Current.peakFlow));
                if (runner.Current.wasDrifting) DriftTime += dt;
            }

            float s = course.ArcLengthAt(runner.Current.position);

            if (_tracker.Advance(s, course.Perimeter, course.GateArcLengths, out bool lapDone) && lapDone)
            {
                LastLap = RaceTime - _lapStart;
                _lapStart = RaceTime;
                _laps.Add(LastLap);

                if (LastLap < BestLap) BestLap = LastLap;

                LapCompleted?.Invoke(_tracker.lap);
            }

            if (_tracker.Finished && !_completed)
            {
                _completed = true;
                LatestResult = BuildResult();
                RaceResultStore.Set(LatestResult);
                Completed?.Invoke(LatestResult);
            }
        }

        RaceResult BuildResult()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            return new RaceResult
            {
                SceneName = scene.name,
                TrackName = TrackNameFor(scene.name),
                Mode = "TIME TRIAL",
                TotalTime = RaceTime,
                BestLap = BestLap == float.MaxValue ? 0f : BestLap,
                Laps = _laps.ToArray(),
                TotalLaps = totalLaps,
                PeakFlow = PeakFlow,
                TopSpeed = TopSpeed,
                AverageSpeed = AverageSpeed,
                DriftTime = DriftTime
            };
        }

        static string TrackNameFor(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return "BRAZIL";
            if (scene.IndexOf("Brazil", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "BRAZIL";
            if (scene.IndexOf("Hairpin", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "HAIRPIN";
            if (scene.IndexOf("Flight", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return "FLIGHT TEST";
            return scene.ToUpperInvariant();
        }
    }
}

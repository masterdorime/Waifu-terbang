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

        public int Lap => _tracker.lap;
        public int Checkpoint => _tracker.checkpoint;
        public int GateCount => course != null ? course.GateArcLengths.Length : 0;
        public int TotalLaps => totalLaps;
        public bool Finished => _tracker.Finished;

        /// <summary>Race clock, paused once the final lap is complete.</summary>
        public float RaceTime { get; private set; }
        public float BestLap { get; private set; } = float.MaxValue;
        public float LastLap { get; private set; }
        public System.Collections.Generic.IReadOnlyList<float> LapTimes => _laps;

        /// <summary>Fired with the new lap number when a lap is completed.</summary>
        public event System.Action<int> LapCompleted;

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
        }

        void Update()
        {
            if (runner == null || course == null) return;
            if (course.GateArcLengths.Length == 0) return;

            if (!_tracker.Finished && (runner == null || runner.Racing))
                RaceTime += Time.deltaTime;

            float s = course.ArcLengthAt(runner.Current.position);

            if (_tracker.Advance(s, course.Perimeter, course.GateArcLengths, out bool lapDone) && lapDone)
            {
                LastLap = RaceTime - _lapStart;
                _lapStart = RaceTime;
                _laps.Add(LastLap);

                if (LastLap < BestLap) BestLap = LastLap;

                LapCompleted?.Invoke(_tracker.lap);
            }
        }
    }
}

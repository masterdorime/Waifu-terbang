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

        public int Lap => _tracker.lap;
        public int Checkpoint => _tracker.checkpoint;
        public int GateCount => course != null ? course.GateArcLengths.Length : 0;
        public int TotalLaps => totalLaps;
        public bool Finished => _tracker.Finished;

        /// <summary>Fired with the new lap number when a lap is completed.</summary>
        public event System.Action<int> LapCompleted;

        void Awake()
        {
            if (runner == null) runner = FindFirstObjectByType<SimRunner>();
            if (course == null) course = FindFirstObjectByType<CorridorCourse>();
            ResetProgress();
        }

        public void ResetProgress() => _tracker = new LapTracker(totalLaps);

        void Update()
        {
            if (runner == null || course == null) return;
            if (course.GateArcLengths.Length == 0) return;

            float s = course.ArcLengthAt(runner.Current.position);

            if (_tracker.Advance(s, course.Perimeter, course.GateArcLengths, out bool lapDone) && lapDone)
                LapCompleted?.Invoke(_tracker.lap);
        }
    }
}

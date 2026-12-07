using System;

namespace Sora.Gameplay
{
    /// <summary>
    /// One completed run. This is intentionally plain data so the gameplay and UI
    /// layers can share it without duplicating result formatting or fake stand-in rows.
    /// </summary>
    public sealed class RaceResult
    {
        public string SceneName = "Brazil";
        public string TrackName = "BRAZIL";
        public string Mode = "TIME TRIAL";
        public float TotalTime;
        public float BestLap;
        public float[] Laps = Array.Empty<float>();
        public int TotalLaps;
        public int PeakFlow;
        public float TopSpeed;
        public float AverageSpeed;
        public float DriftTime;
        public bool NewRecord;

        public static string FormatTime(float seconds)
        {
            if (seconds <= 0.0001f || float.IsNaN(seconds) || float.IsInfinity(seconds))
                return "--:--.---";

            int minutes = (int)(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return minutes.ToString("00") + ":" + rest.ToString("00.000");
        }

        public static string FormatSpeed(float metresPerSecond)
        {
            if (metresPerSecond <= 0.0001f) return "-- KM/H";
            return (metresPerSecond * 3.6f).ToString("0") + " KM/H";
        }
    }

    /// <summary>Hands the finished run across the Results scene load.</summary>
    public static class RaceResultStore
    {
        public static RaceResult Latest { get; private set; }

        public static void Set(RaceResult result) => Latest = result;
        public static void Clear() => Latest = null;
    }
}

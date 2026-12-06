using UnityEngine;

namespace Sora.Sim
{
    /// <summary>
    /// Lap and checkpoint progress along a closed course.
    /// <para>Pure arithmetic over arc-length so it can be unit-tested, and so the host can
    /// validate it identically to a client. No scene references, no rendering.</para>
    /// <para>Progress is measured as distance travelled, not as a position check, so flying
    /// backwards does not earn checkpoints and teleporting does not skip them.</para>
    /// </summary>
    public struct LapTracker
    {
        public int lap;              // completed laps
        public int checkpoint;       // next gate to reach, 0..gates.Length-1
        public float traveled;       // signed arc distance along the course
        public int totalLaps;

        float _previousS;
        bool _initialised;

        /// <param name="startOffset">Signed arc distance from the start line to where the
        /// aircraft begins. A grid slot behind the line passes a negative value, so the lap is
        /// credited when the aircraft crosses the line rather than where it was parked.</param>
        public LapTracker(int totalLaps, float startOffset = 0f)
        {
            this.totalLaps = totalLaps;
            lap = 0;
            checkpoint = 0;
            traveled = startOffset;
            _previousS = 0f;
            _initialised = false;
        }

        /// <summary>
        /// Feed the current arc-length position. Returns true if progress changed this call.
        /// </summary>
        /// <param name="s">Player's arc-length position along the course, 0..perimeter.</param>
        /// <param name="perimeter">Course length.</param>
        /// <param name="gateArc">Arc-length position of each gate, ascending, starting near 0.</param>
        /// <param name="lapCompleted">True on the call that completes a lap.</param>
        public bool Advance(float s, float perimeter, float[] gateArc, out bool lapCompleted)
        {
            lapCompleted = false;

            if (perimeter <= 0.001f || gateArc == null || gateArc.Length == 0)
                return false;

            if (!_initialised)
            {
                _previousS = s;
                _initialised = true;
                return false;
            }

            // Shortest signed delta across the wrap point.
            float delta = Mathf.Repeat(s - _previousS + perimeter * 0.5f, perimeter) - perimeter * 0.5f;
            _previousS = s;

            if (delta == 0f) return false;

            traveled += delta;

            // Threshold for the next gate, expressed as absolute distance travelled.
            float threshold = lap * perimeter + gateArc[checkpoint];

            // Only count forward passes.
            if (traveled < threshold) return false;

            int guard = 0;
            bool changed = false;

            while (traveled >= lap * perimeter + gateArc[checkpoint] && guard++ < gateArc.Length + 2)
            {
                changed = true;
                checkpoint++;

                if (checkpoint >= gateArc.Length)
                {
                    checkpoint = 0;
                    lap++;
                    lapCompleted = true;
                }
            }

            return changed;
        }

        public bool Finished => lap >= totalLaps;
    }
}

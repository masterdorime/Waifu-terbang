using System;
using UnityEngine;
using Sora.Sim;
using Sora.Gameplay;

namespace Sora.Audio
{
    /// <summary>
    /// Turns deterministic simulation state into audio edges. Nothing here writes
    /// to PlaneState or FlightSim; it only reads the state the runner exposes.
    /// </summary>
    public class SimAudioEvents : MonoBehaviour
    {
        public SimRunner runner;

        public event Action DriftStarted;
        public event Action<int> DriftReleased;
        public event Action<int> TierChanged;
        public event Action BoostStarted;
        public event Action BoostEnded;
        public event Action NitroStarted;
        public event Action NitroEnded;
        public event Action BarrelStarted;
        public event Action PivotStarted;
        public event Action PivotEnded;
        public event Action<int> FlowChanged;

        bool _wasDrifting, _wasBoosting, _wasNitro, _wasBarrel, _wasPivot;
        int _lastTier, _lastFlow;

        void Update()
        {
            if (runner == null) return;
            PlaneState s = runner.Current;

            bool drifting = s.wasDrifting;
            if (drifting && !_wasDrifting) DriftStarted?.Invoke();
            if (!drifting && _wasDrifting) DriftReleased?.Invoke(Mathf.Max(_lastTier, s.tier));
            if (drifting && s.tier != _lastTier) TierChanged?.Invoke(s.tier);
            if (drifting) _lastTier = s.tier;
            else if (!_wasDrifting) _lastTier = 0;
            _wasDrifting = drifting;

            bool boosting = s.IsBoosting;
            if (boosting && !_wasBoosting) BoostStarted?.Invoke();
            if (!boosting && _wasBoosting) BoostEnded?.Invoke();
            _wasBoosting = boosting;

            bool nitro = s.nitroTimer > 0f;
            if (nitro && !_wasNitro) NitroStarted?.Invoke();
            if (!nitro && _wasNitro) NitroEnded?.Invoke();
            _wasNitro = nitro;

            bool barrel = s.barrelTimer > 0f;
            if (barrel && !_wasBarrel) BarrelStarted?.Invoke();
            _wasBarrel = barrel;

            bool pivot = s.pivoting;
            if (pivot && !_wasPivot) PivotStarted?.Invoke();
            if (!pivot && _wasPivot) PivotEnded?.Invoke();
            _wasPivot = pivot;

            if (s.flow != _lastFlow)
            {
                FlowChanged?.Invoke(s.flow);
                _lastFlow = s.flow;
            }
        }
    }
}

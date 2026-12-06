using UnityEngine;
using Sora.Gameplay;

namespace Sora.Audio
{
    /// <summary>
    /// Single attachment point on the local aircraft. Wires simulation edges to
    /// the engine, drift and boost controllers. Created at runtime by bootstrap.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AircraftAudioRig : MonoBehaviour
    {
        public SimRunner runner;

        SimAudioEvents _events;
        AircraftAudioController _engine;
        DriftAudioController _drift;
        BoostAudioController _boost;

        public void Bind(SimRunner target)
        {
            runner = target;
            Ensure();
        }

        void Awake() => Ensure();

        void Ensure()
        {
            if (runner == null) runner = GetComponent<SimRunner>();

            if (_events == null)
            {
                _events = GetComponent<SimAudioEvents>();
                if (_events == null) _events = gameObject.AddComponent<SimAudioEvents>();
                _events.runner = runner;
            }

            if (_engine == null) _engine = gameObject.AddComponent<AircraftAudioController>();
            if (_drift == null) _drift = gameObject.AddComponent<DriftAudioController>();
            if (_boost == null) _boost = gameObject.AddComponent<BoostAudioController>();

            _events.DriftStarted -= _drift.OnDriftStarted;
            _events.DriftStarted += _drift.OnDriftStarted;
            _events.DriftReleased -= _drift.OnDriftReleased;
            _events.DriftReleased += _drift.OnDriftReleased;
            _events.TierChanged -= _drift.OnTierChanged;
            _events.TierChanged += _drift.OnTierChanged;

            _events.BoostStarted -= _boost.OnBoostStarted;
            _events.BoostStarted += _boost.OnBoostStarted;
            _events.BoostEnded -= _boost.OnBoostEnded;
            _events.BoostEnded += _boost.OnBoostEnded;
            _events.NitroStarted -= _boost.OnBoostStarted;
            _events.NitroStarted += _boost.OnBoostStarted;
            _events.NitroEnded -= _boost.OnBoostEnded;
            _events.NitroEnded += _boost.OnBoostEnded;
            _events.FlowChanged -= _boost.OnFlowChanged;
            _events.FlowChanged += _boost.OnFlowChanged;
        }

        void Update()
        {
            if (runner == null || AudioManager.Instance == null) return;
            var s = runner.Current;
            _engine.Tick(s, runner.throttle, runner.profile.topSpeedReference);
        }

        void OnDestroy()
        {
            if (_events == null) return;
            if (_drift != null)
            {
                _events.DriftStarted -= _drift.OnDriftStarted;
                _events.DriftReleased -= _drift.OnDriftReleased;
                _events.TierChanged -= _drift.OnTierChanged;
            }
            if (_boost != null)
            {
                _events.BoostStarted -= _boost.OnBoostStarted;
                _events.BoostEnded -= _boost.OnBoostEnded;
                _events.NitroStarted -= _boost.OnBoostStarted;
                _events.NitroEnded -= _boost.OnBoostEnded;
                _events.FlowChanged -= _boost.OnFlowChanged;
            }
        }
    }
}

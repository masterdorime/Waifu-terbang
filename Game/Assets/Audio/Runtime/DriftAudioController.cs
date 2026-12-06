using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// Drift initiate -> sustain -> charge tiers -> release. Charge is three
    /// loops that layer in, so the progression is gain/density, not a new file.
    /// </summary>
    public class DriftAudioController : MonoBehaviour
    {
        AudioHandle _sustain;
        readonly AudioHandle[] _charge = new AudioHandle[3];
        bool _drifting;

        static readonly string[] ChargeIds =
        {
            "drift_charge_low", "drift_charge_mid", "drift_charge_high"
        };

        public void OnDriftStarted()
        {
            if (AudioManager.Instance == null) return;
            _drifting = true;

            AudioManager.Instance.Play("drift_init");

            if (_sustain == null || !_sustain.active)
                _sustain = AudioManager.Instance.PlayLoop("drift_sustain", 0f);

            AudioManager.Instance.FadeTo(_sustain, 0.55f, 0.10f);
        }

        public void OnTierChanged(int tier)
        {
            if (!_drifting || AudioManager.Instance == null) return;

            for (int i = 0; i < 3; i++)
            {
                if (_charge[i] == null || !_charge[i].active)
                    _charge[i] = AudioManager.Instance.PlayLoop(ChargeIds[i], 0f);
            }

            for (int i = 0; i < 3; i++)
            {
                bool on = i < tier;
                float vol = on ? 0.22f + i * 0.10f : 0f;
                AudioManager.Instance.FadeTo(_charge[i], vol, 0.12f);
            }

            if (tier >= 3)
                AudioManager.Instance.Play("drift_max_confirm");
        }

        public void OnDriftReleased(int tier)
        {
            _drifting = false;
            if (AudioManager.Instance == null) return;

            AudioManager.Instance.Play("drift_release");
            AudioManager.Instance.FadeTo(_sustain, 0f, 0.12f, true);

            for (int i = 0; i < 3; i++)
                AudioManager.Instance.FadeTo(_charge[i], 0f, 0.12f, true);
        }
    }
}

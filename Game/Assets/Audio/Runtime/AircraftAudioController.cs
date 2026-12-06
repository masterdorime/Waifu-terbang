using UnityEngine;
using Sora.Sim;

namespace Sora.Audio
{
    /// <summary>
    /// Layered engine. Three steady-state loops crossfade by a virtual RPM
    /// derived from throttle and speed, because the sim has no RPM value.
    /// </summary>
    public class AircraftAudioController : MonoBehaviour
    {
        AudioHandle _low, _mid, _max;
        float _rpm;

        public float Rpm => _rpm;

        public void Tick(in PlaneState s, float throttle, float topSpeed)
        {
            if (AudioManager.Instance == null) return;

            if (_low == null || !_low.active)
            {
                _low = AudioManager.Instance.PlayLoop("engine_low", 0f);
                _mid = AudioManager.Instance.PlayLoop("engine_mid", 0f);
                _max = AudioManager.Instance.PlayLoop("engine_max", 0f);
                if (_low == null) return;
            }

            float speed01 = Mathf.Clamp01(s.Speed / Mathf.Max(topSpeed, 1f));
            float target = Mathf.Clamp01(throttle * 0.55f + speed01 * 0.45f);
            if (s.nitroTimer > 0f) target = Mathf.Max(target, 0.98f);
            else if (s.IsBoosting) target = Mathf.Max(target, 0.85f);

            _rpm = Mathf.Lerp(_rpm, target, 1f - Mathf.Exp(-4f * Time.deltaTime));

            float low = Mathf.Clamp01(1f - _rpm / 0.5f);
            float high = Mathf.Clamp01((_rpm - 0.5f) / 0.45f);
            float mid = Mathf.Clamp01(1f - low - high);

            float push = (s.IsBoosting ? 0.10f : 0f) + (s.nitroTimer > 0f ? 0.16f : 0f);

            Set(_low, low * (0.85f + push), 0.97f + _rpm * 0.04f);
            Set(_mid, mid * (0.88f + push), 1.00f + _rpm * 0.04f);
            Set(_max, high * (0.95f + push), 1.01f + _rpm * 0.05f);
        }

        static void Set(AudioHandle h, float volume, float pitch)
        {
            if (h == null) return;
            h.SetVolume(volume);
            h.SetPitch(pitch);
        }
    }
}

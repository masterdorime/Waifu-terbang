using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// Boost ignition, loop and expiry, plus Flow tier stingers. Chained boosts
    /// reuse the ignition at a small pitch lift instead of a separate file.
    /// </summary>
    public class BoostAudioController : MonoBehaviour
    {
        AudioHandle _loop;
        float _lastEnd = -999f;
        int _lastFlow;

        public void OnBoostStarted()
        {
            if (AudioManager.Instance == null) return;

            bool chained = Time.time - _lastEnd < 1.6f;
            AudioManager.Instance.Play("boost_ignite", null, 1f, chained ? 1.05f : 1f);

            if (_loop == null || !_loop.active)
                _loop = AudioManager.Instance.PlayLoop("boost_loop", 0f);

            AudioManager.Instance.FadeTo(_loop, chained ? 0.42f : 0.55f, 0.10f);
        }

        public void OnBoostEnded()
        {
            _lastEnd = Time.time;
            if (AudioManager.Instance == null) return;

            AudioManager.Instance.FadeTo(_loop, 0f, 0.18f, true);
            AudioManager.Instance.Play("boost_end");
        }

        public void OnFlowChanged(int flow)
        {
            if (flow > _lastFlow && flow >= 1 && AudioManager.Instance != null)
            {
                int tier = Mathf.Clamp(flow, 1, 5);
                AudioManager.Instance.Play("flow_" + tier, null, 0.9f);
            }
            _lastFlow = flow;
        }
    }
}

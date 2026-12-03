using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// The menu is static, so the realtime reflection probe is rendered once instead of
    /// every frame. Keeps the wet-floor reflection without the six-face per-frame cost.
    /// </summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public class MenuProbeRefresh : MonoBehaviour
    {
        void OnEnable()
        {
            var probe = GetComponent<ReflectionProbe>();
            if (probe != null) probe.RenderProbe();
        }
    }
}

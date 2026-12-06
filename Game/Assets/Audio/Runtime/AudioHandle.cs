using UnityEngine;

namespace Sora.Audio
{
    /// <summary>A live voice. Keep the handle if you need to fade or stop it.</summary>
    public class AudioHandle
    {
        public string id;
        public AudioSource source;
        public bool active;

        public bool IsPlaying => active && source != null && source.isPlaying;

        public void SetVolume(float v)
        {
            if (source != null) source.volume = Mathf.Clamp01(v);
        }

        public void SetPitch(float p)
        {
            if (source != null) source.pitch = Mathf.Clamp(p, 0.1f, 3f);
        }
    }

    /// <summary>Tag on each pooled source so the manager can count voices per event.</summary>
    public class AudioVoice : MonoBehaviour
    {
        public string id;
        public float startedAt;
        public bool protectedVoice;   // loops must not be stolen by one-shots
        public AudioBus bus;
    }
}

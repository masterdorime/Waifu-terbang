using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Sora.Audio
{
    /// <summary>
    /// Owns the voice pool, resolves event ids through the library, routes each
    /// voice to its mixer bus, and applies persisted volume settings.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] AudioEventLibrary library;
        [SerializeField] AudioMixer mixer;
        [SerializeField] int poolSize = 40;

        readonly List<AudioSource> _sources = new List<AudioSource>();
        readonly Dictionary<AudioBus, AudioMixerGroup> _groups = new Dictionary<AudioBus, AudioMixerGroup>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        readonly Dictionary<AudioBus, float> _fallbackGain = new Dictionary<AudioBus, float>();
        readonly HashSet<AudioBus> _warnedBuses = new HashSet<AudioBus>();

        public AudioEventLibrary Library => library;
        public AudioMixer Mixer => mixer;
        public bool HasMixer => mixer != null;

        public AudioMixerGroup GroupFor(AudioBus bus)
            => _groups.TryGetValue(bus, out var group) ? group : null;

        public void Initialize()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (library == null) library = Resources.Load<AudioEventLibrary>("AudioEventLibrary");
            if (mixer == null) mixer = Resources.Load<AudioMixer>("SoraAudioMixer");

            BuildGroups();
            BuildPool();
            AudioSettingsStore.Load();
            AudioSettingsStore.Apply(this);
        }

        void Awake()
        {
            if (Instance == null) Initialize();
        }

        void BuildGroups()
        {
            _groups.Clear();
            if (mixer == null) return;
            for (int i = 0; i < 8; i++)
            {
                var bus = (AudioBus)i;
                var found = mixer.FindMatchingGroups(bus.ToString());
                if (found != null && found.Length > 0) _groups[bus] = found[0];
            }
        }

        void BuildPool()
        {
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.dopplerLevel = 0f;
                var voice = go.AddComponent<AudioVoice>();
                voice.id = string.Empty;
                _sources.Add(src);
            }
        }

        public void SetBusVolume(AudioBus bus, float linear)
        {
            linear = Mathf.Clamp01(linear);
            float old = _fallbackGain.TryGetValue(bus, out var g) ? g : 1f;

            bool mixerOk = false;
            if (mixer != null)
                mixerOk = mixer.SetFloat(bus + "Volume", AudioSettingsStore.LinearToDb(linear));

            _fallbackGain[bus] = mixerOk ? 1f : linear;

            if (!mixerOk && _warnedBuses.Add(bus))
                Debug.LogWarning("[SoraAudio] Mixer parameter " + bus + "Volume not writable; using source-gain fallback.");

            if (!mixerOk && Mathf.Abs(old - linear) > 0.0001f)
            {
                float ratio = linear / Mathf.Max(old, 0.0001f);
                for (int i = 0; i < _sources.Count; i++)
                {
                    var src = _sources[i];
                    if (!src.isPlaying) continue;
                    var v = src.GetComponent<AudioVoice>();
                    if (v != null && v.bus == bus)
                        src.volume = Mathf.Clamp01(src.volume * ratio);
                }
            }
        }

        float BusGain(AudioBus bus)
            => _fallbackGain.TryGetValue(bus, out var g) ? g : 1f;

        public AudioHandle Play(string id, Vector3? position = null,
                                float volumeScale = 1f, float pitchScale = 1f)
        {
            if (library == null)
            {
                Debug.LogWarning("[SoraAudio] No AudioEventLibrary loaded.");
                return null;
            }

            var e = library.Find(id);
            if (e == null || e.clip == null)
            {
                Debug.LogWarning("[SoraAudio] Missing event: " + id);
                return null;
            }

            float now = Time.unscaledTime;
            if (e.cooldown > 0f && _lastPlayed.TryGetValue(id, out var last) && now - last < e.cooldown)
                return null;

            if (CountVoices(id) >= e.maxVoices) return null;

            var src = GetSource(e.loop);
            if (src == null) return null;

            _lastPlayed[id] = now;

            var voice = src.GetComponent<AudioVoice>();
            voice.id = id;
            voice.startedAt = now;
            voice.protectedVoice = e.loop;
            voice.bus = e.bus;

            src.clip = e.clip;
            src.loop = e.loop;
            src.spatialBlend = e.spatial ? 1f : 0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 8f;
            src.maxDistance = 220f;
            src.dopplerLevel = e.spatial ? 0.6f : 0f;
            src.volume = Mathf.Clamp01(e.volume * volumeScale * BusGain(e.bus));
            src.pitch = Random.Range(e.pitchRange.x, e.pitchRange.y) * pitchScale;

            if (_groups.TryGetValue(e.bus, out var group)) src.outputAudioMixerGroup = group;

            if (position.HasValue) src.transform.position = position.Value;

            src.Play();

            return new AudioHandle { id = id, source = src, active = true };
        }

        public AudioHandle PlayLoop(string id, float volumeScale = 1f)
            => Play(id, null, volumeScale);

        int CountVoices(string id)
        {
            int n = 0;
            for (int i = 0; i < _sources.Count; i++)
            {
                var src = _sources[i];
                if (!src.isPlaying) continue;
                var v = src.GetComponent<AudioVoice>();
                if (v != null && v.id == id) n++;
            }
            return n;
        }

        AudioSource GetSource(bool wantsLoop)
        {
            AudioSource oldest = null;
            float oldestTime = float.MaxValue;

            for (int i = 0; i < _sources.Count; i++)
            {
                var src = _sources[i];
                if (!src.isPlaying) return src;
                var v = src.GetComponent<AudioVoice>();
                if (v != null && v.protectedVoice) continue;
                if (v != null && v.startedAt < oldestTime)
                {
                    oldestTime = v.startedAt;
                    oldest = src;
                }
            }

            return wantsLoop ? null : oldest;
        }

        public void FadeTo(AudioHandle handle, float target, float seconds, bool stopAfter = false)
        {
            if (handle == null || handle.source == null) return;
            StartCoroutine(FadeRoutine(handle, target, seconds, stopAfter));
        }

        IEnumerator FadeRoutine(AudioHandle handle, float target, float seconds, bool stopAfter)
        {
            var src = handle.source;
            float from = src.volume;
            float t = 0f;
            seconds = Mathf.Max(0.01f, seconds);

            while (t < seconds && src != null)
            {
                t += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(from, target, t / seconds);
                yield return null;
            }

            if (src == null) yield break;
            src.volume = target;

            if (stopAfter)
            {
                src.Stop();
                handle.active = false;
            }
        }
    }
}

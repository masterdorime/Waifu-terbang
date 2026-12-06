using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace Sora.Audio
{
    /// <summary>
    /// State-based music with crossfades. Player-supplied tracks take priority;
    /// the optional MusicLibrary is the licensed fallback. If neither exists the
    /// game simply runs without music.
    /// </summary>
    public class MusicController : MonoBehaviour
    {
        public static MusicController Instance { get; private set; }

        AudioSource _a, _b;
        Coroutine _switch;
        MusicState _state = MusicState.None;
        MusicLibrary _library;
        readonly Dictionary<MusicState, AudioClip> _cache = new Dictionary<MusicState, AudioClip>();
        int _generation;

        void Awake()
        {
            Instance = this;
            _library = Resources.Load<MusicLibrary>("MusicLibrary");
            CreateSources();
            CustomMusicService.Load();
            CustomMusicService.Changed += OnCustomMusicChanged;
        }

        void OnDestroy()
        {
            CustomMusicService.Changed -= OnCustomMusicChanged;
            if (Instance == this) Instance = null;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start() => PlayForScene(SceneManager.GetActiveScene().name);

        void CreateSources()
        {
            _a = gameObject.AddComponent<AudioSource>();
            _b = gameObject.AddComponent<AudioSource>();

            foreach (var src in new[] { _a, _b })
            {
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.volume = 0f;
                if (AudioManager.Instance != null)
                    src.outputAudioMixerGroup = AudioManager.Instance.GroupFor(AudioBus.Music);
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayForScene(scene.name);

        void OnCustomMusicChanged()
        {
            _cache.Clear();
            var current = _state;
            _state = MusicState.None;
            if (current != MusicState.None) PlayState(current, 0.8f);
        }

        public void PlayForScene(string scene) => PlayState(StateFor(scene));

        public void Stop(float fade = 0.6f)
        {
            _state = MusicState.None;
            _generation++;
            if (_switch != null) StopCoroutine(_switch);
            _switch = StartCoroutine(FadeOutAll(Mathf.Max(0.05f, fade)));
        }

        IEnumerator FadeOutAll(float fade)
        {
            float a = _a != null ? _a.volume : 0f;
            float b = _b != null ? _b.volume : 0f;
            float t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fade);
                if (_a != null) _a.volume = Mathf.Lerp(a, 0f, k);
                if (_b != null) _b.volume = Mathf.Lerp(b, 0f, k);
                yield return null;
            }
            if (_a != null) { _a.Stop(); _a.clip = null; _a.volume = 0f; }
            if (_b != null) { _b.Stop(); _b.clip = null; _b.volume = 0f; }
        }

        public void PlayState(MusicState state, float fade = 1.5f)
        {
            if (state == MusicState.None) return;
            if (state == _state && (_a.isPlaying || _b.isPlaying)) return;

            _state = state;
            _generation++;

            if (_switch != null) StopCoroutine(_switch);
            _switch = StartCoroutine(Switch(state, Mathf.Max(0.05f, fade)));
        }

        IEnumerator Switch(MusicState state, float fade)
        {
            int generation = _generation;
            AudioClip clip = null;
            float gain = 0.8f;

            string custom = CustomMusicService.PathFor(state);
            if (!string.IsNullOrEmpty(custom))
            {
                if (!_cache.TryGetValue(state, out clip) || clip == null)
                {
                    yield return LoadClip(custom, c => clip = c);
                    if (generation != _generation) yield break;
                    if (clip != null) _cache[state] = clip;
                }
            }
            else if (_library != null)
            {
                var track = _library.Pick(state);
                if (track != null)
                {
                    clip = track.clip;
                    gain = track.gain;
                }
            }

            AudioSource from = _a.volume >= _b.volume ? _a : _b;
            AudioSource to = from == _a ? _b : _a;

            if (clip == null)
            {
                yield return Fade(from, 0f, fade);
                from.Stop();
                from.clip = null;
                yield break;
            }

            if (from.clip == clip && from.isPlaying) yield break;

            to.clip = clip;
            to.loop = true;
            to.volume = 0f;
            to.Play();

            float startFrom = from.isPlaying ? from.volume : 0f;
            float t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fade);
                to.volume = Mathf.Lerp(0f, gain, k);
                if (from.isPlaying) from.volume = Mathf.Lerp(startFrom, 0f, k);
                yield return null;
            }

            to.volume = gain;
            if (from.isPlaying)
            {
                from.Stop();
                from.clip = null;
                from.volume = 0f;
            }
        }

        IEnumerator Fade(AudioSource src, float target, float seconds)
        {
            float start = src.volume;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(start, target, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            src.volume = target;
        }

        IEnumerator LoadClip(string path, Action<AudioClip> done)
        {
            var type = CustomMusicService.AudioTypeFor(path);
            if (type == AudioType.UNKNOWN)
            {
                done(null);
                yield break;
            }

            string uri = new Uri(path).AbsoluteUri;
            using (var request = UnityWebRequestMultimedia.GetAudioClip(uri, type))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                    done(DownloadHandlerAudioClip.GetContent(request));
                else
                {
                    Debug.LogWarning("[SoraMusic] Could not load " + path + ": " + request.error);
                    done(null);
                }
            }
        }

        public static MusicState StateFor(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return MusicState.Menu;
            if (Contains(scene, "Results")) return MusicState.Results;
            if (Contains(scene, "Garage")) return MusicState.Garage;
            if (Contains(scene, "Lobby") || Contains(scene, "Versus")) return MusicState.Lobby;
            if (Contains(scene, "MainMenu") || Contains(scene, "Menu") || Contains(scene, "Character"))
                return MusicState.Menu;
            if (Contains(scene, "Brazil") || Contains(scene, "Circuit") ||
                Contains(scene, "Flight") || Contains(scene, "Hairpin") ||
                Contains(scene, "Race"))
                return MusicState.Race;
            return MusicState.Menu;
        }

        static bool Contains(string text, string value)
            => text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

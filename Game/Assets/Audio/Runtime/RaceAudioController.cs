using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sora.Gameplay;

namespace Sora.Audio
{
    /// <summary>
    /// Race cues. Checkpoint / lap / finish currently reuse approved UI and
    /// countdown sounds as clearly labelled placeholders; the dedicated race
    /// cues were cut in review and have not been replaced yet.
    /// </summary>
    public class RaceAudioController : MonoBehaviour
    {
        public bool autoCountdownOnScene = true;

        RaceProgress _race;
        int _lastCheckpoint = -1;
        bool _finished;
        Coroutine _countdown;

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start()
        {
            Rebind();
            if (autoCountdownOnScene && IsRaceScene(SceneManager.GetActiveScene().name))
                _countdown = StartCoroutine(CountdownAfter(1.0f));
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _race = null;
            _finished = false;
            _lastCheckpoint = -1;
            Rebind();

            if (autoCountdownOnScene && IsRaceScene(scene.name))
                _countdown = StartCoroutine(CountdownAfter(1.0f));
        }

        void Rebind()
        {
            if (_race != null) return;
            _race = FindFirstObjectByType<RaceProgress>();
            if (_race != null)
            {
                _lastCheckpoint = _race.Checkpoint;
                _finished = _race.Finished;
            }
        }

        void Update()
        {
            if (_race == null) return;

            if (_race.Checkpoint != _lastCheckpoint && !_race.Finished)
            {
                _lastCheckpoint = _race.Checkpoint;
                Checkpoint();
            }

            if (_race.Finished && !_finished)
            {
                _finished = true;
                Finish();
            }
        }

        public void BeginCountdown()
        {
            if (_countdown != null) StopCoroutine(_countdown);
            _countdown = StartCoroutine(Countdown());
        }

        IEnumerator CountdownAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            yield return Countdown();
        }

        IEnumerator Countdown()
        {
            Sfx.Play("count_3");
            yield return new WaitForSecondsRealtime(1f);
            Sfx.Play("count_2");
            yield return new WaitForSecondsRealtime(1f);
            Sfx.Play("count_1");
            yield return new WaitForSecondsRealtime(1f);
            Sfx.Play("count_go");
        }

        public void Checkpoint() => Sfx.Play("ui_confirm", null, 0.55f);
        public void Lap() => Sfx.Play("ui_notify", null, 0.7f);
        public void Finish()
        {
            Sfx.Play("count_go", null, 0.9f);
            Sfx.Play("boost_end", null, 0.5f);
        }

        static bool IsRaceScene(string name)
        {
            return name.IndexOf("Brazil", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Circuit", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Flight", System.StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Hairpin", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>Null-safe shortcut used by the lightweight controllers.</summary>
    public static class Sfx
    {
        public static void Play(string id, Vector3? position = null, float volumeScale = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(id, position, volumeScale);
        }

        public static AudioHandle Loop(string id, float volume = 0f)
            => AudioManager.Instance != null ? AudioManager.Instance.PlayLoop(id, volume) : null;
    }
}

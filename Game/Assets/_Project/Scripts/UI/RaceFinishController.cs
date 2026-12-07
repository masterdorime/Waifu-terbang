using System.Collections;
using Sora.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Presents a short FINISH moment, then loads the populated Results screen.
    /// It waits for RaceProgress to complete so the result payload is real.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public class RaceFinishController : MonoBehaviour
    {
        static RaceFinishController Instance;

        RaceProgress _race;
        bool _triggered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureInstance()
        {
            if (Instance != null) return;

            var go = new GameObject("RaceFinish");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<RaceFinishController>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                _race = null;
                _triggered = false;
                Time.timeScale = 1f;
            }

            if (GameplayPauseController.Instance != null)
                GameplayPauseController.Instance.SetPauseAllowed(true);
        }

        void Update()
        {
            if (_triggered) return;

            if (_race == null)
                _race = Object.FindFirstObjectByType<RaceProgress>();

            if (_race == null || !_race.Finished || _race.LatestResult == null)
                return;

            _triggered = true;
            StartCoroutine(FinishRoutine(_race.LatestResult));
        }

        IEnumerator FinishRoutine(RaceResult result)
        {
            if (GameplayPauseController.Instance != null)
                GameplayPauseController.Instance.SetPauseAllowed(false);

            var hud = Object.FindFirstObjectByType<DebugHud>();
            if (hud != null) hud.enabled = false;

            Time.timeScale = 0f;

            var overlay = BuildOverlay(result);
            var group = overlay.GetComponent<CanvasGroup>();
            if (group != null)
            {
                float t = 0f;
                while (t < 0.2f)
                {
                    t += Time.unscaledDeltaTime;
                    group.alpha = Mathf.Clamp01(t / 0.2f);
                    yield return null;
                }
                group.alpha = 1f;
            }

            yield return new WaitForSecondsRealtime(1.2f);

            if (group != null)
            {
                float t = 0f;
                while (t < 0.2f)
                {
                    t += Time.unscaledDeltaTime;
                    group.alpha = 1f - Mathf.Clamp01(t / 0.2f);
                    yield return null;
                }
            }

            Destroy(overlay);
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuNav.Results);
        }

        GameObject BuildOverlay(RaceResult result)
        {
            var go = new GameObject("FinishOverlay", typeof(Canvas), typeof(CanvasScaler),
                typeof(CanvasGroup));
            go.transform.SetParent(transform, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            var root = go.transform;
            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.52f),
                0f, 0f, 0f, 0f);

            UiFactory.AddImage(root, "TopRule", MenuTheme.Alpha(MenuTheme.S2, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 122f), new Vector2(760f, 2f));

            UiFactory.AddText(root, "Finish", "FINISH", MenuFonts.DisplayCondensed, 154f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 54f), new Vector2(1100f, 190f), -2f);

            UiFactory.AddText(root, "Mode",
                result.Mode + "  //  " + result.TrackName,
                MenuFonts.LabelCondensed, 12f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -22f), new Vector2(900f, 20f), 7f);

            UiFactory.AddText(root, "Time", RaceResult.FormatTime(result.TotalTime),
                MenuFonts.DisplayCondensed, 58f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -84f), new Vector2(900f, 72f), -1f);

            UiFactory.AddText(root, "Results", "RESULTS", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -176f), new Vector2(300f, 18f), 8f);

            UiFactory.AddImage(root, "BottomRule", MenuTheme.Alpha(MenuTheme.A6, 0.22f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -214f), new Vector2(760f, 1f));

            return go;
        }
    }
}

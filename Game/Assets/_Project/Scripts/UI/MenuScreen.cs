using System.Collections;
using Sora.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Shared menu shell: focus, keyboard/gamepad input, fade transitions and toast.
    /// Screens only build their contents and answer OnBack.
    /// </summary>
    public abstract class MenuScreen : MonoBehaviour
    {
        public MenuBackdrop backdrop;

        protected readonly MenuFocusGroup Focus = new MenuFocusGroup();
        protected readonly MenuInput Input = new MenuInput();

        Image _fade;
        TMP_Text _toast;
        float _toastTimer;
        bool _navigating;

        protected Canvas MenuCanvas { get; private set; }
        protected RectTransform Root { get; private set; }

        protected virtual void Awake()
        {
            MenuCanvas = GetComponent<Canvas>();
            Root = transform as RectTransform;

            Build();

            // Keep the runtime UI on the built-in UI layer. The reflection probe excludes
            // it, so a capture or a realtime reflection can never bake UI colour into 3D.
            foreach (var child in GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = 5;

            // Fade sits above content, toast above fade. Both are raycast-transparent.
            var fadeRect = UiFactory.Stretch(transform, "Fade", 0f, 0f, 0f, 0f);
            _fade = fadeRect.gameObject.AddComponent<Image>();
            _fade.color = MenuTheme.Alpha(MenuTheme.A1, 1f);
            _fade.raycastTarget = false;
            fadeRect.SetAsLastSibling();

            _toast = UiFactory.AddText(transform, "Toast", string.Empty,
                MenuFonts.BodySemi, MenuTheme.TypeSmall, MenuTheme.Alpha(MenuTheme.A6, 0f),
                TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 118f), new Vector2(900f, 28f), 3f);
            _toast.rectTransform.SetAsLastSibling();
        }

        protected abstract void Build();

        /// <summary>Used by the headless editor smoke pass; not called at runtime.</summary>
        public void BuildForTest()
        {
            Build();
            OnScreenReady();
            Focus.ApplyImmediate();
        }

        protected virtual void OnScreenReady() { }

        protected virtual void Start()
        {
            OnScreenReady();
            UIAudioController.Menu();
            StartCoroutine(FadeIn());
        }

        protected virtual void Update()
        {
            if (_navigating) return;

            MenuCommand command = Input.Poll();
            switch (command)
            {
                case MenuCommand.Up:
                    Focus.Move(-1);
                    UIAudioController.Nav();
                    break;
                case MenuCommand.Down:
                    Focus.Move(1);
                    UIAudioController.Nav();
                    break;
                case MenuCommand.Left:
                    OnHorizontal(-1);
                    UIAudioController.Nav();
                    break;
                case MenuCommand.Right:
                    OnHorizontal(1);
                    UIAudioController.Nav();
                    break;
                case MenuCommand.Confirm:
                    UIAudioController.Confirm();
                    Focus.Activate();
                    break;
                case MenuCommand.Back:
                    UIAudioController.Back();
                    OnBack();
                    break;
            }

            if (Input.MouseMoved &&
                Focus.FocusAt(Input.MousePosition, out bool focusChanged) &&
                focusChanged)
                UIAudioController.Hover();

            if (Input.MousePressed && Focus.FocusAt(Input.MousePosition))
            {
                UIAudioController.Confirm();
                Focus.Activate();
            }

            if (_toastTimer <= 0f) return;

            _toastTimer -= Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(_toastTimer / 0.25f);
            _toast.color = MenuTheme.Alpha(MenuTheme.A6, alpha);
        }

        protected virtual void OnHorizontal(int direction) { }

        protected virtual void OnBack()
        {
            Navigate(MenuNav.MainMenu);
        }

        protected static void QuitGame()
        {
            UIAudioController.Leave();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        protected void ShowToast(string message)
        {
            _toast.text = message;
            _toast.color = MenuTheme.Alpha(MenuTheme.A6, 1f);
            _toastTimer = 1.6f;
            UIAudioController.Notify();
        }

        protected void Navigate(string sceneName)
        {
            if (_navigating) return;

            if (!MenuNav.CanLoad(sceneName))
            {
                UIAudioController.Deny();
                ShowToast("NOT YET WIRED  //  " + sceneName.ToUpperInvariant());
                return;
            }

            UIAudioController.Leave();
            StartCoroutine(LoadRoutine(sceneName));
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            _navigating = true;
            float t = 0f;
            while (t < MenuTheme.TransitionSeconds)
            {
                t += Time.unscaledDeltaTime;
                _fade.color = MenuTheme.Alpha(MenuTheme.A1, Mathf.Clamp01(t / MenuTheme.TransitionSeconds));
                yield return null;
            }
            SceneManager.LoadScene(sceneName);
        }

        IEnumerator FadeIn()
        {
            float t = MenuTheme.TransitionSeconds;
            while (t > 0f)
            {
                t -= Time.unscaledDeltaTime;
                _fade.color = MenuTheme.Alpha(MenuTheme.A1, Mathf.Clamp01(t / MenuTheme.TransitionSeconds));
                yield return null;
            }
            _fade.color = MenuTheme.Alpha(MenuTheme.A1, 0f);
        }
    }
}

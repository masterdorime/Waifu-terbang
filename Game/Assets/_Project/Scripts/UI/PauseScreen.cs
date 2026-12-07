using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Pause menu: huge PAUSED statement, a vertical action list over the hangar plate.
    /// The screen stops gameplay time while it is open; loading it additively over
    /// FlightTest is the gameplay-owner integration step still to do.
    /// </summary>
    public class PauseScreen : MenuScreen
    {
        protected override void Build()
        {
            var root = transform;

            var backdrop = Resources.Load<Texture2D>("GameModeMultiplayer");
            if (backdrop == null) backdrop = Resources.Load<Texture2D>("GameModeBackground");
            if (backdrop != null)
                Raw(root, "Background", backdrop, Color.white, 0f, 0f, 1920f, 1080f,
                    new Rect(0f, 0f, 1f, 1f));
            else
                UiFactory.Panel(root, "Background", MenuTheme.Alpha(MenuTheme.A1, 1f), 0f, 0f, 0f, 0f);

            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.28f), 0f, 0f, 0f, 0f);
            UiFactory.HorizontalFade(root, "LeftScrim", MenuTheme.A1, 0.95f, 0.12f,
                0f, 0f, 1020f, 0f);
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.74f), 0f, 0f, 0f, 1000f);

            BuildHeader(root);
            BuildPaused(root);
            BuildActions(root);
            BuildFooter(root);
            BuildFrame(root);
        }

        protected override void OnScreenReady()
        {
            if (Application.isPlaying) Time.timeScale = 0f;
        }

        protected override void OnBack()
        {
            if (GameplayPauseController.Instance != null)
            {
                GameplayPauseController.Instance.Resume();
                return;
            }

            ResumeTime();
            Navigate(MenuNav.MainMenu);
        }

        void OnDisable()
        {
            if (Application.isPlaying) Time.timeScale = 1f;
        }

        static void ResumeTime()
        {
            Time.timeScale = 1f;
        }

        void BuildHeader(Transform root)
        {
            Img(root, "Slash", MenuTheme.Alpha(MenuTheme.R1, 1f), 64f, 986f, 6f, 42f);
            Txt(root, "Kicker", "PAUSE MENU", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                84f, 996f, 420f, 18f, 8f);
            Txt(root, "System", "SYSTEM // PAUSED", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1500f, 996f, 356f, 16f, 6f);
            Rule(root, "HeaderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 64f, 960f, 1792f, 1f);
        }

        void BuildPaused(Transform root)
        {
            Txt(root, "PausedShadow", "PAUSED", MenuFonts.DisplayCondensed, 152f,
                MenuTheme.Alpha(MenuTheme.R1, 0.55f), TextAlignmentOptions.Left,
                70f, 734f, 760f, 170f, -3f);
            Txt(root, "Paused", "PAUSED", MenuFonts.DisplayCondensed, 152f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 742f, 760f, 170f, -3f);
            string track = GameplayPauseController.Instance != null
                ? GameplayPauseController.Instance.TrackLabel
                : "RACE";
            Txt(root, "PausedTag", "RACE SUSPENDED  //  " + track,
                MenuFonts.LabelCondensed, 11f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left, 68f, 704f, 520f, 18f, 7f);
        }

        void BuildActions(Transform root)
        {
            var items = new[]
            {
                ("01", "RESUME", "Resume"),
                ("02", "RESTART", "Restart"),
                ("03", "CONTROLS", "Controls"),
                ("04", "SETTINGS", "Settings"),
                ("05", "RETURN TO LOBBY", "Lobby"),
                ("06", "MAIN MENU", "Main")
            };

            for (int i = 0; i < items.Length; i++)
            {
                var (index, label, action) = items[i];
                float y = 600f - i * 48f;
                bool hero = i == 0;
                float height = hero ? 56f : 40f;
                float size = hero ? 42f : 24f;
                AddAction(root, "Action" + i, index, label, size,
                    new Vector2(64f, y), new Vector2(420f, height), ActionFor(action));
            }
        }

        System.Action ActionFor(string action)
        {
            switch (action)
            {
                case "Resume":
                    return Resume;
                case "Restart":
                    return Restart;
                case "Main":
                    return QuitToMenu;
                case "Controls":
                    return () => ShowToast("CONTROLS  //  NOT YET WIRED");
                case "Settings":
                    return () => ShowToast("SETTINGS  //  NOT YET WIRED");
                default:
                    return () => ShowToast("RETURN TO LOBBY  //  NOT YET WIRED");
            }
        }

        static void Resume()
        {
            if (GameplayPauseController.Instance != null)
            {
                GameplayPauseController.Instance.Resume();
                return;
            }

            ResumeTime();
            SceneManager.LoadScene(MenuNav.MainMenu);
        }

        static void Restart()
        {
            if (GameplayPauseController.Instance != null)
            {
                GameplayPauseController.Instance.Restart();
                return;
            }

            ResumeTime();
            SceneManager.LoadScene(MenuNav.Race);
        }

        static void QuitToMenu()
        {
            if (GameplayPauseController.Instance != null)
            {
                GameplayPauseController.Instance.QuitToMainMenu();
                return;
            }

            ResumeTime();
            SceneManager.LoadScene(MenuNav.MainMenu);
        }

        void AddAction(Transform root, string name, string index, string label, float size,
            Vector2 position, Vector2 rectSize, System.Action action)
        {
            var rt = UiFactory.AddRect(root, name, Vector2.zero, Vector2.zero, Vector2.zero,
                position, rectSize);

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            Txt(rt, "Index", index, MenuFonts.Mono, 11f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left, 14f, rectSize.y * 0.5f - 8f, 32f, 16f, 0f);
            var text = Txt(rt, "Label", label, MenuFonts.DisplayCondensedSemi, size,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                52f, rectSize.y * 0.5f - size * 0.62f, rectSize.x - 70f, size * 1.25f, 1f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f), 0f, 0f, 4f, rectSize.y);
            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                52f, 0f, rectSize.x - 52f, 1f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, null, null, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.S2, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), action);
            Focus.Add(button);
        }

        void BuildFooter(Transform root)
        {
            Rule(root, "FooterRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f), 0f, 1000f, 1920f, 1f);
            Keycap(root, "ESC", "BACK", 64f, 38f, 38f);
            Keycap(root, "ENTER", "SELECT", 1640f, 38f, 52f);
            Txt(root, "Hint", "UP / DOWN  SELECT      ENTER  CONFIRM      ESC  BACK",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Center, 660f, 44f, 600f, 16f, 5f);
        }

        void BuildFrame(Transform root)
        {
            Color frame = MenuTheme.Alpha(MenuTheme.A6, 0.12f);
            Rule(root, "FrameTop", frame, 0f, 1079f, 1920f, 1f);
            Rule(root, "FrameBottom", frame, 0f, 0f, 1920f, 1f);
            Rule(root, "FrameLeft", frame, 0f, 0f, 1f, 1080f);
            Rule(root, "FrameRight", frame, 1919f, 0f, 1f, 1080f);
        }

        static void Keycap(Transform root, string key, string action, float x, float y, float width)
        {
            var box = Img(root, "Key_" + key, MenuTheme.Alpha(MenuTheme.A2, 0.85f), x, y, width, 22f);
            UiFactory.Frame(box.rectTransform, "Border", MenuTheme.Alpha(MenuTheme.A3, 0.9f),
                0f, 0f, width, 22f);
            Txt(box.rectTransform, "KeyText", key, MenuFonts.Mono, 10f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Center,
                0f, 3f, width, 16f, 0f);
            Txt(root, "KeyAction_" + key, action, MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                x + width + 10f, y + 3f, 100f, 18f, 5f);
        }

        static Image Img(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            return UiFactory.AddImage(parent, name, color,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h));
        }

        static RawImage Raw(Transform parent, string name, Texture texture, Color color,
            float x, float y, float w, float h, Rect uv)
        {
            var rt = UiFactory.AddRect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h));
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = color;
            raw.raycastTarget = false;
            raw.uvRect = uv;
            return raw;
        }

        static TMP_Text Txt(Transform parent, string name, string text, TMP_FontAsset font,
            float size, Color color, TextAlignmentOptions align, float x, float y, float w, float h,
            float spacing)
        {
            return UiFactory.AddText(parent, name, text, font, size, color, align,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h), spacing);
        }

        static void Rule(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            UiFactory.AddImage(parent, name, color,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h));
        }
    }
}

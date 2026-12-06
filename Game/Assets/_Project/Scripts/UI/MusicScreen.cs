using Sora.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Local-only music library. Tracks are chosen through the Windows file picker,
    /// copied into Application.persistentDataPath, and assigned to a music state.
    /// Nothing is uploaded.
    /// </summary>
    public class MusicScreen : MenuScreen
    {
        static readonly MusicState[] Slots =
        {
            MusicState.Global,
            MusicState.Menu,
            MusicState.Garage,
            MusicState.Lobby,
            MusicState.Race,
            MusicState.Results
        };

        readonly TMP_Text[] _slotValues = new TMP_Text[Slots.Length];
        readonly Image[] _slotBars = new Image[Slots.Length];
        int _selected;
        TMP_Text _slotTitle;
        TMP_Text _slotFile;

        protected override void Build()
        {
            BuildBackground();
            BuildHeader();
            BuildSlots();
            BuildDetails();
            BuildActions();
            BuildFooter();
            BuildFrame();
            Refresh();
        }

        protected override void OnScreenReady()
        {
            CustomMusicService.Load();
            Refresh();
        }

        protected override void OnBack()
        {
            MenuSession.ReturnScene = string.IsNullOrEmpty(MenuSession.MusicReturnScene)
                ? MenuNav.MainMenu
                : MenuSession.MusicReturnScene;
            Navigate(MenuNav.Settings);
        }

        void SelectSlot(int index)
        {
            _selected = Mathf.Clamp(index, 0, Slots.Length - 1);
            Refresh();
        }

        void Refresh()
        {
            CustomMusicService.Load();
            for (int i = 0; i < Slots.Length; i++)
            {
                if (_slotValues[i] != null)
                    _slotValues[i].text = CustomMusicService.DisplayName(Slots[i]);
                if (_slotBars[i] != null)
                    _slotBars[i].color = MenuTheme.Alpha(
                        i == _selected ? MenuTheme.S2 : MenuTheme.A3,
                        i == _selected ? 1f : 0.35f);
            }

            if (_slotTitle != null) _slotTitle.text = Slots[_selected].ToString().ToUpperInvariant();
            if (_slotFile != null)
                _slotFile.text = CustomMusicService.Has(Slots[_selected])
                    ? CustomMusicService.DisplayName(Slots[_selected])
                    : "NO TRACK LOADED";
        }

        void Choose()
        {
            string path = FilePicker.OpenAudioFile("Choose music for " + Slots[_selected]);
            if (string.IsNullOrEmpty(path))
            {
                ShowToast("NO FILE SELECTED");
                return;
            }

            if (!CustomMusicService.Set(Slots[_selected], path))
            {
                UIAudioController.Deny();
                ShowToast("UNSUPPORTED AUDIO FILE");
                return;
            }

            UIAudioController.Confirm();
            Refresh();
            Preview();
            ShowToast("LOCAL TRACK LOADED");
        }

        void Preview()
        {
            if (!CustomMusicService.Has(Slots[_selected]))
            {
                UIAudioController.Deny();
                ShowToast("NO TRACK LOADED");
                return;
            }

            MusicController.Instance?.PlayState(Slots[_selected], 0.6f);
            ShowToast("PREVIEW  //  " + Slots[_selected].ToString().ToUpperInvariant());
        }

        void StopMusic()
        {
            MusicController.Instance?.Stop(0.4f);
            ShowToast("MUSIC STOPPED");
        }

        void ClearSlot()
        {
            if (!CustomMusicService.Has(Slots[_selected]))
            {
                ShowToast("SLOT IS EMPTY");
                return;
            }

            CustomMusicService.Clear(Slots[_selected]);
            Refresh();
            ShowToast("TRACK CLEARED");
        }

        void OpenFolder() => CustomMusicService.OpenFolder();

        void ClearAll()
        {
            CustomMusicService.ClearAll();
            MusicController.Instance?.Stop(0.4f);
            Refresh();
            ShowToast("LOCAL MUSIC CLEARED");
        }

        void BuildBackground()
        {
            var root = transform;
            var background = Resources.Load<Texture2D>("GameModeBackground");
            if (background != null)
            {
                var rt = UiFactory.AddRect(root, "Background", Vector2.zero, Vector2.zero,
                    Vector2.zero, Vector2.zero, new Vector2(1920f, 1080f));
                var raw = rt.gameObject.AddComponent<RawImage>();
                raw.texture = background;
                raw.color = Color.white;
                raw.raycastTarget = false;
            }
            else
            {
                UiFactory.Panel(root, "Background", MenuTheme.Alpha(MenuTheme.A1, 1f),
                    0f, 0f, 0f, 0f);
            }

            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.82f),
                0f, 0f, 0f, 0f);
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.9f),
                0f, 0f, 0f, 1010f);
            UiFactory.Panel(root, "RailScrim", MenuTheme.Alpha(MenuTheme.A1, 0.55f),
                0f, 0f, 1560f, 0f);
        }

        void BuildHeader()
        {
            var root = transform;
            Img(root, "Slash", MenuTheme.Alpha(MenuTheme.R1, 1f), 64f, 986f, 6f, 42f);
            Txt(root, "Kicker", "SETTINGS / AUDIO", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                84f, 996f, 420f, 18f, 8f);
            Txt(root, "Heading", "LOCAL MUSIC", MenuFonts.DisplayCondensed, 74f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 904f, 900f, 94f, -2f);
            Txt(root, "Meta", "ON THIS DEVICE // NO UPLOAD", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1320f, 996f, 536f, 16f, 5f);
            Rule(root, "HeaderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 64f, 884f, 1792f, 1f);
        }

        void BuildSlots()
        {
            var root = transform;
            Txt(root, "SlotTag", "MUSIC SLOTS", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                80f, 820f, 220f, 16f, 7f);

            for (int i = 0; i < Slots.Length; i++)
            {
                float y = 754f - i * 58f;
                var rt = UiFactory.AddRect(root, "Slot" + i, Vector2.zero, Vector2.zero,
                    Vector2.zero, new Vector2(80f, y), new Vector2(430f, 46f));
                var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f),
                    0f, 0f, 0f, 0f);
                var bar = Img(rt, "Bar", MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                    0f, 0f, 4f, 46f);
                var label = Txt(rt, "Label", Slots[i].ToString().ToUpperInvariant(),
                    MenuFonts.BodySemi, 17f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left, 22f, 11f, 160f, 24f, 2f);
                var value = Txt(rt, "Value", "(none)", MenuFonts.Mono, 11f,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right,
                    170f, 14f, 236f, 18f, 0f);
                var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    22f, 4f, 380f, 2f);

                var button = rt.gameObject.AddComponent<MenuButton>();
                button.Configure(rt, label, null, null, null, underline, bg,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                    MenuTheme.Alpha(MenuTheme.S2, 1f), () => SelectSlot(i));
                Focus.Add(button);
                _slotValues[i] = value;
                _slotBars[i] = bar;
            }
        }

        void BuildDetails()
        {
            var root = transform;
            Txt(root, "CurrentTag", "SELECTED SLOT", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                560f, 786f, 220f, 16f, 7f);
            _slotTitle = Txt(root, "CurrentSlot", "GLOBAL", MenuFonts.DisplayCondensed,
                42f, MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                560f, 736f, 700f, 50f, 0f);
            _slotFile = Txt(root, "CurrentFile", "NO TRACK LOADED", MenuFonts.Mono,
                13f, MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Left,
                560f, 700f, 1100f, 22f, 0f);
            Txt(root, "LocalNote",
                "Files are copied to the local app data folder. Nothing is uploaded.",
                MenuFonts.BodyMedium, 13f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left, 560f, 664f, 1100f, 20f, 0f);
            Rule(root, "DetailRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f),
                560f, 650f, 1250f, 1f);
        }

        void BuildActions()
        {
            AddAction("ChooseFile", "CHOOSE LOCAL FILE",
                new Vector2(560f, 560f), new Vector2(330f, 56f), Choose);
            AddAction("Preview", "PREVIEW",
                new Vector2(920f, 560f), new Vector2(260f, 56f), Preview);
            AddAction("Stop", "STOP",
                new Vector2(1210f, 560f), new Vector2(220f, 56f), StopMusic);
            AddAction("ClearSlot", "CLEAR SLOT",
                new Vector2(560f, 486f), new Vector2(330f, 56f), ClearSlot);
            AddAction("OpenFolder", "OPEN FOLDER",
                new Vector2(920f, 486f), new Vector2(260f, 56f), OpenFolder);
            AddAction("ClearAll", "CLEAR ALL",
                new Vector2(1210f, 486f), new Vector2(220f, 56f), ClearAll);
        }

        void AddAction(string name, string label, Vector2 position, Vector2 size,
            System.Action action)
        {
            var rt = UiFactory.AddRect(transform, name, Vector2.zero, Vector2.zero,
                Vector2.zero, position, size);
            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f),
                0f, 0f, 0f, 0f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f),
                0f, 0f, 3f, size.y);
            var text = Txt(rt, "Label", label, MenuFonts.BodySemi, 17f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                18f, 16f, size.x - 36f, 24f, 1f);
            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                18f, 6f, size.x - 36f, 2f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, null, null, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), action);
            Focus.Add(button);
        }

        void BuildFooter()
        {
            var root = transform;
            Rule(root, "FooterRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f),
                0f, 1010f, 1920f, 1f);
            Keycap(root, "ESC", "BACK", 64f, 24f, 38f);
            Txt(root, "Hint", "UP / DOWN  SELECT SLOT      ENTER  ACTIVATE      ESC  BACK",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Center, 620f, 30f, 680f, 16f, 5f);
            Txt(root, "Storage", "LOCAL STORAGE  //  " + CustomMusicService.Folder,
                MenuFonts.Mono, 9f, MenuTheme.Alpha(MenuTheme.A3, 0.9f),
                TextAlignmentOptions.Right, 980f, 30f, 860f, 16f, 0f);
        }

        void BuildFrame()
        {
            Color frame = MenuTheme.Alpha(MenuTheme.A6, 0.12f);
            Rule(transform, "FrameTop", frame, 0f, 1079f, 1920f, 1f);
            Rule(transform, "FrameBottom", frame, 0f, 0f, 1920f, 1f);
            Rule(transform, "FrameLeft", frame, 0f, 0f, 1f, 1080f);
            Rule(transform, "FrameRight", frame, 1919f, 0f, 1f, 1080f);
        }

        static Image Img(Transform parent, string name, Color color,
            float x, float y, float w, float h)
        {
            return UiFactory.AddImage(parent, name, color,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h));
        }

        static TMP_Text Txt(Transform parent, string name, string text,
            TMP_FontAsset font, float size, Color color, TextAlignmentOptions align,
            float x, float y, float w, float h, float tracking)
        {
            return UiFactory.AddText(parent, name, text, font, size, color, align,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h), tracking);
        }

        static void Rule(Transform parent, string name, Color color,
            float x, float y, float w, float h)
        {
            UiFactory.AddImage(parent, name, color, Vector2.zero, Vector2.zero,
                Vector2.zero, new Vector2(x, y), new Vector2(w, h));
        }

        static void Keycap(Transform parent, string key, string action,
            float x, float y, float width)
        {
            var box = Img(parent, "Key_" + key, MenuTheme.Alpha(MenuTheme.A2, 0.85f),
                x, y, width, 22f);
            UiFactory.Frame(box.rectTransform, "Border", MenuTheme.Alpha(MenuTheme.A3, 0.9f),
                0f, 0f, width, 22f);
            Txt(box.rectTransform, "KeyText", key, MenuFonts.Mono, 10f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Center,
                0f, 3f, width, 16f, 0f);
            Txt(parent, "KeyAction_" + key, action, MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                x + width + 10f, y + 3f, 100f, 18f, 5f);
        }
    }
}

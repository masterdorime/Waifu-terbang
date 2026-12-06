using System.Collections.Generic;
using Sora.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Settings screen in the menu grammar: section rail on the left, focusable
    /// value rows on the right. Values persist through PlayerPrefs; the screen never
    /// touches ProjectSettings at runtime.
    /// </summary>
    public class SettingsScreen : MenuScreen
    {
        sealed class Row
        {
            public string Label;
            public string[] Values;
            public int Index;
            public string Key;
            public TMP_Text ValueText;
            public RectTransform MeterFill;
            public AudioBus? AudioBus;
            public bool IsMute;

            public string Value => Values[Mathf.Clamp(Index, 0, Values.Length - 1)];
        }

        static readonly string[] Tabs =
        {
            "GRAPHICS", "AUDIO", "CONTROLS", "GAMEPLAY", "ACCESSIBILITY"
        };

        static readonly string[][] TabLabels =
        {
            new[] { "RESOLUTION", "QUALITY", "V-SYNC", "FPS LIMIT", "SHADOWS", "RENDER SCALE" },
            new[] { "MASTER", "MUSIC", "UI", "AIRCRAFT", "RACING SFX", "DRIFT & BOOST", "ENVIRONMENT", "MUTE ALL" },
            new[] { "STEERING", "THROTTLE", "INVERT Y", "VIBRATION", "DEADZONE" },
            new[] { "DIFFICULTY", "ASSISTS", "RACING LINE", "LAPS", "GHOST" },
            new[] { "UI SCALE", "SUBTITLES", "COLORBLIND MODE", "REDUCED MOTION", "SCREEN SHAKE" }
        };

        static readonly string[][][] TabValues =
        {
            new[]
            {
                new[] { "1280 x 720", "1920 x 1080", "2560 x 1440", "3840 x 2160" },
                new[] { "LOW", "MEDIUM", "HIGH", "ULTRA" },
                new[] { "OFF", "ON" },
                new[] { "60", "120", "144", "240", "UNLIMITED" },
                new[] { "LOW", "MEDIUM", "HIGH" },
                new[] { "75%", "100%", "125%" }
            },
            new[]
            {
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                new[] { "OFF", "ON" }
            },
            new[]
            {
                new[] { "KEYBOARD", "GAMEPAD" },
                new[] { "TRIGGER", "STICK" },
                new[] { "OFF", "ON" },
                new[] { "OFF", "ON" },
                new[] { "0.10", "0.15", "0.20", "0.25" }
            },
            new[]
            {
                new[] { "CASUAL", "STANDARD", "EXPERT" },
                new[] { "OFF", "LIGHT", "FULL" },
                new[] { "OFF", "ON" },
                new[] { "2", "3", "5" },
                new[] { "OFF", "ON" }
            },
            new[]
            {
                new[] { "90%", "100%", "110%" },
                new[] { "OFF", "ON" },
                new[] { "OFF", "DEUTERANOPIA", "PROTANOPIA", "TRITANOPIA" },
                new[] { "OFF", "ON" },
                new[] { "OFF", "ON" }
            }
        };

        readonly List<Row> _rows = new List<Row>(6);
        readonly List<MenuButton> _tabButtons = new List<MenuButton>(5);
        readonly List<Image> _tabBars = new List<Image>(5);
        int _tabIndex;
        RectTransform _rowsRoot;
        MenuButton _apply;
        MenuButton _musicButton;
        TMP_Text _sectionText;

        protected override void Build()
        {
            AudioSettingsStore.Load();
            BuildBackground();
            BuildHeader();
            BuildTabs();
            BuildApply();
            BuildFooter();
            BuildFrame();
        }

        protected override void OnScreenReady()
        {
            AudioSettingsStore.Load();
            AudioSettingsStore.Apply(AudioManager.Instance);
        }

        public void SelectTabForCapture(int index)
        {
            SetTab(index);
            Focus.ApplyImmediate();
        }

        protected override void OnHorizontal(int direction)
        {
            if (Focus.Index < _tabButtons.Count)
            {
                SetTab((_tabIndex + direction + Tabs.Length) % Tabs.Length);
                return;
            }

            int row = Focus.Index - _tabButtons.Count;
            if (row >= 0 && row < _rows.Count)
                CycleRow(row, direction);
        }

        protected override void OnBack()
        {
            string destination = string.IsNullOrEmpty(MenuSession.ReturnScene)
                ? MenuNav.MainMenu
                : MenuSession.ReturnScene;
            Navigate(destination);
        }

        void OpenMusic()
        {
            MenuSession.MusicReturnScene = MenuSession.ReturnScene;
            MenuSession.ReturnScene = MenuNav.Settings;
            Navigate(MenuNav.Music);
        }

        void SetTab(int index)
        {
            _tabIndex = Mathf.Clamp(index, 0, Tabs.Length - 1);
            if (_sectionText != null) _sectionText.text = Tabs[_tabIndex];
            for (int i = 0; i < _tabBars.Count; i++)
                _tabBars[i].color = MenuTheme.Alpha(
                    i == _tabIndex ? MenuTheme.A6 : MenuTheme.A3,
                    i == _tabIndex ? 0.9f : 0.35f);
            BuildRows();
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

            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.78f),
                0f, 0f, 0f, 0f);
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.86f),
                0f, 0f, 0f, 1010f);
            UiFactory.Panel(root, "RailScrim", MenuTheme.Alpha(MenuTheme.A1, 0.46f),
                0f, 0f, 1560f, 0f);
            UiFactory.Panel(root, "ContentPanel", MenuTheme.Alpha(MenuTheme.A1, 0.68f),
                408f, 168f, 64f, 206f);
            UiFactory.Frame(root, "ContentBorder", MenuTheme.Alpha(MenuTheme.A6, 0.08f),
                408f, 168f, 1448f, 706f);
        }

        void BuildHeader()
        {
            var root = transform;
            Img(root, "Slash", MenuTheme.Alpha(MenuTheme.R1, 1f), 64f, 986f, 6f, 42f);
            Txt(root, "Kicker", "SETTINGS", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                84f, 996f, 420f, 18f, 8f);
            Txt(root, "Heading", "SYSTEM", MenuFonts.DisplayCondensed, 78f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 904f, 760f, 94f, -2f);

            Txt(root, "Meta", "RACE CONTROL // 06", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1500f, 996f, 356f, 16f, 6f);
            _sectionText = Txt(root, "Section", Tabs[_tabIndex],
                MenuFonts.LabelCondensed, 13f, MenuTheme.Alpha(MenuTheme.S2, 1f),
                TextAlignmentOptions.Right, 1500f, 964f, 356f, 20f, 4f);
            Rule(root, "HeaderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 64f, 884f, 1792f, 1f);
        }

        void BuildTabs()
        {
            var root = transform;
            Txt(root, "TabsTag", "SECTION", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                80f, 820f, 220f, 16f, 7f);

            for (int i = 0; i < Tabs.Length; i++)
            {
                float y = 754f - i * 58f;
                var rt = UiFactory.AddRect(root, "Tab" + i, Vector2.zero, Vector2.zero,
                    Vector2.zero, new Vector2(80f, y), new Vector2(280f, 44f));
                var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f),
                    0f, 0f, 0f, 0f);
                var bar = Img(rt, "Bar", MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                    0f, 0f, 4f, 44f);
                var label = Txt(rt, "Label", Tabs[i], MenuFonts.BodySemi, 18f,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                    24f, 10f, 240f, 24f, 2f);
                var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    24f, 4f, 232f, 2f);

                var button = rt.gameObject.AddComponent<MenuButton>();
                button.Configure(rt, label, null, null, null, underline, bg,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                    MenuTheme.Alpha(MenuTheme.S2, 1f), () => SetTab(i));
                _tabButtons.Add(button);
                _tabBars.Add(bar);
                Focus.Add(button);
            }

            SetTab(0);
        }

        void BuildRows()
        {
            Focus.Clear();
            if (_rowsRoot != null)
                DestroyImmediate(_rowsRoot.gameObject);
            _rows.Clear();
            _rowButtons.Clear();
            _musicButton = null;

            var root = UiFactory.AddRect(transform, "SettingsRows", Vector2.zero,
                Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1920f, 1080f));
            _rowsRoot = root;

            Txt(root, "SectionLabel", Tabs[_tabIndex] + " // OPTIONS",
                MenuFonts.DisplayCondensedSemi, 28f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 430f, 790f, 900f, 34f, 1f);
            Rule(root, "SectionRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f),
                430f, 780f, 1390f, 1f);

            for (int i = 0; i < TabLabels[_tabIndex].Length; i++)
                BuildRow(i);

            if (_tabIndex == 1)
                BuildLocalMusicRow();

            for (int i = 0; i < _tabButtons.Count; i++) Focus.Add(_tabButtons[i]);
            for (int i = 0; i < _rows.Count; i++) Focus.Add(_rowButtons[i]);
            if (_musicButton != null) Focus.Add(_musicButton);
            if (_apply != null) Focus.Add(_apply);
            Focus.SetIndex(_tabButtons.Count);
        }

        readonly List<MenuButton> _rowButtons = new List<MenuButton>(6);

        void BuildRow(int index)
        {
            string label = TabLabels[_tabIndex][index];
            string[] values = TabValues[_tabIndex][index];
            string key = "sora.settings." + Tabs[_tabIndex].ToLowerInvariant() + "." +
                label.Replace(" ", string.Empty).ToLowerInvariant();
            var row = new Row
            {
                Label = label,
                Values = values,
                Index = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, values.Length - 1),
                Key = key
            };

            if (_tabIndex == 1)
            {
                if (index == 7)
                {
                    row.IsMute = true;
                    row.Index = AudioSettingsStore.Muted ? 1 : 0;
                }
                else
                {
                    row.AudioBus = index switch
                    {
                        0 => AudioBus.Master,
                        1 => AudioBus.Music,
                        2 => AudioBus.UI,
                        3 => AudioBus.Aircraft,
                        4 => AudioBus.RacingSFX,
                        5 => AudioBus.DriftBoost,
                        _ => AudioBus.Environment
                    };
                    row.Index = Mathf.Clamp(
                        Mathf.RoundToInt(AudioSettingsStore.Get(row.AudioBus.Value) * 10f),
                        0, 10);
                }
            }

            float y = 716f - index * 64f;
            var rt = UiFactory.AddRect(_rowsRoot, "Row" + index, Vector2.zero, Vector2.zero,
                Vector2.zero, new Vector2(430f, y), new Vector2(1390f, 52f));
            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f),
                0f, 0f, 0f, 0f);
            Rule(rt, "Divider", MenuTheme.Alpha(MenuTheme.A6, 0.07f),
                0f, 0f, 1390f, 1f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f),
                0f, 0f, 3f, 52f);
            Txt(rt, "Label", label, MenuFonts.BodyMedium, 17f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                24f, 15f, 560f, 24f, 1f);

            if (row.AudioBus.HasValue)
            {
                Img(rt, "MeterTrack", MenuTheme.Alpha(MenuTheme.A3, 0.32f),
                    610f, 24f, 210f, 4f);
                var meter = Img(rt, "MeterFill", MenuTheme.Alpha(MenuTheme.S2, 0.78f),
                    610f, 24f, 210f * row.Index / 10f, 4f);
                row.MeterFill = meter.rectTransform;
            }

            Txt(rt, "Left", "‹", MenuFonts.DisplayCondensed, 24f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                880f, 11f, 34f, 30f, 0f);
            row.ValueText = Txt(rt, "Value", row.Value, MenuFonts.Mono, 15f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Right,
                930f, 15f, 330f, 24f, 0f);
            Txt(rt, "Right", "›", MenuFonts.DisplayCondensed, 24f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                1270f, 11f, 34f, 30f, 0f);
            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                24f, 5f, 1342f, 2f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, null, null, null, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A6, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), () => CycleRow(index, 1));
            _rows.Add(row);
            _rowButtons.Add(button);
        }

        void CycleRow(int index, int direction)
        {
            if (index < 0 || index >= _rows.Count) return;
            var row = _rows[index];
            row.Index = (row.Index + direction + row.Values.Length) % row.Values.Length;
            row.ValueText.text = row.Value;
            if (row.MeterFill != null)
                row.MeterFill.sizeDelta = new Vector2(210f * row.Index / 10f, 4f);

            if (row.AudioBus.HasValue)
            {
                float value = row.Index / 10f;
                AudioSettingsStore.Set(row.AudioBus.Value, value);
                if (AudioManager.Instance != null)
                    AudioManager.Instance.SetBusVolume(row.AudioBus.Value, value);
            }
            else if (row.IsMute)
            {
                AudioSettingsStore.SetMuted(row.Index == 1);
                AudioSettingsStore.Apply(AudioManager.Instance);
            }
        }

        void BuildLocalMusicRow()
        {
            Rule(_rowsRoot, "LibraryRule", MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                430f, 252f, 1390f, 1f);
            _musicButton = MenuButtonFactory.Compact(_rowsRoot, "LocalMusic",
                "LOCAL MUSIC", "OPEN",
                new Vector2(430f, 186f), new Vector2(1390f, 54f), OpenMusic);
        }

        void BuildApply()
        {
            _apply = MenuButtonFactory.Compact(transform, "Apply", "APPLY", "SAVE",
                new Vector2(1608f, 120f), new Vector2(248f, 56f), Save);
            Focus.Add(_apply);
        }

        void Save()
        {
            for (int i = 0; i < _rows.Count; i++)
                PlayerPrefs.SetInt(_rows[i].Key, _rows[i].Index);

            AudioSettingsStore.Save();
            AudioSettingsStore.Apply(AudioManager.Instance);
            PlayerPrefs.Save();
            ShowToast("SETTINGS SAVED");
        }

        void BuildFooter()
        {
            var root = transform;
            Rule(root, "FooterRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f),
                0f, 1010f, 1920f, 1f);
            Keycap(root, "ESC", "BACK", 64f, 24f, 38f);
            Keycap(root, "ENTER", "APPLY", 1640f, 24f, 52f);
            Txt(root, "Hint", "UP / DOWN  NAVIGATE      LEFT / RIGHT  CHANGE      ENTER  APPLY",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Center, 620f, 30f, 680f, 16f, 5f);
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

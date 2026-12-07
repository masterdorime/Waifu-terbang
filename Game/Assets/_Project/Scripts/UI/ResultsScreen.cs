using Sora.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Race results: the finish statement, time, real run stats, the pilot portrait and
    /// lap splits. Values come from RaceProgress through RaceResultStore.
    /// </summary>
    public class ResultsScreen : MenuScreen
    {
        RaceResult _result;
        PilotStageController _pilotStage;

        protected override void Build()
        {
            var root = transform;
            _result = RaceResultStore.Latest;
            ApplyRecord();

            var backdrop = Resources.Load<Texture2D>("GameModeBackground");
            if (backdrop != null)
                Raw(root, "Background", backdrop, Color.white, 0f, 0f, 1920f, 1080f,
                    new Rect(0f, 0f, 1f, 1f));
            else
                UiFactory.Panel(root, "Background", MenuTheme.Alpha(MenuTheme.A1, 1f), 0f, 0f, 0f, 0f);

            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.58f), 0f, 0f, 0f, 0f);
            UiFactory.HorizontalFade(root, "LeftScrim", MenuTheme.A1, 0.95f, 0.12f,
                0f, 0f, 1100f, 0f);
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.78f), 0f, 0f, 0f, 1000f);

            BuildFrame(root);
            BuildHeader(root);
            BuildWinner(root);
            BuildPortrait(root);
            BuildClassification(root);
            BuildActions(root);
            BuildFooter(root);
        }

        protected override void OnScreenReady()
        {
            if (Application.isPlaying) Time.timeScale = 1f;
            if (_pilotStage != null) _pilotStage.SetVisible(true);
        }

        protected override void OnBack()
        {
            Navigate(MenuNav.MainMenu);
        }

        void ApplyRecord()
        {
            if (_result == null || _result.TotalTime <= 0f) return;

            if (!Application.isPlaying)
            {
                _result.NewRecord = true;
                return;
            }

            string key = "sora.race.best." + _result.SceneName;
            float previous = PlayerPrefs.GetFloat(key, -1f);
            _result.NewRecord = previous < 0f || _result.TotalTime < previous;

            if (_result.NewRecord)
            {
                PlayerPrefs.SetFloat(key, _result.TotalTime);
                PlayerPrefs.Save();
            }
        }

        void BuildFrame(Transform root)
        {
            Color frame = MenuTheme.Alpha(MenuTheme.A6, 0.12f);
            Rule(root, "FrameTop", frame, 0f, 1079f, 1920f, 1f);
            Rule(root, "FrameBottom", frame, 0f, 0f, 1920f, 1f);
            Rule(root, "FrameLeft", frame, 0f, 0f, 1f, 1080f);
            Rule(root, "FrameRight", frame, 1919f, 0f, 1f, 1080f);
        }

        void BuildHeader(Transform root)
        {
            Img(root, "Slash", MenuTheme.Alpha(MenuTheme.R1, 1f), 64f, 986f, 6f, 42f);
            Txt(root, "Kicker", "RACE RESULTS", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                84f, 996f, 420f, 18f, 8f);
            string mode = _result != null ? _result.Mode : "TIME TRIAL";
            string track = _result != null ? _result.TrackName : "BRAZIL";
            Txt(root, "Meta", mode + " // " + track, MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1320f, 996f, 536f, 16f, 6f);
            Rule(root, "HeaderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 64f, 960f, 1792f, 1f);
        }

        void BuildWinner(Transform root)
        {
            Txt(root, "FirstShadow", "FINISH", MenuFonts.DisplayCondensed, 190f,
                MenuTheme.Alpha(MenuTheme.R1, 0.55f), TextAlignmentOptions.Left,
                72f, 654f, 780f, 230f, -4f);
            Txt(root, "First", "FINISH", MenuFonts.DisplayCondensed, 190f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Left,
                64f, 662f, 780f, 230f, -4f);

            string time = _result != null ? RaceResult.FormatTime(_result.TotalTime) : "--:--.---";
            Txt(root, "Time", time, MenuFonts.DisplayCondensed, 64f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                68f, 594f, 500f, 74f, -1f);

            string record = _result == null
                ? "NO RECENT RUN"
                : _result.NewRecord ? "NEW RECORD" : "PERSONAL BEST";
            Txt(root, "Record", record, MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(_result != null && _result.NewRecord ? MenuTheme.S2 : MenuTheme.R1, 1f),
                TextAlignmentOptions.Left, 70f, 570f, 300f, 18f, 8f);

            Txt(root, "WinnerName", "AKARI", MenuFonts.DisplayCondensedSemi, 46f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                68f, 506f, 380f, 52f, -1f);
            Txt(root, "WinnerCall", "// SUNLINE", MenuFonts.DisplayCondensedSemi, 14f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                286f, 522f, 220f, 20f, 3f);
            Txt(root, "WinnerCraft", "KESTREL-07 / INTERCEPTOR", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                68f, 482f, 380f, 20f, 3f);

            string bestLap = _result != null ? RaceResult.FormatTime(_result.BestLap) : "--:--.---";
            string average = _result != null ? RaceResult.FormatSpeed(_result.AverageSpeed) : "-- KM/H";
            string top = _result != null ? RaceResult.FormatSpeed(_result.TopSpeed) : "-- KM/H";
            string flow = _result != null && _result.PeakFlow > 0 ? "x" + _result.PeakFlow : "-";

            string[] labels = { "BEST LAP", "AVG SPEED", "TOP SPEED", "PEAK FLOW" };
            string[] values = { bestLap, average, top, flow };
            for (int i = 0; i < labels.Length; i++)
            {
                float y = 414f - i * 40f;
                Txt(root, "Stat" + i, labels[i], MenuFonts.LabelCondensed, 10f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    68f, y, 180f, 18f, 6f);
                Txt(root, "Value" + i, values[i], MenuFonts.DisplayCondensed, 28f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    206f, y - 4f, 340f, 30f, 0f);
                Rule(root, "StatRule" + i, MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                    68f, y - 10f, 430f, 1f);
            }
        }

        void BuildPortrait(Transform root)
        {
            UiFactory.Panel(root, "PortraitColumn", MenuTheme.Alpha(MenuTheme.A1, 0.20f),
                780f, 40f, 1920f - 1360f, 140f);
            Img(root, "PortraitRule", MenuTheme.Alpha(MenuTheme.R1, 0.85f), 782f, 60f, 3f, 860f);

            _pilotStage = Object.FindFirstObjectByType<PilotStageController>();
            Texture portrait = _pilotStage != null ? _pilotStage.TargetTexture : null;
            if (portrait == null)
                portrait = Resources.Load<Texture2D>("AkariPortrait");

            if (portrait == null) return;

            if (_pilotStage != null)
            {
                _pilotStage.UseUnlitPortraitMaterials();
                _pilotStage.SetVisible(true);
            }

            Raw(root, "Akari3D", portrait, Color.white, 820f, 60f, 453f, 860f,
                new Rect(0f, 0f, 1f, 1f));
        }

        void BuildClassification(Transform root)
        {
            UiFactory.Panel(root, "ClassPanel", MenuTheme.Alpha(MenuTheme.A1, 0.84f),
                1390f, 508f, 1920f - 1856f, 1080f - 810f);

            Txt(root, "ClassTag", "CLASSIFICATION", MenuFonts.LabelCondensed, 14f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                1420f, 786f, 280f, 18f, 8f);
            Txt(root, "ClassTimeTag", "TIME", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1660f, 786f, 170f, 18f, 6f);
            Rule(root, "ClassRule", MenuTheme.Alpha(MenuTheme.A3, 0.6f), 1420f, 778f, 436f, 1f);
            Rule(root, "ClassColumn", MenuTheme.Alpha(MenuTheme.A3, 0.3f), 1648f, 508f, 1f, 270f);

            // Time trial has one entrant. Do not invent opponent rows.
            float playerY = 738f;
            Img(root, "PlayerMark", MenuTheme.Alpha(MenuTheme.S2, 1f), 1408f, playerY, 3f, 42f);
            UiFactory.Panel(root, "PlayerRow", MenuTheme.Alpha(MenuTheme.S2, 0.10f),
                1420f, playerY - 2f, 64f, 1080f - (playerY + 44f));
            Txt(root, "PlayerPos", "01", MenuFonts.Mono, 14f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Left,
                1420f, playerY + 11f, 40f, 20f, 0f);
            Txt(root, "PlayerName", "AKARI", MenuFonts.DisplayCondensedSemi, 22f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                1474f, playerY + 8f, 170f, 28f, 1f);
            string total = _result != null
                ? RaceResult.FormatTime(_result.TotalTime)
                : "--:--.---";
            Txt(root, "PlayerTime", total, MenuFonts.Mono, 16f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Right,
                1660f, playerY + 9f, 170f, 22f, 0f);
            Rule(root, "PlayerRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 1420f, 720f, 436f, 1f);

            Txt(root, "LapTag", "LAP SPLITS", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                1420f, 684f, 220f, 18f, 8f);
            Txt(root, "LapTimeTag", "LAP TIME", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1660f, 684f, 170f, 18f, 6f);
            Rule(root, "LapRule", MenuTheme.Alpha(MenuTheme.A3, 0.4f), 1420f, 676f, 436f, 1f);

            string[] positions = { "L1", "L2", "L3" };
            string[] names = { "LAP 1", "LAP 2", "LAP 3" };
            int lapCount = _result != null ? _result.Laps.Length : 0;
            int bestIndex = -1;
            float best = float.MaxValue;
            for (int i = 0; i < lapCount; i++)
            {
                if (_result.Laps[i] <= 0f || _result.Laps[i] >= best) continue;
                best = _result.Laps[i];
                bestIndex = i;
            }

            for (int i = 0; i < positions.Length; i++)
            {
                float y = 636f - i * 44f;
                bool winner = i == bestIndex;
                if (winner)
                {
                    Img(root, "WinnerMark", MenuTheme.Alpha(MenuTheme.S2, 1f), 1408f, y, 3f, 38f);
                    UiFactory.Panel(root, "WinnerRow", MenuTheme.Alpha(MenuTheme.S2, 0.08f),
                        1420f, y - 2f, 64f, 1080f - (y + 40f));
                }

                Txt(root, "Pos" + i, positions[i], MenuFonts.Mono, 12f,
                    MenuTheme.Alpha(winner ? MenuTheme.S2 : MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left, 1420f, y + 10f, 40f, 20f, 0f);
                Txt(root, "Name" + i, names[i], MenuFonts.DisplayCondensedSemi, 18f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    1474f, y + 8f, 170f, 24f, 1f);
                string lapTime = i < lapCount
                    ? RaceResult.FormatTime(_result.Laps[i])
                    : "--:--.---";
                Txt(root, "Time" + i, lapTime, MenuFonts.Mono, 15f,
                    MenuTheme.Alpha(MenuTheme.A6, winner ? 1f : 0.9f),
                    TextAlignmentOptions.Right, 1660f, y + 9f, 170f, 22f, 0f);
                Rule(root, "ClassRowRule" + i, MenuTheme.Alpha(MenuTheme.A3, 0.5f),
                    1420f, y - 3f, 436f, 1f);
            }
        }

        void BuildActions(Transform root)
        {
            string rematch = _result != null && MenuNav.CanLoad(_result.SceneName)
                ? _result.SceneName
                : MenuNav.CanLoad(MenuNav.Brazil) ? MenuNav.Brazil : MenuNav.Race;

            AddAction(root, "Rematch", "REMATCH", new Vector2(64f, 112f),
                new Vector2(300f, 64f), () => Navigate(rematch));

            var menu = MenuButtonFactory.Route(root, "MainMenu", "MAIN MENU",
                "ESC", new Vector2(390f, 124f), new Vector2(220f, 40f),
                () => Navigate(MenuNav.MainMenu));
            Focus.Add(menu);
        }

        void AddAction(Transform root, string name, string label, Vector2 position,
            Vector2 size, System.Action action)
        {
            var rt = UiFactory.AddRect(root, name, Vector2.zero, Vector2.zero, Vector2.zero,
                position, size);
            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            var text = Txt(rt, "Label", label, MenuFonts.DisplayCondensed, 40f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                24f, 10f, size.x - 40f, 46f, -1f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f), 0f, 0f, 4f, size.y);
            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                24f, 0f, size.x - 24f, 2f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, null, null, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A6, 1f), MenuTheme.Alpha(MenuTheme.S2, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), action);
            Focus.Add(button);
        }

        void BuildFooter(Transform root)
        {
            Rule(root, "FooterRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f), 0f, 1000f, 1920f, 1f);
            Keycap(root, "ESC", "BACK", 64f, 38f, 38f);
            Keycap(root, "ENTER", "SELECT", 1640f, 38f, 52f);
            Txt(root, "Hint", "ENTER  REMATCH      ESC  MAIN MENU",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Center, 700f, 44f, 520f, 16f, 5f);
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

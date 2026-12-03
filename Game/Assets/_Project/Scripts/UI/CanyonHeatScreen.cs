using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Canyon Heat menu: the race-control heat sheet over the 3D hangar.
    /// No thermal/false-colour treatment; the jet stays normal-lit.
    /// </summary>
    public class CanyonHeatScreen : MenuScreen
    {
        const float RailSolid = 500f;
        const float RailFadeEnd = 660f;

        TMP_Text _pilotName;
        TMP_Text _callsign;
        TMP_Text _aircraft;
        TMP_Text _flowNumber;
        Image _swatchA;
        Image _swatchB;
        Image _swatchC;
        Image[] _speedBars;
        Image[] _handlingBars;
        Image[] _driftBars;

        protected override void Build()
        {
            var root = transform;

            // The rail is a gradient over the hero, not an opaque slab. The copy still
            // sits on the near-opaque part; the fade keeps the hangar readable at the edge.
            UiFactory.Panel(root, "Rail", MenuTheme.Alpha(MenuTheme.A1, 0.92f),
                0f, 0f, 1920f - RailSolid, 0f);
            UiFactory.HorizontalFade(root, "RailFade", MenuTheme.A1, 0.92f, 0f,
                RailSolid, 0f, 1920f - RailFadeEnd, 0f);

            BuildBrand(root);
            BuildRace(root);
            BuildLadder(root);
            BuildPairing(root);
            BuildNav(root);
            BuildMeta(root);
            BuildFrame(root);
        }

        protected override void OnScreenReady()
        {
            RefreshPilot();
        }

        protected override void OnBack()
        {
            ShowToast("QUIT IS THE EXIT ROUTE");
        }

        void BuildBrand(Transform root)
        {
            // Red offset plate behind the wordmark.
            Txt(root, "SoraShadow", "SORA", MenuFonts.DisplayCondensed, 104f,
                MenuTheme.Alpha(MenuTheme.R1, 0.95f), TextAlignmentOptions.Left,
                78f, 918f, 500f, 118f, -3f);
            Txt(root, "Sora", "SORA", MenuFonts.DisplayCondensed, 104f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                70f, 926f, 500f, 118f, -3f);
            Txt(root, "Circuit", "CIRCUIT GP", MenuFonts.DisplayCondensedSemi, 36f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                116f, 880f, 420f, 46f, 2f);
            Txt(root, "Kicker", "GRAND PRIX // SEASON 01 // CANYON CIRCUIT",
                MenuFonts.LabelCondensed, 11f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left, 48f, 844f, 540f, 18f, 7f);
            Rule(root, "KickerRule", MenuTheme.Alpha(MenuTheme.A3, 0.35f), 48f, 836f, 552f, 1f);
        }

        void BuildRace(Transform root)
        {
            var rt = UiFactory.AddRect(root, "RaceButton", Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(48f, 640f), new Vector2(500f, 190f));

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A1, 0.55f), 0f, 0f, 0f, 0f);
            var leftTab = Img(rt, "RedTab", MenuTheme.Alpha(MenuTheme.R1, 1f), 0f, 0f, 5f, 190f);

            // Open corners: the border segments stop short, reading as a chamfer.
            Color border = MenuTheme.Alpha(MenuTheme.S2, 0.85f);
            Img(rt, "BorderTop", border, 18f, 189f, 464f, 1f);
            Img(rt, "BorderBottom", border, 18f, 0f, 464f, 1f);
            Img(rt, "BorderLeft", border, 0f, 18f, 1f, 154f);
            Img(rt, "BorderRight", border, 499f, 18f, 1f, 154f);

            // Hazard stripes, bottom-right.
            for (int i = 0; i < 5; i++)
                Stripe(rt, "Hazard" + i, MenuTheme.Alpha(MenuTheme.S2, 0.42f),
                    438f + i * 9f, 12f, 3f, 34f, -45f);

            Txt(rt, "Next", "NEXT HEAT // 04", MenuFonts.DisplayCondensedSemi, 14f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Left,
                28f, 158f, 300f, 22f, 2f);
            Txt(rt, "Players", "2–4 PILOTS", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right,
                300f, 160f, 172f, 18f, 5f);
            var label = Txt(rt, "Label", "RACE", MenuFonts.DisplayCondensed, 106f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Left,
                22f, 62f, 430f, 104f, -2f);
            Txt(rt, "Enter", "ENTER HEAT CONTROL", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Left,
                28f, 28f, 360f, 18f, 5f);
            Txt(rt, "Chev", "»", MenuFonts.DisplayCondensed, 46f,
                MenuTheme.Alpha(MenuTheme.S2, 1f), TextAlignmentOptions.Right,
                400f, 56f, 74f, 52f, 0f);

            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f), 28f, 24f, 440f, 2f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 1f), 0f, 0f, 5f, 190f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, label, null, null, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.S2, 1f), MenuTheme.Alpha(MenuTheme.S2, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), () => Navigate(MenuNav.CharacterSelect));
            Focus.Add(button);
        }

        void BuildLadder(Transform root)
        {
            Txt(root, "LadderHead", "HEAT LADDER", MenuFonts.DisplayCondensedSemi, 16f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                48f, 614f, 260f, 24f, 2f);
            Txt(root, "LadderCols", "LANE / PILOT / AIRCRAFT", MenuFonts.LabelCondensed, 9f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                240f, 618f, 220f, 16f, 5f);
            Txt(root, "LadderSplitCol", "SPLIT", MenuFonts.LabelCondensed, 9f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                470f, 618f, 68f, 16f, 5f);
            Rule(root, "LadderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 48f, 608f, 540f, 1f);

            var roster = MenuSession.Roster;
            int count = roster != null && roster.pilots != null ? roster.pilots.Length : 0;
            string[] splits = { "01:12.480", "+00.842", "+02.117", "+05.604" };
            for (int i = 0; i < 4; i++)
            {
                float y = 554f - i * 46f;
                bool focus = i == 0;
                var row = UiFactory.AddRect(root, "LadderRow" + i, Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(48f, y), new Vector2(540f, 42f));
                if (focus)
                {
                    UiFactory.Panel(row, "Focus", MenuTheme.Alpha(MenuTheme.R1, 0.10f), 0f, 0f, 0f, 0f);
                    Rule(row, "FocusTop", MenuTheme.Alpha(MenuTheme.R1, 0.9f), 0f, 41f, 540f, 1f);
                    Txt(row, "Chev", "»", MenuFonts.DisplayCondensed, 18f,
                        MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                        -22f, 10f, 24f, 22f, 0f);
                }

                string lane = (i + 1).ToString("00");
                string name = "GHOST";
                string craft = "UNREGISTERED";
                if (i < count && roster.pilots[i] != null)
                {
                    name = roster.pilots[i].pilotName;
                    craft = roster.pilots[i].aircraftName;
                }

                Txt(row, "Lane", lane, MenuFonts.Mono, 13f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    8f, 11f, 36f, 20f, 0f);
                Txt(row, "Who", name + "  //  " + craft, MenuFonts.DisplayCondensedSemi, 14f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    52f, 10f, 286f, 24f, 1f);
                Txt(row, "Split", splits[i], MenuFonts.Mono, 13f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Right,
                    344f, 11f, 100f, 20f, 0f);

                int flow = 5 - Mathf.Min(i, 2);
                Color32 flowColor = flow >= 5 ? MenuTheme.R1 : (flow == 4 ? MenuTheme.S2 : MenuTheme.X1);
                Img(row, "FlowBg", MenuTheme.Alpha(flowColor, 1f), 460f, 10f, 54f, 22f);
                Color flowText = flow >= 5 ? MenuTheme.Alpha(MenuTheme.A6, 1f) : MenuTheme.Alpha(MenuTheme.A1, 1f);
                Txt(row, "Flow", "FL" + flow, MenuFonts.Mono, 10f, flowText,
                    TextAlignmentOptions.Center, 460f, 13f, 54f, 16f, 0f);
            }
        }

        void BuildPairing(Transform root)
        {
            Txt(root, "PairTag", "CURRENT PAIRING", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                48f, 366f, 260f, 18f, 6f);
            Rule(root, "PairRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 48f, 360f, 540f, 1f);

            _pilotName = Txt(root, "PilotName", "AKARI", MenuFonts.DisplayCondensed, 56f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                48f, 306f, 320f, 62f, -1f);
            _callsign = Txt(root, "Callsign", "// SUNLINE", MenuFonts.DisplayCondensedSemi, 13f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                246f, 322f, 220f, 20f, 3f);
            _aircraft = Txt(root, "Aircraft", "KESTREL-07 / INTERCEPTOR", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                48f, 284f, 340f, 20f, 3f);

            string[] labels = { "SPEED", "HANDLING", "DRIFT" };
            _speedBars = new Image[5];
            _handlingBars = new Image[5];
            _driftBars = new Image[5];
            for (int row = 0; row < 3; row++)
            {
                float y = 246f - row * 22f;
                Txt(root, labels[row], labels[row], MenuFonts.LabelCondensed, 10f,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                    48f, y, 76f, 14f, 4f);
                var bars = row == 0 ? _speedBars : row == 1 ? _handlingBars : _driftBars;
                for (int i = 0; i < 5; i++)
                    bars[i] = Img(root, labels[row] + "Bar" + i, MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                        130f + i * 36f, y + 3f, 30f, 7f);
            }

            _swatchA = Img(root, "SwatchA", MenuTheme.B4, 48f, 172f, 26f, 14f);
            _swatchB = Img(root, "SwatchB", MenuTheme.E2, 80f, 172f, 26f, 14f);
            _swatchC = Img(root, "SwatchC", MenuTheme.B3, 112f, 172f, 26f, 14f);

            Txt(root, "FlowTag", "FLOW STATE", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                400f, 250f, 120f, 16f, 6f);
            _flowNumber = Txt(root, "FlowNumber", "05", MenuFonts.DisplayCondensed, 68f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                400f, 186f, 140f, 74f, 0f);
            Rule(root, "FlowLeft", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 388f, 190f, 1f, 82f);
        }

        void BuildNav(Transform root)
        {
            var items = new[]
            {
                ("GARAGE", MenuNav.Garage),
                ("CHARACTERS", MenuNav.CharacterSelect),
                ("RESULTS", MenuNav.Results),
                ("OPTIONS", (string)null),
                ("QUIT", (string)null)
            };

            for (int i = 0; i < items.Length; i++)
            {
                var (label, scene) = items[i];
                System.Action action = label == "QUIT"
                    ? (System.Action)QuitGame
                    : scene != null
                        ? () => Navigate(scene)
                        : () => ShowToast(label + "  //  NOT YET WIRED");
                var button = NavButton(root, "Nav" + i, label,
                    new Vector2(48f + i * 108f, 44f), new Vector2(104f, 30f), action);
                Focus.Add(button);
                if (i < items.Length - 1)
                    Txt(root, "NavSep" + i, "/", MenuFonts.LabelCondensed, 15f,
                        MenuTheme.Alpha(MenuTheme.A4, 0.7f), TextAlignmentOptions.Left,
                        48f + i * 108f + 104f, 50f, 10f, 20f, 0f);
            }
        }

        void BuildMeta(Transform root)
        {
            var player = TopRightCard(root, "PlayerCard", MenuTheme.Alpha(MenuTheme.A1, 0.82f),
                36f, 400f, 96f);
            var pRt = player.rectTransform;
            Border(pRt, 400f, 96f, MenuTheme.Alpha(MenuTheme.A3, 0.6f));
            Img(pRt, "YellowRail", MenuTheme.Alpha(MenuTheme.S2, 1f), 396f, 0f, 4f, 96f);
            for (int i = 0; i < 3; i++)
                Stripe(pRt, "Hatch" + i, MenuTheme.Alpha(MenuTheme.A3, 0.7f),
                    330f + i * 14f, 10f, 3f, 24f, -45f);
            Img(pRt, "MarkBox", MenuTheme.Alpha(MenuTheme.A3, 0.35f), 14f, 20f, 56f, 56f);
            Txt(pRt, "Mark", "D", MenuFonts.DisplayCondensed, 28f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Center, 14f, 32f, 56f, 34f, 0f);
            Txt(pRt, "PlayerTag", "PLAYER ID", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                86f, 62f, 190f, 16f, 5f);
            Txt(pRt, "PlayerName", "DORIME", MenuFonts.DisplayCondensedSemi, 18f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                86f, 34f, 220f, 24f, 2f);
            Txt(pRt, "PlayerLevel", "Lv. 12", MenuFonts.Mono, 12f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right,
                300f, 40f, 84f, 20f, 0f);

            var season = TopRightCard(root, "SeasonCard", MenuTheme.Alpha(MenuTheme.A1, 0.86f),
                150f, 400f, 132f);
            var sRt = season.rectTransform;
            Border(sRt, 400f, 132f, MenuTheme.Alpha(MenuTheme.A3, 0.5f));
            Img(sRt, "RedStrip", MenuTheme.Alpha(MenuTheme.R1, 1f), 0f, 0f, 4f, 132f);
            Txt(sRt, "SeasonTag", "SEASON 01", MenuFonts.DisplayCondensedSemi, 11f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                16f, 104f, 180f, 18f, 4f);
            Txt(sRt, "SeasonName", "CANYON CIRCUIT", MenuFonts.DisplayCondensedSemi, 17f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                16f, 76f, 250f, 24f, 1f);
            Txt(sRt, "SeasonSub", "GRAND PRIX // 2026", MenuFonts.Mono, 10f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                16f, 58f, 240f, 16f, 0f);

            Img(sRt, "SeasonThumb", MenuTheme.Alpha(MenuTheme.G3, 0.85f), 292f, 32f, 92f, 68f);
            Img(sRt, "SeasonGround", MenuTheme.F3, 292f, 32f, 92f, 26f);
            Img(sRt, "SeasonRidge", MenuTheme.F2, 292f, 50f, 92f, 18f);
            Stripe(sRt, "SeasonRoad", MenuTheme.Alpha(MenuTheme.A2, 0.8f),
                336f, 30f, 8f, 70f, 32f);
            UiFactory.Rule(sRt, "ThumbEdge", MenuTheme.Alpha(MenuTheme.A6, 0.18f),
                292f, 99f, 92f, 1f);

            // Footer sits over the image, not on a solid slab.
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.42f),
                0f, 0f, 0f, 1016f);
            Rule(root, "BottomRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f), 0f, 1016f, 1920f, 1f);
            Txt(root, "Build", "BUILD 0.1  //  CANYON HEAT", MenuFonts.LabelCondensed, 9f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                48f, 18f, 500f, 16f, 6f);

            Keycap(root, "ENTER", "SELECT", 1548f, 36f, 52f);
            Keycap(root, "ESC", "BACK", 1736f, 36f, 38f);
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
            Border(box.rectTransform, width, 22f, MenuTheme.Alpha(MenuTheme.A3, 0.9f));
            Txt(box.rectTransform, "KeyText", key, MenuFonts.Mono, 10f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Center,
                0f, 3f, width, 16f, 0f);
            Txt(root, "KeyAction_" + key, action, MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                x + width + 10f, y + 3f, 90f, 18f, 5f);
        }

        static void Border(Transform target, float width, float height, Color color)
        {
            UiFactory.Rule(target, "BorderTop", color, 0f, height - 1f, width, 1f);
            UiFactory.Rule(target, "BorderBottom", color, 0f, 0f, width, 1f);
            UiFactory.Rule(target, "BorderLeft", color, 0f, 0f, 1f, height);
            UiFactory.Rule(target, "BorderRight", color, width - 1f, 0f, 1f, height);
        }

        static Image TopRightCard(Transform root, string name, Color color, float top, float width, float height)
        {
            var card = UiFactory.Panel(root, name, color, 0f, 0f, 0f, 0f);
            var rt = card.rectTransform;
            rt.anchorMin = Vector2.one;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-48f, -top);
            rt.sizeDelta = new Vector2(width, height);
            return card;
        }

        MenuButton NavButton(Transform root, string name, string label, Vector2 position, Vector2 size, System.Action action)
        {
            var rt = UiFactory.AddRect(root, name, Vector2.zero, Vector2.zero, Vector2.zero, position, size);
            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            var text = Txt(rt, "Label", label, MenuFonts.LabelCondensed, 15f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                0f, 4f, size.x - 8f, 22f, 2f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f), size.x - 4f, 4f, 2f, 20f);
            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, null, null, marker, null, bg,
                MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), action);
            return button;
        }

        void RefreshPilot()
        {
            var pilot = MenuSession.Current;
            if (pilot == null) return;

            _pilotName.text = pilot.pilotName;
            _callsign.text = "// " + pilot.callsign;
            _aircraft.text = pilot.aircraftName + " / " + pilot.aircraftClass;
            _flowNumber.text = Mathf.Clamp(pilot.statBoost, 1, 5).ToString("00");

            SetBars(_speedBars, pilot.statSpeed);
            SetBars(_handlingBars, pilot.statTurn);
            SetBars(_driftBars, pilot.statBoost);

            _swatchA.color = pilot.liveryMain;
            _swatchB.color = pilot.liverySecondary;
            _swatchC.color = pilot.liveryAccent;
        }

        static void SetBars(Image[] bars, int value)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i] == null) continue;
                bars[i].color = i < value
                    ? MenuTheme.Alpha(MenuTheme.A6, 0.85f)
                    : MenuTheme.Alpha(MenuTheme.A3, 0.35f);
            }
        }

        static Image Img(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            return UiFactory.AddImage(parent, name, color,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h));
        }

        static Image Stripe(Transform parent, string name, Color color,
            float x, float y, float w, float h, float angle)
        {
            var img = Img(parent, name, color, x, y, w, h);
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            return img;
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

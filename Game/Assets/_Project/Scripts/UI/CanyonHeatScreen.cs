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

            // Left rail scrim over the 3D scene. Flat and opaque enough for small type.
            UiFactory.Panel(root, "Rail", MenuTheme.Alpha(MenuTheme.A1, 0.94f), 0f, 0f, 1360f, 0f);
            UiFactory.Rule(root, "RailEdge", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 558f, 0f, 1f, 1080f);

            BuildBrand(root);
            BuildRace(root);
            BuildLadder(root);
            BuildPairing(root);
            BuildNav(root);
            BuildMeta(root);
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
            Img(root, "Slash", MenuTheme.Solid(MenuTheme.B4), 48f, 900f, 12f, 92f);
            Txt(root, "Sora", "SORA", MenuFonts.Display, 92f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 70f, 928f, 430f, 100f, -2f);
            Txt(root, "Circuit", "CIRCUIT GP", MenuFonts.DisplaySemi, 28f, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left, 74f, 890f, 430f, 38f, 8f);
            Txt(root, "Kicker", "GRAND PRIX  //  SEASON 01  //  CANYON CIRCUIT", MenuFonts.BodyMedium, 9f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left, 48f, 864f, 468f, 16f, 5f);
        }

        void BuildRace(Transform root)
        {
            var rt = UiFactory.AddRect(root, "RaceButton", Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(48f, 668f), new Vector2(468f, 176f));

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0.88f), 0f, 0f, 0f, 0f);
            var left = Img(rt, "LeftBar", MenuTheme.Solid(MenuTheme.S2), 0f, 0f, 5f, 176f);
            var top = Img(rt, "TopBar", MenuTheme.Alpha(MenuTheme.S2, 0.85f), 0f, 174f, 468f, 1f);
            var bottom = Img(rt, "BottomBar", MenuTheme.Alpha(MenuTheme.S2, 0.45f), 0f, 0f, 468f, 1f);
            var right = Img(rt, "RightBar", MenuTheme.Alpha(MenuTheme.S2, 0.35f), 466f, 0f, 1f, 176f);

            Txt(rt, "Next", "NEXT HEAT  //  04", MenuFonts.BodySemi, 11f, MenuTheme.Alpha(MenuTheme.S2, 1f),
                TextAlignmentOptions.Left, 24f, 146f, 260f, 18f, 4f);
            Txt(rt, "Players", "2–4 PILOTS", MenuFonts.BodyMedium, 9f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Right, 280f, 146f, 160f, 18f, 3f);
            var label = Txt(rt, "Label", "RACE", MenuFonts.Display, 86f, MenuTheme.Alpha(MenuTheme.S2, 1f),
                TextAlignmentOptions.Left, 22f, 62f, 380f, 84f, -1f);
            Txt(rt, "Enter", "ENTER HEAT CONTROL", MenuFonts.BodySemi, 10f, MenuTheme.Alpha(MenuTheme.S2, 1f),
                TextAlignmentOptions.Left, 24f, 28f, 330f, 18f, 4f);
            Txt(rt, "Chev", "»", MenuFonts.Display, 38f, MenuTheme.Alpha(MenuTheme.S2, 1f),
                TextAlignmentOptions.Right, 380f, 48f, 60f, 40f, 0f);

            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f), 24f, 46f, 420f, 2f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 1f), 0f, 0f, 5f, 176f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, label, null, null, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.S2, 1f), MenuTheme.Alpha(MenuTheme.S2, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), () => Navigate(MenuNav.CharacterSelect));
            Focus.Add(button);
        }

        void BuildLadder(Transform root)
        {
            Txt(root, "LadderHead", "HEAT LADDER", MenuFonts.BodySemi, 12f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 48f, 640f, 220f, 18f, 3f);
            Txt(root, "LadderCols", "LANE / PILOT / AIRCRAFT / SPLIT", MenuFonts.BodyMedium, 8f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right, 300f, 642f, 216f, 16f, 3f);
            Rule(root, "LadderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 48f, 632f, 468f, 1f);

            var roster = MenuSession.Roster;
            int count = roster != null && roster.pilots != null ? roster.pilots.Length : 0;
            string[] splits = { "01:12.480", "+00.842", "+02.117", "+05.604" };
            for (int i = 0; i < 4; i++)
            {
                float y = 584f - i * 38f;
                bool focus = i == 0;
                var row = UiFactory.AddRect(root, "LadderRow" + i, Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(48f, y), new Vector2(468f, 36f));
                if (focus)
                {
                    UiFactory.Panel(row, "Focus", MenuTheme.Alpha(MenuTheme.S1, 0.82f), 0f, 0f, 0f, 0f);
                    Txt(row, "Chev", "»", MenuFonts.BodySemi, 14f, MenuTheme.Alpha(MenuTheme.S3, 1f),
                        TextAlignmentOptions.Left, -18f, 8f, 20f, 20f, 0f);
                }

                string lane = (i + 1).ToString("00");
                string name = "GHOST";
                string craft = "UNREGISTERED";
                if (i < count && roster.pilots[i] != null)
                {
                    name = roster.pilots[i].pilotName;
                    craft = roster.pilots[i].aircraftName;
                }

                Txt(row, "Lane", lane, MenuFonts.Mono, 11f,
                    focus ? MenuTheme.Alpha(MenuTheme.A6, 1f) : MenuTheme.Alpha(MenuTheme.A4, 1f),
                    TextAlignmentOptions.Left, 8f, 9f, 34f, 18f, 0f);
                Txt(row, "Who", name + "  //  " + craft, MenuFonts.BodySemi, 12f,
                    focus ? MenuTheme.Alpha(MenuTheme.A6, 1f) : MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left, 44f, 8f, 250f, 20f, 1f);
                Txt(row, "Split", splits[i], MenuFonts.Mono, 11f,
                    focus ? MenuTheme.Alpha(MenuTheme.A6, 1f) : MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Right, 292f, 9f, 100f, 18f, 0f);

                int flow = 5 - Mathf.Min(i, 2);
                Color32 flowColor = flow >= 5 ? MenuTheme.X3 : (flow == 4 ? MenuTheme.X2 : MenuTheme.X1);
                var pill = Img(row, "FlowBg", MenuTheme.Alpha(flowColor, 0.85f), 402f, 8f, 52f, 20f);
                Txt(row, "Flow", "FL" + flow, MenuFonts.Mono, 9f, MenuTheme.Alpha(MenuTheme.A1, 1f),
                    TextAlignmentOptions.Center, 402f, 10f, 52f, 16f, 0f);
            }
        }

        void BuildPairing(Transform root)
        {
            Txt(root, "PairTag", "CURRENT PAIRING", MenuFonts.BodySemi, 9f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left, 48f, 444f, 260f, 16f, 4f);
            Rule(root, "PairRule", MenuTheme.Alpha(MenuTheme.S1, 0.75f), 48f, 438f, 468f, 1f);

            _pilotName = Txt(root, "PilotName", "AKARI", MenuFonts.Display, 38f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 48f, 396f, 300f, 44f, -1f);
            _callsign = Txt(root, "Callsign", "// SUNLINE", MenuFonts.BodySemi, 9f, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left, 210f, 408f, 150f, 18f, 4f);
            _aircraft = Txt(root, "Aircraft", "KESTREL-07 / INTERCEPTOR", MenuFonts.BodyMedium, 10f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left, 48f, 374f, 300f, 18f, 2f);

            string[] labels = { "SPEED", "HANDLING", "DRIFT" };
            _speedBars = new Image[5];
            _handlingBars = new Image[5];
            _driftBars = new Image[5];
            for (int row = 0; row < 3; row++)
            {
                float y = 340f - row * 14f;
                Txt(root, labels[row], labels[row], MenuFonts.BodySemi, 8f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left, 48f, y, 70f, 12f, 2f);
                var bars = row == 0 ? _speedBars : row == 1 ? _handlingBars : _driftBars;
                for (int i = 0; i < 5; i++)
                    bars[i] = Img(root, labels[row] + "Bar" + i, MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                        124f + i * 34f, y + 2f, 28f, 6f);
            }

            _swatchA = Img(root, "SwatchA", MenuTheme.B4, 48f, 280f, 22f, 12f);
            _swatchB = Img(root, "SwatchB", MenuTheme.E2, 74f, 280f, 22f, 12f);
            _swatchC = Img(root, "SwatchC", MenuTheme.B3, 100f, 280f, 22f, 12f);

            Txt(root, "FlowTag", "FLOW STATE", MenuFonts.BodySemi, 9f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left, 392f, 350f, 120f, 14f, 4f);
            _flowNumber = Txt(root, "FlowNumber", "05", MenuFonts.Mono, 52f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 392f, 292f, 120f, 60f, 0f);
            Rule(root, "FlowLeft", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 380f, 292f, 1f, 74f);
        }

        void BuildNav(Transform root)
        {
            var items = new[]
            {
                ("GARAGE", MenuNav.Garage),
                ("PILOTS", MenuNav.CharacterSelect),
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
                    new Vector2(48f + i * 100f, 64f), new Vector2(100f, 28f), action);
                Focus.Add(button);
            }
        }

        void BuildMeta(Transform root)
        {
            // Player card, top-right. Children are local to the card so the copy and the
            // scrim can never drift apart again.
            var player = TopRightCard(root, "PlayerCard", MenuTheme.Alpha(MenuTheme.A1, 0.82f), 36f, 360f, 84f);
            var pRt = player.rectTransform;
            UiFactory.Rule(pRt, "TopRule", MenuTheme.Alpha(MenuTheme.A3, 0.6f), 0f, 83f, 360f, 1f);
            Img(pRt, "MarkBox", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 14f, 16f, 52f, 52f);
            Txt(pRt, "Mark", "D", MenuFonts.Display, 24f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Center, 14f, 26f, 52f, 32f, 0f);
            Txt(pRt, "PlayerTag", "PLAYER ID", MenuFonts.BodySemi, 8f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left, 80f, 52f, 180f, 14f, 4f);
            Txt(pRt, "PlayerName", "DORIME", MenuFonts.BodySemi, 14f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 80f, 28f, 200f, 22f, 3f);
            Txt(pRt, "PlayerLevel", "LV 12", MenuFonts.Mono, 11f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Right, 292f, 32f, 54f, 20f, 0f);

            // Season tag, directly under the player card.
            var season = TopRightCard(root, "SeasonCard", MenuTheme.Alpha(MenuTheme.A1, 0.86f), 146f, 360f, 128f);
            var sRt = season.rectTransform;
            UiFactory.Rule(sRt, "TopRule", MenuTheme.Alpha(MenuTheme.A3, 0.6f), 0f, 127f, 360f, 1f);
            Txt(sRt, "SeasonTag", "SEASON 01", MenuFonts.BodySemi, 8f, MenuTheme.Alpha(MenuTheme.S1, 1f),
                TextAlignmentOptions.Left, 14f, 102f, 140f, 14f, 4f);
            Txt(sRt, "SeasonName", "CANYON CIRCUIT", MenuFonts.BodySemi, 13f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left, 14f, 76f, 200f, 20f, 2f);
            Txt(sRt, "SeasonSub", "GRAND PRIX // 2026", MenuFonts.Mono, 9f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left, 14f, 56f, 220f, 16f, 0f);
            Img(sRt, "SeasonThumb", MenuTheme.Alpha(MenuTheme.G3, 0.65f), 262f, 34f, 84f, 60f);
            Img(sRt, "SeasonGround", MenuTheme.F3, 262f, 34f, 84f, 26f);
            UiFactory.Rule(sRt, "ThumbEdge", MenuTheme.Alpha(MenuTheme.A6, 0.16f), 262f, 93f, 84f, 1f);

            // Bottom bar.
            UiFactory.Panel(root, "BottomBar", MenuTheme.Alpha(MenuTheme.A1, 0.96f), 0f, 0f, 0f, 1024f);
            Rule(root, "BottomRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 0f, 1024f, 1920f, 1f);
            Txt(root, "Build", "BUILD 0.1  //  CANYON HEAT", MenuFonts.BodyMedium, 8f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left, 48f, 18f, 500f, 16f, 4f);
            Txt(root, "Keys", "ENTER  SELECT        ESC  BACK", MenuFonts.Mono, 9f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right, 1300f, 18f, 572f, 16f, 0f);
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
            var text = Txt(rt, "Label", label, MenuFonts.BodySemi, 9f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left, 0f, 6f, size.x - 8f, 18f, 1f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f), size.x - 4f, 5f, 2f, 18f);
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

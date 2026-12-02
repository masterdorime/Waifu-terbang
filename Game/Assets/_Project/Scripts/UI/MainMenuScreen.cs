using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// One mark, one verb. RACE is the only large element; every other route is a quiet index row.
    /// </summary>
    public class MainMenuScreen : MenuScreen
    {
        TMP_Text _pilotName;
        TMP_Text _callsign;
        TMP_Text _aircraftLine;
        TMP_Text _statsLine;
        TMP_Text _number;
        Image _swatchA;
        Image _swatchB;
        Image _swatchC;

        protected override void Build()
        {
            var root = transform;

            // Legibility scrim over the diorama, dithered so it belongs to the PSX renderer.
            UiFactory.HorizontalFade(root, "Scrim", MenuTheme.A1, 0.86f, 0.0f, 0f, 0f, 720f, 0f);
            var ditherRect = UiFactory.AddRect(root, "ScrimDither",
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1920f, 1080f));
            var dither = ditherRect.gameObject.AddComponent<RawImage>();
            dither.texture = UiFactory.DitherTexture;
            dither.color = MenuTheme.Alpha(MenuTheme.A1, 0.07f);
            dither.raycastTarget = false;
            dither.uvRect = new Rect(0f, 0f, 960f, 540f);

            BuildFrame(root);
            BuildWordmark(root);
            BuildPrimary(root);
            BuildSecondary(root);
            BuildPairing(root);
            BuildMeta(root);

            RefreshPilot();
        }

        protected override void OnScreenReady()
        {
            RefreshPilot();
        }

        protected override void OnHorizontal(int direction)
        {
            if (Focus.Index == 0 && direction > 0) Focus.SetIndex(1);
            else if (Focus.Index > 0 && direction < 0) Focus.SetIndex(0);
        }

        protected override void OnBack()
        {
            ShowToast("QUIT IS THE EXIT ROUTE");
        }

        void BuildFrame(Transform root)
        {
            Color frame = MenuTheme.Alpha(MenuTheme.A3, 0.55f);
            Color soft = MenuTheme.Alpha(MenuTheme.A3, 0.28f);

            UiFactory.Rule(root, "TopRule", frame, 72f, 1016f, 1776f, 1f);
            UiFactory.Rule(root, "BottomRule", frame, 72f, 64f, 1776f, 1f);
            UiFactory.Rule(root, "LeftRule", soft, 72f, 64f, 1f, 952f);
            UiFactory.Rule(root, "RightRule", soft, 1848f, 64f, 1f, 952f);
            UiFactory.Rule(root, "ColumnRule", soft, 1190f, 64f, 1f, 952f);

            UiFactory.Corners(root, 72f, 64f, 1848f, 1016f, 26f, 1.5f, MenuTheme.Alpha(MenuTheme.A3, 0.8f));

            UiFactory.AddText(root, "SectionTag", "01 / 06",
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A3, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1090f, 952f), new Vector2(100f, 30f), 2f);

            // Vertical title strip along the outer edge — industrial print cue.
            var vertical = UiFactory.AddText(root, "EdgeTitle", "SORA CIRCUIT GRAND PRIX  //  2026",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A3, 0.65f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1888f, 118f), new Vector2(480f, 14f), 5f);
            vertical.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
        }

        void BuildWordmark(Transform root)
        {
            Img(root, "BrandBar", MenuTheme.Solid(MenuTheme.B4), 52f, 790f, 4f, 130f);

            UiFactory.AddText(root, "Kicker", "GRAND PRIX  //  FLIGHT DIVISION",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.85f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 958f), new Vector2(520f, 16f), 7f);

            UiFactory.AddText(root, "Wordmark", "SORA",
                MenuFonts.Display, MenuTheme.TypeDisplay, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(66f, 812f), new Vector2(720f, 150f), -2f);

            UiFactory.AddText(root, "WordmarkSub", "CIRCUIT GP",
                MenuFonts.DisplaySemi, MenuTheme.TypeH2, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 764f), new Vector2(560f, 46f), 10f);

            UiFactory.Rule(root, "WordmarkRule", MenuTheme.Alpha(MenuTheme.A3, 0.75f), 74f, 748f, 520f, 1f);
        }

        void BuildPrimary(Transform root)
        {
            var rt = UiFactory.AddRect(root, "RaceButton",
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 588f), new Vector2(600f, 150f));

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f), 0f, 44f, 5f, 58f, new Vector2(0f, 0.5f));
            var label = UiFactory.AddText(rt, "Label", "RACE",
                MenuFonts.Display, 96f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(26f, 26f), new Vector2(430f, 112f), -1f);
            var prefix = UiFactory.AddText(rt, "Prefix", "01  //  PRIMARY",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.8f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(28f, 126f), new Vector2(260f, 14f), 5f);
            var suffix = UiFactory.AddText(rt, "Suffix", "ENTER",
                MenuFonts.BodySemi, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.7f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(430f, 40f), new Vector2(140f, 16f), 4f);
            var underline = Img(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f), 26f, 16f, 484f, 2f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, label, prefix, suffix, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A6, 1f), MenuTheme.Alpha(MenuTheme.S2, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), () => Navigate(MenuNav.CharacterSelect));
            Focus.Add(button);
        }

        void BuildSecondary(Transform root)
        {
            float x = 1548f;
            float top = 940f;

            UiFactory.AddText(root, "RoutesTag", "SECONDARY ROUTES",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A3, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, top + 10f), new Vector2(300f, 14f), 5f);

            UiFactory.Rule(root, "RoutesRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), x, top, 300f, 1f);

            AddRoute(root, x, top - 46f, "02", "PILOT", MenuNav.CharacterSelect);
            AddRoute(root, x, top - 92f, "03", "GARAGE", MenuNav.Garage);
            AddRoute(root, x, top - 138f, "04", "RESULTS", MenuNav.Results);
            AddRoute(root, x, top - 184f, "05", "OPTIONS", null);
            AddRoute(root, x, top - 230f, "06", "QUIT", null, Quit);
        }

        void AddRoute(Transform root, float x, float y, string index, string label,
            string scene, System.Action action = null)
        {
            var rt = UiFactory.AddRect(root, label + "Button",
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(300f, 40f));

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            var number = UiFactory.AddText(rt, "Index", index,
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A3, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(0f, 12f), new Vector2(40f, 16f), 3f);
            var text = UiFactory.AddText(rt, "Label", label,
                MenuFonts.BodySemi, 15f, MenuTheme.Alpha(MenuTheme.A3, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(0f, 8f), new Vector2(270f, 24f), 3f);
            var marker = Img(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f), 294f, 8f, 3f, 24f);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, number, null, marker, null, bg,
                MenuTheme.Alpha(MenuTheme.A3, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f),
                action ?? (() =>
                {
                    if (scene == null) ShowToast(label + "  //  NOT YET WIRED");
                    else Navigate(scene);
                }));
            Focus.Add(button);
        }

        void BuildPairing(Transform root)
        {
            float x = 72f;
            float y = 96f;

            // Full-width lower third; the canyon is too warm for small type to sit on directly.
            UiFactory.Panel(root, "PairingScrim", MenuTheme.Alpha(MenuTheme.A1, 0.60f),
                0f, 0f, 0f, 800f);
            UiFactory.Rule(root, "LowerThirdEdge", MenuTheme.Alpha(MenuTheme.B4, 0.9f), 0f, 280f, 1920f, 2f);

            UiFactory.AddText(root, "PairingTag", "CURRENT PAIRING",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.85f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y + 172f), new Vector2(300f, 14f), 6f);

            UiFactory.Rule(root, "PairingRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), x, y + 162f, 620f, 1f);

            _pilotName = UiFactory.AddText(root, "PilotName", string.Empty,
                MenuFonts.DisplaySemi, MenuTheme.TypeH2, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y + 112f), new Vector2(420f, 48f), 2f);

            _callsign = UiFactory.AddText(root, "Callsign", string.Empty,
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x + 250f, y + 128f), new Vector2(240f, 16f), 5f);

            _aircraftLine = UiFactory.AddText(root, "AircraftLine", string.Empty,
                MenuFonts.BodyMedium, 15f, MenuTheme.Alpha(MenuTheme.A6, 0.9f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y + 86f), new Vector2(560f, 22f), 2f);

            _statsLine = UiFactory.AddText(root, "StatsLine", string.Empty,
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.9f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y + 60f), new Vector2(420f, 16f), 4f);

            _swatchA = Img(root, "SwatchA", MenuTheme.B4, x, y + 22f, 22f, 22f);
            _swatchB = Img(root, "SwatchB", MenuTheme.B3, x + 28f, y + 22f, 22f, 22f);
            _swatchC = Img(root, "SwatchC", MenuTheme.S2, x + 56f, y + 22f, 22f, 22f);

            UiFactory.AddText(root, "PairingHint", "PILOT ROUTE  //  02",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.75f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x + 104f, y + 25f), new Vector2(260f, 16f), 5f);

            _number = UiFactory.AddText(root, "PilotNumber", string.Empty,
                MenuFonts.Display, 58f, MenuTheme.Alpha(MenuTheme.A6, 0.45f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x + 520f, y + 104f), new Vector2(100f, 60f), 0f);
        }

        void BuildMeta(Transform root)
        {
            UiFactory.AddText(root, "Build", "BUILD 0.1  //  MENU SHELL",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.9f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1548f, 104f), new Vector2(300f, 14f), 4f);

            UiFactory.AddText(root, "Controls", "UP/DN  NAVIGATE   ENTER  CONFIRM   ESC  BACK",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.9f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1548f, 84f), new Vector2(300f, 14f), 3f);
        }

        void RefreshPilot()
        {
            var pilot = MenuSession.Current;
            if (pilot == null) return;

            _pilotName.text = pilot.pilotName;
            _callsign.text = "//  " + pilot.callsign;
            _aircraftLine.text = pilot.aircraftName + "  //  " + pilot.aircraftClass;
            _statsLine.text = "SPD " + pilot.statSpeed + "    TRN " + pilot.statTurn + "    BST " + pilot.statBoost;
            _number.text = pilot.number;

            _swatchA.color = pilot.liveryMain;
            _swatchB.color = pilot.liverySecondary;
            _swatchC.color = pilot.liveryAccent;

            if (backdrop != null)
                backdrop.SetPilot(pilot);
        }

        static Image Img(Transform parent, string name, Color color,
            float x, float y, float width, float height, Vector2? pivot = null)
        {
            return UiFactory.AddImage(parent, name, color,
                Vector2.zero, Vector2.zero, pivot ?? Vector2.zero,
                new Vector2(x, y), new Vector2(width, height));
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

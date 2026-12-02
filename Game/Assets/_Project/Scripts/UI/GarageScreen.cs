using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Hangar presentation: aircraft at three-quarter angle, pilot at the nose,
    /// livery and drift chips along the left edge.
    /// </summary>
    public class GarageScreen : MenuScreen
    {
        TMP_Text _aircraftName;
        TMP_Text _pilotName;
        TMP_Text _classLine;
        TMP_Text _driftProfile;
        TMP_Text _driftLine;
        Image _swatchA;
        Image _swatchB;
        Image _swatchC;
        TMP_Text _speedChip;
        TMP_Text _turnChip;
        TMP_Text _boostChip;

        protected override void Build()
        {
            var root = transform;

            UiFactory.HorizontalFade(root, "Scrim", MenuTheme.A1, 0.82f, 0.0f, 0f, 0f, 720f, 0f);
            var ditherRect = UiFactory.AddRect(root, "ScrimDither",
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1920f, 1080f));
            var dither = ditherRect.gameObject.AddComponent<RawImage>();
            dither.texture = UiFactory.DitherTexture;
            dither.color = MenuTheme.Alpha(MenuTheme.A1, 0.07f);
            dither.raycastTarget = false;
            dither.uvRect = new Rect(0f, 0f, 960f, 540f);

            BuildFrame(root);
            BuildIdentity(root);
            BuildChips(root);
            BuildActions(root);
        }

        protected override void OnScreenReady()
        {
            RefreshPilot();
        }

        protected override void OnBack()
        {
            Navigate(MenuNav.MainMenu);
        }

        void BuildFrame(Transform root)
        {
            Color frame = MenuTheme.Alpha(MenuTheme.A3, 0.55f);
            Color soft = MenuTheme.Alpha(MenuTheme.A3, 0.28f);

            UiFactory.Rule(root, "TopRule", frame, 72f, 1016f, 1776f, 1f);
            UiFactory.Rule(root, "BottomRule", frame, 72f, 64f, 1776f, 1f);
            UiFactory.Rule(root, "LeftRule", soft, 72f, 64f, 1f, 952f);
            UiFactory.Rule(root, "RightRule", soft, 1848f, 64f, 1f, 952f);
            UiFactory.Rule(root, "ColumnRule", soft, 1040f, 64f, 1f, 952f);
            UiFactory.Corners(root, 72f, 64f, 1848f, 1016f, 26f, 1.5f, MenuTheme.Alpha(MenuTheme.A3, 0.8f));

            UiFactory.AddText(root, "ScreenTag", "HANGAR  //  BAY 03",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 958f), new Vector2(500f, 16f), 7f);

            UiFactory.AddText(root, "SectionTag", "03 / 04",
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A5, 0.9f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(920f, 952f), new Vector2(120f, 30f), 2f);
        }

        void BuildIdentity(Transform root)
        {
            _aircraftName = UiFactory.AddText(root, "AircraftName", string.Empty,
                MenuFonts.Display, 72f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(66f, 790f), new Vector2(860f, 92f), -1f);

            _pilotName = UiFactory.AddText(root, "PilotName", string.Empty,
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 748f), new Vector2(700f, 36f), 5f);

            _classLine = UiFactory.AddText(root, "ClassLine", string.Empty,
                MenuFonts.BodyMedium, MenuTheme.TypeSmall, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 718f), new Vector2(700f, 20f), 4f);

            UiFactory.Rule(root, "IdentityRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 72f, 690f, 900f, 1f);

            UiFactory.AddText(root, "LiveryTag", "LIVERY",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 646f), new Vector2(200f, 14f), 6f);

            _swatchA = UiFactory.AddImage(root, "SwatchA", MenuTheme.B4,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 604f), new Vector2(54f, 30f));
            _swatchB = UiFactory.AddImage(root, "SwatchB", MenuTheme.B3,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(132f, 604f), new Vector2(54f, 30f));
            _swatchC = UiFactory.AddImage(root, "SwatchC", MenuTheme.S2,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(192f, 604f), new Vector2(54f, 30f));

            UiFactory.AddText(root, "LiveryCode", "01  //  FACTORY",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.85f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(260f, 612f), new Vector2(240f, 14f), 5f);

            UiFactory.AddText(root, "DriftTag", "DRIFT PROFILE",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 548f), new Vector2(300f, 14f), 6f);

            _driftProfile = UiFactory.AddText(root, "DriftProfile", string.Empty,
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 502f), new Vector2(820f, 36f), 3f);

            _driftLine = UiFactory.AddText(root, "DriftLine", string.Empty,
                MenuFonts.Body, 18f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 462f), new Vector2(820f, 28f), 1f, true);
        }

        void BuildChips(Transform root)
        {
            UiFactory.AddText(root, "ChipsTag", "DRIFT-PROFILE CHIPS",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 394f), new Vector2(400f, 14f), 6f);

            _speedChip = Chip(root, "SpeedChip", "SPD", 72f);
            _turnChip = Chip(root, "TurnChip", "TRN", 242f);
            _boostChip = Chip(root, "BoostChip", "BST", 412f);
        }

        TMP_Text Chip(Transform root, string name, string label, float x)
        {
            UiFactory.AddImage(root, name + "Bg", MenuTheme.Alpha(MenuTheme.A2, 0.7f),
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, 342f), new Vector2(154f, 40f));
            UiFactory.Rule(root, name + "Edge", MenuTheme.Alpha(MenuTheme.A3, 0.9f), x, 342f, 154f, 1f);

            UiFactory.AddText(root, name + "Label", label,
                MenuFonts.BodySemi, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x + 10f, 356f), new Vector2(50f, 14f), 4f);

            return UiFactory.AddText(root, name + "Value", string.Empty,
                MenuFonts.DisplaySemi, 24f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x + 60f, 351f), new Vector2(84f, 26f), 2f);
        }

        void BuildActions(Transform root)
        {
            var pilot = MenuButtonFactory.Primary(root, "Pilot", "PILOT",
                "02  //  CHANGE PAIRING", "SELECT", new Vector2(72f, 180f), new Vector2(500f, 100f),
                () => Navigate(MenuNav.CharacterSelect));
            Focus.Add(pilot);

            var back = MenuButtonFactory.Route(root, "Back", "MAIN MENU",
                "ESC", new Vector2(72f, 140f), new Vector2(260f, 32f),
                () => Navigate(MenuNav.MainMenu));
            Focus.Add(back);

            UiFactory.AddText(root, "Controls", "UP/DN  NAVIGATE    ENTER  SELECT    ESC  BACK",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.85f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1548f, 84f), new Vector2(300f, 14f), 3f);
        }

        void RefreshPilot()
        {
            var pilot = MenuSession.Current;
            if (pilot == null) return;

            _aircraftName.text = pilot.aircraftName;
            _pilotName.text = "PILOT  //  " + pilot.pilotName + "  " + pilot.callsign;
            _classLine.text = pilot.aircraftClass + "  //  UNIT " + pilot.number;
            _driftProfile.text = pilot.driftProfile;
            _driftLine.text = pilot.bio;

            _swatchA.color = pilot.liveryMain;
            _swatchB.color = pilot.liverySecondary;
            _swatchC.color = pilot.liveryAccent;

            _speedChip.text = pilot.statSpeed.ToString("00");
            _turnChip.text = pilot.statTurn.ToString("00");
            _boostChip.text = pilot.statBoost.ToString("00");

            if (backdrop != null)
                backdrop.SetPilot(pilot);
        }
    }
}

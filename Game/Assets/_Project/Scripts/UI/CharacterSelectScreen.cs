using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Full-height pilot + aircraft, a roster strip, and a compact drift dossier.
    /// Left/Right changes the pairing; Up/Down moves between DEPLOY and BACK.
    /// </summary>
    public class CharacterSelectScreen : MenuScreen
    {
        readonly Image[,] _statBlocks = new Image[3, 5];
        readonly Image[] _cardRules = new Image[4];
        readonly TMP_Text[] _cardNames = new TMP_Text[4];

        TMP_Text _pilotName;
        TMP_Text _callsign;
        TMP_Text _aircraftName;
        TMP_Text _aircraftClass;
        TMP_Text _number;
        TMP_Text _driftProfile;
        TMP_Text _ultimate;
        TMP_Text _selectionIndex;

        protected override void Build()
        {
            var root = transform;

            UiFactory.HorizontalFade(root, "Scrim", MenuTheme.A1, 0.88f, 0.0f, 0f, 0f, 720f, 0f);
            var ditherRect = UiFactory.AddRect(root, "ScrimDither",
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1920f, 1080f));
            var dither = ditherRect.gameObject.AddComponent<RawImage>();
            dither.texture = UiFactory.DitherTexture;
            dither.color = MenuTheme.Alpha(MenuTheme.A1, 0.07f);
            dither.raycastTarget = false;
            dither.uvRect = new Rect(0f, 0f, 960f, 540f);

            BuildFrame(root);
            BuildIdentity(root);
            BuildStats(root);
            BuildRoster(root);
            BuildActions(root);
        }

        protected override void OnScreenReady()
        {
            RefreshPilot();
        }

        protected override void OnHorizontal(int direction)
        {
            MenuSession.Cycle(direction);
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
            UiFactory.Rule(root, "ColumnRule", soft, 1160f, 64f, 1f, 952f);
            UiFactory.Corners(root, 72f, 64f, 1848f, 1016f, 26f, 1.5f, MenuTheme.Alpha(MenuTheme.A3, 0.8f));

            UiFactory.AddText(root, "SectionTag", "02 / 03",
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A5, 0.9f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1040f, 952f), new Vector2(120f, 30f), 2f);

            UiFactory.AddText(root, "ScreenTag", "SELECT PILOT",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 958f), new Vector2(400f, 16f), 7f);
        }

        void BuildIdentity(Transform root)
        {
            _selectionIndex = UiFactory.AddText(root, "SelectionIndex", "01 / 03",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 880f), new Vector2(300f, 16f), 6f);

            _pilotName = UiFactory.AddText(root, "PilotName", string.Empty,
                MenuFonts.Display, MenuTheme.TypeH1, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(66f, 790f), new Vector2(620f, 82f), -1f);

            _callsign = UiFactory.AddText(root, "Callsign", string.Empty,
                MenuFonts.BodySemi, MenuTheme.TypeSmall, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 762f), new Vector2(360f, 18f), 5f);

            _aircraftName = UiFactory.AddText(root, "AircraftName", string.Empty,
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 712f), new Vector2(540f, 34f), 2f);

            _aircraftClass = UiFactory.AddText(root, "AircraftClass", string.Empty,
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 690f), new Vector2(400f, 16f), 5f);

            _number = UiFactory.AddText(root, "Number", string.Empty,
                MenuFonts.Display, 86f, MenuTheme.Alpha(MenuTheme.A3, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(520f, 780f), new Vector2(120f, 94f), 0f);

            UiFactory.Rule(root, "IdentityRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 72f, 668f, 1040f, 1f);
        }

        void BuildStats(Transform root)
        {
            float x = 72f;
            float y = 604f;

            UiFactory.AddText(root, "StatsTag", "FLIGHT DOSSIER",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(300f, 14f), 6f);

            string[] labels = { "SPD", "TRN", "BST" };
            for (int row = 0; row < 3; row++)
            {
                float ry = y - 44f - row * 34f;
                UiFactory.AddText(root, labels[row] + "Label", labels[row],
                    MenuFonts.BodySemi, MenuTheme.TypeSmall, MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x, ry), new Vector2(46f, 18f), 4f);

                for (int block = 0; block < 5; block++)
                {
                    _statBlocks[row, block] = UiFactory.AddImage(root,
                        labels[row] + "Block" + block,
                        MenuTheme.Alpha(MenuTheme.A4, 0.45f),
                        Vector2.zero, Vector2.zero, Vector2.zero,
                        new Vector2(x + 62f + block * 40f, ry + 2f),
                        new Vector2(30f, 12f));
                }
            }

            _driftProfile = UiFactory.AddText(root, "DriftProfile", string.Empty,
                MenuFonts.Body, 19f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, 430f), new Vector2(620f, 64f), 1f, true);

            UiFactory.AddText(root, "UltimateTag", "ULTIMATE  //",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, 390f), new Vector2(300f, 14f), 5f);

            _ultimate = UiFactory.AddText(root, "Ultimate", string.Empty,
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, 350f), new Vector2(620f, 34f), 4f);
        }

        void BuildRoster(Transform root)
        {
            var roster = MenuSession.Roster;
            int count = roster != null && roster.pilots != null ? roster.pilots.Length : 0;

            UiFactory.AddText(root, "RosterTag", "ROSTER  //  LEFT/RIGHT",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.95f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 318f), new Vector2(400f, 14f), 6f);

            for (int i = 0; i < count && i < _cardRules.Length; i++)
            {
                var pilot = roster.pilots[i];
                float x = 72f + i * 236f;
                float y = 188f;

                var card = UiFactory.AddImage(root, "Card" + i, MenuTheme.Alpha(MenuTheme.A2, 0.55f),
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x, y), new Vector2(220f, 116f));

                var rule = UiFactory.AddImage(root, "CardRule" + i, MenuTheme.Alpha(MenuTheme.S2, 0.2f),
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x, y + 114f), new Vector2(220f, 2f));
                _cardRules[i] = rule;

                UiFactory.AddText(root, "CardIndex" + i, pilot.number,
                    MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x + 12f, y + 82f), new Vector2(40f, 14f), 3f);

                _cardNames[i] = UiFactory.AddText(root, "CardName" + i, pilot.pilotName,
                    MenuFonts.DisplaySemi, 24f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                    TextAlignmentOptions.Left,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x + 12f, y + 46f), new Vector2(196f, 30f), 2f);

                UiFactory.AddText(root, "CardAircraft" + i, pilot.aircraftName,
                    MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.9f),
                    TextAlignmentOptions.Left,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x + 12f, y + 28f), new Vector2(196f, 14f), 2f);

                UiFactory.AddImage(root, "CardSwatchA" + i, pilot.liveryMain,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x + 12f, y + 10f), new Vector2(18f, 12f));
                UiFactory.AddImage(root, "CardSwatchB" + i, pilot.liverySecondary,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x + 34f, y + 10f), new Vector2(18f, 12f));
                UiFactory.AddImage(root, "CardSwatchC" + i, pilot.liveryAccent,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(x + 56f, y + 10f), new Vector2(18f, 12f));
            }
        }

        void BuildActions(Transform root)
        {
            var deploy = MenuButtonFactory.Primary(root, "Deploy", "DEPLOY",
                "ENTER  //  LAUNCH", "FLY", new Vector2(72f, 54f), new Vector2(480f, 84f),
                () => Navigate(MenuNav.Race));
            Focus.Add(deploy);

            var back = MenuButtonFactory.Route(root, "Back", "BACK",
                "ESC", new Vector2(72f, 18f), new Vector2(220f, 30f),
                () => Navigate(MenuNav.MainMenu));
            Focus.Add(back);

            UiFactory.AddText(root, "Controls", "LEFT/RIGHT  CHANGE PILOT    ENTER  DEPLOY    ESC  BACK",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.85f),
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
            _aircraftName.text = pilot.aircraftName;
            _aircraftClass.text = pilot.aircraftClass;
            _number.text = pilot.number;
            _driftProfile.text = "\"" + pilot.driftProfile + "\"";
            _ultimate.text = pilot.ultimateName;
            _selectionIndex.text = (MenuSession.SelectedIndex + 1).ToString("00") + " / " +
                                   MenuSession.PilotCount.ToString("00");

            SetStatRow(0, pilot.statSpeed);
            SetStatRow(1, pilot.statTurn);
            SetStatRow(2, pilot.statBoost);

            for (int i = 0; i < _cardRules.Length; i++)
            {
                if (_cardRules[i] == null) continue;
                bool selected = i == MenuSession.SelectedIndex;
                _cardRules[i].color = selected
                    ? MenuTheme.Alpha(MenuTheme.S2, 1f)
                    : MenuTheme.Alpha(MenuTheme.A4, 0.45f);

                if (_cardNames[i] != null)
                    _cardNames[i].color = selected
                        ? MenuTheme.Alpha(MenuTheme.A6, 1f)
                        : MenuTheme.Alpha(MenuTheme.A5, 0.65f);
            }

            if (backdrop != null)
                backdrop.SetPilot(pilot);
        }

        void SetStatRow(int row, int value)
        {
            for (int block = 0; block < 5; block++)
            {
                if (_statBlocks[row, block] == null) continue;
                _statBlocks[row, block].color = block < value
                    ? MenuTheme.Alpha(MenuTheme.A5, 0.95f)
                    : MenuTheme.Alpha(MenuTheme.A4, 0.45f);
            }
        }
    }
}

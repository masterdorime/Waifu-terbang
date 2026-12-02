using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Podium composition + gap column. Race data does not exist yet, so the classification
    /// is explicitly marked SAMPLE; the current pairing wins the sample run.
    /// </summary>
    public class ResultsScreen : MenuScreen
    {
        const int RowCount = 4;

        readonly TMP_Text[] _rowNames = new TMP_Text[RowCount];
        readonly TMP_Text[] _rowGaps = new TMP_Text[RowCount];
        readonly TMP_Text[] _rowLaps = new TMP_Text[RowCount];
        readonly TMP_Text[] _rowFlows = new TMP_Text[RowCount];
        readonly TMP_Text[] _rowPositions = new TMP_Text[RowCount];

        TMP_Text _winnerName;
        TMP_Text _winnerAircraft;
        TMP_Text _winnerCallsign;

        static readonly string[] Gaps = { "LEADER", "+00.842", "+02.117", "+05.604" };
        static readonly string[] Laps = { "01:12.480", "01:13.210", "01:14.006", "01:15.902" };
        static readonly string[] Flows = { "05", "04", "04", "03" };

        protected override void Build()
        {
            var root = transform;

            UiFactory.HorizontalFade(root, "Scrim", MenuTheme.A1, 0.86f, 0.0f, 0f, 0f, 720f, 0f);
            var ditherRect = UiFactory.AddRect(root, "ScrimDither",
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1920f, 1080f));
            var dither = ditherRect.gameObject.AddComponent<RawImage>();
            dither.texture = UiFactory.DitherTexture;
            dither.color = MenuTheme.Alpha(MenuTheme.A1, 0.07f);
            dither.raycastTarget = false;
            dither.uvRect = new Rect(0f, 0f, 960f, 540f);

            // Results are data-heavy: a neutral board keeps the table off the canyon colours.
            UiFactory.Panel(root, "ResultsBoard", MenuTheme.Solid(MenuTheme.A1), 0f, 0f, 880f, 0f);
            UiFactory.Rule(root, "BoardEdge", MenuTheme.Alpha(MenuTheme.B4, 0.65f), 1040f, 0f, 2f, 1080f);

            BuildFrame(root);
            BuildWinner(root);
            BuildTable(root);
            BuildActions(root);
        }

        protected override void OnScreenReady()
        {
            RefreshResults();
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

            UiFactory.AddText(root, "ScreenTag", "RESULTS  //  SAMPLE RUN",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.85f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 958f), new Vector2(500f, 16f), 7f);

            UiFactory.AddText(root, "SectionTag", "04 / 04",
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A5, 0.9f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(920f, 952f), new Vector2(120f, 30f), 2f);
        }

        void BuildWinner(Transform root)
        {
            UiFactory.AddText(root, "WinnerTag", "WINNER  //  CANYON CIRCUIT",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(72f, 888f), new Vector2(400f, 14f), 6f);

            _winnerName = UiFactory.AddText(root, "WinnerName", string.Empty,
                MenuFonts.Display, 86f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(66f, 806f), new Vector2(700f, 96f), -1f);

            _winnerCallsign = UiFactory.AddText(root, "WinnerCallsign", string.Empty,
                MenuFonts.BodySemi, MenuTheme.TypeSmall, MenuTheme.Alpha(MenuTheme.B4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 780f), new Vector2(500f, 18f), 5f);

            _winnerAircraft = UiFactory.AddText(root, "WinnerAircraft", string.Empty,
                MenuFonts.DisplaySemi, MenuTheme.TypeH3, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 734f), new Vector2(700f, 34f), 3f);

            UiFactory.AddText(root, "BestLapTag", "BEST LAP",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 688f), new Vector2(160f, 14f), 5f);
            UiFactory.AddText(root, "BestLap", "01:12.480",
                MenuFonts.DisplaySemi, 32f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(74f, 652f), new Vector2(260f, 34f), 2f);

            UiFactory.AddText(root, "PeakFlowTag", "PEAK FLOW",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(360f, 688f), new Vector2(160f, 14f), 5f);
            UiFactory.AddText(root, "PeakFlow", "05  //  OVERDRIVE",
                MenuFonts.DisplaySemi, 32f, MenuTheme.Alpha(MenuTheme.X1, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(360f, 652f), new Vector2(360f, 34f), 3f);
        }

        void BuildTable(Transform root)
        {
            float x = 72f;
            float headerY = 576f;

            UiFactory.AddText(root, "TableTag", "CLASSIFICATION",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A6, 0.85f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, headerY + 26f), new Vector2(400f, 14f), 6f);

            Header(root, "PosHead", "POS", x + 0f, headerY);
            Header(root, "PilotHead", "PILOT", x + 64f, headerY);
            Header(root, "GapHead", "GAP", x + 330f, headerY);
            Header(root, "LapHead", "BEST LAP", x + 500f, headerY);
            Header(root, "FlowHead", "FLOW", x + 720f, headerY);

            UiFactory.Rule(root, "TableRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), x, headerY - 6f, 900f, 1f);

            for (int i = 0; i < RowCount; i++)
            {
                float y = headerY - 48f - i * 42f;

                _rowPositions[i] = Cell(root, "Pos" + i, (i + 1).ToString("00"),
                    x + 0f, y, 40f, MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.TypeSmall);
                _rowNames[i] = Cell(root, "Pilot" + i, string.Empty,
                    x + 64f, y, 250f, MenuTheme.Alpha(MenuTheme.A6, 1f), 18f);
                _rowGaps[i] = Cell(root, "Gap" + i, Gaps[i],
                    x + 330f, y, 150f, MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.TypeSmall);
                _rowLaps[i] = Cell(root, "Lap" + i, Laps[i],
                    x + 500f, y, 200f, MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.TypeSmall);
                _rowFlows[i] = Cell(root, "Flow" + i, Flows[i],
                    x + 720f, y, 80f, MenuTheme.Alpha(MenuTheme.X1, 1f), MenuTheme.TypeSmall);

                if (i == 0)
                    UiFactory.Rule(root, "WinnerRule", MenuTheme.Alpha(MenuTheme.B4, 0.9f), x, y - 8f, 900f, 2f);
                else
                    UiFactory.Rule(root, "RowRule" + i, MenuTheme.Alpha(MenuTheme.A3, 0.3f), x, y - 8f, 900f, 1f);
            }
        }

        TMP_Text Header(Transform root, string name, string text, float x, float y)
        {
            return UiFactory.AddText(root, name, text,
                MenuFonts.BodySemi, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.85f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(140f, 14f), 4f);
        }

        TMP_Text Cell(Transform root, string name, string text, float x, float y,
            float width, Color color, float size)
        {
            return UiFactory.AddText(root, name, text,
                MenuFonts.BodySemi, size, color,
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(width, 24f), 2f);
        }

        void BuildActions(Transform root)
        {
            var rematch = MenuButtonFactory.Primary(root, "Rematch", "REMATCH",
                "ENTER  //  RUN IT BACK", "RACE", new Vector2(72f, 140f), new Vector2(480f, 78f),
                () => Navigate(MenuNav.CharacterSelect));
            Focus.Add(rematch);

            var menu = MenuButtonFactory.Route(root, "MainMenu", "MAIN MENU",
                "ESC", new Vector2(72f, 100f), new Vector2(240f, 30f),
                () => Navigate(MenuNav.MainMenu));
            Focus.Add(menu);

            UiFactory.AddText(root, "Controls", "UP/DN  NAVIGATE    ENTER  SELECT    ESC  BACK",
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A5, 0.85f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(1548f, 84f), new Vector2(300f, 14f), 3f);
        }

        void RefreshResults()
        {
            var winner = MenuSession.Current;
            if (winner == null) return;

            _winnerName.text = winner.pilotName;
            _winnerCallsign.text = "//  " + winner.callsign;
            _winnerAircraft.text = winner.aircraftName + "  //  " + winner.aircraftClass;

            // Sample classification starts with the current pairing, then the rest of the roster.
            for (int i = 0; i < RowCount; i++)
            {
                PilotDefinition pilot = null;
                if (i < MenuSession.PilotCount)
                    pilot = MenuSession.At((MenuSession.SelectedIndex + i) % MenuSession.PilotCount);

                if (pilot != null)
                {
                    _rowNames[i].text = pilot.pilotName + "  //  " + pilot.aircraftName;
                    _rowNames[i].color = i == 0
                        ? MenuTheme.Alpha(MenuTheme.B4, 1f)
                        : MenuTheme.Alpha(MenuTheme.A6, 0.9f);
                }
                else
                {
                    _rowNames[i].text = "GHOST  //  UNREGISTERED";
                }
            }

            if (backdrop != null)
                backdrop.SetPilot(winner);
        }
    }
}

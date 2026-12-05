using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Pilot overview: a light printed dossier with a four-pilot strip, a large 3D
    /// pilot showcase, flight attributes, keybound mechanics and an aircraft loadout.
    /// Focus previews a pilot; Enter commits and continues to the garage.
    /// </summary>
    public class CharacterSelectScreen : MenuScreen
    {
        const int Slots = 4;

        static readonly string[] PortraitNames =
        {
            "PortraitAkari", "PortraitRen", "PortraitMira", "PortraitGhost"
        };

        static readonly string[] SkillNames =
        {
            "SkillReversal", "SkillBrake", "SkillNitro", "SkillFlow"
        };

        static readonly string[] LoadoutNames =
        {
            "LoadoutAirframe", "LoadoutEngine", "LoadoutLivery", "LoadoutUltimate"
        };

        static readonly string[] SkillLabels = { "HERBST", "BRAKE", "NITRO", "SUNLINE" };
        static readonly string[] SkillKeys = { "SHIFT", "SPACE", "E", "ULT" };
        static readonly string[] SkillDescriptions =
        {
            "Sharp directional drift.",
            "Reduce speed for tighter turns.",
            "Activate stored boost.",
            "Trigger the pilot's signature ability."
        };

        static readonly string[] StatLabels = { "SPEED", "HANDLING", "DRIFT", "BOOST" };
        static readonly string[] LoadoutLabels = { "AIRFRAME", "ENGINE", "LIVERY", "ULTIMATE" };
        static readonly string[] LoadoutCodes = { "AF-07", "EN-02", "LV-01", "UL-05" };

        static readonly string[] BestLaps = { "01:12.480", "01:14.203", "01:13.870", "01:11.990" };
        static readonly int[] Wins = { 12, 8, 9, 21 };
        static readonly int[] PeakFlow = { 5, 4, 4, 5 };

        static readonly Vector2 Hero3DPos = new Vector2(620f, 64f);
        static readonly Vector2 Hero3DSize = new Vector2(560f, 936f);
        static readonly Vector2 Hero2DPos = new Vector2(668f, 80f);
        static readonly Vector2 Hero2DSize = new Vector2(464f, 880f);

        readonly Texture2D[] _portrait = new Texture2D[Slots];
        readonly Texture2D[] _hero = new Texture2D[Slots];
        readonly Texture2D[] _skill = new Texture2D[Slots];
        readonly Texture2D[] _loadout = new Texture2D[Slots];
        readonly Image[] _statFill = new Image[4];
        readonly TMP_Text[] _statValue = new TMP_Text[4];

        RawImage _heroArt;
        RawImage _watermark;
        RawImage _heroFloor;
        RawImage _heroShadow;
        RawImage _heroVignette;
        Image _heroFloorEdge;
        TMP_Text _name;
        TMP_Text _pilotNumber;
        TMP_Text _call;
        TMP_Text _craft;
        TMP_Text _bio;
        TMP_Text _best;
        TMP_Text _wins;
        TMP_Text _peak;
        TMP_Text _flow;
        TMP_Text _airframe;
        TMP_Text _engine;
        TMP_Text _livery;
        TMP_Text _ultimate;

        Texture2D _portraitSheet;
        int _portraitFrame = -1;
        float _nextBlink;
        float _blinkStart = -1f;
        float _heroTransition;

        int _preview = -1;

        protected override void Build()
        {
            var root = transform;
            _portraitSheet = Resources.Load<Texture2D>("PilotPortrait");

            var paper = Resources.Load<Texture2D>("DossierPaper");
            if (paper != null)
                Raw(root, "Paper", paper, Color.white, 0f, 0f, 1920f, 1080f,
                    new Rect(0f, 0f, 1f, 1f));
            else
                UiFactory.Panel(root, "Paper", MenuTheme.Alpha(MenuTheme.A6, 1f), 0f, 0f, 0f, 0f);

            _portrait[0] = Resources.Load<Texture2D>("PortraitAkari");
            _portrait[1] = Resources.Load<Texture2D>("PortraitRen");
            _portrait[2] = Resources.Load<Texture2D>("PortraitMira");
            _portrait[3] = Resources.Load<Texture2D>("PortraitGhost");
            _hero[0] = Resources.Load<Texture2D>("AkariPortrait");
            _hero[1] = Resources.Load<Texture2D>("GameModeLobby");
            _hero[2] = _hero[1];
            _hero[3] = Resources.Load<Texture2D>("GameModeGhost");
            for (int i = 0; i < Slots; i++)
            {
                _skill[i] = Resources.Load<Texture2D>(SkillNames[i]);
                _loadout[i] = Resources.Load<Texture2D>(LoadoutNames[i]);
            }

            BuildPaperDecoration(root);
            BuildTopBar(root);
            BuildDossier(root);
            BuildHero(root);
            BuildRightPanel(root);
            BuildBottomBar(root);
        }

        protected override void OnScreenReady()
        {
            _preview = Mathf.Clamp(Focus.Index, 0, Slots - 1);
            Preview(_preview);
        }

        protected override void Update()
        {
            base.Update();
            if (Focus.Count > 0 && Focus.Index != _preview)
            {
                _preview = Focus.Index;
                Preview(_preview);
            }

            if (_preview == 0 && _portraitSheet != null)
                AnimatePortrait();
            UpdateHeroTransition();
        }

        protected override void OnHorizontal(int direction)
        {
            Focus.Move(direction);
        }

        protected override void OnBack()
        {
            Navigate(MenuNav.MainMenu);
        }

        void BuildPaperDecoration(Transform root)
        {
            // Giant faint pilot silhouette behind the printed layout.
            _watermark = Raw(root, "Watermark", _hero[0], MenuTheme.Alpha(MenuTheme.A1, 0.045f),
                300f, -400f, 800f, 1518f, new Rect(0f, 0f, 1f, 1f));

            // A soft paper haze softens the large printed circle behind the right column.
            Raw(root, "PaperHaze", HazeTexture, MenuTheme.Alpha(MenuTheme.A6, 0.68f),
                1030f, 30f, 840f, 1020f, new Rect(0f, 0f, 1f, 1f));

            // Slim yellow edge strip. The equipment cards carry the stronger yellow now.
            var wedge = Img(root, "Wedge", MenuTheme.Alpha(MenuTheme.S2, 0.92f), 0f, 0f, 0f, 0f);
            var wrt = wedge.rectTransform;
            wrt.pivot = new Vector2(0.5f, 0.5f);
            wrt.anchoredPosition = new Vector2(1904f, 540f);
            wrt.sizeDelta = new Vector2(22f, 1200f);
            wrt.localRotation = Quaternion.Euler(0f, 0f, -8f);
        }

        void BuildTopBar(Transform root)
        {
            Img(root, "TopRule", MenuTheme.Alpha(MenuTheme.A1, 0.55f), 64f, 1000f, 1792f, 1f);

            Img(root, "Slash", MenuTheme.Alpha(MenuTheme.R1, 1f), 64f, 1032f, 4f, 18f);
            Txt(root, "Breadcrumb", "SORA CIRCUIT GP  /  PILOT OVERVIEW",
                MenuFonts.LabelCondensed, 11f, MenuTheme.Alpha(MenuTheme.A1, 0.8f),
                TextAlignmentOptions.Left, 80f, 1034f, 520f, 16f, 6f);

            for (int i = 0; i < Slots; i++)
            {
                float x = 760f + i * 92f;
                var buttonRect = UiFactory.AddRect(root, "RosterButton" + i, Vector2.zero,
                    Vector2.zero, Vector2.zero, new Vector2(x, 1004f), new Vector2(64f, 64f));
                if (_portrait[i] != null)
                    Raw(buttonRect, "Portrait", _portrait[i], Color.white,
                        0f, 0f, 64f, 64f, new Rect(0f, 0f, 1f, 1f));

                Ring(buttonRect, "BaseRing", MenuTheme.Alpha(MenuTheme.A1, 0.45f),
                    -4f, -4f, 72f);
                var focusRing = Ring(buttonRect, "FocusRing", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    -4f, -4f, 72f);
                var underline = Img(buttonRect, "FocusUnderline",
                    MenuTheme.Alpha(MenuTheme.S2, 0f), 0f, 64f, 64f, 3f);

                int captured = i;
                var button = buttonRect.gameObject.AddComponent<MenuButton>();
                button.Configure(buttonRect, null, null, null, null, underline, null,
                    Color.white, Color.white, MenuTheme.Alpha(MenuTheme.S2, 1f), () =>
                    {
                        MenuSession.SelectedIndex = captured;
                        Navigate(MenuNav.Garage);
                    }, focusRing);
                Focus.Add(button);
            }

            Ring(root, "CloseRing", MenuTheme.Alpha(MenuTheme.A1, 0.75f), 1804f, 1004f, 56f);
            Txt(root, "CloseX", "X", MenuFonts.Mono, 18f, MenuTheme.Alpha(MenuTheme.A1, 1f),
                TextAlignmentOptions.Center, 1804f, 1018f, 56f, 28f, 0f);
        }

        void BuildDossier(Transform root)
        {
            _pilotNumber = Txt(root, "PilotNumber", "PILOT 01", MenuFonts.Mono, 9f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                64f, 936f, 220f, 14f, 5f);

            _name = Txt(root, "PilotName", "AKARI", MenuFonts.DisplayCondensed, 74f,
                MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                64f, 846f, 420f, 84f, -2f);
            _call = Txt(root, "Callsign", "// SUNLINE", MenuFonts.DisplayCondensedSemi, 15f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                300f, 862f, 220f, 20f, 3f);
            _craft = Txt(root, "Aircraft", "KESTREL-07 / INTERCEPTOR", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                64f, 814f, 420f, 18f, 4f);

            Img(root, "IdentityRule", MenuTheme.Alpha(MenuTheme.R1, 0.8f), 64f, 828f, 120f, 2f);

            _bio = UiFactory.AddText(root, "Bio", string.Empty, MenuFonts.Body, 12.5f,
                MenuTheme.Alpha(MenuTheme.A3, 1f), TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(64f, 732f), new Vector2(500f, 46f), 1f, true);

            // Flight mechanics move up into the former attribute space.
            Txt(root, "SkillTitle", "FLIGHT MECHANICS", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A2, 1f), TextAlignmentOptions.Left,
                64f, 650f, 300f, 18f, 8f);
            Txt(root, "SkillCount", "04 SYSTEMS", MenuFonts.Mono, 8.5f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                520f, 650f, 50f, 18f, 2f);
            Img(root, "SkillRule", MenuTheme.Alpha(MenuTheme.A1, 0.45f), 64f, 642f, 520f, 1f);

            for (int i = 0; i < 4; i++)
            {
                float x = 64f + i * 128f;
                if (_skill[i] != null)
                    Raw(root, "Skill" + i, _skill[i], Color.white, x, 548f, 60f, 60f,
                        new Rect(0f, 0f, 1f, 1f));

                Txt(root, "SkillLabel" + i, SkillLabels[i], MenuFonts.DisplayCondensedSemi, 14f,
                    MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                    x, 522f, 118f, 18f, 1f);

                Img(root, "SkillKeyBg" + i, MenuTheme.Alpha(MenuTheme.A1, 0.92f),
                    x, 500f, 44f, 16f);
                UiFactory.Frame(root, "SkillKeyFrame" + i, MenuTheme.Alpha(MenuTheme.A3, 0.45f),
                    x, 500f, 44f, 16f);
                Txt(root, "SkillKey" + i, SkillKeys[i], MenuFonts.Mono, 8.5f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Center,
                    x, 502f, 44f, 12f, 1f);

                Txt(root, "SkillDescription" + i, SkillDescriptions[i], MenuFonts.Body, 10.5f,
                    MenuTheme.Alpha(MenuTheme.A3, 1f), TextAlignmentOptions.TopLeft,
                    x, 446f, 120f, 46f, 0f, true);
            }

            // Horizontal attribute block, moved below the mechanics.
            Img(root, "AttrHeader", MenuTheme.Alpha(MenuTheme.A2, 1f), 64f, 414f, 520f, 26f);
            Txt(root, "AttrTitle", "ATTRIBUTES", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                78f, 420f, 300f, 16f, 8f);
            Txt(root, "AttrCount", "04", MenuFonts.Mono, 9f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right,
                540f, 420f, 30f, 16f, 2f);
            Img(root, "AttrBody", MenuTheme.Alpha(MenuTheme.A5, 0.16f), 64f, 296f, 520f, 118f);
            UiFactory.Frame(root, "AttrBorder", MenuTheme.Alpha(MenuTheme.A3, 0.36f),
                64f, 296f, 520f, 144f);

            for (int i = 0; i < 4; i++)
            {
                float y = 388f - i * 26f;
                Txt(root, "StatLabel" + i, StatLabels[i], MenuFonts.LabelCondensed, 9.5f,
                    MenuTheme.Alpha(MenuTheme.A2, 1f), TextAlignmentOptions.Left,
                    78f, y + 7f, 80f, 14f, 4f);
                _statValue[i] = Txt(root, "StatValue" + i, "00", MenuFonts.DisplayCondensedSemi, 22f,
                    MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Right,
                    478f, y - 2f, 42f, 24f, 0f);
                Img(root, "StatTrack" + i, MenuTheme.Alpha(MenuTheme.A5, 0.40f),
                    166f, y + 6f, 300f, 5f);
                _statFill[i] = Img(root, "StatFill" + i, MenuTheme.Alpha(MenuTheme.R1, 1f),
                    166f, y + 6f, 300f, 5f);
                Img(root, "StatBaseline" + i, MenuTheme.Alpha(MenuTheme.A2, 0.24f),
                    316f, y + 4f, 1f, 9f);
            }

            // Records remain the lowest item in the pilot column.
            Txt(root, "RecordsTitle", "PILOT RECORDS", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A2, 1f), TextAlignmentOptions.Left,
                64f, 200f, 300f, 16f, 8f);
            Img(root, "RecordsRule", MenuTheme.Alpha(MenuTheme.A1, 0.45f), 64f, 192f, 520f, 1f);

            _best = Record(root, "Best", 64f, "BEST LAP", BestLaps[0]);
            _wins = Record(root, "Wins", 232f, "WINS", Wins[0].ToString("00"));
            _peak = Record(root, "Peak", 388f, "PEAK FLOW", PeakFlow[0].ToString("00"));
        }

        TMP_Text Record(Transform root, string name, float x, string label, string value)
        {
            Img(root, "RecordPlate" + name, MenuTheme.Alpha(MenuTheme.A2, 0.9f),
                x, 164f, 16f, 16f);
            Txt(root, "RecordLabel" + name, label, MenuFonts.LabelCondensed, 9f,
                MenuTheme.Alpha(MenuTheme.A3, 1f), TextAlignmentOptions.Left,
                x + 24f, 166f, 150f, 12f, 4f);
            return Txt(root, "RecordValue" + name, value, MenuFonts.DisplayCondensedSemi, 19f,
                MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                x, 138f, 160f, 24f, 0f);
        }

        void BuildHero(Transform root)
        {
            Img(root, "HeroPanel", MenuTheme.Alpha(MenuTheme.A1, 1f),
                Hero3DPos.x, Hero3DPos.y, Hero3DSize.x, Hero3DSize.y);

            _heroArt = Raw(root, "HeroArt", _hero[0], Color.white,
                Hero3DPos.x, Hero3DPos.y, Hero3DSize.x, Hero3DSize.y,
                new Rect(0f, 0f, 1f, 1f));

            _heroFloor = Raw(root, "HeroFloor", FloorFadeTexture,
                MenuTheme.Alpha(MenuTheme.A3, 0.62f), Hero3DPos.x, Hero3DPos.y,
                Hero3DSize.x, 271f, new Rect(0f, 0f, 1f, 1f));
            _heroFloor.enabled = false;

            _heroShadow = Raw(root, "HeroContactShadow", ContactShadowTexture,
                new Color(0f, 0f, 0f, 0.62f), 780f, Hero3DPos.y, 240f, 40f,
                new Rect(0f, 0f, 1f, 1f));
            _heroShadow.enabled = false;

            _heroVignette = Raw(root, "HeroVignette", VignetteTexture, Color.black,
                Hero3DPos.x, Hero3DPos.y, Hero3DSize.x, Hero3DSize.y,
                new Rect(0f, 0f, 1f, 1f));
            _heroVignette.enabled = false;

            UiFactory.Frame(root, "HeroPanelFrame", MenuTheme.Alpha(MenuTheme.A3, 0.55f),
                Hero3DPos.x, Hero3DPos.y, Hero3DSize.x, Hero3DSize.y);
            Img(root, "HeroRule", MenuTheme.Alpha(MenuTheme.R1, 0.95f),
                Hero3DPos.x, Hero3DPos.y, 3f, Hero3DSize.y);
            _heroFloorEdge = Img(root, "HeroFloorEdge", MenuTheme.Alpha(MenuTheme.R1, 0.9f),
                Hero3DPos.x, Hero3DPos.y + 271f, Hero3DSize.x, 2f);
            _heroFloorEdge.enabled = false;
        }

        void BuildRightPanel(Transform root)
        {
            _flow = Txt(root, "Flow", "05 / 05", MenuFonts.DisplayCondensed, 104f,
                MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                1250f, 800f, 380f, 190f, -4f);
            Txt(root, "FlowTag", "FLOW LEVEL", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A1, 0.85f), TextAlignmentOptions.Left,
                1258f, 770f, 200f, 18f, 7f);

            Txt(root, "LoadoutTitle", "AIRCRAFT LOADOUT", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A1, 0.9f), TextAlignmentOptions.Left,
                1300f, 660f, 300f, 18f, 8f);
            Img(root, "LoadoutRule", MenuTheme.Alpha(MenuTheme.A1, 0.55f), 1300f, 652f, 320f, 1f);

            for (int i = 0; i < 4; i++)
            {
                float x = 1300f + (i % 2) * 250f;
                float y = 494f - (i / 2) * 150f;
                bool activeLivery = i == 2;

                Img(root, "LoadoutCard" + i, MenuTheme.Alpha(MenuTheme.A5, 0.20f),
                    x, y, 240f, 140f);
                UiFactory.Frame(root, "LoadoutFrame" + i,
                    activeLivery ? MenuTheme.Alpha(MenuTheme.S2, 0.9f)
                                 : MenuTheme.Alpha(MenuTheme.A3, 0.50f),
                    x, y, 240f, 140f);
                Img(root, "LoadoutTop" + i, MenuTheme.Alpha(MenuTheme.S2, 1f),
                    x, y + 136f, 240f, 4f);

                Txt(root, "LoadoutCode" + i, LoadoutCodes[i], MenuFonts.Mono, 9f,
                    MenuTheme.Alpha(MenuTheme.A3, 1f), TextAlignmentOptions.Left,
                    x + 14f, y + 112f, 80f, 12f, 2f);
                if (activeLivery)
                    Txt(root, "LoadoutActive" + i, "ACTIVE", MenuFonts.LabelCondensed, 9f,
                        MenuTheme.Alpha(MenuTheme.A2, 1f), TextAlignmentOptions.Right,
                        x + 156f, y + 112f, 70f, 12f, 3f);

                if (_loadout[i] != null)
                    Raw(root, "LoadoutIcon" + i, _loadout[i], Color.white,
                        x + 14f, y + 78f, 44f, 44f, new Rect(0f, 0f, 1f, 1f));
                Img(root, "LoadoutDivider" + i, MenuTheme.Alpha(MenuTheme.A3, 0.28f),
                    x + 12f, y + 72f, 216f, 1f);
                Txt(root, "LoadoutLabel" + i, LoadoutLabels[i], MenuFonts.LabelCondensed, 10f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    x + 14f, y + 50f, 212f, 14f, 4f);
                var value = Txt(root, "LoadoutValue" + i, "--", MenuFonts.DisplayCondensedSemi, 15f,
                    MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                    x + 14f, y + 24f, 212f, 22f, 1f);
                switch (i)
                {
                    case 0: _airframe = value; break;
                    case 1: _engine = value; break;
                    case 2: _livery = value; break;
                    default: _ultimate = value; break;
                }
            }

            Txt(root, "Mastery", "MASTERY  //  0 / 5", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A1, 0.75f), TextAlignmentOptions.Left,
                1300f, 286f, 250f, 16f, 5f);
            for (int i = 0; i < 5; i++)
            {
                var pip = Img(root, "MasteryPip" + i, MenuTheme.Alpha(MenuTheme.A5, 0.4f),
                    1300f + i * 14f, 270f, 6f, 6f);
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
        }

        void BuildBottomBar(Transform root)
        {
            UiFactory.Panel(root, "BottomBar", MenuTheme.Alpha(MenuTheme.A1, 1f),
                0f, 0f, 0f, 1020f);
            Txt(root, "BottomEnter", "ENTER  SELECT", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 19f, 200f, 18f, 5f);
            Txt(root, "BottomBack", "ESC  BACK", MenuFonts.LabelCondensed, 10.5f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                280f, 19f, 160f, 18f, 5f);
            Txt(root, "BottomBuild", "BUILD 0.1  //  CANYON HEAT", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1500f, 19f, 356f, 18f, 5f);
        }

        void Preview(int index)
        {
            var pilot = MenuSession.At(index);
            if (pilot == null) return;

            _pilotNumber.text = "PILOT " + pilot.number;
            _name.text = pilot.pilotName;
            _call.text = "// " + pilot.callsign;
            _craft.text = pilot.aircraftName + " / " + pilot.aircraftClass;
            _bio.text = pilot.bio;
            _best.text = BestLaps[index];
            _wins.text = Wins[index].ToString("00");
            _peak.text = PeakFlow[index].ToString("00");

            int speed = Mathf.Clamp(pilot.statSpeed * 20, 0, 100);
            int handling = Mathf.Clamp(pilot.statTurn * 20, 0, 100);
            int drift = Mathf.Clamp(pilot.statBoost * 20, 0, 100);
            int boost = Mathf.Clamp((pilot.statSpeed + pilot.statBoost) * 10, 0, 100);
            SetStat(0, speed);
            SetStat(1, handling);
            SetStat(2, drift);
            SetStat(3, boost);

            _flow.text = pilot.statBoost.ToString("00") + " / 05";

            _airframe.text = pilot.aircraftName;
            _engine.text = "AFTERBURN";
            _livery.text = pilot.callsign;
            _ultimate.text = pilot.ultimateName;

            bool usePortrait = index == 0 && _portraitSheet != null;
            if (usePortrait)
            {
                _portraitFrame = 0;
                _blinkStart = -1f;
                _nextBlink = Time.unscaledTime + 3f;
            }

            if (_heroArt != null)
            {
                Vector2 pos = usePortrait ? Hero3DPos : Hero2DPos;
                Vector2 size = usePortrait ? Hero3DSize : Hero2DSize;
                var rect = _heroArt.rectTransform;
                rect.anchoredPosition = pos;
                rect.sizeDelta = size;
                rect.localScale = Application.isPlaying ? Vector3.one * 0.982f : Vector3.one;
                _heroTransition = 1f;

                _heroArt.material = null;
                _heroArt.texture = usePortrait ? _portraitSheet : _hero[index];
                _heroArt.uvRect = usePortrait ? PortraitUv(0) : HeroUv(index);
                _heroArt.enabled = usePortrait || _hero[index] != null;
            }

            if (_heroFloor != null)
            {
                var floorRect = _heroFloor.rectTransform;
                floorRect.anchoredPosition = new Vector2(Hero3DPos.x, Hero3DPos.y);
                floorRect.sizeDelta = new Vector2(Hero3DSize.x, 271f);
                _heroFloor.enabled = usePortrait;
            }
            if (_heroFloorEdge != null)
            {
                var edgeRect = _heroFloorEdge.rectTransform;
                edgeRect.anchoredPosition = new Vector2(Hero3DPos.x, Hero3DPos.y + 271f);
                _heroFloorEdge.enabled = usePortrait;
            }
            if (_heroShadow != null)
                _heroShadow.enabled = false;
            if (_heroVignette != null)
            {
                var vignetteRect = _heroVignette.rectTransform;
                vignetteRect.anchoredPosition = Hero3DPos;
                vignetteRect.sizeDelta = Hero3DSize;
                _heroVignette.enabled = usePortrait;
            }

            if (_watermark != null)
            {
                _watermark.texture = _hero[index];
                _watermark.uvRect = HeroUv(index);
                _watermark.enabled = _hero[index] != null;
            }
        }

        void UpdateHeroTransition()
        {
            if (_heroArt == null || _heroTransition <= 0f) return;

            _heroTransition = Mathf.Max(0f, _heroTransition - Time.unscaledDeltaTime / 0.32f);
            float e = 1f - _heroTransition;
            e = e * e * (3f - 2f * e);
            float scale = Mathf.Lerp(0.982f, 1f, e);
            _heroArt.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        void AnimatePortrait()
        {
            if (_heroArt == null) return;

            float now = Time.unscaledTime;
            int frame;

            if (_blinkStart >= 0f)
            {
                float p = (now - _blinkStart) / 0.2f;
                if (p >= 1f)
                {
                    _blinkStart = -1f;
                    _nextBlink = now + Random.Range(3.2f, 6.4f);
                    frame = Mathf.FloorToInt(now / 0.35f) % 6;
                }
                else
                {
                    frame = p < 0.5f ? 6 : 7;
                }
            }
            else if (now >= _nextBlink)
            {
                _blinkStart = now;
                frame = 6;
            }
            else
            {
                frame = Mathf.FloorToInt(now / 0.35f) % 6;
            }

            if (frame == _portraitFrame) return;
            _portraitFrame = frame;
            _heroArt.uvRect = PortraitUv(frame);
        }

        static Rect PortraitUv(int frame)
        {
            const int columns = 4;
            int column = frame % columns;
            int row = frame / columns;

            // Tight editorial crop: head to roughly knee height, matched to the
            // showcase aspect so the figure grows without changing proportions.
            const float cropLeft = 0.092f;
            const float cropWidth = 0.816f;
            const float cropTop = 0.2046f;
            const float cropHeight = 0.7197f;
            return new Rect(column * 0.25f + cropLeft * 0.25f,
                row * 0.5f + cropTop * 0.5f,
                0.25f * cropWidth, 0.5f * cropHeight);
        }

        void SetStat(int index, int value)
        {
            if (_statValue[index] != null)
                _statValue[index].text = value.ToString("00");
            if (_statFill[index] != null)
                _statFill[index].rectTransform.sizeDelta = new Vector2(300f * value / 100f, 5f);
        }

        static Rect HeroUv(int index)
        {
            switch (index)
            {
                case 0: return new Rect(0f, 0f, 1f, 1f);
                case 1: return new Rect(0.62f, 0.42f, 0.172f, 0.58f);
                case 2: return new Rect(0.40f, 0.42f, 0.172f, 0.58f);
                default: return new Rect(0.36f, 0.05f, 0.267f, 0.90f);
            }
        }

        static Sprite _ringSprite;

        static Sprite RingSprite
        {
            get
            {
                if (_ringSprite != null) return _ringSprite;

                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
                {
                    name = "OverviewRing",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x - (S - 1) * 0.5f;
                        float dy = y - (S - 1) * 0.5f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        bool ring = d > 52f && d < 60f;
                        px[y * S + x] = ring
                            ? new Color32(255, 255, 255, 255)
                            : new Color32(255, 255, 255, 0);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _ringSprite = Sprite.Create(tex, new Rect(0f, 0f, S, S),
                    new Vector2(0.5f, 0.5f), 100f);
                _ringSprite.name = "OverviewRing";
                return _ringSprite;
            }
        }

        static Texture2D _hazeTexture;

        static Texture2D HazeTexture
        {
            get
            {
                if (_hazeTexture != null) return _hazeTexture;

                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
                {
                    name = "OverviewPaperHaze",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float nx = (x - (S - 1) * 0.5f) / (S * 0.5f);
                        float ny = (y - (S - 1) * 0.5f) / (S * 0.5f);
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny));
                        float a = d * d * 0.38f;
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _hazeTexture = tex;
                return tex;
            }
        }

        static Texture2D _vignetteTexture;

        static Texture2D VignetteTexture
        {
            get
            {
                if (_vignetteTexture != null) return _vignetteTexture;

                const int S = 128;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
                {
                    name = "OverviewHeroVignette",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float nx = (x - (S - 1) * 0.5f) / (S * 0.5f);
                        float ny = (y - (S - 1) * 0.5f) / (S * 0.5f);
                        float d = Mathf.Sqrt(nx * nx + ny * ny);
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.34f, 1.05f, d)) * 0.34f;
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _vignetteTexture = tex;
                return tex;
            }
        }

        static Texture2D _floorFadeTexture;

        static Texture2D FloorFadeTexture
        {
            get
            {
                if (_floorFadeTexture != null) return _floorFadeTexture;

                const int W = 8;
                const int H = 64;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                {
                    name = "OverviewFloorFade",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    float a = Mathf.Pow(1f - y / (float)(H - 1), 2.4f) * 0.62f;
                    for (int x = 0; x < W; x++)
                        px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _floorFadeTexture = tex;
                return tex;
            }
        }

        static Texture2D _contactShadowTexture;

        static Texture2D ContactShadowTexture
        {
            get
            {
                if (_contactShadowTexture != null) return _contactShadowTexture;

                const int W = 128;
                const int H = 64;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                {
                    name = "OverviewContactShadow",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float nx = (x - (W - 1) * 0.5f) / (W * 0.5f);
                        float ny = (y - (H - 1) * 0.5f) / (H * 0.5f);
                        float d = Mathf.Sqrt(nx * nx + ny * ny);
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * 0.58f;
                        px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _contactShadowTexture = tex;
                return tex;
            }
        }

        static Image Ring(Transform parent, string name, Color color, float x, float y, float size)
        {
            var rt = UiFactory.AddRect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(size, size));
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = RingSprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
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
            float spacing, bool wrap = false)
        {
            return UiFactory.AddText(parent, name, text, font, size, color, align,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h), spacing, wrap);
        }
    }
}

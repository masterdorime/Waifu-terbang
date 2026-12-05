using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Pilot overview: a light printed dossier with a four-pilot strip, a large pilot
    /// portrait, flight attributes, keybound mechanics and an aircraft loadout.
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
        static readonly string[] StatLabels = { "SPEED", "HANDLING", "DRIFT", "BOOST" };
        static readonly string[] LoadoutLabels = { "AIRFRAME", "ENGINE", "LIVERY", "ULTIMATE" };

        static readonly string[] BestLaps = { "01:12.480", "01:14.203", "01:13.870", "01:11.990" };
        static readonly int[] Wins = { 12, 8, 9, 21 };
        static readonly int[] PeakFlow = { 5, 4, 4, 5 };

        readonly Texture2D[] _portrait = new Texture2D[Slots];
        readonly Texture2D[] _hero = new Texture2D[Slots];
        readonly Texture2D[] _skill = new Texture2D[Slots];
        readonly Texture2D[] _loadout = new Texture2D[Slots];
        readonly Image[] _statFill = new Image[4];
        readonly TMP_Text[] _statValue = new TMP_Text[4];
        readonly Image[] _flowPip = new Image[5];

        RawImage _heroArt;
        RawImage _watermark;
        TMP_Text _name;
        TMP_Text _call;
        TMP_Text _craft;
        TMP_Text _bio;
        TMP_Text _best;
        TMP_Text _wins;
        TMP_Text _peak;
        TMP_Text _flow;
        TMP_Text _flowTag;
        TMP_Text _airframe;
        TMP_Text _engine;
        TMP_Text _livery;
        TMP_Text _ultimate;
        TMP_Text _ghostNumber;

        Texture2D _portraitSheet;
        int _portraitFrame = -1;
        float _nextBlink;
        float _blinkStart = -1f;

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
            _watermark = Raw(root, "Watermark", _hero[0], MenuTheme.Alpha(MenuTheme.A1, 0.055f),
                300f, -400f, 800f, 1518f, new Rect(0f, 0f, 1f, 1f));

            // Diagonal yellow wedge. Built before the top bar so the close/roster sit on it.
            var wedge = Img(root, "Wedge", MenuTheme.Alpha(MenuTheme.S2, 1f), 0f, 0f, 0f, 0f);
            var wrt = wedge.rectTransform;
            wrt.pivot = new Vector2(0.5f, 0.5f);
            wrt.anchoredPosition = new Vector2(1880f, 540f);
            wrt.sizeDelta = new Vector2(120f, 1200f);
            wrt.localRotation = Quaternion.Euler(0f, 0f, -12f);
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

                int captured = i;
                var button = buttonRect.gameObject.AddComponent<MenuButton>();
                button.Configure(buttonRect, null, null, null, null, null, null,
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
            _name = Txt(root, "PilotName", "AKARI", MenuFonts.DisplayCondensed, 72f,
                MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                64f, 840f, 420f, 86f, -2f);
            _call = Txt(root, "Callsign", "// SUNLINE", MenuFonts.DisplayCondensedSemi, 15f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                300f, 856f, 220f, 20f, 3f);
            _craft = Txt(root, "Aircraft", "KESTREL-07 / INTERCEPTOR", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                64f, 814f, 420f, 18f, 4f);

            for (int i = 0; i < 5; i++)
            {
                var pip = Img(root, "NamePip" + i, MenuTheme.Alpha(MenuTheme.A1, 0.85f),
                    64f + i * 18f, 780f, 9f, 9f);
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            _bio = UiFactory.AddText(root, "Bio", string.Empty, MenuFonts.Body, 12f,
                MenuTheme.Alpha(MenuTheme.A3, 1f), TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(64f, 732f), new Vector2(500f, 36f), 1f, true);

            // Attribute panel: dark header, paper body.
            Img(root, "AttrHeader", MenuTheme.Alpha(MenuTheme.A2, 1f), 64f, 700f, 520f, 28f);
            Txt(root, "AttrTitle", "ATTRIBUTES", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                78f, 706f, 300f, 16f, 8f);
            Txt(root, "AttrDots", "...", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right,
                520f, 706f, 40f, 16f, 0f);
            Img(root, "AttrBody", MenuTheme.Alpha(MenuTheme.A5, 0.18f), 64f, 590f, 520f, 110f);
            UiFactory.Frame(root, "AttrBorder", MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                64f, 590f, 520f, 138f);

            for (int i = 0; i < 4; i++)
            {
                float x = 78f + i * 124f;
                Img(root, "StatPlate" + i, MenuTheme.Alpha(MenuTheme.A2, 0.95f),
                    x, 660f, 30f, 30f);
                Txt(root, "StatGlyph" + i, StatLabels[i].Substring(0, 1),
                    MenuFonts.Mono, 12f, MenuTheme.Alpha(MenuTheme.A6, 1f),
                    TextAlignmentOptions.Center, x, 666f, 30f, 18f, 0f);
                Txt(root, "StatLabel" + i, StatLabels[i], MenuFonts.LabelCondensed, 8f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    x, 636f, 100f, 14f, 5f);
                _statValue[i] = Txt(root, "StatValue" + i, "00", MenuFonts.DisplayCondensedSemi, 25f,
                    MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                    x, 604f, 90f, 28f, 0f);
                Img(root, "StatTrack" + i, MenuTheme.Alpha(MenuTheme.A5, 0.55f),
                    x, 596f, 92f, 3f);
                _statFill[i] = Img(root, "StatFill" + i, MenuTheme.Alpha(MenuTheme.R1, 1f),
                    x, 596f, 92f, 3f);
            }

            // Race record row.
            _best = Record(root, "Best", 64f, "BEST LAP", BestLaps[0]);
            _wins = Record(root, "Wins", 232f, "WINS", Wins[0].ToString("00"));
            _peak = Record(root, "Peak", 388f, "PEAK FLOW", PeakFlow[0].ToString("00"));

            // Keybound mechanics.
            Txt(root, "SkillTitle", "FLIGHT MECHANICS", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A2, 1f), TextAlignmentOptions.Left,
                64f, 454f, 300f, 16f, 8f);
            Img(root, "SkillRule", MenuTheme.Alpha(MenuTheme.A1, 0.45f), 64f, 446f, 520f, 1f);

            for (int i = 0; i < 4; i++)
            {
                float x = 64f + i * 84f;
                if (_skill[i] != null)
                    Raw(root, "Skill" + i, _skill[i], Color.white, x, 352f, 64f, 64f,
                        new Rect(0f, 0f, 1f, 1f));
                Txt(root, "SkillLabel" + i, SkillLabels[i], MenuFonts.DisplayCondensedSemi, 13f,
                    MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                    x, 326f, 84f, 17f, 1f);
                Txt(root, "SkillKey" + i, SkillKeys[i], MenuFonts.Mono, 9f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    x, 309f, 84f, 15f, 2f);
            }

            _ghostNumber = Txt(root, "GhostNumber", "01", MenuFonts.DisplayCondensed, 180f,
                MenuTheme.Alpha(MenuTheme.A1, 0.045f), TextAlignmentOptions.Left,
                64f, 96f, 300f, 210f, -4f);
        }

        TMP_Text Record(Transform root, string name, float x, string label, string value)
        {
            Img(root, "RecordPlate" + name, MenuTheme.Alpha(MenuTheme.A2, 0.9f),
                x, 532f, 16f, 16f);
            Txt(root, "RecordLabel" + name, label, MenuFonts.LabelCondensed, 8f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                x + 24f, 534f, 120f, 12f, 4f);
            return Txt(root, "RecordValue" + name, value, MenuFonts.DisplayCondensedSemi, 17f,
                MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                x, 506f, 150f, 22f, 0f);
        }

        void BuildHero(Transform root)
        {
            // Dark portrait panel: the supplied standee is a soft-alpha render, so the
            // dark hangar plate is what makes it read as a solid hero on the paper page.
            Img(root, "HeroPanel", MenuTheme.Alpha(MenuTheme.A1, 1f), 600f, 80f, 560f, 880f);
            UiFactory.Frame(root, "HeroPanelFrame", MenuTheme.Alpha(MenuTheme.A3, 0.55f),
                600f, 80f, 560f, 880f);
            Img(root, "HeroRule", MenuTheme.Alpha(MenuTheme.R1, 0.95f), 600f, 80f, 3f, 880f);

            _heroArt = Raw(root, "HeroArt", _hero[0], Color.white, 648f, 80f, 464f, 880f,
                new Rect(0f, 0f, 1f, 1f));
        }

        void BuildRightPanel(Transform root)
        {
            _flow = Txt(root, "Flow", "05", MenuFonts.DisplayCondensed, 190f,
                MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                1250f, 760f, 320f, 220f, -6f);
            Txt(root, "FlowTag", "FLOW TIER", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A1, 0.85f), TextAlignmentOptions.Left,
                1258f, 738f, 200f, 16f, 7f);
            _flowTag = Txt(root, "FlowIdentity", "SUNLINE", MenuFonts.DisplayCondensedSemi, 14f,
                MenuTheme.Alpha(MenuTheme.R2, 1f), TextAlignmentOptions.Left,
                1450f, 738f, 200f, 18f, 4f);

            for (int i = 0; i < 5; i++)
            {
                _flowPip[i] = Img(root, "FlowPip" + i, MenuTheme.Alpha(MenuTheme.A1, 0.25f),
                    1258f + i * 20f, 708f, 10f, 10f);
                _flowPip[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            Txt(root, "LoadoutTitle", "AIRCRAFT LOADOUT", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A1, 0.9f), TextAlignmentOptions.Left,
                1300f, 660f, 300f, 16f, 8f);
            Img(root, "LoadoutRule", MenuTheme.Alpha(MenuTheme.A1, 0.55f), 1300f, 652f, 320f, 1f);

            for (int i = 0; i < 4; i++)
            {
                float x = 1300f + (i % 2) * 250f;
                float y = 500f - (i / 2) * 150f;
                Img(root, "LoadoutCard" + i, MenuTheme.Alpha(MenuTheme.A5, 0.20f),
                    x, y, 240f, 130f);
                UiFactory.Frame(root, "LoadoutFrame" + i, MenuTheme.Alpha(MenuTheme.A3, 0.50f),
                    x, y, 240f, 130f);
                Img(root, "LoadoutTop" + i, MenuTheme.Alpha(MenuTheme.S2, 1f),
                    x, y + 126f, 240f, 4f);
                if (_loadout[i] != null)
                    Raw(root, "LoadoutIcon" + i, _loadout[i], Color.white,
                        x + 12f, y + 80f, 36f, 36f, new Rect(0f, 0f, 1f, 1f));
                Txt(root, "LoadoutLabel" + i, LoadoutLabels[i], MenuFonts.LabelCondensed, 9f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    x + 12f, y + 56f, 216f, 12f, 4f);
                var value = Txt(root, "LoadoutValue" + i, "--", MenuFonts.DisplayCondensedSemi, 14f,
                    MenuTheme.Alpha(MenuTheme.A1, 1f), TextAlignmentOptions.Left,
                    x + 12f, y + 27f, 216f, 20f, 1f);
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
                1300f, 298f, 250f, 16f, 5f);
        }

        void BuildBottomBar(Transform root)
        {
            UiFactory.Panel(root, "BottomBar", MenuTheme.Alpha(MenuTheme.A1, 1f), 0f, 0f, 0f, 1020f);
            Txt(root, "BottomEnter", "ENTER  SELECT", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 20f, 200f, 16f, 5f);
            Txt(root, "BottomBack", "ESC  BACK", MenuFonts.LabelCondensed, 10f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                280f, 20f, 160f, 16f, 5f);
            Txt(root, "BottomBuild", "BUILD 0.1  //  CANYON HEAT", MenuFonts.LabelCondensed, 9f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1500f, 20f, 356f, 16f, 5f);
        }

        void Preview(int index)
        {
            var pilot = MenuSession.At(index);
            if (pilot == null) return;

            _name.text = pilot.pilotName;
            _call.text = "// " + pilot.callsign;
            _craft.text = pilot.aircraftName + " / " + pilot.aircraftClass;
            _bio.text = pilot.bio;
            _best.text = BestLaps[index];
            _wins.text = Wins[index].ToString("00");
            _peak.text = PeakFlow[index].ToString("00");
            _ghostNumber.text = pilot.number;

            int speed = Mathf.Clamp(pilot.statSpeed * 20, 0, 100);
            int handling = Mathf.Clamp(pilot.statTurn * 20, 0, 100);
            int drift = Mathf.Clamp(pilot.statBoost * 20, 0, 100);
            int boost = Mathf.Clamp((pilot.statSpeed + pilot.statBoost) * 10, 0, 100);
            SetStat(0, speed);
            SetStat(1, handling);
            SetStat(2, drift);
            SetStat(3, boost);

            _flow.text = pilot.statBoost.ToString("00");
            _flowTag.text = pilot.callsign;
            for (int i = 0; i < _flowPip.Length; i++)
                _flowPip[i].color = i < pilot.statBoost
                    ? MenuTheme.Alpha(MenuTheme.A1, 0.9f)
                    : MenuTheme.Alpha(MenuTheme.A1, 0.2f);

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
                _heroArt.material = null;
                _heroArt.texture = usePortrait ? _portraitSheet : _hero[index];
                _heroArt.uvRect = usePortrait ? PortraitUv(0) : HeroUv(index);
                _heroArt.enabled = usePortrait || _hero[index] != null;
            }
            if (_watermark != null)
            {
                _watermark.texture = _hero[index];
                _watermark.uvRect = HeroUv(index);
                _watermark.enabled = _hero[index] != null;
            }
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
            return new Rect(column * 0.25f, row * 0.5f, 0.25f, 0.5f);
        }

        void SetStat(int index, int value)
        {
            if (_statValue[index] != null)
                _statValue[index].text = value.ToString("00");
            if (_statFill[index] != null)
                _statFill[index].rectTransform.sizeDelta = new Vector2(92f * value / 100f, 3f);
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
            float spacing)
        {
            return UiFactory.AddText(parent, name, text, font, size, color, align,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(w, h), spacing);
        }
    }
}

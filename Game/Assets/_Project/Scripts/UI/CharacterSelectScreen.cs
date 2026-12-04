using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Character select: a large pilot portrait and dossier on the left, a 2x2 roster of
    /// portrait cards on the right. Moving focus previews the pilot; Enter commits and
    /// continues to the garage.
    /// </summary>
    public class CharacterSelectScreen : MenuScreen
    {
        const int Slots = 4;
        const float CardWidth = 270f;
        const float CardHeight = 290f;

        readonly Texture2D[] _art = new Texture2D[Slots];
        readonly Image[] _speed = new Image[5];
        readonly Image[] _handling = new Image[5];
        readonly Image[] _drift = new Image[5];

        RawImage _heroArt;
        TMP_Text _name;
        TMP_Text _call;
        TMP_Text _craft;
        TMP_Text _bio;
        int _preview = -1;

        protected override void Build()
        {
            var root = transform;

            var background = Resources.Load<Texture2D>("GameModeBackground");
            if (background != null)
                Raw(root, "Background", background, Color.white, 0f, 0f, 1920f, 1080f,
                    new Rect(0f, 0f, 1f, 1f));
            else
                UiFactory.Panel(root, "Background", MenuTheme.Alpha(MenuTheme.A1, 1f), 0f, 0f, 0f, 0f);

            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.52f), 0f, 0f, 0f, 0f);
            UiFactory.HorizontalFade(root, "LeftScrim", MenuTheme.A1, 0.92f, 0.12f,
                0f, 0f, 1120f, 0f);
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.78f), 0f, 0f, 0f, 1000f);

            _art[0] = Resources.Load<Texture2D>("AkariPortrait");
            _art[1] = Resources.Load<Texture2D>("GameModeLobby");
            _art[2] = _art[1];
            _art[3] = Resources.Load<Texture2D>("GameModeGhost");

            BuildFrame(root);
            BuildHeader(root);
            BuildHero(root);
            BuildDossier(root);
            BuildRoster(root);
            BuildFooter(root);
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
        }

        protected override void OnHorizontal(int direction)
        {
            Focus.Move(direction);
        }

        protected override void OnBack()
        {
            Navigate(MenuNav.MainMenu);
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
            Txt(root, "Kicker", "CHARACTER SELECT", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                84f, 996f, 500f, 18f, 8f);
            Txt(root, "Heading", "SELECT PILOT", MenuFonts.DisplayCondensed, 72f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 900f, 700f, 86f, -2f);
            Txt(root, "Meta", "02 / 04", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1500f, 996f, 356f, 16f, 6f);
            Rule(root, "HeaderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 64f, 884f, 1792f, 1f);
        }

        void BuildHero(Transform root)
        {
            UiFactory.Panel(root, "HeroColumn", MenuTheme.Alpha(MenuTheme.A1, 0.30f),
                120f, 60f, 1920f - 760f, 1080f - 860f);
            Img(root, "HeroRule", MenuTheme.Alpha(MenuTheme.R1, 0.85f), 120f, 60f, 3f, 800f);

            _heroArt = Raw(root, "HeroArt", _art[0], Color.white, 180f, 60f, 422f, 800f,
                new Rect(0f, 0f, 1f, 1f));
        }

        void BuildDossier(Transform root)
        {
            UiFactory.Panel(root, "DossierPanel", MenuTheme.Alpha(MenuTheme.A1, 0.62f),
                780f, 300f, 1920f - 1240f, 1080f - 800f);

            Txt(root, "DossierTag", "CURRENT PILOT", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                800f, 760f, 260f, 18f, 6f);
            Rule(root, "DossierRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 800f, 750f, 420f, 1f);

            _name = Txt(root, "PilotName", "AKARI", MenuFonts.DisplayCondensed, 84f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                796f, 680f, 300f, 94f, -1f);
            _call = Txt(root, "Callsign", "// SUNLINE", MenuFonts.DisplayCondensedSemi, 16f,
                MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Left,
                1040f, 706f, 180f, 22f, 3f);
            _craft = Txt(root, "Aircraft", "KESTREL-07 / INTERCEPTOR", MenuFonts.LabelCondensed, 12f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                800f, 658f, 420f, 20f, 3f);
            _bio = UiFactory.AddText(root, "Bio", string.Empty, MenuFonts.Body, 17f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(800f, 550f), new Vector2(420f, 86f), 1f, true);

            string[] labels = { "SPEED", "HANDLING", "DRIFT" };
            for (int row = 0; row < 3; row++)
            {
                float y = 470f - row * 40f;
                Txt(root, labels[row], labels[row], MenuFonts.LabelCondensed, 10f,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                    800f, y, 90f, 16f, 5f);
                var bars = row == 0 ? _speed : row == 1 ? _handling : _drift;
                for (int i = 0; i < 5; i++)
                    bars[i] = Img(root, labels[row] + "Bar" + i, MenuTheme.Alpha(MenuTheme.A3, 0.35f),
                        900f + i * 36f, y + 3f, 30f, 7f);
            }
        }

        void BuildRoster(Transform root)
        {
            Txt(root, "RosterTag", "ROSTER", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                1250f, 890f, 240f, 18f, 8f);
            Txt(root, "RosterHint", "LEFT / RIGHT  PREVIEW      ENTER  SELECT",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Right, 1450f, 890f, 370f, 16f, 4f);
            Rule(root, "RosterRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 1250f, 882f, 570f, 1f);

            int count = Mathf.Min(Slots, MenuSession.PilotCount);
            for (int i = 0; i < count; i++)
            {
                float x = 1250f + (i % 2) * 290f;
                float y = 560f - (i / 2) * 310f;
                var pilot = MenuSession.At(i);
                if (pilot == null) continue;

                var card = UiFactory.AddRect(root, "PilotCard" + i, Vector2.zero, Vector2.zero,
                    Vector2.zero, new Vector2(x, y), new Vector2(CardWidth, CardHeight));
                Img(card, "Bg", MenuTheme.Alpha(MenuTheme.A1, 0.82f), 0f, 0f, CardWidth, CardHeight);
                if (_art[i] != null)
                    Raw(card, "Art", _art[i], Color.white, 0f, 0f, CardWidth, CardHeight, CardUv(i));
                else
                    Img(card, "ArtFallback", MenuTheme.Alpha(MenuTheme.A2, 1f), 0f, 0f, CardWidth, CardHeight);

                Img(card, "Panel", MenuTheme.Alpha(MenuTheme.A1, 0.92f), 0f, 0f, CardWidth, 74f);
                Txt(card, "Index", pilot.number, MenuFonts.Mono, 11f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    14f, 52f, 40f, 16f, 0f);
                var title = Txt(card, "Name", pilot.pilotName, MenuFonts.DisplayCondensedSemi, 24f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    14f, 24f, CardWidth - 28f, 30f, 0f);
                Txt(card, "Craft", pilot.aircraftName, MenuFonts.LabelCondensed, 9f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    14f, 8f, CardWidth - 28f, 14f, 2f);

                UiFactory.Frame(card, "BaseFrame", MenuTheme.Alpha(MenuTheme.A3, 0.65f),
                    0f, 0f, CardWidth, CardHeight);
                var focusFrame = UiFactory.Frame(card, "FocusFrame", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    0f, 0f, CardWidth, CardHeight);
                var underline = Img(card, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    0f, 0f, CardWidth, 3f);

                int captured = i;
                var button = card.gameObject.AddComponent<MenuButton>();
                button.Configure(card, title, null, null, null, underline, null,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                    MenuTheme.Alpha(MenuTheme.S2, 1f), () =>
                    {
                        MenuSession.SelectedIndex = captured;
                        Navigate(MenuNav.Garage);
                    }, focusFrame);
                Focus.Add(button);
            }
        }

        void BuildFooter(Transform root)
        {
            Rule(root, "FooterRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f), 0f, 1000f, 1920f, 1f);
            Keycap(root, "ESC", "BACK", 64f, 38f, 38f);
            Keycap(root, "ENTER", "SELECT", 1640f, 38f, 52f);
            Txt(root, "Hint", "LEFT / RIGHT  PREVIEW      ENTER  SELECT      ESC  BACK",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Center, 660f, 44f, 600f, 16f, 5f);
        }

        void Preview(int index)
        {
            var pilot = MenuSession.At(index);
            if (pilot == null) return;

            _name.text = pilot.pilotName;
            _call.text = "// " + pilot.callsign;
            _craft.text = pilot.aircraftName + " / " + pilot.aircraftClass;
            _bio.text = pilot.bio;

            if (_heroArt != null)
            {
                _heroArt.texture = _art[index];
                _heroArt.uvRect = HeroUv(index);
                _heroArt.enabled = _art[index] != null;
            }

            SetBars(_speed, pilot.statSpeed);
            SetBars(_handling, pilot.statTurn);
            SetBars(_drift, pilot.statBoost);
        }

        static void SetBars(Image[] bars, int value)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                if (bars[i] == null) continue;
                bars[i].color = i < value
                    ? MenuTheme.Alpha(MenuTheme.A6, 0.9f)
                    : MenuTheme.Alpha(MenuTheme.A3, 0.35f);
            }
        }

        static Rect CardUv(int index)
        {
            switch (index)
            {
                case 0: return new Rect(0f, 0.32f, 1f, 0.68f);
                case 1: return new Rect(0.58f, 0.42f, 0.30f, 0.58f);
                case 2: return new Rect(0.33f, 0.42f, 0.30f, 0.58f);
                default: return new Rect(0.30f, 0.05f, 0.40f, 0.90f);
            }
        }

        static Rect HeroUv(int index)
        {
            switch (index)
            {
                case 0: return new Rect(0f, 0f, 1f, 1f);
                case 1: return new Rect(0.61f, 0.42f, 0.17f, 0.58f);
                case 2: return new Rect(0.39f, 0.42f, 0.17f, 0.58f);
                default: return new Rect(0.36f, 0.05f, 0.27f, 0.90f);
            }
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

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Game mode selection: four large photographic cards, one gold selected state,
    /// keyboard/gamepad focus, and a quiet confirm/cancel footer.
    /// </summary>
    public class GameModeScreen : MenuScreen
    {
        const int CardCount = 4;
        const float CardWidth = 416f;
        const float CardHeight = 580f;
        const float CardGap = 24f;
        const float CardY = 250f;
        const float ArtHeight = 360f;

        static readonly string[] Modes =
        {
            "TIME TRIAL",
            "GHOST RACE",
            "FRIEND LOBBY",
            "MULTIPLAYER"
        };

        static readonly string[] Blurbs =
        {
            "Brazil time trial.",
            "Unavailable in this build.",
            "Create a room.",
            "Compete online."
        };

        static readonly string[] ArtNames =
        {
            "CanyonPreview",
            "GameModeGhost",
            "GameModeLobby",
            "GameModeMultiplayer"
        };

        protected override void Build()
        {
            var root = transform;

            var backdrop = Resources.Load<Texture2D>("GameModeBackground");
            if (backdrop != null)
                Raw(root, "Background", backdrop, Color.white, 0f, 0f, 1920f, 1080f,
                    new Rect(0f, 0f, 1f, 1f));
            else
                UiFactory.Panel(root, "Background", MenuTheme.Alpha(MenuTheme.A1, 1f), 0f, 0f, 0f, 0f);

            UiFactory.Panel(root, "Scrim", MenuTheme.Alpha(MenuTheme.A1, 0.56f), 0f, 0f, 0f, 0f);
            UiFactory.Panel(root, "FooterScrim", MenuTheme.Alpha(MenuTheme.A1, 0.78f), 0f, 0f, 0f, 1010f);

            BuildHeader(root);
            BuildCards(root);
            BuildFooter(root);
            BuildFrame(root);
        }

        protected override void OnHorizontal(int direction)
        {
            Focus.Move(direction);
        }

        protected override void OnBack()
        {
            Navigate(MenuNav.MainMenu);
        }

        void BuildHeader(Transform root)
        {
            Img(root, "Slash", MenuTheme.Alpha(MenuTheme.R1, 1f), 64f, 986f, 6f, 42f);
            Txt(root, "Kicker", "GAME MODE SELECTION", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                84f, 996f, 520f, 18f, 8f);
            Txt(root, "Heading", "SELECT MODE", MenuFonts.DisplayCondensed, 78f,
                MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                64f, 904f, 760f, 94f, -2f);

            Txt(root, "Meta", "RACE CONTROL // 01", MenuFonts.LabelCondensed, 11f,
                MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                1500f, 996f, 356f, 16f, 6f);
            Txt(root, "Season", "CANYON CIRCUIT // SEASON 01", MenuFonts.LabelCondensed, 13f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Right,
                1500f, 964f, 356f, 20f, 4f);
            Rule(root, "HeaderRule", MenuTheme.Alpha(MenuTheme.A3, 0.55f), 64f, 884f, 1792f, 1f);
        }

        void BuildCards(Transform root)
        {
            for (int i = 0; i < CardCount; i++)
            {
                float x = 80f + i * (CardWidth + CardGap);
                var card = UiFactory.AddRect(root, "ModeCard" + i, Vector2.zero, Vector2.zero,
                    Vector2.zero, new Vector2(x, CardY), new Vector2(CardWidth, CardHeight));

                Img(card, "Bg", MenuTheme.Alpha(MenuTheme.A1, 0.82f), 0f, 0f, CardWidth, CardHeight);

                var art = Resources.Load<Texture2D>(ArtNames[i]);
                if (art != null)
                    Raw(card, "Art", art, Color.white, 0f, CardHeight - ArtHeight,
                        CardWidth, ArtHeight, CardUv(art));
                else
                    Img(card, "ArtFallback", MenuTheme.Alpha(MenuTheme.A2, 1f),
                        0f, CardHeight - ArtHeight, CardWidth, ArtHeight);

                Img(card, "Panel", MenuTheme.Alpha(MenuTheme.A1, 0.94f),
                    0f, 0f, CardWidth, CardHeight - ArtHeight);

                Img(card, "IndexPlate", MenuTheme.Alpha(MenuTheme.A1, 0.78f),
                    16f, CardHeight - 50f, 58f, 32f);
                Txt(card, "Index", (i + 1).ToString("00"), MenuFonts.Mono, 14f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    26f, CardHeight - 44f, 40f, 22f, 0f);

                var title = Txt(card, "Name", Modes[i], MenuFonts.DisplayCondensedSemi, 32f,
                    MenuTheme.Alpha(MenuTheme.A6, 1f), TextAlignmentOptions.Left,
                    20f, 150f, CardWidth - 40f, 40f, 0f);
                Txt(card, "Blurb", Blurbs[i], MenuFonts.LabelCondensed, 13f,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                    20f, 116f, CardWidth - 40f, 22f, 4f);
                Txt(card, "Tag", "MODE 0" + (i + 1), MenuFonts.LabelCondensed, 9f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Left,
                    20f, 26f, 120f, 16f, 6f);
                if (i == 1)
                    Txt(card, "Unavailable", "UNAVAILABLE", MenuFonts.LabelCondensed, 9f,
                        MenuTheme.Alpha(MenuTheme.R1, 1f), TextAlignmentOptions.Right,
                        250f, 26f, 146f, 16f, 5f);

                UiFactory.Frame(card, "BaseFrame", MenuTheme.Alpha(MenuTheme.A3, 0.65f),
                    0f, 0f, CardWidth, CardHeight);
                var focusFrame = UiFactory.Frame(card, "FocusFrame", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    0f, 0f, CardWidth, CardHeight);
                var underline = Img(card, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                    0f, 0f, CardWidth, 3f);

                var button = card.gameObject.AddComponent<MenuButton>();
                button.Configure(card, title, null, null, null, underline, null,
                    MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                    MenuTheme.Alpha(MenuTheme.S2, 1f), ModeAction(i), focusFrame);
                Focus.Add(button);
            }
        }

        System.Action ModeAction(int index)
        {
            switch (index)
            {
                case 0:
                    // Time Trial goes straight into the Brazil run. The UI branch
                    // can be opened without Brazil until it is merged into the
                    // gameplay project, so keep FlightTest as a safe fallback.
                    return () =>
                    {
                        string scene = MenuNav.CanLoad(MenuNav.Brazil)
                            ? MenuNav.Brazil
                            : MenuNav.Race;
                        Navigate(scene);
                    };
                case 1:
                    return () => ShowToast("GHOST RACE  //  NOT AVAILABLE");
                case 2:
                    return () => ShowToast("FRIEND LOBBY  //  NOT YET WIRED");
                default:
                    return () => ShowToast("MULTIPLAYER  //  NOT YET WIRED");
            }
        }

        void BuildFooter(Transform root)
        {
            Rule(root, "FooterRule", MenuTheme.Alpha(MenuTheme.A3, 0.45f), 0f, 1010f, 1920f, 1f);
            Keycap(root, "ESC", "BACK", 64f, 24f, 38f);
            Keycap(root, "ENTER", "CONFIRM", 1640f, 24f, 52f);

            Txt(root, "Hint", "LEFT / RIGHT  SELECT      ENTER  CONFIRM      ESC  BACK",
                MenuFonts.LabelCondensed, 10f, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Center, 660f, 30f, 600f, 16f, 5f);
        }

        void BuildFrame(Transform root)
        {
            Color frame = MenuTheme.Alpha(MenuTheme.A6, 0.12f);
            Rule(root, "FrameTop", frame, 0f, 1079f, 1920f, 1f);
            Rule(root, "FrameBottom", frame, 0f, 0f, 1920f, 1f);
            Rule(root, "FrameLeft", frame, 0f, 0f, 1f, 1080f);
            Rule(root, "FrameRight", frame, 1919f, 0f, 1f, 1080f);
        }

        static Rect CardUv(Texture2D texture)
        {
            float source = texture.width / (float)texture.height;
            float target = CardWidth / ArtHeight;
            if (source > target)
            {
                float width = target / source;
                return new Rect((1f - width) * 0.5f, 0f, width, 1f);
            }

            float height = source / target;
            return new Rect(0f, (1f - height) * 0.5f, 1f, height);
        }

        static void Keycap(Transform root, string key, string action, float x, float y, float width)
        {
            var box = Img(root, "Key_" + key, MenuTheme.Alpha(MenuTheme.A2, 0.85f), x, y, width, 22f);
            UiFactory.Frame(box.rectTransform, "Border", MenuTheme.Alpha(MenuTheme.A3, 0.9f), 0f, 0f, width, 22f);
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

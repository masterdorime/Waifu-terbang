using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>Shared button recipes so every screen speaks the same focus language.</summary>
    public static class MenuButtonFactory
    {
        public static MenuButton Primary(Transform parent, string name, string label,
            string index, string suffix, Vector2 position, Vector2 size, Action action)
        {
            var rt = UiFactory.AddRect(parent, name,
                Vector2.zero, Vector2.zero, Vector2.zero, position, size);

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            var marker = UiFactory.AddImage(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f),
                Vector2.zero, Vector2.zero, new Vector2(0f, 0.5f),
                new Vector2(0f, size.y * 0.32f), new Vector2(5f, size.y * 0.38f));

            var text = UiFactory.AddText(rt, "Label", label,
                MenuFonts.Display, Mathf.Round(size.y * 0.64f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(26f, size.y * 0.16f), new Vector2(size.x - 190f, size.y * 0.76f), -1f);

            var prefix = UiFactory.AddText(rt, "Prefix", index,
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(28f, size.y - 22f), new Vector2(280f, 14f), 5f);

            var suffixText = UiFactory.AddText(rt, "Suffix", suffix,
                MenuFonts.BodySemi, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(size.x - 160f, size.y * 0.24f), new Vector2(132f, 16f), 4f);

            var underline = UiFactory.AddImage(rt, "Underline", MenuTheme.Alpha(MenuTheme.S2, 0f),
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(26f, size.y * 0.10f), new Vector2(size.x - 52f, 2f));

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, prefix, suffixText, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A6, 1f), MenuTheme.Alpha(MenuTheme.S2, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), action);
            return button;
        }

        /// <summary>
        /// Compact bordered action used in settings and the local-music screen.
        /// The idle frame makes it read as a control; focus adds the signal accent.
        /// </summary>
        public static MenuButton Compact(Transform parent, string name, string label,
            string hint, Vector2 position, Vector2 size, Action action, bool danger = false)
        {
            var rt = UiFactory.AddRect(parent, name,
                Vector2.zero, Vector2.zero, Vector2.zero, position, size);

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f),
                0f, 0f, 0f, 0f);
            UiFactory.Frame(rt, "Border", MenuTheme.Alpha(MenuTheme.A3, 0.32f),
                0f, 0f, size.x, size.y);

            Color accent = danger ? MenuTheme.Solid(MenuTheme.R1) : MenuTheme.Solid(MenuTheme.S2);
            Color accentClear = accent;
            accentClear.a = 0f;
            var marker = UiFactory.AddImage(rt, "Marker", MenuTheme.Alpha(MenuTheme.A3, 0f),
                Vector2.zero, Vector2.zero, new Vector2(0f, 0.5f),
                new Vector2(0f, size.y * 0.5f), new Vector2(3f, size.y * 0.52f));

            var text = UiFactory.AddText(rt, "Label", label, MenuFonts.BodySemi, 16f,
                MenuTheme.Alpha(MenuTheme.A5, 1f), TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(18f, Mathf.Round((size.y - 22f) * 0.5f)),
                new Vector2(size.x - 134f, 22f), 1f);

            TMP_Text hintText = null;
            if (!string.IsNullOrEmpty(hint))
            {
                hintText = UiFactory.AddText(rt, "Hint", hint, MenuFonts.Mono, 9f,
                    MenuTheme.Alpha(MenuTheme.A4, 1f), TextAlignmentOptions.Right,
                    Vector2.zero, Vector2.zero, Vector2.zero,
                    new Vector2(size.x - 116f, Mathf.Round((size.y - 16f) * 0.5f)),
                    new Vector2(98f, 16f), 3f);
            }

            var underline = UiFactory.AddImage(rt, "Underline", accentClear,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(18f, 6f), new Vector2(size.x - 36f, 2f));
            var focusFrame = UiFactory.Frame(rt, "FocusFrame", accentClear,
                0f, 0f, size.x, size.y);

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, null, hintText, marker, underline, bg,
                MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                accent, action, focusFrame);
            return button;
        }

        public static MenuButton Route(Transform parent, string name, string label,
            string index, Vector2 position, Vector2 size, Action action)
        {
            var rt = UiFactory.AddRect(parent, name,
                Vector2.zero, Vector2.zero, Vector2.zero, position, size);

            var bg = UiFactory.Panel(rt, "Bg", MenuTheme.Alpha(MenuTheme.A2, 0f), 0f, 0f, 0f, 0f);
            var number = UiFactory.AddText(rt, "Index", index,
                MenuFonts.BodyMedium, MenuTheme.TypeMicro, MenuTheme.Alpha(MenuTheme.A4, 1f),
                TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(0f, size.y * 0.30f), new Vector2(40f, 16f), 3f);

            var text = UiFactory.AddText(rt, "Label", label,
                MenuFonts.BodySemi, 15f, MenuTheme.Alpha(MenuTheme.A5, 1f),
                TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(0f, size.y * 0.20f), new Vector2(size.x - 30f, 24f), 3f);

            var marker = UiFactory.AddImage(rt, "Marker", MenuTheme.Alpha(MenuTheme.S2, 0f),
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(size.x - 6f, size.y * 0.20f), new Vector2(3f, size.y * 0.60f));

            var button = rt.gameObject.AddComponent<MenuButton>();
            button.Configure(rt, text, number, null, marker, null, bg,
                MenuTheme.Alpha(MenuTheme.A5, 1f), MenuTheme.Alpha(MenuTheme.A6, 1f),
                MenuTheme.Alpha(MenuTheme.S2, 1f), action);
            return button;
        }
    }
}

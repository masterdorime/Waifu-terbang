using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// Small uGUI construction kit. Layout is code-driven so scenes stay tiny and merge-safe.
    /// Everything here runs at scene load; nothing here is called per frame.
    /// </summary>
    public static class UiFactory
    {
        static Texture2D _dither;
        static Sprite _frameSprite;

        public static RectTransform AddRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name,
            float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            var rt = AddRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image AddImage(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            var rt = AddRect(parent, name, anchorMin, anchorMax, pivot, anchoredPosition, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Panel(Transform parent, string name, Color color,
            float left, float bottom, float right, float top)
        {
            var rt = Stretch(parent, name, left, bottom, right, top);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI AddText(Transform parent, string name, string content,
            TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 rectSize,
            float characterSpacing = 0f, bool wrap = false)
        {
            var rt = AddRect(parent, name, anchorMin, anchorMax, pivot, anchoredPosition, rectSize);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font != null ? font : MenuFonts.Body;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.characterSpacing = characterSpacing;
            text.text = content;
            return text;
        }

        /// <summary>Thin 9-slice frame for card focus/selection states.</summary>
        public static Image Frame(Transform parent, string name, Color color,
            float x, float y, float width, float height)
        {
            var rt = AddRect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(x, y), new Vector2(width, height));
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = FrameSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Sprite FrameSprite
        {
            get
            {
                if (_frameSprite != null) return _frameSprite;

                const int S = 32;
                const int B = 2;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
                {
                    name = "MenuFrame",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color32[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        bool edge = x < B || y < B || x >= S - B || y >= S - B;
                        pixels[y * S + x] = edge
                            ? new Color32(255, 255, 255, 255)
                            : new Color32(255, 255, 255, 0);
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                _frameSprite = Sprite.Create(tex, new Rect(0f, 0f, S, S),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(6f, 6f, 6f, 6f));
                _frameSprite.name = "MenuFrame";
                return _frameSprite;
            }
        }

        public static Image Rule(Transform parent, string name, Color color,
            float left, float bottom, float width, float height)
        {
            return AddImage(parent, name, color,
                Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(left, bottom), new Vector2(width, height));
        }

        /// <summary>
        /// A 2×2 ordered dither that matches the world renderer's screen-door pattern.
        /// Draw it over gradients at low alpha; never use it as flat decoration.
        /// </summary>
        public static Texture2D DitherTexture
        {
            get
            {
                if (_dither == null)
                {
                    _dither = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    {
                        name = "MenuDither2x2",
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Repeat
                    };
                    _dither.SetPixels32(new[]
                    {
                        new Color32(255, 255, 255, 255),
                        new Color32(255, 255, 255, 0),
                        new Color32(255, 255, 255, 0),
                        new Color32(255, 255, 255, 255)
                    });
                    _dither.Apply(false, true);
                }
                return _dither;
            }
        }

        public static RawImage Dither(Transform parent, string name, Color tint,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            var rt = AddRect(parent, name, anchorMin, anchorMax, pivot, anchoredPosition, size);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = DitherTexture;
            raw.color = tint;
            raw.raycastTarget = false;
            raw.uvRect = new Rect(0f, 0f, size.x * 0.5f, size.y * 0.5f);
            return raw;
        }

        /// <summary>
        /// Horizontal one-colour fade. The only permitted gradient, and it must be dithered.
        /// </summary>
        public static RawImage HorizontalFade(Transform parent, string name, Color32 color,
            float startAlpha, float endAlpha, float left, float bottom, float right, float top)
        {
            const int Steps = 64;
            var texture = new Texture2D(Steps, 1, TextureFormat.RGBA32, false)
            {
                name = name + "_Fade",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[Steps];
            for (int i = 0; i < Steps; i++)
            {
                float t = i / (float)(Steps - 1);
                float a = Mathf.Lerp(startAlpha, endAlpha, t);
                pixels[i] = new Color32(color.r, color.g, color.b, (byte)(Mathf.Clamp01(a) * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var rt = Stretch(parent, name, left, bottom, right, top);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            return raw;
        }

        /// <summary>L-shaped corner brackets for the industrial frame language.</summary>
        public static void Corners(Transform parent, float left, float bottom, float right, float top,
            float length, float thickness, Color color)
        {
            // Bottom-left
            Rule(parent, "CornerBL_H", color, left, bottom, length, thickness);
            Rule(parent, "CornerBL_V", color, left, bottom, thickness, length);
            // Bottom-right
            Rule(parent, "CornerBR_H", color, right - length, bottom, length, thickness);
            Rule(parent, "CornerBR_V", color, right - thickness, bottom, thickness, length);
            // Top-left
            Rule(parent, "CornerTL_H", color, left, top - thickness, length, thickness);
            Rule(parent, "CornerTL_V", color, left, top - length, thickness, length);
            // Top-right
            Rule(parent, "CornerTR_H", color, right - length, top - thickness, length, thickness);
            Rule(parent, "CornerTR_V", color, right - thickness, top - length, thickness, length);
        }
    }
}

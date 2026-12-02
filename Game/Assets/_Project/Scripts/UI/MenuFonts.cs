using TMPro;
using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// Font pair committed to the project: Barlow (grotesque) + Barlow Condensed (headings).
    /// Both are SIL Open Font Licence 1.1; the licence permits app embedding.
    /// </summary>
    [CreateAssetMenu(menuName = "Sora/UI/Menu Fonts", fileName = "MenuFonts")]
    public class MenuFonts : ScriptableObject
    {
        public TMP_FontAsset display;
        public TMP_FontAsset displaySemi;
        public TMP_FontAsset body;
        public TMP_FontAsset bodyMedium;
        public TMP_FontAsset bodySemi;

        static MenuFonts _instance;

        public static MenuFonts Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<MenuFonts>("MenuFonts");
                return _instance;
            }
        }

        public static TMP_FontAsset Display => Resolve(Instance != null ? Instance.display : null);
        public static TMP_FontAsset DisplaySemi => Resolve(Instance != null ? Instance.displaySemi : null);
        public static TMP_FontAsset Body => Resolve(Instance != null ? Instance.body : null);
        public static TMP_FontAsset BodyMedium => Resolve(Instance != null ? Instance.bodyMedium : null);
        public static TMP_FontAsset BodySemi => Resolve(Instance != null ? Instance.bodySemi : null);

        static TMP_FontAsset Resolve(TMP_FontAsset font)
        {
            if (font != null) return font;
            return TMP_Settings.defaultFontAsset;
        }
    }
}

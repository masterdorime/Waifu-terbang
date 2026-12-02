using TMPro;
using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// High-fidelity UI type: HarmonyOS Sans (headings/body/logo) + Iosevka (numbers/technical).
    /// HarmonyOS Sans is free for commercial use and embedding under the HarmonyOS Sans Fonts
    /// License Agreement; it must be credited and may not be modified. Iosevka is SIL OFL 1.1.
    /// </summary>
    [CreateAssetMenu(menuName = "Sora/UI/Menu Fonts", fileName = "MenuFonts")]
    public class MenuFonts : ScriptableObject
    {
        public TMP_FontAsset display;
        public TMP_FontAsset displaySemi;
        public TMP_FontAsset body;
        public TMP_FontAsset bodyMedium;
        public TMP_FontAsset bodySemi;
        public TMP_FontAsset mono;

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
        public static TMP_FontAsset Mono => Resolve(Instance != null ? Instance.mono : null);

        static TMP_FontAsset Resolve(TMP_FontAsset font)
        {
            if (font != null) return font;
            return TMP_Settings.defaultFontAsset;
        }
    }
}

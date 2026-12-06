using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// Menu-only cinematic atmosphere preset. The Main Menu builder reads this asset
    /// for light temperatures, god-ray strength, dust, fog and post values so the look
    /// can be tuned without editing the scene builder.
    /// </summary>
    [CreateAssetMenu(menuName = "Sora/Menu Atmosphere Preset")]
    public sealed class MenuAtmospherePreset : ScriptableObject
    {
        [Header("Key / fill / rim")]
        public float keyKelvin = 5400f;
        public float keyIntensity = 10f;
        public float fillKelvin = 7600f;
        public float fillIntensity = 8f;
        public float rimKelvin = 6800f;
        public float rimIntensity = 9f;

        [Header("Practicals")]
        public float practicalKelvin = 3100f;
        public float practicalIntensity = 4.5f;
        public float practicalRange = 30f;

        [Header("Atmosphere")]
        public Color fogColor = new Color(0.10f, 0.10f, 0.115f);
        public float fogDensity = 0.0045f;
        public float godRayIntensity = 0.45f;
        public int godRayCount = 5;
        public float dustDensity = 40f;
        public float dustSize = 0.085f;

        [Header("Grade")]
        public float exposure = 0.20f;
        public float contrast = 10f;
        public float saturation = 3f;
        public float bloomThreshold = 1.16f;
        public float bloomIntensity = 0.075f;
        public float vignette = 0.18f;
        public float grain = 0.04f;
        public float dofStart = 20f;
        public float dofEnd = 56f;
        public float dofRadius = 1.3f;
    }
}

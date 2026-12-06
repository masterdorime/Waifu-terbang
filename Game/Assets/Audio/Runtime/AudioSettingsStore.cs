using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// Volume state for every bus, persisted in PlayerPrefs and pushed to the
    /// AudioMixer. Sliders are linear 0..1; mixer parameters are dB.
    /// </summary>
    public static class AudioSettingsStore
    {
        const string Prefix = "sora.audio.";
        static readonly float[] Defaults =
        {
            0.80f, // Master
            0.70f, // Music
            0.90f, // Aircraft
            0.90f, // RacingSFX
            0.90f, // DriftBoost
            0.80f, // UI
            0.60f, // Environment
            0.80f  // Multiplayer
        };

        static readonly float[] Values = new float[8];

        public static bool Muted { get; private set; }

        static AudioSettingsStore()
        {
            for (int i = 0; i < Values.Length; i++) Values[i] = Defaults[i];
        }

        public static void Load()
        {
            for (int i = 0; i < Values.Length; i++)
                Values[i] = PlayerPrefs.GetFloat(Prefix + ((AudioBus)i), Defaults[i]);
            Muted = PlayerPrefs.GetInt(Prefix + "muted", 0) == 1;
        }

        public static float Get(AudioBus bus) => Values[(int)bus];

        public static void Set(AudioBus bus, float linear)
        {
            Values[(int)bus] = Mathf.Clamp01(linear);
            PlayerPrefs.SetFloat(Prefix + bus, Values[(int)bus]);
        }

        public static void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(Prefix + "muted", muted ? 1 : 0);
        }

        public static void Save() => PlayerPrefs.Save();

        public static void ResetToDefaults()
        {
            for (int i = 0; i < Values.Length; i++)
            {
                Values[i] = Defaults[i];
                PlayerPrefs.SetFloat(Prefix + ((AudioBus)i), Values[i]);
            }
            Muted = false;
            PlayerPrefs.SetInt(Prefix + "muted", 0);
            PlayerPrefs.Save();
        }

        public static void Apply(AudioManager manager)
        {
            if (manager == null) return;
            for (int i = 0; i < Values.Length; i++)
                manager.SetBusVolume((AudioBus)i, Muted ? 0f : Values[i]);
        }

        /// <summary>Linear 0..1 to mixer dB. 0 is silence, 1 is 0 dB.</summary>
        public static float LinearToDb(float linear)
        {
            if (linear <= 0.0001f) return -80f;
            return Mathf.Clamp(Mathf.Log10(linear) * 20f, -80f, 0f);
        }
    }
}

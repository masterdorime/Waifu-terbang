using UnityEngine;

namespace Sora.Audio
{
    /// <summary>Static UI sound vocabulary. One call per interaction.</summary>
    public static class UIAudioController
    {
        public static void Nav() => Sfx.Play("ui_nav");
        public static void Hover() => Sfx.Play("ui_nav", null, 0.7f);
        public static void Select() => Sfx.Play("ui_select");
        public static void Confirm() => Sfx.Play("ui_confirm");
        public static void Back() => Sfx.Play("ui_back");
        public static void Deny() => Sfx.Play("ui_deny");
        public static void Notify() => Sfx.Play("ui_notify");
        public static void Boot() => Sfx.Play("ui_boot");
        public static void Menu() => Sfx.Play("ui_menu");
        public static void Leave() => Sfx.Play("ui_leave");
        public static void Glitch() => Sfx.Play("ui_glitch");
        public static void RoomJoin() => Sfx.Play("ui_room_join");
    }

    /// <summary>
    /// Bind this to the settings screen. Every setter updates the mixer and
    /// saves immediately, so a restart restores the same values.
    /// </summary>
    public class AudioSettingsController : MonoBehaviour
    {
        public float Master => AudioSettingsStore.Get(AudioBus.Master);
        public float Music => AudioSettingsStore.Get(AudioBus.Music);
        public float Aircraft => AudioSettingsStore.Get(AudioBus.Aircraft);
        public float RacingSfx => AudioSettingsStore.Get(AudioBus.RacingSFX);
        public float DriftBoost => AudioSettingsStore.Get(AudioBus.DriftBoost);
        public float Ui => AudioSettingsStore.Get(AudioBus.UI);
        public float Environment => AudioSettingsStore.Get(AudioBus.Environment);
        public bool Muted => AudioSettingsStore.Muted;

        public void SetMaster(float v) => Set(AudioBus.Master, v);
        public void SetMusic(float v) => Set(AudioBus.Music, v);
        public void SetAircraft(float v) => Set(AudioBus.Aircraft, v);
        public void SetRacingSfx(float v) => Set(AudioBus.RacingSFX, v);
        public void SetDriftBoost(float v) => Set(AudioBus.DriftBoost, v);
        public void SetUi(float v) => Set(AudioBus.UI, v);
        public void SetEnvironment(float v) => Set(AudioBus.Environment, v);

        public void SetMuted(bool muted)
        {
            AudioSettingsStore.SetMuted(muted);
            AudioSettingsStore.Apply(AudioManager.Instance);
            AudioSettingsStore.Save();
        }

        /// <summary>Call after loading a screen so sliders show real values.</summary>
        public static void ApplySaved()
        {
            AudioSettingsStore.Load();
            AudioSettingsStore.Apply(AudioManager.Instance);
        }

        static void Set(AudioBus bus, float v)
        {
            v = Mathf.Clamp01(v);
            if (Mathf.Approximately(AudioSettingsStore.Get(bus), v)) return;

            AudioSettingsStore.Set(bus, v);
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetBusVolume(bus, v);
        }
    }
}

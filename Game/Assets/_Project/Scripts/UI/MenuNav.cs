using UnityEngine;

namespace Sora.UI
{
    public static class MenuNav
    {
        public const string MainMenu = "MainMenu";
        public const string GameMode = "GameModeSelect";
        public const string Pause = "PauseMenu";
        public const string CharacterSelect = "CharacterSelect";
        public const string Garage = "Garage";
        public const string Results = "Results";
        public const string Settings = "Settings";
        public const string Music = "Music";
        public const string Brazil = "Brazil";
        public const string Race = "FlightTest";

        public static bool CanLoad(string sceneName)
        {
            return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }
    }
}

using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// Tiny cross-scene menu state. Scene loads destroy objects, statics survive.
    /// No per-frame calls; everything here runs on a button press or scene load.
    /// </summary>
    public static class MenuSession
    {
        const string PrefKey = "sora.menu.pilot";

        static RosterDefinition _roster;
        static int _selected = -1;

        /// <summary>Scene to return to when leaving a secondary menu such as Settings.</summary>
        public static string ReturnScene = MenuNav.MainMenu;

        /// <summary>Scene to return to after the Local Music screen.</summary>
        public static string MusicReturnScene = MenuNav.MainMenu;

        public static RosterDefinition Roster
        {
            get
            {
                if (_roster == null)
                {
                    _roster = Resources.Load<RosterDefinition>("Roster");
                    if (_roster == null)
                    {
                        // Menu scenes must not fail because the asset was not imported.
                        _roster = RosterFactory.CreateDefault();
                    }
                }
                return _roster;
            }
        }

        public static int PilotCount => Roster.pilots != null ? Roster.pilots.Length : 0;

        public static int SelectedIndex
        {
            get
            {
                if (_selected < 0)
                    _selected = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Mathf.Max(0, PilotCount - 1));
                return _selected;
            }
            set
            {
                int count = PilotCount;
                _selected = count > 0 ? Mathf.Clamp(value, 0, count - 1) : 0;
                PlayerPrefs.SetInt(PrefKey, _selected);
            }
        }

        public static PilotDefinition Current
        {
            get
            {
                var pilots = Roster.pilots;
                if (pilots == null || pilots.Length == 0) return null;
                return pilots[SelectedIndex];
            }
        }

        public static void Cycle(int delta)
        {
            int count = PilotCount;
            if (count == 0) return;
            SelectedIndex = (SelectedIndex + delta + count) % count;
        }

        public static PilotDefinition At(int index)
        {
            var pilots = Roster.pilots;
            if (pilots == null || pilots.Length == 0) return null;
            return pilots[Mathf.Clamp(index, 0, pilots.Length - 1)];
        }
    }
}

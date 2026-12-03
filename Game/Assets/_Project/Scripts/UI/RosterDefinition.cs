using System;
using UnityEngine;

namespace Sora.UI
{
    [Serializable]
    public class PilotDefinition
    {
        public string id;
        public string pilotName;
        public string callsign;
        public string aircraftName;
        public string aircraftClass;
        public string number;

        public Color liveryMain;
        public Color liverySecondary;
        public Color liveryAccent;
        public Color signature;

        [Range(1, 5)] public int statSpeed = 3;
        [Range(1, 5)] public int statTurn = 3;
        [Range(1, 5)] public int statBoost = 3;

        [TextArea(2, 4)] public string driftProfile;
        public string ultimateName;
        [TextArea(2, 4)] public string bio;
    }

    [CreateAssetMenu(menuName = "Sora/UI/Roster", fileName = "Roster")]
    public class RosterDefinition : ScriptableObject
    {
        public PilotDefinition[] pilots = Array.Empty<PilotDefinition>();
    }

    /// <summary>
    /// Placeholder roster used until the owner supplies character/aircraft names and art.
    /// Deliberately small: three pairings are enough to exercise select, garage and podium.
    /// </summary>
    public static class RosterFactory
    {
        public static RosterDefinition CreateDefault()
        {
            var roster = ScriptableObject.CreateInstance<RosterDefinition>();
            roster.name = "Roster";
            roster.pilots = new[]
            {
                new PilotDefinition
                {
                    id = "canti",
                    pilotName = "CANTI",
                    callsign = "ATOMIC",
                    aircraftName = "MIG-35",
                    aircraftClass = "MULTIROLE",
                    number = "01",
                    liveryMain = MenuTheme.Solid(MenuTheme.B4),
                    liverySecondary = MenuTheme.Solid(MenuTheme.E2),
                    liveryAccent = MenuTheme.Solid(MenuTheme.E4),
                    signature = MenuTheme.Solid(MenuTheme.B4),
                    statSpeed = 4,
                    statTurn = 4,
                    statBoost = 3,
                    driftProfile = "Runs on atomic batteries. Never flinches.",
                    ultimateName = "ATOMIC KNUCKLE",
                    bio = "A robot with a guitar case and no patience for formation flying."
                },
                new PilotDefinition
                {
                    id = "ren",
                    pilotName = "REN",
                    callsign = "NIGHTJAR",
                    aircraftName = "ONYX VULTURE",
                    aircraftClass = "ATTACK",
                    number = "13",
                    liveryMain = MenuTheme.Solid(MenuTheme.E3),
                    liverySecondary = MenuTheme.Solid(MenuTheme.A2),
                    liveryAccent = MenuTheme.Solid(MenuTheme.E4),
                    signature = MenuTheme.Solid(MenuTheme.E4),
                    statSpeed = 5,
                    statTurn = 2,
                    statBoost = 3,
                    driftProfile = "Brakes hard. Snaps late.",
                    ultimateName = "BLACKOUT DIVE",
                    bio = "Ex-military. Treats every corner as a target."
                },
                new PilotDefinition
                {
                    id = "mira",
                    pilotName = "MIRA",
                    callsign = "DUNE WISP",
                    aircraftName = "SUNLANCE",
                    aircraftClass = "STRIKER",
                    number = "22",
                    liveryMain = MenuTheme.Solid(MenuTheme.E1),
                    liverySecondary = MenuTheme.Solid(MenuTheme.F5),
                    liveryAccent = MenuTheme.Solid(MenuTheme.S1),
                    signature = MenuTheme.Solid(MenuTheme.F5),
                    statSpeed = 3,
                    statTurn = 5,
                    statBoost = 4,
                    driftProfile = "Holds the sweet spot. Wide arcs.",
                    ultimateName = "SOLAR COMET",
                    bio = "Reads the canyon like weather. Never lifts early."
                }
            };
            return roster;
        }
    }
}

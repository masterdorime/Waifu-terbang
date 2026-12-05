using System.Globalization;
using UnityEngine;

namespace Sora.Gameplay
{
    /// <summary>
    /// Command-line switches for development runs, so timing and start position can be changed
    /// without rebuilding:
    /// <code>  -fps 144   -vsync 1   -start 0.7   -diag</code>
    /// </summary>
    public static class LaunchArgs
    {
        static string[] Args => System.Environment.GetCommandLineArgs();

        public static bool Has(string name)
        {
            string[] args = Args;
            for (int i = 0; i < args.Length; i++)
                if (args[i] == name) return true;
            return false;
        }

        public static float Float(string name, float fallback)
        {
            string[] args = Args;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != name) continue;

                if (float.TryParse(args[i + 1], NumberStyles.Float,
                                   CultureInfo.InvariantCulture, out float value))
                    return value;
            }
            return fallback;
        }

        public static int Int(string name, int fallback) => Mathf.RoundToInt(Float(name, fallback));
    }
}

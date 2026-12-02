namespace Sora.Sim
{
    /// <summary>
    /// Turns a combo pattern into a name.
    /// <para>Names are the difference between a mechanic and a vocabulary: Speed Drifters
    /// players say "WCW" and "snap" because the game named those orderings. A combo bar that
    /// only ever shows a number is a number.</para>
    /// </summary>
    public static class ComboNames
    {
        /// <param name="history">Packed last-3 actions, 2 bits each, newest in the low bits.</param>
        /// <param name="variety">Distinct action types in the current chain (1..3).</param>
        public static string For(int history, int variety)
        {
            int newest = history & 0x3;
            int prev = (history >> 2) & 0x3;
            int oldest = (history >> 4) & 0x3;

            const int drift = 1;
            const int reversal = 2;
            const int nitro = 3;

            // Longest / most specific patterns first.
            if (newest == drift && prev == nitro && oldest == drift)
                return "NITRO CHAIN";       // D -> N -> D

            if (newest == drift && prev == reversal && oldest == nitro)
                return "FULL SEND";         // N -> R -> D

            if (variety >= 3)
                return "TRIAD";             // all three move types in one chain

            if (newest == nitro && prev == reversal)
                return "STALL LINK";        // R -> N

            if (newest == nitro && prev == drift)
                return "NITRO LINK";        // D -> N

            if (newest == drift && prev == reversal)
                return "SNAP";              // R -> D

            if (newest == drift && prev == drift && oldest == drift)
                return "TRIPLE";

            if (newest == drift && prev == drift)
                return "DOUBLE";

            if (newest == nitro) return "NITRO";
            if (newest == reversal) return "REVERSAL";
            if (newest == drift) return "DRIFT";

            return string.Empty;
        }
    }
}

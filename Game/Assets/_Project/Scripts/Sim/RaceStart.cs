namespace Sora.Sim
{
    /// <summary>
    /// The start-line timing rule. Kept separate from the view so it can be tested without a
    /// scene, and so a future host can validate the same rule for every client.
    /// </summary>
    public static class RaceStart
    {
        /// <summary>
        /// A launch press is perfect when it lands between GO and <paramref name="window"/>
        /// seconds before it. <paramref name="delta"/> is the countdown remaining at the moment
        /// of the press: zero or negative means it arrived after the lights went out, which is
        /// simply late.
        /// </summary>
        public static bool IsPerfect(float delta, float window) =>
            delta >= 0f && delta <= window;
    }
}

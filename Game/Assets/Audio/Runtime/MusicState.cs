namespace Sora.Audio
{
    /// <summary>Music slots. Global is the fallback for any state without its own track.</summary>
    public enum MusicState
    {
        None = 0,
        Global = 1,
        Menu = 2,
        Garage = 3,
        Lobby = 4,
        Race = 5,
        Results = 6
    }
}

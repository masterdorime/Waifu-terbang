using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// Optional built-in music, for when the project has licensed tracks. Custom
    /// player music always takes priority. Empty by default: the game ships with
    /// no bundled music.
    /// </summary>
    [CreateAssetMenu(menuName = "Sora/Music Library", fileName = "MusicLibrary")]
    public class MusicLibrary : ScriptableObject
    {
        [Serializable]
        public class Track
        {
            public MusicState state = MusicState.Menu;
            public AudioClip clip;
            [Range(0f, 1f)] public float gain = 0.8f;
            public bool loop = true;
        }

        public List<Track> tracks = new List<Track>();

        public Track Pick(MusicState state)
        {
            Track fallback = null;
            foreach (var t in tracks)
            {
                if (t == null || t.clip == null) continue;
                if (t.state == state) return t;
                if (t.state == MusicState.Global && fallback == null) fallback = t;
            }
            return fallback;
        }
    }
}

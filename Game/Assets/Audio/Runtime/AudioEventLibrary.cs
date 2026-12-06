using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// One playable sound. Built by the editor scanner from Assets/Audio, so the
    /// ids are just file names (engine_mid, drift_release, ui_confirm...).
    /// </summary>
    [CreateAssetMenu(menuName = "Sora/Audio Event Library", fileName = "AudioEventLibrary")]
    public class AudioEventLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public AudioClip clip;
            public AudioBus bus = AudioBus.UI;
            [Range(0f, 1f)] public float volume = 1f;
            public Vector2 pitchRange = Vector2.one;
            public bool loop;
            public bool spatial;
            [Min(0f)] public float cooldown = 0.04f;
            [Min(1)] public int maxVoices = 2;
        }

        public List<Entry> entries = new List<Entry>();

        Dictionary<string, Entry> _map;

        public Entry Find(string id)
        {
            if (_map == null) Rebuild();
            return _map.TryGetValue(id, out var e) ? e : null;
        }

        public void Rebuild()
        {
            _map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in entries)
                if (e != null && !string.IsNullOrEmpty(e.id) && e.clip != null)
                    _map[e.id] = e;
        }

        void OnEnable() => _map = null;
    }
}

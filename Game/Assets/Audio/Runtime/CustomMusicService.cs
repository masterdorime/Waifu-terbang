using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sora.Audio
{
    /// <summary>
    /// Player-supplied music. Files are copied into the app's local data folder
    /// and referenced from a small JSON file. Nothing is uploaded, sent over the
    /// network, or bundled with the build.
    /// </summary>
    public static class CustomMusicService
    {
        [Serializable]
        public class Entry
        {
            public MusicState state;
            public string file;
        }

        [Serializable]
        public class Map
        {
            public List<Entry> entries = new List<Entry>();
        }

        static readonly string[] AllowedExtensions = { ".mp3", ".ogg", ".wav", ".aiff", ".aif" };

        static readonly Dictionary<MusicState, string> Files = new Dictionary<MusicState, string>();
        static bool _loaded;

        public static event Action Changed;

        public static string Folder => Path.Combine(Application.persistentDataPath, "CustomMusic");
        static string SettingsPath => Path.Combine(Application.persistentDataPath, "custom_music.json");

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;

            Files.Clear();
            try
            {
                if (!File.Exists(SettingsPath)) return;
                var map = JsonUtility.FromJson<Map>(File.ReadAllText(SettingsPath));
                if (map == null || map.entries == null) return;
                foreach (var e in map.entries)
                {
                    if (e == null || string.IsNullOrEmpty(e.file)) continue;
                    if (File.Exists(Path.Combine(Folder, e.file))) Files[e.state] = e.file;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SoraMusic] Could not read custom music settings: " + ex.Message);
            }
        }

        static void Save()
        {
            var map = new Map();
            foreach (var kv in Files)
                map.entries.Add(new Entry { state = kv.Key, file = kv.Value });

            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(SettingsPath, JsonUtility.ToJson(map, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SoraMusic] Could not save custom music settings: " + ex.Message);
            }
        }

        public static string PathFor(MusicState state)
        {
            Load();
            if (Files.TryGetValue(state, out var file))
            {
                string full = Path.Combine(Folder, file);
                if (File.Exists(full)) return full;
            }

            if (state != MusicState.Global && Files.TryGetValue(MusicState.Global, out var global))
            {
                string full = Path.Combine(Folder, global);
                if (File.Exists(full)) return full;
            }

            return null;
        }

        public static string DisplayName(MusicState state)
        {
            string path = PathFor(state);
            return string.IsNullOrEmpty(path) ? "(none)" : Path.GetFileNameWithoutExtension(path);
        }

        public static bool Has(MusicState state) => !string.IsNullOrEmpty(PathFor(state));

        /// <summary>Copies a player-chosen file into local storage and assigns it to a slot.</summary>
        public static bool Set(MusicState state, string sourcePath)
        {
            Load();
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath)) return false;

            string ext = Path.GetExtension(sourcePath).ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, ext) < 0)
            {
                Debug.LogWarning("[SoraMusic] Unsupported format: " + ext);
                return false;
            }

            try
            {
                Directory.CreateDirectory(Folder);
                string clean = Sanitize(Path.GetFileNameWithoutExtension(sourcePath));
                string target = state.ToString().ToLowerInvariant() + "_" + clean + ext;
                string dest = Path.Combine(Folder, target);

                if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(dest),
                        StringComparison.OrdinalIgnoreCase))
                    File.Copy(sourcePath, dest, true);

                Files[state] = target;
                Save();
                Changed?.Invoke();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SoraMusic] Could not copy music file: " + ex.Message);
                return false;
            }
        }

        /// <summary>Removes the slot and deletes the local copy.</summary>
        public static void Clear(MusicState state)
        {
            Load();
            if (Files.TryGetValue(state, out var file))
            {
                try
                {
                    string full = Path.Combine(Folder, file);
                    if (File.Exists(full)) File.Delete(full);
                }
                catch { /* non-fatal */ }
                Files.Remove(state);
                Save();
                Changed?.Invoke();
            }
        }

        public static void ClearAll()
        {
            Load();
            foreach (var kv in new List<KeyValuePair<MusicState, string>>(Files))
            {
                try
                {
                    string full = Path.Combine(Folder, kv.Value);
                    if (File.Exists(full)) File.Delete(full);
                }
                catch { }
            }
            Files.Clear();
            Save();
            Changed?.Invoke();
        }

        public static AudioType AudioTypeFor(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".mp3": return AudioType.MPEG;
                case ".ogg": return AudioType.OGGVORBIS;
                case ".wav": return AudioType.WAV;
                case ".aiff":
                case ".aif": return AudioType.AIFF;
                default: return AudioType.UNKNOWN;
            }
        }

        public static void OpenFolder()
        {
            Directory.CreateDirectory(Folder);
            Application.OpenURL("file://" + Folder.Replace("\\", "/"));
        }

        static string Sanitize(string name)
        {
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                bool ok = char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.';
                if (!ok) chars[i] = '_';
            }
            return new string(chars).Trim('_');
        }
    }
}

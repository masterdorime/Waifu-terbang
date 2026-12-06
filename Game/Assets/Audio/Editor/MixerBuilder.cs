#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Sora.Audio.EditorTools
{
    /// <summary>
    /// Builds the mixer through Unity's own AudioMixerController API. Hand-written
    /// YAML produced groups but not writable exposed parameters, so this is the
    /// authoritative path.
    /// </summary>
    public static class MixerBuilder
    {
        const string Path = "Assets/Audio/Resources/SoraAudioMixer.mixer";

        static readonly string[] Buses =
        {
            "Music", "Aircraft", "RacingSFX", "DriftBoost", "UI", "Environment", "Multiplayer"
        };

        [MenuItem("Sora/Audio/Rebuild Mixer")]
        public static void Build()
        {
            var controllerType = Find("UnityEditor.Audio.AudioMixerController");
            if (controllerType == null)
            {
                Debug.LogError("[SoraAudio] AudioMixerController type not found.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(Path) != null)
                AssetDatabase.DeleteAsset(Path);

            var create = controllerType.GetMethod("CreateMixerControllerAtPath",
                BindingFlags.Public | BindingFlags.Static);
            object controller = create.Invoke(null, new object[] { Path });

            var masterProp = controllerType.GetProperty("masterGroup",
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
            object master = masterProp.GetValue(controller);

            var createGroup = controllerType.GetMethod("CreateNewGroup");
            var addChild = controllerType.GetMethod("AddChildToParent");
            var addExposed = controllerType.GetMethod("AddExposedParameter");
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            Expose(controller, addExposed, master, "Master", names);

            foreach (string bus in Buses)
            {
                object group = createGroup.Invoke(controller, new object[] { bus, false });
                addChild.Invoke(controller, new object[] { group, master });
                Expose(controller, addExposed, group, bus, names);
            }

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            RenameExposed(Path, names);
            AssetDatabase.Refresh();
            Debug.Log("[SoraAudio] Mixer rebuilt through Unity API: Master + " + Buses.Length + " buses.");

            AudioVerify.Run();
        }

        static void Expose(object controller, MethodInfo addExposed, object group,
            string label, Dictionary<string, string> names)
        {
            var getVolume = group.GetType().GetMethod("GetGUIDForVolume");
            object guid = getVolume.Invoke(group, null);

            var pathType = Find("UnityEditor.Audio.AudioGroupParameterPath");
            if (pathType == null)
            {
                Debug.LogError("[SoraAudio] AudioGroupParameterPath type not found.");
                return;
            }

            object path = Activator.CreateInstance(
                pathType,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { group, guid }, null);

            addExposed.Invoke(controller, new[] { path });
            if (guid != null)
            {
                string key = guid.ToString().Replace("-", string.Empty).ToLowerInvariant();
                names[key] = label + "Volume";
            }
        }

        static void RenameExposed(string mixerPath, Dictionary<string, string> names)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath);
            if (mixer == null) return;

            var so = new SerializedObject(mixer);
            var exposed = so.FindProperty("m_ExposedParameters");
            if (exposed == null) return;

            for (int i = 0; i < exposed.arraySize; i++)
            {
                var entry = exposed.GetArrayElementAtIndex(i);
                var guid = entry.FindPropertyRelative("guid").stringValue
                    .Replace("-", string.Empty).ToLowerInvariant();
                if (!names.TryGetValue(guid, out var parameterName)) continue;
                entry.FindPropertyRelative("name").stringValue = parameterName;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(mixerPath, ImportAssetOptions.ForceUpdate);
        }

        static Type Find(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }
    }
}
#endif

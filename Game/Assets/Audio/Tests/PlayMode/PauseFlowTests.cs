using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Sora.Audio.Tests
{
    public class PauseFlowTests
    {
        [UnityTest]
        public IEnumerator BrazilCanPauseAndResume()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Brazil");
            yield return null;
            yield return null;

            var type = FindType("Sora.UI.GameplayPauseController");
            Assert.IsNotNull(type, "GameplayPauseController was not created.");
            var controller = UnityEngine.Object.FindFirstObjectByType(type) as MonoBehaviour;
            Assert.IsNotNull(controller, "GameplayPauseController was not created.");

            type.GetMethod("RequestPause")?.Invoke(controller, null);
            yield return WaitUntil(
                () => Mathf.Approximately(Time.timeScale, 0f) &&
                      SceneManager.GetSceneByName("PauseMenu").isLoaded, 5f);

            Assert.IsTrue(Mathf.Approximately(Time.timeScale, 0f),
                "Pause should freeze time.");
            Assert.IsTrue(SceneManager.GetSceneByName("PauseMenu").isLoaded,
                "PauseMenu should load additively.");

            var listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            int active = 0;
            for (int i = 0; i < listeners.Length; i++)
                if (listeners[i].isActiveAndEnabled) active++;
            Assert.AreEqual(1, active, "Pause should leave exactly one active listener.");

            type.GetMethod("Resume")?.Invoke(controller, null);
            yield return WaitUntil(
                () => Mathf.Approximately(Time.timeScale, 1f) &&
                      !SceneManager.GetSceneByName("PauseMenu").isLoaded, 5f);

            Assert.IsTrue(Mathf.Approximately(Time.timeScale, 1f),
                "Resume should restore time.");
            Assert.IsFalse(SceneManager.GetSceneByName("PauseMenu").isLoaded,
                "Resume should unload the pause overlay.");
        }

        static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }

        static IEnumerator WaitUntil(Func<bool> predicate, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < end)
                yield return null;
        }
    }
}

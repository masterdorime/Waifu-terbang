using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Sora.Audio.Tests
{
    public class AudioListenerTests
    {
        [UnityTest]
        public IEnumerator BrazilHasExactlyOneActiveListener()
        {
            SceneManager.LoadScene("Brazil");
            yield return null;
            yield return null;

            var listeners = Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            Assert.AreEqual(1, listeners.Length,
                "Brazil should end up with exactly one active AudioListener.");
            Assert.IsTrue(listeners[0].enabled, "The listener should be enabled.");
        }
    }
}

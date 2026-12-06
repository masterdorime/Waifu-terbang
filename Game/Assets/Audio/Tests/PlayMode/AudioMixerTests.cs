using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;

namespace Sora.Audio.Tests
{
    public class AudioMixerTests
    {
        static readonly string[] Buses =
        {
            "Master", "Music", "Aircraft", "RacingSFX",
            "DriftBoost", "UI", "Environment", "Multiplayer"
        };

        [UnityTest]
        public IEnumerator EveryBusParameterIsExposedAndWritable()
        {
            var mixer = Resources.Load<AudioMixer>("SoraAudioMixer");
            Assert.IsNotNull(mixer, "SoraAudioMixer not found in Resources.");

            foreach (string bus in Buses)
            {
                string param = bus + "Volume";
                bool read = mixer.GetFloat(param, out float before);
                Assert.IsTrue(read, param + " is not exposed.");

                bool wrote = mixer.SetFloat(param, -9f);
                bool readBack = mixer.GetFloat(param, out float after);

                Assert.IsTrue(wrote, param + " is exposed but not writable.");
                Assert.IsTrue(readBack, param + " could not be read back.");
                Assert.AreEqual(-9f, after, 0.5f, param + " did not accept the new value.");

                mixer.SetFloat(param, before);
            }

            yield return null;
        }
    }
}

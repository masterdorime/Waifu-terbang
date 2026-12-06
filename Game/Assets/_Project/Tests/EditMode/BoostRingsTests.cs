using NUnit.Framework;
using UnityEngine;
using Sora.Sim;

namespace Sora.Sim.Tests
{
    /// <summary>
    /// Boost rings are speed gates: fly through the hoop and get a shove. The crossing test is
    /// pure geometry, so it is pinned here rather than tuned by flying at one.
    /// </summary>
    public class BoostRingsTests
    {
        static BoostRing Ring(Vector3 centre, float radius) => new BoostRing
        {
            centre = centre,
            forward = Vector3.forward,
            radius = radius
        };

        [Test]
        public void PassingThroughTheCentre_ReturnsTheRing()
        {
            var rings = new[] { Ring(new Vector3(0f, 40f, 100f), 30f) };

            int hit = BoostRings.Crossed(rings, new Vector3(0f, 40f, 90f), new Vector3(0f, 40f, 110f));

            Assert.AreEqual(0, hit);
        }

        [Test]
        public void PassingOutsideTheRadius_ReturnsNone()
        {
            var rings = new[] { Ring(new Vector3(0f, 40f, 100f), 30f) };

            int hit = BoostRings.Crossed(rings, new Vector3(40f, 40f, 90f), new Vector3(40f, 40f, 110f));

            Assert.AreEqual(-1, hit, "40 m off centre is outside a 30 m ring");
        }

        [Test]
        public void CrossingBackwards_ReturnsNone()
        {
            var rings = new[] { Ring(new Vector3(0f, 40f, 100f), 30f) };

            int hit = BoostRings.Crossed(rings, new Vector3(0f, 40f, 110f), new Vector3(0f, 40f, 90f));

            Assert.AreEqual(-1, hit, "a ring only pays on a forward pass");
        }

        [Test]
        public void StoppingBeforeTheRing_ReturnsNone()
        {
            var rings = new[] { Ring(new Vector3(0f, 40f, 100f), 30f) };

            int hit = BoostRings.Crossed(rings, new Vector3(0f, 40f, 80f), new Vector3(0f, 40f, 95f));

            Assert.AreEqual(-1, hit);
        }

        [Test]
        public void PassingAtTheEdgeOfTheRing_ReturnsTheRing()
        {
            var rings = new[] { Ring(new Vector3(0f, 40f, 100f), 30f) };

            int hit = BoostRings.Crossed(rings, new Vector3(29f, 40f, 90f), new Vector3(29f, 40f, 110f));

            Assert.AreEqual(0, hit);
        }

        [Test]
        public void PassingThroughOneOfTwoRings_ReturnsTheRightOne()
        {
            var rings = new[]
            {
                Ring(new Vector3(0f, 40f, 100f), 30f),
                Ring(new Vector3(0f, 40f, 300f), 30f)
            };

            int hit = BoostRings.Crossed(rings, new Vector3(0f, 40f, 290f), new Vector3(0f, 40f, 310f));

            Assert.AreEqual(1, hit);
        }

        [Test]
        public void AFastStepCannotSkipOverARing()
        {
            // 400 km/h is 111 m/s; a 60 Hz step is under 2 m, but a catch-up step can be 5x
            // that. The segment test has to catch a ring crossed in a single long step.
            var rings = new[] { Ring(new Vector3(0f, 40f, 100f), 30f) };

            int hit = BoostRings.Crossed(rings, new Vector3(0f, 40f, 50f), new Vector3(0f, 40f, 150f));

            Assert.AreEqual(0, hit);
        }
    }
}

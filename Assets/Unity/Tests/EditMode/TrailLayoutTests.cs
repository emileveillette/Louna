using System.Collections.Generic;
using Louna.Gameplay.Collectibles;
using NUnit.Framework;

namespace Louna.Gameplay.Tests
{
    public class TrailLayoutTests
    {
        private readonly List<float> _distances = new List<float>();

        [Test]
        public void OpenPath_PutsSpheresAtBothEnds()
        {
            TrailLayout.GetDistances(10f, 2f, closed: false, _distances);

            CollectionAssert.AreEqual(new[] { 0f, 2f, 4f, 6f, 8f, 10f }, _distances);
        }

        [Test]
        public void OpenPath_StretchesSpacingToReachTheEnd()
        {
            // 10 m at 3 m spacing: 3 gaps of 3.33 m beat 3 gaps plus a 1 m leftover.
            TrailLayout.GetDistances(10f, 3f, closed: false, _distances);

            Assert.AreEqual(4, _distances.Count);
            Assert.AreEqual(10f, _distances[3], 1e-4f);
        }

        [Test]
        public void ClosedLoop_DoesNotDoubleUpOnTheSeam()
        {
            TrailLayout.GetDistances(10f, 2f, closed: true, _distances);

            CollectionAssert.AreEqual(new[] { 0f, 2f, 4f, 6f, 8f }, _distances);
        }

        [Test]
        public void ShortPath_StillGetsOneSphere()
        {
            TrailLayout.GetDistances(0.5f, 2f, closed: false, _distances);

            CollectionAssert.AreEqual(new[] { 0f }, _distances);
        }

        [TestCase(0f, 2f)]
        [TestCase(10f, 0f)]
        [TestCase(-5f, 2f)]
        public void InvalidInput_GivesNoSpheres(float length, float spacing)
        {
            _distances.Add(99f); // the list must be cleared, not appended to

            TrailLayout.GetDistances(length, spacing, closed: false, _distances);

            Assert.IsEmpty(_distances);
        }

        [Test]
        public void TinySpacing_IsCapped()
        {
            TrailLayout.GetDistances(1000f, 0.001f, closed: false, _distances);

            Assert.AreEqual(TrailLayout.MaxPointsPerSpline, _distances.Count);
        }

        [Test]
        public void Bob_StartsAtRestAndPeaksAQuarterWaveLater()
        {
            Assert.AreEqual(0f, TrailLayout.BobOffset(0f, 0.2f, 1f, 0f), 1e-5f);
            Assert.AreEqual(0.2f, TrailLayout.BobOffset(0.25f, 0.2f, 1f, 0f), 1e-5f);
        }

        [Test]
        public void Bob_PhaseShiftsTheWave()
        {
            // A quarter-cycle phase at time 0 is the same as time 0.25 with no phase.
            Assert.AreEqual(
                TrailLayout.BobOffset(0.25f, 0.2f, 1f, 0f),
                TrailLayout.BobOffset(0f, 0.2f, 1f, 0.25f),
                1e-5f);
        }
    }
}

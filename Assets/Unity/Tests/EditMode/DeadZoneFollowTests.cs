using Louna.Gameplay.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Louna.Gameplay.Tests
{
    public class DeadZoneFollowTests
    {
        private const float Radius = 2f;
        private const float Tolerance = 1e-4f;

        [Test]
        public void TargetInsideCircle_FocusDoesNotMove()
        {
            Vector3 focus = Vector3.zero;
            Vector3 result = DeadZoneFollow.Step(focus, new Vector3(1.5f, 0f, 0f), Radius, 100f, 1f);

            Assert.AreEqual(focus, result);
        }

        [Test]
        public void TargetOnEdge_FocusDoesNotMove()
        {
            Vector3 result = DeadZoneFollow.GetDesiredFocus(Vector3.zero, new Vector3(0f, 0f, Radius), Radius);

            Assert.AreEqual(Vector3.zero, result);
        }

        [Test]
        public void TargetOutside_DesiredFocusPutsTargetBackOnEdge()
        {
            Vector3 target = new Vector3(5f, 0f, 0f);
            Vector3 desired = DeadZoneFollow.GetDesiredFocus(Vector3.zero, target, Radius);

            Assert.AreEqual(3f, desired.x, Tolerance);
            Assert.AreEqual(Radius, Vector3.Distance(desired, target), Tolerance);
        }

        [Test]
        public void Step_IsCappedBySpeed()
        {
            // Target is 8 m past the edge, but at 4 m/s for 0.5 s the camera moves only 2 m.
            Vector3 result = DeadZoneFollow.Step(Vector3.zero, new Vector3(10f, 0f, 0f), Radius, 4f, 0.5f);

            Assert.AreEqual(2f, result.x, Tolerance);
        }

        [Test]
        public void Step_NeverOvershootsTheEdge()
        {
            // A huge speed must still stop with the target exactly on the edge.
            Vector3 target = new Vector3(0f, 0f, 3f);
            Vector3 result = DeadZoneFollow.Step(Vector3.zero, target, Radius, 1000f, 1f);

            Assert.AreEqual(1f, result.z, Tolerance);
        }

        [Test]
        public void HeightDifference_IsIgnored()
        {
            // Standing on a 10 m ledge, but horizontally inside the circle: no movement.
            Vector3 result = DeadZoneFollow.Step(Vector3.zero, new Vector3(1f, 10f, 0f), Radius, 100f, 1f);

            Assert.AreEqual(Vector3.zero, result);
        }

        [Test]
        public void ZeroRadius_FollowsTargetExactly()
        {
            Vector3 target = new Vector3(3f, 0f, 4f);
            Vector3 result = DeadZoneFollow.Step(Vector3.zero, target, 0f, 1000f, 1f);

            Assert.AreEqual(target.x, result.x, Tolerance);
            Assert.AreEqual(target.z, result.z, Tolerance);
        }
    }
}

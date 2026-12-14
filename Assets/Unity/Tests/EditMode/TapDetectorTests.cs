using Louna.Gameplay.Input;
using NUnit.Framework;
using UnityEngine;

namespace Louna.Gameplay.Tests
{
    public class TapDetectorTests
    {
        private const float MaxDuration = 0.3f;
        private const float MaxMovement = 20f;

        private TapDetector _detector;

        [SetUp]
        public void SetUp()
        {
            _detector = new TapDetector(MaxDuration, MaxMovement);
        }

        [Test]
        public void QuickStillPress_IsATap()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);

            Assert.IsTrue(_detector.Release(new Vector2(105, 102), time: 0.1f));
        }

        [Test]
        public void LongPress_IsNotATap()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);

            Assert.IsFalse(_detector.Release(new Vector2(100, 100), time: 1f));
        }

        [Test]
        public void Drag_IsNotATap()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);

            Assert.IsFalse(_detector.Release(new Vector2(300, 100), time: 0.1f));
        }

        [Test]
        public void ReleaseWithoutPress_IsNotATap()
        {
            Assert.IsFalse(_detector.Release(new Vector2(100, 100), time: 0.1f));
        }

        [Test]
        public void SecondReleaseAfterTap_IsNotATap()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);
            _detector.Release(new Vector2(100, 100), time: 0.1f);

            Assert.IsFalse(_detector.Release(new Vector2(100, 100), time: 0.2f));
        }

        [Test]
        public void MovingFarWhilePressed_BecomesADrag()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);

            Assert.IsTrue(_detector.IsHoldOrDrag(new Vector2(200, 100), time: 0.05f));
        }

        [Test]
        public void HoldingStillPastTheTapTime_BecomesAHold()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);

            Assert.IsFalse(_detector.IsHoldOrDrag(new Vector2(100, 100), time: 0.1f));
            Assert.IsTrue(_detector.IsHoldOrDrag(new Vector2(100, 100), time: 0.5f));
        }

        [Test]
        public void DragThatComesBackToItsStart_IsNotATapOnRelease()
        {
            _detector.Press(new Vector2(100, 100), time: 0f);
            _detector.IsHoldOrDrag(new Vector2(200, 100), time: 0.05f);

            Assert.IsFalse(_detector.Release(new Vector2(100, 100), time: 0.1f));
        }
    }
}

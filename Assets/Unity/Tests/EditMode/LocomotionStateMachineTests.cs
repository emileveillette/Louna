using System;
using Louna.Gameplay.Characters;
using NUnit.Framework;

namespace Louna.Gameplay.Tests
{
    public class LocomotionStateMachineTests
    {
        private const float StartSpeed = 0.25f;
        private const float StopSpeed = 0.1f;

        private LocomotionStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _machine = new LocomotionStateMachine(StartSpeed, StopSpeed);
        }

        [Test]
        public void StartsIdle()
        {
            Assert.AreEqual(LocomotionState.Idle, _machine.State);
        }

        [Test]
        public void FastEnough_StartsWalking_AndReportsTheChange()
        {
            Assert.IsTrue(_machine.Tick(1.5f));
            Assert.AreEqual(LocomotionState.Walk, _machine.State);
        }

        [Test]
        public void SlowDrift_StaysIdle()
        {
            Assert.IsFalse(_machine.Tick(0.2f));
            Assert.AreEqual(LocomotionState.Idle, _machine.State);
        }

        [Test]
        public void SpeedBetweenThresholds_KeepsWalking()
        {
            _machine.Tick(1.5f);

            // Braking near the target: under the start speed but above the stop speed.
            Assert.IsFalse(_machine.Tick(0.15f));
            Assert.AreEqual(LocomotionState.Walk, _machine.State);
        }

        [Test]
        public void BelowStopSpeed_GoesBackToIdle()
        {
            _machine.Tick(1.5f);

            Assert.IsTrue(_machine.Tick(0.05f));
            Assert.AreEqual(LocomotionState.Idle, _machine.State);
        }

        [Test]
        public void Reset_ReturnsToIdle()
        {
            _machine.Tick(1.5f);

            _machine.Reset();

            Assert.AreEqual(LocomotionState.Idle, _machine.State);
        }

        [Test]
        public void StartSpeedNotAboveStopSpeed_Throws()
        {
            Assert.Throws<ArgumentException>(() => new LocomotionStateMachine(0.1f, 0.1f));
        }

        [TestCase(1.6f, 1f)]   // clip speed: plays as authored
        [TestCase(0.8f, 0.6f)] // slower than the clip, clamped to the minimum
        [TestCase(2.0f, 1.25f)]
        [TestCase(10f, 1.6f)]  // much faster, clamped to the maximum
        public void WalkPlaybackSpeed_FollowsSpeed_WithinLimits(float speed, float expected)
        {
            Assert.AreEqual(expected, CharacterAnimator.WalkPlaybackSpeedFor(speed, 1.6f, 0.6f, 1.6f), 1e-4f);
        }
    }
}

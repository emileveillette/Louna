using Louna.Gameplay.Characters;
using NUnit.Framework;

namespace Louna.Gameplay.Tests
{
    public class LocomotionRulesTests
    {
        private const float StartSpeed = 0.2f;
        private const float StopSpeed = 0.1f;

        private static LocomotionState Next(LocomotionState current, float speed) =>
            LocomotionRules.Next(current, speed, StartSpeed, StopSpeed);

        [Test]
        public void Idle_StaysIdle_WhenStill()
        {
            Assert.AreEqual(LocomotionState.Idle, Next(LocomotionState.Idle, 0f));
        }

        [Test]
        public void Idle_StartsWalking_AtStartSpeed()
        {
            Assert.AreEqual(LocomotionState.Walk, Next(LocomotionState.Idle, StartSpeed));
        }

        [Test]
        public void Walk_StopsWalking_AtStopSpeed()
        {
            Assert.AreEqual(LocomotionState.Idle, Next(LocomotionState.Walk, StopSpeed));
        }

        [Test]
        public void SpeedBetweenThresholds_KeepsCurrentState()
        {
            // The hysteresis band: same speed, different answer depending on where we came from.
            const float between = 0.15f;

            Assert.AreEqual(LocomotionState.Idle, Next(LocomotionState.Idle, between));
            Assert.AreEqual(LocomotionState.Walk, Next(LocomotionState.Walk, between));
        }

        [Test]
        public void SpeedHoveringAroundOneValue_DoesNotFlicker()
        {
            // An agent slowing down near its target: 0.16, 0.14, 0.16, 0.14...
            LocomotionState state = LocomotionState.Walk;
            int changes = 0;

            foreach (float speed in new[] { 0.16f, 0.14f, 0.16f, 0.14f, 0.16f })
            {
                LocomotionState next = Next(state, speed);
                if (next != state) changes++;
                state = next;
            }

            Assert.AreEqual(0, changes);
        }
    }
}

using System;

namespace Louna.Gameplay.Characters
{
    /// <summary>
    /// Remembers the current <see cref="LocomotionState"/> and applies
    /// <see cref="LocomotionRules"/> to each new speed.
    ///
    /// The rule itself stays a pure function; this small class adds the two things
    /// a pawn needs on top of it: checked thresholds (a bad Inspector value fails
    /// at startup, not as a silent bug) and a "did it change?" answer, so the
    /// pawn raises its event only on real transitions.
    /// </summary>
    public sealed class LocomotionStateMachine
    {
        public float WalkStartSpeed { get; }
        public float WalkStopSpeed { get; }
        public LocomotionState State { get; private set; } = LocomotionState.Idle;

        public LocomotionStateMachine(float walkStartSpeed, float walkStopSpeed)
        {
            if (walkStopSpeed < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(walkStopSpeed), "Speeds cannot be negative.");
            }

            if (walkStartSpeed <= walkStopSpeed)
            {
                throw new ArgumentException("The start speed must be above the stop speed.", nameof(walkStartSpeed));
            }

            WalkStartSpeed = walkStartSpeed;
            WalkStopSpeed = walkStopSpeed;
        }

        /// <summary>Feeds the current speed. Returns true when the state changed.</summary>
        public bool Tick(float speed)
        {
            LocomotionState next = LocomotionRules.Next(State, speed, WalkStartSpeed, WalkStopSpeed);
            if (next == State)
            {
                return false;
            }

            State = next;
            return true;
        }

        /// <summary>Back to Idle, for example when the pawn is released or teleported.</summary>
        public void Reset() => State = LocomotionState.Idle;
    }
}

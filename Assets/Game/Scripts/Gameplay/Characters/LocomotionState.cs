namespace Louna.Gameplay.Characters
{
    /// <summary>What the character's body is doing, as far as gameplay is concerned.</summary>
    public enum LocomotionState
    {
        Idle,
        Walk,
    }

    /// <summary>
    /// The rule that picks Idle or Walk from the current speed.
    ///
    /// It is a pure function (no MonoBehaviour, no Time, no Animator), so it can be
    /// unit tested in milliseconds and reused by any pawn, player or AI.
    /// </summary>
    public static class LocomotionRules
    {
        /// <summary>
        /// Two thresholds instead of one ("hysteresis"): a character must reach
        /// <paramref name="walkStartSpeed"/> to start walking, and drop below
        /// <paramref name="walkStopSpeed"/> to stop. With a single threshold, a speed
        /// hovering around it (the NavMeshAgent slowing down near its destination)
        /// would flip Idle/Walk every frame and make the animation stutter.
        /// </summary>
        public static LocomotionState Next(
            LocomotionState current, float speed, float walkStartSpeed, float walkStopSpeed)
        {
            switch (current)
            {
                case LocomotionState.Idle:
                    return speed >= walkStartSpeed ? LocomotionState.Walk : LocomotionState.Idle;

                case LocomotionState.Walk:
                    return speed <= walkStopSpeed ? LocomotionState.Idle : LocomotionState.Walk;

                default:
                    return current;
            }
        }
    }
}

using System;

namespace Louna.Gameplay.Collectibles
{
    /// <summary>
    /// "How many out of how many": plain C#, no Unity, so it is unit tested directly.
    /// </summary>
    public sealed class CollectionProgress
    {
        public CollectionProgress(int goal)
        {
            if (goal < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(goal), goal, "The goal must be at least 1.");
            }

            Goal = goal;
        }

        public int Goal { get; }
        public int Count { get; private set; }

        public bool IsComplete => Count >= Goal;

        /// <summary>0 when empty, 1 when full. Handy for a fill bar.</summary>
        public float Normalized => (float)Count / Goal;

        /// <summary>Adds one item. Returns false, and changes nothing, once the goal is reached.</summary>
        public bool Add()
        {
            if (IsComplete)
            {
                return false;
            }

            Count++;
            return true;
        }
    }
}

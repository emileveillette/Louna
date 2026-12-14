using UnityEngine;

namespace Louna.Gameplay.Framework
{
    /// <summary>
    /// The body in the world: something that can be controlled.
    ///
    /// A Pawn knows HOW to do things (walk, stop) but never decides WHAT to do.
    /// Decisions come from whichever Controller possesses it: a player reading
    /// taps today, an AI or a cutscene tomorrow, with no change to the Pawn.
    /// </summary>
    public abstract class Pawn : MonoBehaviour
    {
        /// <summary>The controller driving this pawn, or null when nobody is.</summary>
        public Controller Controller { get; private set; }

        public bool IsPossessed => Controller != null;

        /// <summary>
        /// Starts moving toward a world position. <paramref name="destination"/> is
        /// where the pawn will actually stop (it may differ when the point is not
        /// reachable, such as inside a rock). False when it cannot get anywhere near.
        /// </summary>
        public abstract bool TryMoveTo(Vector3 worldPosition, out Vector3 destination);

        /// <summary>
        /// Where the pawn WOULD stop if asked to go to <paramref name="worldPosition"/>,
        /// without moving. Cheap enough to call every frame, such as for a preview
        /// marker that follows the finger.
        /// </summary>
        public abstract bool TryGetDestination(Vector3 worldPosition, out Vector3 destination);

        public abstract void StopMoving();

        // Hooks for subclasses, such as playing an idle animation when released.
        protected virtual void OnPossessed(Controller controller) { }
        protected virtual void OnUnpossessed(Controller previousController) { }

        // Only Controller calls these ("internal" = this assembly only), so the
        // two sides of the link can never get out of sync from outside code.
        internal void HandlePossessed(Controller controller)
        {
            Controller = controller;
            OnPossessed(controller);
        }

        internal void HandleUnpossessed()
        {
            Controller previous = Controller;
            Controller = null;
            OnUnpossessed(previous);
        }

        protected virtual void OnDestroy()
        {
            // A destroyed pawn must not leave its controller pointing at nothing.
            if (Controller != null)
            {
                Controller.Unpossess();
            }
        }
    }
}

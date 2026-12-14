using UnityEngine;

namespace Louna.Gameplay.Framework
{
    /// <summary>
    /// The brain: decides what a Pawn does. It "possesses" one pawn at a time.
    ///
    /// Keeping the brain apart from the body means the same pawn can be driven by
    /// the player, an AI or a tutorial script, and the player can switch to
    /// another character just by possessing a different pawn.
    /// </summary>
    public abstract class Controller : MonoBehaviour
    {
        [Tooltip("Pawn to possess when the game starts. Can be left empty and set later with Possess().")]
        [SerializeField] private Pawn _initialPawn;

        /// <summary>The pawn this controller drives, or null.</summary>
        public Pawn Pawn { get; private set; }

        protected virtual void Start()
        {
            if (_initialPawn != null)
            {
                Possess(_initialPawn);
            }
        }

        /// <summary>
        /// Takes control of a pawn. Releases the pawn we had before, and takes the
        /// new pawn away from any other controller, so one pawn has one brain.
        /// </summary>
        public void Possess(Pawn pawn)
        {
            if (pawn == Pawn)
            {
                return;
            }

            Unpossess();

            if (pawn == null)
            {
                return;
            }

            if (pawn.Controller != null)
            {
                pawn.Controller.Unpossess();
            }

            Pawn = pawn;
            pawn.HandlePossessed(this);
            OnPossess(pawn);
        }

        public void Unpossess()
        {
            if (Pawn == null)
            {
                return;
            }

            Pawn previous = Pawn;
            Pawn = null;
            previous.HandleUnpossessed();
            OnUnpossess(previous);
        }

        // Hooks for subclasses, such as pointing the camera at the new pawn.
        protected virtual void OnPossess(Pawn pawn) { }
        protected virtual void OnUnpossess(Pawn previousPawn) { }

        protected virtual void OnDestroy()
        {
            Unpossess();
        }
    }
}

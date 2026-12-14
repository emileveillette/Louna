using System;
using Louna.Gameplay.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Louna.Gameplay.Characters
{
    /// <summary>
    /// A character that walks on the NavMesh. It is the only class that talks to
    /// the NavMeshAgent, so swapping pathfinding later changes this file only.
    ///
    /// It also owns the gameplay answer to "is this body idle or walking?"
    /// (<see cref="Locomotion"/>). It knows nothing about the Animator: a
    /// separate <see cref="CharacterAnimator"/> listens to
    /// <see cref="LocomotionChanged"/> and shows it.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CharacterPawn : Pawn
    {
        [Tooltip("How far from the requested point we search for a walkable spot. Must cover half the width of the biggest obstacle, so a tap in the middle of a rock still finds its edge.")]
        [SerializeField, Min(0.1f)] private float _maxSnapDistance = 4f;

        [Header("Idle / Walk (m/s)")]
        [Tooltip("At or above this speed the character starts walking.")]
        [SerializeField, Min(0.01f)] private float _walkStartSpeed = 0.2f;

        [Tooltip("At or below this speed a walking character goes back to idle. Must stay under the start speed.")]
        [SerializeField, Min(0f)] private float _walkStopSpeed = 0.1f;

        private NavMeshAgent _agent;
        private LocomotionStateMachine _locomotion;

        /// <summary>Raised only when the state really changes (animation, footstep audio, dust VFX...).</summary>
        public event Action<LocomotionState> LocomotionChanged;

        /// <summary>Current speed in metres per second.</summary>
        public float CurrentSpeed => _agent.velocity.magnitude;

        // Unity runs Awake then OnEnable per component, not "all Awakes first", so a
        // sibling's OnEnable (CharacterAnimator) can ask before our Awake has built
        // the state machine. A character that hasn't started yet is simply idle.
        public LocomotionState Locomotion => _locomotion?.State ?? LocomotionState.Idle;

        public bool HasArrived =>
            !_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance;

        private void Awake()
        {
            // Cache the component once instead of calling GetComponent every frame.
            _agent = GetComponent<NavMeshAgent>();
            _locomotion = new LocomotionStateMachine(_walkStartSpeed, _walkStopSpeed);
        }

        private void Update()
        {
            if (_locomotion.Tick(CurrentSpeed))
            {
                LocomotionChanged?.Invoke(_locomotion.State);
            }
        }

        public override bool TryMoveTo(Vector3 worldPosition, out Vector3 destination)
        {
            return TryGetDestination(worldPosition, out destination)
                && _agent.SetDestination(destination);
        }

        public override bool TryGetDestination(Vector3 worldPosition, out Vector3 destination)
        {
            destination = worldPosition;

            // Snap the point onto the NavMesh. Obstacles are cut out of the NavMesh
            // when it is baked, so a point inside a rock snaps to the closest
            // walkable point around it, and the character stops beside the rock.
            // A local lookup, no pathfinding: cheap enough to run every frame.
            if (!NavMesh.SamplePosition(worldPosition, out NavMeshHit hit, _maxSnapDistance, _agent.areaMask))
            {
                return false;
            }

            destination = hit.position;
            return true;
        }

        public override void StopMoving()
        {
            if (_agent.isOnNavMesh)
            {
                _agent.ResetPath();
            }
        }

        // A character nobody controls should not keep walking to an old order.
        protected override void OnUnpossessed(Controller previousController)
        {
            StopMoving();
        }

        // Editor-only check: keeps the thresholds valid before Play mode would throw.
        private void OnValidate()
        {
            if (_walkStopSpeed >= _walkStartSpeed)
            {
                _walkStopSpeed = _walkStartSpeed * 0.5f;
            }
        }
    }
}

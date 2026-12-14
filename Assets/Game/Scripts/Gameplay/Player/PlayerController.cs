using Louna.Gameplay.Framework;
using Louna.Gameplay.Input;
using UnityEngine;

namespace Louna.Gameplay.Player
{
    /// <summary>
    /// The player's brain: turns a tap on the screen into an order for the
    /// possessed pawn ("walk there").
    ///
    /// Input  -> TapInputReader   (where did the player tap on screen?)
    /// Brain  -> PlayerController (what does that tap mean in the world?)
    /// Body   -> Pawn             (how does the character get there?)
    /// </summary>
    [RequireComponent(typeof(TapInputReader))]
    public sealed class PlayerController : Controller
    {
        [Header("References")]
        [Tooltip("Leave empty to use the camera tagged MainCamera.")]
        [SerializeField] private Camera _camera;

        [Header("Ground detection")]
        [Tooltip("Only colliders on these layers count as ground. Keeps taps on props, triggers or UI from moving the character.")]
        [SerializeField] private LayerMask _groundLayers = ~0;
        [Tooltip("Solid props such as rocks. A tap on one sends the character to the closest walkable spot next to it, instead of looking through it.")]
        [SerializeField] private LayerMask _obstacleLayers = 0;
        [SerializeField, Min(1f)] private float _maxRayDistance = 200f;

        [Header("Drag to move")]
        [Tooltip("While dragging, how often (seconds) the character re-plans its path. The marker still follows the finger every frame; only the path search is throttled.")]
        [SerializeField, Min(0f)] private float _dragRepathInterval = 0.1f;

        [Header("Feedback (optional)")]
        [Tooltip("Moved to the destination on every successful tap, such as a small ring on the ground.")]
        [SerializeField] private Transform _destinationMarker;

        private TapInputReader _input;
        private float _nextDragRepathTime;
        private Vector3 _pendingDragDestination;
        private bool _hasPendingDragDestination;

        private void Awake()
        {
            // RequireComponent guarantees it exists, so no null check is needed.
            _input = GetComponent<TapInputReader>();

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            // Fail loudly in the Editor instead of a NullReferenceException later.
            Debug.Assert(_camera != null, $"{nameof(PlayerController)} needs a Camera.", this);
        }

        // Subscribe and unsubscribe as a pair, so a disabled or destroyed
        // controller never receives events (and is never kept alive by them).
        private void OnEnable()
        {
            _input.Tapped += HandleTap;
            _input.Dragged += HandleDrag;
        }

        private void OnDisable()
        {
            _input.Tapped -= HandleTap;
            _input.Dragged -= HandleDrag;
        }

        private void HandleTap(Vector2 screenPosition)
        {
            if (TryGetDestination(screenPosition, out Vector3 destination))
            {
                // A tap is a single, deliberate order: path to it right away.
                _hasPendingDragDestination = false;
                MovePawnTo(destination);
            }
        }

        // A held or dragged finger keeps steering. Two costs, two rates:
        // - Marker (raycast + nearest NavMesh point): every frame, so it glues to the finger.
        // - Path (A* search on the NavMesh): throttled, the expensive part on a phone.
        private void HandleDrag(Vector2 screenPosition)
        {
            if (!TryGetDestination(screenPosition, out Vector3 destination))
            {
                return;
            }

            ShowMarker(destination);
            _pendingDragDestination = destination;
            _hasPendingDragDestination = true;
        }

        // The throttle is "trailing": the latest drag point is kept and sent when the
        // interval allows, so the spot where the finger lifts is never dropped.
        private void Update()
        {
            if (!_hasPendingDragDestination || Time.unscaledTime < _nextDragRepathTime)
            {
                return;
            }

            _hasPendingDragDestination = false;
            _nextDragRepathTime = Time.unscaledTime + _dragRepathInterval;
            MovePawnTo(_pendingDragDestination);
        }

        private void MovePawnTo(Vector3 worldPosition)
        {
            if (Pawn != null && Pawn.TryMoveTo(worldPosition, out Vector3 destination))
            {
                ShowMarker(destination);
            }
        }

        /// <summary>Screen point to where the pawn would really stop. No movement.</summary>
        private bool TryGetDestination(Vector2 screenPosition, out Vector3 destination)
        {
            destination = default;

            if (Pawn == null)
            {
                // Silent failures cost hours: say why the tap did nothing.
                Debug.LogWarning($"{nameof(PlayerController)}: tap ignored, no pawn possessed. Set Initial Pawn in the Inspector.", this);
                return false;
            }

            Ray ray = _camera.ScreenPointToRay(screenPosition);

            // Ignore trigger colliders: they are gameplay zones, not ground.
            // Obstacles are in the mask so a tap on a rock stops at the rock: the pawn
            // then picks the closest walkable point to that spot, right beside it.
            LayerMask tapLayers = _groundLayers | _obstacleLayers;
            if (!Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance, tapLayers, QueryTriggerInteraction.Ignore))
            {
                Debug.LogWarning($"{nameof(PlayerController)}: tap hit nothing on the Ground or Obstacle layers. Is the floor on the Ground layer?", this);
                return false;
            }

            Vector3 target = hit.point;
            if (((1 << hit.collider.gameObject.layer) & _obstacleLayers) != 0)
            {
                // Drop a point on a rock to the rock's base, so "closest walkable
                // point" means beside the rock, not somewhere far below its top.
                target.y = hit.collider.bounds.min.y;
            }

            return Pawn.TryGetDestination(target, out destination);
        }

        private void ShowMarker(Vector3 position)
        {
            if (_destinationMarker == null)
            {
                return;
            }

            // Show where the character will really stop, not where the finger was.
            _destinationMarker.position = position;
            _destinationMarker.gameObject.SetActive(true);
        }


        protected override void OnUnpossess(Pawn previousPawn)
        {
            // The marker belongs to the order we gave; hide it with the order.
            _hasPendingDragDestination = false;
            if (_destinationMarker != null)
            {
                _destinationMarker.gameObject.SetActive(false);
            }
        }
    }
}

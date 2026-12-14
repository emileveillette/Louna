using UnityEngine;

namespace Louna.Gameplay.Characters
{
    /// <summary>
    /// Presentation layer: mirrors the pawn's gameplay state into the Animator.
    ///
    /// The pawn decides it is walking; this class only shows it. Keeping them apart
    /// means the pawn works without any Animator (AI tests, a server, another art
    /// style), and the Animator Controller can be rebuilt without touching gameplay
    /// code: only the parameter names below are shared.
    ///
    /// Animator parameters (the contract with AC_Player):
    ///   IsWalking          bool   true in the Walk state (drives the transitions)
    ///   Speed              float  metres per second, smoothed (handy for a blend tree later)
    ///   WalkPlaybackSpeed  float  plays the walk faster or slower to match the real speed
    /// </summary>
    [RequireComponent(typeof(CharacterPawn))]
    public sealed class CharacterAnimator : MonoBehaviour
    {
        // StringToHash once instead of passing strings every frame: no string
        // hashing per call, and every name lives in one place.
        public static readonly int IsWalkingId = Animator.StringToHash("IsWalking");
        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int WalkPlaybackSpeedId = Animator.StringToHash("WalkPlaybackSpeed");

        [Tooltip("Leave empty to use the Animator on this object or its children.")]
        [SerializeField] private Animator _animator;

        [Tooltip("Speed (m/s) at which the walk clip's feet match the ground. Mixamo's Walking is about 1.6.")]
        [SerializeField, Min(0.1f)] private float _walkClipSpeed = 1.6f;

        [Tooltip("Limits on how much the walk clip is sped up or slowed down to follow the real speed.")]
        [SerializeField, Min(0.1f)] private float _minPlaybackSpeed = 0.6f;
        [SerializeField, Min(0.1f)] private float _maxPlaybackSpeed = 1.6f;

        [Tooltip("Smoothing time for the Speed parameter, so blends do not jitter.")]
        [SerializeField, Min(0f)] private float _speedDampTime = 0.1f;

        private CharacterPawn _pawn;

        private void Awake()
        {
            _pawn = GetComponent<CharacterPawn>();

            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (_animator == null)
            {
                // Fail loudly once, instead of a NullReferenceException every frame.
                Debug.LogError($"{nameof(CharacterAnimator)} needs an Animator on {name} or its children.", this);
                enabled = false;
                return;
            }

            // The NavMeshAgent owns the position. Root motion from the clip would
            // fight it, so the animation only moves the limbs.
            _animator.applyRootMotion = false;
        }

        private void OnEnable()
        {
            _pawn.LocomotionChanged += HandleLocomotionChanged;

            // Sync once, in case the state changed while we were disabled.
            HandleLocomotionChanged(_pawn.Locomotion);
        }

        private void OnDisable()
        {
            // Always unsubscribe what you subscribe: a destroyed listener left on
            // an event is a leak and a MissingReferenceException waiting to happen.
            _pawn.LocomotionChanged -= HandleLocomotionChanged;
        }

        private void Update()
        {
            float speed = _pawn.CurrentSpeed;

            // Continuous values are pushed every frame...
            _animator.SetFloat(SpeedId, speed, _speedDampTime, Time.deltaTime);
            _animator.SetFloat(WalkPlaybackSpeedId,
                WalkPlaybackSpeedFor(speed, _walkClipSpeed, _minPlaybackSpeed, _maxPlaybackSpeed));
        }

        // ...while the discrete state is pushed only when it changes (event driven).
        private void HandleLocomotionChanged(LocomotionState state)
        {
            _animator.SetBool(IsWalkingId, state == LocomotionState.Walk);
        }

        /// <summary>
        /// How fast to play the walk so its stride matches the real speed. This hides
        /// "foot sliding" (feet moving at a different speed than the body).
        /// </summary>
        public static float WalkPlaybackSpeedFor(float speed, float clipSpeed, float min, float max) =>
            Mathf.Clamp(speed / clipSpeed, min, max);

        private void OnValidate()
        {
            _maxPlaybackSpeed = Mathf.Max(_maxPlaybackSpeed, _minPlaybackSpeed);
        }
    }
}

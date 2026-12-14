using UnityEngine;

namespace Louna.Gameplay.Cameras
{
    /// <summary>
    /// Follows a target with a dead zone: small moves near the centre of the
    /// screen leave the camera still, and the camera only starts moving once the
    /// target walks out of an invisible circle.
    ///
    /// The camera keeps the angle and distance it has in the scene: it only
    /// slides, it never rotates. The circle is drawn as a gizmo in the Scene view
    /// (and in the Game view when Gizmos is on), so players never see it.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("The object to follow. Use the moving body (Player Pawn), not an empty parent that stays still.")]
        [SerializeField] private Transform _target;

        [Header("Dead zone")]
        [Tooltip("Radius of the circle around the camera's focus, in metres. The camera stays still while the target is inside it.")]
        [SerializeField, Min(0f)] private float _deadZoneRadius = 1.5f;

        [Header("Movement")]
        [Tooltip("Top speed of the camera in metres per second. Keep it above the character's walk speed, or the character can outrun the camera.")]
        [SerializeField, Min(0.01f)] private float _followSpeed = 6f;

        [Header("Debug")]
        [SerializeField] private Color _gizmoColor = new Color(0.2f, 0.9f, 1f, 0.9f);

        // The point on the ground the camera looks at. The camera always stays at
        // _focus + _offset, so moving the focus moves the camera without rotating it.
        private Vector3 _focus;
        private Vector3 _offset;
        private bool _hasFocus;

        public Transform Target
        {
            get => _target;
            set
            {
                _target = value;
                SnapToTarget();
            }
        }

        public float DeadZoneRadius
        {
            get => _deadZoneRadius;
            set => _deadZoneRadius = Mathf.Max(0f, value);
        }

        public float FollowSpeed
        {
            get => _followSpeed;
            set => _followSpeed = Mathf.Max(0.01f, value);
        }

        private void Start()
        {
            SnapToTarget();
        }

        // LateUpdate runs after every Update, so the NavMeshAgent has already moved
        // the character this frame. Following in Update could read last frame's
        // position and make the character jitter on screen.
        private void LateUpdate()
        {
            if (_target == null || !_hasFocus)
            {
                return;
            }

            _focus = DeadZoneFollow.Step(_focus, _target.position, _deadZoneRadius, _followSpeed, Time.deltaTime);
            transform.position = _focus + _offset;
        }

        /// <summary>
        /// Centres the focus on the target and remembers the camera's offset from
        /// it, so the framing set up in the scene is kept. Call it after a teleport
        /// or a respawn to skip the catch-up.
        /// </summary>
        public void SnapToTarget()
        {
            if (_target == null)
            {
                _hasFocus = false;
                return;
            }

            if (!_hasFocus)
            {
                // First time: the offset is how the camera is placed in the scene.
                _offset = transform.position - _target.position;
            }

            _focus = _target.position;
            transform.position = _focus + _offset;
            _hasFocus = true;
        }

        private void OnDrawGizmos()
        {
            Vector3 centre;
            if (Application.isPlaying && _hasFocus)
            {
                centre = _focus;
            }
            else if (_target != null)
            {
                centre = _target.position;
            }
            else
            {
                return;
            }

            // The circle is drawn at the target's height so it sits on the ground.
            if (_target != null)
            {
                centre.y = _target.position.y;
            }

            Gizmos.color = _gizmoColor;
            DrawGroundCircle(centre, _deadZoneRadius);
        }

        private static void DrawGroundCircle(Vector3 centre, float radius, int segments = 48)
        {
            Vector3 previous = centre + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector3 next = centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}

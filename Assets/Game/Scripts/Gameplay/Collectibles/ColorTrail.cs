using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace Louna.Gameplay.Collectibles
{
    /// <summary>How a <see cref="ColorTrail"/> colours its spheres.</summary>
    public enum TrailColorMode
    {
        /// <summary>Every sphere gets <c>Color</c>.</summary>
        Single,

        /// <summary>Sphere 0 gets palette[0], sphere 1 palette[1], and so on, wrapping around: a rainbow trail.</summary>
        CyclePalette,

        /// <summary>Each sphere keeps its own random pick from the ColorSphere prefab.</summary>
        RandomPerSphere,
    }

    /// <summary>One computed sphere spot. Positions are in world space.</summary>
    public readonly struct TrailPoint
    {
        public readonly Vector3 Position;   // where the sphere floats
        public readonly Vector3 Anchor;     // the ground hit (or the spline point when there is none)
        public readonly bool Grounded;      // false when snapping was asked for but the ray hit nothing

        public TrailPoint(Vector3 position, Vector3 anchor, bool grounded)
        {
            Position = position;
            Anchor = anchor;
            Grounded = grounded;
        }
    }

    /// <summary>
    /// Lays collectible <see cref="ColorSphere"/>s along a spline, floating a set height
    /// above the ground, and makes them bob gently at runtime.
    ///
    /// Workflow: add this to an empty object, draw the path with the Spline tools,
    /// pick the prefab. The Editor (ColorTrailEditor) rebuilds the spheres as child
    /// objects whenever the spline or a setting changes.
    ///
    /// Design notes:
    /// - The spline and these settings are the source of truth. The child spheres are
    ///   derived data, rebuilt from scratch every time, so they can never drift out of sync.
    /// - Spheres are baked into the scene in the Editor, not spawned at runtime: no
    ///   loading cost on device, and designers see exactly what the player will see.
    /// - One Update here moves every sphere of the trail, instead of one Update per sphere.
    ///   Each MonoBehaviour Update is a native-to-managed call, so fewer of them is cheaper.
    /// </summary>
    [RequireComponent(typeof(SplineContainer))]
    [DisallowMultipleComponent]
    public sealed class ColorTrail : MonoBehaviour
    {
        [Header("Spheres")]
        [SerializeField] private ColorSphere _spherePrefab;

        [Tooltip("Wanted gap between two spheres, in metres. Adjusted slightly so both ends of the trail get a sphere.")]
        [SerializeField, Min(0.25f)] private float _spacing = 1.5f;

        [Header("Height")]
        [Tooltip("On: drop a ray from the spline to find the ground, then float above it.\nOff: the spheres sit exactly on the spline.")]
        [SerializeField] private bool _snapToGround = true;

        [Tooltip("Height of the sphere centre above the ground, in metres.")]
        [SerializeField, Min(0f)] private float _heightAboveGround = 1f;

        [Tooltip("Layers the ground ray can hit. Defaults to the Ground layer.")]
        [SerializeField] private LayerMask _groundLayers = ~0;

        [Tooltip("The ray searches this far above and below the spline for ground.")]
        [SerializeField, Min(0.5f)] private float _groundSearchRange = 20f;

        [Header("Colour")]
        [SerializeField] private TrailColorMode _colorMode = TrailColorMode.Single;
        [SerializeField] private Color _color = new Color(1f, 0.45f, 0.65f);
        [SerializeField] private Color[] _palette =
        {
            new Color(1f, 0.45f, 0.65f),  // pink
            new Color(1f, 0.6f, 0.3f),    // orange
            new Color(1f, 0.83f, 0.3f),   // yellow
            new Color(0.45f, 0.9f, 0.6f), // mint
            new Color(0.4f, 0.75f, 1f),   // sky blue
            new Color(0.7f, 0.55f, 1f),   // lavender
        };

        [Header("Bob")]
        [Tooltip("How far a sphere moves up and down from its rest height, in metres. 0 turns bobbing off.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.12f;

        [Tooltip("Full up-and-down moves per second.")]
        [SerializeField, Min(0f)] private float _bobSpeed = 0.6f;

        [Tooltip("Delay between neighbouring spheres, in fractions of a wave. 0 = all together, 0.1 = a soft ripple.")]
        [SerializeField, Range(0f, 1f)] private float _bobRipple = 0.08f;

        // Runtime bob state. A struct list keeps the data packed together in memory.
        private struct BobEntry
        {
            public Transform Target;
            public Vector3 RestPosition;
            public float Phase;
        }

        private readonly List<BobEntry> _bobbing = new List<BobEntry>();

        // Reused between calls so building a trail allocates nothing after the first time.
        private static readonly List<float> DistanceBuffer = new List<float>();

        private SplineContainer _container;

        public ColorSphere SpherePrefab => _spherePrefab;

        public SplineContainer Container
        {
            get
            {
                if (_container == null)
                {
                    _container = GetComponent<SplineContainer>();
                }

                return _container;
            }
        }

        /// <summary>
        /// Computes every sphere spot for the current spline and settings.
        /// Used by the Editor to build the spheres and draw the Scene view preview.
        /// </summary>
        /// <param name="results">Cleared, then filled. Caller-owned to avoid allocations.</param>
        public void CalculatePoints(List<TrailPoint> results)
        {
            results.Clear();

            SplineContainer container = Container;
            if (container == null)
            {
                return;
            }

            Matrix4x4 localToWorld = transform.localToWorldMatrix;

            foreach (Spline spline in container.Splines)
            {
                // Spacing is measured in world metres, so a scaled trail object
                // still gets the gap the designer typed.
                float worldLength = spline.CalculateLength(localToWorld);
                float localLength = spline.GetLength();
                if (worldLength <= Mathf.Epsilon)
                {
                    continue;
                }

                float worldToLocal = localLength / worldLength;
                TrailLayout.GetDistances(worldLength, _spacing, spline.Closed, DistanceBuffer);

                foreach (float distance in DistanceBuffer)
                {
                    // Normalized t is NOT proportional to distance on a curve (the knots
                    // can be unevenly spaced), so convert through the package's length table.
                    float t = spline.ConvertIndexUnit(distance * worldToLocal, PathIndexUnit.Distance, PathIndexUnit.Normalized);
                    Vector3 onSpline = localToWorld.MultiplyPoint3x4(spline.EvaluatePosition(t));
                    results.Add(PlaceAbove(onSpline));
                }
            }
        }

        /// <summary>
        /// The colour sphere number <paramref name="index"/> should have.
        /// Returns false in <see cref="TrailColorMode.RandomPerSphere"/>: the sphere picks its own.
        /// </summary>
        public bool TryGetSphereColor(int index, out Color color)
        {
            switch (_colorMode)
            {
                case TrailColorMode.Single:
                    color = _color;
                    return true;

                case TrailColorMode.CyclePalette when _palette != null && _palette.Length > 0:
                    color = _palette[index % _palette.Length];
                    return true;

                default:
                    color = Color.white;
                    return false;
            }
        }

        private TrailPoint PlaceAbove(Vector3 onSpline)
        {
            if (!_snapToGround)
            {
                return new TrailPoint(onSpline, onSpline, true);
            }

            // Start the ray above the spline so it still finds the ground when the
            // spline dips under a hill. Triggers are ignored so the ray never lands
            // on another sphere (their colliders are triggers).
            Vector3 origin = onSpline + Vector3.up * _groundSearchRange;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, _groundSearchRange * 2f,
                    _groundLayers, QueryTriggerInteraction.Ignore))
            {
                return new TrailPoint(hit.point + Vector3.up * _heightAboveGround, hit.point, true);
            }

            // No ground found: keep the sphere on the spline. The preview draws it red.
            return new TrailPoint(onSpline, onSpline, false);
        }

        private void Awake()
        {
            // The spheres are this trail's children, so no list needs to be saved:
            // the hierarchy already is the list, and it can never hold stale references.
            ColorSphere[] spheres = GetComponentsInChildren<ColorSphere>();
            _bobbing.Capacity = spheres.Length;

            for (int i = 0; i < spheres.Length; i++)
            {
                Transform target = spheres[i].transform;
                _bobbing.Add(new BobEntry
                {
                    Target = target,
                    RestPosition = target.position,
                    Phase = i * _bobRipple,
                });
            }

            // Nothing to move: switch Update off entirely instead of returning early every frame.
            enabled = _bobHeight > 0f && _bobbing.Count > 0;
        }

        private void Update()
        {
            float time = Time.time;

            // Walk backwards so removing an entry does not skip the next one.
            for (int i = _bobbing.Count - 1; i >= 0; i--)
            {
                BobEntry entry = _bobbing[i];

                // A collected sphere destroys itself. Unity's overloaded == null
                // tells us, and we drop it so it is not checked again.
                if (entry.Target == null)
                {
                    RemoveAtSwapBack(i);
                    continue;
                }

                float offset = TrailLayout.BobOffset(time, _bobHeight, _bobSpeed, entry.Phase);
                entry.Target.position = entry.RestPosition + Vector3.up * offset;
            }

            if (_bobbing.Count == 0)
            {
                enabled = false; // trail fully collected
            }
        }

        // O(1) removal: move the last entry into the hole instead of shifting the whole list.
        // Order does not matter here because each entry keeps its own phase.
        private void RemoveAtSwapBack(int index)
        {
            int last = _bobbing.Count - 1;
            _bobbing[index] = _bobbing[last];
            _bobbing.RemoveAt(last);
        }

        // Called when the component is added or reset: start on the Ground layer
        // if the project has one, looked up by name so no layer number is hard-coded.
        private void Reset()
        {
            int ground = LayerMask.GetMask("Ground");
            _groundLayers = ground != 0 ? ground : ~0;
        }
    }
}

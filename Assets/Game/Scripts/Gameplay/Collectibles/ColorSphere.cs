using Louna.Gameplay.Effects;
using UnityEngine;

namespace Louna.Gameplay.Collectibles
{
    /// <summary>
    /// A collectible sphere with a random colour.
    ///
    /// Sequence when something with a <see cref="ColorCollector"/> touches it:
    ///   1. Count it right away (the HUD reacts on touch, nothing can lose it later).
    ///   2. Play the "Collect" animation and the collect sound.
    ///   3. When the animation ends (Animation Event), spawn the explosion effect
    ///      in the sphere's colour.
    ///   4. Destroy the sphere. The explosion is its own object and cleans itself up.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ColorSphere : MonoBehaviour
    {
        // Hashing the name once avoids a string lookup every time we use it.
        private static readonly int CollectTrigger = Animator.StringToHash("Collect");

        [Header("Colour")]
        [Tooltip("One of these is picked at random when the sphere spawns.")]
        [SerializeField] private Color[] _palette =
        {
            new Color(1f, 0.45f, 0.65f),  // pink
            new Color(1f, 0.83f, 0.3f),   // yellow
            new Color(0.45f, 0.9f, 0.6f), // mint
            new Color(0.4f, 0.75f, 1f),   // sky blue
            new Color(0.7f, 0.55f, 1f),   // lavender
            new Color(1f, 0.6f, 0.3f),    // orange
        };

        [Tooltip("On: use Fixed Color instead of a random palette pick. ColorTrail sets this.")]
        [SerializeField] private bool _useFixedColor;
        [SerializeField] private Color _fixedColor = Color.white;

        [Header("References")]
        [SerializeField] private Renderer _sphereRenderer;
        [SerializeField] private Animator _animator;

        [Tooltip("The VFX prefab spawned when the sphere pops (ColorExplosion).")]
        [SerializeField] private OneShotEffect _explosionPrefab;

        [Header("Audio")]
        [SerializeField] private AudioSource _collectAudio;
        [SerializeField] private AudioClip _collectClip;

        private Collider _trigger;
        private bool _collected;

        public Color Color { get; private set; } = Color.white;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();

            if (_useFixedColor)
            {
                Color = _fixedColor;
            }
            else if (_palette != null && _palette.Length > 0)
            {
                Color = _palette[Random.Range(0, _palette.Length)];
            }

            RendererTint.Apply(_sphereRenderer, Color);

            // The Animator only matters for the one-off Collect clip. Left enabled, every
            // sphere in the level (about 100) would evaluate its empty Idle state every
            // frame, offscreen too. Waking it on pickup makes waiting spheres free.
            if (_animator != null)
            {
                _animator.enabled = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected)
            {
                return;
            }

            // Anything that can collect has a ColorCollector (the player pawn today).
            // Asking for a component instead of a tag means no string to keep in sync,
            // and the parent search works whichever child collider touched us.
            ColorCollector collector = other.GetComponentInParent<ColorCollector>();
            if (collector == null)
            {
                return;
            }

            _collected = true;
            _trigger.enabled = false; // one sphere, one pickup
            collector.Collect(this);

            if (_collectAudio != null && _collectClip != null)
            {
                _collectAudio.PlayOneShot(_collectClip);
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.enabled = true;
                _animator.SetTrigger(CollectTrigger);
            }
            else
            {
                // No animation to wait for: pop right away.
                OnCollectAnimationFinished();
            }
        }

        /// <summary>
        /// Called by an Animation Event on the last frame of the Collect clip.
        /// Public so the event can find it; it does nothing until the sphere is collected.
        /// </summary>
        public void OnCollectAnimationFinished()
        {
            if (!_collected)
            {
                return;
            }

            if (_explosionPrefab != null)
            {
                // Spawning a separate prefab (instead of a child of the sphere) means
                // the shrink animation can't scale the effect down, and the effect
                // outlives the sphere without any un-parenting tricks.
                OneShotEffect explosion = Instantiate(_explosionPrefab, transform.position, Quaternion.identity);
                explosion.Play(Color);
            }

            // A pickup is used once per level, so Destroy is the simple, correct choice.
            // An object pool would only pay off for things spawned over and over.
            Destroy(gameObject);
        }

        /// <summary>Gives this sphere one set colour instead of a random one. Editor-time setup (ColorTrail).</summary>
        public void SetFixedColor(Color color)
        {
            _useFixedColor = true;
            _fixedColor = color;
            Color = color;
            RendererTint.Apply(_sphereRenderer, color);
        }

        /// <summary>Goes back to a random palette pick when the game starts.</summary>
        public void ClearFixedColor()
        {
            _useFixedColor = false;

            // Drop the override so the Editor shows the material's own colour again.
            if (_sphereRenderer != null)
            {
                _sphereRenderer.SetPropertyBlock(null);
            }
        }

        // Runs in the Editor when the scene loads or a value changes. A property block
        // is not saved with the scene, so this re-applies the tint and the Scene view
        // shows the real trail colours instead of the plain material.
        private void OnValidate()
        {
            if (_useFixedColor)
            {
                RendererTint.Apply(_sphereRenderer, _fixedColor);
            }
        }

        // Fill the references automatically when the component is added or reset.
        private void Reset()
        {
            _sphereRenderer = GetComponent<Renderer>();
            _animator = GetComponent<Animator>();
            _collectAudio = GetComponent<AudioSource>();
        }
    }
}

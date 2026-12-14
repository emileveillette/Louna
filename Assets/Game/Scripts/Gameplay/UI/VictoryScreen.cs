using System.Collections;
using Louna.Gameplay.Collectibles;
using Louna.Gameplay.Effects;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Louna.Gameplay.UI
{
    /// <summary>
    /// The "Victory!" overlay shown when the player fills the colour bar.
    ///
    /// Event-driven: this screen does not check the score every frame. It listens to
    /// <see cref="ColorCollector.Completed"/>, which fires exactly once, on the pickup
    /// that reaches the goal. The collector does not know this screen exists, so the
    /// HUD, a sound or an analytics event can all react to the same win without the
    /// gameplay code changing.
    ///
    /// Hierarchy (built in the scene):
    ///   VictoryCanvas (this, Canvas sorted above the HUD)
    ///     Panel (CanvasGroup, inactive until the win)
    ///       Background (RawImage: the blurred snapshot; also blocks taps to the game)
    ///       Tint, SafeArea > Title / Subtitle / RestartButton
    /// </summary>
    public sealed class VictoryScreen : MonoBehaviour
    {
        [SerializeField] private ColorCollector _collector;

        [Header("UI")]
        [Tooltip("Root of the overlay. Kept inactive while hidden, so the Canvas does not draw or rebuild it.")]
        [SerializeField] private CanvasGroup _panel;
        [SerializeField] private RawImage _background;
        [SerializeField] private Button _restartButton;

        [Header("Blurred background")]
        [Tooltip("Camera that draws the game world. Empty = Camera.main.")]
        [SerializeField] private Camera _worldCamera;

        [Tooltip("Material using Hidden/Louna/KawaseBlur. Referencing it here also makes sure the shader is included in builds.")]
        [SerializeField] private Material _blurMaterial;

        [Tooltip("Snapshot size = screen size / this. Bigger = cheaper and softer.")]
        [SerializeField, Range(1, 8)] private int _downsample = 4;

        [Tooltip("Blur passes. Each one widens the blur a little.")]
        [SerializeField, Range(0, 6)] private int _blurPasses = 4;

        [Header("Timing")]
        [Tooltip("Pause before the screen appears, so the last sphere's pop can be seen.")]
        [SerializeField, Min(0f)] private float _showDelay = 0.6f;
        [SerializeField, Min(0f)] private float _fadeDuration = 0.35f;

        private RenderTexture _snapshot;
        private bool _shown;

        private void Awake()
        {
            if (_worldCamera == null)
            {
                _worldCamera = Camera.main;
            }

            HideImmediately();
        }

        // Subscribe in OnEnable and unsubscribe in OnDisable, always as a pair. A missed
        // unsubscribe keeps a destroyed screen alive in the event's list, and the next
        // win would call into a dead object.
        private void OnEnable()
        {
            if (_collector != null)
            {
                _collector.Completed += HandleCompleted;
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.AddListener(Restart);
            }
        }

        private void OnDisable()
        {
            if (_collector != null)
            {
                _collector.Completed -= HandleCompleted;
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(Restart);
            }
        }

        private void Start()
        {
            // An event only tells about changes after we subscribed. If the goal was
            // already reached before this screen woke up, show it now.
            if (_collector != null && _collector.IsComplete)
            {
                Show();
            }
        }

        private void OnDestroy()
        {
            // The snapshot is GPU memory, which the garbage collector never frees.
            BlurredSnapshot.Release(_snapshot);
            _snapshot = null;
        }

        private void HandleCompleted(ColorCollector collector)
        {
            Show();
        }

        /// <summary>Shows the overlay. Calling it again does nothing.</summary>
        public void Show()
        {
            if (_shown)
            {
                return;
            }

            _shown = true;
            StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            // Realtime waits keep working even if something sets Time.timeScale to 0.
            if (_showDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(_showDelay);
            }

            if (_worldCamera != null && _background != null)
            {
                _snapshot = BlurredSnapshot.Capture(_worldCamera, _blurMaterial, _downsample, _blurPasses);
                _background.texture = _snapshot;
            }

            _panel.alpha = 0f;
            _panel.interactable = false;
            _panel.blocksRaycasts = true; // swallow taps right away so the player stops moving
            _panel.gameObject.SetActive(true);

            for (float t = 0f; t < _fadeDuration; t += Time.unscaledDeltaTime)
            {
                _panel.alpha = t / _fadeDuration;
                yield return null;
            }

            _panel.alpha = 1f;
            _panel.interactable = true; // only clickable once fully visible
        }

        private void HideImmediately()
        {
            if (_panel == null)
            {
                return;
            }

            _panel.alpha = 0f;
            _panel.interactable = false;
            _panel.blocksRaycasts = false;
            _panel.gameObject.SetActive(false);
        }

        private void Restart()
        {
            // Guard against a double tap loading the scene twice.
            _restartButton.interactable = false;

            // Reloading the active scene resets every sphere, the score and the player.
            // The build index is used instead of the name: no string to keep in sync
            // if the scene is renamed (the scene must be in the build's scene list).
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

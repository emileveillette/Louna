using Louna.Gameplay.Collectibles;
using UnityEngine;

namespace Louna.Gameplay.UI
{
    /// <summary>
    /// The HUD bar that fills as the player collects spheres.
    ///
    /// The fill is a RectTransform whose right anchor goes from 0 to 1, so it works
    /// with any sprite (no "Filled" image type needed). The bar glides to its new
    /// value instead of jumping, which reads better on a small phone screen.
    /// </summary>
    public sealed class CollectionBar : MonoBehaviour
    {
        [SerializeField] private ColorCollector _collector;

        [Tooltip("The fill rectangle. Its anchors are driven by this script.")]
        [SerializeField] private RectTransform _fill;

        [Tooltip("How fast the fill catches up, in full bars per second.")]
        [SerializeField, Min(0.01f)] private float _fillSpeed = 1f;

        private float _shown;
        private float _target;

        // Subscribe/unsubscribe as a pair so a disabled bar never gets events.
        private void OnEnable()
        {
            if (_collector != null)
            {
                _collector.ProgressChanged += HandleProgressChanged;
            }
        }

        private void OnDisable()
        {
            if (_collector != null)
            {
                _collector.ProgressChanged -= HandleProgressChanged;
            }
        }

        private void Start()
        {
            // Start at the real value without animating (e.g. after loading a save).
            _target = _collector != null ? _collector.Normalized : 0f;
            _shown = _target;
            ApplyFill(_shown);
        }

        private void HandleProgressChanged(ColorCollector collector)
        {
            _target = collector.Normalized;
        }

        private void Update()
        {
            if (Mathf.Approximately(_shown, _target))
            {
                return;
            }

            _shown = Mathf.MoveTowards(_shown, _target, _fillSpeed * Time.deltaTime);
            ApplyFill(_shown);
        }

        private void ApplyFill(float amount)
        {
            if (_fill == null)
            {
                return;
            }

            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
            _fill.offsetMin = Vector2.zero;
            _fill.offsetMax = Vector2.zero;
        }
    }
}

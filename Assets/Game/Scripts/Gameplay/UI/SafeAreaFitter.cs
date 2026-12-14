using UnityEngine;

namespace Louna.Gameplay.UI
{
    /// <summary>
    /// Shrinks a UI panel to Screen.safeArea, so buttons never sit under a
    /// notch, a camera hole or the home indicator. Put it on a full-screen
    /// RectTransform under the Canvas and place the HUD inside it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _appliedSafeArea;
        private Vector2Int _appliedScreenSize;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        // The safe area changes when the phone rotates. Checking two values per
        // frame is cheap, and we only touch the RectTransform when they change.
        private void Update()
        {
            if (Screen.safeArea != _appliedSafeArea ||
                Screen.width != _appliedScreenSize.x ||
                Screen.height != _appliedScreenSize.y)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            Rect safeArea = Screen.safeArea;
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);

            // Anchors are 0..1 fractions of the parent, so convert pixels to fractions.
            _rectTransform.anchorMin = safeArea.position / screenSize;
            _rectTransform.anchorMax = (safeArea.position + safeArea.size) / screenSize;

            _appliedSafeArea = safeArea;
            _appliedScreenSize = new Vector2Int(Screen.width, Screen.height);
        }
    }
}

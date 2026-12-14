using UnityEngine;

namespace Louna.Gameplay.Input
{
    /// <summary>
    /// Classifies a press: a "tap" is short and does not move much; anything
    /// longer or further is a hold or a drag, which the player uses to steer
    /// the character continuously.
    ///
    /// This is a plain C# class with no MonoBehaviour and no Unity input calls,
    /// so it can be unit tested in Edit Mode without a scene or a device.
    /// </summary>
    public sealed class TapDetector
    {
        private readonly float _maxDurationSeconds;
        private readonly float _maxMovementPixelsSqr;

        private Vector2 _pressPosition;
        private float _pressTime;
        private bool _isPressed;
        private bool _isHoldOrDrag;

        public TapDetector(float maxDurationSeconds, float maxMovementPixels)
        {
            _maxDurationSeconds = maxDurationSeconds;
            // Compare squared distances so we never need a square root.
            _maxMovementPixelsSqr = maxMovementPixels * maxMovementPixels;
        }

        public void Press(Vector2 screenPosition, float time)
        {
            _pressPosition = screenPosition;
            _pressTime = time;
            _isPressed = true;
            _isHoldOrDrag = false;
        }

        public bool IsPressed => _isPressed;

        /// <summary>
        /// True once the current press can no longer be a tap: held too long or
        /// moved too far. From then on it is a hold or a drag.
        /// </summary>
        public bool IsHoldOrDrag(Vector2 screenPosition, float time)
        {
            // Latch: once a press has become a drag, coming back to where it
            // started must not turn it into a tap again.
            if (_isPressed && !_isHoldOrDrag && !IsTapLike(screenPosition, time))
            {
                _isHoldOrDrag = true;
            }

            return _isPressed && _isHoldOrDrag;
        }

        /// <summary>Returns true when this release completes a tap.</summary>
        public bool Release(Vector2 screenPosition, float time)
        {
            if (!_isPressed)
            {
                return false;
            }

            _isPressed = false;

            return !_isHoldOrDrag && IsTapLike(screenPosition, time);
        }

        private bool IsTapLike(Vector2 screenPosition, float time)
        {
            bool isQuick = time - _pressTime <= _maxDurationSeconds;
            bool isStill = (screenPosition - _pressPosition).sqrMagnitude <= _maxMovementPixelsSqr;
            return isQuick && isStill;
        }
    }
}

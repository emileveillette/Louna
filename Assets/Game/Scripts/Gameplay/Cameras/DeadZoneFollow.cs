using UnityEngine;

namespace Louna.Gameplay.Cameras
{
    /// <summary>
    /// The math behind a dead-zone follow camera, kept apart from MonoBehaviour so
    /// it can be unit tested without a scene.
    ///
    /// The "focus" is the point on the ground the camera looks at. Around it sits
    /// an invisible circle (the dead zone). While the target stays inside the
    /// circle the focus does not move. Once the target crosses the edge, the
    /// focus slides toward the spot that puts the target back on the edge.
    ///
    /// Everything happens on the ground plane (X/Z): jumping or walking up a slope
    /// never makes the camera bob.
    /// </summary>
    public static class DeadZoneFollow
    {
        /// <summary>
        /// Where the focus should be so the target sits exactly on the circle's
        /// edge. Returns the focus unchanged while the target is inside the circle.
        /// </summary>
        public static Vector3 GetDesiredFocus(Vector3 focus, Vector3 target, float radius)
        {
            Vector3 offset = target - focus;
            offset.y = 0f;

            float distance = offset.magnitude;
            if (distance <= radius)
            {
                return focus;
            }

            // How far past the edge the target is, along the line focus -> target.
            float overshoot = distance - radius;
            return focus + offset / distance * overshoot;
        }

        /// <summary>
        /// Moves the focus one frame toward <see cref="GetDesiredFocus"/>, never
        /// faster than <paramref name="speed"/> (metres per second).
        /// </summary>
        public static Vector3 Step(Vector3 focus, Vector3 target, float radius, float speed, float deltaTime)
        {
            Vector3 desired = GetDesiredFocus(focus, target, radius);

            // MoveTowards caps the step and never overshoots, so the camera stops
            // exactly on the edge instead of oscillating around it.
            return Vector3.MoveTowards(focus, desired, speed * deltaTime);
        }
    }
}

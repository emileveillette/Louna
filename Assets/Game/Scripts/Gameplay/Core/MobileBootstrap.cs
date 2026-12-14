using UnityEngine;

namespace Louna.Gameplay.Core
{
    /// <summary>
    /// Applies mobile-wide settings once, before the first scene loads.
    /// RuntimeInitializeOnLoadMethod means it runs automatically in every build
    /// and every Play session, with no object to forget to put in a scene.
    /// </summary>
    public static class MobileBootstrap
    {
        // Mobile platforms default to 30 FPS. 60 feels much smoother for a
        // tap-to-move game; drop to 30 later if battery or heat becomes an issue.
        private const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Application.targetFrameRate = TargetFrameRate;

            // The player plays with taps, not constant touches, so stop the
            // phone from dimming and locking the screen mid-game.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}

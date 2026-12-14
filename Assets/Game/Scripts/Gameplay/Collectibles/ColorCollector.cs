using System;
using UnityEngine;

namespace Louna.Gameplay.Collectibles
{
    /// <summary>
    /// Put this on anything that may pick up <see cref="ColorSphere"/>s (the player
    /// pawn). It keeps the count and tells listeners, such as the HUD bar, when it
    /// changes. The sphere does not know about the UI, and the UI does not know about
    /// spheres: each side only knows this component.
    /// </summary>
    public sealed class ColorCollector : MonoBehaviour
    {
        [Tooltip("Spheres needed to fill the bar.")]
        [SerializeField, Min(1)] private int _goal = 100;

        private CollectionProgress _progress;

        /// <summary>Raised after every pickup that counted.</summary>
        public event Action<ColorCollector> ProgressChanged;

        /// <summary>Raised once, on the pickup that reaches the goal.</summary>
        public event Action<ColorCollector> Completed;

        public int Count => Progress.Count;
        public int Goal => Progress.Goal;
        public float Normalized => Progress.Normalized;
        public bool IsComplete => Progress.IsComplete;

        // Created on first use, so another script's Awake or Start can read it in
        // any order without a null check.
        private CollectionProgress Progress => _progress ??= new CollectionProgress(_goal);

        public void Collect(ColorSphere sphere)
        {
            if (!Progress.Add())
            {
                return;
            }

            ProgressChanged?.Invoke(this);

            if (Progress.IsComplete)
            {
                Completed?.Invoke(this);
            }
        }
    }
}

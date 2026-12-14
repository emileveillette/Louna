using System.Collections.Generic;
using UnityEngine;

namespace Louna.Gameplay.Collectibles
{
    /// <summary>
    /// The maths behind <see cref="ColorTrail"/>, kept free of scenes, splines and physics.
    ///
    /// Pure functions (same input, same output, no side effects) can be unit tested
    /// in Edit Mode in milliseconds, without building a scene. The component only
    /// gathers the inputs (spline length, time) and applies the results.
    /// </summary>
    public static class TrailLayout
    {
        /// <summary>
        /// Safety cap: a spacing typed by mistake (0.001) must not spawn
        /// a hundred thousand spheres and freeze the Editor.
        /// </summary>
        public const int MaxPointsPerSpline = 500;

        /// <summary>
        /// Fills <paramref name="results"/> with distances along a path where spheres go.
        ///
        /// Open path: one sphere at each end, the rest spread evenly between them,
        /// so the real gap is as close to <paramref name="spacing"/> as it can be.
        /// Closed loop: the spheres are spread evenly around the loop, and none is
        /// placed at the very end, because the end is the same point as the start.
        /// </summary>
        /// <param name="results">Cleared, then filled. The caller owns the list so it can reuse it (no garbage).</param>
        public static void GetDistances(float length, float spacing, bool closed, List<float> results)
        {
            results.Clear();

            if (length <= 0f || spacing <= 0f)
            {
                return;
            }

            if (closed)
            {
                int count = Mathf.Clamp(Mathf.RoundToInt(length / spacing), 1, MaxPointsPerSpline);
                float step = length / count;
                for (int i = 0; i < count; i++)
                {
                    results.Add(i * step);
                }

                return;
            }

            // Number of gaps that best matches the wanted spacing; at least one sphere.
            int gaps = Mathf.Clamp(Mathf.RoundToInt(length / spacing), 0, MaxPointsPerSpline - 1);
            if (gaps == 0)
            {
                results.Add(0f);
                return;
            }

            float gap = length / gaps;
            for (int i = 0; i <= gaps; i++)
            {
                results.Add(i * gap);
            }
        }

        /// <summary>
        /// Vertical offset of one sphere at a given time: a sine wave.
        ///
        /// <paramref name="phase"/> shifts each sphere a bit along the wave, so a trail
        /// moves like a gentle ripple instead of every sphere bobbing in lockstep.
        /// </summary>
        /// <param name="height">Distance from the middle to the top of the wave, in metres.</param>
        /// <param name="cyclesPerSecond">How many full up-and-down moves per second.</param>
        /// <param name="phase">Offset along the wave, in cycles (0.25 = a quarter wave later).</param>
        public static float BobOffset(float time, float height, float cyclesPerSecond, float phase)
        {
            return height * Mathf.Sin(2f * Mathf.PI * (time * cyclesPerSecond + phase));
        }
    }
}

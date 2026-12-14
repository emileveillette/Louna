using UnityEngine;

namespace Louna.Gameplay.Effects
{
    /// <summary>
    /// Takes ONE blurred picture of what a camera sees, for a menu background.
    ///
    /// Mobile cost model: a live blur (a post effect) costs GPU time every frame for
    /// as long as the menu is open. A menu background does not need to move, so we
    /// pay once: render the camera into a small texture (1/4 of the screen has 1/16
    /// of the pixels), blur it a few times, and show that texture. After that the
    /// menu costs nothing extra per frame.
    /// </summary>
    public static class BlurredSnapshot
    {
        private static readonly int OffsetId = Shader.PropertyToID("_Offset");

        /// <summary>
        /// Renders <paramref name="camera"/> and returns a blurred texture.
        /// The caller owns the result and must call <see cref="Release"/> when done:
        /// a RenderTexture is GPU memory, the garbage collector does not free it.
        /// </summary>
        /// <param name="downsample">Divide the screen size by this (4 = quarter size).</param>
        /// <param name="passes">Blur passes; each one widens the blur.</param>
        public static RenderTexture Capture(Camera camera, Material blurMaterial, int downsample, int passes)
        {
            int width = Mathf.Max(1, Screen.width / Mathf.Max(1, downsample));
            int height = Mathf.Max(1, Screen.height / Mathf.Max(1, downsample));

            var result = new RenderTexture(width, height, 24, RenderTextureFormat.Default)
            {
                name = "BlurredSnapshot",
                filterMode = FilterMode.Bilinear, // bilinear reads are half of the blur
                wrapMode = TextureWrapMode.Clamp,  // no colour bleeding in from the far edge
            };

            // 1. Render the camera straight into the small texture. Only the 3D world is
            //    drawn: Screen Space - Overlay UI is not part of a camera, so the HUD
            //    stays out of the background.
            RenderTexture previousTarget = camera.targetTexture;
            camera.targetTexture = result;
            camera.Render();
            camera.targetTexture = previousTarget;

            if (blurMaterial == null || passes <= 0)
            {
                return result;
            }

            // 2. Ping-pong between the result and a temporary texture. GetTemporary
            //    reuses textures from Unity's pool instead of allocating new ones.
            RenderTexture temp = RenderTexture.GetTemporary(width, height, 0, result.format);
            temp.filterMode = FilterMode.Bilinear;
            temp.wrapMode = TextureWrapMode.Clamp;

            RenderTexture source = result;
            RenderTexture destination = temp;
            for (int i = 0; i < passes; i++)
            {
                blurMaterial.SetFloat(OffsetId, i);
                Graphics.Blit(source, destination, blurMaterial);
                (source, destination) = (destination, source);
            }

            // After an odd number of passes the final image sits in temp; copy it home.
            if (source != result)
            {
                Graphics.Blit(source, result);
            }

            RenderTexture.ReleaseTemporary(temp);
            return result;
        }

        /// <summary>Frees the texture's GPU memory. Safe to call with null.</summary>
        public static void Release(RenderTexture texture)
        {
            if (texture == null)
            {
                return;
            }

            texture.Release();
            Object.Destroy(texture);
        }
    }
}

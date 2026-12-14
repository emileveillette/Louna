using UnityEngine;

namespace Louna.Gameplay.Effects
{
    /// <summary>
    /// Changes one renderer's colour without touching its material asset.
    ///
    /// A MaterialPropertyBlock stores per-renderer values. The alternative,
    /// renderer.material, silently clones the material for every object: more
    /// memory, and each clone must be destroyed by hand or it leaks.
    /// </summary>
    public static class RendererTint
    {
        // URP Lit, Simple Lit and our ToonLit shader graph all name their colour _BaseColor.
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Reused to avoid allocating a block on every call.
        private static MaterialPropertyBlock _block;

        public static void Apply(Renderer target, Color color)
        {
            if (target == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            target.SetPropertyBlock(_block);
        }
    }
}

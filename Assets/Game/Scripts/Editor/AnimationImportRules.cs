using UnityEditor;
using UnityEngine;

namespace Louna.Editor
{
    /// <summary>
    /// Import rules for animation-only FBX files (Mixamo "Without Skin").
    ///
    /// Drop an FBX into <see cref="ClipsFolder"/> and it is set up the same way
    /// every time: Humanoid rig, avatar copied from the player model, no
    /// materials, one looping clip named after the file. Nobody has to remember
    /// the eight checkboxes, so two people can never import a clip differently.
    /// </summary>
    public sealed class AnimationImportRules : AssetPostprocessor
    {
        // Only files under this folder are touched: the rule never surprises
        // anyone importing a prop or a level mesh elsewhere.
        public const string ClipsFolder = "Assets/Animation/Player/Clips/";

        // The model that owns the skeleton. Every clip borrows its avatar so all
        // clips agree on the bone mapping (this is what lets them be shared).
        public const string SourceModelPath = "Assets/Prefabs/Character/Player Pawn.fbx";

        private static bool IsAnimationClipFile(string path) =>
            path.StartsWith(ClipsFolder) && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!IsAnimationClipFile(assetPath))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;

            // Re-import this clip whenever the source model changes, so a new
            // avatar on the character is picked up by every clip.
            context.DependsOnSourceAsset(SourceModelPath);

            importer.animationType = ModelImporterAnimationType.Human;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;

            Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(SourceModelPath);
            if (avatar != null && avatar.isHuman)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatar;
            }
            else
            {
                // Mixamo clips carry the same skeleton, so building an avatar
                // from the clip itself still works; we just warn about it.
                Debug.LogWarning($"[AnimationImportRules] No humanoid avatar at {SourceModelPath}; " +
                                 $"{assetPath} creates its own avatar instead.");
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!IsAnimationClipFile(assetPath))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;

            // Only the first import gets the defaults. Once someone tweaks the
            // clip in the Inspector, their settings win and are never overwritten.
            if (importer.clipAnimations.Length > 0)
            {
                return;
            }

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            for (int i = 0; i < clips.Length; i++)
            {
                // Mixamo names every take "mixamo.com"; the file name is far more useful.
                clips[i].name = clips.Length == 1 ? fileName : $"{fileName}_{i}";
                ApplyLocomotionDefaults(clips[i]);
            }

            importer.clipAnimations = clips;
        }

        /// <summary>
        /// Loop the clip and keep the character upright. Horizontal movement is
        /// left as root motion; the Animator ignores it (Apply Root Motion off)
        /// because the NavMeshAgent owns the position.
        /// </summary>
        public static void ApplyLocomotionDefaults(ModelImporterClipAnimation clip)
        {
            clip.loopTime = true;
            clip.lockRootRotation = true;     // Root Transform Rotation: Bake Into Pose
            clip.keepOriginalOrientation = true;
            clip.lockRootHeightY = true;      // Root Transform Position (Y): Bake Into Pose
            clip.keepOriginalPositionY = true;
            clip.lockRootPositionXZ = false;  // XZ stays root motion, which we ignore
        }
    }
}

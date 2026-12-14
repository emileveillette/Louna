using System.Collections.Generic;
using Louna.Gameplay.Collectibles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace Louna.Editor
{
    /// <summary>
    /// Inspector and Scene view tools for <see cref="ColorTrail"/>.
    ///
    /// Why this lives in an Editor-only assembly: PrefabUtility, Undo and Handles do not
    /// exist in a player build. Keeping them here means the game code compiles for
    /// iOS/Android with no #if UNITY_EDITOR blocks, and none of this ships to the device.
    ///
    /// Rebuild model: the spheres are derived data. Any change to the spline, the
    /// settings or the trail's position rebuilds them from scratch. Undo restores the
    /// spline or setting, and the spheres are rebuilt from that, so they always match.
    /// </summary>
    [CustomEditor(typeof(ColorTrail))]
    [CanEditMultipleObjects]
    public sealed class ColorTrailEditor : UnityEditor.Editor
    {
        private const string AutoRebuildPrefKey = "Louna.ColorTrail.AutoRebuild";

        // Shared buffer: gizmos redraw every frame, so they must not allocate.
        private static readonly List<TrailPoint> PointBuffer = new List<TrailPoint>();

        // A queued rebuild runs once, even if ten changes arrive in the same frame
        // (dragging a spline knot fires Spline.Changed many times per frame).
        private static readonly HashSet<ColorTrail> PendingRebuilds = new HashSet<ColorTrail>();

        private static bool AutoRebuild
        {
            get => EditorPrefs.GetBool(AutoRebuildPrefKey, true);
            set => EditorPrefs.SetBool(AutoRebuildPrefKey, value);
        }

        private void OnEnable()
        {
            Spline.Changed += OnSplineChanged;
            Undo.undoRedoPerformed += OnUndoRedo;

            // hasChanged starts true on every transform; clear it so merely selecting
            // the trail does not trigger a rebuild (and dirty the scene).
            foreach (Object t in targets)
            {
                ((ColorTrail)t).transform.hasChanged = false;
            }
        }

        // Always unsubscribe what you subscribe: a static event keeps the editor alive
        // otherwise, and its callbacks keep firing after the inspector is gone.
        private void OnDisable()
        {
            Spline.Changed -= OnSplineChanged;
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        public override void OnInspectorGUI()
        {
            bool changed = DrawDefaultInspector();

            EditorGUILayout.Space();
            AutoRebuild = EditorGUILayout.ToggleLeft(
                new GUIContent("Auto Rebuild", "Rebuild the spheres whenever the spline or a setting changes."),
                AutoRebuild);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rebuild Spheres"))
                {
                    foreach (Object t in targets)
                    {
                        Rebuild((ColorTrail)t);
                    }
                }

                if (GUILayout.Button("Clear Spheres"))
                {
                    foreach (Object t in targets)
                    {
                        Clear((ColorTrail)t);
                    }
                }
            }

            if (targets.Length == 1)
            {
                DrawStatus((ColorTrail)target);
            }

            if (changed && AutoRebuild)
            {
                QueueAllTargets();
            }
        }

        // Moving or rotating the trail object moves the ray origins, so rebuild then too.
        private void OnSceneGUI()
        {
            var trail = (ColorTrail)target;
            if (trail.transform.hasChanged)
            {
                trail.transform.hasChanged = false;
                if (AutoRebuild)
                {
                    QueueRebuild(trail);
                }
            }
        }

        private static void DrawStatus(ColorTrail trail)
        {
            if (trail.SpherePrefab == null)
            {
                EditorGUILayout.HelpBox("Pick a Sphere Prefab (ColorSpheres) to build the trail.", MessageType.Info);
                return;
            }

            CalculatePoints(trail);
            int missed = 0;
            foreach (TrailPoint point in PointBuffer)
            {
                if (!point.Grounded)
                {
                    missed++;
                }
            }

            EditorGUILayout.HelpBox($"{PointBuffer.Count} spheres on this trail.", MessageType.None);
            if (missed > 0)
            {
                EditorGUILayout.HelpBox(
                    $"{missed} sphere(s) found no ground under the spline (red in the Scene view). " +
                    "Check Ground Layers, or move the spline closer to the ground.",
                    MessageType.Warning);
            }
        }

        private void OnSplineChanged(Spline spline, int knotIndex, SplineModification modification)
        {
            if (!AutoRebuild)
            {
                return;
            }

            foreach (Object t in targets)
            {
                var trail = (ColorTrail)t;
                if (trail != null && Contains(trail.Container, spline))
                {
                    QueueRebuild(trail);
                }
            }
        }

        private void OnUndoRedo()
        {
            if (AutoRebuild)
            {
                QueueAllTargets();
            }
        }

        private void QueueAllTargets()
        {
            foreach (Object t in targets)
            {
                QueueRebuild((ColorTrail)t);
            }
        }

        // Spline.Changed can fire in the middle of a Scene view drag, where creating and
        // destroying objects is not safe. delayCall runs after the current Editor update.
        private static void QueueRebuild(ColorTrail trail)
        {
            if (PendingRebuilds.Count == 0)
            {
                EditorApplication.delayCall += FlushRebuilds;
            }

            PendingRebuilds.Add(trail);
        }

        private static void FlushRebuilds()
        {
            foreach (ColorTrail trail in PendingRebuilds)
            {
                // The trail may have been deleted since it was queued (Unity null check).
                if (trail != null)
                {
                    Rebuild(trail);
                }
            }

            PendingRebuilds.Clear();
        }

        private static void Rebuild(ColorTrail trail)
        {
            // Play Mode changes are thrown away on exit; never edit the scene then.
            if (EditorApplication.isPlayingOrWillChangePlaymode || trail.SpherePrefab == null)
            {
                return;
            }

            Clear(trail);

            CalculatePoints(trail);
            for (int i = 0; i < PointBuffer.Count; i++)
            {
                // InstantiatePrefab (not Object.Instantiate) keeps the link to the prefab,
                // so a later change to ColorSpheres.prefab still reaches every sphere.
                var go = (GameObject)PrefabUtility.InstantiatePrefab(trail.SpherePrefab.gameObject, trail.transform);
                go.name = $"ColorSphere_{i:000}";
                go.transform.SetPositionAndRotation(PointBuffer[i].Position, Quaternion.identity);

                var sphere = go.GetComponent<ColorSphere>();
                if (trail.TryGetSphereColor(i, out Color color))
                {
                    sphere.SetFixedColor(color);
                }
                else
                {
                    sphere.ClearFixedColor();
                }

                // Fields changed from code on a prefab instance must be recorded as
                // overrides, or Unity drops them the next time the prefab reimports.
                PrefabUtility.RecordPrefabInstancePropertyModifications(sphere);
            }

            MarkDirty(trail);
        }

        private static void Clear(ColorTrail trail)
        {
            // Only direct children: a sphere someone placed deeper on purpose is left alone.
            Transform root = trail.transform;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (child.GetComponent<ColorSphere>() != null)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            MarkDirty(trail);
        }

        private static void MarkDirty(ColorTrail trail)
        {
            // Without this, the scene does not know it changed and the spheres are lost on close.
            if (trail.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(trail.gameObject.scene);
            }
        }

        private static void CalculatePoints(ColorTrail trail)
        {
            // Outside Play Mode the physics world is not updated when objects move or
            // are created. Syncing first makes the ground rays see the scene as it is now
            // (it is cheap when nothing changed).
            Physics.SyncTransforms();
            trail.CalculatePoints(PointBuffer);
        }

        private static bool Contains(SplineContainer container, Spline spline)
        {
            if (container == null)
            {
                return false;
            }

            foreach (Spline s in container.Splines)
            {
                if (s == spline)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Scene view preview, drawn while the trail is selected: a ring where each sphere
        /// floats, in its colour, and a line down to the ground spot the ray found.
        /// Red ring = no ground under that spot.
        ///
        /// [DrawGizmo] keeps gizmo code in the Editor assembly instead of an
        /// OnDrawGizmos method on the runtime component.
        /// </summary>
        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawPreview(ColorTrail trail, GizmoType gizmoType)
        {
            CalculatePoints(trail);

            for (int i = 0; i < PointBuffer.Count; i++)
            {
                TrailPoint point = PointBuffer[i];
                Color color = point.Grounded
                    ? (trail.TryGetSphereColor(i, out Color c) ? c : Color.white)
                    : Color.red;

                Handles.color = color;
                Handles.DrawWireDisc(point.Position, Vector3.up, 0.3f);
                Handles.DrawDottedLine(point.Anchor, point.Position, 3f);
            }
        }
    }
}

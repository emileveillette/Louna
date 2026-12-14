using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Louna.Editor
{
    /// <summary>
    /// Editor-only workaround so Unity Remote 5 touches reach the Input System.
    ///
    /// Why it exists: the Input System (1.20) looks for Unity's remote API,
    /// UnityEditor.Remote.GenericRemote, inside the main UnityEditor assembly.
    /// In Unity 6.6 that class lives in its own module assembly
    /// (UnityEditor.GenericRemoteModule), so the lookup returns null and the
    /// Input System silently never receives a single touch from the phone.
    /// The phone still shows the game, which makes the bug look like "no input".
    ///
    /// This bridge finds the class in the right assembly and registers the Input
    /// System's own message handler with it. It does nothing when the Input
    /// System can already find the API itself, so it becomes a no-op once Unity
    /// or the package fixes the mismatch. Delete this file at that point.
    /// </summary>
    [InitializeOnLoad]
    internal static class UnityRemoteInputBridge
    {
        private const string RemoteTypeName = "UnityEditor.Remote.GenericRemote";
        private const string RemoteAssemblyName = "UnityEditor.GenericRemoteModule";
        private const string SupportTypeName = "UnityEngine.InputSystem.UnityRemoteSupport";

        private static Func<IntPtr, bool> s_Handler;
        private static Type s_RemoteType;

        static UnityRemoteInputBridge()
        {
            // The Input System registers itself in its own InitializeOnLoad, so the
            // order between us is not guaranteed. Wait one editor tick to be safe.
            EditorApplication.delayCall += Register;

            // Pair every registration with a removal before scripts reload,
            // so the native side never calls a delegate from an old domain.
            AssemblyReloadEvents.beforeAssemblyReload += Unregister;
        }

        private static void Register()
        {
            bool inputSystemFoundItItself = typeof(EditorApplication).Assembly.GetType(RemoteTypeName) != null;
            if (inputSystemFoundItItself || s_Handler != null)
            {
                return;
            }

            // An assembly-qualified name loads the type straight from its module assembly.
            s_RemoteType = Type.GetType(RemoteTypeName + ", " + RemoteAssemblyName);
            Type supportType = typeof(InputSystem).Assembly.GetType(SupportTypeName);
            MethodInfo getHandler = supportType?.GetMethod("GetMessageHandlerForTesting", BindingFlags.NonPublic | BindingFlags.Static);
            MethodInfo addHandler = s_RemoteType?.GetMethod("AddMessageHandler", BindingFlags.Public | BindingFlags.Static);

            if (getHandler == null || addHandler == null)
            {
                Debug.LogWarning("[UnityRemoteInputBridge] Unity or Input System internals changed; Unity Remote touches may not work. Check for a package update.");
                return;
            }

            s_Handler = (Func<IntPtr, bool>)getHandler.Invoke(null, null);
            addHandler.Invoke(null, new object[] { s_Handler });
        }

        private static void Unregister()
        {
            if (s_Handler == null)
            {
                return;
            }

            s_RemoteType?.GetMethod("RemoveMessageHandler", BindingFlags.Public | BindingFlags.Static)
                ?.Invoke(null, new object[] { s_Handler });
            s_Handler = null;
        }
    }
}

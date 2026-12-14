using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Louna.Gameplay.Input
{
    /// <summary>
    /// Turns raw pointer input into a single gameplay event: "the player tapped here".
    ///
    /// It binds to the generic Pointer device, so the same code works with a finger
    /// on a phone (Touchscreen), with Unity Remote, and with the mouse in the Editor.
    /// It knows nothing about characters, cameras or the world: other components
    /// subscribe to Tapped.
    /// </summary>
    public sealed class TapInputReader : MonoBehaviour
    {
        [Header("Binding (editable in the Inspector)")]
        [SerializeField]
        private InputAction _pressAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");

        [Header("What counts as a tap")]
        [Tooltip("A press held longer than this is a hold, not a tap.")]
        [SerializeField, Min(0f)] private float _maxTapDuration = 0.35f;

        [Tooltip("A press that moves further than this (in pixels) is a drag, not a tap.")]
        [SerializeField, Min(0f)] private float _maxTapMovementPixels = 25f;

        [Tooltip("Ignore taps that land on UI, such as a pause button.")]
        [SerializeField] private bool _ignoreTapsOverUI = true;

        /// <summary>Raised with the screen position of every completed tap.</summary>
        public event Action<Vector2> Tapped;

        /// <summary>
        /// Raised every frame while a press is held or dragged (after it stopped
        /// being a possible tap), with the finger's current screen position.
        /// </summary>
        public event Action<Vector2> Dragged;

        private TapDetector _tapDetector;

        // The device that started the current press. Several pointers can exist at
        // once (the Editor mouse plus the Unity Remote touchscreen), so we read the
        // position from the device that was actually pressed, never from "any pointer".
        private Pointer _pressingPointer;

        private void Awake()
        {
            _tapDetector = new TapDetector(_maxTapDuration, _maxTapMovementPixels);
        }

        // Enable and disable as a pair so the action never listens while this object is off.
        private void OnEnable()
        {
            _pressAction.Enable();
        }

        private void OnDisable()
        {
            _pressAction.Disable();
            _pressingPointer = null;
        }

        // We poll in Update instead of using action callbacks. Callbacks fire during
        // input event processing, where the UI EventSystem is not yet up to date for
        // this frame, so the "is the pointer over UI?" check would be wrong.
        private void Update()
        {
            float now = Time.unscaledTime;

            if (_pressAction.WasPressedThisFrame())
            {
                _pressingPointer = _pressAction.activeControl?.device as Pointer;

                // Check UI on the press, not the release: on a touchscreen the finger
                // has already left the UI system's tracking by the time it lifts.
                if (_pressingPointer != null && !(_ignoreTapsOverUI && IsPointerOverUI()))
                {
                    _tapDetector.Press(_pressingPointer.position.ReadValue(), now);
                }
            }

            // While the finger stays down, report it once it has become a hold or drag.
            if (_pressingPointer != null && !_pressAction.WasReleasedThisFrame())
            {
                Vector2 position = _pressingPointer.position.ReadValue();
                if (_tapDetector.IsHoldOrDrag(position, now))
                {
                    Dragged?.Invoke(position);
                }
            }

            if (_pressAction.WasReleasedThisFrame() && _pressingPointer != null)
            {
                Vector2 position = _pressingPointer.position.ReadValue();
                _pressingPointer = null;

                if (_tapDetector.Release(position, now))
                {
                    Tapped?.Invoke(position);
                }
            }
        }

        private static bool IsPointerOverUI()
        {
            EventSystem eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject();
        }
    }
}

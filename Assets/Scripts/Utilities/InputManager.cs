using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace benjohnson
{
    /// <summary>
    /// Single place that reads the pointer (mouse, touch or pen) and the back button (Escape, gamepad B) and
    /// re-broadcasts them as events, so gameplay
    /// scripts never talk to the Input System directly. Lives in the persistent utilities scene.
    /// Positions are in screen pixels. Actions are defined in code, so no input asset needs wiring.
    /// Subclasses that override Awake MUST call base.Awake().
    /// </summary>
    public class InputManager : Singleton<InputManager>
    {
        private InputAction pressAction;
        private InputAction pointAction;
        private InputAction backAction;
        private InputAction autoplayAction;
        private InputAction muteAction;

        /// <summary>Pointer went down at this screen position.</summary>
        public event Action<Vector2> PointerPressed;

        /// <summary>Pointer came up at this screen position.</summary>
        public event Action<Vector2> PointerReleased;

        /// <summary>Pointer moved to this screen position.</summary>
        public event Action<Vector2> PointerMoved;

        /// <summary>Back was pressed (Escape, or the gamepad's east button). Closes the top menu, see MenuPanel.</summary>
        public event Action BackPressed;

        /// <summary>The autoplay shortcut (Ctrl+K) was pressed. Toggles the board's autoplay, see BoardView.</summary>
        public event Action AutoplayPressed;

        /// <summary>The mute shortcut (M) was pressed. Toggles music mute, see MusicManager.</summary>
        public event Action MutePressed;

        /// <summary>Current pointer position in screen pixels.</summary>
        public Vector2 PointerPosition => pointAction != null ? pointAction.ReadValue<Vector2>() : Vector2.zero;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return; // duplicate: base.Awake has already queued this object for destruction

            pressAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
            pointAction = new InputAction("Point", InputActionType.Value, "<Pointer>/position");
            backAction = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            backAction.AddBinding("<Gamepad>/buttonEast");

            autoplayAction = new InputAction("Autoplay", InputActionType.Button);
            autoplayAction.AddCompositeBinding("ButtonWithOneModifier")
                .With("Modifier", "<Keyboard>/ctrl")
                .With("Button", "<Keyboard>/k");

            muteAction = new InputAction("Mute", InputActionType.Button, "<Keyboard>/m");
        }

        private void OnEnable()
        {
            if (pressAction == null) return;

            pressAction.performed += OnPress;
            pressAction.canceled += OnRelease;
            pointAction.performed += OnPoint;
            backAction.performed += OnBack;
            autoplayAction.performed += OnAutoplay;
            muteAction.performed += OnMute;
            pressAction.Enable();
            pointAction.Enable();
            backAction.Enable();
            autoplayAction.Enable();
            muteAction.Enable();
        }

        private void OnDisable()
        {
            if (pressAction == null) return;

            pressAction.performed -= OnPress;
            pressAction.canceled -= OnRelease;
            pointAction.performed -= OnPoint;
            backAction.performed -= OnBack;
            autoplayAction.performed -= OnAutoplay;
            muteAction.performed -= OnMute;
            pressAction.Disable();
            pointAction.Disable();
            backAction.Disable();
            autoplayAction.Disable();
            muteAction.Disable();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            pressAction?.Dispose();
            pointAction?.Dispose();
            backAction?.Dispose();
            autoplayAction?.Dispose();
            muteAction?.Dispose();
        }

        private void OnPress(InputAction.CallbackContext context)
        {
            PointerPressed?.Invoke(PointerPosition);
        }

        private void OnRelease(InputAction.CallbackContext context)
        {
            PointerReleased?.Invoke(PointerPosition);
        }

        private void OnBack(InputAction.CallbackContext context)
        {
            BackPressed?.Invoke();
        }

        private void OnAutoplay(InputAction.CallbackContext context)
        {
            AutoplayPressed?.Invoke();
        }

        private void OnMute(InputAction.CallbackContext context)
        {
            MutePressed?.Invoke();
        }

        private void OnPoint(InputAction.CallbackContext context)
        {
            PointerMoved?.Invoke(context.ReadValue<Vector2>());
        }
    }
}

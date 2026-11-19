using UnityEngine;
using UnityEngine.InputSystem;

namespace PortesDeTunisie
{
    /// <summary>
    /// Single source of player input (new Input System). Actions are defined in code so the
    /// controls work in any scene without extra assets. Keyboard bindings use physical key
    /// positions, so WASD automatically becomes ZQSD on French AZERTY keyboards.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        InputAction _move, _sprint, _interact, _journal, _cancel;
        InputAction _autoStart, _autoPause, _autoStop;

        /// <summary>Buttons that automated players (autonomous exploration, tests) press through the same pipeline as the keys.</summary>
        [System.Flags] public enum VirtualButton { None = 0, Interact = 1, Journal = 2, Cancel = 4 }
        VirtualButton _pendingVirtual, _activeVirtual;

        /// <summary>Presses a button for exactly one frame (the next one), like a key press.</summary>
        public void PressVirtual(VirtualButton b) => _pendingVirtual |= b;

        public Vector2 Move => _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool Sprint => _sprint != null && _sprint.IsPressed();
        public bool InteractPressed => (_interact != null && _interact.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Interact) != 0;
        public bool JournalPressed => (_journal != null && _journal.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Journal) != 0;
        public bool CancelPressed => (_cancel != null && _cancel.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Cancel) != 0;
        /// <summary>F6 / F7 / F8: start, pause-resume and stop the autonomous exploration.</summary>
        public bool AutoStartPressed => _autoStart != null && _autoStart.WasPressedThisFrame();
        public bool AutoPausePressed => _autoPause != null && _autoPause.WasPressedThisFrame();
        public bool AutoStopPressed => _autoStop != null && _autoStop.WasPressedThisFrame();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone");

            _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/shift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Keyboard>/enter");
            _interact.AddBinding("<Gamepad>/buttonSouth");
            _journal = new InputAction("Journal", InputActionType.Button, "<Keyboard>/j");
            _journal.AddBinding("<Keyboard>/tab");
            _journal.AddBinding("<Gamepad>/select");
            _cancel = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            _cancel.AddBinding("<Gamepad>/buttonEast");

            _autoStart = new InputAction("AutoExploreStart", InputActionType.Button, "<Keyboard>/f6");
            _autoPause = new InputAction("AutoExplorePause", InputActionType.Button, "<Keyboard>/f7");
            _autoStop = new InputAction("AutoExploreStop", InputActionType.Button, "<Keyboard>/f8");

            foreach (var a in All) a.Enable();
        }

        InputAction[] All => new[] { _move, _sprint, _interact, _journal, _cancel, _autoStart, _autoPause, _autoStop };

        // Runs first (execution order -100): a virtual press requested during frame N is seen by every reader in frame N+1 only.
        void Update()
        {
            _activeVirtual = _pendingVirtual;
            _pendingVirtual = VirtualButton.None;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var a in All) { a?.Disable(); a?.Dispose(); }
        }
    }
}

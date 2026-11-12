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

        public Vector2 Move => _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool Sprint => _sprint != null && _sprint.IsPressed();
        public bool InteractPressed => _interact != null && _interact.WasPressedThisFrame();
        public bool JournalPressed => _journal != null && _journal.WasPressedThisFrame();
        public bool CancelPressed => _cancel != null && _cancel.WasPressedThisFrame();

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

            foreach (var a in new[] { _move, _sprint, _interact, _journal, _cancel }) a.Enable();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var a in new[] { _move, _sprint, _interact, _journal, _cancel }) { a?.Disable(); a?.Dispose(); }
        }
    }
}

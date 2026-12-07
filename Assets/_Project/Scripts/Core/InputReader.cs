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

        InputAction _move, _sprint, _interact, _journal, _cancel, _hint, _click, _map, _localMap, _clearMarker, _togglePath;
        InputAction _autoStart, _autoPause, _autoStop;

        /// <summary>Buttons that automated players (autonomous exploration, tests) press through the same pipeline as the keys.</summary>
        [System.Flags] public enum VirtualButton { None = 0, Interact = 1, Journal = 2, Cancel = 4, Hint = 8 }
        VirtualButton _pendingVirtual, _activeVirtual;

        /// <summary>Presses a button for exactly one frame (the next one), like a key press.</summary>
        public void PressVirtual(VirtualButton b) => _pendingVirtual |= b;

        public Vector2 Move => _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool Sprint => _sprint != null && _sprint.IsPressed();
        public bool InteractPressed => (_interact != null && _interact.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Interact) != 0;
        public bool JournalPressed => (_journal != null && _journal.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Journal) != 0;
        public bool CancelPressed => (_cancel != null && _cancel.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Cancel) != 0;
        /// <summary>H (manette : Y / triangle) : demander un indice au chat de la médina.</summary>
        public bool HintPressed => (_hint != null && _hint.WasPressedThisFrame()) || (_activeVirtual & VirtualButton.Hint) != 0;
        /// <summary>Clic gauche (puzzles jouables à la souris en plus du clavier et de la manette).</summary>
        /// <summary>M (manette : Start) : la carte des Portes.</summary>
        public bool MapPressed => _map != null && _map.WasPressedThisFrame();
        /// <summary>N (manette : stick droit) : le plan agrandi du lieu.</summary>
        public bool LocalMapPressed => _localMap != null && _localMap.WasPressedThisFrame();
        /// <summary>X (manette : X / carré) : effacer le marqueur posé sur le plan.</summary>
        public bool ClearMarkerPressed => _clearMarker != null && _clearMarker.WasPressedThisFrame();
        /// <summary>G : afficher / masquer le chemin de pas dorés.</summary>
        public bool TogglePathPressed => _togglePath != null && _togglePath.WasPressedThisFrame();
        public bool ClickPressed => _click != null && _click.WasPressedThisFrame();
        public Vector2 PointerPosition => Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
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
            _sprint.AddBinding("<Gamepad>/rightTrigger"); // plus confortable que cliquer le stick en le poussant
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Keyboard>/enter");
            _interact.AddBinding("<Gamepad>/buttonSouth");
            _journal = new InputAction("Journal", InputActionType.Button, "<Keyboard>/j");
            _journal.AddBinding("<Keyboard>/tab");
            _journal.AddBinding("<Gamepad>/select");
            _cancel = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            _cancel.AddBinding("<Gamepad>/buttonEast");

            _hint = new InputAction("Hint", InputActionType.Button, "<Keyboard>/h");
            _hint.AddBinding("<Gamepad>/buttonNorth");
            _click = new InputAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            // M est lié par son caractère (et non sa position) : sur AZERTY, la touche M n'est pas à la place du M QWERTY
            _map = new InputAction("Map", InputActionType.Button, "<Keyboard>/#(m)");
            _map.AddBinding("<Gamepad>/start");
            _localMap = new InputAction("LocalMap", InputActionType.Button, "<Keyboard>/n");
            _localMap.AddBinding("<Gamepad>/rightStickPress");
            _clearMarker = new InputAction("ClearMarker", InputActionType.Button, "<Keyboard>/x");
            _clearMarker.AddBinding("<Gamepad>/buttonWest");
            _togglePath = new InputAction("TogglePath", InputActionType.Button, "<Keyboard>/g");

            _autoStart = new InputAction("AutoExploreStart", InputActionType.Button, "<Keyboard>/f6");
            _autoPause = new InputAction("AutoExplorePause", InputActionType.Button, "<Keyboard>/f7");
            _autoStop = new InputAction("AutoExploreStop", InputActionType.Button, "<Keyboard>/f8");

            foreach (var a in All) a.Enable();
        }

        InputAction[] All => new[] { _move, _sprint, _interact, _journal, _cancel, _hint, _click, _map, _localMap, _clearMarker, _togglePath, _autoStart, _autoPause, _autoStop };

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

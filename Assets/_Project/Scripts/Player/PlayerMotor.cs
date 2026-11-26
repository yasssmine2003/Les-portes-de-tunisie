using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Third-person movement for fixed cinematic cameras.
    /// Input is interpreted relative to the camera that films the player. When the camera cuts
    /// while the player keeps pushing the same direction, the previous reference is held until
    /// the input is released or clearly changed, so a cut never sends the player backwards.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Speeds (m/s)")]
        [Tooltip("Calm exploration pace.")] public float walkSpeed = 1.9f;
        [Tooltip("Hold Shift: hurried pace.")] public float hurrySpeed = 3.4f;
        [Header("Feel")]
        public float acceleration = 8f;
        public float deceleration = 11f;
        [Tooltip("Degrees per second.")] public float turnSpeed = 600f;
        public float gravity = -20f;
        [Tooltip("Input direction change (degrees) that releases the held camera reference.")]
        public float releaseAngle = 40f;

        CharacterController _cc;
        Vector3 _planarVelocity;
        float _verticalVelocity;
        Quaternion _basis = Quaternion.identity;
        bool _holdBasis;
        Vector2 _heldInput, _lastInput;

        // external control (autonomous exploration): a world-space velocity replaces the stick, everything else is shared
        bool _external, _externalIgnoresLock;
        Vector3 _externalVelocity;
        Coroutine _turn;

        public float CurrentSpeed => _planarVelocity.magnitude;
        public Vector3 PlanarVelocity => _planarVelocity;
        public float NormalizedSpeed => hurrySpeed > 0 ? _planarVelocity.magnitude / hurrySpeed : 0f;
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public bool IsTurning => _turn != null;
        /// <summary>Collision flags of the last CharacterController move (Sides = touching a wall or a prop).</summary>
        public CollisionFlags LastCollisionFlags { get; private set; }
        public bool ExternalControl => _external;

        /// <summary>Hands movement to an automated controller (keyboard / stick ignored) or gives it back to the player.</summary>
        public void SetExternalControl(bool on) => SetExternalControl(on, false);

        /// <summary>Same, but the external velocity is also applied while gameplay is locked (scripted cinematics:
        /// the traveller walks to a door and through it while the player's own input is ignored).</summary>
        public void SetExternalControl(bool on, bool ignoreLock)
        {
            _external = on;
            _externalIgnoresLock = on && ignoreLock;
            _externalVelocity = Vector3.zero;
            _holdBasis = false;
        }

        /// <summary>Wanted planar velocity in world space while under external control (clamped to the hurry speed).
        /// Acceleration, deceleration, rotation, gravity and collisions are the same as for the player.</summary>
        public void SetExternalVelocity(Vector3 worldVelocity)
        {
            worldVelocity.y = 0f;
            _externalVelocity = Vector3.ClampMagnitude(worldVelocity, hurrySpeed);
        }

        void Awake() => _cc = GetComponent<CharacterController>();
        void OnEnable() => CameraDirector.CameraChanged += OnCameraChanged;
        void OnDisable() => CameraDirector.CameraChanged -= OnCameraChanged;

        void OnCameraChanged()
        {
            if (_lastInput.sqrMagnitude > 0.04f) { _holdBasis = true; _heldInput = _lastInput; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var input = InputReader.Instance;
            Vector2 move = (GameState.GameplayLocked || input == null) ? Vector2.zero : input.Move;
            bool hurry = !GameState.GameplayLocked && input != null && input.Sprint;

            if (_holdBasis && (move.sqrMagnitude < 0.04f || Vector2.Angle(move, _heldInput) > releaseAngle)) _holdBasis = false;
            if (!_holdBasis) _basis = CameraYaw();

            Vector3 wish = _basis * new Vector3(move.x, 0f, move.y);
            Vector3 targetVelocity = wish * (hurry ? hurrySpeed : walkSpeed);
            if (_external) targetVelocity = GameState.GameplayLocked && !_externalIgnoresLock ? Vector3.zero : _externalVelocity;
            float rate = targetVelocity.sqrMagnitude > _planarVelocity.sqrMagnitude ? acceleration : deceleration;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetVelocity, rate * dt);

            if (_planarVelocity.sqrMagnitude > 0.0025f)
            {
                var face = Quaternion.LookRotation(new Vector3(_planarVelocity.x, 0, _planarVelocity.z));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, face, turnSpeed * dt);
            }

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * dt;
            var flags = _cc.Move((_planarVelocity + Vector3.up * _verticalVelocity) * dt);
            LastCollisionFlags = flags;
            // lose speed when pushing into a wall so acceleration restarts naturally
            if ((flags & CollisionFlags.Sides) != 0) _planarVelocity *= 0.92f;
            _lastInput = move;
        }

        static Quaternion CameraYaw()
        {
            var cam = Camera.main;
            if (cam == null) return Quaternion.identity;
            Vector3 f = cam.transform.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) { f = cam.transform.up; f.y = 0f; }
            return f.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(f.normalized);
        }

        /// <summary>Smoothly turn the character towards a point (used when inspecting something).</summary>
        public void FaceTowards(Vector3 worldPoint) => FaceTowards(worldPoint, 360f);

        /// <summary>Same, with a custom turn rate (degrees per second); a new request replaces the previous one.</summary>
        public void FaceTowards(Vector3 worldPoint, float degreesPerSecond)
        {
            Vector3 d = worldPoint - transform.position; d.y = 0;
            if (d.sqrMagnitude <= 1e-4f) return;
            if (_turn != null) StopCoroutine(_turn);
            _turn = StartCoroutine(TurnRoutine(Quaternion.LookRotation(d), degreesPerSecond));
        }

        System.Collections.IEnumerator TurnRoutine(Quaternion target, float rate)
        {
            _planarVelocity = Vector3.zero;
            while (Quaternion.Angle(transform.rotation, target) > 1f)
            {
                // ease out over the last 30 degrees so the character settles instead of snapping
                float a = Quaternion.Angle(transform.rotation, target);
                float r = rate * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(a / 30f));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, r * Time.deltaTime);
                yield return null;
            }
            _turn = null;
        }
    }
}

using Unity.Cinemachine;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Third-person movement for fixed cinematic cameras — deliberately simple.
    ///
    /// 1. Direction: the stick is read relative to the camera that films the player. The camera reference is captured
    ///    when the player picks a direction and kept while he keeps pushing roughly the same way (within
    ///    <see cref="keepDirectionAngle"/>). So a camera cut — or a camera panning to follow — never changes where the
    ///    character is going while a key is held; releasing or clearly changing direction re-reads the current camera.
    /// 2. Speed: the planar velocity moves towards (direction × walk or run speed) with a constant acceleration /
    ///    deceleration. While the body still faces away from the wanted direction, it walks slower where it faces, so
    ///    a reversal is a short natural arc instead of a spin on the spot or a backwards slide.
    /// 3. Facing: the body turns towards the wanted direction with a smoothed yaw and a capped turn rate.
    /// 4. Ground: CharacterController (steps, slopes, sliding along walls) + gravity + snap down onto stairs.
    ///
    /// No root motion: the animation (<see cref="HumanoidLocomotion"/>) follows the measured ground speed.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Speeds (m/s)")]
        [Tooltip("Calm exploration pace.")] public float walkSpeed = 1.35f;
        [Tooltip("Hold Shift: hurried pace.")] public float hurrySpeed = 2.9f;
        [Header("Feel")]
        [Tooltip("m/s² when speeding up (walk reached in ≈0.2 s, run in ≈0.4 s).")] public float acceleration = 7f;
        [Tooltip("m/s² when slowing down or stopping (a walk stops in ≈0.15 s).")] public float deceleration = 9f;
        [Tooltip("Time for the body to settle on a new heading (s).")] public float turnSmoothTime = 0.1f;
        [Tooltip("Maximum yaw rate (degrees per second).")] public float turnSpeed = 540f;
        public float gravity = -20f;
        [Tooltip("Snaps the capsule down onto steps and slopes up to this distance (m) while walking.")] public float groundSnapDistance = 0.42f;

        [Header("Camera reference")]
        [Tooltip("While the stick stays within this angle (degrees) of the direction first pushed, the camera reference " +
                 "is kept, even across a camera cut. A bigger change re-reads the current camera.")]
        public float keepDirectionAngle = 35f;

        CharacterController _cc;
        Vector3 _planarVelocity, _measuredVelocity;
        float _verticalVelocity, _yawVelocity, _yawRate;
        Quaternion _basis = Quaternion.identity;
        Vector2 _latchInput;
        float _lastGroundedTime = -10f;
        float _commandedSpeed;

        // external control (autonomous exploration, cinematics): a world-space velocity replaces the stick
        bool _external, _externalIgnoresLock;
        Vector3 _externalVelocity;
        Coroutine _turn;

        /// <summary>Planar speed actually travelled over the ground (m/s): what the feet must match.</summary>
        public float CurrentSpeed => _measuredVelocity.magnitude;
        /// <summary>Planar velocity actually travelled over the ground.</summary>
        public Vector3 PlanarVelocity => _measuredVelocity;
        /// <summary>Speed the player is asking for (0 when no input).</summary>
        public float CommandedSpeed => _commandedSpeed;
        public float NormalizedSpeed => hurrySpeed > 0 ? CurrentSpeed / hurrySpeed : 0f;
        /// <summary>Yaw rate of the body (degrees per second, signed).</summary>
        public float YawRate => _yawRate;
        /// <summary>Grounded, with a short grace period so a single airborne frame on a step edge does not count.</summary>
        public bool IsGrounded => _cc != null && (_cc.isGrounded || Time.time - _lastGroundedTime < 0.12f);
        public bool IsTurning => _turn != null;
        /// <summary>Direction the player is asking for (world, planar, unit; zero at rest).</summary>
        public Vector3 WishDirection { get; private set; }
        /// <summary>Collision flags of the last CharacterController move (Sides = touching a wall or a prop).</summary>
        public CollisionFlags LastCollisionFlags { get; private set; }
        public bool ExternalControl => _external;
        public bool IsExternal => _external;
        /// <summary>True while the controls still use an earlier camera than the one on screen (after a cut, key held).</summary>
        public bool IsHoldingBasis => BasisOffsetFromCamera > 5f;
        /// <summary>Number of times the camera reference was (re)captured.</summary>
        public int RelatchCount { get; private set; }
        public float BasisYaw => _basis.eulerAngles.y;
        public float CameraYawDegrees => CameraYaw().eulerAngles.y;
        /// <summary>Angle (degrees) between the reference used for the controls and the camera on screen.</summary>
        public float BasisOffsetFromCamera => Quaternion.Angle(_basis, CameraYaw());

        /// <summary>Hands movement to an automated controller (keyboard / stick ignored) or gives it back to the player.</summary>
        public void SetExternalControl(bool on) => SetExternalControl(on, false);

        /// <summary>Same, but the external velocity is also applied while gameplay is locked (scripted cinematics).</summary>
        public void SetExternalControl(bool on, bool ignoreLock)
        {
            _external = on;
            _externalIgnoresLock = on && ignoreLock;
            _externalVelocity = Vector3.zero;
            _latchInput = Vector2.zero;
        }

        /// <summary>Wanted planar velocity in world space while under external control (clamped to the hurry speed).</summary>
        public void SetExternalVelocity(Vector3 worldVelocity)
        {
            worldVelocity.y = 0f;
            _externalVelocity = Vector3.ClampMagnitude(worldVelocity, hurrySpeed);
        }

        /// <summary>Stops the character dead (teleports, cinematics).</summary>
        public void ResetMotion()
        {
            _planarVelocity = _measuredVelocity = Vector3.zero;
            _verticalVelocity = _yawVelocity = _yawRate = _commandedSpeed = 0f;
            _latchInput = Vector2.zero;
        }

        void Awake() => _cc = GetComponent<CharacterController>();

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var input = InputReader.Instance;
            bool locked = GameState.GameplayLocked;
            Vector2 move = (locked || input == null) ? Vector2.zero : input.Move;
            bool hurry = !locked && input != null && input.Sprint;

            // ---- wanted direction and speed
            Vector3 wish; float wishSpeed;
            if (_external)
            {
                Vector3 v = locked && !_externalIgnoresLock ? Vector3.zero : _externalVelocity;
                wishSpeed = v.magnitude;
                wish = wishSpeed > 1e-3f ? v / wishSpeed : Vector3.zero;
            }
            else
            {
                UpdateBasis(move);
                float mag = Mathf.Clamp01(move.magnitude);
                Vector3 w = _basis * new Vector3(move.x, 0f, move.y);
                wish = mag > 1e-3f ? w.normalized : Vector3.zero;
                // dead zone, then a light push walks a little slower (never so slow that the steps look like slow motion)
                wishSpeed = mag < 0.2f ? 0f : (hurry ? hurrySpeed : walkSpeed) * Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(0.2f, 0.8f, mag));
            }
            if (wishSpeed < 0.01f) { wishSpeed = 0f; wish = Vector3.zero; }
            WishDirection = wish;
            _commandedSpeed = wishSpeed;

            // ---- facing
            float yawBefore = transform.eulerAngles.y;
            float align = 1f;
            if (wishSpeed > 0f)
            {
                if (_turn != null) { StopCoroutine(_turn); _turn = null; }
                float target = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                float yaw = Mathf.SmoothDampAngle(yawBefore, target, ref _yawVelocity, turnSmoothTime, turnSpeed, dt);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                // 1 = facing the wanted direction, 0 = facing the opposite way
                align = Mathf.Clamp01(0.5f + 0.5f * Vector3.Dot(transform.forward, wish));
            }
            else _yawVelocity = 0f;

            // ---- velocity
            // while the body still faces away, it walks where it faces (a short natural arc) instead of spinning on the spot
            // or sliding backwards; once aligned it goes exactly where the player asks
            Vector3 dir = wishSpeed > 0f ? Vector3.Slerp(transform.forward, wish, align).normalized : Vector3.zero;
            Vector3 targetVelocity = dir * (wishSpeed * Mathf.Lerp(0.4f, 1f, align));
            float rate = targetVelocity.sqrMagnitude > _planarVelocity.sqrMagnitude + 1e-4f ? acceleration : deceleration;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetVelocity, rate * dt);

            // ---- gravity, move, ground snap
            bool wasGrounded = _cc.isGrounded;
            if (wasGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * dt;
            Vector3 before = transform.position;
            LastCollisionFlags = _cc.Move((_planarVelocity + Vector3.up * _verticalVelocity) * dt);
            if (wasGrounded && !_cc.isGrounded && _verticalVelocity <= 0f) SnapToGround();
            if (_cc.isGrounded) _lastGroundedTime = Time.time;

            // ---- what actually happened (walls included): the feet follow this
            Vector3 delta = transform.position - before; delta.y = 0f;
            Vector3 measured = delta.sqrMagnitude > 0.25f ? _planarVelocity : delta / dt;   // a teleport is not a step
            _measuredVelocity = Vector3.Lerp(_measuredVelocity, Vector3.ClampMagnitude(measured, hurrySpeed * 1.2f), 1f - Mathf.Exp(-20f * dt));
            // a wall absorbs the push: the stored velocity does not keep pressing into it
            if ((LastCollisionFlags & CollisionFlags.Sides) != 0 && measured.magnitude < 0.8f * _planarVelocity.magnitude)
                _planarVelocity = Vector3.MoveTowards(_planarVelocity, measured, deceleration * dt);

            if (_turn == null) _yawRate = Mathf.DeltaAngle(yawBefore, transform.eulerAngles.y) / dt;
        }

        void SnapToGround()
        {
            float half = _cc.height * 0.5f - _cc.radius;
            Vector3 origin = transform.TransformPoint(_cc.center);
            float r = _cc.radius * 0.95f;
            if (!Physics.SphereCast(origin, r, Vector3.down, out var hit, half + _cc.skinWidth + groundSnapDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (hit.normal.y < Mathf.Cos(_cc.slopeLimit * Mathf.Deg2Rad)) return;
            float drop = hit.distance - half - _cc.skinWidth;
            if (drop > 0.005f) _cc.Move(Vector3.down * drop);
        }

        // -------------------------------------------------------------------------------- camera reference
        /// <summary>One rule: the camera is read when the player starts pushing or clearly changes direction, and kept
        /// while the stick stays roughly where it was.</summary>
        void UpdateBasis(Vector2 move)
        {
            bool active = move.sqrMagnitude > 0.04f;
            if (!active) { _latchInput = Vector2.zero; return; }
            if (_latchInput == Vector2.zero || Vector2.Angle(move, _latchInput) > keepDirectionAngle)
            {
                _basis = CameraYaw();
                _latchInput = move;
                RelatchCount++;
            }
        }

        CinemachineBrain _brain;

        /// <summary>Yaw of the camera the player is looking at: the brain's live camera (its final orientation, so a
        /// blend in progress does not matter), else the Main Camera.</summary>
        Quaternion CameraYaw()
        {
            var main = Camera.main;
            if (_brain == null || _brain.gameObject != (main ? main.gameObject : null)) _brain = main ? main.GetComponent<CinemachineBrain>() : null;
            var live = _brain != null ? _brain.ActiveVirtualCamera : null;
            Quaternion q;
            if (live != null && live.IsValid) q = live.State.GetFinalOrientation();
            else if (main != null) q = main.transform.rotation;
            else return Quaternion.identity;
            Vector3 f = q * Vector3.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) { f = q * Vector3.up; f.y = 0f; }
            return f.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(f.normalized);
        }

        // -------------------------------------------------------------------------------- scripted turns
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
                float before = transform.eulerAngles.y;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, r * Time.deltaTime);
                _yawRate = Mathf.DeltaAngle(before, transform.eulerAngles.y) / Mathf.Max(Time.deltaTime, 1e-4f);
                yield return null;
            }
            _yawRate = 0f;
            _turn = null;
        }
    }
}

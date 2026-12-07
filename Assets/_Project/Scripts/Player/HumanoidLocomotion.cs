using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Anime le personnage réaliste (squelette Humanoid) à partir du PlayerMotor — volontairement simple.
    ///
    /// - Pas de root motion : le déplacement est celui du contrôleur, l'animation s'y accorde.
    /// - Deux états : « Attente » et « Locomotion » (arbre 1D marche → course), enchaînés par fondu (bool Moving).
    /// - Accord pas / vitesse : le paramètre Speed place le mélange marche / course, MotionScale règle la cadence pour que
    ///   la foulée corresponde à la vitesse réelle au sol (pas de patinage).
    /// - Pieds : simple ajustement en hauteur sur le sol réel (marches, pentes) ; aucun verrouillage, aucun pas procédural.
    /// - Les poses de cinématique (pousser une porte, tendre la main) restent pilotées par
    ///   <see cref="PlayerProceduralAnimator"/> (pushPose, reachPose) et sont appliquées en IK.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class HumanoidLocomotion : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerProceduralAnimator poses;
        [Tooltip("Vitesse naturelle du clip de marche pour ce personnage (m/s).")] public float walkNativeSpeed = 1.2f;
        [Tooltip("Vitesse naturelle du clip de course pour ce personnage (m/s).")] public float runNativeSpeed = 2.8f;
        [Tooltip("Vitesse imposée (m/s) pour un PNJ sans PlayerMotor. Négatif = inutilisé.")] public float externalSpeed = -1f;
        [Header("Pieds au sol (marches, pentes)")]
        public bool footIK = true;
        public LayerMask groundMask = Physics.DefaultRaycastLayers;
        [Tooltip("Hauteur de la cheville au-dessus de la semelle (m).")] public float ankleHeight = 0.085f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int ScaleId = Animator.StringToHash("MotionScale");
        static readonly int MovingId = Animator.StringToHash("Moving");
        static readonly AvatarIKGoal[] Goals = { AvatarIKGoal.LeftFoot, AvatarIKGoal.RightFoot };
        Animator _a;
        bool _moving;
        float _ikWeight, _bodyOffset;
        readonly float[] _footOffset = new float[2];

        /// <summary>Vitesse au sol actuelle (m/s) et cadence appliquée (contrôles et tests).</summary>
        public float GroundSpeed { get; private set; }
        public float Cadence { get; private set; } = 1f;

        void Awake()
        {
            _a = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (poses == null) poses = GetComponentInParent<PlayerProceduralAnimator>();
            _a.applyRootMotion = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float v = motor != null ? motor.CurrentSpeed : Mathf.Max(0f, externalSpeed);
            float commanded = motor != null ? motor.CommandedSpeed : v;
            float walk = motor != null ? motor.walkSpeed : walkNativeSpeed;
            float run = motor != null ? motor.hurrySpeed : runNativeSpeed;
            GroundSpeed = v;

            // marche dès que le joueur pousse ; attente quand il a lâché et que le corps est presque arrêté
            if (!_moving && (commanded > 0.05f || v > 0.2f)) _moving = true;
            else if (_moving && commanded < 0.01f && v < 0.3f) _moving = false;

            // mélange : 0 = marche pure à la vitesse de marche du joueur, 1 = course pure à la vitesse de course
            float t = Mathf.InverseLerp(walk, run, v);
            float native = Mathf.Lerp(walkNativeSpeed, runNativeSpeed, t);
            // cadence = vitesse réelle / vitesse naturelle du mélange (les pieds ne patinent pas) ;
            // bornée pour ne jamais jouer franchement au ralenti ni en accéléré
            float scale = _moving ? Mathf.Clamp(v / native, 0.5f, 1.35f) : 1f;
            Cadence = scale;
            _a.SetBool(MovingId, _moving);
            _a.SetFloat(SpeedId, native, 0.1f, dt);
            _a.SetFloat(ScaleId, scale);
        }

        void OnAnimatorIK(int layer)
        {
            if (_a == null || !_a.isHuman) return;
            ApplyPoses();
            if (footIK) GroundFeet();
        }

        void ApplyPoses()
        {
            float push = poses != null ? Mathf.SmoothStep(0, 1, poses.pushPose) : 0f;
            float reach = poses != null ? Mathf.SmoothStep(0, 1, Mathf.Max(poses.reachPose, poses.pushPose)) : 0f;
            Transform root = transform;
            Vector3 fwd = root.forward, right = root.right;
            Transform chest = _a.GetBoneTransform(HumanBodyBones.UpperChest) ?? _a.GetBoneTransform(HumanBodyBones.Chest);
            Vector3 shoulderH = chest != null ? chest.position : root.position + Vector3.up * 1.35f;
            if (push > 0.001f)
            {
                // deux mains à plat sur le vantail, à hauteur d'épaule
                _a.SetIKPositionWeight(AvatarIKGoal.LeftHand, push);
                _a.SetIKPosition(AvatarIKGoal.LeftHand, shoulderH + fwd * 0.5f - right * 0.2f);
                _a.SetIKRotationWeight(AvatarIKGoal.LeftHand, push * 0.8f);
                _a.SetIKRotation(AvatarIKGoal.LeftHand, Quaternion.LookRotation(Vector3.up, -fwd));
            }
            else _a.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            if (reach > 0.001f)
            {
                _a.SetIKPositionWeight(AvatarIKGoal.RightHand, reach);
                _a.SetIKPosition(AvatarIKGoal.RightHand, shoulderH + fwd * 0.52f + right * (push > 0.001f ? 0.2f : 0.08f) - Vector3.up * 0.05f);
                _a.SetIKRotationWeight(AvatarIKGoal.RightHand, reach * 0.6f);
                _a.SetIKRotation(AvatarIKGoal.RightHand, Quaternion.LookRotation(fwd, Vector3.up));
            }
            else _a.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            // main à la bouche (goûter) ou derrière l'oreille (y glisser une fleur) : prioritaires sur « tendre la main »
            float mouth = poses != null ? Mathf.SmoothStep(0, 1, poses.mouthPose) : 0f;
            float ear = poses != null ? Mathf.SmoothStep(0, 1, poses.earPose) : 0f;
            Transform head = _a.GetBoneTransform(HumanBodyBones.Head);
            if (head != null && (mouth > 0.001f || ear > 0.001f))
            {
                Vector3 mouthPos = head.position + fwd * 0.13f - Vector3.up * 0.06f + right * 0.01f;
                Vector3 earPos = head.position + right * 0.11f + Vector3.up * 0.03f - fwd * 0.01f;
                Vector3 from = reach > 0.001f ? shoulderH + fwd * 0.52f + right * 0.08f - Vector3.up * 0.05f : _a.GetIKPosition(AvatarIKGoal.RightHand);
                float w = Mathf.Max(mouth, ear);
                Vector3 target = ear > mouth ? earPos : mouthPos;
                _a.SetIKPositionWeight(AvatarIKGoal.RightHand, Mathf.Max(reach, w));
                _a.SetIKPosition(AvatarIKGoal.RightHand, Vector3.Lerp(from, target, reach > 0.001f ? w : 1f));
                _a.SetIKRotationWeight(AvatarIKGoal.RightHand, w * 0.5f);
                _a.SetIKRotation(AvatarIKGoal.RightHand, ear > mouth ? Quaternion.LookRotation(Vector3.up, -right) : Quaternion.LookRotation(-right + Vector3.up * 0.5f, fwd));
                _a.SetLookAtWeight(0.3f * mouth, 0.1f, 0.5f);
                _a.SetLookAtPosition(head.position + fwd * 1.5f - Vector3.up * 0.4f);
            }
            // main guidée vers un point précis (prendre ce qu'on lui tend, porter à la bouche) : prioritaire sur le reste
            float hw = poses != null ? Mathf.SmoothStep(0, 1, poses.handTargetWeight) : 0f;
            if (hw > 0.001f)
            {
                Vector3 from = _a.GetIKPositionWeight(AvatarIKGoal.RightHand) > 0.001f ? _a.GetIKPosition(AvatarIKGoal.RightHand) : _a.GetBoneTransform(HumanBodyBones.RightHand).position;
                _a.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
                _a.SetIKPosition(AvatarIKGoal.RightHand, Vector3.Lerp(from, poses.handTarget, hw));
                // paume vers la gauche et un peu vers le haut, doigts vers l'avant : la main qui pince un beignet, qui reçoit une pièce
                Vector3 dir = poses.handTarget - shoulderH; dir.y *= 0.5f;
                if (dir.sqrMagnitude < 0.0001f) dir = fwd;
                _a.SetIKRotationWeight(AvatarIKGoal.RightHand, hw * 0.7f);
                _a.SetIKRotation(AvatarIKGoal.RightHand, Quaternion.LookRotation(dir.normalized, Vector3.up + right * 0.6f));
                // il regarde ce qu'il prend ; quand la main approche du visage (manger), la tête reste droite
                Transform hd = _a.GetBoneTransform(HumanBodyBones.Head);
                float pres = hd != null ? Mathf.Clamp01((Vector3.Distance(hd.position, poses.handTarget) - 0.2f) / 0.25f) : 1f;
                _a.SetLookAtWeight(0.7f * hw * pres, 0.15f, 0.6f);
                _a.SetLookAtPosition(poses.handTarget);
                return;
            }
            if (push > 0.001f || reach > 0.001f)
            {
                _a.SetLookAtWeight(Mathf.Max(push, reach) * 0.6f, 0.2f, 0.7f);
                _a.SetLookAtPosition(shoulderH + fwd * 2f - Vector3.up * 0.3f);
            }
            else _a.SetLookAtWeight(0f);
        }

        // ---- doigts de la main droite (tenir un beignet, une fleur, des pièces) : muscles Humanoid, indépendants du squelette
        HumanPoseHandler _hph;
        HumanPose _hp;
        int[] _doigts;
        float _grip;

        void LateUpdate()
        {
            float cible = poses != null ? poses.gripPose : 0f;
            _grip = Mathf.MoveTowards(_grip, cible, Time.deltaTime * 4f);
            if (_grip < 0.001f || _a == null || !_a.isHuman || _a.avatar == null) return;
            if (_hph == null)
            {
                _hph = new HumanPoseHandler(_a.avatar, transform);
                var l = new System.Collections.Generic.List<int>();
                for (int i = 0; i < HumanTrait.MuscleCount; i++)
                {
                    string n = HumanTrait.MuscleName[i];
                    if (n.StartsWith("Right") && n.Contains("Stretched") && (n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little") || n.Contains("Thumb"))) l.Add(i);
                }
                _doigts = l.ToArray();
            }
            _hph.GetHumanPose(ref _hp);
            foreach (int i in _doigts)
            {
                string n = HumanTrait.MuscleName[i];
                // pince souple : pouce et index se rejoignent, les autres doigts se replient davantage
                float c = n.Contains("Thumb") ? -0.35f : n.Contains("Index") ? -0.45f : -0.8f;
                _hp.muscles[i] = Mathf.Lerp(_hp.muscles[i], c, _grip);
            }
            _hph.SetHumanPose(ref _hp);
        }

        void OnDestroy() => _hph?.Dispose();

        /// <summary>Chaque pied d'appui est posé à la hauteur du sol réel sous lui (marche, pente) ; le bassin descend
        /// si un pied doit aller plus bas. Sur un sol plat, rien ne change : l'animation est jouée telle quelle.</summary>
        void GroundFeet()
        {
            float dt = Time.deltaTime;
            bool grounded = motor == null || motor.IsGrounded;
            _ikWeight = Mathf.MoveTowards(_ikWeight, grounded ? 1f : 0f, dt * 4f);
            float baseY = transform.position.y;
            float lowest = 0f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 foot = _a.GetIKPosition(Goals[i]);
                Quaternion rot = _a.GetIKRotation(Goals[i]);
                float lift = foot.y - baseY - ankleHeight;          // hauteur du pied dans l'animation
                float contact = Mathf.Clamp01(1f - lift / 0.15f);    // 1 = posé, 0 = levé
                float dy = 0f; Vector3 n = Vector3.up;
                if (Physics.Raycast(new Vector3(foot.x, baseY + 0.45f, foot.z), Vector3.down, out var hit, 0.9f, groundMask, QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(transform.root))
                { dy = hit.point.y - baseY; n = hit.normal; }
                // lissé : un bord de marche ne fait pas sauter le pied d'une image à l'autre
                _footOffset[i] = Mathf.Lerp(_footOffset[i], dy, 1f - Mathf.Exp(-15f * dt));
                lowest = Mathf.Min(lowest, _footOffset[i]);
                float w = contact * _ikWeight;
                _a.SetIKPositionWeight(Goals[i], w);
                _a.SetIKRotationWeight(Goals[i], w * 0.5f);
                _a.SetIKPosition(Goals[i], foot + Vector3.up * _footOffset[i]);
                _a.SetIKRotation(Goals[i], Quaternion.FromToRotation(Vector3.up, n) * rot);
            }
            _bodyOffset = Mathf.Lerp(_bodyOffset, lowest * _ikWeight, 1f - Mathf.Exp(-10f * dt));
            _a.bodyPosition += Vector3.up * _bodyOffset;
        }
    }
}

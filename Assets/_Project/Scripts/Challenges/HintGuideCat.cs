using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Qattous, le chat de la médina : discret, il suit le joueur de loin et s'assoit quand il s'arrête.
    /// [H] en exploration : il trotte devant vous jusqu'au prochain défi (ou jusqu'au Bey), en vous attendant si vous traînez.
    /// [H] pendant un défi : il va se poster près de l'indice (étal, vitrine…), et le narrateur décrit ce qu'il montre.
    /// Déplacement planifié sur le NavMesh d'exécution (MedinaNavigationManager) quand il existe, sinon en ligne droite ;
    /// animation procédurale (trot, queue, assis), sans rig.
    /// </summary>
    public class HintGuideCat : MonoBehaviour
    {
        public static HintGuideCat Instance { get; private set; }

        public Transform player;
        [Header("Pièces animées")]
        public Transform body, head, tail, legFL, legFR, legBL, legBR;
        [Header("Comportement")]
        public float followDistance = 3.2f;
        public float walkSpeed = 1.5f, trotSpeed = 3.1f;
        [Tooltip("En guidage, le chat attend si le joueur est plus loin que cette distance.")]
        public float waitForPlayer = 6f;
        public AudioClip meow;
        [Tooltip("Le Bey (destination quand aucun défi n'est encore confié).")]
        public Transform beySpot;

        enum Mode { Follow, Lead, Show, Sit }
        Mode _mode = Mode.Follow;
        readonly List<Vector3> _path = new();
        Vector3 _goal, _lookAt;
        bool _hasLook;
        float _speed, _phase, _sitBlend, _repath, _idleTimer;
        Vector3 _bodyRest, _headRest; Quaternion _tailRest;
        AudioSource _audio;

        void Awake()
        {
            Instance = this;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.minDistance = 1.5f; _audio.maxDistance = 18f; _audio.playOnAwake = false;
            if (body) _bodyRest = body.localPosition;
            if (head) _headRest = head.localPosition;
            if (tail) _tailRest = tail.localRotation;
            if (meow == null) meow = SynthMeow();
        }

        /// <summary>Miaulement de substitution (remplaçable par un enregistrement libre de droits) :
        /// voix harmonique dont la hauteur monte puis descend (« mi-a-ou »), avec un léger vibrato.</summary>
        static AudioClip SynthMeow()
        {
            const int rate = 44100; float len = 0.62f; int n = (int)(rate * len);
            var data = new float[n]; float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f0 = Mathf.Lerp(520f, 760f, Mathf.Sin(Mathf.Min(t / 0.45f, 1f) * Mathf.PI * 0.5f)) * (t > 0.45f ? Mathf.Lerp(1f, 0.62f, (t - 0.45f) / 0.55f) : 1f);
                f0 *= 1f + 0.015f * Mathf.Sin(t * 60f);
                phase += 2 * Mathf.PI * f0 / rate;
                // « formants » : le timbre s'ouvre (a) puis se ferme (ou)
                float open = Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI);
                float s = Mathf.Sin(phase) + 0.6f * open * Mathf.Sin(2 * phase) + 0.45f * open * Mathf.Sin(3 * phase) + 0.15f * Mathf.Sin(4 * phase);
                float env = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((1 - t) / 0.25f);
                data[i] = s * env * 0.18f;
            }
            var clip = AudioClip.Create("SFX_Cat_Meow_Synth", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Start()
        {
            if (player == null) { var m = FindAnyObjectByType<PlayerMotor>(); if (m != null) player = m.transform; }
            var nav = AI.MedinaNavigationManager.Instance;
            if (nav != null) nav.EnsureBuilt();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Meow(float pitch = 1f)
        {
            if (meow == null || _audio == null) return;
            _audio.pitch = pitch * Random.Range(0.95f, 1.08f);
            var s = SaveSystem.Data.settings;
            _audio.PlayOneShot(meow, s != null ? s.sfxVolume : 1f); // volume général : AudioListener.volume
        }

        /// <summary>Va se poster près d'un indice (null : se rapproche du joueur et le regarde).</summary>
        public void ShowHint(Transform target)
        {
            Meow(1.1f);
            if (target == null) { _mode = Mode.Follow; return; }
            // pendant un défi où l'on marche (messager), le chat guide au lieu de foncer seul
            if (!GameState.GameplayLocked) { Lead(target.position, target.position + target.forward); return; }
            _mode = Mode.Show;
            SetGoal(target.position);
            _lookAt = target.position + target.forward; _hasLook = true;
        }

        /// <summary>Trotte devant le joueur jusqu'à une destination.</summary>
        public void Lead(Vector3 destination, Vector3? lookAt = null)
        {
            Meow();
            _mode = Mode.Lead;
            SetGoal(destination);
            _hasLook = lookAt.HasValue; _lookAt = lookAt ?? destination;
        }

        public void ReturnToPlayer() { _mode = Mode.Follow; _hasLook = false; }

        void SetGoal(Vector3 goal)
        {
            _goal = goal;
            _path.Clear();
            var nav = AI.MedinaNavigationManager.Instance;
            if (nav != null && nav.IsReady &&
                NavMesh.SamplePosition(transform.position, out var a, 1.5f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(goal, out var b, 2.5f, NavMesh.AllAreas))
            {
                var p = new NavMeshPath();
                if (NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, p) && p.status != NavMeshPathStatus.PathInvalid)
                    _path.AddRange(p.corners.Skip(1));
            }
            _path.Add(goal); // dernier saut : le chat peut monter sur un étal hors NavMesh
        }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            var input = InputReader.Instance;
            // [H] en exploration (pendant un défi, c'est le runner qui gère la touche)
            if (input != null && input.HintPressed && !GameState.GameplayLocked && (ChallengeManager.Instance == null || ChallengeManager.Instance.Active == null)) GuideToNextGoal();

            Vector3 pos = transform.position;
            float toPlayer = Flat(player.position - pos).magnitude;
            float wantSpeed = 0f;
            Vector3 target = pos;

            switch (_mode)
            {
                case Mode.Follow:
                    _repath -= dt;
                    if (toPlayer > followDistance + 1.2f)
                    {
                        if (_repath <= 0f || _path.Count == 0) { SetGoal(player.position - Flat(player.position - pos).normalized * followDistance); _repath = 0.8f; }
                        wantSpeed = toPlayer > 9f ? trotSpeed * 1.3f : toPlayer > 5f ? trotSpeed : walkSpeed;
                    }
                    else _path.Clear();
                    if (toPlayer > 25f) Teleport(player.position - player.forward * 4f); // perdu de vue : il réapparaît derrière
                    break;
                case Mode.Lead:
                    wantSpeed = toPlayer > waitForPlayer ? 0f : trotSpeed * 0.75f;
                    if (_path.Count == 0) { _mode = Mode.Sit; _idleTimer = 0f; }
                    break;
                case Mode.Show:
                    wantSpeed = trotSpeed;
                    if (_path.Count == 0) _mode = Mode.Sit;
                    break;
                case Mode.Sit:
                    _idleTimer += dt;
                    if (_idleTimer > 4f && toPlayer < 2.2f && !GameState.GameplayLocked) _mode = Mode.Follow; // le joueur est arrivé
                    if (toPlayer > 14f && !GameState.GameplayLocked) _mode = Mode.Follow;
                    break;
            }

            if (_path.Count > 0) target = _path[0];
            Vector3 d = target - pos;
            bool last = _path.Count == 1;
            if (_path.Count > 0 && Flat(d).magnitude < (last ? 0.08f : 0.3f)) { _path.RemoveAt(0); }

            _speed = Mathf.MoveTowards(_speed, _path.Count > 0 ? wantSpeed : 0f, 6f * dt);
            if (_speed > 0.01f && _path.Count > 0)
            {
                Vector3 step = Flat(d).normalized * _speed * dt;
                if (step.magnitude > Flat(d).magnitude) step = Flat(d);
                pos += step;
                // hauteur : suit le sol, ou monte en douceur vers une cible surélevée (dernier point)
                float ground = GroundHeight(pos);
                float y = last ? Mathf.Lerp(pos.y, Mathf.Max(ground, target.y), 6f * dt) : ground;
                pos.y = Mathf.Lerp(pos.y, y, 12f * dt);
                transform.position = pos;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Flat(d).sqrMagnitude > 1e-4f ? Flat(d) : transform.forward), 540f * dt);
            }
            else
            {
                Vector3 look = _hasLook && _mode == Mode.Sit ? _lookAt - pos : player.position - pos;
                if (Flat(look).sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Flat(look)), 160f * dt);
            }
            Animate(dt);
        }

        /// <summary>[H] hors défi : vers le prochain défi disponible, sinon vers le Bey.</summary>
        void GuideToNextGoal()
        {
            var cm = ChallengeManager.Instance;
            var next = cm != null ? cm.NextAvailable : null;
            var station = next != null ? ChallengeStation.For(next) : null;
            if (station != null)
            {
                Vector3 spot = station.catSpot != null ? station.catSpot.position : station.InteractionPosition;
                Lead(spot, station.PromptPosition);
                if (DialogueView.Instance != null) DialogueView.Instance.Say("", $"Qattous lève la queue et trotte vers {next.location}. Suivez-le !", 3.5f);
            }
            else if (beySpot != null && (cm == null || !SaveSystem.HasFlag("bey.intro")))
            {
                Lead(beySpot.position, beySpot.position + beySpot.forward);
                if (DialogueView.Instance != null) DialogueView.Instance.Say("", "Qattous file vers le Bey, au début de la rue.", 3f);
            }
            else
            {
                Meow(0.9f);
                if (DialogueView.Instance != null) DialogueView.Instance.Say("", "Qattous s'étire. Pour aujourd'hui, la médina n'a plus de défi à vous confier… mais elle garde quelques secrets.", 4f);
            }
        }

        float GroundHeight(Vector3 p)
        {
            // le sol sous le chat (couches visibles, hors volumes de caméra) ; le joueur est ignoré par la longueur du rayon
            if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var hit, 2.5f, ~(1 << 2), QueryTriggerInteraction.Ignore) &&
                (player == null || !hit.transform.IsChildOf(player)))
                return hit.point.y;
            return p.y;
        }

        void Teleport(Vector3 p)
        {
            p.y = GroundHeight(p + Vector3.up);
            transform.position = p; _path.Clear(); _speed = 0f;
        }

        void Animate(float dt)
        {
            float moving = Mathf.Clamp01(_speed / walkSpeed);
            bool sitting = _speed < 0.05f && (_mode == Mode.Sit || _mode == Mode.Follow);
            _sitBlend = Mathf.MoveTowards(_sitBlend, sitting ? 1f : 0f, dt * 2.5f);
            _phase += _speed * dt * 9f;
            float s = Mathf.Sin(_phase);
            if (body)
            {
                body.localPosition = _bodyRest + Vector3.up * (Mathf.Abs(Mathf.Cos(_phase)) * 0.012f * moving - _sitBlend * 0.035f);
                body.localRotation = Quaternion.Euler(-_sitBlend * 24f, 0, s * 2f * moving);
            }
            if (legFL) legFL.localRotation = Quaternion.Euler(s * 30f * moving + _sitBlend * 22f, 0, 0);
            if (legBR) legBR.localRotation = Quaternion.Euler(s * 30f * moving - _sitBlend * 60f, 0, 0);
            if (legFR) legFR.localRotation = Quaternion.Euler(-s * 30f * moving + _sitBlend * 22f, 0, 0);
            if (legBL) legBL.localRotation = Quaternion.Euler(-s * 30f * moving - _sitBlend * 60f, 0, 0);
            if (tail) tail.localRotation = _tailRest * Quaternion.Euler(Mathf.Lerp(-35f, 10f, moving) + _sitBlend * 40f, Mathf.Sin(Time.time * (sitting ? 1.3f : 3f)) * (sitting ? 25f : 12f), 0);
            if (head) head.localPosition = _headRest + Vector3.up * Mathf.Sin(Time.time * 1.1f) * 0.003f;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}

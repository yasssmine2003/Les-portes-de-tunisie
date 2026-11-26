using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Porte de voyage (Bab el Bhar, la Porte de la Mer) : le passage d'un chapitre à l'autre.
    /// Close tant que les fragments de clous de la région ne sont pas réunis : chaque médaillon vide de la porte attend son motif,
    /// et l'interaction dit clairement ce qui manque. Ouverte, elle joue une courte cinématique (le voyageur s'avance, la porte
    /// reconnaît les motifs, il pousse les deux vantaux qui pivotent sur leurs gonds, la lumière de la mer entre, il passe le seuil)
    /// puis charge la scène suivante par le SceneLoader. La progression est enregistrée avant le chargement.
    /// </summary>
    public class TravelDoor : Interactable
    {
        [Serializable]
        public class Medallion
        {
            public string fragmentId;
            [Tooltip("Clous du motif (affichés quand le fragment est obtenu).")] public GameObject studs;
            [Tooltip("Trous et traces de clous absents (affichés tant que le fragment manque).")] public GameObject empty;
        }

        /// <summary>Drapeau du premier passage de Bab el Bhar : avant lui, la carte ne propose pas le voyage vers Sidi Bou Saïd.</summary>
        public const string BabElBharCrossed = "porte.babelbhar.franchie";

        [Header("Voyage")]
        public string doorName = "Bab el Bhar";
        public string destinationScene = "SidiBou_RueDesArtisans";
        public string arrivalId = "sidibou.arrivee";
        [Tooltip("Drapeau posé au premier franchissement (il ouvre aussi le voyage par la carte).")]
        public string crossedFlag = BabElBharCrossed;
        public string phraseFr = "Chaque porte ouvre sur un autre temps.";
        public string phraseAr = "كل باب يفتح على زمن آخر";
        [Tooltip("Entrée du carnet écrite au franchissement.")]
        public DiscoveryData discovery;

        [Header("Textes")]
        public string promptLocked = "Examiner la Porte de la Mer";
        public string promptOpen = "Ouvrir Bab el Bhar";

        [Header("La porte")]
        [Tooltip("Pivots des gonds (rotation autour de Y). Le gauche s'ouvre en tournant négativement, le droit positivement.")]
        public Transform leafLeft, leafRight;
        public float openAngle = 96f;
        public List<Medallion> medallions = new();
        [Tooltip("Matériau partagé des clous de médaillon (émission animée quand la porte reconnaît les motifs).")]
        public Renderer[] medallionRenderers;

        [Header("Mise en scène")]
        [Tooltip("Où le voyageur se place pour pousser (son avant regarde la porte).")]
        public Transform standPoint;
        [Tooltip("Où il marche une fois la porte ouverte, au-delà du seuil.")]
        public Transform crossPoint;
        public CinemachineCamera camWide, camThreshold;
        [Tooltip("Lumière de l'autre côté (de la mer) qui monte à l'ouverture.")]
        public Light seaLight;
        public float seaLightIntensity = 6f;
        [Tooltip("Surfaces lumineuses de l'autre côté (couleur d'émission animée).")]
        public Renderer[] seaGlow;
        public Color seaGlowColor = new(2.4f, 2.3f, 2.1f);
        [Tooltip("Filet de lumière sous la porte (visible porte close quand elle est prête à s'ouvrir).")]
        public Renderer underDoorGlow;

        [Header("Sons")]
        public AudioSource source;
        public AudioClip latch, creak, thud, rattle, swell, chime;

        public static bool Busy { get; private set; }
        /// <summary>Nombre d'ouvertures jouées depuis le lancement (tests automatiques).</summary>
        public static int OpenCount { get; private set; }
        /// <summary>Dernier message affiché quand la porte est close (tests automatiques).</summary>
        public static string LastLockedMessage { get; private set; }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        readonly System.Collections.Generic.Dictionary<Renderer, Material> _inst = new();
        Quaternion _restL, _restR;
        bool _busy;

        // ---------------------------------------------------------------- état
        ChallengeManager CM => ChallengeManager.Instance;
        bool HasFragment(string id) => !string.IsNullOrEmpty(id) && SaveSystem.Data.fragments.Contains(id);
        public bool IsUnlocked => medallions.Count > 0 ? medallions.All(m => HasFragment(m.fragmentId)) : CM != null && CM.AllFragmentsCollected;

        public override string PromptText => IsUnlocked ? promptOpen : promptLocked;
        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !_busy && !Busy && !SceneLoader.Loading
                                                                          && (CM == null || CM.Active == null);

        void Awake()
        {
            if (leafLeft) _restL = leafLeft.localRotation;
            if (leafRight) _restR = leafRight.localRotation;
        }

        void Start()
        {
            RefreshMedallions();
            SetGlow(seaGlow, Color.black);
            if (seaLight) { seaLight.intensity = 0f; seaLight.enabled = false; }
            GameEvents.FragmentEarned += OnFragment;
        }

        void OnDestroy()
        {
            GameEvents.FragmentEarned -= OnFragment;
            if (_busy) { Busy = false; }
        }

        void OnFragment(DoorPatternData p) => RefreshMedallions();

        /// <summary>Les clous des fragments obtenus apparaissent sur la porte ; les autres médaillons restent vides.</summary>
        public void RefreshMedallions()
        {
            foreach (var m in medallions)
            {
                bool has = HasFragment(m.fragmentId);
                if (m.studs) m.studs.SetActive(has);
                if (m.empty) m.empty.SetActive(!has);
            }
            if (underDoorGlow)
            {
                underDoorGlow.enabled = IsUnlocked;
                if (IsUnlocked) SetGlow(new[] { underDoorGlow }, seaGlowColor * 0.55f);
            }
        }

        void Update()
        {
            // la porte prête à s'ouvrir respire doucement : les clous des médaillons s'allument et s'éteignent
            if (_busy || medallionRenderers == null) return;
            float k = IsUnlocked ? 0.18f + 0.14f * Mathf.Sin(Time.time * 1.6f) : 0f;
            SetGlow(medallionRenderers, new Color(1f, 0.72f, 0.36f) * k);
        }

        // ---------------------------------------------------------------- interaction
        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            if (!IsUnlocked) { StartCoroutine(Refuse(interactor)); return; }
            StartCoroutine(Open(interactor));
        }

        /// <summary>Lance l'ouverture sans passer par l'invite (tests). Renvoie false si la porte est close.</summary>
        public bool TestOpen(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return false;
            Interact(interactor);
            return IsUnlocked;
        }

        public string LockedMessage()
        {
            var missing = new List<string>();
            var cm = CM;
            if (cm != null)
                foreach (var c in cm.Ordered)
                    if (c.fragment != null && !HasFragment(c.fragment.id)) missing.Add($"{c.fragment.nameFr.ToLowerInvariant()} ({c.hostName})");
            int total = medallions.Count > 0 ? medallions.Count : (cm != null ? cm.RegionFragments.Count() : 4);
            int owned = medallions.Count > 0 ? medallions.Count(m => HasFragment(m.fragmentId)) : total - missing.Count;
            if (!SaveSystem.HasFlag(QuestGiver.IntroFlag) && owned == 0)
                return "La Porte de la Mer est close. Quatre médaillons de clous, vides, attendent leurs motifs. Le Bey, à l'entrée de la médina, sait sans doute ce qu'ils attendent.";
            if (missing.Count == 0) return $"La Porte de la Mer est close : {total - owned} médaillon{(total - owned > 1 ? "s" : "")} encore vide{(total - owned > 1 ? "s" : "")}.";
            string list = missing.Count == 1 ? missing[0] : string.Join(", ", missing.Take(missing.Count - 1)) + " et " + missing[^1];
            return $"La Porte de la Mer reste close : {owned} médaillon{(owned > 1 ? "s" : "")} sur {total}. Il manque encore {(missing.Count > 1 ? "les motifs" : "le motif")} : {list}.";
        }

        IEnumerator Refuse(PlayerInteractor interactor)
        {
            _busy = true;
            if (interactor != null && interactor.Motor != null) interactor.Motor.FaceTowards(PromptPosition);
            LastLockedMessage = LockedMessage();
            Play(rattle, 0.9f);
            // la porte résiste : les vantaux tremblent à peine contre la barre
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                float a = Mathf.Sin(t * 60f) * (1f - t / 0.45f) * 0.6f;
                if (leafLeft) leafLeft.localRotation = _restL * Quaternion.Euler(0, -a, 0);
                if (leafRight) leafRight.localRotation = _restR * Quaternion.Euler(0, a, 0);
                yield return null;
            }
            if (leafLeft) leafLeft.localRotation = _restL;
            if (leafRight) leafRight.localRotation = _restR;
            if (DialogueView.Instance != null) DialogueView.Instance.Say("", LastLockedMessage, 6f);
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) yield return null;
            _busy = false;
        }

        // ---------------------------------------------------------------- la cinématique
        IEnumerator Open(PlayerInteractor interactor)
        {
            _busy = true; Busy = true;
            GameState.Lock();
            var motor = interactor != null ? interactor.Motor : FindAnyObjectByType<PlayerMotor>();
            var anim = motor != null ? motor.GetComponentInChildren<PlayerProceduralAnimator>() : null;
            var dir = CameraDirector.Instance;
            if (dir != null && camWide != null) dir.PushOverride(camWide);

            // 1. le voyageur s'avance jusqu'à la porte et se tourne vers elle
            if (motor != null && standPoint != null)
            {
                motor.SetExternalControl(true, true);
                yield return WalkTo(motor, standPoint.position, 1.5f, 3f);
                motor.SetExternalVelocity(Vector3.zero);
                motor.FaceTowards(standPoint.position + standPoint.forward * 2f, 220f);
                for (float t = 0; t < 0.45f && motor.IsTurning; t += Time.deltaTime) yield return null;
            }

            // 2. la porte reconnaît les motifs : les médaillons s'allument un à un
            for (int i = 0; i < 4; i++)
            {
                Play(chime, 0.9f + i * 0.08f, 0.5f);
                float target = 0.6f + i * 0.35f;
                for (float t = 0; t < 0.32f; t += Time.deltaTime) { SetGlow(medallionRenderers, new Color(1f, 0.72f, 0.36f) * Mathf.Lerp(0.2f, target, t / 0.32f)); yield return null; }
            }

            // 3. il pose les mains sur les vantaux, le loquet claque, la porte résiste puis cède
            if (anim != null) for (float t = 0; t < 0.45f; t += Time.deltaTime) { anim.pushPose = t / 0.45f; yield return null; }
            if (anim != null) anim.pushPose = 1f;
            Play(latch, 1f);
            for (float t = 0; t < 0.35f; t += Time.deltaTime) yield return null;
            Play(creak, 1f);
            Play(swell, 1f, 0.8f);
            if (seaLight) seaLight.enabled = true;

            const float dur = 3.0f;
            bool switched = false;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float u = t / dur;
                // un premier à-coup (les vantaux sont lourds), puis un mouvement ample qui ralentit
                float a = u < 0.12f ? Mathf.SmoothStep(0, 0.05f, u / 0.12f) : Mathf.Lerp(0.05f, 1f, EaseInOut((u - 0.12f) / 0.88f));
                SetLeaves(a);
                float light = Mathf.Clamp01(u * 1.4f);
                if (seaLight) seaLight.intensity = seaLightIntensity * light;
                SetGlow(seaGlow, seaGlowColor * light);
                SetGlow(medallionRenderers, new Color(1f, 0.72f, 0.36f) * Mathf.Lerp(1.65f, 0.25f, u));
                if (anim != null) anim.pushPose = Mathf.Lerp(1f, 0f, Mathf.Clamp01((u - 0.45f) / 0.4f));
                // le voyageur accompagne les vantaux d'un demi-pas
                if (motor != null && standPoint != null && u > 0.25f && u < 0.6f) motor.SetExternalVelocity(standPoint.forward * 0.35f);
                else if (motor != null) motor.SetExternalVelocity(Vector3.zero);
                if (!switched && u > 0.62f && dir != null && camThreshold != null) { dir.PushOverride(camThreshold); switched = true; }
                yield return null;
            }
            SetLeaves(1f);
            Play(thud, 1f, 0.55f);
            if (anim != null) anim.pushPose = 0f;

            // 4. la progression est écrite avant le voyage
            SaveSystem.AddUnique(SaveSystem.Data.flags, crossedFlag);
            if (discovery != null && DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(discovery);
            else if (discovery != null) SaveSystem.AddUnique(SaveSystem.Data.discoveries, discovery.id);
            SaveSystem.Save();
            OpenCount++;

            // 5. il passe le seuil, vers la lumière ; le voile tombe pendant qu'il marche
            bool failed = false;
            if (motor != null && crossPoint != null)
            {
                var walk = StartCoroutine(WalkTo(motor, crossPoint.position, 1.25f, 4f));
                for (float t = 0; t < 1.1f; t += Time.deltaTime) yield return null;
                SceneLoader.Load(destinationScene, phraseFr, phraseAr, arrivalId, new Color(0.96f, 0.94f, 0.89f, 1f), e => failed = true);
                yield return walk;
                motor.SetExternalVelocity(Vector3.zero);
            }
            else SceneLoader.Load(destinationScene, phraseFr, phraseAr, arrivalId, new Color(0.96f, 0.94f, 0.89f, 1f), e => failed = true);

            // en cas d'échec du chargement, on rend la main dans la médina, porte ouverte
            while (SceneLoader.Loading) yield return null;
            if (!failed) yield break; // la nouvelle scène a remplacé celle-ci
            if (motor != null) motor.SetExternalControl(false);
            if (dir != null) { if (camThreshold) dir.PopOverride(camThreshold); if (camWide) dir.PopOverride(camWide); }
            GameState.Unlock();
            if (DialogueView.Instance != null) DialogueView.Instance.Say("", "Au-delà de la porte, le chemin se dérobe… Réessaie dans un instant.", 4f);
            _busy = false; Busy = false;
        }

        static IEnumerator WalkTo(PlayerMotor motor, Vector3 target, float speed, float timeout)
        {
            for (float t = 0; t < timeout; t += Time.deltaTime)
            {
                Vector3 d = target - motor.transform.position; d.y = 0;
                if (d.magnitude < 0.07f) break;
                motor.SetExternalVelocity(d.normalized * Mathf.Min(speed, d.magnitude * 3f + 0.2f));
                yield return null;
            }
            motor.SetExternalVelocity(Vector3.zero);
        }

        static float EaseInOut(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 2 * x * x : 1 - Mathf.Pow(-2 * x + 2, 2) / 2; }

        void SetLeaves(float u)
        {
            if (leafLeft) leafLeft.localRotation = _restL * Quaternion.Euler(0, -openAngle * u, 0);
            if (leafRight) leafRight.localRotation = _restR * Quaternion.Euler(0, openAngle * u, 0);
        }

        void SetGlow(Renderer[] rs, Color c)
        {
            if (rs == null) return;
            // matériau propre à chaque rendu (créé une fois) : l'émission y est fiable, le mot-clé _EMISSION est conservé
            foreach (var r in rs)
            {
                if (r == null) continue;
                if (!_inst.TryGetValue(r, out var m)) { m = r.material; m.EnableKeyword("_EMISSION"); _inst[r] = m; }
                m.SetColor(EmissionId, c);
            }
        }

        void Play(AudioClip c, float pitch, float vol = 1f)
        {
            if (c == null || source == null) return;
            source.pitch = pitch;
            float sfx = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.sfxVolume : 1f;
            source.PlayOneShot(c, vol * sfx);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Busy = false; OpenCount = 0; LastLockedMessage = null; }
    }
}

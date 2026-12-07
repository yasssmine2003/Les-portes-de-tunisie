using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Point d'arrivée d'une scène, au bout d'un voyage par une porte (ex. Bab el Bhar → la rue des artisans de Sidi Bou Saïd).
    /// Quand le SceneLoader a demandé cet arrivalId, le voyageur est posé sur le seuil de la porte d'arrivée, déjà ouverte ;
    /// il sort dans la rue, la porte se referme derrière lui, deux plans courts présentent le lieu, puis la main revient au joueur.
    /// La première fois, le chapitre s'ouvre : grand titre, entrée du carnet, premier objectif. Tout est passable (E, Échap, Espace).
    /// Sans voyage (Play lancé directement dans la scène), seule l'ouverture du chapitre est jouée.
    /// </summary>
    public class ArrivalPoint : MonoBehaviour
    {
        public string arrivalId = "sidibou.arrivee";

        [Header("La porte d'arrivée")]
        [Tooltip("Pivots des gonds (repère de la porte : -Z vers la rue). Le gauche s'ouvre en tournant négativement, le droit positivement, vers l'intérieur.")]
        public Transform leafLeft, leafRight;
        public float openAngle = 88f;
        [Tooltip("Où le voyageur apparaît (sur le seuil, face à la rue).")]
        public Transform threshold;
        [Tooltip("Premiers pas dans la rue : là où il s'arrête.")]
        public Transform firstSteps;
        public Light doorLight;
        public float doorLightIntensity = 4f;
        public Renderer[] doorGlow;
        public Color doorGlowColor = new(2.2f, 2.1f, 1.9f);

        [Header("Mise en scène")]
        [Tooltip("Plan 1 : la porte s'ouvre, le voyageur sort.")]
        public CinemachineCamera camDoor;
        [Tooltip("Plan 2 : la rue et le village ; la caméra glisse doucement de camVillage vers villageEnd.")]
        public CinemachineCamera camVillage;
        public Transform villageEnd;
        public float doorShot = 2.6f, villageShot = 3.2f;

        [Header("Chapitre")]
        public string chapterFlag = "chapitre.sidibou.debut";
        public string titleFr = "SIDI BOU SAÏD — LE VILLAGE BLEU";
        public string titleAr = "سيدي بو سعيد";
        public string subtitle = "Chapitre II";
        public DiscoveryData chapterEntry;
        [Tooltip("Premier objectif (toast).")]
        public string objectiveTitle = "NOUVEL OBJECTIF  ·  [J] CARNET";
        public string objectiveText = "Explorer le village et ses ateliers";

        [Header("Sons")]
        public AudioSource source;
        public AudioClip creak, thud, ambienceSting;

        public static bool Playing { get; private set; }
        /// <summary>Le dernier titre de chapitre affiché (tests automatiques).</summary>
        public static string LastTitle { get; private set; }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        /// <summary>Les vantaux sont revenus à leur position fermée (tests).</summary>
        public bool LeavesClosed => (leafLeft == null || Quaternion.Angle(leafLeft.localRotation, _restL) < 1f) && (leafRight == null || Quaternion.Angle(leafRight.localRotation, _restR) < 1f);
        /// <summary>Angle d'ouverture courant du vantail gauche (tests).</summary>
        public float LeftLeafAngle => leafLeft == null ? 0f : Quaternion.Angle(leafLeft.localRotation, _restL);

        Material _glowMat; Renderer _glowOwner;
        Quaternion _restL, _restR;

        void Awake()
        {
            if (leafLeft) _restL = leafLeft.localRotation;
            if (leafRight) _restR = leafRight.localRotation;
            SetGlow(Color.black);
            if (doorLight) { doorLight.intensity = 0; doorLight.enabled = false; }
        }

        void Start()
        {
            bool travelled = SceneLoader.ConsumeArrival(arrivalId);
            // sans drapeau de chapitre (retour vers un lieu déjà connu) : ni titre ni plan d'ouverture
            bool firstTime = !string.IsNullOrEmpty(chapterFlag) && !SaveSystem.HasFlag(chapterFlag);
            if (travelled) StartCoroutine(Arrive(firstTime));
            else if (firstTime) StartCoroutine(OpenChapterOnly());
        }

        // ---------------------------------------------------------------- arrivée par la porte
        IEnumerator Arrive(bool firstTime)
        {
            Playing = true;
            GameState.Lock();
            var motor = FindAnyObjectByType<PlayerMotor>();
            var dir = CameraDirector.Instance;
            // tant que le voile est là, le voyageur est posé sur le seuil, moteur coupé (pas de gravité pendant que la scène s'installe)
            var cc = motor != null ? motor.GetComponent<CharacterController>() : null;
            if (motor != null && threshold != null) { Teleport(motor, threshold); motor.enabled = false; if (cc) cc.enabled = false; }
            SetLeaves(1f); SetGlow(doorGlowColor);
            if (doorLight) { doorLight.enabled = true; doorLight.intensity = doorLightIntensity; }
            if (dir != null && camDoor != null) dir.PushOverride(camDoor);
            // le voile du voyage se lève : on attend qu'il soit presque transparent
            while (SceneLoader.Loading) yield return null;
            // une autre porte posée sur les mêmes vantaux (ex. Bab el Bhar) a pu les refermer à son Start : on rouvre
            SetLeaves(1f); SetGlow(doorGlowColor);
            if (doorLight) { doorLight.enabled = true; doorLight.intensity = doorLightIntensity; }
            if (motor != null && threshold != null)
            {
                if (cc) cc.enabled = true;
                Teleport(motor, threshold);
                Physics.SyncTransforms();
                motor.enabled = true;
                yield return new WaitForFixedUpdate();
            }

            bool skip = false;

            // plan 1 : il sort, la porte se referme derrière lui
            if (motor != null && firstSteps != null)
            {
                motor.SetExternalControl(true, true);
                var walk = StartCoroutine(WalkTo(motor, firstSteps.position, 1.25f, 3f));
                for (float t = 0; t < 0.9f && !skip; t += Time.deltaTime) { skip |= SkipPressed(); yield return null; }
                Play(creak, 1.05f, 0.7f);
                for (float t = 0; t < 1.5f && !skip; t += Time.deltaTime)
                {
                    float u = Mathf.Clamp01(t / 1.5f);
                    SetLeaves(1f - u * u * (3 - 2 * u));
                    SetGlow(doorGlowColor * (1f - u));
                    if (doorLight) doorLight.intensity = doorLightIntensity * (1f - u);
                    skip |= SkipPressed();
                    yield return null;
                }
                SetLeaves(0f); SetGlow(Color.black); if (doorLight) doorLight.enabled = false;
                Play(thud, 1f, 0.6f);
                if (skip) { StopCoroutine(walk); Teleport(motor, firstSteps); }
                else yield return walk;
                motor.SetExternalVelocity(Vector3.zero);
                motor.SetExternalControl(false);
            }
            else { SetLeaves(0f); SetGlow(Color.black); if (doorLight) doorLight.enabled = false; }

            // plan 2 : le village (une seule fois : les retours suivants vont droit au jeu)
            if (firstTime && !skip && camVillage != null && dir != null)
            {
                Vector3 p0 = camVillage.transform.position; Quaternion r0 = camVillage.transform.rotation;
                dir.PushOverride(camVillage);
                if (camDoor != null) dir.PopOverride(camDoor);
                Play(ambienceSting, 1f, 0.5f);
                for (float t = 0; t < villageShot && !skip; t += Time.deltaTime)
                {
                    if (villageEnd != null)
                    {
                        float u = t / villageShot; u = u * u * (3 - 2 * u);
                        camVillage.transform.SetPositionAndRotation(Vector3.Lerp(p0, villageEnd.position, u), Quaternion.Slerp(r0, villageEnd.rotation, u));
                    }
                    skip |= SkipPressed();
                    yield return null;
                }
                dir.PopOverride(camVillage);
                camVillage.transform.SetPositionAndRotation(p0, r0);
            }
            if (dir != null && camDoor != null) dir.PopOverride(camDoor);
            GameState.Unlock();
            Playing = false;
            if (firstTime) OpenChapter();
        }

        IEnumerator OpenChapterOnly()
        {
            while (SceneLoader.Loading) yield return null;
            for (float t = 0; t < 0.8f; t += Time.deltaTime) yield return null;
            OpenChapter();
        }

        /// <summary>Ouverture du chapitre (une seule fois) : titre, carnet, objectif. Ne bloque pas le joueur.</summary>
        void OpenChapter()
        {
            if (string.IsNullOrEmpty(chapterFlag) || SaveSystem.HasFlag(chapterFlag)) return;
            SaveSystem.AddUnique(SaveSystem.Data.flags, chapterFlag);
            if (chapterEntry != null)
            {
                if (DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(chapterEntry);
                else SaveSystem.AddUnique(SaveSystem.Data.discoveries, chapterEntry.id);
            }
            SaveSystem.Save();
            GameEvents.RaiseFlagSet(chapterFlag);
            LastTitle = titleFr;
            ChapterTitle.Show(titleFr, titleAr, subtitle);
            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null && !string.IsNullOrEmpty(objectiveText)) toast.Enqueue(objectiveTitle, objectiveText);
        }

        // ---------------------------------------------------------------- outils
        void LateUpdate()
        {
            // filet de sécurité : si le voyageur passe sous le pavé pendant la séquence, il revient sur le seuil
            if (!Playing || threshold == null) return;
            var m = _motor != null ? _motor : (_motor = FindAnyObjectByType<PlayerMotor>());
            if (m != null && m.enabled && m.transform.position.y < threshold.position.y - 3f) { Debug.LogWarning("[ArrivalPoint] Chute rattrapée sur le seuil."); Teleport(m, threshold); }
        }
        PlayerMotor _motor;

        static bool SkipPressed()
        {
            var i = InputReader.Instance;
            return i != null && (i.InteractPressed || i.CancelPressed);
        }

        static void Teleport(PlayerMotor motor, Transform to)
        {
            var cc = motor.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            motor.transform.SetPositionAndRotation(to.position + Vector3.up * 0.02f, Quaternion.LookRotation(Vector3.ProjectOnPlane(to.forward, Vector3.up)));
            if (cc) cc.enabled = true;
        }

        static IEnumerator WalkTo(PlayerMotor motor, Vector3 target, float speed, float timeout)
        {
            for (float t = 0; t < timeout; t += Time.deltaTime)
            {
                Vector3 d = target - motor.transform.position; d.y = 0;
                if (d.magnitude < 0.08f) break;
                motor.SetExternalVelocity(d.normalized * Mathf.Min(speed, d.magnitude * 3f + 0.2f));
                yield return null;
            }
            motor.SetExternalVelocity(Vector3.zero);
        }

        void SetLeaves(float u)
        {
            if (leafLeft) leafLeft.localRotation = _restL * Quaternion.Euler(0, -openAngle * u, 0);
            if (leafRight) leafRight.localRotation = _restR * Quaternion.Euler(0, openAngle * u, 0);
        }

        void SetGlow(Color c)
        {
            if (doorGlow == null) return;
            foreach (var r in doorGlow)
            {
                if (r == null) continue;
                if (_glowMat == null || _glowOwner != r) { _glowMat = r.material; _glowMat.EnableKeyword("_EMISSION"); _glowOwner = r; }
                _glowMat.SetColor(EmissionId, c);
            }
        }

        void Play(AudioClip c, float pitch, float vol)
        {
            if (c == null || source == null) return;
            source.pitch = pitch;
            float sfx = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.sfxVolume : 1f;
            source.PlayOneShot(c, vol * sfx);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Playing = false; LastTitle = null; }
    }

    /// <summary>Grand titre de chapitre, au centre de l'écran, qui apparaît et s'efface seul (le joueur garde la main).</summary>
    public class ChapterTitle : MonoBehaviour
    {
        CanvasGroup _g;

        public static void Show(string fr, string ar, string over)
        {
            var go = new GameObject("~ChapterTitle");
            var t = go.AddComponent<ChapterTitle>();
            t.Build(fr, ar, over);
        }

        void Build(string fr, string ar, string over)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 400;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            _g = gameObject.AddComponent<CanvasGroup>(); _g.alpha = 0; _g.blocksRaycasts = false; _g.interactable = false;
            var rt = (RectTransform)transform;
            // bandeau doux pour la lisibilité sur un décor clair (chaux blanche)
            var band = UIFactory.Image(rt, "Band", null, new Color(0.08f, 0.12f, 0.2f, 0.42f));
            UIFactory.Place(band.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400, 250));
            var o = UIFactory.Label(rt, "Over", over.ToUpperInvariant(), 26, new Color(0.93f, 0.84f, 0.62f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(o.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(0, 82), new Vector2(1600, 40));
            var f = UIFactory.Label(rt, "Fr", fr, 66, new Color(0.98f, 0.97f, 0.94f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(f.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(1800, 90));
            var a = UIFactory.Label(rt, "Ar", ArabicText.Fix(ar), 44, new Color(0.82f, 0.9f, 1f), TextAnchor.MiddleCenter);
            a.font = UIFactory.Arabic;
            UIFactory.Place(a.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(0, -64), new Vector2(1600, 64));
            foreach (var l in new[] { o, f, a }) { var s = l.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.45f); s.effectDistance = new Vector2(2, -2); }
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.9f) { _g.alpha = t; yield return null; }
            _g.alpha = 1;
            for (float t = 0; t < 3.4f; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 1.2f) { _g.alpha = t; yield return null; }
            Destroy(gameObject);
        }
    }
}

using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Fin du chapitre de la médina : dès que les quatre fragments sont réunis, la clé de Sidi Bou Saïd apparaît.
    /// Quatre éclats dorés (les quatre motifs) convergent devant le voyageur, un éclair, et la clé — un vrai objet 3D — tourne
    /// lentement en gros plan, dans une lumière dorée et une pluie d'étincelles ; le message s'affiche, puis la clé rejoint la
    /// besace du voyageur. Elle est enregistrée (SaveSystem.items) et le carnet l'affiche. La carte des Portes attend la fin.
    /// </summary>
    public class KeyRewardSequence : MonoBehaviour
    {
        public KeyItemData key;
        public string sublineFr = "Elle ouvre Bab el Bhar, la Porte de la Mer, au bout de la ruelle de l'est.";
        public AudioClip appearClip, chimeClip;
        [Tooltip("Durée minimale avant que [E] puisse fermer la présentation.")]
        public float minShow = 3.2f;

        /// <summary>La présentation attend ou se joue (la carte des Portes ne s'ouvre pas pendant ce temps).</summary>
        public static bool Blocking => _pending || Playing;
        public static bool Playing { get; private set; }
        /// <summary>Dernière clé présentée (tests automatiques).</summary>
        public static GameObject LastShown { get; private set; }
        static bool _pending;

        AudioSource _src;

        void Start()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false; _src.spatialBlend = 0f;
            GameEvents.FragmentEarned += OnFragment;
            // une partie reprise après la fin du chapitre, mais sans la clé (ancienne sauvegarde) : on la remet
            var cm = ChallengeManager.Instance;
            if (key != null && cm != null && cm.AllFragmentsCollected && !key.Owned) _pending = true;
        }

        void OnDestroy() { GameEvents.FragmentEarned -= OnFragment; Playing = false; _pending = false; }

        void OnFragment(DoorPatternData p)
        {
            var cm = ChallengeManager.Instance;
            if (key != null && cm != null && cm.AllFragmentsCollected && !key.Owned) _pending = true;
        }

        void Update()
        {
            if (!_pending || Playing) return;
            bool busyUI = (RewardFX.Instance != null && RewardFX.Instance.Busy) || (DialogueView.Instance != null && DialogueView.Instance.IsOpen)
                          || (InscriptionView.Instance != null && InscriptionView.Instance.IsOpen) || SceneLoader.Loading;
            if (GameState.GameplayLocked || busyUI || GameState.ChangedThisFrame) return;
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            Playing = true; _pending = false;
            GameState.Lock();
            var motor = FindAnyObjectByType<PlayerMotor>();
            var dir = CameraDirector.Instance;
            Vector3 origin = motor != null ? motor.transform.position : transform.position;
            Vector3 fwd = OpenDirection(origin, motor != null ? motor.transform.forward : Vector3.forward);
            if (motor != null) { motor.FaceTowards(origin + fwd, 300f); for (float t = 0; t < 0.5f && motor.IsTurning; t += Time.deltaTime) yield return null; }

            Vector3 keyPos = origin + fwd * 0.95f + Vector3.up * 1.42f;
            // la caméra regarde la clé de côté : la clé seule au centre, la ruelle en fond, le voyageur hors champ
            var camGo = new GameObject("CM_Cle_GrosPlan");
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            // côté le plus dégagé (le fond doit être à plus de 50 cm de la clé)
            float clearR = Physics.Raycast(keyPos, side, out var hr, 2f, ~0, QueryTriggerInteraction.Ignore) ? hr.distance : 2f;
            float clearL = Physics.Raycast(keyPos, -side, out var hl, 2f, ~0, QueryTriggerInteraction.Ignore) ? hl.distance : 2f;
            if (clearL > clearR) side = -side;
            Vector3 keyCentre = keyPos + Vector3.up * 0.03f;
            camGo.transform.position = keyCentre + side * 0.56f + fwd * 0.12f + Vector3.up * 0.03f;
            camGo.transform.rotation = Quaternion.LookRotation(keyCentre - camGo.transform.position);
            var cam = camGo.AddComponent<CinemachineCamera>();
            var lens = cam.Lens; lens.FieldOfView = 32f; lens.NearClipPlane = 0.03f; cam.Lens = lens;
            if (dir != null) dir.PushOverride(cam);

            // lumière dorée et étincelles
            var lightGo = new GameObject("Lumiere_Cle"); lightGo.transform.position = keyPos + fwd * 0.6f + Vector3.up * 0.35f;
            var gl = lightGo.AddComponent<Light>(); gl.type = LightType.Point; gl.color = new Color(1f, 0.78f, 0.42f); gl.range = 2.2f; gl.intensity = 0f; gl.shadows = LightShadows.None;
            var fill = new GameObject("Lumiere_Cle_Contre").AddComponent<Light>(); fill.transform.position = keyPos - fwd * 0.4f + Vector3.up * 0.3f;
            fill.type = LightType.Point; fill.color = new Color(1f, 0.9f, 0.7f); fill.range = 1.6f; fill.intensity = 0f; fill.shadows = LightShadows.None;
            var sparks = Sparkles(keyPos);
            var ui = Overlay();
            Play(appearClip, 0.9f);

            // 1. quatre éclats convergent (les quatre motifs de la médina)
            var glints = new GameObject[4];
            var trailMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
            trailMat.SetColor("_BaseColor", new Color(1f, 0.82f, 0.45f, 1f));
            for (int i = 0; i < 4; i++)
            {
                glints[i] = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(glints[i].GetComponent<Collider>());
                glints[i].transform.localScale = Vector3.one * 0.025f;
                glints[i].GetComponent<Renderer>().sharedMaterial = trailMat;
                var tr = glints[i].AddComponent<TrailRenderer>(); tr.time = 0.35f; tr.startWidth = 0.02f; tr.endWidth = 0f; tr.sharedMaterial = trailMat;
            }
            Vector3 Start4(int i) { float a = i * Mathf.PI / 2f + Mathf.PI / 4f; return keyPos + (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * 0.7f - fwd * 0.2f; }
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / 1.3f);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2f + u * 2.4f;
                    var spiral = (side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * 0.7f * (1 - u);
                    glints[i].transform.position = Vector3.Lerp(Start4(i), keyPos + spiral, u);
                }
                gl.intensity = 0.5f * u;
                yield return null;
            }
            foreach (var g in glints) Destroy(g);

            // 2. l'éclair, la clé apparaît
            var keyGo = key != null && key.prefab != null ? Instantiate(key.prefab) : new GameObject("Cle (modèle absent)");
            keyGo.name = "Cle_SidiBou_Presentation";
            LastShown = keyGo;
            keyGo.transform.position = keyPos;
            var keyMats = keyGo.GetComponentsInChildren<Renderer>().SelectMany(r => r.materials).ToArray();
            foreach (var m in keyMats) m.EnableKeyword("_EMISSION");
            Play(chimeClip, 1f);
            sparks.Play();
            // départ : l'anneau tourné vers la caméra
            float spin = Vector3.SignedAngle(fwd, (camGo.transform.position - keyPos).normalized, Vector3.up) - 60f;
            void Pose(float scale, float t)
            {
                // la clé debout, anneau en haut, qui tourne lentement sur elle-même et flotte
                keyGo.transform.localScale = Vector3.one * scale;
                keyGo.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0, spin, 0) * Quaternion.Euler(0, 0, -90f) * Quaternion.Euler(0, 0, 0);
                keyGo.transform.position = keyPos + Vector3.up * (0.06f + Mathf.Sin(t * 1.6f) * 0.006f) * scale;
            }
            for (float t = 0; t < 0.55f; t += Time.deltaTime)
            {
                float u = t / 0.55f;
                float s = u < 0.75f ? Mathf.SmoothStep(0, 1.12f, u / 0.75f) : Mathf.Lerp(1.12f, 1f, (u - 0.75f) / 0.25f);
                spin += 160f * Time.deltaTime;
                Pose(s, t);
                gl.intensity = Mathf.Lerp(1.6f, 0.4f, u); fill.intensity = 0.3f * u;
                foreach (var m in keyMats) m.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * Mathf.Lerp(1.6f, 0.08f, u));
                yield return null;
            }

            // 3. présentation : rotation lente, message, [E] pour continuer
            ShowText(ui, key != null ? key.obtainedMessage : "Vous avez obtenu la clé de Sidi Bou Saïd !", sublineFr);
            SaveSystem.AddItem(key != null ? key.id : "item.cle.sidibou");
            float shown = 0f; bool canClose = false;
            while (true)
            {
                shown += Time.deltaTime;
                spin += 38f * Time.deltaTime;
                Pose(1f, shown + 0.55f);
                float glow = 0.02f + 0.02f * Mathf.Sin(shown * 2.3f);
                foreach (var m in keyMats) m.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * glow);
                ui.group.alpha = Mathf.Clamp01(shown / 0.6f);
                if (!canClose && shown > minShow) { canClose = true; ui.hint.enabled = true; }
                var input = InputReader.Instance;
                if (canClose && input != null && (input.InteractPressed || input.CancelPressed)) break;
                if (shown > 14f) break; // ne jamais bloquer le joueur
                yield return null;
            }
            UIAudio.Play(UIAudio.Cue.PageClose);

            // 4. la clé rejoint la besace du voyageur
            Vector3 p0 = keyGo.transform.position, bag = (motor != null ? motor.transform.position : origin) + Vector3.up * 0.95f;
            sparks.Stop();
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / 0.7f);
                keyGo.transform.position = Vector3.Lerp(p0, bag, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.15f;
                keyGo.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, u);
                spin += 300f * Time.deltaTime;
                keyGo.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0, spin, 0) * Quaternion.Euler(0, 0, -90f);
                ui.group.alpha = 1 - u; gl.intensity = Mathf.Lerp(0.4f, 0f, u); fill.intensity = Mathf.Lerp(0.3f, 0f, u);
                yield return null;
            }
            Destroy(keyGo); Destroy(lightGo); Destroy(fill.gameObject); Destroy(ui.root.gameObject); Destroy(sparks.gameObject, 2f); Destroy(trailMat);
            if (dir != null) dir.PopOverride(cam);
            Destroy(camGo);
            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null) toast.Enqueue("OBJET PRÉCIEUX  ·  [J] CARNET", key != null ? key.nameFr : "La clé de Sidi Bou Saïd");
            GameState.Unlock();
            Playing = false;
        }

        /// <summary>Direction horizontale la plus dégagée devant le voyageur (la clé et la caméra ne doivent pas entrer dans un mur).</summary>
        static Vector3 OpenDirection(Vector3 origin, Vector3 preferred)
        {
            preferred.y = 0; preferred = preferred.sqrMagnitude > 0.01f ? preferred.normalized : Vector3.forward;
            Vector3 best = preferred; float bestScore = -1f;
            for (int i = 0; i < 16; i++)
            {
                var d = Quaternion.Euler(0, i * 22.5f, 0) * preferred;
                float clear = Physics.Raycast(origin + Vector3.up * 1.4f, d, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 3f;
                float score = Mathf.Min(clear, 2f) * 2f + Vector3.Dot(d, preferred) * 0.3f;
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }

        ParticleSystem Sparkles(Vector3 at)
        {
            var go = new GameObject("Etincelles_Cle"); go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f); main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.5f), new Color(1f, 0.95f, 0.8f));
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -0.02f; main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = 45f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.14f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh2 != null)
            {
                // étincelles rondes et douces (le point du thème), en mélange additif
                var m = new Material(sh2); m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.5f));
                if (UIFactory.Dot != null) m.SetTexture("_BaseMap", UIFactory.Dot.texture);
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_BLENDMODE_ADD");
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); m.SetInt("_ZWrite", 0);
                m.renderQueue = 3000; r.sharedMaterial = m;
            }
            return ps;
        }

        struct UI { public RectTransform root; public CanvasGroup group; public Text title, sub; public Text hint; }

        static UI Overlay()
        {
            var go = new GameObject("~CleUI");
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 450;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var ui = new UI { root = (RectTransform)go.transform };
            ui.group = go.AddComponent<CanvasGroup>(); ui.group.alpha = 0; ui.group.blocksRaycasts = false;
            if (UIFactory.Theme != null && UIFactory.Theme.vignette != null)
            {
                var v = UIFactory.Image(ui.root, "Vignette", UIFactory.Theme.vignette, new Color(0.05f, 0.03f, 0.01f, 0.75f));
                UIFactory.Stretch(v.rectTransform, -40);
            }
            var band = UIFactory.Image(ui.root, "Band", null, new Color(0.06f, 0.04f, 0.02f, 0.55f));
            UIFactory.Place(band.rectTransform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400, 190));
            ui.title = UIFactory.Label(ui.root, "Titre", "", 52, new Color(1f, 0.86f, 0.55f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(ui.title.rectTransform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1800, 74));
            ui.sub = UIFactory.Label(ui.root, "Sous", "", 28, new Color(0.96f, 0.92f, 0.84f), TextAnchor.MiddleCenter, true);
            UIFactory.Place(ui.sub.rectTransform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.5f), new Vector2(0, -28), new Vector2(1800, 44));
            ui.hint = UIFactory.Label(ui.root, "Suite", "[E]  Continuer", 22, new Color(0.93f, 0.84f, 0.62f), TextAnchor.MiddleRight, false, FontStyle.Bold);
            UIFactory.Place(ui.hint.rectTransform, new Vector2(1f, 0.04f), new Vector2(1f, 0.5f), new Vector2(-60, 0), new Vector2(500, 40));
            ui.hint.enabled = false;
            foreach (var l in new[] { ui.title, ui.sub }) { var s = l.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.6f); s.effectDistance = new Vector2(2, -2); }
            return ui;
        }

        static void ShowText(UI ui, string title, string sub) { ui.title.text = title; ui.sub.text = sub; }

        void Play(AudioClip c, float vol)
        {
            if (c == null || _src == null) return;
            float sfx = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.sfxVolume : 1f;
            _src.PlayOneShot(c, vol * sfx);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Playing = false; _pending = false; LastShown = null; }
    }
}

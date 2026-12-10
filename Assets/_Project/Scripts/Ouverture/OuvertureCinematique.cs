using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PortesDeTunisie
{
    /// <summary>
    /// L'ouverture du jeu : « L'appel de la mémoire ». Première scène du jeu (index 0 des Build Settings), jouée une seule fois
    /// (nouvelle partie) puis passée directement. Noir ; le manuscrit à la bougie et le portrait d'Abou el Kacem Chebbi ;
    /// les plans filmés dans les vraies scènes (médina, patrimoine, Sidi Bou Saïd, Sahara) ; la porte qui s'ouvre sur la lumière ;
    /// le titre ; puis la médina de Tunis, où le voyageur reprend la main (<see cref="OuvertureArrivee"/>).
    /// Narration, musique et ambiance ont chacune leur source et leur volume. [Échap] passe l'ouverture.
    /// </summary>
    public class OuvertureCinematique : MonoBehaviour
    {
        public const string Vue = "ouverture";

        [Serializable] public class Cle { public Transform pose; public float temps; }
        [Serializable] public class Plan { public string nom; public VideoClip clip; public float debut, duree = 5f; [Tooltip("Fondu de passage par la page du manuscrit.")] public bool page; }
        [Serializable] public class Ligne
        {
            [TextArea(1, 4)] public string texte; public float debut, duree = 4f;
            [Tooltip("Passage de l'enregistrement joué pour cette phrase (secondes dans le clip). -1 = clip joué d'un bloc.")]
            public float voixDebut = -1f, voixFin = -1f;
        }
        [Serializable] public class Ambiance { public AudioClip clip; public float debut; [Range(0, 1)] public float volume = 0.5f; }

        [Header("Suite : la première scène jouable")]
        public string sceneSuivante = "Medina_01_MainStreet";
        public string phraseFr = "Tunis — la médina", phraseAr = "مدينة تونس";
        [Tooltip("Rejouer même si l'ouverture a déjà été vue (essais dans l'éditeur).")] public bool toujoursJouer;
        public UITheme theme;

        [Header("Caméra et décors")]
        public Camera cam;
        [Tooltip("Le manuscrit puis le portrait.")] public Cle[] cheminManuscrit;
        [Tooltip("L'approche lente de la porte finale.")] public Cle[] cheminPorte;
        public Light bougie; public float intensiteBougie = 1.2f;
        public Renderer flamme;

        [Header("Portrait d'Abou el Kacem Chebbi (Assets/_Project/Ouverture/Portrait)")]
        public Texture portrait;
        public Renderer portraitRendu;
        public GameObject cadrePortrait;

        [Header("Plans filmés dans les scènes du jeu (Assets/_Project/Ouverture/Plans)")]
        public Plan[] plans;
        public float fondu = 1.4f;
        public Texture parchemin;

        [Header("Porte finale")]
        public Transform[] vantaux;
        public Vector3[] axesVantaux;
        public float angleVantaux = 82f;
        public Light lumierePorte; public float intensitePorte = 30f;
        public Renderer voileLumiere;
        public float debutPorte = 91f, ouverturePorte = 111.5f, dureeOuverture = 5.5f, debutTitre = 118f, finTitre = 124.5f;

        [Header("Narration (Assets/_Project/Ouverture/Audio/Narration)")]
        public AudioClip narration;
        public AudioSource sourceNarration;
        public float debutNarration = 4f;
        [Range(0, 1)] public float volumeNarration = 1f;
        public Ligne[] lignes;

        [Header("Musique instrumentale (Assets/_Project/Ouverture/Audio/Musique)")]
        public AudioClip musique;
        public AudioSource sourceMusique;
        [Range(0, 1)] public float volumeMusique = 0.55f;
        [Tooltip("Volume relatif de la musique pendant que le narrateur parle.")]
        [Range(0, 1)] public float musiqueSousVoix = 0.45f;

        [Header("Ambiance et bruitages")]
        public AudioSource sourceAmbianceA, sourceAmbianceB, sourceBruitages;
        public Ambiance[] ambiances;
        [Range(0, 1)] public float volumeAmbiance = 0.8f;
        public AudioClip plume, souffle, grincement;

        [Header("Titre")]
        public string titre = "LES PORTES DE TUNISIE";
        public string titreAr = "أبواب تونس";
        public string sousTitre = "Une aventure à travers le temps et la mémoire";
        public string ligneSecondaire = "Chaque porte raconte une histoire. Chaque pas révèle un secret.";
        public Color lumiere = new(1f, 0.95f, 0.86f, 1f);

        // ---- état
        float _t0;
        bool _fini, _passe;
        Coroutine _seq;
        Canvas _canvas;
        CanvasGroup _ecran, _gSous, _gTitre, _gSousTitre, _gLigne2, _gPasser;
        RawImage[] _vues = new RawImage[2];
        VideoPlayer[] _lecteurs = new VideoPlayer[2];
        RenderTexture[] _rt = new RenderTexture[2];
        Image _noir, _clair, _page;
        Text _sous, _titre, _titreAr, _sousTitre, _ligne2;
        Quaternion[] _vantaux0;
        float _ambA, _ambB;

        float T => Time.time - _t0;
        static float Doux(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static SettingsRecord Reglages => SaveSystem.Data.settings ?? new SettingsRecord();

        // ---------------------------------------------------------------- démarrage
        void Awake()
        {
            if (!toujoursJouer && SaveSystem.Data.cinematicsSeen != null && SaveSystem.Data.cinematicsSeen.Contains(Vue))
            {
                // déjà vue : la partie reprend directement dans la médina
                _fini = true;
                enabled = false;
                SceneManager.LoadScene(sceneSuivante);
                return;
            }
            if (theme != null) UIFactory.Theme = theme;
            Cursor.visible = false;
            GameState.ResetLocks();
        }

        void Start()
        {
            if (_fini) return;
            Construire();
            if (portraitRendu != null)
            {
                if (portrait != null) portraitRendu.material.mainTexture = portrait;
                if (portrait != null && portraitRendu.material.HasProperty("_BaseMap")) portraitRendu.material.SetTexture("_BaseMap", portrait);
                if (portrait != null && portrait.height > 0)
                {
                    // l'image garde ses proportions dans le cadre (hauteur fixe)
                    var ls = portraitRendu.transform.localScale;
                    portraitRendu.transform.localScale = new Vector3(Mathf.Min(ls.y * portrait.width / (float)portrait.height, ls.y * 0.9f), ls.y, ls.z);
                }
            }
            if (cadrePortrait != null) cadrePortrait.SetActive(portrait != null);   // pas de faux portrait : sans image, le cadre n'apparaît pas
            if (portrait == null && cheminManuscrit != null && cheminManuscrit.Length >= 4)
            {
                // sans portrait, la caméra s'arrête sur le bureau (le manuscrit et la bougie) au lieu du cadre
                var fin = cheminManuscrit[cheminManuscrit.Length - 2];
                cheminManuscrit = new[] { cheminManuscrit[0], cheminManuscrit[1], new Cle { pose = fin.pose, temps = 21f } };
            }
            if (vantaux != null) { _vantaux0 = new Quaternion[vantaux.Length]; for (int i = 0; i < vantaux.Length; i++) if (vantaux[i]) _vantaux0[i] = vantaux[i].localRotation; }
            if (lumierePorte) lumierePorte.intensity = 0f;
            Array.Sort(plans ?? new Plan[0], (a, b) => a.debut.CompareTo(b.debut));
            Poser(cheminManuscrit, 0f);
            _t0 = Time.time;
            _seq = StartCoroutine(Sequence());
        }

        void Construire()
        {
            var go = new GameObject("Ouverture_Ecran", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder = 500;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var rt = (RectTransform)go.transform;

            // les plans filmés : deux écrans en fondu enchaîné
            var ecran = UIFactory.Rect("Plans", rt); UIFactory.Stretch(ecran);
            _ecran = ecran.gameObject.AddComponent<CanvasGroup>(); _ecran.alpha = 0f;
            for (int i = 0; i < 2; i++)
            {
                _rt[i] = new RenderTexture(1920, 1080, 0) { name = "RT_Ouverture_" + i };
                var ri = new GameObject("Plan_" + i, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                ri.transform.SetParent(ecran, false); UIFactory.Stretch(ri.rectTransform);
                ri.texture = _rt[i]; ri.color = new Color(1, 1, 1, 0); ri.raycastTarget = false;
                _vues[i] = ri;
                var vp = gameObject.AddComponent<VideoPlayer>();
                vp.playOnAwake = false; vp.isLooping = false; vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = _rt[i];
                vp.audioOutputMode = VideoAudioOutputMode.None; vp.skipOnDrop = true; vp.waitForFirstFrame = true;
                _lecteurs[i] = vp;
            }
            // la page du manuscrit, entre deux paysages
            _page = UIFactory.Image(rt, "Page", null, new Color(1, 1, 1, 0)); UIFactory.Stretch(_page.rectTransform);
            if (parchemin is Texture2D tp) _page.sprite = Sprite.Create(tp, new Rect(0, 0, tp.width, tp.height), new Vector2(0.5f, 0.5f));
            _page.raycastTarget = false;

            // sous-titres de la narration
            _sous = UIFactory.Label(rt, "SousTitres", "", 34, new Color(0.98f, 0.95f, 0.88f), TextAnchor.MiddleCenter, true);
            UIFactory.Place(_sous.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(1500, 150));
            _sous.lineSpacing = 1.1f;
            var o = _sous.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, 0.9f); o.effectDistance = new Vector2(2, -2);
            _sous.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.35f);
            _gSous = _sous.gameObject.AddComponent<CanvasGroup>(); _gSous.alpha = 0f;

            // la lumière de la porte, puis le titre, encre sur clarté
            _clair = UIFactory.Image(rt, "Lumiere", null, new Color(lumiere.r, lumiere.g, lumiere.b, 0)); UIFactory.Stretch(_clair.rectTransform, -10); _clair.raycastTarget = false;
            var encre = new Color(0.24f, 0.15f, 0.08f);
            _titreAr = UIFactory.Label(rt, "TitreAr", ArabicText.Fix(titreAr), 58, new Color(0.45f, 0.28f, 0.14f), TextAnchor.MiddleCenter);
            _titreAr.font = UIFactory.Arabic;
            UIFactory.Place(_titreAr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1600, 100));
            _titre = UIFactory.Label(rt, "Titre", titre, 104, encre, TextAnchor.MiddleCenter, false, FontStyle.Normal);
            UIFactory.Place(_titre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1800, 140));
            var filet = UIFactory.Image(_titre.rectTransform, "Filet", null, new Color(0.45f, 0.28f, 0.14f, 0.6f));
            UIFactory.Place(filet.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(520, 2));
            _sousTitre = UIFactory.Label(rt, "SousTitre", sousTitre, 40, new Color(0.32f, 0.21f, 0.11f), TextAnchor.MiddleCenter, true);
            UIFactory.Place(_sousTitre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1600, 70));
            _ligne2 = UIFactory.Label(rt, "Ligne2", ligneSecondaire, 28, new Color(0.4f, 0.28f, 0.16f), TextAnchor.MiddleCenter, true);
            UIFactory.Place(_ligne2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(1600, 60));
            _gTitre = Groupe(_titre, _titreAr); _gSousTitre = Groupe(_sousTitre); _gLigne2 = Groupe(_ligne2);

            _noir = UIFactory.Image(rt, "Noir", null, Color.black); UIFactory.Stretch(_noir.rectTransform, -10); _noir.raycastTarget = false;

            var passer = UIFactory.Label(rt, "Passer", "Échap  ·  passer l'ouverture", 22, new Color(0.95f, 0.9f, 0.8f, 0.85f), TextAnchor.LowerRight, true);
            UIFactory.Place(passer.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40, 26), new Vector2(600, 40));
            _gPasser = passer.gameObject.AddComponent<CanvasGroup>(); _gPasser.alpha = 0f;
        }

        static CanvasGroup Groupe(params Text[] textes)
        {
            CanvasGroup premier = null;
            foreach (var t in textes)
            {
                var g = t.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0f;
                premier ??= g;
                if (premier != g) t.transform.SetParent(premier.transform, true);
            }
            return premier;
        }

        // ---------------------------------------------------------------- la séquence
        IEnumerator Sequence()
        {
            float vol = Reglages.masterVolume;
            if (sourceMusique && musique) { sourceMusique.clip = musique; sourceMusique.loop = false; sourceMusique.volume = 0f; sourceMusique.Play(); }
            StartCoroutine(Narration());
            StartCoroutine(Ambiances());
            StartCoroutine(Plans());
            StartCoroutine(SousTitres());

            // 1. le noir, la brise, la plume ; le manuscrit sort de l'ombre
            Bruit(plume, 0.32f, 1.2f);
            while (T < 2.4f) yield return null;
            for (float t = 0; t < 3.2f; t += Time.deltaTime) { _noir.color = new Color(0, 0, 0, 1f - Doux(t / 3.2f)); yield return null; }
            _noir.color = Color.clear;

            // 2-5. le manuscrit et le portrait, puis les paysages (les plans couvrent le décor) ; la caméra 3D attend devant la porte
            while (T < debutPorte + 3f) yield return null;

            // 6. la porte
            while (T < ouverturePorte) yield return null;
            Bruit(grincement, 0.6f, 0.92f);
            Bruit(souffle, 0.25f, 0.8f);
            for (float t = 0; t < dureeOuverture; t += Time.deltaTime)
            {
                float u = Doux(t / dureeOuverture);
                for (int i = 0; vantaux != null && i < vantaux.Length; i++)
                    if (vantaux[i]) vantaux[i].localRotation = Quaternion.AngleAxis(angleVantaux * u, axesVantaux != null && i < axesVantaux.Length ? axesVantaux[i] : Vector3.up) * _vantaux0[i];
                if (lumierePorte) lumierePorte.intensity = intensitePorte * Doux(t / (dureeOuverture * 0.8f));
                if (voileLumiere && voileLumiere.material.HasProperty("_EmissionColor"))
                    voileLumiere.material.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.62f) * Mathf.Lerp(0.2f, 6f, u));
                if (t > dureeOuverture - 1.6f) _clair.color = new Color(lumiere.r, lumiere.g, lumiere.b, Doux((t - (dureeOuverture - 1.6f)) / 1.6f) * 0.92f);
                yield return null;
            }
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { _clair.color = new Color(lumiere.r, lumiere.g, lumiere.b, Mathf.Lerp(0.92f, 1f, t / 0.8f)); yield return null; }
            _clair.color = lumiere;

            // 7. le titre, sur la lumière de la porte
            while (T < debutTitre) yield return null;
            StartCoroutine(Apparaitre(_gTitre, 0f, 2.2f));
            StartCoroutine(Apparaitre(_gSousTitre, 1.3f, 1.8f));
            StartCoroutine(Apparaitre(_gLigne2, 2.4f, 1.8f));
            while (T < finTitre) yield return null;
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                float a = 1f - Doux(t / 1.3f);
                _gTitre.alpha = _gSousTitre.alpha = _gLigne2.alpha = a;
                yield return null;
            }
            _gTitre.alpha = _gSousTitre.alpha = _gLigne2.alpha = 0f;
            Entrer();
        }

        IEnumerator Apparaitre(CanvasGroup g, float attente, float d)
        {
            for (float t = 0; t < attente; t += Time.deltaTime) yield return null;
            var r = g.transform as RectTransform; Vector3 s0 = r.localScale;
            for (float t = 0; t < d; t += Time.deltaTime) { float u = Doux(t / d); g.alpha = u; r.localScale = s0 * Mathf.Lerp(0.97f, 1f, u); yield return null; }
            g.alpha = 1f; r.localScale = s0;
        }

        IEnumerator Narration()
        {
            while (T < debutNarration) yield return null;
            if (!sourceNarration || !narration) yield break;
            sourceNarration.clip = narration; sourceNarration.loop = false;
            sourceNarration.volume = volumeNarration * Reglages.masterVolume;
            bool decoupe = lignes != null && Array.Exists(lignes, l => l.voixDebut >= 0f);
            if (!decoupe) { sourceNarration.Play(); yield break; }
            // chaque phrase de l'enregistrement part au moment de son image
            foreach (var l in lignes)
            {
                if (l.voixDebut < 0f) continue;
                while (T < l.debut) yield return null;
                sourceNarration.Stop();
                sourceNarration.time = Mathf.Clamp(l.voixDebut, 0f, narration.length - 0.05f);
                sourceNarration.Play();
                float fin = l.voixFin > l.voixDebut ? l.voixFin : narration.length;
                while (sourceNarration.isPlaying && sourceNarration.time < fin) yield return null;
                sourceNarration.Stop();
            }
        }

        bool Parle()
        {
            if (sourceNarration && narration) return sourceNarration.isPlaying;
            float t = T;
            foreach (var l in lignes ?? new Ligne[0]) if (t >= l.debut - 0.3f && t <= l.debut + l.duree + 0.3f) return true;
            return false;
        }

        IEnumerator SousTitres()
        {
            if (lignes == null) yield break;
            bool montrer = Reglages.subtitles || narration == null;
            foreach (var l in lignes)
            {
                while (T < l.debut) yield return null;
                if (!montrer) continue;
                _sous.text = l.texte;
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { _gSous.alpha = t / 0.6f; yield return null; }
                _gSous.alpha = 1f;
                while (T < l.debut + l.duree) yield return null;
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { _gSous.alpha = 1f - t / 0.6f; yield return null; }
                _gSous.alpha = 0f;
            }
        }

        IEnumerator Plans()
        {
            if (plans == null || plans.Length == 0) yield break;
            int courant = -1;
            for (int i = 0; i < plans.Length; i++)
            {
                var p = plans[i];
                int k = i % 2;
                var vp = _lecteurs[k];
                while (T < p.debut - 2.5f) yield return null;
                if (p.clip != null) { vp.clip = p.clip; vp.Prepare(); }
                while (T < p.debut) yield return null;
                if (p.clip != null) vp.Play();
                _vues[k].transform.SetAsLastSibling();
                if (i == 0) StartCoroutine(Fondre(_ecran, 1f, fondu * 1.4f));
                if (p.page) { StartCoroutine(Page()); Bruit(souffle, 0.18f, 1.1f); }
                for (float t = 0; t < fondu; t += Time.deltaTime) { _vues[k].color = new Color(1, 1, 1, Doux(t / fondu)); yield return null; }
                _vues[k].color = Color.white;
                if (courant >= 0) { _lecteurs[courant].Stop(); _vues[courant].color = new Color(1, 1, 1, 0); }
                courant = k;
            }
            // retour au décor : la porte
            while (T < debutPorte) yield return null;
            Bruit(souffle, 0.2f, 0.9f);
            yield return Fondre(_ecran, 0f, 2.6f);
            foreach (var vp in _lecteurs) vp.Stop();
        }

        IEnumerator Page()
        {
            float d = fondu * 1.3f;
            for (float t = 0; t < d; t += Time.deltaTime) { _page.color = new Color(1, 0.97f, 0.9f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / d)) * 0.38f); yield return null; }
            _page.color = new Color(1, 1, 1, 0);
        }

        static IEnumerator Fondre(CanvasGroup g, float cible, float d)
        {
            float a0 = g.alpha;
            for (float t = 0; t < d; t += Time.deltaTime) { g.alpha = Mathf.Lerp(a0, cible, Doux(t / d)); yield return null; }
            g.alpha = cible;
        }

        IEnumerator Ambiances()
        {
            if (ambiances == null) yield break;
            bool a = true;
            foreach (var amb in ambiances)
            {
                while (T < amb.debut) yield return null;
                var s = a ? sourceAmbianceA : sourceAmbianceB;
                if (s == null || amb.clip == null) continue;
                s.clip = amb.clip; s.loop = true; s.volume = 0f; s.Play();
                if (a) _ambA = amb.volume; else _ambB = amb.volume;
                if (a) _ambB = 0f; else _ambA = 0f;   // l'autre s'efface
                a = !a;
            }
        }

        void Bruit(AudioClip c, float vol, float pitch)
        {
            if (c == null || sourceBruitages == null) return;
            sourceBruitages.pitch = pitch;
            sourceBruitages.PlayOneShot(c, vol * Reglages.sfxVolume * Reglages.masterVolume);
        }

        // ---------------------------------------------------------------- chaque image : caméra, bougie, volumes, [Échap]
        void Update()
        {
            if (_fini || _canvas == null) return;
            float t = T;
            if (t < debutPorte - 2f) Poser(cheminManuscrit, t); else Poser(cheminPorte, t);
            if (bougie) bougie.intensity = intensiteBougie * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 3.1f, 0.3f) + 0.04f * Mathf.Sin(Time.time * 17f));
            if (flamme) flamme.transform.localScale = new Vector3(0.014f, 0.03f * (1f + 0.15f * Mathf.PerlinNoise(Time.time * 4f, 1.7f)), 0.014f);

            var r = Reglages;
            if (sourceMusique && sourceMusique.isPlaying)
            {
                float env = Doux((t - 1.5f) / 5f);                                            // entrée discrète
                env *= Mathf.Lerp(1f, 1.15f, Doux((t - (ouverturePorte - 7f)) / 8f));        // montée douce vers la porte (le morceau monte déjà)
                env *= 1f - Doux((t - (ouverturePorte + dureeOuverture - 1.2f)) / 1.1f) * (1f - Doux((t - (debutTitre + 0.6f)) / 2f) * 0.6f);   // le silence, puis le titre
                env *= 1f - Doux((t - finTitre) / 2.5f);                                       // la médina
                float duck = Parle() && t < ouverturePorte + 1f ? musiqueSousVoix : 1f;
                float cible = Mathf.Clamp01(volumeMusique * env * duck) * r.musicVolume * r.masterVolume;
                sourceMusique.volume = Mathf.MoveTowards(sourceMusique.volume, cible, Time.deltaTime * 0.6f);
            }
            float amb = volumeAmbiance * r.ambienceVolume * r.masterVolume * (1f - Doux((t - finTitre) / 2.5f) * 0.5f);
            if (sourceAmbianceA) sourceAmbianceA.volume = Mathf.MoveTowards(sourceAmbianceA.volume, _ambA * amb, Time.deltaTime * 0.25f);
            if (sourceAmbianceB) sourceAmbianceB.volume = Mathf.MoveTowards(sourceAmbianceB.volume, _ambB * amb, Time.deltaTime * 0.25f);
            if (sourceNarration && sourceNarration.isPlaying) sourceNarration.volume = volumeNarration * r.masterVolume;

            _gPasser.alpha = Mathf.MoveTowards(_gPasser.alpha, t > 3f && t < debutTitre ? 0.8f : 0f, Time.deltaTime);
            if (!_passe && t > 0.5f && DemandePasser()) StartCoroutine(Passer());
        }

        static bool DemandePasser()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && (g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame));
        }

        void Poser(Cle[] chemin, float t)
        {
            if (cam == null || chemin == null || chemin.Length == 0) return;
            int i = 0;
            while (i < chemin.Length - 1 && t > chemin[i + 1].temps) i++;
            var a = chemin[i]; var b = chemin[Mathf.Min(i + 1, chemin.Length - 1)];
            if (a.pose == null || b.pose == null) return;
            float u = b.temps > a.temps ? Doux((t - a.temps) / (b.temps - a.temps)) : 1f;
            if (t <= chemin[0].temps) u = 0f;
            cam.transform.SetPositionAndRotation(Vector3.Lerp(a.pose.position, b.pose.position, u), Quaternion.Slerp(a.pose.rotation, b.pose.rotation, u));
        }

        // ---------------------------------------------------------------- [Échap] et l'entrée dans la médina
        IEnumerator Passer()
        {
            _passe = true;
            if (_seq != null) StopCoroutine(_seq);
            float a0 = _clair.color.a;
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                float u = Doux(t / 0.9f);
                _clair.color = new Color(lumiere.r, lumiere.g, lumiere.b, Mathf.Lerp(a0, 1f, u));
                _gSous.alpha *= 1f - u; _gPasser.alpha = 0f;
                foreach (var s in new[] { sourceMusique, sourceNarration, sourceAmbianceA, sourceAmbianceB }) if (s) s.volume *= 1f - u;
                yield return null;
            }
            Entrer();
        }

#if UNITY_EDITOR
        void PasserTest() { if (!_passe) StartCoroutine(Passer()); }   // banc de test : [Échap] simulé
#endif

        void Entrer()
        {
            if (_fini) return;
            _fini = true;
            SaveSystem.AddUnique(SaveSystem.Data.cinematicsSeen, Vue);
            SaveSystem.Save();
            foreach (var s in new[] { sourceNarration, sourceAmbianceA, sourceAmbianceB }) if (s) StartCoroutine(Eteindre(s, 2.5f));
            if (sourceMusique) StartCoroutine(Eteindre(sourceMusique, 3f));
            OuvertureArrivee.Preparer(sceneSuivante);
            SceneLoader.Load(sceneSuivante, phraseFr, phraseAr, null, lumiere, _ => SceneManager.LoadScene(sceneSuivante));
        }

        static IEnumerator Eteindre(AudioSource s, float d)
        {
            float v = s.volume;
            for (float t = 0; t < d && s != null; t += Time.unscaledDeltaTime) { s.volume = v * (1f - t / d); yield return null; }
            if (s != null) s.Stop();
        }

        void OnDestroy()
        {
            foreach (var r in _rt) if (r != null) r.Release();
            Cursor.visible = true;
        }
    }
}

using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Le coffre du trésor et sa cinématique (une seule fois). Quand le voyageur arrive au creux des deux dunes après le dernier
    /// signe : bandes de cinéma, il s'avance jusqu'au coffre ; gros plan sur la serrure, le moraillon se relève ; le couvercle
    /// s'ouvre lentement sur une lumière chaude ; le drapeau, plié au fond, s'élève, se déplie et prend le vent ; plan de
    /// majesté, le texte puis le titre ; fondu, le drapeau est planté sur sa hampe, le voyageur reprend la main.
    /// Mêmes outils que les portes : CameraDirector (plans fixes animés), GameState (verrou), PlayerMotor (marche imposée).
    /// </summary>
    public class CinematiqueTresor : MonoBehaviour
    {
        [Header("Coffre")]
        public Transform couvercle;
        public Transform moraillon;
        public Transform serrure;
        [Tooltip("Monde : l'arête des charnières, orientée vers la droite de qui fait face au coffre.")]
        public Vector3 axeCharniere = Vector3.right;
        public float angleCouvercle = 105f, angleMoraillon = 115f;
        public Light lumiereInterieure, lumiereDoree;
        public float intensiteInterieure = 3.5f, intensiteDoree = 7f;

        [Header("Drapeau")]
        public DrapeauTunisien drapeau;
        public Transform drapeauRepos, drapeauVol, drapeauHampe;
        public GameObject hampe;                                         // le mât du sommet du Grand Erg
        [Header("Le mât du Grand Erg : le voyageur y hisse le drapeau (drapeauHampe = chariot qui monte le long du mât)")]
        public float chariotBas = 1.25f, chariotHaut = 5.05f;
        public Transform poseHisser, poulie;
        public LineRenderer drisse;
        public HisserDrapeau interactionMat;
        public Light lumiereMat; public float intensiteMat = 4f;
        public CinemachineCamera camHisseVoyageur, camHisseDrapeau, camRecul;
        public Transform finRecul;
        [Header("Hymne national « حماة الحمى » : démarre quand le drapeau atteint le haut du mât, joué jusqu'au bout")]
        public AudioClip hymne;
        public AudioSource voixHymne;
        [Range(0f, 1f)] public float volumeHymne = 1f;
        public string titreAr = "تونس، كنزنا الأبدي";
        public bool DrapeauLeve => SaveSystem.Data.flags.Contains(ChasseAuTresor.DrapeauHisse);
        public bool PeutHisser => !EnCours && ChasseAuTresor.Instance != null && ChasseAuTresor.Instance.TresorTrouve && !DrapeauLeve && !GameState.GameplayLocked;

        [Header("Voyageur")]
        public Transform poseJoueur, poseFin;
        public float rayonDeclenchement = 11f;

        [Header("Plans")]
        public CinemachineCamera camApproche, camVoyageur, camSerrure, camCouvercle, camInterieur, camEnvol, camMajeste, camFinale;
        public Transform finApproche, finMajeste;

        [Header("Sons")]
        public AudioSource musique, sons;
        [Header("Extrait « كيف نشفى من حب تونس » : démarre quand le drapeau commence à se déplier, joué jusqu'au bout")]
        public AudioClip extrait;
        public AudioSource voix;
        [Range(0f, 1f)] public float volumeExtrait = 1f;
        [Tooltip("Volume de la musique d'accompagnement pendant l'extrait (elle s'efface sous la voix, puis revient).")]
        [Range(0f, 1f)] public float musiqueSousExtrait = 0.08f;
        public AudioClip cle, loquet, grincement, choc, souffle, tintement;

        [Header("Texte final")]
        [TextArea(6, 14)] public string texte;
        public string titre = "LA TUNISIE, NOTRE TRÉSOR.";
        public string messageAvant = "Un coffre ancien, à demi pris dans le sable. Son moraillon est scellé… Les signes gravés du désert mènent peut-être jusqu'ici.";

        public static bool EnCours { get; private set; }
        bool _fait, _avertir;
        Quaternion _couv0, _mor0;
        Vector3 _couvPos0;
        bool _pret;

        void Awake() => Preparer();

        void Preparer()
        {
            if (_pret) return; _pret = true;
            if (couvercle) { _couv0 = couvercle.rotation; _couvPos0 = couvercle.position; }
            if (moraillon) _mor0 = moraillon.rotation;   // couvercle fermé
            if (lumiereMat) { lumiereMat.intensity = 0; lumiereMat.enabled = false; }
            if (drisse) drisse.positionCount = 0;
            if (lumiereInterieure) { lumiereInterieure.intensity = 0; lumiereInterieure.enabled = false; }
            if (lumiereDoree) { lumiereDoree.intensity = 0; lumiereDoree.enabled = false; }
        }

        void Start()
        {
            if (drapeau && !_fait) { drapeau.deplie = 0f; drapeau.vent = 0f; drapeau.gameObject.SetActive(true); drapeau.Forcer(); PoserDrapeau(drapeauRepos.position, drapeauRepos.rotation); drapeau.gameObject.SetActive(false); }
        }

        /// <summary>Le moraillon tourne autour de l'axe des charnières (couvercle encore fermé).</summary>
        void RotMoraillon(float u) => moraillon.rotation = Quaternion.AngleAxis(-angleMoraillon * u, axeCharniere) * _mor0;

        void Update()
        {
            if (_fait || EnCours) return;
            var chasse = ChasseAuTresor.Instance; if (chasse == null) return;
            var m = FindAnyObjectByType<PlayerMotor>(); if (m == null) return;
            var d = m.transform.position - transform.position; d.y = 0;
            if (d.magnitude > rayonDeclenchement) { if (d.magnitude > rayonDeclenchement + 8f) _avertir = true; return; }
            if (chasse.TresorTrouve) { _fait = true; return; }
            if (!chasse.CoffrePret)
            {
                if (_avertir || !_dejaAverti) { _avertir = false; _dejaAverti = true; var toast = FindAnyObjectByType<ToastView>(); if (toast != null) toast.Enqueue("UN COFFRE DANS LE SABLE", messageAvant); }
                return;
            }
            if (GameState.GameplayLocked || ArrivalPoint.Playing || SceneLoader.Loading) return;
            _fait = true;
            StartCoroutine(Sequence(m));
        }
        bool _dejaAverti;

        // ---------------------------------------------------------------- état final (rechargement après la découverte)
        public void EtatFinal()
        {
            Preparer();
            _fait = true;
            if (moraillon) RotMoraillon(1f);
            if (couvercle) RotCouvercle(1f);
            if (DrapeauLeve) PlacerAuMat(1f);                                   // le drapeau flotte au sommet du Grand Erg
            else if (drapeau) drapeau.gameObject.SetActive(false);              // recueilli : le voyageur le porte
            if (lumiereInterieure) { lumiereInterieure.enabled = true; lumiereInterieure.intensity = intensiteInterieure * 0.25f; }
        }

        /// <summary>Le drapeau sur son chariot, à la hauteur u (0 : au pied du mât, 1 : en haut).</summary>
        void PlacerAuMat(float u)
        {
            if (!drapeau || !drapeauHampe) return;
            drapeau.gameObject.SetActive(true);
            if (drapeau.transform.parent != drapeauHampe)
            {
                drapeau.transform.SetParent(drapeauHampe, false);
                drapeau.transform.localPosition = Vector3.zero; drapeau.transform.localRotation = Quaternion.identity; drapeau.transform.localScale = Vector3.one;
            }
            var p = drapeauHampe.localPosition; p.y = Mathf.Lerp(chariotBas, chariotHaut, u); drapeauHampe.localPosition = p;
            if (u >= 1f)
            {
                drapeau.deplie = 1f; drapeau.vent = 1f;
                if (lumiereMat) { lumiereMat.enabled = true; lumiereMat.intensity = intensiteMat * 0.45f; }
                if (interactionMat) interactionMat.enabled = false;
                MajDrisse(null);
            }
        }

        Vector3 HautDuDrapeau => drapeauHampe.position + Vector3.up * (drapeau.longueur / 3f) * drapeauHampe.lossyScale.y;

        /// <summary>La drisse : des mains du voyageur (ou du taquet) à la poulie, puis jusqu'au drapeau.</summary>
        void MajDrisse(Transform joueur)
        {
            if (!drisse || !hampe || !poulie) return;
            var pied = hampe.transform.position;
            var taquet = pied + Vector3.up * 1.1f + (poseHisser ? (poseHisser.position - pied).normalized * 0.06f : Vector3.zero);
            drisse.positionCount = 4;
            drisse.SetPosition(0, joueur != null ? joueur.position + Vector3.up * 1.32f + (pied - joueur.position).normalized * 0.32f : taquet);
            drisse.SetPosition(1, joueur != null ? taquet + Vector3.up * 0.4f : taquet);
            drisse.SetPosition(2, poulie.position);
            drisse.SetPosition(3, HautDuDrapeau);
        }

        // ---------------------------------------------------------------- le lever du drapeau au sommet du Grand Erg
        bool _hisse, _hymneLance;

        /// <summary>Appelé par l'interaction du mât ([E]) : une seule fois.</summary>
        public void Hisser()
        {
            if (_hisse || !PeutHisser) return;
            var m = FindAnyObjectByType<PlayerMotor>(); if (m == null) return;
            _hisse = true;
            StartCoroutine(SequenceMat(m));
        }

        void LancerHymne()
        {
            if (_hymneLance) return;
            _hymneLance = true;
            if (hymne == null || voixHymne == null || voixHymne.isPlaying) return;
            voixHymne.clip = hymne; voixHymne.loop = false; voixHymne.spatialBlend = 0f;
            float vol = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.musicVolume : 1f;
            voixHymne.volume = volumeHymne * Mathf.Max(vol, 0.6f);
            voixHymne.Play();
        }

        IEnumerator SequenceMat(PlayerMotor motor)
        {
            EnCours = true;
            GameState.Lock();
            motor.SetExternalControl(true, true);
            var anim = motor.GetComponentInChildren<PlayerProceduralAnimator>();
            var dir = CameraDirector.Instance;
            var carteUI = GameObject.Find("CarteDuDesert_UI"); if (carteUI) carteUI.SetActive(false);
            var ui = new Ecran(transform);
            CinemachineCamera actuelle = null;
            void Plan(CinemachineCamera c) { if (dir == null || c == null) return; dir.PushOverride(c); if (actuelle != null) dir.PopOverride(actuelle); actuelle = c; }
            Vector3 CentreDrapeau() => drapeau.transform.position + drapeau.transform.rotation * Vector3.Scale(drapeau.GetComponent<MeshFilter>().sharedMesh.bounds.center, drapeau.transform.lossyScale);

            // 1. le voyageur s'avance au pied du mât, sort le drapeau plié et l'attache à la drisse
            Plan(camHisseVoyageur);
            yield return ui.Bandes(1f, 0.9f);
            if (poseHisser) yield return Marcher(motor, poseHisser.position, 1.2f, 6f);
            motor.FaceTowards(hampe.transform.position, 300f);
            yield return Attendre(0.7f);
            PlacerAuMat(0f);
            drapeau.deplie = 0.1f; drapeau.vent = 0f; drapeau.Forcer();
            if (lumiereMat) { lumiereMat.enabled = true; lumiereMat.intensity = 0f; }
            if (anim) anim.reachPose = 1f;
            Jouer(loquet, 1.25f, 0.55f);
            MajDrisse(motor.transform);
            yield return Attendre(1.6f);

            // 2. il hisse : le drapeau monte le long du mât, se déplie et prend le vent
            const float duree = 11.5f;
            for (float t = 0; t < duree; t += Time.deltaTime)
            {
                float u = Doux(t / duree);
                var p = drapeauHampe.localPosition; p.y = Mathf.Lerp(chariotBas, chariotHaut, u); drapeauHampe.localPosition = p;
                drapeau.deplie = Mathf.Lerp(0.1f, 1f, Doux((t - 1.2f) / 8.5f));
                drapeau.vent = Mathf.Lerp(0.05f, 1f, Doux((t - 2.5f) / 8f));
                if (anim) anim.reachPose = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 2.3f));      // il tire sur la drisse, main après main
                if (lumiereMat) lumiereMat.intensity = intensiteMat * u;
                MajDrisse(motor.transform);
                if (t > 4.8f && actuelle != camHisseDrapeau) Plan(camHisseDrapeau);
                if (actuelle == camHisseDrapeau)
                {
                    var ct = camHisseDrapeau.transform;
                    ct.rotation = Quaternion.Slerp(ct.rotation, Quaternion.LookRotation(CentreDrapeau() - ct.position), Time.deltaTime * 2.5f);
                }
                yield return null;
            }
            PlacerAuMat(1f);
            if (anim) anim.reachPose = 0f;

            // 3. le drapeau est en haut : l'hymne ; le lever est consigné (sauvegarde)
            LancerHymne();
            ChasseAuTresor.Instance?.HisserAuSommet();
            yield return Attendre(1.2f);
            motor.FaceTowards(CentreDrapeau(), 90f);

            // 4. la caméra recule et s'élève : le drapeau au-dessus de l'immensité des dunes ; le titre
            Plan(camRecul);
            Vector3 r0 = camRecul.transform.position;
            const float recul = 36f;
            StartCoroutine(ui.TitreDouble(titreAr, titre, 10f));
            for (float t = 0; t < recul; t += Time.deltaTime)
            {
                float u = Doux(t / recul);
                var pos = Vector3.Lerp(r0, finRecul.position, u);
                var cible = Vector3.Lerp(CentreDrapeau(), finRecul.position + finRecul.forward * 30f, u);
                camRecul.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(cible - pos));
                yield return null;
            }
            yield return Attendre(3f);
            yield return ui.EffacerTitre(2f);
            yield return ui.Bandes(0f, 1.4f);
            if (actuelle != null && dir != null) dir.PopOverride(actuelle);
            yield return Attendre(0.8f);
            motor.SetExternalVelocity(Vector3.zero);
            motor.SetExternalControl(false);
            GameState.Unlock();
            if (carteUI) carteUI.SetActive(true);
            ui.Detruire();
            EnCours = false;
            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null) toast.Enqueue("LE DRAPEAU FLOTTE SUR LE GRAND ERG", "Le dernier hommage est accompli.  ·  [J] carnet");
            // l'hymne continue jusqu'à sa fin : rien ne l'arrête ici
        }

        void RotCouvercle(float u)
        {
            // rotation autour de l'arête des charnières (monde), indépendante des axes d'import
            var q = Quaternion.AngleAxis(-angleCouvercle * u, axeCharniere);
            couvercle.SetPositionAndRotation(_couvPos0, q * _couv0);
        }

        void PoserDrapeau(Vector3 centre, Quaternion rot)
        {
            var mf = drapeau.GetComponent<MeshFilter>();
            var c = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
            drapeau.transform.SetPositionAndRotation(centre - rot * c, rot);
        }

        static float Doux(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ---------------------------------------------------------------- la cinématique
        IEnumerator Sequence(PlayerMotor motor)
        {
            EnCours = true;
            GameState.Lock();
            motor.SetExternalControl(true, true);
            var anim = motor.GetComponentInChildren<PlayerProceduralAnimator>();
            var dir = CameraDirector.Instance;
            var carteUI = GameObject.Find("CarteDuDesert_UI"); if (carteUI) carteUI.SetActive(false);
            var ui = new Ecran(transform);
            if (musique) { musique.volume = 0.9f; musique.Play(); }
            float t0 = Time.time;
            float T() => Time.time - t0;
            CinemachineCamera actuelle = null;
            void Plan(CinemachineCamera c) { if (dir == null || c == null) return; dir.PushOverride(c); if (actuelle != null) dir.PopOverride(actuelle); actuelle = c; }

            // 1. l'approche : plan large qui glisse, le voyageur s'avance jusqu'au coffre
            yield return ui.Bandes(1f, 0.9f);
            Vector3 a0 = camApproche.transform.position; Quaternion ar0 = camApproche.transform.rotation;
            Plan(camApproche);
            var marche = StartCoroutine(Marcher(motor, poseJoueur.position, 1.35f, 9f));
            while (T() < 6.5f)
            {
                float u = Doux(T() / 6.5f);
                camApproche.transform.SetPositionAndRotation(Vector3.Lerp(a0, finApproche.position, u), Quaternion.Slerp(ar0, finApproche.rotation, u));
                yield return null;
            }
            // 2. plus près : le voyageur arrive devant le coffre
            Plan(camVoyageur);
            yield return marche;
            motor.SetExternalVelocity(Vector3.zero);
            var vise = serrure.position; vise.y = motor.transform.position.y;
            motor.FaceTowards(vise);
            while (T() < 10.5f) yield return null;

            // 3. la serrure : la main se tend, la clé du désert ouvre le moraillon
            Plan(camSerrure);
            yield return Attendre(0.9f);
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { if (anim) anim.reachPose = t / 0.6f; yield return null; }
            Jouer(cle, 1f, 0.9f);
            yield return Attendre(0.8f);
            Jouer(loquet, 0.95f, 1f);
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                float u = Doux(t / 0.9f);
                RotMoraillon(u);
                yield return null;
            }
            Jouer(choc, 1.6f, 0.35f);
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { if (anim) anim.reachPose = 1f - t / 0.5f; yield return null; }
            if (anim) anim.reachPose = 0f;
            while (T() < 14.5f) yield return null;

            // 4. le couvercle se lève : un à-coup, puis un mouvement lent ; la lumière monte de l'intérieur
            Plan(camCouvercle);
            yield return Attendre(0.8f);
            Jouer(grincement, 0.8f, 0.9f);
            if (lumiereInterieure) lumiereInterieure.enabled = true;
            if (lumiereDoree) lumiereDoree.enabled = true;
            drapeau.gameObject.SetActive(true);
            PoserDrapeau(drapeauRepos.position, drapeauRepos.rotation);
            const float dureeCouv = 4.8f;
            for (float t = 0; t < dureeCouv; t += Time.deltaTime)
            {
                float u = t / dureeCouv;
                float a = u < 0.1f ? Doux(u / 0.1f) * 0.06f : Mathf.Lerp(0.06f, 1f, Doux((u - 0.1f) / 0.9f));
                RotCouvercle(a);
                if (lumiereInterieure) lumiereInterieure.intensity = intensiteInterieure * Doux(u * 1.3f);
                if (lumiereDoree) lumiereDoree.intensity = intensiteDoree * 0.45f * Doux(u);
                yield return null;
            }
            RotCouvercle(1f);
            Jouer(choc, 0.7f, 0.4f);
            while (T() < 21f) yield return null;

            // 5. dans le coffre : le drapeau plié, posé sur le velours
            Plan(camInterieur);
            yield return Attendre(2.6f);
            Jouer(souffle, 0.9f, 0.9f);
            while (T() < 24.5f) yield return null;

            // 6. il s'élève, se déplie, prend le vent
            Plan(camEnvol);
            Jouer(tintement, 0.8f, 0.6f);
            Vector3 p0 = drapeauRepos.position; Quaternion r0 = drapeauRepos.rotation;
            float debut = T();
            while (T() < debut + 13.5f)
            {
                float k = T() - debut;
                float m = Doux(k / 5.5f);                                // montée et redressement
                var centre = Vector3.Lerp(p0, drapeauVol.position, m) + Vector3.up * Mathf.Sin(m * Mathf.PI) * 0.12f;
                var rot = Quaternion.Slerp(r0, drapeauVol.rotation, Doux(k / 5.0f));
                if (k >= 4.0f && !_extraitLance) LancerExtrait();          // le drapeau commence à se déplier
                drapeau.deplie = Doux((k - 4.0f) / 6.5f);
                drapeau.vent = Mathf.Lerp(0.15f, 1f, Doux((k - 7.5f) / 6f));
                PoserDrapeau(centre, rot);
                if (lumiereDoree) lumiereDoree.intensity = intensiteDoree * Mathf.Lerp(0.45f, 1f, Doux((k - 3f) / 7f));
                if (lumiereInterieure) lumiereInterieure.intensity = intensiteInterieure * Mathf.Lerp(1f, 0.45f, Doux((k - 6f) / 6f));
                // la caméra suit le drapeau qui monte
                var cible = drapeau.transform.position + drapeau.transform.rotation * drapeau.GetComponent<MeshFilter>().sharedMesh.bounds.center;
                camEnvol.transform.rotation = Quaternion.Slerp(camEnvol.transform.rotation, Quaternion.LookRotation(cible - camEnvol.transform.position), Time.deltaTime * 2.2f);
                yield return null;
            }
            drapeau.deplie = 1f; drapeau.vent = 1f;

            // 7. majesté : plan bas, lente orbite ; le texte, puis le titre
            Vector3 m0 = camMajeste.transform.position; Quaternion mr0 = camMajeste.transform.rotation;
            Plan(camMajeste);
            float dm = T();
            const float dureeMaj = 36f;
            var lignes = texte.Split('\n');
            StartCoroutine(ui.Poeme(lignes, 2.0f, 3.6f, 25f));
            while (T() < dm + dureeMaj)
            {
                float u = Doux((T() - dm) / dureeMaj);
                camMajeste.transform.SetPositionAndRotation(Vector3.Lerp(m0, finMajeste.position, u), Quaternion.Slerp(mr0, finMajeste.rotation, u));
                yield return null;
            }

            // 8. fondu : le drapeau est planté ; le trésor est consigné ; le voyageur reprend la main
            yield return ui.Noir(1f, 1.4f);
            if (drapeau) drapeau.gameObject.SetActive(false);                    // le voyageur a recueilli le drapeau, plié avec soin
            if (lumiereDoree) lumiereDoree.intensity = intensiteDoree * 0.35f;
            if (lumiereInterieure) lumiereInterieure.intensity = intensiteInterieure * 0.25f;
            Teleporter(motor, poseFin);
            Plan(camFinale);
            ChasseAuTresor.Instance?.TresorDecouvert();
            yield return Attendre(0.6f);
            yield return ui.Noir(0f, 1.8f);
            yield return Attendre(3.2f);
            if (musique) StartCoroutine(Baisser(musique, 6f));
            yield return ui.Bandes(0f, 1.2f);
            if (actuelle != null && dir != null) dir.PopOverride(actuelle);
            yield return Attendre(1.2f);
            if (lumiereDoree) StartCoroutine(Eteindre(lumiereDoree, 4f));
            motor.SetExternalVelocity(Vector3.zero);
            motor.SetExternalControl(false);
            GameState.Unlock();
            if (carteUI) carteUI.SetActive(true);
            ui.Detruire();
            EnCours = false;
            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null)
            {
                toast.Enqueue("DRAPEAU TUNISIEN RECUEILLI  ·  [J] CARNET", "Le drapeau rejoint vos objets précieux.");
                toast.Enqueue("NOUVEL OBJECTIF  ·  [M] CARTE", ChasseAuTresor.Instance != null ? ChasseAuTresor.Instance.ObjectifActuel : "");
            }
        }

        bool _extraitLance;

        /// <summary>L'extrait accompagne le drapeau qui se déplie ; jamais deux fois, jamais coupé par la fin de la séquence.</summary>
        void LancerExtrait()
        {
            _extraitLance = true;
            if (extrait == null || voix == null || voix.isPlaying) return;
            voix.clip = extrait; voix.loop = false; voix.spatialBlend = 0f;
            float vol = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.musicVolume : 1f;
            voix.volume = volumeExtrait * vol;
            voix.Play();
            if (musique && musique.isPlaying) StartCoroutine(MusiqueSousExtrait());
        }

        IEnumerator MusiqueSousExtrait()
        {
            float v0 = musique.volume;
            yield return Volume(musique, musiqueSousExtrait, 1.5f);
            while (voix.isPlaying && voix.time < extrait.length - 2.5f) yield return null;
            if (musique && musique.isPlaying) yield return Volume(musique, v0, 3f);
        }

        static IEnumerator Volume(AudioSource a, float cible, float duree)
        {
            float v0 = a.volume;
            for (float t = 0; t < duree && a != null; t += Time.unscaledDeltaTime) { a.volume = Mathf.Lerp(v0, cible, t / duree); yield return null; }
            if (a != null) a.volume = cible;
        }

        static IEnumerator Attendre(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        static IEnumerator Marcher(PlayerMotor motor, Vector3 cible, float vitesse, float limite)
        {
            for (float t = 0; t < limite; t += Time.deltaTime)
            {
                Vector3 d = cible - motor.transform.position; d.y = 0;
                if (d.magnitude < 0.08f) break;
                motor.SetExternalVelocity(d.normalized * Mathf.Min(vitesse, d.magnitude * 2.5f + 0.15f));
                yield return null;
            }
            motor.SetExternalVelocity(Vector3.zero);
        }

        static void Teleporter(PlayerMotor motor, Transform pose)
        {
            var cc = motor.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            motor.transform.SetPositionAndRotation(pose.position, pose.rotation);
            motor.ResetMotion();
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }

        IEnumerator Baisser(AudioSource s, float d) { float v = s.volume; for (float t = 0; t < d; t += Time.deltaTime) { s.volume = v * (1 - t / d); yield return null; } s.Stop(); }
        static IEnumerator Eteindre(Light l, float d) { float v = l.intensity; for (float t = 0; t < d; t += Time.deltaTime) { l.intensity = v * (1 - t / d); yield return null; } l.enabled = false; }

        void Jouer(AudioClip c, float pitch, float vol)
        {
            if (c == null || sons == null) return;
            sons.pitch = pitch;
            float sfx = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.sfxVolume : 1f;
            sons.PlayOneShot(c, vol * sfx);
        }

        // ---------------------------------------------------------------- l'écran de la cinématique
        class Ecran
        {
            readonly GameObject _go;
            readonly RectTransform _haut, _bas, _rt;
            readonly Image _noir;
            readonly Text _poeme, _titre, _titreAr;
            readonly CanvasGroup _gp, _gt;
            readonly MonoBehaviour _hote;

            public Ecran(Transform hote)
            {
                _hote = hote.GetComponent<MonoBehaviour>();
                _go = new GameObject("Tresor_Cinema", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                var cv = _go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 300;
                var sc = _go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1f;
                _rt = (RectTransform)_go.transform;
                RectTransform Bande(string n, float ay)
                {
                    var r = UIFactory.Rect(n, _rt);
                    r.anchorMin = new Vector2(0, ay); r.anchorMax = new Vector2(1, ay); r.pivot = new Vector2(0.5f, ay);
                    r.sizeDelta = new Vector2(0, 0);
                    r.gameObject.AddComponent<Image>().color = Color.black;
                    return r;
                }
                _haut = Bande("Bande_Haut", 1f); _bas = Bande("Bande_Bas", 0f);
                // le texte : italique, crème, centré dans le tiers bas ; le titre : capitales dorées
                _poeme = UIFactory.Label(_rt, "Texte", "", 36, new Color(0.98f, 0.94f, 0.86f), TextAnchor.MiddleCenter, true);
                UIFactory.Place(_poeme.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(1500, 520));
                _poeme.lineSpacing = 1.15f; _poeme.supportRichText = true;
                var o = _poeme.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(2, -2);
                _poeme.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.35f);
                _gp = _poeme.gameObject.AddComponent<CanvasGroup>(); _gp.alpha = 1f;
                _titre = UIFactory.Label(_rt, "Titre", "", 74, new Color(0.96f, 0.82f, 0.52f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Place(_titre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(1800, 140));
                var s2 = _titre.gameObject.AddComponent<Shadow>(); s2.effectColor = new Color(0, 0, 0, 0.9f); s2.effectDistance = new Vector2(3, -3);
                _titreAr = UIFactory.Label(_titre.rectTransform, "TitreAr", "", 66, new Color(0.96f, 0.82f, 0.52f), TextAnchor.MiddleCenter);
                if (UIFactory.Arabic != null) _titreAr.font = UIFactory.Arabic;
                UIFactory.Place(_titreAr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 112), new Vector2(1800, 120));
                var s3 = _titreAr.gameObject.AddComponent<Shadow>(); s3.effectColor = new Color(0, 0, 0, 0.9f); s3.effectDistance = new Vector2(3, -3);
                _gt = _titre.gameObject.AddComponent<CanvasGroup>(); _gt.alpha = 0f;
                _noir = UIFactory.Image(_rt, "Noir", null, new Color(0, 0, 0, 0));
                UIFactory.Stretch(_noir.rectTransform);
            }

            public IEnumerator Bandes(float cible, float d)
            {
                float h0 = _haut.sizeDelta.y, h1 = cible * 120f;
                for (float t = 0; t < d; t += Time.deltaTime)
                {
                    float h = Mathf.Lerp(h0, h1, Doux(t / d));
                    _haut.sizeDelta = _bas.sizeDelta = new Vector2(0, h);
                    yield return null;
                }
                _haut.sizeDelta = _bas.sizeDelta = new Vector2(0, h1);
            }

            public IEnumerator Noir(float cible, float d)
            {
                float a0 = _noir.color.a;
                for (float t = 0; t < d; t += Time.deltaTime) { _noir.color = new Color(0, 0, 0, Mathf.Lerp(a0, cible, Doux(t / d))); yield return null; }
                _noir.color = new Color(0, 0, 0, cible);
            }

            /// <summary>Les lignes apparaissent une à une (chaque ligne s'éclaire en fondu), puis le bloc s'efface.</summary>
            public IEnumerator Poeme(string[] lignes, float attente, float pas, float fin)
            {
                for (float t = 0; t < attente; t += Time.deltaTime) yield return null;
                float t0 = Time.time;
                while (Time.time - t0 < fin)
                {
                    float k = Time.time - t0;
                    var sb = new System.Text.StringBuilder();
                    int visibles = 0;
                    for (int i = 0; i < lignes.Length; i++)
                    {
                        if (string.IsNullOrWhiteSpace(lignes[i])) continue;
                        float a = Mathf.Clamp01((k - visibles * pas) / 1.4f);
                        int al = Mathf.RoundToInt(a * 255);
                        if (sb.Length > 0) sb.Append('\n');
                        sb.Append($"<color=#FAF0DC{al:X2}>{lignes[i].Trim()}</color>");
                        visibles++;
                    }
                    _poeme.text = sb.ToString();
                    _gp.alpha = 1f - Mathf.Clamp01((k - (fin - 1.6f)) / 1.6f);
                    yield return null;
                }
                _gp.alpha = 0f;
            }

            public IEnumerator Titre(string titre, float attente, float tenue)
            {
                for (float t = 0; t < attente; t += Time.deltaTime) yield return null;
                _titre.text = titre;
                var rt = _titre.rectTransform;
                for (float t = 0; t < 2.2f; t += Time.deltaTime)
                {
                    float u = Doux(t / 2.2f);
                    _gt.alpha = u; rt.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, u);
                    yield return null;
                }
                _gt.alpha = 1f; rt.localScale = Vector3.one;
                for (float t = 0; t < tenue; t += Time.deltaTime) yield return null;
            }

            public IEnumerator TitreDouble(string ar, string fr, float attente)
            {
                _titreAr.text = ArabicText.Fix(ar ?? "");
                yield return Titre(fr, attente, 0f);
            }

            public IEnumerator EffacerTitre(float d)
            {
                float a0 = _gt.alpha;
                for (float t = 0; t < d; t += Time.deltaTime) { _gt.alpha = Mathf.Lerp(a0, 0f, t / d); yield return null; }
                _gt.alpha = 0f;
            }

            public void Detruire() { if (_go) Object.Destroy(_go); }
        }
    }
}

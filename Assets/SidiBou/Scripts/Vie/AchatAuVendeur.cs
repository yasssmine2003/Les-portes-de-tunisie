using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Acheter à un marchand de rue de Sidi Bou Saïd : le voyageur tend quelques piécettes, le marchand le sert,
    /// puis le voyageur goûte (bambalouni) ou glisse le bouquet derrière son oreille (mechmoum), et la carte du carnet s'ouvre.
    /// Le mechmoum reste porté pour la suite du chapitre (drapeau de sauvegarde, voir <see cref="MechmoumPorte"/>).
    /// </summary>
    public class AchatAuVendeur : Interactable
    {
        public enum Sorte { Bambalouni, Mechmoum }
        public Sorte sorte;
        public DiscoveryData discovery;
        public CinemachineCamera closeUpCamera;
        [Tooltip("Le marchand (le voyageur se tourne vers lui).")] public Transform vendeur;
        public FriturierBambalouni friturier;
        public PersonnageVivant vendeurJasmin;
        [Tooltip("Mechmoum modèle (inactif), cloné pour l'achat et pour l'oreille.")] public GameObject modeleMechmoum;
        public AudioSource son;
        public AudioClip[] piecettes;
        public string promptEncore = "Reprendre un bambalouni";
        public string promptPorte = "Saluer le marchand de jasmin";

        public const string DrapeauMechmoum = "sidibou.mechmoum.porte";
        bool _busy;

        public override string PromptText => sorte == Sorte.Mechmoum && SaveSystem.HasFlag(DrapeauMechmoum) ? promptPorte
            : sorte == Sorte.Bambalouni && DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Has(discovery) ? promptEncore : promptText;

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !_busy;

        public override void Interact(PlayerInteractor interactor) { if (!_busy) StartCoroutine(Sequence(interactor)); }

        IEnumerator Sequence(PlayerInteractor interactor)
        {
            _busy = true;
            GameState.Lock();
            var motor = interactor != null ? interactor.Motor : FindAnyObjectByType<PlayerMotor>();
            if (motor != null) motor.FaceTowards(vendeur != null ? vendeur.position : PromptPosition);
            if (closeUpCamera != null && CameraDirector.Instance != null) CameraDirector.Instance.PushOverride(closeUpCamera);
            var poses = motor != null ? motor.GetComponentInChildren<PlayerProceduralAnimator>() : null;
            // un marchand ambulant s'arrête et se tourne vers le voyageur
            var promeneur = vendeur != null ? vendeur.GetComponent<Promeneur>() : null;
            if (promeneur != null && motor != null)
            {
                promeneur.enPause = true;
                var d = motor.transform.position - vendeur.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f) vendeur.rotation = Quaternion.LookRotation(d);
                motor.FaceTowards(vendeur.position);
            }
            bool dejaPorte = sorte == Sorte.Mechmoum && SaveSystem.HasFlag(DrapeauMechmoum);
            yield return new WaitForSeconds(0.7f);

            if (!dejaPorte && motor != null)
            {
                // il tend quelques piécettes
                yield return Poser(poses, p => p.reachPose, (p, v) => p.reachPose = v, 1f, 0.45f);
                if (son && piecettes != null && piecettes.Length > 0) son.PlayOneShot(piecettes[Random.Range(0, piecettes.Length)], 0.8f);
                yield return new WaitForSeconds(0.35f);
                yield return Poser(poses, p => p.reachPose, (p, v) => p.reachPose = v, 0f, 0.35f);

                Transform objet = null;
                Vector3 mainTendue = MainDuVoyageur(motor) + motor.transform.forward * 0.25f;
                if (sorte == Sorte.Bambalouni && friturier != null)
                {
                    bool recu = false;
                    StartCoroutine(friturier.ServirLeVoyageur(motor.transform.position + motor.transform.forward * 0.45f + Vector3.up * 1.15f, o => { objet = o; recu = true; }));
                    float att = 0; while (!recu && att < 12f) { att += Time.deltaTime; yield return null; }
                }
                else if (sorte == Sorte.Mechmoum && modeleMechmoum != null)
                {
                    if (vendeurJasmin) vendeurJasmin.Commerce(true);
                    var go = Instantiate(modeleMechmoum); go.SetActive(true); go.name = "Mechmoum_Achete";
                    var depart = vendeur != null ? vendeur.position + vendeur.forward * 0.4f + Vector3.up * 1.15f : mainTendue;
                    go.transform.position = depart;
                    objet = go.transform;
                    yield return new WaitForSeconds(0.3f);
                }

                // le voyageur prend ce qu'on lui tend
                if (objet != null)
                {
                    var de = objet.position; float t0 = Time.time;
                    while (Time.time - t0 < 0.7f)
                    {
                        float u = Mathf.SmoothStep(0, 1, (Time.time - t0) / 0.7f);
                        if (poses) poses.reachPose = u;
                        objet.position = Vector3.Lerp(de, MainDuVoyageur(motor), u);
                        yield return null;
                    }
                    if (sorte == Sorte.Bambalouni) yield return Gouter(motor, poses, objet);
                    else yield return Oreille(motor, poses, objet);
                }
                if (sorte == Sorte.Bambalouni && friturier != null) friturier.Reprendre();
                if (vendeurJasmin) vendeurJasmin.Commerce(false);
            }

            // la carte du carnet : la parole du marchand, la note historique
            bool nouveau = DiscoveryJournal.Instance != null && discovery != null && DiscoveryJournal.Instance.Add(discovery);
            if (discovery != null && (nouveau || (sorte == Sorte.Mechmoum && dejaPorte)))
            {
                UIAudio.Play(UIAudio.Cue.Discover);
                bool ferme = false;
                if (InscriptionView.Instance != null) InscriptionView.Instance.Show(discovery, nouveau, () => ferme = true); else ferme = true;
                while (!ferme) yield return null;
            }
            if (closeUpCamera != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(closeUpCamera);
            GameState.Unlock();
            if (promeneur != null) promeneur.enPause = false;
            yield return new WaitForSeconds(0.3f);
            _busy = false;
        }

        IEnumerator Gouter(PlayerMotor motor, PlayerProceduralAnimator poses, Transform objet)
        {
            // deux bouchées : la main monte à la bouche, le beignet diminue ; la dernière bouchée le termine
            for (int b = 0; b < 3; b++)
            {
                float t0 = Time.time;
                while (Time.time - t0 < 1.1f)
                {
                    float u = (Time.time - t0) / 1.1f, m = Mathf.Sin(u * Mathf.PI);
                    if (poses) { poses.mouthPose = m; poses.reachPose = Mathf.Max(0, 1 - u * 2) * (b == 0 ? 1 : 0); }
                    objet.position = Vector3.Lerp(MainDuVoyageur(motor), Bouche(motor), m * 0.85f);
                    if (u > 0.45f) objet.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, Mathf.Clamp01((b + (u - 0.45f) * 1.8f) / 3f));
                    yield return null;
                }
                yield return new WaitForSeconds(0.25f);
            }
            if (poses) { poses.mouthPose = 0; poses.reachPose = 0; }
            Destroy(objet.gameObject);
        }

        IEnumerator Oreille(PlayerMotor motor, PlayerProceduralAnimator poses, Transform objet)
        {
            float t0 = Time.time;
            while (Time.time - t0 < 1.0f)
            {
                float u = Mathf.SmoothStep(0, 1, (Time.time - t0) / 1.0f);
                if (poses) { poses.earPose = u; poses.reachPose = 1 - u; }
                objet.position = Vector3.Lerp(MainDuVoyageur(motor), PointOreille(motor), u);
                yield return null;
            }
            Destroy(objet.gameObject);
            AccrocherALOreille(motor, modeleMechmoum);
            SaveSystem.AddUnique(SaveSystem.Data.flags, DrapeauMechmoum); SaveSystem.Save();
            yield return new WaitForSeconds(0.4f);
            t0 = Time.time;
            while (Time.time - t0 < 0.6f) { if (poses) poses.earPose = 1 - (Time.time - t0) / 0.6f; yield return null; }
            if (poses) { poses.earPose = 0; poses.reachPose = 0; }
        }

        static IEnumerator Poser(PlayerProceduralAnimator p, System.Func<PlayerProceduralAnimator, float> lire, System.Action<PlayerProceduralAnimator, float> ecrire, float cible, float duree)
        {
            if (p == null) { yield return new WaitForSeconds(duree); yield break; }
            float de = lire(p), t0 = Time.time;
            while (Time.time - t0 < duree) { ecrire(p, Mathf.Lerp(de, cible, Mathf.SmoothStep(0, 1, (Time.time - t0) / duree))); yield return null; }
            ecrire(p, cible);
        }

        // ------------------------------------------------------------------ squelette du voyageur (réaliste ou provisoire)
        static Animator Humain(PlayerMotor m) => m.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isHuman && a.isActiveAndEnabled && a.gameObject.activeInHierarchy);

        public static Transform Tete(PlayerMotor m)
        {
            var a = Humain(m); if (a != null) { var h = a.GetBoneTransform(HumanBodyBones.Head); if (h) return h; }
            var p = m.GetComponentInChildren<PlayerProceduralAnimator>(); return p != null ? p.head : null;
        }

        static Vector3 MainDuVoyageur(PlayerMotor m)
        {
            var a = Humain(m); if (a != null) { var h = a.GetBoneTransform(HumanBodyBones.RightHand); if (h) return h.position + m.transform.forward * 0.04f; }
            var p = m.GetComponentInChildren<PlayerProceduralAnimator>();
            if (p != null && p.armRight) return p.armRight.TransformPoint(new Vector3(0, -0.55f, 0.04f));
            return m.transform.position + Vector3.up * 1.1f + m.transform.forward * 0.35f;
        }

        static Vector3 Bouche(PlayerMotor m)
        {
            var t = Tete(m); var f = m.transform.forward;
            return t != null ? t.position + f * 0.12f + Vector3.up * 0.02f : m.transform.position + Vector3.up * 1.6f + f * 0.15f;
        }

        public static Vector3 PointOreille(PlayerMotor m)
        {
            var t = Tete(m);
            return (t != null ? t.position : m.transform.position + Vector3.up * 1.6f) + m.transform.right * 0.066f - Vector3.up * 0.04f - m.transform.forward * 0.015f;
        }

        /// <summary>Glisse un mechmoum derrière l'oreille droite du voyageur (enfant de l'os de la tête : il suit les mouvements).</summary>
        public static GameObject AccrocherALOreille(PlayerMotor m, GameObject modele)
        {
            var tete = Tete(m);
            if (tete == null || modele == null) return null;
            var ancien = tete.Find("Mechmoum_Oreille"); if (ancien) Destroy(ancien.gameObject);
            var go = Instantiate(modele); go.SetActive(true); go.name = "Mechmoum_Oreille";
            go.transform.localScale = Vector3.one * 0.85f;
            go.transform.position = PointOreille(m);
            // la tige glissée derrière l'oreille, la grappe de fleurs qui dépasse vers l'avant, au-dessus de la tempe
            go.transform.rotation = Quaternion.LookRotation(m.transform.forward, (Vector3.up * 0.5f + m.transform.forward * 0.62f + m.transform.right * 0.28f).normalized);
            go.transform.SetParent(tete, true);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            return go;
        }

        protected override void OnDisable()
        {
            if (_busy) { GameState.Unlock(); _busy = false; }
            base.OnDisable();
        }
    }
}

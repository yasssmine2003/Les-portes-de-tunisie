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
        [Header("Bambalouni : au comptoir")]
        [Tooltip("Où le voyageur se tient pour acheter (devant le plateau, contre le comptoir) ; il s'y avance avant d'acheter.")] public Transform poste;
        [Tooltip("Quelques piécettes (modèle inactif), tenues puis déposées dans la main du marchand.")] public GameObject modelePiecettes;
        public AudioClip[] croque;
        public string nomMarchand = "Am Béchir";
        public string parolePrix = "Bambalouni tout chaud ! Tout juste préparé, venez goûter !";
        public string paroleBsaha = "Bsaha ! À ta santé.";

        /// <summary>Instants clés de l'achat (pièces données, beignet pris, bouchées) : pour les captures du test de parcours.</summary>
        public static System.Action<string> Moment;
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
            if (sorte == Sorte.Bambalouni && friturier != null && motor != null && Humain(motor) != null && poses != null)
            {
                yield return AuComptoir(motor, poses);
                yield return Carte(false);
                if (closeUpCamera != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(closeUpCamera);
                GameState.Unlock();
                yield return new WaitForSeconds(0.3f);
                _busy = false;
                yield break;
            }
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
                    yield return friturier.Accueillir(motor.transform.position);
                    yield return friturier.PrendreAuPlateau();
                    yield return friturier.TendreLeBeignet(motor.transform.position + motor.transform.forward * 0.5f + Vector3.up * 1.12f, motor.transform.position);
                    objet = friturier.Lacher(); recu = objet != null;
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

            yield return Carte(sorte == Sorte.Mechmoum && dejaPorte);
            if (closeUpCamera != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(closeUpCamera);
            GameState.Unlock();
            if (promeneur != null) promeneur.enPause = false;
            yield return new WaitForSeconds(0.3f);
            _busy = false;
        }

        /// <summary>La carte du carnet : la parole du marchand, la note historique (nouvelle, ou relue).</summary>
        IEnumerator Carte(bool relire)
        {
            bool nouveau = DiscoveryJournal.Instance != null && discovery != null && DiscoveryJournal.Instance.Add(discovery);
            if (discovery != null && (nouveau || relire))
            {
                UIAudio.Play(UIAudio.Cue.Discover);
                bool ferme = false;
                if (InscriptionView.Instance != null) InscriptionView.Instance.Show(discovery, nouveau, () => ferme = true); else ferme = true;
                while (!ferme) yield return null;
            }
        }

        /// <summary>
        /// L'achat au comptoir du marchand de bambalouni, de main à main :
        /// le voyageur s'avance contre le comptoir, devant le plateau ; le marchand quitte sa poêle et vient à lui ;
        /// le voyageur dépose ses piécettes dans la paume tendue ; le marchand les empoche, prend un beignet sur le plateau
        /// et le tend debout entre ses doigts ; le voyageur le prend, le regarde, et le mange en trois bouchées.
        /// Rien ne vole d'une main à l'autre : chaque objet est toujours tenu par quelqu'un ou posé quelque part.
        /// </summary>
        IEnumerator AuComptoir(PlayerMotor motor, PlayerProceduralAnimator poses)
        {
            var f = friturier;
            // 1. il s'avance au comptoir (le marchand, lui, quitte sa poêle en même temps)
            StartCoroutine(f.Accueillir(poste != null ? poste.position : motor.transform.position));
            if (poste != null) yield return SAvancer(motor, poste.position, f.transform.position);
            motor.FaceTowards(f.transform.position);
            yield return new WaitForSeconds(0.45f);
            if (DialogueView.Instance != null) DialogueView.Instance.Say(nomMarchand, parolePrix, 4f);

            // 2. les piécettes : sorties de la ceinture, posées dans la paume du marchand
            Transform main = MainDroite(motor);
            Transform pieces = null;
            if (modelePiecettes != null && main != null)
            {
                pieces = Instantiate(modelePiecettes).transform; pieces.gameObject.SetActive(true); pieces.name = "Piecettes";
                pieces.SetParent(main, false); pieces.position = Paume(motor); pieces.rotation = Quaternion.identity;
            }
            poses.gripPose = 1f;
            StartCoroutine(f.TendreLaMainGauche(motor.transform.position + motor.transform.forward * 0.55f + Vector3.up * 1.05f));
            yield return new WaitForSeconds(0.25f);
            yield return Guider(poses, () => Decaler(f.PaumeGauche + Vector3.up * 0.035f, pieces, main), 0.8f, pieces, main);
            Moment?.Invoke("Pieces");
            if (pieces != null) { pieces.SetParent(null, true); }
            poses.gripPose = 0f;
            if (son && piecettes != null && piecettes.Length > 0) son.PlayOneShot(piecettes[Random.Range(0, piecettes.Length)], 0.8f);
            StartCoroutine(f.RecevoirLesPieces(pieces));
            yield return Relacher(poses, 0.45f);

            // 3. le beignet : pris sur le plateau, tendu debout au-dessus du comptoir
            yield return f.PrendreAuPlateau();
            Vector3 remise = motor.transform.position + motor.transform.forward * 0.5f + Vector3.up * 1.12f;
            yield return f.TendreLeBeignet(remise, motor.transform.position);
            // le voyageur avance la main jusque dans les doigts du marchand, la referme, le marchand lâche
            yield return Guider(poses, () => f.BeignetTendu - Vector3.up * 0.04f - (Paume(motor) - main.position), 0.75f, null, null);
            poses.gripPose = 1f;
            yield return new WaitForSeconds(0.25f);
            Moment?.Invoke("Remise");
            Transform beignet = f.Lacher();
            if (beignet == null) { poses.handTargetWeight = 0; poses.gripPose = 0; f.Reprendre(); yield break; }
            beignet.SetParent(main, true);
            // tenu de profil (le trou vers le côté), comme on tient un beignet pour mordre dans son bord
            StartCoroutine(Pivoter(beignet, Quaternion.FromToRotation(Vector3.up, motor.transform.right), 0.6f));

            // 4. il le rapproche, le regarde (le sucre, la pâte dorée)
            Vector3 Devant() => Tete(motor).position + motor.transform.forward * 0.32f - Vector3.up * 0.22f;
            yield return Guider(poses, () => Decaler(Devant(), beignet, main), 0.7f, null, null, false);
            yield return Tenir(poses, () => Decaler(Devant(), beignet, main), 0.6f);

            // 5. trois bouchées : le bord du beignet aux lèvres, il croque, mâche, le beignet diminue
            for (int b = 0; b < 3; b++)
            {
                Vector3 Levres() => Bouche(motor) + motor.transform.forward * 0.015f;
                // le bord haut du beignet aux lèvres : on vise avec le point du beignet le plus proche de la bouche
                yield return Guider(poses, () => Decaler(Levres(), beignet, main, true), 0.55f, null, null, false);
                yield return new WaitForSeconds(0.15f);
                Moment?.Invoke("Bouchee" + b);
                if (son && croque != null && croque.Length > 0) son.PlayOneShot(croque[Random.Range(0, croque.Length)], 0.55f);
                beignet.localScale *= b < 2 ? 0.8f : 0.5f;
                yield return Tenir(poses, () => Decaler(Devant(), beignet, main), 0.9f, 0.5f);
                if (b == 0) StartCoroutine(Apres(0.3f, () => { if (DialogueView.Instance != null) DialogueView.Instance.Say(nomMarchand, paroleBsaha, 3f); }));
            }
            Destroy(beignet.gameObject);
            poses.gripPose = 0f;
            yield return Relacher(poses, 0.5f);
            f.Reprendre();
        }

        static IEnumerator Pivoter(Transform t, Quaternion vers, float duree)
        {
            Quaternion de = t.rotation; float t0 = Time.time;
            while (t != null && Time.time - t0 < duree) { t.rotation = Quaternion.Slerp(de, vers, Mathf.SmoothStep(0, 1, (Time.time - t0) / duree)); yield return null; }
        }

        static IEnumerator Apres(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        /// <summary>Le voyageur fait quelques pas jusqu'au comptoir (pilotage du PlayerMotor, comme au clavier), puis se tourne.</summary>
        IEnumerator SAvancer(PlayerMotor motor, Vector3 point, Vector3 regard)
        {
            bool avant = motor.ExternalControl;
            motor.SetExternalControl(true, true);
            float t0 = Time.time;
            while (Time.time - t0 < 3f)
            {
                Vector3 d = point - motor.transform.position; d.y = 0;
                if (d.magnitude < 0.06f) break;
                motor.SetExternalVelocity(d.normalized * Mathf.Clamp(d.magnitude * 2.5f, 0.35f, 1.1f));
                yield return null;
            }
            motor.SetExternalVelocity(Vector3.zero);
            t0 = Time.time;
            while (Time.time - t0 < 0.5f) { motor.FaceTowards(new Vector3(regard.x, motor.transform.position.y, regard.z), 400f); yield return null; }
            motor.SetExternalControl(avant);
        }

        /// <summary>Le poignet à placer pour que l'objet tenu arrive en <paramref name="cible"/> (ou son point le plus proche, s'il croque).</summary>
        static Vector3 Decaler(Vector3 cible, Transform objet, Transform main, bool bord = false)
        {
            if (objet == null || main == null) return cible;
            Vector3 o = objet.position;
            if (bord) o -= main.root.forward * 0.05f * objet.localScale.x;   // le bord de l'anneau tourné vers le visage
            return cible - (o - main.position);
        }

        static IEnumerator Guider(PlayerProceduralAnimator p, System.Func<Vector3> cible, float duree, Transform tenu, Transform main, bool depuisRepos = true)
        {
            float w0 = p.handTargetWeight; float t0 = Time.time;
            Vector3 de = p.handTargetWeight > 0.01f ? p.handTarget : cible();
            while (Time.time - t0 < duree)
            {
                float u = Mathf.SmoothStep(0, 1, (Time.time - t0) / duree);
                p.handTarget = depuisRepos && w0 < 0.01f ? cible() : Vector3.Lerp(de, cible(), u);
                p.handTargetWeight = Mathf.Lerp(w0, 1f, u);
                yield return null;
            }
            p.handTarget = cible(); p.handTargetWeight = 1f;
        }

        static IEnumerator Tenir(PlayerProceduralAnimator p, System.Func<Vector3> cible, float duree, float lissage = 0f)
        {
            float t0 = Time.time; Vector3 de = p.handTarget;
            while (Time.time - t0 < duree)
            {
                float u = lissage > 0 ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.time - t0) / lissage)) : 1f;
                p.handTarget = Vector3.Lerp(de, cible(), u);
                yield return null;
            }
        }

        static IEnumerator Relacher(PlayerProceduralAnimator p, float duree)
        {
            float w0 = p.handTargetWeight, t0 = Time.time;
            while (Time.time - t0 < duree) { p.handTargetWeight = Mathf.Lerp(w0, 0f, Mathf.SmoothStep(0, 1, (Time.time - t0) / duree)); yield return null; }
            p.handTargetWeight = 0f;
        }

        /// <summary>Le creux de la main droite (entre le poignet et la base des doigts).</summary>
        static Vector3 Paume(PlayerMotor m)
        {
            var a = Humain(m); if (a == null) return MainDuVoyageur(m);
            var h = a.GetBoneTransform(HumanBodyBones.RightHand); var d = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            return d != null ? Vector3.Lerp(h.position, d.position, 0.75f) : h.position + m.transform.forward * 0.06f;
        }

        static Transform MainDroite(PlayerMotor m) { var a = Humain(m); return a != null ? a.GetBoneTransform(HumanBodyBones.RightHand) : null; }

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
            // squelette réaliste : les lèvres sont ~7 cm sous le milieu des yeux, à peine en retrait de leur surface
            var an = Humain(m);
            if (an != null)
            {
                var g = an.GetBoneTransform(HumanBodyBones.LeftEye); var d = an.GetBoneTransform(HumanBodyBones.RightEye);
                if (g != null && d != null) return (g.position + d.position) * 0.5f - Vector3.up * 0.072f - m.transform.forward * 0.005f;
            }
            var t = Tete(m); var f = m.transform.forward;
            return t != null ? t.position + f * 0.12f - Vector3.up * 0.06f : m.transform.position + Vector3.up * 1.52f + f * 0.15f;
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

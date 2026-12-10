using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Le marchand de bambalouni, derrière le comptoir de sa petite boutique. En boucle :
    /// il prend une boule de pâte dans la jatte, l'étire entre ses doigts et perce l'anneau, le dépose dans l'huile (grésillement),
    /// retourne à la baguette ceux qui cuisent, sort le plus doré, le secoue dans le sucre et le pose sur le plateau ;
    /// de temps en temps il en tend un au client qui attend devant le comptoir.
    /// Les gestes sont scriptés sur les pivots du personnage (épaules, tête) ; la cuisson change la couleur de la pâte
    /// (crue → dorée → bien dorée) par un MaterialPropertyBlock, sans toucher au matériau partagé.
    /// Un achat du joueur (<see cref="AchatAuVendeur"/>) interrompt la boucle à la fin du geste en cours.
    /// </summary>
    public class FriturierBambalouni : MonoBehaviour
    {
        public Transform corps, tete, brasGauche, brasDroit;
        [Tooltip("Longueur épaule → paume des bras du personnage (m).")] public float longueurBras = 0.55f;
        [Header("Poste de travail")]
        public Transform jatte, centrePoele, sucrier;
        public float rayonPoele = 0.2f;
        public Transform[] placesPlateau;
        [Tooltip("Bambalouni modèle (inactif) : enfants « Pate » et « Sucre ».")] public GameObject modele;
        [Tooltip("Baguette de bois tenue dans la main droite (pivot = poignée).")] public Transform baguette;
        [Header("Client qui attend")]
        public Transform client;
        public PersonnageVivant clientVivant;
        [Header("Sons")]
        public AudioSource sonGestes;
        public AudioClip[] plouf, sucre;
        [Header("Cuisson")]
        public Color crue = new Color(0.96f, 0.91f, 0.78f), doree = new Color(1f, 0.84f, 0.52f), brune = new Color(0.97f, 0.74f, 0.4f);   // « brune » = bien dorée, jamais brûlée
        public float dureeCuisson = 14f;

        class Anneau { public Transform t; public Renderer pate; public GameObject sucre; public float cuisson; public int place = -1; public float tour; }
        readonly List<Anneau> _poele = new();
        readonly Anneau[] _plateau = new Anneau[8];
        readonly Stack<Anneau> _reserve = new();
        MaterialPropertyBlock _mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        Quaternion _bg0, _bd0, _te0; Vector3 _c0;
        Quaternion _bgCible, _bdCible, _teCible;
        Vector3 _decalCorps;
        Anneau _enMain, _courant;
        Coroutine _boucle;
        bool _baguetteEnMain;
        int _cycles;
        bool _pause;
        public bool Occupe { get; private set; }

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            if (brasGauche) _bg0 = brasGauche.localRotation; if (brasDroit) _bd0 = brasDroit.localRotation;
            if (tete) _te0 = tete.localRotation; if (corps) _c0 = corps.localPosition;
            _bgCible = _bg0; _bdCible = _bd0; _teCible = _te0;
            if (modele) modele.SetActive(false);
            // plateau déjà garni, trois anneaux déjà dans l'huile à des stades différents
            int n = placesPlateau != null ? Mathf.Min(placesPlateau.Length, _plateau.Length) : 0;
            for (int i = 0; i < n; i++) if (i < n - 2) { var a = Nouveau(); a.cuisson = 0.93f; a.sucre.SetActive(true); Poser(a, i); }
            for (int i = 0; i < 3; i++) { var a = Nouveau(); a.cuisson = 0.2f + i * 0.3f; DansLHuile(a); }
            _boucle = StartCoroutine(Boucle());
        }

        Anneau Nouveau()
        {
            if (_reserve.Count > 0) { var r = _reserve.Pop(); r.t.gameObject.SetActive(true); r.cuisson = 0; r.sucre.SetActive(false); r.place = -1; return r; }
            var go = Instantiate(modele, transform);
            go.name = "Bambalouni"; go.SetActive(true);
            EclairageMobile(go);
            return new Anneau { t = go.transform, pate = go.transform.Find("Pate")?.GetComponent<Renderer>(), sucre = go.transform.Find("Sucre")?.gameObject };
        }

        /// <summary>Les beignets sont créés et déplacés en jeu : jamais présents dans la lightmap, ils n'y recevaient aucune
        /// lumière indirecte (presque noirs à l'ombre de la boutique, comme brûlés). Ils prennent celle des sondes.</summary>
        public static void EclairageMobile(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.receiveGI = ReceiveGI.LightProbes;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                r.lightmapIndex = -1;
            }
        }

        void Recycler(Anneau a) { a.t.SetParent(transform, true); a.t.gameObject.SetActive(false); _reserve.Push(a); }

        /// <summary>Un bambalouni frais, sucré, retiré de la boucle (pour l'achat du joueur).</summary>
        public Transform PrendreUnPourLeClient()
        {
            var a = Nouveau(); a.cuisson = 0.93f; a.sucre.SetActive(true); Teinter(a);
            a.t.SetParent(null, true); a.t.gameObject.SetActive(true);
            return a.t;
        }

        void Poser(Anneau a, int place)
        {
            a.place = place; _plateau[place] = a;
            a.t.SetParent(placesPlateau[place], false); a.t.localPosition = Vector3.zero; a.t.localRotation = Quaternion.Euler(0, place * 47f, 0);
            Teinter(a);
        }

        void DansLHuile(Anneau a)
        {
            float ang = Random.Range(0f, Mathf.PI * 2);
            // une place libre dans la poêle (les anneaux ne se chevauchent pas)
            for (int essai = 0; essai < 12; essai++)
            {
                ang = essai * 2.4f + Random.Range(-0.3f, 0.3f);
                bool libre = true;
                foreach (var o in _poele) if (Mathf.Abs(Mathf.DeltaAngle(o.tour * Mathf.Rad2Deg, ang * Mathf.Rad2Deg)) < 70f) { libre = false; break; }
                if (libre) break;
            }
            a.tour = ang;
            a.t.SetParent(centrePoele, true);
            _poele.Add(a);
            PlacerDansLHuile(a);
            Teinter(a);
        }

        void PlacerDansLHuile(Anneau a)
        {
            float r = rayonPoele * 0.55f;
            a.t.localPosition = new Vector3(Mathf.Cos(a.tour) * r, 0.004f + Mathf.Sin(Time.time * 7f + a.tour * 3f) * 0.002f, Mathf.Sin(a.tour) * r);
        }

        void Teinter(Anneau a)
        {
            if (a.pate == null) return;
            float c = Mathf.Clamp01(a.cuisson);
            var col = c < 0.85f ? Color.Lerp(crue, doree, c / 0.85f) : Color.Lerp(doree, brune, (c - 0.85f) / 0.3f);
            a.pate.GetPropertyBlock(_mpb); _mpb.SetColor(BaseColor, col); a.pate.SetPropertyBlock(_mpb);
        }

        Vector3 Main(Transform bras) => bras != null ? bras.TransformPoint(new Vector3(0, -longueurBras, 0.04f)) : transform.position + Vector3.up;

        void Update()
        {
            // l'huile frémit : les anneaux tanguent, dérivent lentement et cuisent
            foreach (var a in _poele)
            {
                a.cuisson += Time.deltaTime / dureeCuisson;
                a.tour += Time.deltaTime * 0.08f;
                PlacerDansLHuile(a);
                a.t.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 3f + a.tour) * 3f, a.tour * 40f, Mathf.Cos(Time.time * 2.6f + a.tour) * 3f) * (a.cuisson > 0.5f ? Quaternion.Euler(180, 0, 0) : Quaternion.identity);
                Teinter(a);
            }
            // gestes : les bras rejoignent leur pose cible en douceur, respiration
            float k = 1f - Mathf.Exp(-7f * Time.deltaTime);
            if (brasGauche) brasGauche.localRotation = Quaternion.Slerp(brasGauche.localRotation, _bgCible, k);
            if (brasDroit) brasDroit.localRotation = Quaternion.Slerp(brasDroit.localRotation, _bdCible, k);
            if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, _teCible, k * 0.6f);
            if (corps) corps.localPosition = Vector3.Lerp(corps.localPosition, _c0 + _decalCorps + Vector3.up * Mathf.Sin(Time.time * 1.6f) * 0.005f, k);
        }

        void LateUpdate()
        {
            if (_enMain != null)
            {
                if (_enMain == _servi && brasDroit)
                {
                    // tenu debout entre le pouce et les doigts, le trou face au voyageur
                    _enMain.t.position = Main(brasDroit) + Vector3.up * 0.055f;
                    _enMain.t.rotation = Quaternion.FromToRotation(Vector3.up, transform.forward);
                }
                else _enMain.t.position = Main(brasDroit) + Vector3.up * 0.02f;
            }
            if (_pieces != null && brasGauche) _pieces.position = PaumeGauche;
            if (baguette)
            {
                baguette.gameObject.SetActive(_baguetteEnMain);
                if (_baguetteEnMain && brasDroit) { baguette.position = Main(brasDroit); baguette.rotation = brasDroit.rotation * Quaternion.Euler(90, 0, 0); }
            }
        }

        /// <summary>Pose des deux bras (rotations relatives au repos, en degrés : X négatif = vers l'avant) et de la tête.</summary>
        void Pose(Vector3 droit, Vector3 gauche, Vector3 regard, Vector3 corpsDecal = default)
        {
            _bdCible = _bd0 * Quaternion.Euler(droit); _bgCible = _bg0 * Quaternion.Euler(gauche); _teCible = _te0 * Quaternion.Euler(regard); _decalCorps = corpsDecal;
        }

        /// <summary>Oriente la pose du bras droit pour que la main aille vers un point du monde (approximatif, sans IK).</summary>
        Vector3 BrasVers(Transform bras, Vector3 cible, float lacetMax = 45f)
        {
            if (bras == null || bras.parent == null) return Vector3.zero;
            Vector3 d = bras.parent.InverseTransformDirection(cible - bras.position);
            float hor = new Vector2(d.x, d.z).magnitude;
            float pitch = -Mathf.Atan2(hor, -d.y) * Mathf.Rad2Deg;                    // 0 = bras pendant, -90 = horizontal devant
            float roll = Mathf.Clamp(Mathf.Atan2(d.x, Mathf.Max(0.01f, d.z)) * Mathf.Rad2Deg, -lacetMax, lacetMax);
            return new Vector3(pitch, 0, roll * 0.9f);
        }

        Vector3 Regard(Vector3 cible)
        {
            if (tete == null || tete.parent == null) return Vector3.zero;
            Vector3 d = tete.parent.InverseTransformDirection(cible - tete.position);
            return new Vector3(Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -10f, 40f), Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -60f, 60f), 0);
        }

        void Son(AudioClip[] c, float vol) { if (sonGestes && c != null && c.Length > 0) { sonGestes.pitch = Random.Range(0.92f, 1.08f); sonGestes.PlayOneShot(c[Random.Range(0, c.Length)], vol); } }

        IEnumerator Boucle()
        {
            yield return new WaitForSeconds(Random.Range(0.2f, 1f));
            while (true)
            {
                while (_pause) yield return null;   // l'achat du joueur pilote les gestes
                Occupe = true;
                yield return Faconner();
                yield return Retourner();
                yield return Sortir();
                if (++_cycles % 2 == 0 && client != null) yield return ServirLeClient();
                Occupe = false;
                // un temps de répit : il regarde la ruelle
                Pose(new Vector3(-30, 0, -5), new Vector3(-40, 0, 10), new Vector3(0, Random.Range(-35f, 25f), 0));
                yield return new WaitForSeconds(Random.Range(1.2f, 2.4f));
            }
        }

        IEnumerator Faconner()
        {
            // la main droite plonge dans la jatte
            Pose(BrasVers(brasDroit, jatte.position + Vector3.up * 0.05f), new Vector3(-45, 0, 12), Regard(jatte.position), new Vector3(0, -0.02f, 0.03f));
            yield return new WaitForSeconds(0.9f);
            var a = Nouveau(); a.cuisson = 0; Teinter(a); a.t.SetParent(null, true); _enMain = a; _courant = a;
            a.t.localScale = Vector3.one * 0.6f;
            // devant le ventre : les deux mains étirent la boule, le pouce perce le trou, l'anneau s'élargit
            float t0 = Time.time;
            while (Time.time - t0 < 1.6f)
            {
                float u = (Time.time - t0) / 1.6f, w = Mathf.Sin(u * Mathf.PI * 5f);
                Pose(new Vector3(-62 + w * 6, 0, 22), new Vector3(-62 - w * 6, 0, -22), new Vector3(30, 0, 0));
                a.t.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, u) * (1 + w * 0.06f), Mathf.Lerp(0.9f, 1f, u), Mathf.Lerp(0.6f, 1f, u) * (1 - w * 0.06f));
                a.t.rotation = Quaternion.Euler(70 - u * 60, 0, 0);
                yield return null;
            }
            a.t.localScale = Vector3.one;
            // au-dessus de la poêle : il le laisse glisser dans l'huile
            Pose(BrasVers(brasDroit, centrePoele.position + Vector3.up * 0.12f), new Vector3(-40, 0, 10), Regard(centrePoele.position), new Vector3(0, -0.01f, 0.04f));
            yield return new WaitForSeconds(0.8f);
            _enMain = null;
            float y0 = a.t.position.y; t0 = Time.time;
            var p0 = a.t.position;
            DansLHuile(a);
            Vector3 fin = a.t.position;
            while (Time.time - t0 < 0.18f) { float u = (Time.time - t0) / 0.18f; a.t.position = Vector3.Lerp(p0, fin, u * u); yield return null; }
            Son(plouf, 0.9f);
            _courant = null;
        }

        IEnumerator Retourner()
        {
            // la baguette : il retourne les anneaux à mi-cuisson, pousse ceux qui collent
            _baguetteEnMain = true;
            for (int i = 0; i < 3; i++)
            {
                var cible = _poele.Count > 0 ? _poele[Random.Range(0, _poele.Count)].t.position : centrePoele.position;
                Pose(BrasVers(brasDroit, cible + Vector3.up * 0.35f), new Vector3(-38, 0, 12), Regard(cible), new Vector3(0, -0.015f, 0.04f));
                yield return new WaitForSeconds(0.55f);
            }
        }

        IEnumerator Sortir()
        {
            // le plus doré sort de l'huile au bout de la baguette, s'égoutte, passe dans le sucre, rejoint le plateau
            Anneau pret = null;
            foreach (var a in _poele) if (pret == null || a.cuisson > pret.cuisson) pret = a;
            if (pret == null || pret.cuisson < 0.85f) { _baguetteEnMain = false; yield break; }
            _poele.Remove(pret); _courant = pret;
            Pose(BrasVers(brasDroit, pret.t.position + Vector3.up * 0.3f), new Vector3(-38, 0, 12), Regard(pret.t.position));
            yield return new WaitForSeconds(0.5f);
            pret.t.SetParent(null, true);
            Vector3 depart = pret.t.position;
            float t0 = Time.time;
            while (Time.time - t0 < 0.9f)    // il le soulève et le laisse s'égoutter au-dessus de la poêle
            {
                float u = (Time.time - t0) / 0.9f;
                Pose(BrasVers(brasDroit, depart + Vector3.up * (0.3f + u * 0.15f)), new Vector3(-38, 0, 12), Regard(depart + Vector3.up * 0.1f));
                pret.t.position = Vector3.Lerp(depart, depart + Vector3.up * 0.14f, Mathf.SmoothStep(0, 1, u)) + Vector3.right * Mathf.Sin(u * 30f) * 0.003f;
                yield return null;
            }
            _baguetteEnMain = false;
            // dans le sucre : la main le prend, le roule dans le bol
            _enMain = pret;
            Pose(BrasVers(brasDroit, sucrier.position + Vector3.up * 0.04f), new Vector3(-50, 0, 14), Regard(sucrier.position));
            yield return new WaitForSeconds(0.7f);
            Son(sucre, 0.6f);
            t0 = Time.time;
            while (Time.time - t0 < 0.8f) { float u = (Time.time - t0) / 0.8f; Pose(BrasVers(brasDroit, sucrier.position + Vector3.up * 0.04f) + new Vector3(Mathf.Sin(u * 25f) * 5f, 0, Mathf.Cos(u * 25f) * 5f), new Vector3(-50, 0, 14), Regard(sucrier.position)); yield return null; }
            pret.sucre.SetActive(true);
            // sur le plateau, à une place libre (s'il est plein, le plus ancien part avec le client)
            int place = System.Array.FindIndex(_plateau, x => x == null);
            int n = placesPlateau != null ? Mathf.Min(placesPlateau.Length, _plateau.Length) : 0;
            if (place < 0 || place >= n) { place = 0; if (_plateau[0] != null) Recycler(_plateau[0]); }
            Pose(BrasVers(brasDroit, placesPlateau[place].position + Vector3.up * 0.05f), new Vector3(-45, 0, 12), Regard(placesPlateau[place].position));
            yield return new WaitForSeconds(0.7f);
            _enMain = null; _courant = null;
            Poser(pret, place);
        }

        IEnumerator ServirLeClient()
        {
            int place = System.Array.FindLastIndex(_plateau, x => x != null);
            if (place < 0) yield break;
            var a = _plateau[place]; _plateau[place] = null; _courant = a;
            Pose(BrasVers(brasDroit, a.t.position + Vector3.up * 0.05f), new Vector3(-40, 0, 10), Regard(a.t.position));
            yield return new WaitForSeconds(0.6f);
            a.t.SetParent(null, true); _enMain = a;
            Vector3 vers = client.position + Vector3.up * 1.05f;
            Pose(BrasVers(brasDroit, vers, 70f), new Vector3(-30, 0, 8), Regard(client.position + Vector3.up * 1.6f), new Vector3(0, 0, 0.05f));
            yield return new WaitForSeconds(1.1f);
            _enMain = null; _courant = null;
            if (clientVivant != null) clientVivant.Recevoir(a.t, () => Recycler(a));
            else Recycler(a);
            yield return new WaitForSeconds(0.6f);
        }

        // ================================================================== l'achat du voyageur, geste par geste
        // AchatAuVendeur orchestre : Accueillir → TendreLaMainGauche (le voyageur y dépose ses pièces) → RecevoirLesPieces
        // → PrendreAuPlateau → TendreLeBeignet (le voyageur le prend dans la main du marchand) → Lacher → Reprendre.

        [Header("Service au voyageur")]
        [Tooltip("Position (locale au parent) où le marchand se tient pour servir, devant le plateau.")] public Vector3 posteService = new Vector3(0.22f, 0, 0.58f);
        Vector3 _posteRepos; bool _posteConnu;
        Transform _pieces;
        Anneau _servi;

        /// <summary>Le marchand s'interrompt aussitôt (ce qu'il tenait retourne dans l'huile ou sur le plateau),
        /// pose la baguette et vient au comptoir, devant le plateau, face au voyageur.</summary>
        public IEnumerator Accueillir(Vector3 voyageur)
        {
            _pause = true;
            if (_boucle != null) StopCoroutine(_boucle);
            _boucle = null; Occupe = false;
            if (_courant != null)
            {
                var a0 = _courant; _courant = null;
                if (!_poele.Contains(a0))
                {
                    a0.t.localScale = Vector3.one;
                    if (a0.cuisson < 0.85f) DansLHuile(a0);
                    else
                    {
                        int libre = System.Array.FindIndex(_plateau, x => x == null);
                        if (libre >= 0 && libre < placesPlateau.Length) { a0.sucre.SetActive(true); Poser(a0, libre); } else Recycler(a0);
                    }
                }
            }
            _enMain = null; _baguetteEnMain = false;
            Pose(new Vector3(-20, 0, -4), new Vector3(-20, 0, 4), Regard(voyageur + Vector3.up * 1.55f));
            yield return Deplacer(posteService, 0.7f);
            Pose(new Vector3(-15, 0, -4), new Vector3(-15, 0, 4), Regard(voyageur + Vector3.up * 1.55f));
            yield return new WaitForSeconds(0.2f);
        }

        IEnumerator Deplacer(Vector3 vers, float duree)
        {
            if (!_posteConnu) { _posteRepos = transform.localPosition; _posteConnu = true; }
            Vector3 de = transform.localPosition; float t0 = Time.time;
            while (Time.time - t0 < duree)
            {
                float u = Mathf.SmoothStep(0, 1, (Time.time - t0) / duree);
                transform.localPosition = Vector3.Lerp(de, vers, u) + Vector3.up * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.015f;
                yield return null;
            }
            transform.localPosition = vers;
        }

        /// <summary>Paume gauche ouverte au-dessus du comptoir, vers le voyageur : il y dépose ses pièces.</summary>
        public IEnumerator TendreLaMainGauche(Vector3 vers)
        {
            Pose(new Vector3(-15, 0, -4), BrasVers(brasGauche, vers, 60f), Regard(vers));
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Où se trouve la paume gauche du marchand (le voyageur y vise).</summary>
        public Vector3 PaumeGauche => Main(brasGauche) + Vector3.up * 0.03f;
        /// <summary>Où se trouve le beignet que le marchand tend (le voyageur le prend là).</summary>
        public Vector3 BeignetTendu => _servi != null ? _servi.t.position : Main(brasDroit);

        /// <summary>Les pièces sont dans sa main : il les regarde, ferme la main et les glisse dans la poche de son tablier.</summary>
        public IEnumerator RecevoirLesPieces(Transform pieces)
        {
            _pieces = pieces;
            yield return new WaitForSeconds(0.35f);
            Pose(new Vector3(-15, 0, -4), new Vector3(-8, 0, -14), Regard(transform.position + transform.forward * 0.6f + Vector3.up * 0.9f), new Vector3(0, -0.01f, 0));
            yield return new WaitForSeconds(0.6f);
            if (_pieces) Destroy(_pieces.gameObject);
            _pieces = null;
        }

        /// <summary>Il prend un bambalouni sur le plateau (le plus récent) ou en sucre un tout chaud s'il n'y en a plus.</summary>
        public IEnumerator PrendreAuPlateau()
        {
            int place = System.Array.FindLastIndex(_plateau, x => x != null);
            if (place >= 0)
            {
                var a = _plateau[place]; _plateau[place] = null;
                Pose(BrasVers(brasDroit, a.t.position + Vector3.up * 0.05f), new Vector3(-15, 0, 4), Regard(a.t.position));
                yield return new WaitForSeconds(0.6f);
                a.t.SetParent(null, true); _servi = a; _enMain = a;
            }
            else { var t = PrendreUnPourLeClient(); _servi = new Anneau { t = t }; _enMain = _servi; }
        }

        /// <summary>Il tend le beignet au-dessus du comptoir, debout, droit dans ses doigts, vers la main du voyageur.</summary>
        public IEnumerator TendreLeBeignet(Vector3 vers, Vector3 voyageur)
        {
            Pose(BrasVers(brasDroit, vers, 70f), new Vector3(-15, 0, 4), Regard(voyageur + Vector3.up * 1.55f), new Vector3(0, 0, 0.04f));
            yield return new WaitForSeconds(0.7f);
        }

        /// <summary>Le voyageur a le beignet en main : le marchand le lâche.</summary>
        public Transform Lacher()
        {
            var t = _servi != null ? _servi.t : null;
            _enMain = null; _servi = null;
            Pose(new Vector3(-15, 0, -4), new Vector3(-15, 0, 4), _teCible.eulerAngles);
            return t;
        }

        /// <summary>Il retourne à sa poêle et reprend son travail.</summary>
        public void Reprendre()
        {
            _pause = false;
            if (_boucle == null) _boucle = StartCoroutine(RetourAuTravail());
        }

        IEnumerator RetourAuTravail()
        {
            if (_posteConnu) { Pose(new Vector3(-20, 0, -4), new Vector3(-20, 0, 4), Vector3.zero); yield return Deplacer(_posteRepos, 0.8f); }
            yield return Boucle();
        }
    }
}

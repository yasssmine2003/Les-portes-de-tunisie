using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Personnage non joueur animé sans squelette (mêmes pivots que le personnage du joueur) :
    /// l'artisan qui travaille le fil (bras qui plient et tirent, tête penchée sur l'ouvrage, petits coups de pince),
    /// ou un habitant assis qui respire, tourne la tête et égrène son chapelet.
    /// </summary>
    public class PersonnageVivant : MonoBehaviour
    {
        public enum Activite { TravailDuFil, AssisAuRepos, ServiceDuThe, Conversation, Contemplation, Degustation, VenteDeJasmin }
        public Activite activite;
        public Transform corps, tete, brasGauche, brasDroit;
        public AudioClip[] bruitsOutil;
        [Tooltip("Conversation : décalage de phase (deux interlocuteurs parlent chacun leur tour).")]
        public float decalage;
        [Header("Vente de jasmin")]
        [Tooltip("Plateau de mechmoums tenu à hauteur de poitrine par la main gauche.")] public Transform plateau;
        [Tooltip("Bouquet que la main droite présente aux passants (visible pendant le geste).")] public Transform bouquetPresente;
        [Tooltip("Longueur épaule → paume (m).")] public float longueurBras = 0.55f;
        Transform _joueur; float _offre = -10f; Transform _tenu; float _recu; System.Action _fini; bool _commerce;
        AudioSource _son;
        Quaternion _bg, _bd, _te; Vector3 _corps; float _phase, _prochainCoup, _prochaineTete; Quaternion _teteCible;

        void Start()
        {
            _son = GetComponent<AudioSource>();
            if (brasGauche) _bg = brasGauche.localRotation; if (brasDroit) _bd = brasDroit.localRotation;
            if (tete) _te = tete.localRotation; if (corps) _corps = corps.localPosition;
            _phase = Random.Range(0f, 10f); _teteCible = _te;
            var m = FindAnyObjectByType<PlayerMotor>(); if (m) _joueur = m.transform;
        }

        void Update()
        {
            float t = Time.time + _phase;
            if (corps) corps.localPosition = _corps + Vector3.up * Mathf.Sin(t * 1.6f) * 0.006f; // respiration
            if (activite == Activite.TravailDuFil)
            {
                // les deux mains travaillent devant le ventre : la droite tord et coupe, la gauche tient l'ouvrage
                float geste = Mathf.Sin(t * 2.2f), coup = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 5.5f)), 6f);
                if (brasDroit) brasDroit.localRotation = _bd * Quaternion.Euler(-55f + geste * 12f - coup * 8f, 0, -18f + geste * 6f);
                if (brasGauche) brasGauche.localRotation = _bg * Quaternion.Euler(-48f + Mathf.Sin(t * 0.9f) * 5f, 0, 16f);
                if (tete) tete.localRotation = _te * Quaternion.Euler(24f + Mathf.Sin(t * 0.5f) * 4f, Mathf.Sin(t * 0.3f) * 10f, 0);
                if (Time.time > _prochainCoup)
                {
                    _prochainCoup = Time.time + Random.Range(1.2f, 3.5f);
                    if (_son && bruitsOutil != null && bruitsOutil.Length > 0) { _son.pitch = Random.Range(0.9f, 1.15f); _son.PlayOneShot(bruitsOutil[Random.Range(0, bruitsOutil.Length)], Random.Range(0.4f, 0.8f)); }
                }
            }
            else if (activite == Activite.ServiceDuThe)
            {
                // le cafetier verse le thé de haut : la théière monte lentement, le filet s'allonge, puis redescend
                float cycle = Mathf.Repeat(t, 7f) / 7f;
                float verse = Mathf.SmoothStep(0, 1, Mathf.Clamp01((cycle - 0.15f) * 4f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((cycle - 0.55f) * 4f)));
                if (brasDroit) brasDroit.localRotation = _bd * Quaternion.Euler(-40f - verse * 95f, 0, -8f - verse * 10f);
                if (brasGauche) brasGauche.localRotation = _bg * Quaternion.Euler(-55f + verse * 8f, 0, 18f);
                if (tete) tete.localRotation = _te * Quaternion.Euler(18f - verse * 12f, Mathf.Sin(t * 0.4f) * 8f, 0);
                if (verse > 0.7f && Time.time > _prochainCoup)
                {
                    _prochainCoup = Time.time + 6f;
                    if (_son && bruitsOutil != null && bruitsOutil.Length > 0) _son.PlayOneShot(bruitsOutil[Random.Range(0, bruitsOutil.Length)], 0.5f);
                }
            }
            else if (activite == Activite.Conversation)
            {
                // chacun son tour : celui qui parle gesticule et regarde l'autre, celui qui écoute hoche la tête
                float tour = Mathf.Sin((Time.time + decalage) * 0.45f);
                bool parle = tour > 0;
                float g = parle ? Mathf.Sin(t * 3.1f) * 0.5f + Mathf.Sin(t * 1.7f) * 0.5f : 0f;
                if (brasDroit) brasDroit.localRotation = Quaternion.Slerp(brasDroit.localRotation, _bd * Quaternion.Euler(parle ? -70f + g * 25f : -58f, 0, parle ? -25f + g * 15f : -10f), Time.deltaTime * 4f);
                if (brasGauche) brasGauche.localRotation = Quaternion.Slerp(brasGauche.localRotation, _bg * Quaternion.Euler(-56f, 0, 12f), Time.deltaTime * 3f);
                if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, _te * Quaternion.Euler(parle ? Mathf.Sin(t * 2f) * 4f : 6f + Mathf.Max(0, Mathf.Sin(t * 2.4f)) * 7f, parle ? 30f : 28f, 0), Time.deltaTime * 3f);
                if (!parle && Time.time > _prochainCoup && Random.value < 0.004f && _son && bruitsOutil != null && bruitsOutil.Length > 0)
                { _prochainCoup = Time.time + 8f; _son.PlayOneShot(bruitsOutil[Random.Range(0, bruitsOutil.Length)], 0.35f); }
            }
            else if (activite == Activite.Contemplation)
            {
                // debout face à la mer, les mains dans le dos, regard qui suit lentement l'horizon
                if (brasDroit) brasDroit.localRotation = _bd * Quaternion.Euler(18f, 0, 6f);
                if (brasGauche) brasGauche.localRotation = _bg * Quaternion.Euler(18f, 0, -6f);
                if (tete) tete.localRotation = _te * Quaternion.Euler(-3f + Mathf.Sin(t * 0.2f) * 3f, Mathf.Sin(t * 0.12f) * 30f, 0);
            }
            else if (activite == Activite.Degustation) Degustation(t);
            else if (activite == Activite.VenteDeJasmin) VenteDeJasmin(t);
            else
            {
                if (Time.time > _prochaineTete) { _teteCible = _te * Quaternion.Euler(Random.Range(-5f, 12f), Random.Range(-45f, 45f), 0); _prochaineTete = Time.time + Random.Range(2.5f, 7f); }
                if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, _teteCible, Time.deltaTime * 1.5f);
                // la main droite égrène le chapelet sur le genou
                if (brasDroit) brasDroit.localRotation = _bd * Quaternion.Euler(-62f + Mathf.Sin(t * 3f) * 3f, 0, -10f);
                if (brasGauche) brasGauche.localRotation = _bg * Quaternion.Euler(-58f, 0, 12f);
            }
        }
    
        Vector3 Main(Transform bras) => bras.TransformPoint(new Vector3(0, -longueurBras, 0.04f));

        /// <summary>Le client reçoit un objet (bambalouni) dans la main droite : il le porte à la bouche par petites bouchées, puis rend la main.</summary>
        public void Recevoir(Transform objet, System.Action fini) { if (_tenu != null) _fini?.Invoke(); _tenu = objet; _recu = Time.time; _fini = fini; }

        void Degustation(float t)
        {
            // il attend son tour, les mains jointes devant lui ; puis mange ce qu'on lui tend, à petites bouchées
            Quaternion bd = _bd * Quaternion.Euler(-30f, 0, 12f), bg = _bg * Quaternion.Euler(-32f, 0, -12f);
            Quaternion te = _te * Quaternion.Euler(4f + Mathf.Sin(t * 0.4f) * 3f, Mathf.Sin(t * 0.21f) * 25f, 0);
            if (_tenu != null)
            {
                float e = Time.time - _recu;
                float bouche = e < 1f ? 0f : Mathf.Pow(Mathf.Max(0, Mathf.Sin((e - 1f) * 1.3f)), 0.6f);
                bd = _bd * Quaternion.Euler(Mathf.Lerp(-55f, -125f, bouche), 0, Mathf.Lerp(10f, 32f, bouche));
                te = _te * Quaternion.Euler(Mathf.Lerp(18f, 4f, bouche), 0, 0);
                float reste = Mathf.Clamp01(1f - (e - 2f) / 7f);
                _tenu.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, reste);
                if (e > 9f) { var f = _fini; _tenu = null; _fini = null; f?.Invoke(); }
            }
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            if (brasDroit) brasDroit.localRotation = Quaternion.Slerp(brasDroit.localRotation, bd, k);
            if (brasGauche) brasGauche.localRotation = Quaternion.Slerp(brasGauche.localRotation, bg, k);
            if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, te, k * 0.5f);
        }

        void VenteDeJasmin(float t)
        {
            // le plateau tenu à plat par la main gauche ; la droite présente un bouquet à qui passe ; le regard suit le voyageur
            bool proche = _joueur != null && (_joueur.position - transform.position).sqrMagnitude < 5f * 5f;
            if (proche && Time.time - _offre > 7f) _offre = Time.time;
            else if (!proche && Time.time - _offre > 11f + _phase) _offre = Time.time;
            float o = Time.time - _offre;
            float offre = _commerce ? 0f : Mathf.SmoothStep(0, 1, Mathf.Clamp01(o / 0.6f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((o - 2.6f) / 0.7f)));
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            if (brasGauche) brasGauche.localRotation = Quaternion.Slerp(brasGauche.localRotation, _bg * Quaternion.Euler(-62f, 0, -26f), k);
            if (brasDroit) brasDroit.localRotation = Quaternion.Slerp(brasDroit.localRotation, _bd * Quaternion.Euler(Mathf.Lerp(-12f, -78f, offre) + Mathf.Sin(t * 2.4f) * 3f * offre, 0, Mathf.Lerp(6f, -6f, offre)), k);
            Quaternion regard = _te * Quaternion.Euler(4f, Mathf.Sin(t * 0.25f) * 35f, 0);
            if (proche && tete != null && tete.parent != null)
            {
                Vector3 d = tete.parent.InverseTransformDirection(_joueur.position + Vector3.up * 1.5f - tete.position);
                regard = _te * Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -15f, 20f), Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -70f, 70f), 0);
            }
            if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, regard, k * 0.5f);
            if (bouquetPresente) bouquetPresente.gameObject.SetActive(offre > 0.15f);
        }

        /// <summary>Pendant un achat : le vendeur ne fait plus son geste de présentation (l'achat pilote la main droite).</summary>
        public void Commerce(bool actif) { _commerce = actif; }

        void LateUpdate()
        {
            if (activite == Activite.VenteDeJasmin)
            {
                if (plateau && brasGauche) { plateau.position = Main(brasGauche) + transform.right * 0.12f + Vector3.up * 0.03f; plateau.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); }
                if (bouquetPresente && brasDroit && bouquetPresente.gameObject.activeSelf) { bouquetPresente.position = Main(brasDroit); bouquetPresente.rotation = brasDroit.rotation * Quaternion.Euler(180, 0, 0); }
            }
            if (activite == Activite.Degustation && _tenu != null && brasDroit) { _tenu.position = Main(brasDroit) + Vector3.up * 0.03f; _tenu.rotation = brasDroit.rotation * Quaternion.Euler(90, 0, 0); }
        }
    }
}

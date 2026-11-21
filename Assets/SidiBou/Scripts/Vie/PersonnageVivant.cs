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
        public enum Activite { TravailDuFil, AssisAuRepos, ServiceDuThe, Conversation, Contemplation }
        public Activite activite;
        public Transform corps, tete, brasGauche, brasDroit;
        public AudioClip[] bruitsOutil;
        [Tooltip("Conversation : décalage de phase (deux interlocuteurs parlent chacun leur tour).")]
        public float decalage;
        AudioSource _son;
        Quaternion _bg, _bd, _te; Vector3 _corps; float _phase, _prochainCoup, _prochaineTete; Quaternion _teteCible;

        void Start()
        {
            _son = GetComponent<AudioSource>();
            if (brasGauche) _bg = brasGauche.localRotation; if (brasDroit) _bd = brasDroit.localRotation;
            if (tete) _te = tete.localRotation; if (corps) _corps = corps.localPosition;
            _phase = Random.Range(0f, 10f); _teteCible = _te;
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
            else
            {
                if (Time.time > _prochaineTete) { _teteCible = _te * Quaternion.Euler(Random.Range(-5f, 12f), Random.Range(-45f, 45f), 0); _prochaineTete = Time.time + Random.Range(2.5f, 7f); }
                if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, _teteCible, Time.deltaTime * 1.5f);
                // la main droite égrène le chapelet sur le genou
                if (brasDroit) brasDroit.localRotation = _bd * Quaternion.Euler(-62f + Mathf.Sin(t * 3f) * 3f, 0, -10f);
                if (brasGauche) brasGauche.localRotation = _bg * Quaternion.Euler(-58f, 0, 12f);
            }
        }
    }
}

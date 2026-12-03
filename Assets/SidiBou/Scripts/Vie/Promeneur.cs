using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Habitant qui marche tranquillement d'un point à l'autre (aller-retour), avec de courtes pauses :
    /// pas alternés, balancement des bras, léger rebond du corps, bruit de pas discret. Sans collision avec le joueur.
    /// </summary>
    public class Promeneur : MonoBehaviour
    {
        public Vector3[] points;
        public float vitesse = 0.85f, pause = 3f;
        public Transform corps, tete, brasGauche, brasDroit, piedGauche, piedDroit;
        public AudioClip[] pas;
        [Tooltip("Arrêté sur place (un achat, une conversation) : il ne marche plus, ne regarde plus autour.")] public bool enPause;
        AudioSource _son;
        int _i, _sens = 1; float _attente; float _phase;
        Quaternion _bg, _bd; Vector3 _pg, _pd, _c;

        void Start()
        {
            _son = GetComponent<AudioSource>();
            if (brasGauche) _bg = brasGauche.localRotation; if (brasDroit) _bd = brasDroit.localRotation;
            if (piedGauche) _pg = piedGauche.localPosition; if (piedDroit) _pd = piedDroit.localPosition; if (corps) _c = corps.localPosition;
            if (points != null && points.Length > 0) transform.position = points[0];
        }

        void Update()
        {
            if (points == null || points.Length < 2) return;
            if (enPause) { Poser(0f); return; }
            if (_attente > 0)
            {
                _attente -= Time.deltaTime; Poser(0f);
                if (tete) tete.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 0.6f) * 35f, 0);
                return;
            }
            Vector3 cible = points[_i];
            Vector3 d = cible - transform.position; d.y = 0;
            if (d.magnitude < 0.05f)
            {
                _i += _sens;
                if (_i >= points.Length || _i < 0) { _sens = -_sens; _i += 2 * _sens; _attente = pause; }
                return;
            }
            var dir = d.normalized;
            transform.position += dir * Mathf.Min(d.magnitude, vitesse * Time.deltaTime);
            var p = transform.position; p.y = Mathf.Lerp(p.y, cible.y, Time.deltaTime * 3f); transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
            if (tete) tete.localRotation = Quaternion.Slerp(tete.localRotation, Quaternion.identity, Time.deltaTime * 2f);
            Poser(1f);
        }

        void Poser(float marche)
        {
            float prev = _phase;
            _phase += Time.deltaTime * vitesse * 5.2f * marche;
            float s = Mathf.Sin(_phase) * marche;
            if (piedGauche) piedGauche.localPosition = _pg + new Vector3(0, Mathf.Max(0, s) * 0.06f, s * 0.16f);
            if (piedDroit) piedDroit.localPosition = _pd + new Vector3(0, Mathf.Max(0, -s) * 0.06f, -s * 0.16f);
            if (brasGauche) brasGauche.localRotation = _bg * Quaternion.Euler(-s * 18f, 0, 0);
            if (brasDroit) brasDroit.localRotation = _bd * Quaternion.Euler(s * 18f, 0, 0);
            if (corps) corps.localPosition = _c + Vector3.up * Mathf.Abs(Mathf.Cos(_phase)) * 0.025f * marche;
            // un pas à chaque demi-période
            if (marche > 0 && Mathf.FloorToInt(prev / Mathf.PI) != Mathf.FloorToInt(_phase / Mathf.PI) && _son && pas != null && pas.Length > 0)
                _son.PlayOneShot(pas[Random.Range(0, pas.Length)], Random.Range(0.25f, 0.4f));
        }
    }
}

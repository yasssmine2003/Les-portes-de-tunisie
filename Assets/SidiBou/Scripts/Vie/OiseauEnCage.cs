using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Oiseau dans sa cage (canari ou chardonneret, le « maknine » que les Tunisois gardent pour son chant) :
    /// il saute d'un perchoir à l'autre, tourne la tête, lisse ses plumes et chante de temps en temps.
    /// Les perchoirs sont des positions locales dans la cage ; le chant est joué par l'AudioSource de l'oiseau.
    /// </summary>
    public class OiseauEnCage : MonoBehaviour
    {
        public Vector3[] perchoirs = { Vector3.zero };
        public Transform tete, ailes;
        public AudioClip[] chants;
        [Range(0, 1)] public float probabiliteChant = 0.35f;
        AudioSource _son;
        int _perchoir; float _prochainSaut, _prochaineTete, _prochainChant;
        Vector3 _depart, _arrivee; float _tSaut = 1f;
        Quaternion _teteCible = Quaternion.identity; float _cap, _capCible;

        void Start()
        {
            _son = GetComponent<AudioSource>();
            transform.localPosition = perchoirs[0];
            _depart = _arrivee = perchoirs[0];
            _prochainSaut = Time.time + Random.Range(1f, 4f);
            _prochainChant = Time.time + Random.Range(2f, 9f);
            _cap = _capCible = Random.Range(0f, 360f);
        }

        /// <summary>Fait chanter l'oiseau tout de suite (événement de jeu).</summary>
        public void Chanter()
        {
            if (_son == null) _son = GetComponent<AudioSource>();
            if (_son != null && chants != null && chants.Length > 0) _son.PlayOneShot(chants[Random.Range(0, chants.Length)], 1f);
        }

        void Update()
        {
            float t = Time.time;
            if (t > _prochainSaut && perchoirs.Length > 1)
            {
                int n = Random.Range(0, perchoirs.Length - 1); if (n >= _perchoir) n++;
                _perchoir = n; _depart = transform.localPosition; _arrivee = perchoirs[n]; _tSaut = 0f;
                _capCible = Mathf.Atan2(_arrivee.x - _depart.x, _arrivee.z - _depart.z) * Mathf.Rad2Deg + Random.Range(-40f, 40f);
                _prochainSaut = t + Random.Range(1.5f, 5.5f);
            }
            if (_tSaut < 1f)
            {
                _tSaut = Mathf.Min(1f, _tSaut + Time.deltaTime / 0.28f);
                var p = Vector3.Lerp(_depart, _arrivee, _tSaut); p.y += Mathf.Sin(_tSaut * Mathf.PI) * 0.035f;
                transform.localPosition = p;
                if (ailes) ailes.localScale = new Vector3(1f + Mathf.Abs(Mathf.Sin(t * 60f)) * 0.9f, 1f, 1f);
            }
            else if (ailes) ailes.localScale = Vector3.one;
            _cap = Mathf.LerpAngle(_cap, _capCible, Time.deltaTime * 6f);
            transform.localRotation = Quaternion.Euler(0, _cap, 0);
            if (tete)
            {
                if (t > _prochaineTete) { _teteCible = Quaternion.Euler(Random.Range(-25f, 20f), Random.Range(-70f, 70f), Random.Range(-15f, 15f)); _prochaineTete = t + Random.Range(0.25f, 1.4f); }
                tete.localRotation = Quaternion.Slerp(tete.localRotation, _teteCible, Time.deltaTime * 14f);
            }
            if (t > _prochainChant)
            {
                _prochainChant = t + Random.Range(4f, 14f);
                if (_son != null && chants != null && chants.Length > 0 && Random.value < probabiliteChant + 0.4f)
                {
                    _son.pitch = Random.Range(0.92f, 1.1f);
                    _son.PlayOneShot(chants[Random.Range(0, chants.Length)], Random.Range(0.6f, 1f));
                }
            }
        }
    }
}

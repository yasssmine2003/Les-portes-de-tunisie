using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>Goéland qui plane en larges cercles au-dessus de la pente, battements d'ailes intermittents, cri de temps en temps.</summary>
    public class VolGoeland : MonoBehaviour
    {
        public Vector3 centre; public float rayon = 18f, vitesse = 6f, hauteurVariation = 4f;
        public Transform aileGauche, aileDroite;
        public AudioClip[] cris;
        AudioSource _son; float _angle, _prochainCri, _phase;
        void Start() { _son = GetComponent<AudioSource>(); _angle = Random.Range(0f, 360f); _phase = Random.Range(0f, 10f); _prochainCri = Time.time + Random.Range(3f, 12f); }
        void Update()
        {
            _angle += vitesse / rayon * Mathf.Rad2Deg * Time.deltaTime;
            float a = _angle * Mathf.Deg2Rad, t = Time.time + _phase;
            var p = centre + new Vector3(Mathf.Cos(a) * rayon, Mathf.Sin(t * 0.21f) * hauteurVariation, Mathf.Sin(a) * rayon * 0.7f);
            var dir = p - transform.position;
            transform.position = p;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, -18f);
            // battements par séries, puis vol plané
            float bat = Mathf.Sin(t * 0.35f) > 0.55f ? Mathf.Sin(t * 9f) * 28f : Mathf.Sin(t * 1.1f) * 4f;
            if (aileGauche) aileGauche.localRotation = Quaternion.Euler(0, 0, 8f + bat);
            if (aileDroite) aileDroite.localRotation = Quaternion.Euler(0, 0, -8f - bat);
            if (Time.time > _prochainCri && _son && cris != null && cris.Length > 0)
            { _prochainCri = Time.time + Random.Range(7f, 18f); _son.pitch = Random.Range(0.9f, 1.1f); _son.PlayOneShot(cris[Random.Range(0, cris.Length)], 0.7f); }
        }
    }
}

using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// L'huile qui frémit dans la poêle : de petites bulles naissent, gonflent et crèvent à la surface (enfants « Bulle_* »),
    /// et la boucle du gresillement varie doucement de volume.
    /// </summary>
    public class FremissementHuile : MonoBehaviour
    {
        public float rayon = 0.2f, tailleBulle = 0.008f;
        public AudioSource gresillement;
        Transform[] _bulles; float[] _vie, _duree;

        void Start()
        {
            int n = 0; foreach (Transform c in transform) if (c.name.StartsWith("Bulle")) n++;
            _bulles = new Transform[n]; _vie = new float[n]; _duree = new float[n];
            int i = 0; foreach (Transform c in transform) if (c.name.StartsWith("Bulle")) { _bulles[i] = c; Renaitre(i); _vie[i] = Random.Range(0f, _duree[i]); i++; }
        }

        void Renaitre(int i)
        {
            float a = Random.Range(0f, Mathf.PI * 2), r = Mathf.Sqrt(Random.value) * rayon;
            _bulles[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            _duree[i] = Random.Range(0.25f, 0.9f); _vie[i] = 0;
        }

        void Update()
        {
            for (int i = 0; i < _bulles.Length; i++)
            {
                _vie[i] += Time.deltaTime;
                float u = _vie[i] / _duree[i];
                if (u >= 1f) { Renaitre(i); u = 0; }
                _bulles[i].localScale = Vector3.one * tailleBulle * Mathf.Sin(u * Mathf.PI) * (0.6f + (i % 3) * 0.3f);
            }
            if (gresillement) gresillement.volume = 0.45f + Mathf.PerlinNoise(Time.time * 0.4f, 0.3f) * 0.25f;
        }
    }
}

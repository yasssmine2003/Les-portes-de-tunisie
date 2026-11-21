using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>Balancement doux dans le vent (feuillages, linges, cages suspendues). Désynchronisé par objet.</summary>
    public class BalancementVent : MonoBehaviour
    {
        public float amplitude = 2.5f, vitesse = 0.8f;
        public Vector3 axe = new Vector3(1, 0, 0.4f);
        Quaternion _base; float _phase;
        void Start() { _base = transform.localRotation; _phase = Random.Range(0f, 100f); }
        void Update()
        {
            float t = Time.time * vitesse + _phase;
            // deux fréquences superposées + rafales lentes : le mouvement ne paraît jamais mécanique
            float rafale = 0.6f + 0.4f * Mathf.PerlinNoise(t * 0.15f, _phase);
            float a = (Mathf.Sin(t) * 0.7f + Mathf.Sin(t * 2.3f + 1.7f) * 0.3f) * amplitude * rafale;
            transform.localRotation = _base * Quaternion.AngleAxis(a, axe.normalized);
        }
    }
}

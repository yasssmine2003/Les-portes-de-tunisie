using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Sable soulevé par le vent autour du voyageur : le système de particules (en coordonnées monde) suit le joueur,
    /// et son émission suit des rafales lentes (même rythme que le son du vent). Le terrain n'est pas touché.
    /// </summary>
    public class SaharaSableVole : MonoBehaviour
    {
        public Transform suivre;
        public ParticleSystem ras;          // voile de sable au ras du sol
        public float emissionBase = 14f, emissionRafale = 46f;
        [Tooltip("Période moyenne des rafales (s).")] public float periode = 11f;

        void LateUpdate()
        {
            if (suivre != null) transform.position = suivre.position;
            if (ras == null) return;
            float t = Time.time / periode;
            float rafale = Mathf.Clamp01(Mathf.PerlinNoise(t, 0.37f) * 1.6f - 0.45f);
            var em = ras.emission; em.rateOverTime = emissionBase + emissionRafale * rafale * rafale;
        }
    }
}

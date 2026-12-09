using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Un dromadaire au repos : le cou et la tête bougent lentement (il regarde autour de lui, baisse la tête, la relève).
    /// Trois os seulement (Cou1, Cou2, Tete), un bruit lent ; rien n'est calculé quand l'animal n'est pas à l'écran.
    /// </summary>
    public class DromadaireVivant : MonoBehaviour
    {
        [Tooltip("Pose de base, en degrés (x : tête baissée, y : tournée à droite), répartie sur le cou et la tête.")]
        public Vector2 pose;
        [Range(0f, 2f)] public float amplitude = 1f;
        public float graine;

        static readonly string[] Noms = { "Cou1", "Cou2", "Tete" };
        static readonly float[] Parts = { 0.35f, 0.35f, 0.30f };
        Transform[] _os;
        Quaternion[] _repos;
        Vector3[] _axeX, _axeY;
        Renderer[] _rendus;

        void Start()
        {
            _os = new Transform[3]; _repos = new Quaternion[3]; _axeX = new Vector3[3]; _axeY = new Vector3[3];
            foreach (var t in GetComponentsInChildren<Transform>())
                for (int i = 0; i < 3; i++) if (t.name == Noms[i]) _os[i] = t;
            for (int i = 0; i < 3; i++)
            {
                if (_os[i] == null) { enabled = false; return; }
                _repos[i] = _os[i].localRotation;
                _axeX[i] = Quaternion.Inverse(_os[i].rotation) * transform.right;
                _axeY[i] = Quaternion.Inverse(_os[i].rotation) * transform.up;
            }
            _rendus = GetComponentsInChildren<SkinnedMeshRenderer>();
            if (graine == 0f) graine = Random.Range(0f, 100f);
            Appliquer(0f, 0f);
        }

        void LateUpdate()
        {
            bool vu = false;
            foreach (var r in _rendus) if (r.isVisible) { vu = true; break; }
            if (!vu) return;
            float t = Time.time * 0.18f + graine;
            // le regard change par moments, puis reste posé
            float lacet = (Mathf.PerlinNoise(t, graine) - 0.5f) * 2f * 22f;
            float tangage = (Mathf.PerlinNoise(graine, t * 0.7f) - 0.5f) * 2f * 9f + Mathf.Sin(Time.time * 0.9f + graine) * 0.8f;
            Appliquer(tangage * amplitude, lacet * amplitude);
        }

        void Appliquer(float tangage, float lacet)
        {
            for (int i = 0; i < 3; i++)
                _os[i].localRotation = _repos[i]
                    * Quaternion.AngleAxis((pose.x + tangage) * Parts[i], _axeX[i])
                    * Quaternion.AngleAxis((pose.y + lacet) * Parts[i], _axeY[i]);
        }
    }
}

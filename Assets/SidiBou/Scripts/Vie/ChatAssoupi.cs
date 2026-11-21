using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>Chat assoupi au soleil : respiration lente, queue qui bat parfois, oreille qui frémit.</summary>
    public class ChatAssoupi : MonoBehaviour
    {
        public Transform corps, tete, queue;
        Vector3 _echelle; Quaternion _queue, _tete; float _prochainBattement, _tBattement = 1f;
        void Start() { if (corps) _echelle = corps.localScale; if (queue) _queue = queue.localRotation; if (tete) _tete = tete.localRotation; }
        void Update()
        {
            float t = Time.time;
            if (corps) corps.localScale = new Vector3(_echelle.x * (1f + Mathf.Sin(t * 1.3f) * 0.025f), _echelle.y * (1f + Mathf.Sin(t * 1.3f) * 0.035f), _echelle.z);
            if (t > _prochainBattement) { _prochainBattement = t + Random.Range(3f, 9f); _tBattement = 0f; }
            if (_tBattement < 1f) _tBattement += Time.deltaTime / 1.2f;
            if (queue) queue.localRotation = _queue * Quaternion.Euler(0, Mathf.Sin(_tBattement * Mathf.PI * 3f) * 25f * (1f - _tBattement), 0);
            if (tete) tete.localRotation = _tete * Quaternion.Euler(0, 0, Mathf.Sin(t * 0.4f) * 2f);
        }
    }
}

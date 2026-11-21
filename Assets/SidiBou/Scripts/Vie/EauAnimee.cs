using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Fait glisser lentement la texture et la carte de normales de la mer (houle) sans modifier le matériau partagé :
    /// le décalage passe par un MaterialPropertyBlock propre à ce rendu.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class EauAnimee : MonoBehaviour
    {
        public Vector2 vitesse = new Vector2(0.004f, 0.0025f);
        Renderer _r; MaterialPropertyBlock _mpb; Vector4 _st; static readonly int ST = Shader.PropertyToID("_BaseMap_ST");
        void Start()
        {
            _r = GetComponent<Renderer>(); _mpb = new MaterialPropertyBlock();
            var m = _r.sharedMaterial; var s = m != null ? m.GetTextureScale("_BaseMap") : Vector2.one;
            _st = new Vector4(s.x, s.y, 0, 0);
        }
        void Update()
        {
            _st.z = Mathf.Repeat(Time.time * vitesse.x, 1f); _st.w = Mathf.Repeat(Time.time * vitesse.y, 1f);
            _r.GetPropertyBlock(_mpb); _mpb.SetVector(ST, _st); _r.SetPropertyBlock(_mpb);
        }
    }
}

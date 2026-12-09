using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Rides de l'eau de l'oasis : les deux cartes de normales défilent lentement en sens contraires
    /// (bloc de propriétés du rendu, le matériau partagé n'est jamais modifié). Aucun calcul par sommet.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class EauOasis : MonoBehaviour
    {
        public Vector2 vitesse = new Vector2(0.010f, 0.006f);
        public Vector2 vitesseDetail = new Vector2(-0.016f, 0.011f);
        public float tuile = 0.085f, tuileDetail = 0.23f;

        static readonly int BaseST = Shader.PropertyToID("_BaseMap_ST");
        static readonly int DetailST = Shader.PropertyToID("_DetailAlbedoMap_ST");
        Renderer _rendu; MaterialPropertyBlock _bloc;

        void Awake() { _rendu = GetComponent<Renderer>(); _bloc = new MaterialPropertyBlock(); }

        void Update()
        {
            float t = Time.time;
            _rendu.GetPropertyBlock(_bloc);
            _bloc.SetVector(BaseST, new Vector4(tuile, tuile, vitesse.x * t % 1f, vitesse.y * t % 1f));
            _bloc.SetVector(DetailST, new Vector4(tuileDetail, tuileDetail, vitesseDetail.x * t % 1f, vitesseDetail.y * t % 1f));
            _rendu.SetPropertyBlock(_bloc);
        }
    }
}

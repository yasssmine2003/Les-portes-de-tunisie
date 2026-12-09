using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Réglages de rendu propres à la scène du Sahara, appliqués tant que la scène est chargée puis restaurés :
    /// les dunes projettent des ombres de plus de 100 m au soleil bas, alors que le projet (ruelles de la médina et de
    /// Sidi Bou Saïd) règle la distance d'ombre à 45 m. L'asset URP partagé n'est jamais enregistré avec ces valeurs.
    /// </summary>
    [ExecuteAlways]
    public class SaharaReglagesRendu : MonoBehaviour
    {
        [Tooltip("Distance d'ombre (m) dans le désert.")] public float distanceOmbre = 420f;
        [Tooltip("Découpage des 4 cascades (fractions de la distance d'ombre).")] public Vector3 cascades = new Vector3(0.04f, 0.13f, 0.38f);

        static bool _applique;
        static float _distance; static int _nombre; static Vector3 _decoupe; static float _bord;

        void OnEnable()
        {
            if (_applique || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a)) return;
            _distance = a.shadowDistance; _nombre = a.shadowCascadeCount; _decoupe = a.cascade4Split; _bord = a.cascadeBorder;
            a.shadowDistance = distanceOmbre; a.shadowCascadeCount = 4; a.cascade4Split = cascades; a.cascadeBorder = 0.08f;
            _applique = true;
        }

        void OnDisable()
        {
            if (!_applique || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a)) return;
            a.shadowDistance = _distance; a.shadowCascadeCount = _nombre; a.cascade4Split = _decoupe; a.cascadeBorder = _bord;
            _applique = false;
        }
    }
}

using System.Linq;
using PortesDeTunisie.EditorTools;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// La porte du désert : à l'ouverture, on ne voit plus Sidi Bou par l'embrasure. Un voile de lumière du Sud (qui n'existe
    /// que porte ouverte) remplit la baie, comme la lumière de la mer derrière Bab el Bhar.
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        const string MatVoile = "Assets/SidiBou/Materials/Rue/M_SB_VoileLumiere.mat";
        public static readonly Color LumiereDuSud = new(3.2f, 2.45f, 1.55f);

        /// <summary>Le voile de lumière, au-delà du débattement du vantail, plus large que la baie (tranches cachées par le mur).</summary>
        public static MeshRenderer VoileDeLumiere(Transform portail)
        {
            var ancien = portail.Find("Voile_Lumiere"); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Voile_Lumiere";
            q.transform.SetParent(portail, false);
            // face visible (−Z local) tournée vers la terrasse ; le bas descend sous le seuil (l'escalier plonge derrière)
            q.transform.localPosition = new Vector3(0f, 1.0f, 1.85f);
            q.transform.localRotation = Quaternion.identity;
            q.transform.localScale = new Vector3(2.6f, 4.0f, 1f);
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatVoile);
            if (m == null) { m = new Material(MedinaDoors.BabSeaLight()) { name = "M_SB_VoileLumiere" }; AssetDatabase.CreateAsset(m, MatVoile); }
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.enabled = false;   // n'existe que porte ouverte
            GameObjectUtility.SetStaticEditorFlags(q, 0);
            return r;
        }

        /// <summary>Appelé par l'installation de la porte du désert : voile, arrivée du retour, préfab.</summary>
        static string DeuxSens(Transform portail, TravelDoor door, Transform cams)
        {
            var voile = VoileDeLumiere(portail);
            door.seaGlow = new Renderer[] { voile };
            door.seaGlowColor = LumiereDuSud;
            door.hideGlowWhenDark = true;
            door.crossPoint.position = portail.TransformPoint(new Vector3(0, 0, 1.1f));
            EditorUtility.SetDirty(door);
            // l'ancien retour du Sahara (abandonné) : point d'arrivée et caméra retirés
            var parent = door.transform.parent != null ? door.transform.parent : door.transform;
            var ancien = parent.Find("PointDArrivee_RetourDuDesert"); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            var cam = cams != null ? cams.Find("Retour_Desert_Porte") : null; if (cam != null) Object.DestroyImmediate(cam.gameObject);
            return "voile de lumière posé dans la baie";
        }
    }
}

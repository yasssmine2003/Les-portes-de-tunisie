using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Le gros plan de la planche du cloutier : la caméra se place entre le voyageur et la planche, à hauteur des cases,
    /// et cadre la tablette (les poinçons), les quatre cases et le bas du volet. Le voyageur se tient un pas en retrait,
    /// derrière la caméra : il ne masque plus la planche. L'olivier en bac de la placette voisine est retiré.
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        const float XMurPlanche = 14.25f, PlancheCamFov = 60f;
        static Vector3 PlancheCamPos(float zPlanche) => new(XMurPlanche + 0.95f, YD + 1.3f, zPlanche);
        static Vector3 PlancheCamVise(float zPlanche) => new(XMurPlanche, YD + 1.12f, zPlanche);
        static Vector3 PlanchePose(float zPlanche) => new(XMurPlanche + 1.3f, YD, zPlanche);

        /// <summary>Sur la scène déjà construite : nouveau plan de la planche, pose du voyageur, olivier retiré. Commande « planchevue ».</summary>
        public static string InstallerPlancheVue()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            int retires = 0;
            foreach (var t in all.Where(t => t != null && (t.name == "Olivier" || t.name == "Bac_Olivier") && t.parent != null && t.parent.name == "Placette_DuCafe").ToList())
            { Object.DestroyImmediate(t.gameObject); retires++; }

            var planche = all.FirstOrDefault(t => t != null && t.name == "Planche_DuCloutier");
            if (planche == null) return "ÉCHEC : planche introuvable";
            float z = planche.position.z;
            var cam = all.FirstOrDefault(t => t != null && t.name == "CM_Defi_Planche")?.GetComponent<CinemachineCamera>();
            if (cam != null)
            {
                var p = PlancheCamPos(z);
                cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(PlancheCamVise(z) - p));
                var lens = cam.Lens; lens.FieldOfView = PlancheCamFov; lens.NearClipPlane = 0.05f; cam.Lens = lens;
                EditorUtility.SetDirty(cam); EditorUtility.SetDirty(cam.transform);
            }
            var station = planche.GetComponent<ChallengeStation>();
            if (station != null)
            {
                var pose = all.FirstOrDefault(t => t != null && t.name == "Pose_Planche");
                if (pose == null) { pose = new GameObject("Pose_Planche").transform; pose.SetParent(station.interactionPoint != null ? station.interactionPoint.parent : planche.parent, false); }
                pose.position = PlanchePose(z);
                station.standPoint = pose;
                EditorUtility.SetDirty(station);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"planche : caméra {(cam != null ? "recadrée" : "INTROUVABLE")}, pose du voyageur {(station != null ? "reculée" : "INTROUVABLE")}, olivier retiré ({retires} objet(s))";
        }
    }
}

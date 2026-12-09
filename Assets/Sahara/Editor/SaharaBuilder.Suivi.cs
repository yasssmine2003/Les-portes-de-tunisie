using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    public static partial class SaharaBuilder
    {
        /// <summary>
        /// Caméra de suivi rapprochée : derrière le voyageur, à ≈ 5 m, un peu au-dessus de l'épaule. Elle le suit
        /// « paresseusement » (elle ne tourne pas d'un coup quand il tourne) et s'avance quand une paroi ou une dune
        /// la cache. Sa zone couvre tout l'erg avec la priorité la plus haute : les plans fixes ne servent plus en jeu
        /// (ils restent pour les captures de revue).
        /// </summary>
        static void ConfigurerSuiviProche(CinemachineCamera cam, Transform joueur)
        {
            var zone = cam.GetComponentInParent<CameraZone>();
            if (zone != null) zone.priority = 100;
            foreach (var c in cam.GetComponents<CinemachineComponentBase>()) Object.DestroyImmediate(c);
            foreach (var c in cam.GetComponents<CinemachineDeoccluder>()) Object.DestroyImmediate(c);

            var cible = joueur.Find("CameraTarget") ?? joueur;
            cam.Follow = joueur; cam.LookAt = cible;
            var lens = cam.Lens; lens.FieldOfView = 55f; lens.NearClipPlane = 0.1f; cam.Lens = lens;

            var suivi = cam.gameObject.AddComponent<CinemachineFollow>();
            suivi.FollowOffset = new Vector3(0f, 2.1f, -4.8f);
            var ts = suivi.TrackerSettings;
            ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.LazyFollow;
            ts.PositionDamping = new Vector3(0.5f, 0.35f, 0.6f);
            suivi.TrackerSettings = ts;

            var comp = cam.gameObject.AddComponent<CinemachineRotationComposer>();
            comp.Damping = new Vector2(0.35f, 0.3f);
            var cs = comp.Composition;
            cs.ScreenPosition = new Vector2(0f, -0.08f);          // le voyageur un peu sous le centre : on voit loin devant
            cs.DeadZone.Enabled = true; cs.DeadZone.Size = new Vector2(0.06f, 0.05f);
            cs.HardLimits.Enabled = false;
            comp.Composition = cs;
            comp.CenterOnActivate = true;

            var deo = cam.gameObject.AddComponent<CinemachineDeoccluder>();
            deo.CollideAgainst = 1;                                 // couche Default : terrain, parois de la maison
            deo.MinimumDistanceFromTarget = 0.6f;
            var av = deo.AvoidObstacles;
            av.Enabled = true; av.DistanceLimit = 0f; av.MinimumOcclusionTime = 0f; av.CameraRadius = 0.25f;
            av.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PreserveCameraHeight;
            av.MaximumEffort = 4; av.SmoothingTime = 0.3f; av.Damping = 0.4f; av.DampingWhenOccluded = 0.1f;
            deo.AvoidObstacles = av;
            EditorUtility.SetDirty(cam);
        }

        /// <summary>Point de départ : en haut de la tranchée de la maison troglodyte, à une dizaine de mètres, face à elle.</summary>
        public static (Vector3 pos, Quaternion rot) DepartPresDeLaMaison()
        {
            float az = MatmataSA.AzEntree * Mathf.Deg2Rad;
            var d = new Vector3(Mathf.Sin(az), 0f, Mathf.Cos(az));
            var p = MatmataSA.Origine + d * (MatmataSA.FinTranchee + 11f) + Vector3.Cross(Vector3.up, d) * 3f;
            p = Sol(p.x, p.z, 0.05f);
            var vers = MatmataSA.Origine - p; vers.y = 0f;
            return (p, Quaternion.LookRotation(vers));
        }

        /// <summary>Commande « suivi » : caméra rapprochée et départ près de la maison, dans la scène déjà construite.</summary>
        public static string InstallerSuiviEtDepart()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            if (racine == null) return "ÉCHEC : racine introuvable";
            _env = racine.Find("Environnement"); _jeu = racine.Find("Gameplay");
            var joueur = racine.Find("Gameplay/Player_Voyageur");
            var spawn = racine.Find("Gameplay/PlayerSpawn");
            var cam = racine.Find("_Cameras/Zones/Zone_Erg_Suivi")?.GetComponentInChildren<CinemachineCamera>();
            if (joueur == null || spawn == null || cam == null) return "ÉCHEC : voyageur, départ ou caméra de suivi introuvable";

            var (p, r) = DepartPresDeLaMaison();
            spawn.position = p;
            joueur.SetPositionAndRotation(p, r);
            var sable = racine.Find("Environnement/Ambiance/SableVole"); if (sable != null) sable.position = p;
            var main = racine.Find("_Cameras/Main Camera");
            if (main != null) main.SetPositionAndRotation(p - r * Vector3.forward * 4.8f + Vector3.up * 2.1f, r);
            ConfigurerSuiviProche(cam, joueur);
            cam.transform.SetPositionAndRotation(p - r * Vector3.forward * 4.8f + Vector3.up * 2.1f, r);

            // la carte reprend le nouveau point de départ
            _terrainMatmata = _env.Find("Erg")?.GetComponentsInChildren<Terrain>().FirstOrDefault(t => t.name == "Erg_0_0");
            string carte = InstallerCarte(racine);

            EditorSceneManager.MarkSceneDirty(joueur.gameObject.scene);
            EditorSceneManager.SaveScene(joueur.gameObject.scene);
            return $"départ déplacé en ({p.x:0}, {p.z:0}), à {Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(MatmataSA.Centre.x, 0, MatmataSA.Centre.y)):0} m de la cour ; caméra de suivi rapprochée (4,8 m derrière, 2,1 m au-dessus) ; {carte}";
        }
    }
}

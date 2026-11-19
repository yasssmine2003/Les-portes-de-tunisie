using System.Linq;
using PortesDeTunisie.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Installs the autonomous exploration in the Medina scene: one "Gameplay/AutonomousExploration" object
    /// (controller, navigation, interaction handler, report, HUD) and its route. Stops are placed from what is actually
    /// built: discoveries are found by name and used through the interaction system, doors and shops are looked up
    /// in the hierarchy; a stop whose target is missing is skipped (and logged). Idempotent: only that object is rebuilt.
    /// Route plan (world coordinates, see SceneInspector): street z -6..31 → square z 32..47 → Zitouna gateway (x 4.5, z 34.25)
    /// → souk lane x 7.5..28.5 → forecourt → steps and loggia x 36..41.6 → courtyard → prayer hall → minaret.
    /// </summary>
    public static class AutonomousExplorationInstaller
    {
        const string ObjectName = "AutonomousExploration";

        [MenuItem("Tools/Portes de Tunisie/Install Autonomous Exploration", priority = 6)]
        public static void InstallMenu()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MedinaStreetBuilder.ScenePath) scene = EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            Debug.Log(Install(scene));
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Tools/Portes de Tunisie/Run Autonomous Exploration Playtest", priority = 23)]
        public static void StartAutonomousPlaytest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            ChallengeTestTools.UseEphemeralSave(); // Phase 1: tests start from a fresh in-memory save
            SessionState.SetBool(AutonomousPlayerController.AutoStartFlag, true);
            EditorApplication.EnterPlaymode();
        }

        public static string Install(Scene scene)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "MEDINA_01_MainStreet");
            if (root == null) return "[Exploration] Scene root MEDINA_01_MainStreet not found.";
            var gameplay = root.transform.Find("Gameplay");
            if (gameplay == null) return "[Exploration] Gameplay not installed (run Install Gameplay first).";
            var old = gameplay.Find(ObjectName); if (old) Object.DestroyImmediate(old.gameObject);

            var log = new System.Text.StringBuilder();
            log.AppendLine(FixStaleSquareBench(root.transform));

            var go = new GameObject(ObjectName);
            go.transform.SetParent(gameplay, false);
            go.AddComponent<MedinaNavigationManager>();
            go.AddComponent<AutonomousInteractionHandler>();
            go.AddComponent<ExplorationReport>();
            go.AddComponent<AutonomousExplorationHUD>();
            var ctrl = go.AddComponent<AutonomousPlayerController>();
            var player = root.GetComponentsInChildren<PlayerMotor>(true).FirstOrDefault();
            ctrl.motor = player; ctrl.interactor = player ? player.GetComponent<PlayerInteractor>() : null;

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(go.transform, false);
            var route = routeGo.AddComponent<ExplorationRoute>();
            ctrl.route = route;

            var all = root.GetComponentsInChildren<Transform>(true);
            Transform Find(string n) => all.FirstOrDefault(t => t.name == n);
            Interactable Disc(string n) => root.GetComponentsInChildren<Interactable>(true).FirstOrDefault(i => i.name == n);
            int count = 0;

            ExplorationWaypoint Stop(string name, string area, ExplorationWaypoint.Kind kind, Vector3 stand, Vector3? look, float seconds = 3f, float pace = 1f, float radius = 0.6f)
            {
                var w = new GameObject($"{++count:00}_{kind}_{name}").AddComponent<ExplorationWaypoint>();
                w.transform.SetParent(routeGo.transform, false);
                w.transform.position = stand;
                w.displayName = name; w.area = area; w.kind = kind; w.observeSeconds = seconds; w.approachPace = pace; w.arrivalRadius = radius;
                w.screenshot = kind != ExplorationWaypoint.Kind.Pass;
                if (look.HasValue)
                {
                    var l = new GameObject("LookAt").transform; l.SetParent(w.transform, false); l.position = look.Value;
                    w.lookAt = l;
                    Vector3 d = look.Value - stand; d.y = 0; if (d.sqrMagnitude > 1e-3f) w.transform.rotation = Quaternion.LookRotation(d);
                }
                return w;
            }
            void Pass(string name, string area, Vector3 p) => Stop(name, area, ExplorationWaypoint.Kind.Pass, p, null, 0, 1f, 1.1f);
            void Observe(string name, string area, Vector3 stand, Vector3 look, float seconds = 3f, float pace = 0.7f) => Stop(name, area, ExplorationWaypoint.Kind.Observe, stand, look, seconds, pace);
            void Interact(string name, string area, string discovery, float seconds = 1.6f)
            {
                var it = Disc(discovery);
                if (it == null) { log.AppendLine($"  skipped '{name}': interactable '{discovery}' not in the scene"); return; }
                // stand on the interaction point itself: in range and, once turned, facing the prompt anchor
                var w = Stop(name, area, ExplorationWaypoint.Kind.Interact, it.InteractionPosition, null, seconds, 0.6f, 0.45f);
                w.interactable = it; w.interactableName = it.name;
                Vector3 d = it.PromptPosition - it.InteractionPosition; d.y = 0; if (d.sqrMagnitude > 1e-3f) w.transform.rotation = Quaternion.LookRotation(d);
            }

            // ================================================================ the Medina street (z -6 .. 31)
            const string Entry = "Entrée de la médina", Souk = "Souk", Square = "Place de la fontaine", Zit = "Quartier de la Zitouna", Mosque = "Grande Mosquée Zitouna";
            // a door instance's +Z points into its building: the decorated face is towards -Z
            void ObserveDoor(string name, string area, string module, float seconds = 2.5f)
            {
                var m = Find(module);
                var door = m ? m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("P_Door")) : null;
                if (door == null) { log.AppendLine($"  skipped '{name}': no door under '{module}'"); return; }
                Observe(name, area, door.position - door.forward * 1.55f, door.position + Vector3.up * 1.55f, seconds, 0.6f);
            }
            // a shop module stands on the street edge, its +Z pointing into the shop
            void ObserveShop(string name, string area, string module, float lookHeight, float seconds = 3f)
            {
                var m = Find(module);
                if (m == null) { log.AppendLine($"  skipped '{name}': '{module}' not in the scene"); return; }
                Observe(name, area, m.position - m.forward * 1.45f, m.position + m.forward * 1.0f + Vector3.up * lookHeight, seconds, 0.7f);
            }
            ObserveDoor("Porte ancienne de l'entrée", Entry, "L_-4_House", 3f);
            Observe("Le passage voûté", Entry, new Vector3(0.2f, 0, -1.1f), new Vector3(0f, 3.0f, 0.4f), 3f, 0.6f);
            ObserveDoor("Porte ocre", Souk, "L_5_House");
            ObserveShop("Souk : le parfumeur", Souk, "L_8_Shop_Perfume", 1.2f);
            ObserveShop("Échoppe du potier", Souk, "R_11.5_Shop_Pottery", 0.9f, 3.5f);
            ObserveDoor("Porte à arc du souk", Souk, "L_14_House");
            Observe("Le sabat du souk", Souk, new Vector3(1.1f, 0, 15.6f), new Vector3(1.1f, 3.1f, 17.6f), 3f, 0.6f);
            ObserveDoor("Porte de l'atelier", Souk, "R_19.5_Shop_Workshop");
            ObserveShop("Lanternes du souk", Souk, "L_22.5_Shop_Lanterns", 2.0f);
            ObserveShop("Vannerie", Souk, "R_23_Shop_Basketry", 0.8f, 2.5f);
            ObserveDoor("Porte verte", Souk, "L_25.5_House");
            Pass("Sortie du souk", Souk, new Vector3(0.1f, 0, 31.0f));

            // ================================================================ the square (z 32 .. 47)
            Observe("La place de la fontaine", Square, new Vector3(-0.3f, 0, 34.0f), new Vector3(0f, 3.0f, 46.5f), 3.5f, 0.7f);
            Interact("La fontaine publique", Square, "Discovery_Fountain");
            Interact("La porte bleue et son heurtoir", Square, "Discovery_BlueDoorKnocker");
            Interact("La Première Porte", Square, "Discovery_FirstDoor", 2.2f);

            // ================================================================ the Zitouna quarter
            // Milestone 6: the grand entrance of the souk, where the square's arrow points
            Observe("L'entrée du souk traditionnel", Zit, new Vector3(1.6f, 0, 34.25f), new Vector3(4.6f, 3.6f, 34.25f), 3f, 0.7f);
            Pass("Sous la voûte du passage", Zit, new Vector3(6.6f, 0, 34.25f));
            Interact("Les céramiques de Qallaline", Zit, "Discovery_Zitouna_Ceramics");
            // merchandise positions from the scene inspection (tiered stand, tray table, low table, display table)
            Observe("Céramiques émaillées", Zit, new Vector3(13.35f, 0, 34.6f), new Vector3(13.35f, 0.9f, 32.6f), 3f);
            Interact("Les souks autour de la Zitouna", Zit, "Discovery_Zitouna_Souks");
            Observe("Cuivre et laiton", Zit, new Vector3(20.1f, 0, 33.9f), new Vector3(20.1f, 0.8f, 36.4f), 2.5f);
            Observe("Bois et vannerie", Zit, new Vector3(23.4f, 0, 33.9f), new Vector3(23.4f, 0.8f, 36.6f), 2.5f);
            Observe("La cour des potiers", Zit, new Vector3(30.4f, 0, 38.4f), new Vector3(30.4f, 0.7f, 41.4f), 3.5f);
            Observe("La façade orientale de la mosquée", Mosque, new Vector3(33.6f, 0, 34.25f), new Vector3(42.0f, 4.5f, 34.25f), 3.5f, 0.6f);
            Pass("Les marches de la loggia", Mosque, new Vector3(39.4f, 1.19f, 34.25f));
            Observe("La loggia de 1637", Mosque, new Vector3(39.4f, 1.19f, 31.0f), new Vector3(39.4f, 2.2f, 24.0f), 3f, 0.7f);
            // Milestone 6: the monumental main door, on the axis of the steps
            Observe("Le grand portail de la mosquée", Mosque, new Vector3(39.9f, 1.19f, 34.25f), new Vector3(41.6f, 3.4f, 34.25f), 3f, 0.6f);
            Pass("Porte de la cour", Mosque, new Vector3(44.6f, 1.19f, 34.25f));
            Observe("La cour de marbre (sahn)", Mosque, new Vector3(47.5f, 1.19f, 34.25f), new Vector3(62f, 3.0f, 36f), 3.5f, 0.6f);
            Interact("La Grande Mosquée Zitouna", Mosque, "Discovery_Zitouna_Mosque", 2.2f);
            Interact("La salle de prière", Mosque, "Discovery_Zitouna_PrayerHall", 1.8f);
            Observe("Les colonnes antiques", Mosque, new Vector3(53.2f, 1.19f, 55.4f), new Vector3(64.0f, 2.0f, 55.4f), 3.5f, 0.6f);
            Interact("L'ancien minaret", Mosque, "Discovery_Zitouna_Minaret", 1.8f);
            Observe("Le minaret dans le ciel", Mosque, new Vector3(64.0f, 1.19f, 31.5f), new Vector3(72.1f, 18f, 21.3f), 4f, 0.6f);

            EditorSceneManager.MarkSceneDirty(scene);
            log.Insert(0, $"[Exploration] Installed: {route.Waypoints().Count} stops.\n");
            return log.ToString();
        }

        /// <summary>
        /// Milestone 5 moved the square's stone bench from z 34.8 to z 40.1 in MedinaStreetBuilder (z 34.8 is now the
        /// Zitouna gateway), but a scene that was not fully rebuilt still has it across the gateway, where its 0.45 m
        /// collider (taller than the 0.32 m step offset) leaves a 0.75 m gap. Applies the builder's position.
        /// </summary>
        static string FixStaleSquareBench(Transform root)
        {
            var bench = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "StoneBench");
            if (bench == null) return "  no StoneBench in the scene";
            if (bench.position.z > 37f) return "  StoneBench already at its Milestone 5 position";
            var p = bench.localPosition; bench.localPosition = new Vector3(p.x, p.y, 40.1f);
            return $"  StoneBench moved from z 34.8 to z 40.1 (stale position across the Zitouna gateway; matches MedinaStreetBuilder)";
        }
    }
}

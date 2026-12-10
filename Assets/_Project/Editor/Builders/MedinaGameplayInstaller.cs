using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Adds the playable layer to the Medina scene without touching the architecture:
    /// player, input, camera zones (fixed cinematic shots), interactable discoveries, journal and UI.
    /// Idempotent: re-running replaces only the objects it created itself (under "Gameplay/Runtime"
    /// and "_Cameras/Gameplay").
    /// </summary>
    public static class MedinaGameplayInstaller
    {
        const string DataFolder = "Assets/_Project/ScriptableObjects/Discoveries";
        const string ThemePath = "Assets/_Project/UI/UITheme_Medina.asset";

        [MenuItem("Tools/Portes de Tunisie/Install Gameplay (player, cameras, interactions)", priority = 5)]
        public static void InstallMenu()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MedinaStreetBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            Install(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Medina] Gameplay installed.");
        }

        static Material M(string n) => MedinaMaterials.Get(n);

        public static void Install(Scene scene)
        {
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "MEDINA_01_MainStreet");
            if (root == null) { Debug.LogError("[Medina] Scene root MEDINA_01_MainStreet not found."); return; }
            var gameplay = root.transform.Find("Gameplay") ?? new GameObject("Gameplay").transform;
            gameplay.SetParent(root.transform, false);
            var cams = root.transform.Find("_Cameras");

            // clean previous install
            foreach (var n in new[] { "Runtime" }) { var old = gameplay.Find(n); if (old) Object.DestroyImmediate(old.gameObject); }
            var oldCams = cams.Find("Gameplay"); if (oldCams) Object.DestroyImmediate(oldCams.gameObject);

            var theme = BuildTheme();
            var data = BuildDiscoveries();
            var plaque = ApplyPlaqueMaterial(root.transform);
            AddPropColliders();

            var rt = new GameObject("Runtime").transform; rt.SetParent(gameplay, false);
            // ---- systems
            var systems = new GameObject("Systems"); systems.transform.SetParent(rt, false);
            systems.AddComponent<InputReader>();
            systems.AddComponent<DiscoveryJournal>();
            var ui = systems.AddComponent<GameUI>(); ui.theme = theme;
            var director = systems.AddComponent<CameraDirector>();

            // ---- player (Phase 1: the traveller is played; the Bey becomes the quest giver, see ChallengeInstaller)
            var spawn = gameplay.Find("PlayerSpawn");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(TravellerCharacterBuilder.Prefab(), rt);
            player.name = "Player_Voyageur";
            player.transform.SetPositionAndRotation(spawn ? spawn.position : new Vector3(0, 0, -6), Quaternion.identity);
            director.player = player.transform;
            director.lookTarget = player.transform.Find("CameraTarget");

            // ---- showcase cameras must not compete with gameplay cameras
            foreach (var c in cams.GetComponentsInChildren<CinemachineCamera>(true)) c.Priority = 0;

            // ---- camera zones: fixed cinematic shots that pan to keep the player framed
            var gcams = new GameObject("Gameplay").transform; gcams.SetParent(cams, false);
            Zone(gcams, "A_Arrival", new Vector3(0.1f, 2, -4.6f), new Vector3(6f, 4, 11.6f), 0, new Vector3(0.25f, 1.75f, -9.4f), new Vector3(0.3f, 1.6f, 0f), 50f);
            Zone(gcams, "B_PassageExit", new Vector3(0.5f, 2, 4.2f), new Vector3(6f, 4, 6.8f), 0, new Vector3(0.95f, 2.9f, 9.6f), new Vector3(0.3f, 1.4f, 2f), 52f);
            Zone(gcams, "C_SoukFromPassage", new Vector3(0.7f, 2, 13.9f), new Vector3(6.5f, 4, 13.6f), 0, new Vector3(0.3f, 3.15f, 4.3f), new Vector3(0.9f, 1.3f, 14f), 48f);
            Zone(gcams, "D_SoukFromSabat", new Vector3(0.6f, 2, 25.8f), new Vector3(6.5f, 4, 11.6f), 0, new Vector3(0.15f, 2.25f, 17.7f), new Vector3(0.6f, 1.2f, 27f), 50f);
            Zone(gcams, "E_SquareWide", new Vector3(0, 2, 36.0f), new Vector3(9.6f, 4, 10.4f), 0, new Vector3(3.6f, 5.0f, 45.6f), new Vector3(-0.5f, 1.2f, 34f), 58f);
            Zone(gcams, "F_TheFirstDoor", new Vector3(0, 2, 44.0f), new Vector3(9.6f, 4, 6.4f), 1, new Vector3(-2.3f, 1.55f, 37.2f), new Vector3(0.2f, 2.4f, 47f), 50f);
            Zone(gcams, "G_Fountain", new Vector3(-3.4f, 2, 39.3f), new Vector3(2.6f, 4, 4.4f), 2, new Vector3(-0.4f, 1.8f, 36.0f), new Vector3(-3.6f, 1.2f, 39.6f), 50f);

            // ---- discoveries
            float plaqueY = plaque != null ? plaque.position.y : 6.85f;
            var close = CloseUp(gcams, "Closeup_FirstDoor_Inscription", new Vector3(0.45f, plaqueY - 1.25f, 42.3f), new Vector3(0f, plaqueY - 0.35f, 47f), 40f);
            Discovery(rt, "Discovery_FirstDoor", data[0], "Examiner l'inscription", new Vector3(0, 0, 45.6f), new Vector3(0, 2.5f, 46.6f), close, 2.6f);

            var blue = FindDoor(root.transform, "P_Door_02_Blue");
            if (blue)
            {
                var c2 = CloseUp(gcams, "Closeup_BlueDoor_Knocker", blue.TransformPoint(new Vector3(0.45f, 1.5f, -1.15f)), blue.TransformPoint(new Vector3(0f, 1.2f, 0.2f)), 36f);
                Discovery(rt, "Discovery_BlueDoorKnocker", data[1], "Observer le heurtoir", blue.TransformPoint(new Vector3(0, 0, -0.9f)), blue.TransformPoint(new Vector3(0, 1.75f, -0.3f)), c2, 1.8f);
            }
            var fountain = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Sabil_Fountain");
            if (fountain)
            {
                var c3 = CloseUp(gcams, "Closeup_Fountain", fountain.TransformPoint(new Vector3(0.9f, 1.55f, -2.7f)), fountain.TransformPoint(new Vector3(0f, 1.35f, 0f)), 44f);
                Discovery(rt, "Discovery_Fountain", data[2], "Observer la fontaine", fountain.TransformPoint(new Vector3(0, 0, -1.4f)), fountain.TransformPoint(new Vector3(0, 1.9f, -0.6f)), c3, 1.9f);
            }
            // Milestone 5: camera zones and discoveries of the Zitouna quarter
            ZitounaGameplay.Install(root.transform, rt, gcams);
            // Phase 1: challenges, Bey (quest giver), Qattous the guide cat, save-backed journal
            ChallengeInstaller.Install(root.transform, rt, gcams, systems, theme);
            // Phase 2: world map (la carte des Portes), local plan (minimap, fog, golden path), pause menu
            MapInstaller.Install(root.transform, rt, systems);
            // Jalon « Médina → Sidi Bou Saïd » : Bab el Bhar, la porte de voyage au bout de la ruelle de l'est
            BabElBharInstaller.Install(root.transform, rt, gcams, systems);
            // musique (malouf) et ambiances sonores de la médina
            Debug.Log(MedinaAudioInstaller.Install(root.transform, rt));
            // autonomous exploration (F6): its route references the discoveries created above
            Debug.Log(AutonomousExplorationInstaller.Install(scene));
            EditorSceneManager.MarkSceneDirty(scene);
        }

        // ------------------------------------------------------------------ helpers
        internal static void Zone(Transform parent, string name, Vector3 centre, Vector3 size, int priority, Vector3 camPos, Vector3 lookAt, float fov)
        {
            var z = new GameObject("Zone_" + name, typeof(BoxCollider));
            z.transform.SetParent(parent, false);
            z.transform.position = centre;
            z.layer = 2;
            var box = z.GetComponent<BoxCollider>(); box.isTrigger = true; box.size = size;
            var zone = z.AddComponent<CameraZone>();
            zone.priority = priority;

            var cgo = new GameObject("CM_Zone_" + name);
            cgo.transform.SetParent(z.transform, false);
            cgo.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(lookAt - camPos));
            var cam = cgo.AddComponent<CinemachineCamera>();
            cam.Priority = 1;
            var lens = cam.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 200f; cam.Lens = lens;
            var comp = cgo.AddComponent<CinemachineRotationComposer>();
            comp.Damping = new Vector2(1.1f, 0.9f);
            var cs = comp.Composition;
            cs.ScreenPosition = new Vector2(0f, 0.04f);
            cs.DeadZone.Enabled = true; cs.DeadZone.Size = new Vector2(0.28f, 0.22f);
            cs.HardLimits.Enabled = true; cs.HardLimits.Size = new Vector2(0.75f, 0.7f);
            comp.Composition = cs;
            comp.CenterOnActivate = false;
            zone.zoneCamera = cam;
        }

        internal static CinemachineCamera CloseUp(Transform parent, string name, Vector3 pos, Vector3 look, float fov)
        {
            var go = new GameObject("CM_" + name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Priority = 0;
            var lens = cam.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.05f; lens.FarClipPlane = 200f; cam.Lens = lens;
            return cam;
        }

        internal static void Discovery(Transform parent, string name, DiscoveryData data, string prompt, Vector3 point, Vector3 anchor, CinemachineCamera cam, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = point;
            var a = new GameObject("PromptAnchor").transform; a.SetParent(go.transform, false); a.position = anchor;
            var d = go.AddComponent<DiscoveryInteractable>();
            d.discovery = data; d.promptText = prompt; d.promptAnchor = a; d.closeUpCamera = cam; d.range = range;
        }

        static Transform FindDoor(Transform root, string prefabName) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
            {
                var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                return src != null && src.name == prefabName && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject);
            });

        /// <summary>Weathered engraved marble on the plaque above the first door.</summary>
        static Transform ApplyPlaqueMaterial(Transform root)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProceduralTextures.Folder}/T_PlaqueWorn.png") == null) ProceduralTextures.PlaqueWorn();
            var mat = MedinaMaterials.Opaque("M_Marble_Plaque", "T_PlaqueWorn", Color.white, 0.6f, 0, 1f, 0.8f);
            mat.SetTextureScale("_BaseMap", new Vector2(0.5f, 1f / 0.75f));
            var facade = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "MonumentalDoor_Facade");
            var plaque = facade ? facade.Find("Plaque") : null;
            if (plaque && plaque.TryGetComponent(out MeshRenderer r)) r.sharedMaterial = mat;
            return plaque;
        }

        /// <summary>Walkable street: jars, pots and baskets standing on the paving get simple colliders.</summary>
        static void AddPropColliders()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Props" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string n = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!(n.StartsWith("P_jar") || n.StartsWith("P_vase") || n.StartsWith("P_Pot") || n.StartsWith("P_Jug") || n.StartsWith("P_Basket"))) continue;
                var go = PrefabUtility.LoadPrefabContents(path);
                if (!go.TryGetComponent(out CapsuleCollider cc))
                {
                    var b = new Bounds(go.transform.position, Vector3.zero);
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                    cc = go.AddComponent<CapsuleCollider>();
                    cc.center = b.center - go.transform.position;
                    cc.radius = Mathf.Max(0.05f, Mathf.Max(b.extents.x, b.extents.z) * 0.9f);
                    cc.height = Mathf.Max(cc.radius * 2f, b.size.y);
                    PrefabUtility.SaveAsPrefabAsset(go, path);
                }
                PrefabUtility.UnloadPrefabContents(go);
            }
        }

        static UITheme BuildTheme()
        {
            var art = ProceduralTextures.GenerateUI();
            MedinaAssetUtil.EnsureFolder("Assets/_Project/UI");
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            if (theme == null) { theme = ScriptableObject.CreateInstance<UITheme>(); AssetDatabase.CreateAsset(theme, ThemePath); }
            theme.serif = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/CormorantGaramond.ttf");
            theme.serifItalic = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/CormorantGaramond-Italic.ttf");
            theme.parchment = art.parchment; theme.parchmentSmall = art.parchmentSmall; theme.divider = art.divider;
            theme.keyBadge = art.keyBadge; theme.vignette = art.vignette; theme.star = art.star;
            theme.ink = new Color(0.14f, 0.085f, 0.05f);
            theme.inkSoft = new Color(0.32f, 0.21f, 0.12f, 1f);
            theme.accent = new Color(0.5f, 0.16f, 0.09f);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return theme;
        }

        static DiscoveryData[] BuildDiscoveries()
        {
            MedinaAssetUtil.EnsureFolder(DataFolder);
            DiscoveryData Make(string file, System.Action<DiscoveryData> fill)
            {
                string path = $"{DataFolder}/{file}.asset";
                var d = AssetDatabase.LoadAssetAtPath<DiscoveryData>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<DiscoveryData>(); fill(d); AssetDatabase.CreateAsset(d, path); }
                return d; // existing assets are kept: writers may have edited them
            }
            var first = Make("DISC_Medina_FirstDoor_Inscription", d =>
            {
                d.id = "medina.first_door.inscription"; d.category = "Inscription"; d.title = "L'inscription de la Première Porte";
                d.inscription = "Les portes de cette cité ne s'ouvrent pas à ceux qui cherchent seulement une clé, mais à ceux qui savent écouter les histoires des pierres.";
                d.inscriptionIsFictional = true;
                d.narrative = "Le marbre est usé par les siècles et les lettres se devinent plus qu'elles ne se lisent. Pourtant, cette phrase a résisté au temps. Sur le battant, les clous dessinent une étoile à huit branches : la même que sur votre vieille carte.";
                d.historicalNote = "Dans la médina de Tunis, de nombreuses grandes portes comportent une petite porte découpée dans le battant, la « khoukha », utilisée au quotidien ; le grand battant ne s'ouvrait qu'en certaines occasions. Les clous de fer ou de laiton, disposés en motifs géométriques, renforçaient le bois tout en le décorant.";
            });
            var knocker = Make("DISC_Medina_BlueDoor_Knocker", d =>
            {
                d.id = "medina.blue_door.knocker"; d.category = "Objet"; d.title = "La main de la porte bleue";
                d.inscription = ""; d.inscriptionIsFictional = false;
                d.narrative = "Une main de laiton tient une petite sphère au-dessus du bois peint. Son métal a été poli par des générations de visiteurs.";
                d.historicalNote = "Les heurtoirs en forme de main, souvent associés à la khamsa, se rencontrent sur des portes dans tout le Maghreb, y compris en Tunisie. Beaucoup de portes portent aussi des anneaux de tailles différentes : selon une tradition populaire, leurs sons distincts permettaient de deviner qui frappait.";
            });
            var fountain = Make("DISC_Medina_Sabil", d =>
            {
                d.id = "medina.sabil"; d.category = "Architecture"; d.title = "La fontaine publique";
                d.inscription = ""; d.inscriptionIsFictional = false;
                d.narrative = "L'eau coule encore dans la vasque de marbre. Au-dessus, une plaque effacée portait peut-être le nom de celui qui offrit cette fontaine aux passants.";
                d.historicalNote = "Dans les villes du monde musulman, dont Tunis, les fontaines publiques (sabil) étaient souvent fondées comme œuvres charitables et entretenues grâce à des biens de mainmorte, les habous. Elles offraient l'eau aux passants et rappelaient la générosité de leur fondateur.";
            });
            AssetDatabase.SaveAssets();
            return new[] { first, knocker, fountain };
        }
    }
}

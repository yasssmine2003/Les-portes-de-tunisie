using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static PortesDeTunisie.EditorTools.MedinaKit;
using static PortesDeTunisie.EditorTools.ZitounaLayout;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Milestone 5 - the historical heart of Tunis: the Great Mosque of Zitouna and the souks around it.
    /// Extends Medina_01_MainStreet without touching the existing street: everything lives under
    /// Environment/ZITOUNA_Quarter (plus FX, probes and QC shots prefixed "Zitouna"). Called by
    /// MedinaStreetBuilder.Build, or additively on the open scene from the menu.
    /// </summary>
    public static class ZitounaQuarterBuilder
    {
        public const string RootName = "ZITOUNA_Quarter";
        const string Prefix = "Zitouna_";
        static Material M(string n) => ZitounaMaterials.Get(n);

        [MenuItem("Tools/Portes de Tunisie/Build Zitouna Quarter (into the open Medina scene)", priority = 3)]
        public static void BuildMenu() => BuildInOpenScene(false);

        [MenuItem("Tools/Portes de Tunisie/Build Zitouna Quarter (regenerate its textures)", priority = 4)]
        public static void BuildRegenMenu() => BuildInOpenScene(true);

        /// <summary>Called from MedinaStreetBuilder.Build after the street, its lighting and its cameras exist.</summary>
        public static void BuildInto(Transform env, Transform fx, Transform lighting, bool regenerateTextures = false)
        {
            EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Zitouna quarter: textures and materials...", 0.6f);
            if (regenerateTextures || MedinaAssetUtil.Load(ProceduralTextures.ZitounaFolder, "T_Cer_Plate_A") == null) ProceduralTextures.GenerateZitouna();
            ZitounaMaterials.CreateAll();
            ZitounaMeshes.ClearCache();

            EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Zitouna quarter: souk and mosque...", 0.7f);
            var q = Group(RootName, env, Origin, Rotation).transform;
            ZitounaSoukBuilder.Build(q);
            ZitounaMosqueBuilder.Build(q);
            Merchants(Group("Merchants_Placeholders", q).transform);
            BuildFX(fx != null ? fx : q);
            BuildLighting(lighting != null ? lighting : q);
            var cams = env.parent != null ? env.parent.Find("_Cameras") : null;
            if (cams != null) BuildShots(cams.Find("_QC_Shots") ?? cams);
        }

        // ================================================================== additive build on the open scene
        public static void BuildInOpenScene(bool regen)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MedinaStreetBuilder.ScenePath) scene = EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "MEDINA_01_MainStreet");
            if (root == null) { Debug.LogError("[Zitouna] Scene root MEDINA_01_MainStreet not found: build the Medina street first."); return; }
            var env = root.transform.Find("Environment"); var fx = root.transform.Find("FX"); var lighting = root.transform.Find("_Lighting");
            try
            {
                MedinaMeshes.ClearCache(); MedinaMaterials.ClearCache(); PrefabFactory.ClearCache(); MedinaKit.ResetCaches();
                // remove a previous build of the quarter, and the plain facade that the gateway replaces (older scenes)
                var old = env.Find(RootName); if (old) Object.DestroyImmediate(old.gameObject);
                var legacy = env.Find("Placette/Placette_Right/R_32_House"); if (legacy) Object.DestroyImmediate(legacy.gameObject);
                foreach (var parent in new[] { fx, lighting, root.transform.Find("_Cameras/_QC_Shots") })
                    if (parent != null) foreach (var c in parent.Cast<Transform>().Where(c => c.name.StartsWith(Prefix) || c.name.StartsWith("QC_Z")).ToList()) Object.DestroyImmediate(c.gameObject);
                BuildInto(env, fx, lighting, regen);
                EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Gameplay...", 0.85f);
                MedinaGameplayInstaller.Install(scene);
                EditorSceneManager.SaveScene(scene);
                EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Reflection probes...", 0.92f);
                foreach (var rp in Object.FindObjectsByType<ReflectionProbe>().Where(p => p.name.StartsWith(Prefix)))
                {
                    string path = $"Assets/_Project/Scenes/Medina_01_MainStreet/{rp.name}.exr";
                    MedinaAssetUtil.EnsureFolder("Assets/_Project/Scenes/Medina_01_MainStreet");
                    Lightmapping.BakeReflectionProbe(rp, path);
                    rp.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                }
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("[Zitouna] Zitouna quarter built into Medina_01_MainStreet.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // ================================================================== FX: dust in the light, sun shafts under the skylights
        static void BuildFX(Transform fx)
        {
            MedinaStreetBuilder.Dust(Prefix + "Dust_Lane", W(0, 2.2f, 12f), WSize(new Vector3(3.6f, 3.4f, 19f)), 170, fx);
            MedinaStreetBuilder.Dust(Prefix + "Dust_Forecourt", W(0, 2.4f, 28f), WSize(new Vector3(14f, 4f, 8f)), 90, fx);
            MedinaStreetBuilder.Dust(Prefix + "Dust_Loggia", W(0, PlatformY + 1.6f, 35.4f), WSize(new Vector3(16f, 2.8f, 3f)), 60, fx);
            MedinaStreetBuilder.Dust(Prefix + "Dust_Courtyard", W(0, PlatformY + 2.5f, DomeZ), WSize(new Vector3(18f, 4.5f, 22f)), 150, fx);
            var sun = MedinaStreetBuilder.SunRotation * Vector3.forward;
            var sunLocal = Quaternion.Inverse(Rotation) * sun;
            float am = (ZitounaSoukBuilder.SkylightA0 + ZitounaSoukBuilder.SkylightA1) / 2 * Mathf.Deg2Rad;
            foreach (var sz in ZitounaSoukBuilder.SkylightZ)
            {
                var sky = new Vector3(Mathf.Cos(am) * LaneHalf, LaneWallH + Mathf.Sin(am) * LaneHalf, sz);
                float travel = (sky.x + LaneHalf) / Mathf.Max(0.05f, -sunLocal.x); // until the left shop fronts
                var land = sky + sunLocal * travel;
                for (int i = 0; i < 2; i++)
                {
                    var go = Mesh(Prefix + "SunShaft", fx, MedinaMeshes.Quad("quad_shaft", 1, 1, true), MedinaMaterials.Get("M_SunShaft"), Vector3.zero, null, new Vector3(0.75f, travel + 0.8f, 1f), false, false);
                    var rot = Quaternion.LookRotation(Vector3.Cross(sun, Vector3.up), -sun);
                    go.transform.SetPositionAndRotation(W(land), Quaternion.AngleAxis(i * 90f, sun) * rot);
                    GameObjectUtility.SetStaticEditorFlags(go, 0);
                }
            }
        }

        // ================================================================== reflection probes (glazes, brass, marble)
        static void BuildLighting(Transform parent)
        {
            foreach (var (n, c, s) in new[]
            {
                ("Probe_Lane", new Vector3(0, 2.2f, 12f), new Vector3(4.6f, 6f, 21f)),
                ("Probe_Forecourt", new Vector3(0, 3f, 30.5f), new Vector3(17f, 7f, 13f)),
                ("Probe_Courtyard", new Vector3(0, PlatformY + 3.5f, DomeZ), new Vector3(27f, 9f, 31f)),
                ("Probe_PrayerHall", new Vector3(-20f, PlatformY + 3.5f, DomeZ), new Vector3(12.5f, 7f, 31f)),
            })
            {
                var rp = Group(Prefix + n, parent, W(c)).AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Baked; rp.size = WSize(s); rp.boxProjection = true; rp.resolution = 256; rp.intensity = 1f;
            }
        }

        // ================================================================== review shots (priority 0, inspection only)
        static void BuildShots(Transform parent)
        {
            void Shot(string name, Vector3 pos, Vector3 look, float fov)
            {
                var go = Group(name, parent, W(pos), Quaternion.LookRotation(W(look) - W(pos)));
                var vc = go.AddComponent<CinemachineCamera>(); vc.Priority = 0;
                var lens = vc.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 250f; vc.Lens = lens;
            }
            float py = PlatformY;
            Shot("QC_Z01_Mosque_Wide", new Vector3(-6.2f, 3.6f, 24.5f), new Vector3(2.5f, 8.5f, 40f), 64f);
            Shot("QC_Z02_Minaret_And_Galleries", new Vector3(1.0f, py + 1.4f, 52.5f), new Vector3(12.6f, 17f, 67.6f), 56f);
            Shot("QC_Z03_Loggia_Arcade", new Vector3(-4.6f, 1.55f, 30.2f), new Vector3(3.2f, 3.4f, 35.5f), 55f);
            Shot("QC_Z04_Courtyard_Arcades", new Vector3(8.4f, py + 2.6f, 40.6f), new Vector3(-7.5f, py + 3.6f, 60f), 66f);
            Shot("QC_Z05_Qubbat_al_Bahw", new Vector3(3.5f, py + 1.6f, 49.0f), new Vector3(-11.5f, 9.0f, 53.6f), 50f);
            Shot("QC_Z06_PrayerHall_Glimpse", new Vector3(-8.4f, py + 1.65f, 53.6f), new Vector3(-24f, py + 1.6f, 53.2f), 52f);
            Shot("QC_Z07_Ceramic_Shop", new Vector3(1.25f, 1.55f, 2.8f), new Vector3(-2.6f, 1.35f, 5.4f), 52f);
            Shot("QC_Z08_GlazedWare_TileMaker", new Vector3(-1.3f, 1.6f, 6.0f), new Vector3(2.6f, 1.2f, 10.3f), 55f);
            Shot("QC_Z09_Pottery_Yard", new Vector3(-3.4f, 1.65f, 30.4f), new Vector3(-8.3f, 0.6f, 25.8f), 54f);
            Shot("QC_Z10_Pottery_Brass_Wood", new Vector3(-0.6f, 1.6f, 22.4f), new Vector3(1.2f, 1.2f, 14.0f), 58f);
            Shot("QC_Z11_Souk_Lane", new Vector3(0.7f, 1.75f, 3.4f), new Vector3(-0.3f, 2.3f, 20f), 56f);
            Shot("QC_Z12_Gateway_From_Square", new Vector3(-5.5f, 1.7f, -5.0f), new Vector3(0, 2.6f, 1.0f), 55f);
            Shot("QC_Z13_Textiles_Carpets", new Vector3(1.3f, 1.6f, 15.2f), new Vector3(-2.5f, 1.4f, 11.4f), 55f);
            Shot("QC_Z14_Overview", new Vector3(30f, 55f, 20f), new Vector3(-2f, 0f, 38f), 60f);
            // Milestone 6: the two grand entrances
            Shot("QC_Z15_Souk_Grand_Entrance", new Vector3(-0.6f, 1.6f, -7.6f), new Vector3(0, 3.0f, 0.5f), 52f);
            Shot("QC_Z16_Mosque_Main_Portal", new Vector3(-1.4f, py + 1.55f, 34.0f), new Vector3(0.2f, py + 2.6f, 37.1f), 60f);
            Shot("QC_Z17_Mosque_Steps_Axis", new Vector3(0.4f, 1.6f, 25.0f), new Vector3(0f, py + 2.4f, 37.1f), 55f);
        }

        // ================================================================== merchant placeholders (TEMPORARY)
        /// <summary>Static stand-ins built from the protagonist's parts with other colours, until real merchant characters exist.</summary>
        static void Merchants(Transform g)
        {
            var robes = new[] { ("M_Merchant_Jebba_Brown", "#7a5a3e"), ("M_Merchant_Jebba_Grey", "#8d8a80"), ("M_Merchant_Jebba_Blue", "#4d5d6e") };
            foreach (var (n, hex) in robes) ZitounaMaterials.Opaque(n, "T_Grain", MedinaMaterials.Hex(hex), 0.12f, 0, 3f, 0.4f);
            // Milestone 6: both lane merchants stand closer to their shop fronts (were at x -0.95 / -1.2), leaving the middle of the lane free
            Place(g, "Merchant_Ceramics_PLACEHOLDER", new Vector3(-1.3f, 0, 6.6f), 125f, robes[0].Item1);
            Place(g, "Merchant_Brass_PLACEHOLDER", new Vector3(-1.5f, 0, 16.9f), 70f, robes[2].Item1);
            Place(g, "Merchant_Pottery_PLACEHOLDER", new Vector3(-5.2f, 0, 26.9f), 120f, robes[1].Item1);
        }

        static void Place(Transform g, string name, Vector3 pos, float yaw, string robe)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PlayerCharacterBuilder.Prefab(), g);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            foreach (var c in go.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(c);
            var cc = go.GetComponent<CharacterController>(); if (cc) Object.DestroyImmediate(cc);
            var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.28f; cap.height = 1.76f; cap.center = new Vector3(0, 0.88f, 0);
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "MapAndKey" || t.name == "CameraTarget").ToList()) Object.DestroyImmediate(t.gameObject);
            var robeMat = M(robe);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && (mats[i].name == "M_Char_Jebba" || mats[i].name == "M_Leather" || mats[i].name == "M_Kilim_Red")) mats[i] = robeMat;
                r.sharedMaterials = mats;
            }
        }
    }
}

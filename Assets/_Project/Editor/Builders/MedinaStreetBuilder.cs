using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static PortesDeTunisie.EditorTools.MedinaKit;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Builds "Medina_01_MainStreet": the souk street leading to the first monumental door.
    /// Layout (street along +Z):
    ///   z -10..0  arrival street      z 0..5  vaulted entrance passage (sabat)
    ///   z 8..30   covered souk (reed canopy), second sabat at 17.2..19.5
    ///   z 32..47  small square with a public fountain, closed by the monumental door.
    /// Re-runnable: regenerates the scene from code so every iteration stays reproducible.
    /// </summary>
    public static class MedinaStreetBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Medina_01_MainStreet.unity";
        const string SettingsFolder = "Assets/_Project/Settings";

        static Material M(string n) => MedinaMaterials.Get(n);
        static Transform _env, _props, _fx;

        [MenuItem("Tools/Portes de Tunisie/Build Medina Street", priority = 1)]
        public static void BuildMenu() => Build(false);

        [MenuItem("Tools/Portes de Tunisie/Build Medina Street (regenerate textures)", priority = 2)]
        public static void BuildRegenMenu() => Build(true);

        public static void Build(bool regenerateTextures)
        {
            MedinaMeshes.ClearCache(); MedinaMaterials.ClearCache(); PrefabFactory.ClearCache(); MedinaKit.ResetCaches();
            try
            {
                AssetDatabase.StartAssetEditing();
                if (regenerateTextures || MedinaAssetUtil.Load(ProceduralTextures.Folder, "T_Plaster") == null)
                {
                    AssetDatabase.StopAssetEditing();
                    EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Generating textures...", 0.1f);
                    ProceduralTextures.GenerateAll();
                    AssetDatabase.StartAssetEditing();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            ConfigureRendering();
            DoorInstances.Clear(); _moduleSeed = 0;
            EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Materials...", 0.3f);
            MedinaMaterials.CreateAll();

            EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Building the Medina...", 0.5f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("MEDINA_01_MainStreet").transform;
            var lighting = Group("_Lighting", root).transform;
            var cams = Group("_Cameras", root).transform;
            _env = Group("Environment", root).transform;
            _props = Group("Props", _env).transform;
            _fx = Group("FX", root).transform;
            var gameplay = Group("Gameplay", root).transform;

            BuildGround();
            BuildStreetFacades();
            BuildPassages();
            BuildCanopy();
            BuildPlacette();
            BuildMonumentalDoor();
            BuildBounds();
            BuildFX();
            BuildLighting(lighting);
            BuildCameras(cams);
            // Milestone 5: the Zitouna quarter (mosque and souk), built after the cameras so the existing shots are unchanged
            ZitounaQuarterBuilder.BuildInto(_env, _fx, lighting);
            // Phase 1 (défi 4) : la ruelle de l'est, vers Bab el Bhar
            MessengerAlleyBuilder.BuildInto(_env, _fx);
            var spawn = Group("PlayerSpawn", gameplay, new Vector3(0, 0, -6f));
            Group("InscriptionPoint", gameplay, new Vector3(0, MonumentalPlaqueY, MedinaLayout.PlacetteEnd - 0.1f));

            EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Gameplay...", 0.85f);
            MedinaGameplayInstaller.Install(scene);
            EditorUtility.DisplayProgressBar("Les Portes de Tunisie", "Saving scene...", 0.9f);
            MedinaAssetUtil.EnsureFolder("Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            BakeProbes();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            EditorUtility.ClearProgressBar();
            Debug.Log("[Medina] Medina_01_MainStreet built.");
        }

        // ================================================================== ground
        static void BuildGround()
        {
            var g = Group("Ground", _env).transform;
            var c = new List<Vector3>(); var hw = new List<float>(); var r = new List<Vector3>();
            var gc = new List<Vector3>(); var ghw = new List<float>();
            for (float z = MedinaLayout.StreetStart; z <= MedinaLayout.PlacetteStart + 0.5f; z += 0.5f)
            {
                c.Add(MedinaLayout.Centre(z)); hw.Add(MedinaLayout.HalfWidth(Mathf.Min(z, MedinaLayout.PlacetteStart - 0.1f)) + 1.0f); r.Add(MedinaLayout.Right(z));
                gc.Add(MedinaLayout.Centre(z) + Vector3.up * 0.006f); ghw.Add(0.2f);
            }
            var street = Mesh("Street_Paving", g, MedinaMeshes.GroundRibbon("ground_street", c, hw, r), M("M_Cobble"), Vector3.zero, null, null, true);
            // central stone gutter: a leading line that guides the eye (and the player) to the door
            gc.Add(new Vector3(0, 0.006f, MedinaLayout.PlacetteEnd)); ghw.Add(0.2f); var gr = new List<Vector3>(r) { Vector3.right };
            Mesh("Street_Gutter", g, MedinaMeshes.GroundRibbon("ground_gutter", gc, ghw, gr), M("M_Kadhal"), Vector3.zero);
            float pl = MedinaLayout.PlacetteEnd - MedinaLayout.PlacetteStart + 1f;
            Box("Placette_Paving", g, new Vector3(MedinaLayout.PlacetteHalfWidth * 2 + 1, 0.2f, pl), M("M_Flagstone"), new Vector3(0, -0.1f, MedinaLayout.PlacetteStart + pl / 2 - 0.5f), null, true);
            // flagstone border framing the square
            Box("Placette_Border", g, new Vector3(4.2f, 0.02f, 4.2f), M("M_Stone_Kadhal"), new Vector3(0, 0.005f, 39.5f), new Vector3(0, 45, 0));
            GroundGrime(g);
            Box("Placette_Inner", g, new Vector3(3.6f, 0.022f, 3.6f), M("M_Cobble"), new Vector3(0, 0.006f, 39.5f), new Vector3(0, 45, 0));
        }

        // ================================================================== facades
        internal enum Kind { House, Shop, Plain }
        internal class Win { public WindowType t; public float x, y; public string paint; public Win(WindowType t, float x, float y, string paint = "M_Shutter_Blue") { this.t = t; this.x = x; this.y = y; this.paint = paint; } }
        internal class Spec
        {
            public int side; public float z0, z1, height = 7f; public string plaster = "M_Plaster_White";
            public Kind kind = Kind.House;
            public string door; public float doorX;               // door design id (MedinaDoors.Designs)
            public Win[] windows = { };
            public float mouchX = float.NaN, mouchY = 3.6f; public string mouchMat = "M_Wood_Dark";
            public string shop;                                   // shop type
            public string climber; public float climberX;
            public string spill; public float potX = float.NaN; public string potLeaf = "M_Leaf_Jasmine";
            public bool wallLantern; public float wallLanternX;
            public bool overhang, quoins; public int patches; public float[] spouts = { };
        }

        const float OverhangY = 3.3f, OverhangDepth = 0.38f;
        static readonly Dictionary<string, Transform> DoorInstances = new();
        const WindowType G = WindowType.Grille, GH = WindowType.GrilleHood, SH = WindowType.Shutters, SM = WindowType.Small, NI = WindowType.Niche;

        static void BuildStreetFacades()
        {
            var L = Group("Facades_Left", _env).transform;
            var R = Group("Facades_Right", _env).transform;
            var specs = new List<Spec>
            {
                // ---- arrival street (outside the vaulted passage)
                new() { side = -1, z0 = -10, z1 = -4, height = 7.6f, plaster = "M_Plaster_Sand", windows = new[] { new Win(SH, -1.2f, 4.4f, "M_Shutter_Green"), new Win(SM, 1.4f, 1.6f) }, potX = 2.2f, quoins = true, spouts = new[] { 1.8f }, patches = 1 },
                new() { side = -1, z0 = -4, z1 = 0, height = 8.2f, plaster = "M_Plaster_White", door = "03_Aged", doorX = 0.3f, windows = new[] { new Win(GH, 0.3f, 4.5f), new Win(NI, -1.3f, 1.3f) }, spouts = new[] { -1.2f } },
                new() { side = 1, z0 = -10, z1 = -5, height = 6.6f, plaster = "M_Plaster_White", windows = new[] { new Win(G, 0.9f, 1.35f), new Win(SM, -1.0f, 4.3f) }, climber = "M_Leaf_Bougainvillea", climberX = -1.2f, patches = 1 },
                new() { side = 1, z0 = -5, z1 = 0, height = 8.2f, plaster = "M_Plaster_Ochre", overhang = true, mouchX = 0.3f, mouchY = 4.0f, mouchMat = "M_Shutter_Green", windows = new[] { new Win(G, -1.3f, 1.35f) }, quoins = true },
                // ---- inside the entrance passage
                new() { side = -1, z0 = 0, z1 = 5, height = 8f, plaster = "M_Plaster_White", kind = Kind.Plain, wallLantern = true, wallLanternX = 0 },
                new() { side = 1, z0 = 0, z1 = 5, height = 8f, plaster = "M_Plaster_White", kind = Kind.Plain },
                // ---- between passage and souk
                new() { side = -1, z0 = 5, z1 = 8, height = 7.2f, plaster = "M_Plaster_Ochre", door = "02_Ochre", doorX = 0.1f, potX = -1.2f, windows = new[] { new Win(SM, 0.1f, 4.2f) } },
                new() { side = 1, z0 = 5, z1 = 8, height = 7f, plaster = "M_Plaster_White", windows = new[] { new Win(GH, 0f, 1.35f), new Win(SH, 0f, 4.3f) }, spill = "M_Leaf_Bougainvillea" },
                // ---- covered souk, left
                new() { side = -1, z0 = 8, z1 = 11, kind = Kind.Shop, shop = "Perfume", plaster = "M_Plaster_White" },
                new() { side = -1, z0 = 11, z1 = 14, kind = Kind.Shop, shop = "Chechia", plaster = "M_Plaster_Sand" },
                new() { side = -1, z0 = 14, z1 = 17.2f, plaster = "M_Plaster_White", door = "03_AgedArched", doorX = -0.6f, windows = new[] { new Win(SM, 0.9f, 1.6f) }, patches = 1 },
                new() { side = -1, z0 = 17.2f, z1 = 19.5f, kind = Kind.Plain, plaster = "M_Plaster_White" },
                new() { side = -1, z0 = 19.5f, z1 = 22.5f, kind = Kind.Shop, shop = "Kilim", plaster = "M_Plaster_Ochre" },
                new() { side = -1, z0 = 22.5f, z1 = 25.5f, kind = Kind.Shop, shop = "Lanterns", plaster = "M_Plaster_White" },
                new() { side = -1, z0 = 25.5f, z1 = 28.5f, plaster = "M_Plaster_Terracotta", door = "02_Green", doorX = 0.35f, windows = new[] { new Win(NI, -1.0f, 1.2f) } },
                new() { side = -1, z0 = 28.5f, z1 = 32f, plaster = "M_Plaster_Sand", windows = new[] { new Win(G, 0.5f, 1.35f) }, potX = -1.3f, potLeaf = "M_Leaf_Bougainvillea", quoins = true, patches = 1 },
                // ---- covered souk, right
                new() { side = 1, z0 = 8, z1 = 11.5f, kind = Kind.Shop, shop = "Copper", plaster = "M_Plaster_Sand" },
                new() { side = 1, z0 = 11.5f, z1 = 14.5f, kind = Kind.Shop, shop = "Pottery", plaster = "M_Plaster_White" },
                new() { side = 1, z0 = 14.5f, z1 = 17.2f, kind = Kind.Shop, shop = "Fouta", plaster = "M_Plaster_Ochre" },
                new() { side = 1, z0 = 17.2f, z1 = 19.5f, kind = Kind.Plain, plaster = "M_Plaster_White" },
                new() { side = 1, z0 = 19.5f, z1 = 23f, kind = Kind.Shop, shop = "Workshop", plaster = "M_Plaster_White", door = "04_Artisan" },
                new() { side = 1, z0 = 23f, z1 = 26f, kind = Kind.Shop, shop = "Basketry", plaster = "M_Plaster_Sand" },
                new() { side = 1, z0 = 26f, z1 = 29f, kind = Kind.Shop, shop = "Copper2", plaster = "M_Plaster_White" },
                new() { side = 1, z0 = 29f, z1 = 32f, plaster = "M_Plaster_Ochre", windows = new[] { new Win(SH, -0.4f, 1.35f, "M_Shutter_Green") }, climber = "M_Leaf_Jasmine", climberX = 0.9f },
            };
            foreach (var s in specs) BuildModule(s, s.side < 0 ? L : R);
        }

        static Transform ModuleRoot(Spec s, Transform parent, string name)
        {
            var pose = MedinaLayout.FacadePose(s.side, s.z0, s.z1);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);
            return go.transform;
        }

        static void BuildModule(Spec s, Transform parent)
        {
            string name = $"{(s.side < 0 ? "L" : "R")}_{s.z0:0.#}_{s.kind}{(s.shop != null ? "_" + s.shop : "")}".Replace(',', '.');
            var t = ModuleRoot(s, parent, name);
            BuildModuleContent(s, t, s.z1 - s.z0, name);
        }

        static int _moduleSeed;

        /// <summary>Builds one facade module in frame t (front = local -Z). Also used by ZitounaSoukBuilder.</summary>
        internal static void BuildModuleContent(Spec s, Transform t, float len, string key)
        {
            float L = len + 0.04f, H = s.height;
            int seed = ++_moduleSeed * 97 + 13;
            var wall = M(s.plaster);
            float FrontZ(float y) => s.overhang && y >= OverhangY ? -OverhangDepth : 0f;
            var ops = new List<MedinaFacade.Opening>();
            if (s.kind != Kind.Shop && s.door != null) ops.Add(MedinaDoors.OpeningFor(MedinaDoors.Designs[s.door], s.doorX));
            foreach (var w in s.windows) ops.Add(MedinaFacade.WindowOpening(w.t, w.x, w.y));

            if (s.kind == Kind.Shop)
            {
                var shopOp = BuildShopShell(s, t, L, H, wall);
                MedinaFacade.Grime(t, L, H, 0f, 0f, new List<MedinaFacade.Opening> { shopOp }, seed);
            }
            else
            {
                if (s.overhang)
                {
                    MedinaFacade.Wall(t, $"wall_{key}_lo", L, 0, OverhangY, 3f, 0f, ops.Where(o => o.bottom < OverhangY).ToList(), wall, M("M_Stone_Kadhal"));
                    MedinaFacade.Wall(t, $"wall_{key}_hi", L, OverhangY, H, 3f + OverhangDepth, -OverhangDepth, ops.Where(o => o.bottom >= OverhangY).ToList(), wall, M("M_Stone_Kadhal"));
                    MedinaFacade.OverhangJoists(t, L, OverhangY, OverhangDepth, seed);
                }
                else MedinaFacade.Wall(t, $"wall_{key}", L, 0, H, 3f, 0f, ops, wall, M("M_Stone_Kadhal"));

                var mason = new MeshBuilder(1);
                MedinaFacade.Plinth(mason, L, 0f, ops, seed);
                if (s.quoins) MedinaFacade.Quoins(mason, L, H, FrontZ(H - 1f), seed);
                mason.ToObject("Masonry", t, $"mason_{key}", new[] { M("M_Stone_Kadhal") });
                MedinaFacade.Grime(t, L, H, 0f, FrontZ(H - 1f), ops, seed);
                var rng = new System.Random(seed);
                for (int i = 0; i < s.patches; i++)
                {
                    for (int tries = 0; tries < 12; tries++)
                    {
                        float x = Mathf.Lerp(-L / 2 + 0.6f, L / 2 - 0.6f, (float)rng.NextDouble()), y = Mathf.Lerp(1.0f, H - 2.0f, (float)rng.NextDouble());
                        if (ops.Any(o => x > o.X0 - 0.6f && x < o.X1 + 0.6f && y > o.bottom - 0.6f && y < o.Top + 0.6f)) continue;
                        MedinaFacade.Patch(t, new Vector3(x, y - 0.4f, FrontZ(y) - 0.004f), 0.7f + (float)rng.NextDouble() * 0.5f, seed + i);
                        break;
                    }
                }
                foreach (var x in s.spouts) MedinaFacade.Spout(t, x, H, FrontZ(H - 1f), seed);
            }
            // parapet / cornice
            float cz = FrontZ(H - 0.5f);
            Box("Cornice", t, new Vector3(L, 0.16f, 0.24f), wall, new Vector3(0, H - 0.08f, cz - 0.1f));
            Box("Band", t, new Vector3(L, 0.06f, 0.1f), wall, new Vector3(0, H - 0.4f, cz - 0.04f));

            if (s.kind != Kind.Shop && s.door != null)
            {
                var d = PrefabFactory.Place(MedinaDoors.Prefab(s.door), t, new Vector3(s.doorX, 0, 0));
                DoorInstances[s.door] = d.transform;
            }
            foreach (var w in s.windows) PrefabFactory.Place(MedinaFacade.WindowPrefab(w.t, w.paint), t, new Vector3(w.x, w.y, FrontZ(w.y)));
            if (!float.IsNaN(s.mouchX)) PrefabFactory.Place(MedinaProps.Moucharabieh(s.mouchMat), t, new Vector3(s.mouchX, s.mouchY, FrontZ(s.mouchY)));
            if (s.climber != null) PrefabFactory.Place(MedinaProps.Climber(s.climber, 1.8f, 3.6f, Mathf.RoundToInt(s.z0 * 10) + 7), t, new Vector3(s.climberX, 0, 0));
            if (s.spill != null) PrefabFactory.Place(MedinaProps.Spill(s.spill, Mathf.Min(L - 0.4f, 2.6f), Mathf.RoundToInt(s.z0) + 3), t, new Vector3(0, H - 0.1f, cz - 0.1f));
            if (!float.IsNaN(s.potX)) PrefabFactory.Place(MedinaProps.PottedPlant(s.potLeaf, 0.9f), t, new Vector3(s.potX, 0, -0.35f), new Vector3(0, s.z0 * 37f, 0));
            if (s.wallLantern) PrefabFactory.Place(MedinaProps.WallLantern(), t, new Vector3(s.wallLanternX, 3.1f, FrontZ(3.1f)));
        }

        // ------------------------------------------------------------------ shops
        static MedinaFacade.Opening BuildShopShell(Spec s, Transform t, float L, float H, Material wall)
        {
            bool workshop = s.shop == "Workshop";
            var design = workshop ? MedinaDoors.Designs[s.door] : null;
            float ow = workshop ? design.Width : Mathf.Min(L - 0.8f, 2.3f), pw = (L - ow) / 2, oh = workshop ? design.Height : 2.45f, depth = 2.45f;
            float floorH = workshop ? 0.06f : 0.42f;
            foreach (var sx in new[] { -1, 1 })
            {
                Box("Pier", t, new Vector3(pw, H, 3f), wall, new Vector3(sx * (ow / 2 + pw / 2), H / 2, 1.5f), null, true);
                if (!workshop) Box("PierBase", t, new Vector3(pw, 0.55f, 0.06f), M("M_Stone_Kadhal"), new Vector3(sx * (ow / 2 + pw / 2), 0.275f, -0.03f));
            }
            Box("Upper", t, new Vector3(ow, H - oh, 3f), wall, new Vector3(0, oh + (H - oh) / 2, 1.5f), null, true);
            Box("Back", t, new Vector3(ow, oh, 0.3f), M("M_Plaster_Interior"), new Vector3(0, oh / 2, depth + 0.15f), null, true);
            Box("InnerSideL", t, new Vector3(0.02f, oh, depth), M("M_Plaster_Interior"), new Vector3(-ow / 2 + 0.01f, oh / 2, depth / 2));
            Box("InnerSideR", t, new Vector3(0.02f, oh, depth), M("M_Plaster_Interior"), new Vector3(ow / 2 - 0.01f, oh / 2, depth / 2));
            Box("Platform", t, new Vector3(ow, floorH, depth), M(workshop ? "M_Flagstone" : "M_Wood_Dark"), new Vector3(0, floorH / 2, depth / 2), null, true);
            if (!workshop) Box("PlatformFace", t, new Vector3(ow, floorH, 0.04f), M("M_Stone_Kadhal"), new Vector3(0, floorH / 2, 0f));
            for (int i = 0; i < 4; i++)
                Box("CeilBeam", t, new Vector3(ow, 0.1f, 0.1f), M("M_WoodAged"), new Vector3(0, oh - 0.05f, 0.3f + i * 0.6f));
            if (workshop)
            {
                var d = PrefabFactory.Place(MedinaDoors.Prefab(s.door), t, Vector3.zero);
                DoorInstances[s.door] = d.transform;
                // the open workshop must stay closed to the player: invisible blocker at the threshold
                var block = Group("Blocker", t, new Vector3(0, 1.2f, 0.3f)).AddComponent<BoxCollider>();
                block.size = new Vector3(ow, 2.4f, 0.2f);
            }
            else
            {
                Box("Lintel", t, new Vector3(ow + 0.3f, 0.16f, 0.2f), M("M_WoodAged"), new Vector3(0, oh + 0.08f, -0.06f));
                // propped-up shutter, the traditional souk awning
                string shutter = s.z0 % 2 < 1 ? "M_Shutter_Green" : "M_Shutter_Blue";
                var hinge = Group("Shutter", t, new Vector3(0, oh + 0.2f, -0.12f), Quaternion.Euler(68, 0, 0));
                Box("Panel", hinge.transform, new Vector3(ow + 0.1f, 0.85f, 0.04f), M(shutter), new Vector3(0, -0.425f, 0));
                foreach (var sx in new[] { -1f, 1f })
                    Cylinder("Prop", t, 0.018f, 1.0f, M("M_WoodAged"), new Vector3(sx * (ow / 2 - 0.05f), oh - 0.05f, -0.45f), new Vector3(-55, 0, 0));
            }
            // warm interior glow
            PointLight("ShopGlow", t, new Vector3(0, 2.0f, 1.3f), new Color(1f, 0.72f, 0.45f), workshop ? 1.4f : 0.9f, 3.2f);
            ShopGoods(s.shop, t, ow, oh, depth);
            return new MedinaFacade.Opening { cx = 0, bottom = 0, width = ow + (workshop ? design.Band * 2 : 0.1f), spring = oh + 0.3f, reveal = 0.1f };
        }

        static void Shelf(Transform t, float ow, float y, float depthZ, float d = 0.28f) =>
            Box("Shelf", t, new Vector3(ow - 0.08f, 0.035f, d), M("M_Wood"), new Vector3(0, y, depthZ - d / 2));

        static void ShopGoods(string type, Transform t, float ow, float oh, float depth)
        {
            var g = Group("Goods_" + type, t).transform;
            var rng = new System.Random(type.GetHashCode());
            float R() => (float)rng.NextDouble();
            float floorY = 0.42f;
            switch (type)
            {
                case "Perfume": // Souk el Attarine: flasks of essences, incense
                {
                    string[] glass = { "M_Glass_Amber", "M_Glass_Teal", "M_Glass_Rose", "M_Glass_Clear" };
                    foreach (var y in new[] { 0.95f, 1.35f, 1.75f, 2.12f })
                    {
                        Shelf(g, ow, y, depth);
                        for (float x = -ow / 2 + 0.12f; x < ow / 2 - 0.1f; x += 0.1f + R() * 0.04f)
                            PrefabFactory.Place(MedinaProps.PerfumeBottle(glass[rng.Next(4)], y > 2f ? 1.6f : 1f + R() * 0.5f), g, new Vector3(x, y + 0.02f, depth - 0.14f + R() * 0.06f), new Vector3(0, R() * 360, 0));
                    }
                    Box("Counter", g, new Vector3(ow * 0.7f, 0.5f, 0.45f), M("M_Wood_Dark"), new Vector3(0, floorY + 0.25f, 0.4f));
                    string[] heaps = { "M_Felt_Red", "M_Glaze_Yellow", "M_Terracotta", "M_Basket" };
                    for (int i = 0; i < 4; i++)
                        PrefabFactory.Place(MedinaProps.HeapBowl(heaps[i]), g, new Vector3(-ow * 0.3f + i * ow * 0.2f, floorY + 0.5f, 0.35f));
                    for (int i = 0; i < 5; i++)
                        PrefabFactory.Place(MedinaProps.PerfumeBottle(glass[i % 4], 1.3f), g, new Vector3(-ow * 0.3f + i * 0.15f, floorY + 0.5f, 0.55f));
                    PrefabFactory.Place(MedinaProps.Lantern(true, 0.3f), g, new Vector3(0, oh - 0.05f, 0.9f));
                    PrefabFactory.Place(MedinaProps.Stool(), g, new Vector3(ow * 0.3f, floorY, 1.3f));
                    break;
                }
                case "Chechia": // Souk ech-Chaouachia: red felt caps on wooden forms
                {
                    foreach (var y in new[] { 1.0f, 1.45f, 1.9f })
                    {
                        Shelf(g, ow, y, depth, 0.32f);
                        for (float x = -ow / 2 + 0.15f; x < ow / 2 - 0.12f; x += 0.21f)
                        {
                            int stack = 1 + rng.Next(3);
                            for (int k = 0; k < stack; k++)
                                PrefabFactory.Place(MedinaProps.Chechia(), g, new Vector3(x, y + 0.02f + k * 0.03f, depth - 0.16f), new Vector3(0, R() * 360, 0));
                        }
                    }
                    Box("Workbench", g, new Vector3(ow * 0.6f, 0.4f, 0.5f), M("M_Wood"), new Vector3(-ow * 0.15f, floorY + 0.2f, 0.45f));
                    for (int i = 0; i < 4; i++)
                        PrefabFactory.Place(MedinaProps.ChechiaForm(), g, new Vector3(-ow * 0.38f + i * 0.22f, floorY + 0.4f, 0.45f), new Vector3(0, R() * 360, 0));
                    PrefabFactory.Place(MedinaProps.Basket(1f), g, new Vector3(ow * 0.32f, floorY, 0.4f));
                    for (int k = 0; k < 4; k++) PrefabFactory.Place(MedinaProps.Chechia(), g, new Vector3(ow * 0.32f + (R() - 0.5f) * 0.12f, floorY + 0.1f + k * 0.03f, 0.4f), new Vector3(0, R() * 360, 0));
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.3f), g, new Vector3(0, oh - 0.05f, 1.0f));
                    break;
                }
                case "Copper":
                case "Copper2": // dinanderie: hand-hammered copper and brass
                {
                    string metal = type == "Copper" ? "M_Copper" : "M_Brass";
                    string other = type == "Copper" ? "M_Brass" : "M_Copper";
                    for (int i = 0; i < 6; i++)
                        PrefabFactory.Place(MedinaProps.CopperTray(0.18f + (i % 3) * 0.06f), g, new Vector3(-ow / 2 + 0.3f + (i % 3) * 0.75f, 1.2f + (i / 3) * 0.6f, depth - 0.03f), new Vector3(-90, 0, 0));
                    Shelf(g, ow, 1.0f, depth - 0.0f, 0.3f);
                    for (float x = -ow / 2 + 0.2f; x < ow / 2 - 0.15f; x += 0.32f)
                        PrefabFactory.Place(MedinaProps.CopperPot(rng.Next(2) == 0 ? metal : other, rng.Next(2) == 0), g, new Vector3(x, 1.02f, depth - 0.15f), new Vector3(0, R() * 360, 0));
                    for (int i = 0; i < 5; i++)
                        PrefabFactory.Place(MedinaProps.CopperPot(i % 2 == 0 ? metal : other, i % 3 == 0), g, new Vector3(-ow / 2 + 0.3f + i * 0.4f, floorY, 0.5f + (i % 2) * 0.4f), new Vector3(0, R() * 360, 0), 1.2f);
                    // display outside on the facade (piers) - trays facing the street
                    foreach (var sx in new[] { -1f, 1f })
                        for (int i = 0; i < 2; i++)
                            PrefabFactory.Place(MedinaProps.CopperTray(0.2f), g, new Vector3(sx * (ow / 2 + 0.22f), 1.2f + i * 0.55f, -0.04f), new Vector3(-90, 0, 0));
                    // stack on the street edge
                    PrefabFactory.Place(MedinaProps.CopperPot(metal, false), g, new Vector3(-ow / 2 + 0.25f, 0, -0.35f), new Vector3(0, 20, 0), 1.4f);
                    PrefabFactory.Place(MedinaProps.CopperPot(other, true), g, new Vector3(-ow / 2 + 0.6f, 0, -0.3f), new Vector3(0, 80, 0), 1.6f);
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.4f), g, new Vector3(0, oh - 0.05f, 0.9f));
                    break;
                }
                case "Pottery": // glazed and terracotta ware
                {
                    string[] glazes = { "M_Glaze_Green", "M_Glaze_Yellow", "M_Glaze_Blue", "M_Glaze_White" };
                    for (int i = 0; i < 8; i++)
                        PrefabFactory.Place(MedinaProps.Jar(glazes[i % 4], "plate"), g, new Vector3(-ow / 2 + 0.25f + (i % 4) * (ow - 0.4f) / 3f, 1.15f + (i / 4) * 0.45f, depth - 0.03f), new Vector3(-90, 0, 0), 1.1f);
                    Shelf(g, ow, 0.92f, depth, 0.3f);
                    for (float x = -ow / 2 + 0.18f; x < ow / 2 - 0.15f; x += 0.26f)
                        PrefabFactory.Place(MedinaProps.Jar(glazes[rng.Next(4)], "vase"), g, new Vector3(x, 0.94f, depth - 0.15f), new Vector3(0, R() * 360, 0));
                    for (int i = 0; i < 4; i++)
                        PrefabFactory.Place(MedinaProps.Jar(i % 2 == 0 ? "M_Terracotta" : glazes[i], "jar"), g, new Vector3(-ow / 2 + 0.35f + i * 0.5f, floorY, 0.6f + (i % 2) * 0.5f), new Vector3(0, R() * 360, 0), 1.2f);
                    // big jars outside
                    PrefabFactory.Place(MedinaProps.Jar("M_Terracotta", "jar"), g, new Vector3(-ow / 2 - 0.05f, 0, -0.35f), new Vector3(0, 15, 0), 1.7f);
                    PrefabFactory.Place(MedinaProps.Jar("M_Glaze_Green", "jar"), g, new Vector3(-ow / 2 + 0.45f, 0, -0.3f), new Vector3(0, 70, 0), 1.3f);
                    PrefabFactory.Place(MedinaProps.Jar("M_Glaze_Yellow", "vase"), g, new Vector3(ow / 2 - 0.1f, 0, -0.3f), new Vector3(0, 0, 0), 1.6f);
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.3f), g, new Vector3(0, oh - 0.05f, 1.0f));
                    break;
                }
                case "Kilim": // flat-woven rugs hung outside, rolls inside
                {
                    string[] k = { "M_Kilim_Red", "M_Kilim_Indigo", "M_Kilim_Ochre" };
                    Mesh("Rug", g, MedinaMeshes.Quad("quad_rug_a", 1.1f, 2.0f), M(k[0]), new Vector3(0, 0.4f, depth - 0.02f));
                    Mesh("RugBack", g, MedinaMeshes.Quad("quad_rug_a", 1.1f, 2.0f), M(k[1]), new Vector3(0.6f, 0.42f, depth - 0.03f));
                    // hung on the piers outside
                    foreach (var sx in new[] { -1f, 1f })
                        Mesh("RugOut", g, MedinaMeshes.Quad("quad_rug_b", 0.42f, 1.8f), M(k[sx < 0 ? 2 : 0]), new Vector3(sx * (ow / 2 + 0.22f), 0.35f, -0.02f));
                    Mesh("RugTop", g, MedinaMeshes.Quad("quad_rug_c", 1.6f, 1.0f), M(k[1]), new Vector3(0, oh + 0.35f, -0.03f));
                    for (int i = 0; i < 5; i++)
                        Mesh("Roll", g, MedinaKit.CylinderMesh, M(k[i % 3]), new Vector3(-ow / 2 + 0.3f + i * 0.08f, floorY + 0.12f + (i % 2) * 0.22f, 0.9f + i * 0.15f), new Vector3(0, 0, 90) + new Vector3(0, i * 4f, 0), new Vector3(0.22f, ow * 0.4f, 0.22f));
                    for (int i = 0; i < 4; i++)
                        Box("Folded", g, new Vector3(0.7f, 0.08f, 0.5f), M(k[i % 3]), new Vector3(ow * 0.22f, floorY + 0.04f + i * 0.08f, 0.6f), new Vector3(0, i * 6f, 0));
                    PrefabFactory.Place(MedinaProps.Lantern(true, 0.4f), g, new Vector3(-0.4f, oh - 0.05f, 1.2f));
                    break;
                }
                case "Lanterns": // the lantern maker: the shop glows
                {
                    for (int i = 0; i < 7; i++)
                        PrefabFactory.Place(MedinaProps.Lantern(i % 2 == 0, 0.2f + (i % 3) * 0.25f), g, new Vector3(-ow / 2 + 0.25f + i * (ow - 0.5f) / 6f, oh - 0.05f, 0.5f + (i % 3) * 0.6f));
                    Shelf(g, ow, 1.1f, depth, 0.3f);
                    for (float x = -ow / 2 + 0.25f; x < ow / 2 - 0.2f; x += 0.4f)
                        PrefabFactory.Place(MedinaProps.CopperPot("M_Brass", false), g, new Vector3(x, 1.12f, depth - 0.15f), new Vector3(0, R() * 360, 0), 0.8f);
                    // two lanterns hanging outside from the lintel
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.3f), g, new Vector3(-ow / 2 + 0.2f, oh, -0.3f));
                    PrefabFactory.Place(MedinaProps.Lantern(true, 0.5f), g, new Vector3(ow / 2 - 0.2f, oh, -0.3f));
                    PrefabFactory.Place(MedinaProps.Stool(), g, new Vector3(-ow * 0.2f, floorY, 1.5f));
                    break;
                }
                case "Fouta": // striped cotton cloths and fabrics
                {
                    Cylinder("Rope", g, 0.008f, ow + 0.5f, M("M_Leather"), new Vector3(0, oh + 0.5f, -0.25f), new Vector3(0, 0, 90));
                    for (int i = 0; i < 4; i++)
                        Mesh("Fouta", g, MedinaMeshes.Quad("quad_fouta", 0.5f, 1.2f, true), M(i % 2 == 0 ? "M_Fouta" : "M_Awning"), new Vector3(-ow / 2 + 0.1f + i * 0.62f, oh - 0.7f, -0.25f), new Vector3(0, (i - 1.5f) * 6f, 0));
                    foreach (var y in new[] { 0.95f, 1.45f, 1.95f })
                    {
                        Shelf(g, ow, y, depth, 0.4f);
                        for (float x = -ow / 2 + 0.2f; x < ow / 2 - 0.2f; x += 0.38f)
                            for (int k = 0; k < 3; k++)
                                Box("Bolt", g, new Vector3(0.34f, 0.07f, 0.3f), M(rng.Next(3) == 0 ? "M_Fouta" : (rng.Next(2) == 0 ? "M_Kilim_Ochre" : "M_Awning")), new Vector3(x, y + 0.055f + k * 0.075f, depth - 0.2f), new Vector3(0, (R() - 0.5f) * 10f, 0));
                    }
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.3f), g, new Vector3(0, oh - 0.05f, 1.0f));
                    break;
                }
                case "Workshop": // coppersmith at work (inspired by Souk En-Nhas, the coppersmiths' souk of Tunis)
                {
                    float fy = 0.06f;
                    var wb = new MeshBuilder(3);
                    // anvil on its wooden block, low workbench, brazier
                    wb.BevelBox(1, new Vector3(-0.2f, fy + 0.2f, 1.3f), new Vector3(0.32f, 0.4f, 0.32f), 0.02f, Quaternion.identity);
                    wb.BevelBox(0, new Vector3(-0.2f, fy + 0.46f, 1.3f), new Vector3(0.36f, 0.12f, 0.16f), 0.015f, Quaternion.identity);
                    wb.BevelBox(0, new Vector3(-0.2f, fy + 0.43f, 1.3f), new Vector3(0.12f, 0.08f, 0.1f), 0.01f, Quaternion.identity);
                    wb.BevelBox(1, new Vector3(0.45f, fy + 0.35f, 2.05f), new Vector3(0.9f, 0.06f, 0.5f), 0.01f, Quaternion.identity);
                    foreach (var sx in new[] { -0.38f, 0.38f }) wb.BevelBox(1, new Vector3(0.45f + sx, fy + 0.16f, 2.05f), new Vector3(0.06f, 0.32f, 0.44f), 0.01f, Quaternion.identity);
                    for (int i = 0; i < 3; i++)
                    {
                        // hammers laid on the bench
                        wb.AddMesh(1, MedinaKit.CylinderMesh, Matrix4x4.TRS(new Vector3(0.2f + i * 0.2f, fy + 0.4f, 1.95f), Quaternion.Euler(90, 15 * i, 0), new Vector3(0.025f, 0.13f, 0.025f)));
                        wb.BevelBox(0, new Vector3(0.2f + i * 0.2f + Mathf.Sin(15 * i * Mathf.Deg2Rad) * 0.13f, fy + 0.41f, 1.95f + 0.13f), new Vector3(0.09f, 0.04f, 0.04f), 0.006f, Quaternion.Euler(0, 15 * i, 0));
                    }
                    wb.ToObject("Workbench", g, "workshop_bench", new[] { M("M_Iron_Aged"), M("M_WoodAged"), M("M_Copper") });
                    var brazier = Mesh("Brazier", g, MedinaMeshes.Lathe("lathe_brazier", new[] { new Vector2(0, 0), new Vector2(0.12f, 0), new Vector2(0.2f, 0.18f), new Vector2(0.22f, 0.2f), new Vector2(0.18f, 0.2f), new Vector2(0, 0.14f) }, 20), M("M_Iron_Aged"), new Vector3(-0.6f, fy, 0.9f));
                    Sphere("Embers", g, 0.13f, M("M_LanternGlow_Color"), new Vector3(-0.6f, fy + 0.15f, 0.9f), new Vector3(1.2f, 0.35f, 1.2f));
                    PointLight("EmberGlow", g, new Vector3(-0.6f, fy + 0.5f, 0.9f), new Color(1f, 0.5f, 0.25f), 1.2f, 2.2f);
                    for (int i = 0; i < 5; i++)
                        PrefabFactory.Place(MedinaProps.CopperTray(0.16f + (i % 3) * 0.06f), g, new Vector3(-ow / 2 + 0.3f + i * 0.35f, 1.3f + (i % 2) * 0.5f, depth - 0.03f), new Vector3(-90, 0, 0));
                    PrefabFactory.Place(MedinaProps.CopperPot("M_Copper", false), g, new Vector3(0.75f, fy, 1.0f), new Vector3(0, 30, 0), 1.3f);
                    PrefabFactory.Place(MedinaProps.CopperPot("M_Copper", true), g, new Vector3(0.45f, fy + 0.38f, 2.15f), new Vector3(0, 70, 0), 0.9f);
                    PrefabFactory.Place(MedinaProps.CopperTray(0.24f), g, new Vector3(-0.2f, fy + 0.53f, 1.3f), new Vector3(0, 0, 0));
                    PrefabFactory.Place(MedinaProps.Stool(), g, new Vector3(0.1f, fy, 0.95f), new Vector3(0, 25, 0));
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.35f), g, new Vector3(0, oh - 0.05f, 1.4f));
                    // finished wares outside the door
                    PrefabFactory.Place(MedinaProps.CopperPot("M_Copper", false), g, new Vector3(-ow / 2 - 0.55f, 0, -0.35f), new Vector3(0, 10, 0), 1.5f);
                    break;
                }
                case "Basketry": // woven alfa-grass baskets and mats
                {
                    for (int i = 0; i < 6; i++)
                        PrefabFactory.Place(MedinaProps.Basket(0.8f + (i % 3) * 0.3f), g, new Vector3(-ow / 2 + 0.3f + (i % 3) * 0.7f, 1.2f + (i / 3) * 0.55f, depth - 0.03f), new Vector3(-90, 0, 0));
                    for (int i = 0; i < 4; i++)
                        for (int k = 0; k < 3; k++)
                            PrefabFactory.Place(MedinaProps.Basket(1.1f - k * 0.12f), g, new Vector3(-ow / 2 + 0.35f + i * 0.5f, floorY + k * 0.04f, 0.7f + (i % 2) * 0.5f), new Vector3(0, R() * 360, 0));
                    PrefabFactory.Place(MedinaProps.Basket(1.5f), g, new Vector3(-ow / 2 + 0.1f, 0, -0.35f));
                    PrefabFactory.Place(MedinaProps.Basket(1.2f), g, new Vector3(-ow / 2 + 0.1f, 0.28f, -0.35f), new Vector3(0, 40, 0));
                    PrefabFactory.Place(MedinaProps.Basket(1.3f), g, new Vector3(ow / 2 - 0.2f, 0, -0.32f));
                    PrefabFactory.Place(MedinaProps.Lantern(false, 0.35f), g, new Vector3(0, oh - 0.05f, 1.0f));
                    break;
                }
            }
        }

        // ================================================================== sabat passages and arches
        /// <summary>Renders a shared multi-material mesh at a local pose.</summary>
        static GameObject MultiMesh(string name, Transform parent, Mesh mesh, Material[] mats, Vector3 pos, Vector3 euler)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static Material[] AblaqMats => new[] { M("M_Stone_Light"), M("M_Stone_Dark"), M("M_Mortar") };

        /// <summary>A vaulted passage under a room bridging the street (sabat). Front face toward -Z.</summary>
        static Transform Sabat(string name, float z0, float z1, float spring, float wallTop, bool monumentalFront)
        {
            float zc = (z0 + z1) * 0.5f, len = z1 - z0;
            float hw = MedinaLayout.HalfWidth(zc), ow = hw * 2f, W = ow + 1.4f;
            var go = Group(name, _env, MedinaLayout.Centre(zc), Quaternion.LookRotation(MedinaLayout.Tangent(zc)));
            var t = go.transform;
            float top = spring + hw; // semicircular
            float spTop = top + 0.6f;
            // spandrel wall pierced by the arch (front + back)
            var outline = MedinaMeshes.ArchOutline(ow, spring, 0f, 28);
            var poly = new List<Vector2> { new(W / 2, spring), new(W / 2, spTop), new(-W / 2, spTop), new(-W / 2, spring), new(-ow / 2, spring) };
            for (int i = outline.Count - 2; i >= 3; i--) poly.Add(outline[i]); // arc from left to right
            poly.Add(new Vector2(ow / 2, spring));
            var spandrel = MedinaMeshes.ExtrudedPanel($"spandrel_{name}", poly, 0.5f, new Vector2(0, spTop - 0.001f), true);
            var wallMat = M("M_Plaster_White");
            Mesh("Spandrel_Front", t, spandrel, wallMat, new Vector3(0, 0, -len / 2 + 0.25f));
            Mesh("Spandrel_Back", t, spandrel, wallMat, new Vector3(0, 0, len / 2 - 0.25f), new Vector3(0, 180, 0));
            Mesh("Vault", t, MedinaMeshes.BarrelVault($"vault_{name}", ow, len), wallMat, new Vector3(0, spring, -len / 2));
            // the room above, with real window openings on the street face
            var roomOps = new List<MedinaFacade.Opening>();
            if (monumentalFront) { roomOps.Add(MedinaFacade.WindowOpening(WindowType.GrilleHood, -1.1f, top + 2.4f)); roomOps.Add(MedinaFacade.WindowOpening(WindowType.GrilleHood, 1.1f, top + 2.4f)); }
            else roomOps.Add(MedinaFacade.WindowOpening(WindowType.Small, -1.0f, top + 1.0f));
            MedinaFacade.Wall(t, $"sabat_room_{name}", W, spTop, wallTop, len, -len / 2, roomOps, wallMat, wallMat, true, true);
            foreach (var o in roomOps)
                PrefabFactory.Place(MedinaFacade.WindowPrefab(o.width > 0.6f ? WindowType.GrilleHood : WindowType.Small), t, new Vector3(o.cx, o.bottom, -len / 2));

            // arches of individual voussoirs, alternating light and dark stone, with keystone and imposts
            var back = new MeshBuilder(3);
            MedinaMasonry.Arch(back, ow, spring, 0f, 0.36f, 0.12f, 13, true, true, name.Length * 7);
            MultiMesh("Arch_Back", t, back.ToMesh($"sabat_arch_back_{name}"), AblaqMats, new Vector3(0, 0, len / 2), new Vector3(0, 180, 0));
            var front = new MeshBuilder(3);
            MedinaMasonry.Arch(front, ow, spring, 0f, 0.36f, 0.12f, 13, true, true, name.Length * 7 + 1);
            if (monumentalFront) MedinaMasonry.Alfiz(front, hw + 0.56f, top + 0.56f, 0.28f, 0.1f, 5);
            MultiMesh("Arch_Front", t, front.ToMesh($"sabat_arch_front_{name}"), monumentalFront ? new[] { M("M_Stone_Light"), M("M_Stone_Dark"), M("M_Mortar") } : AblaqMats, new Vector3(0, 0, -len / 2), Vector3.zero);
            Box("Cornice", t, new Vector3(W + 0.1f, 0.16f, len + 0.5f), wallMat, new Vector3(0, wallTop - 0.08f, 0));
            PrefabFactory.Place(MedinaProps.Lantern(false, 0.5f), t, new Vector3(0, top - 0.02f, 0));

            if (monumentalFront)
            {
                // carved plaster frieze and green tiled hood above the stone frame
                Box("Frieze", t, new Vector3(ow + 1.2f, 0.6f, 0.06f), M("M_Stucco"), new Vector3(0, top + 1.25f, -len / 2 - 0.03f));
                var hood = Group("TileHood", t, new Vector3(0, top + 1.8f, -len / 2 - 0.3f), Quaternion.Euler(26, 0, 0));
                Box("Tiles", hood.transform, new Vector3(ow + 1.8f, 0.06f, 0.65f), M("M_Glaze_Green"), Vector3.zero);
                for (int i = 0; i < 14; i++)
                    Cylinder("Ridge", hood.transform, 0.03f, 0.65f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(ow + 1.6f) / 2, (ow + 1.6f) / 2, i / 13f), 0.035f, 0), new Vector3(90, 0, 0));
            }
            else
                PrefabFactory.Place(MedinaProps.Moucharabieh("M_Shutter_Blue"), t, new Vector3(0.5f, top + 0.9f, -len / 2));
            return t;
        }

        static void BuildPassages()
        {
            Sabat("Sabat_Entrance", 0f, 5f, 2.55f, 8.4f, true);
            Sabat("Sabat_Souk", MedinaLayout.SabatZ0, MedinaLayout.SabatZ1, 2.6f, 7.4f, false);
            // flying buttress arches between facing walls, typical of Tunis medina lanes
            FlyingArch("Buttress_1", 6.5f, 3.4f);
            FlyingArch("Buttress_2", 31f, 3.6f);
        }

        static void FlyingArch(string name, float z, float baseY)
        {
            float hw = MedinaLayout.HalfWidth(z);
            var go = Group(name, _env, MedinaLayout.Centre(z) + Vector3.up * baseY, Quaternion.LookRotation(MedinaLayout.Tangent(z)));
            Mesh("Arch", go.transform, MedinaMeshes.ArchFrame($"flyarch_{name}", hw * 2f, 0.05f, 0f, 0.42f, 0.5f, 24), M("M_Plaster_White"), Vector3.zero);
            Box("Top", go.transform, new Vector3(hw * 2f + 1.2f, 0.35f, 0.5f), M("M_Plaster_White"), new Vector3(0, hw + 0.05f + 0.42f + 0.1f, 0));
        }

        // ================================================================== souk canopy
        static void BuildCanopy()
        {
            var c = Group("Souk_Canopy", _env).transform;
            var reed = M("M_ReedMat"); var beam = M("M_WoodAged");
            var openings = new HashSet<int> { 12, 24 }; // gaps in the matting: pools of sunlight
            for (float z = MedinaLayout.SoukStart; z < MedinaLayout.SoukEnd; z += 1f)
            {
                if (z + 1 > MedinaLayout.SabatZ0 && z < MedinaLayout.SabatZ1) continue;
                float zc = z + 0.5f, hw = MedinaLayout.HalfWidth(zc);
                var piece = Group($"Canopy_{z:0}", c, MedinaLayout.Centre(zc) + Vector3.up * MedinaLayout.CanopyHeight, Quaternion.LookRotation(MedinaLayout.Tangent(zc)));
                Box("Beam", piece.transform, new Vector3(hw * 2 + 0.6f, 0.12f, 0.12f), beam, new Vector3(0, 0, -0.5f));
                if (Mathf.RoundToInt(z) % 3 == 0) Box("Purlin", piece.transform, new Vector3(0.08f, 0.08f, 1.02f), beam, new Vector3(Mathf.Sin(z) * 0.6f, 0.1f, 0));
                if (openings.Contains(Mathf.RoundToInt(z))) continue;
                var q = Mesh("Reeds", piece.transform, MedinaMeshes.Quad("quad_reed", 1, 1, true), reed, new Vector3(0, 0.08f, -0.5f), new Vector3(90, 0, 0), new Vector3(hw * 2 + 0.5f, 1.03f, 1));
            }
            // hanging fabrics strung across the souk
            foreach (var z in new[] { 10.2f, 21.2f, 27.4f })
            {
                float hw = MedinaLayout.HalfWidth(z);
                var line = Group($"FabricLine_{z:0}", c, MedinaLayout.Centre(z) + Vector3.up * 3.5f, Quaternion.LookRotation(MedinaLayout.Tangent(z)));
                Cylinder("Rope", line.transform, 0.007f, hw * 2, M("M_Leather"), Vector3.zero, new Vector3(0, 0, 90));
                string[] mats = { "M_Kilim_Red", "M_Fouta", "M_Kilim_Indigo", "M_Awning", "M_Kilim_Ochre" };
                for (int i = 0; i < 3; i++)
                    Mesh("Cloth", line.transform, MedinaMeshes.Quad("quad_cloth", 0.7f, 0.9f, true), M(mats[(i + Mathf.RoundToInt(z)) % mats.Length]), new Vector3(-hw + 0.9f + i * (hw * 2 - 1.8f) / 2f, -0.9f, 0), new Vector3(0, 90 + (i - 1) * 8f, 0));
            }
        }

        // ================================================================== placette (small square)
        static void BuildPlacette()
        {
            var P = Group("Placette", _env).transform;
            float z0 = MedinaLayout.PlacetteStart, z1 = MedinaLayout.PlacetteEnd, phw = MedinaLayout.PlacetteHalfWidth;
            // walls closing the street ends of the square (facing +Z)
            foreach (var sx in new[] { -1, 1 })
            {
                float inner = MedinaLayout.HalfWidth(z0 - 0.1f), width = phw - inner + 0.6f;
                var t = Group(sx < 0 ? "Corner_L" : "Corner_R", P, new Vector3(sx * (inner + width / 2 - 0.05f), 0, z0), Quaternion.LookRotation(Vector3.back)).transform;
                BuildModuleContent(new Spec { height = 7.2f, plaster = sx < 0 ? "M_Plaster_Sand" : "M_Plaster_White", potX = 0f, potLeaf = sx < 0 ? "M_Leaf_Jasmine" : "M_Leaf_Bougainvillea", windows = new[] { new Win(SM, 0f, 4.2f) }, quoins = sx > 0 }, t, width, sx < 0 ? "Corner_L" : "Corner_R");
            }
            var L = Group("Placette_Left", P).transform; var R = Group("Placette_Right", P).transform;
            // Phase 1 (défi 4) : la maison L z 32..37 est percée d'une entrée couverte vers la ruelle de l'est (MessengerAlleyBuilder).
            // Module d'origine : Spec L 32..37, M_Plaster_White, fenêtres G / SH / SM. On consomme sa graine aléatoire
            // pour que les façades suivantes restent identiques.
            _moduleSeed++;
            var fountain = new Spec { side = -1, z0 = 37, z1 = 41.5f, height = 7.0f, plaster = "M_Plaster_Ochre", windows = new[] { new Win(GH, -1.4f, 4.5f), new Win(GH, 1.4f, 4.5f) } };
            BuildModule(fountain, L);
            BuildFountain(ModuleRoot(fountain, L, "Sabil_Fountain"));
            BuildModule(new Spec { side = -1, z0 = 41.5f, z1 = z1 + 0.3f, height = 8f, plaster = "M_Plaster_White", overhang = true, mouchX = 0.3f, mouchY = 4.1f, mouchMat = "M_Shutter_Green", windows = new[] { new Win(G, -1.6f, 1.35f), new Win(NI, 1.5f, 1.3f) }, wallLantern = true, wallLanternX = 0.3f, quoins = true }, L);

            // Milestone 5: the plain facade R z 32..36.5 became the gateway to the Zitouna quarter (ZitounaSoukBuilder.BuildGateway).
            // Former spec: height 7.4, M_Plaster_Ochre, windows (G -0.8 1.35) (SM 0.8 4.5), jasmine climber, quoins, spout.
            _moduleSeed++; // keep the random seeds (grime, patches) of the following facades unchanged
            BuildModule(new Spec { side = 1, z0 = 36.5f, z1 = 41.5f, height = 7f, plaster = "M_Plaster_White", door = "02_Blue", doorX = 1.1f, windows = new[] { new Win(SM, 1.1f, 4.6f) }, mouchX = -1.1f, mouchMat = "M_Wood_Dark", wallLantern = true, wallLanternX = -0.05f }, R);
            BuildModule(new Spec { side = 1, z0 = 41.5f, z1 = z1 + 0.3f, height = 8.4f, plaster = "M_Plaster_Sand", windows = new[] { new Win(GH, 0.3f, 1.35f), new Win(SH, 0.3f, 4.6f, "M_Shutter_Green") }, spill = "M_Leaf_Jasmine", spouts = new[] { 1.5f }, patches = 1 }, R);

            // square life: bench, baskets, stools, potted plants
            var life = Group("Square_Props", P).transform;
            var bench = new MeshBuilder(1);
            bench.BevelBox(0, new Vector3(0, 0.38f, 0), new Vector3(2.0f, 0.1f, 0.5f), 0.02f, Quaternion.identity);
            foreach (var x in new[] { -0.8f, 0f, 0.8f }) bench.BevelBox(0, new Vector3(x, 0.17f, 0), new Vector3(0.3f, 0.34f, 0.42f), 0.015f, Quaternion.identity);
            var b = bench.ToObject("StoneBench", life, "square_bench", new[] { M("M_Stone_Kadhal") });
            b.transform.SetLocalPositionAndRotation(new Vector3(phw - 0.3f, 0, 40.1f), Quaternion.Euler(0, 90, 0)); // Milestone 5: moved from z 34.8, which is now the gateway to the Zitouna quarter
            var bc = b.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.22f, 0); bc.size = new Vector3(2.0f, 0.45f, 0.5f);
            PrefabFactory.Place(MedinaProps.Stool(), life, new Vector3(phw - 1.1f, 0, 39.9f), new Vector3(0, 12, 0));
            PrefabFactory.Place(MedinaProps.Basket(1.4f), life, new Vector3(phw - 0.5f, 0, 42.2f));
            PrefabFactory.Place(MedinaProps.Basket(1.1f), life, new Vector3(phw - 0.55f, 0.27f, 42.25f), new Vector3(0, 30, 0));
            PrefabFactory.Place(MedinaProps.Jar("M_Terracotta", "jar"), life, new Vector3(phw - 0.45f, 0, 43.0f), new Vector3(0, 33, 0), 1.6f);
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.1f), life, new Vector3(-phw + 0.5f, 0, 36.5f)); // Phase 1 : décalé hors de l'entrée de la ruelle (z 35.5 → 36.5)
        }

        static void BuildFountain(Transform t)
        {
            // public wall fountain (sabil): tiled niche in an arch of alternating stones, marble basin, brass spout
            float w = 1.7f, spring = 1.9f, hs = 0.15f;
            var g = Group("Fountain", t).transform;
            var geo = MedinaMasonry.ArchGeo.From(w, spring, hs);
            float halfW = geo.R + 0.3f + 0.05f, alfizTop = geo.Top + 0.3f + 0.08f;
            Box("TilePanel", g, new Vector3(halfW * 2, alfizTop, 0.04f), M("M_Tile_Qallaline"), new Vector3(0, alfizTop / 2, -0.02f));
            var mb = new MeshBuilder(3);
            MedinaMasonry.Arch(mb, w, spring, hs, 0.3f, 0.2f, 11, true, true, 77);
            MedinaMasonry.Alfiz(mb, halfW, alfizTop, 0.22f, 0.14f, 78);
            mb.ToObject("StoneArch", g, "fountain_arch_blocks", AblaqMats);
            float top = alfizTop + 0.22f;
            Box("Plaque", g, new Vector3(1.2f, 0.4f, 0.05f), M("M_Marble"), new Vector3(0, top + 0.35f, -0.04f));
            var hood = Group("TileHood", g, new Vector3(0, top + 0.85f, -0.25f), Quaternion.Euler(26, 0, 0));
            Box("Tiles", hood.transform, new Vector3(w + 1.6f, 0.05f, 0.55f), M("M_Glaze_Green"), Vector3.zero);
            for (int i = 0; i < 10; i++)
                Cylinder("Ridge", hood.transform, 0.028f, 0.55f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(w + 1.4f) / 2, (w + 1.4f) / 2, i / 9f), 0.03f, 0), new Vector3(90, 0, 0));
            // basin
            var marble = M("M_Marble");
            Box("Basin_Front", g, new Vector3(w + 0.1f, 0.62f, 0.1f), marble, new Vector3(0, 0.31f, -0.8f), null, true);
            Box("Basin_L", g, new Vector3(0.1f, 0.62f, 0.75f), marble, new Vector3(-w / 2, 0.31f, -0.45f), null, true);
            Box("Basin_R", g, new Vector3(0.1f, 0.62f, 0.75f), marble, new Vector3(w / 2, 0.31f, -0.45f), null, true);
            Box("Basin_Lip", g, new Vector3(w + 0.22f, 0.06f, 0.16f), marble, new Vector3(0, 0.64f, -0.82f));
            Box("Basin_Floor", g, new Vector3(w, 0.3f, 0.75f), M("M_Stone_Kadhal"), new Vector3(0, 0.15f, -0.45f));
            Mesh("Water", g, MedinaMeshes.Quad("quad_water", w - 0.1f, 0.68f), M("M_Water"), new Vector3(0, 0.52f, -0.77f), new Vector3(90, 0, 0), null, false, false);
            Cylinder("Spout", g, 0.025f, 0.24f, M("M_Brass_Aged"), new Vector3(0, 1.2f, -0.14f), new Vector3(90, 0, 0));
            Mesh("Rosette", g, MedinaMeshes.Torus("torus_rosette", 0.06f, 0.015f), M("M_Brass_Aged"), new Vector3(0, 1.2f, -0.04f));
            Mesh("Stream", g, MedinaKit.CylinderMesh, M("M_Glass_Clear"), new Vector3(0, 0.86f, -0.26f), null, new Vector3(0.018f, 0.34f, 0.018f), false, false);
            Cylinder("Cup_Chain", g, 0.004f, 0.5f, M("M_Iron_Aged"), new Vector3(0.55f, 1.0f, -0.1f));
            PrefabFactory.Place(MedinaProps.CopperPot("M_Brass", false), g, new Vector3(0.55f, 0.66f, -0.8f), null, 0.4f);
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.0f, "M_Glaze_Green"), g, new Vector3(-halfW - 0.55f, 0, -0.4f));
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Bougainvillea", 1.0f), g, new Vector3(halfW + 0.55f, 0, -0.4f));
        }

        // ================================================================== the first door (focal point)
        public static float MonumentalPlaqueY;

        static void BuildMonumentalDoor()
        {
            float z = MedinaLayout.PlacetteEnd, W = MedinaLayout.PlacetteHalfWidth * 2 + 0.8f, H = 10.5f;
            var t = Group("MonumentalDoor_Facade", _env, new Vector3(0, 0, z), Quaternion.LookRotation(Vector3.forward)).transform;
            var wall = M("M_Plaster_White"); var k = M("M_Stone_Kadhal");
            var d = MedinaDoors.Designs["01_Monumental"];
            var geo = MedinaMasonry.ArchGeo.From(d.Width, d.Height, d.Horseshoe);
            float halfW = geo.R + d.Band + 0.28f + 0.3f, alfizTop = geo.Top + d.Band + 0.22f + 0.3f;
            float px = halfW + 0.9f;
            var ops = new List<MedinaFacade.Opening> { MedinaDoors.OpeningFor(d, 0f) };
            foreach (var sx in new[] { -1f, 1f }) ops.Add(MedinaFacade.WindowOpening(WindowType.GrilleHood, sx * px, 4.9f));
            MedinaFacade.Wall(t, "wall_monumental", W, 0, H, 3f, 0f, ops, wall, k);
            var mason = new MeshBuilder(1);
            MedinaFacade.Plinth(mason, W, 0f, ops, 1234);
            mason.ToObject("Masonry", t, "mason_monumental", new[] { k });
            MedinaFacade.Grime(t, W, H, 0f, 0f, ops, 4321);
            Box("Cornice", t, new Vector3(W, 0.2f, 0.3f), wall, new Vector3(0, H - 0.1f, -0.12f));

            var door = PrefabFactory.Place(MedinaDoors.Prefab("01_Monumental"), t, Vector3.zero);
            door.name = "TheFirstDoor";
            DoorInstances["01_Monumental"] = door.transform;
            // marble steps leading up to the threshold
            var steps = new MeshBuilder(1);
            steps.BevelBox(0, new Vector3(0, 0.07f, -0.62f), new Vector3(d.Width + 1.7f, 0.14f, 0.75f), 0.02f, Quaternion.identity);
            steps.BevelBox(0, new Vector3(0, 0.2f, -0.42f), new Vector3(d.Width + 1.0f, 0.14f, 0.42f), 0.02f, Quaternion.identity);
            var st = steps.ToObject("Steps", t, "monumental_steps", new[] { M("M_Marble") });
            var sc = st.AddComponent<BoxCollider>(); sc.center = new Vector3(0, 0.14f, -0.6f); sc.size = new Vector3(d.Width + 1.7f, 0.28f, 0.8f);

            // flanking Qallaline tile panels framed in stone, stone benches below (dukkana), lanterns, windows
            foreach (var sx in new[] { -1f, 1f })
            {
                float x = sx * px;
                Box("TilePanel", t, new Vector3(1.4f, 2.2f, 0.04f), M("M_Tile_Qallaline"), new Vector3(x, 1.75f, -0.02f));
                var fr = new MeshBuilder(1);
                fr.BevelBox(0, new Vector3(x, 2.9f, -0.05f), new Vector3(1.62f, 0.11f, 0.1f), 0.012f, Quaternion.identity);
                fr.BevelBox(0, new Vector3(x, 0.6f, -0.05f), new Vector3(1.62f, 0.11f, 0.1f), 0.012f, Quaternion.identity);
                fr.BevelBox(0, new Vector3(x - 0.755f, 1.75f, -0.05f), new Vector3(0.11f, 2.2f, 0.1f), 0.012f, Quaternion.identity);
                fr.BevelBox(0, new Vector3(x + 0.755f, 1.75f, -0.05f), new Vector3(0.11f, 2.2f, 0.1f), 0.012f, Quaternion.identity);
                fr.BevelBox(0, new Vector3(x, 0.225f, -0.27f), new Vector3(1.55f, 0.45f, 0.52f), 0.02f, Quaternion.identity);
                var frGo = fr.ToObject(sx < 0 ? "TileFrame_L" : "TileFrame_R", t, $"monumental_tileframe_{(sx < 0 ? "L" : "R")}", new[] { k });
                var bcol = frGo.AddComponent<BoxCollider>(); bcol.center = new Vector3(x, 0.225f, -0.27f); bcol.size = new Vector3(1.55f, 0.45f, 0.52f);
                PrefabFactory.Place(MedinaProps.WallLantern(), t, new Vector3(x, 3.55f, 0));
                PrefabFactory.Place(MedinaFacade.WindowPrefab(WindowType.GrilleHood), t, new Vector3(x, 4.9f, 0));
                PrefabFactory.Place(MedinaProps.Jar("M_Glaze_Green", "jar"), t, new Vector3(sx * (W / 2 - 0.45f), 0, -0.45f), new Vector3(0, sx * 30, 0), 1.6f);
                PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.3f), t, new Vector3(sx * 2.55f, 0, -0.75f));
            }
            // marble plaque (the ancient inscription is added with the interaction milestone), carved frieze, tiled hood
            MonumentalPlaqueY = alfizTop + 0.6f;
            Box("Plaque", t, new Vector3(2.0f, 0.75f, 0.08f), M("M_Marble"), new Vector3(0, MonumentalPlaqueY, -0.08f));
            var pf = new MeshBuilder(1);
            pf.BevelBox(0, new Vector3(0, MonumentalPlaqueY, -0.035f), new Vector3(2.24f, 0.98f, 0.07f), 0.015f, Quaternion.identity);
            pf.ToObject("PlaqueFrame", t, "monumental_plaqueframe", new[] { k });
            Box("Frieze", t, new Vector3(W - 1.6f, 0.75f, 0.06f), M("M_Stucco"), new Vector3(0, alfizTop + 1.6f, -0.03f));
            var hood = Group("TileHood", t, new Vector3(0, alfizTop + 2.25f, -0.35f), Quaternion.Euler(26, 0, 0));
            Box("Tiles", hood.transform, new Vector3(W - 1.0f, 0.06f, 0.75f), M("M_Glaze_Green"), Vector3.zero);
            for (int i = 0; i < 22; i++)
                Cylinder("Ridge", hood.transform, 0.032f, 0.75f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(W - 1.2f) / 2, (W - 1.2f) / 2, i / 21f), 0.04f, 0), new Vector3(90, 0, 0));
            var br = new MeshBuilder(1);
            for (int i = 0; i < 6; i++)
                br.BevelBox(0, new Vector3(Mathf.Lerp(-(W - 1.4f) / 2, (W - 1.4f) / 2, i / 5f), alfizTop + 2.1f, -0.2f), new Vector3(0.08f, 0.22f, 0.4f), 0.012f, Quaternion.identity);
            br.ToObject("HoodBrackets", t, "monumental_brackets", new[] { M("M_WoodAged") });
            PrefabFactory.Place(MedinaProps.Spill("M_Leaf_Bougainvillea", 3.0f, 99), t, new Vector3(-2.8f, H - 0.1f, -0.1f));

            // a warm accent so the door reads as the destination even in shade
            var accent = Group("DoorAccentLight", t, new Vector3(0, 5.5f, -4.5f), Quaternion.Euler(35, 0, 0)).AddComponent<Light>();
            accent.type = LightType.Spot; accent.spotAngle = 55; accent.innerSpotAngle = 25; accent.range = 12; accent.intensity = 2.5f;
            accent.color = new Color(1f, 0.78f, 0.52f); accent.shadows = LightShadows.Soft;
        }

        static void BuildBounds()
        {
            var b = Group("Bounds", _env).transform;
            var col = Group("Back_Blocker", b, new Vector3(0, 2, MedinaLayout.StreetStart + 0.6f)).AddComponent<BoxCollider>();
            col.size = new Vector3(8, 4, 0.5f);
            // closing wall behind the camera of the arrival shot (rarely seen, keeps the space believable)
            Box("Back_Wall", b, new Vector3(8, 8, 1), M("M_Plaster_Sand"), new Vector3(0, 4, MedinaLayout.StreetStart - 0.5f), null, true);
        }

        // ================================================================== FX
        static void BuildFX()
        {
            Dust("Dust_Souk", new Vector3(0.6f, 2.2f, 19f), new Vector3(4f, 4f, 22f), 220);
            Dust("Dust_Passage", new Vector3(0, 1.8f, 3f), new Vector3(3.2f, 3.4f, 6f), 60);
            Dust("Dust_Door", new Vector3(0, 2.5f, 44f), new Vector3(7f, 5f, 5f), 120);
            // fake volumetric shafts under the gaps of the reed canopy, aligned with the sun
            var sunDir = SunRotation * Vector3.forward;
            foreach (var z in new[] { 12.5f, 24.5f, 18.4f })
            {
                var c = MedinaLayout.Centre(z);
                for (int i = 0; i < 3; i++)
                {
                    var p = c + new Vector3((i - 1) * 0.7f, 2.2f, (i - 1) * 0.3f);
                    var go = Mesh("SunShaft", _fx, MedinaMeshes.Quad("quad_shaft", 1, 1, true), M("M_SunShaft"), p, null, new Vector3(0.9f, 6.5f, 1f), false, false);
                    go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(sunDir, Vector3.up), -sunDir) ;
                    go.transform.position = p + sunDir * 3.2f;
                    GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)0);
                }
            }
        }

        internal static void Dust(string name, Vector3 centre, Vector3 size, int max, Transform parent = null)
        {
            var go = Group(name, parent != null ? parent : _fx, centre);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.startLifetime = new ParticleSystem.MinMaxCurve(8, 14);
            main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.75f, 0.5f), new Color(1f, 0.85f, 0.6f, 0.25f));
            main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = max / 11f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.08f; noise.frequency = 0.25f; noise.scrollSpeed = 0.05f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.02f); vel.x = new ParticleSystem.MinMaxCurve(0.01f, 0.03f); vel.z = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("M_Dust"); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        // ================================================================== lighting & post
        /// <summary>Warm mid-afternoon sun shining up the street towards the door (from behind the arriving player).</summary>
        public static readonly Quaternion SunRotation = Quaternion.Euler(38f, 32f, 0f);

        static void BuildLighting(Transform parent)
        {
            var sunGo = Group("Sun", parent, Vector3.up * 20, SunRotation);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.84f, 0.64f); sun.intensity = 2.3f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.92f; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            if (!sunGo.TryGetComponent(out UniversalAdditionalLightData _)) sunGo.AddComponent<UniversalAdditionalLightData>();

            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "SKY_MedinaAfternoon" };
            sky.SetFloat("_SunSize", 0.035f); sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", 1.15f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.72f));
            sky.SetColor("_GroundColor", new Color(0.55f, 0.45f, 0.36f));
            sky.SetFloat("_Exposure", 1.15f);
            MedinaAssetUtil.EnsureFolder(SettingsFolder);
            AssetDatabase.DeleteAsset($"{SettingsFolder}/SKY_MedinaAfternoon.mat");
            AssetDatabase.CreateAsset(sky, $"{SettingsFolder}/SKY_MedinaAfternoon.mat");

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // narrow streets: the "sky" fill is warm bounce from sunlit walls, the floor bounce is ochre
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.62f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.47f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.28f, 0.2f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = new Color(0.82f, 0.72f, 0.58f);

            // fill bounce: light reflected by the sunlit right-hand walls onto the shaded side
            var bounce = Group("Bounce_Fill", parent, new Vector3(0, 8, 20), Quaternion.Euler(25, -110, 0)).AddComponent<Light>();
            bounce.type = LightType.Directional; bounce.color = new Color(1f, 0.78f, 0.58f); bounce.intensity = 0.25f; bounce.shadows = LightShadows.None;

            // reflection probes for metal & glaze
            foreach (var (n, p, s) in new[] { ("Probe_Souk", new Vector3(0.6f, 2f, 19f), new Vector3(6, 5, 24)), ("Probe_Square", new Vector3(0, 2.5f, 40f), new Vector3(10, 7, 16)), ("Probe_Entry", new Vector3(0, 2f, -3f), new Vector3(5, 5, 14)) })
            {
                var rp = Group(n, parent, p).AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Baked; rp.size = s; rp.boxProjection = true; rp.resolution = 256; rp.intensity = 1f;
            }

            // post-processing
            var vol = Group("Global_Volume", parent).AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1;
            vol.sharedProfile = CreateVolumeProfile();
        }

        static VolumeProfile CreateVolumeProfile()
        {
            string path = $"{SettingsFolder}/VP_Medina.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }

            var tm = Add<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.72f); bloom.tint.Override(new Color(1f, 0.86f, 0.7f));
            var ca = Add<ColorAdjustments>(); ca.postExposure.Override(0.35f); ca.contrast.Override(14f); ca.saturation.Override(4f);
            var wb = Add<WhiteBalance>(); wb.temperature.Override(10f); wb.tint.Override(2f);
            var smh = Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.93f, 0.98f, 1.06f, 0f));   // slightly cool, teal-ish shadows
            smh.highlights.Override(new Vector4(1.05f, 1.0f, 0.92f, 0f)); // warm golden highlights
            var vig = Add<Vignette>(); vig.intensity.Override(0.24f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.18f, 0.1f, 0.05f));
            var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.12f); grain.response.Override(0.8f);
            var mb = Add<MotionBlur>(); mb.intensity.Override(0f); mb.active = false;
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        // ================================================================== cameras
        static void BuildCameras(Transform parent)
        {
            var camGo = Group("Main Camera", parent, new Vector3(0, 2.2f, -8f));
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f; cam.fieldOfView = 40f;
            if (!camGo.TryGetComponent(out UniversalAdditionalCameraData camData)) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; camData.antialiasingQuality = AntialiasingQuality.High;
            camGo.AddComponent<AudioListener>();
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.6f);

            // Fixed cinematic shots. Milestone 3 adds the zone triggers that switch them and the player tracking.
            Shot(parent, "CM_01_Arrival_FrameInFrame", new Vector3(0.25f, 1.75f, -9.3f), new Vector3(0.3f, 2.5f, 10f), 52f, 20);
            Shot(parent, "CM_02_Souk_HighThreeQuarter", new Vector3(1.3f, 3.35f, 6.9f), new Vector3(0.4f, 1.0f, 18f), 52f, 10);
            Shot(parent, "CM_03_Souk_UnderSabat", new Vector3(-0.2f, 2.0f, 18.6f), new Vector3(0.6f, 1.6f, 31f), 46f, 10);
            Shot(parent, "CM_04_Square_LowToDoor", new Vector3(-2.6f, 0.9f, 33.2f), new Vector3(0.2f, 3.6f, 47f), 48f, 10);
            Shot(parent, "CM_05_Inscription_CloseUp", new Vector3(0.3f, MonumentalPlaqueY - 1.3f, 41.2f), new Vector3(0, MonumentalPlaqueY - 0.2f, 47f), 34f, 10);
            Shot(parent, "CM_06_Fountain_Detail", new Vector3(-1.4f, 1.6f, 37.0f), new Vector3(-4.4f, 1.3f, 39.3f), 45f, 10);

            // Quality-control / showcase shots of the doors and facades (priority 0: inspection only)
            var qc = Group("_QC_Shots", parent).transform;
            Shot(qc, "QC_01_Wide_Square_And_Street", new Vector3(3.6f, 5.2f, 45.6f), new Vector3(-0.6f, 1.2f, 30f), 62f, 0);
            DoorShot(qc, "QC_02_Door_Monumental", "01_Monumental", new Vector3(0.7f, 1.85f, -5.2f), new Vector3(0, 2.45f, 0), 42f);
            DoorShot(qc, "QC_03_Door_Blue", "02_Blue", new Vector3(0.55f, 1.45f, -2.7f), new Vector3(0, 1.38f, 0), 40f);
            DoorShot(qc, "QC_04_Detail_Knockers", "01_Monumental", new Vector3(-0.15f, 1.5f, -1.35f), new Vector3(0.25f, 1.38f, 0), 30f);
            DoorShot(qc, "QC_05_Detail_AgedWood", "03_Aged", new Vector3(-0.45f, 1.35f, -1.7f), new Vector3(0.15f, 1.15f, 0), 38f);
            Shot(qc, "QC_06_Facades_Windows", new Vector3(3.0f, 1.7f, 33.0f), new Vector3(-4.5f, 3.8f, 41.5f), 55f, 0);
            DoorShot(qc, "QC_07_Door_Artisan", "04_Artisan", new Vector3(1.6f, 1.7f, -3.2f), new Vector3(0.5f, 1.9f, 0), 50f);
            DoorShot(qc, "QC_08_Door_Ochre", "02_Ochre", new Vector3(0.6f, 1.45f, -2.0f), new Vector3(0, 1.4f, 0), 48f);
            DoorShot(qc, "QC_09_Door_Green", "02_Green", new Vector3(-0.5f, 1.45f, -2.0f), new Vector3(0, 1.35f, 0), 48f);
            DoorShot(qc, "QC_10_Door_AgedArched", "03_AgedArched", new Vector3(0.5f, 1.45f, -2.0f), new Vector3(0, 1.4f, 0), 48f);
        }

        /// <summary>A shot framed in a door's own frame (door faces its local -Z).</summary>
        static void DoorShot(Transform parent, string name, string doorId, Vector3 localPos, Vector3 localLook, float fov)
        {
            if (!DoorInstances.TryGetValue(doorId, out var d)) { Debug.LogWarning($"[Medina] No door instance {doorId} for {name}"); return; }
            Shot(parent, name, d.TransformPoint(localPos), d.TransformPoint(localLook), fov, 0);
        }

        /// <summary>Darker, damp strip where the paving meets the walls (contact grime).</summary>
        static void GroundGrime(Transform g)
        {
            var mb = new MeshBuilder(1);
            for (float z = MedinaLayout.StreetStart; z < MedinaLayout.PlacetteStart - 0.01f; z += 0.5f)
                foreach (var side in new[] { -1f, 1f })
                {
                    float za = z, zb = Mathf.Min(z + 0.5f, MedinaLayout.PlacetteStart);
                    Vector3 W(float zz, float inset) => MedinaLayout.Centre(zz) + MedinaLayout.Right(zz) * side * (MedinaLayout.HalfWidth(zz) - inset) + Vector3.up * 0.012f;
                    mb.Poly(0, new[] { W(za, -0.05f), W(zb, -0.05f), W(zb, 0.6f), W(za, 0.6f) }, Vector3.up,
                        new[] { new Vector2(za * 0.5f, 0), new Vector2(zb * 0.5f, 0), new Vector2(zb * 0.5f, 1), new Vector2(za * 0.5f, 1) });
                }
            float phw = MedinaLayout.PlacetteHalfWidth, z0 = MedinaLayout.PlacetteStart, z1 = MedinaLayout.PlacetteEnd;
            foreach (var side in new[] { -1f, 1f })
                mb.Poly(0, new[] { new Vector3(side * (phw + 0.05f), 0.012f, z0), new Vector3(side * (phw + 0.05f), 0.012f, z1), new Vector3(side * (phw - 0.6f), 0.012f, z1), new Vector3(side * (phw - 0.6f), 0.012f, z0) }, Vector3.up,
                    new[] { new Vector2(z0 * 0.5f, 0), new Vector2(z1 * 0.5f, 0), new Vector2(z1 * 0.5f, 1), new Vector2(z0 * 0.5f, 1) });
            mb.Poly(0, new[] { new Vector3(-phw, 0.012f, z1 + 0.05f), new Vector3(phw, 0.012f, z1 + 0.05f), new Vector3(phw, 0.012f, z1 - 0.7f), new Vector3(-phw, 0.012f, z1 - 0.7f) }, Vector3.up,
                new[] { new Vector2(0, 0), new Vector2(phw, 0), new Vector2(phw, 1), new Vector2(0, 1) });
            var go = mb.ToObject("Ground_ContactGrime", g, "ground_grime", new[] { M("M_GroundGrime") });
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Sharper sun shadows (door reliefs, studs) and stronger ambient occlusion in creases.</summary>
        static void ConfigureRendering()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (asset != null)
            {
                var so = new SerializedObject(asset);
                so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
                so.FindProperty("m_ShadowDistance").floatValue = 45f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
            {
                if (obj == null || !obj.name.Contains("ScreenSpaceAmbientOcclusion")) continue;
                var so = new SerializedObject(obj);
                var st = so.FindProperty("m_Settings");
                if (st == null) continue;
                st.FindPropertyRelative("Intensity").floatValue = 0.9f;
                st.FindPropertyRelative("Radius").floatValue = 0.4f;
                st.FindPropertyRelative("DirectLightingStrength").floatValue = 0.35f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Shot(Transform parent, string name, Vector3 pos, Vector3 lookAt, float fov, int priority)
        {
            var go = Group(name, parent, pos, Quaternion.LookRotation(lookAt - pos));
            var vc = go.AddComponent<CinemachineCamera>();
            vc.Priority = priority;
            var lens = vc.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 200f; vc.Lens = lens;
        }

        // ================================================================== misc
        static void BakeProbes()
        {
            foreach (var rp in Object.FindObjectsByType<ReflectionProbe>())
            {
                string path = $"Assets/_Project/Scenes/Medina_01_MainStreet/{rp.name}.exr";
                MedinaAssetUtil.EnsureFolder("Assets/_Project/Scenes/Medina_01_MainStreet");
                Lightmapping.BakeReflectionProbe(rp, path);
                rp.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
            }
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}

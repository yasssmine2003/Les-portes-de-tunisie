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
            var spawn = Group("PlayerSpawn", gameplay, new Vector3(0, 0, -6f));
            Group("InscriptionPoint", gameplay, new Vector3(0, 1.5f, MedinaLayout.PlacetteEnd - 1.2f));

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
            Box("Placette_Paving", g, new Vector3(MedinaLayout.PlacetteHalfWidth * 2 + 1, 0.2f, pl), M("M_Cobble"), new Vector3(0, -0.1f, MedinaLayout.PlacetteStart + pl / 2 - 0.5f), null, true);
            // flagstone border framing the square
            Box("Placette_Border", g, new Vector3(4.2f, 0.02f, 4.2f), M("M_Kadhal"), new Vector3(0, 0.005f, 39.5f), new Vector3(0, 45, 0));
            Box("Placette_Inner", g, new Vector3(3.6f, 0.022f, 3.6f), M("M_Cobble"), new Vector3(0, 0.006f, 39.5f), new Vector3(0, 45, 0));
        }

        // ================================================================== facades
        enum Kind { House, Shop, Plain }
        class Spec
        {
            public int side; public float z0, z1, height = 7f; public string plaster = "M_Plaster_White";
            public Kind kind = Kind.House;
            public string door; public float doorX;               // house door colour (Yellow/Green/Blue)
            public float[] windowsLow = { }, windowsHigh = { };  // x positions
            public float mouchX = float.NaN; public string mouchMat = "M_Wood_Dark";
            public string shop;                                   // shop type
            public string climber; public float climberX;
            public string spill; public float potX = float.NaN; public string potLeaf = "M_Leaf_Jasmine";
            public bool wallLantern; public float wallLanternX;
            public bool plinth = true;
        }

        static void BuildStreetFacades()
        {
            var L = Group("Facades_Left", _env).transform;
            var R = Group("Facades_Right", _env).transform;
            var specs = new List<Spec>
            {
                // ---- arrival street (outside the vaulted passage)
                new() { side = -1, z0 = -10, z1 = -4, height = 7.5f, plaster = "M_Plaster_Sand", windowsHigh = new[] { -1f, 1.6f }, potX = 2.2f },
                new() { side = -1, z0 = -4, z1 = 0, height = 8f, plaster = "M_Plaster_White", door = "Blue", doorX = 0.4f, windowsHigh = new[] { 0.4f } },
                new() { side = 1, z0 = -10, z1 = -5, height = 6.8f, plaster = "M_Plaster_White", windowsLow = new[] { 0.8f }, climber = "M_Leaf_Bougainvillea", climberX = -1.2f },
                new() { side = 1, z0 = -5, z1 = 0, height = 8f, plaster = "M_Plaster_Ochre", mouchX = 0.3f, mouchMat = "M_Shutter_Green", windowsLow = new[] { -1.2f } },
                // ---- inside the entrance passage
                new() { side = -1, z0 = 0, z1 = 5, height = 8f, plaster = "M_Plaster_White", kind = Kind.Plain, wallLantern = true, wallLanternX = 0 },
                new() { side = 1, z0 = 0, z1 = 5, height = 8f, plaster = "M_Plaster_White", kind = Kind.Plain },
                // ---- between passage and souk
                new() { side = -1, z0 = 5, z1 = 8, height = 7.2f, plaster = "M_Plaster_Ochre", door = "Yellow", doorX = 0.1f, potX = -1.15f },
                new() { side = 1, z0 = 5, z1 = 8, height = 7f, plaster = "M_Plaster_White", windowsLow = new[] { 0f }, spill = "M_Leaf_Bougainvillea", windowsHigh = new[] { 0f } },
                // ---- covered souk, left
                new() { side = -1, z0 = 8, z1 = 11, kind = Kind.Shop, shop = "Perfume", plaster = "M_Plaster_White" },
                new() { side = -1, z0 = 11, z1 = 14, kind = Kind.Shop, shop = "Chechia", plaster = "M_Plaster_Sand" },
                new() { side = -1, z0 = 14, z1 = 17.2f, plaster = "M_Plaster_White", door = "Green", doorX = -0.6f, windowsHigh = new[] { 0.8f } },
                new() { side = -1, z0 = 17.2f, z1 = 19.5f, kind = Kind.Plain, plaster = "M_Plaster_White" },
                new() { side = -1, z0 = 19.5f, z1 = 22.5f, kind = Kind.Shop, shop = "Kilim", plaster = "M_Plaster_Ochre" },
                new() { side = -1, z0 = 22.5f, z1 = 25.5f, kind = Kind.Shop, shop = "Lanterns", plaster = "M_Plaster_White" },
                new() { side = -1, z0 = 25.5f, z1 = 28.5f, plaster = "M_Plaster_Terracotta", door = "Blue", doorX = 0.3f },
                new() { side = -1, z0 = 28.5f, z1 = 32f, plaster = "M_Plaster_Sand", windowsLow = new[] { 0.5f }, potX = -1.3f, potLeaf = "M_Leaf_Bougainvillea" },
                // ---- covered souk, right
                new() { side = 1, z0 = 8, z1 = 11.5f, kind = Kind.Shop, shop = "Copper", plaster = "M_Plaster_Sand" },
                new() { side = 1, z0 = 11.5f, z1 = 14.5f, kind = Kind.Shop, shop = "Pottery", plaster = "M_Plaster_White" },
                new() { side = 1, z0 = 14.5f, z1 = 17.2f, kind = Kind.Shop, shop = "Fouta", plaster = "M_Plaster_Ochre" },
                new() { side = 1, z0 = 17.2f, z1 = 19.5f, kind = Kind.Plain, plaster = "M_Plaster_White" },
                new() { side = 1, z0 = 19.5f, z1 = 23f, plaster = "M_Plaster_White", door = "Yellow", doorX = -0.5f, wallLantern = true, wallLanternX = 0.75f },
                new() { side = 1, z0 = 23f, z1 = 26f, kind = Kind.Shop, shop = "Basketry", plaster = "M_Plaster_Sand" },
                new() { side = 1, z0 = 26f, z1 = 29f, kind = Kind.Shop, shop = "Copper2", plaster = "M_Plaster_White" },
                new() { side = 1, z0 = 29f, z1 = 32f, plaster = "M_Plaster_Ochre", windowsLow = new[] { -0.4f }, climber = "M_Leaf_Jasmine", climberX = 0.9f },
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
            BuildModuleContent(s, t, s.z1 - s.z0);
        }

        static void BuildModuleContent(Spec s, Transform t, float len)
        {
            float L = len + 0.04f, H = s.height;
            var wall = M(s.plaster);
            if (s.kind == Kind.Shop) BuildShopShell(s, t, L, H, wall);
            else Box("Wall", t, new Vector3(L, H, 3f), wall, new Vector3(0, H / 2, 1.5f), null, true);

            if (s.plinth && s.kind != Kind.Shop)
                Box("Plinth", t, new Vector3(L, 0.55f, 0.06f), M("M_Kadhal"), new Vector3(0, 0.275f, -0.03f));
            // parapet / cornice
            Box("Cornice", t, new Vector3(L, 0.16f, 0.24f), wall, new Vector3(0, H - 0.08f, -0.1f));
            Box("Band", t, new Vector3(L, 0.06f, 0.1f), wall, new Vector3(0, H - 0.4f, -0.04f));

            if (s.door != null) PrefabFactory.Place(MedinaProps.HouseDoor(s.door), t, new Vector3(s.doorX, 0, 0));
            foreach (var x in s.windowsLow) PrefabFactory.Place(MedinaProps.GrilleWindow(), t, new Vector3(x, 1.45f, 0));
            foreach (var x in s.windowsHigh) PrefabFactory.Place(MedinaProps.GrilleWindow(), t, new Vector3(x, 4.6f, 0));
            if (!float.IsNaN(s.mouchX)) PrefabFactory.Place(MedinaProps.Moucharabieh(s.mouchMat), t, new Vector3(s.mouchX, 3.6f, 0));
            if (s.climber != null) PrefabFactory.Place(MedinaProps.Climber(s.climber, 1.8f, 3.6f, Mathf.RoundToInt(s.z0 * 10) + 7), t, new Vector3(s.climberX, 0, 0));
            if (s.spill != null) PrefabFactory.Place(MedinaProps.Spill(s.spill, Mathf.Min(L - 0.4f, 2.6f), Mathf.RoundToInt(s.z0) + 3), t, new Vector3(0, H - 0.1f, -0.1f));
            if (!float.IsNaN(s.potX)) PrefabFactory.Place(MedinaProps.PottedPlant(s.potLeaf, 0.9f), t, new Vector3(s.potX, 0, -0.35f), new Vector3(0, s.z0 * 37f, 0));
            if (s.wallLantern) PrefabFactory.Place(MedinaProps.WallLantern(), t, new Vector3(s.wallLanternX, 3.1f, 0));
        }

        // ------------------------------------------------------------------ shops
        static void BuildShopShell(Spec s, Transform t, float L, float H, Material wall)
        {
            float ow = Mathf.Min(L - 0.8f, 2.3f), pw = (L - ow) / 2, oh = 2.45f, depth = 2.45f;
            foreach (var sx in new[] { -1, 1 })
            {
                Box("Pier", t, new Vector3(pw, H, 3f), wall, new Vector3(sx * (ow / 2 + pw / 2), H / 2, 1.5f), null, true);
                Box("PierBase", t, new Vector3(pw, 0.55f, 0.06f), M("M_Kadhal"), new Vector3(sx * (ow / 2 + pw / 2), 0.275f, -0.03f));
            }
            Box("Upper", t, new Vector3(ow, H - oh, 3f), wall, new Vector3(0, oh + (H - oh) / 2, 1.5f), null, true);
            Box("Back", t, new Vector3(ow, oh, 0.3f), M("M_Plaster_Interior"), new Vector3(0, oh / 2, depth + 0.15f), null, true);
            Box("InnerSideL", t, new Vector3(0.02f, oh, depth), M("M_Plaster_Interior"), new Vector3(-ow / 2 + 0.01f, oh / 2, depth / 2));
            Box("InnerSideR", t, new Vector3(0.02f, oh, depth), M("M_Plaster_Interior"), new Vector3(ow / 2 - 0.01f, oh / 2, depth / 2));
            Box("Platform", t, new Vector3(ow, 0.42f, depth), M("M_Wood_Dark"), new Vector3(0, 0.21f, depth / 2), null, true);
            Box("PlatformFace", t, new Vector3(ow, 0.42f, 0.04f), M("M_Kadhal"), new Vector3(0, 0.21f, -0.0f));
            Box("Lintel", t, new Vector3(ow + 0.3f, 0.16f, 0.2f), M("M_Wood_Dark"), new Vector3(0, oh + 0.08f, -0.06f));
            for (int i = 0; i < 4; i++)
                Box("CeilBeam", t, new Vector3(ow, 0.1f, 0.1f), M("M_Wood_Dark"), new Vector3(0, oh - 0.05f, 0.3f + i * 0.6f));
            // propped-up shutter, the traditional souk awning
            string shutter = s.z0 % 2 < 1 ? "M_Shutter_Green" : "M_Shutter_Blue";
            var hinge = Group("Shutter", t, new Vector3(0, oh + 0.2f, -0.12f), Quaternion.Euler(68, 0, 0));
            Box("Panel", hinge.transform, new Vector3(ow + 0.1f, 0.85f, 0.04f), M(shutter), new Vector3(0, -0.425f, 0));
            foreach (var sx in new[] { -1f, 1f })
                Cylinder("Prop", t, 0.018f, 1.0f, M("M_Wood"), new Vector3(sx * (ow / 2 - 0.05f), oh - 0.05f, -0.45f), new Vector3(-55, 0, 0));
            // warm interior glow
            PointLight("ShopGlow", t, new Vector3(0, 2.0f, 1.3f), new Color(1f, 0.72f, 0.45f), 0.9f, 3.2f);
            ShopGoods(s.shop, t, ow, oh, depth);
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
            Box("Room", t, new Vector3(W, wallTop - spTop, len), wallMat, new Vector3(0, spTop + (wallTop - spTop) / 2, 0));
            var voussoir = MedinaMeshes.ArchFrame($"arch_{name}", ow, spring, 0f, 0.38f, 0.42f, 28, 9);
            Mesh("Arch_Front", t, voussoir, M("M_Voussoir"), new Vector3(0, 0, -len / 2 - 0.16f));
            Mesh("Arch_Back", t, voussoir, M("M_Voussoir"), new Vector3(0, 0, len / 2 + 0.16f), new Vector3(0, 180, 0));
            Box("Cornice", t, new Vector3(W + 0.1f, 0.16f, len + 0.5f), wallMat, new Vector3(0, wallTop - 0.08f, 0));
            PrefabFactory.Place(MedinaProps.Lantern(false, 0.5f), t, new Vector3(0, top - 0.02f, 0));

            if (monumentalFront)
            {
                // alfiz (rectangular stone frame around the arch), carved plaster, green tiled hood, wall lanterns
                float fz = -len / 2 - 0.15f;
                var k = M("M_Kadhal");
                Box("Alfiz_T", t, new Vector3(ow + 1.4f, 0.28f, 0.3f), k, new Vector3(0, top + 0.6f, fz));
                Box("Alfiz_L", t, new Vector3(0.28f, top + 0.74f, 0.3f), k, new Vector3(-ow / 2 - 0.56f, (top + 0.74f) / 2, fz));
                Box("Alfiz_R", t, new Vector3(0.28f, top + 0.74f, 0.3f), k, new Vector3(ow / 2 + 0.56f, (top + 0.74f) / 2, fz));
                Box("Frieze", t, new Vector3(ow + 1.2f, 0.6f, 0.06f), M("M_Stucco"), new Vector3(0, top + 1.2f, -len / 2 - 0.03f));
                var hood = Group("TileHood", t, new Vector3(0, top + 1.75f, -len / 2 - 0.3f), Quaternion.Euler(26, 0, 0));
                Box("Tiles", hood.transform, new Vector3(ow + 1.8f, 0.06f, 0.65f), M("M_Glaze_Green"), Vector3.zero);
                for (int i = 0; i < 14; i++)
                    Cylinder("Ridge", hood.transform, 0.03f, 0.65f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(ow + 1.6f) / 2, (ow + 1.6f) / 2, i / 13f), 0.035f, 0), new Vector3(90, 0, 0));
                PrefabFactory.Place(MedinaProps.GrilleWindow(), t, new Vector3(-1.1f, top + 2.6f, -len / 2));
                PrefabFactory.Place(MedinaProps.GrilleWindow(), t, new Vector3(1.1f, top + 2.6f, -len / 2));
                PrefabFactory.Place(MedinaProps.WallLantern(), t, new Vector3(-ow / 2 - 0.95f, 2.9f, -len / 2), new Vector3(0, 0, 0));
                PrefabFactory.Place(MedinaProps.WallLantern(), t, new Vector3(ow / 2 + 0.95f, 2.9f, -len / 2));
            }
            else
            {
                PrefabFactory.Place(MedinaProps.Moucharabieh("M_Shutter_Blue"), t, new Vector3(0.2f, top + 0.9f, -len / 2));
                PrefabFactory.Place(MedinaProps.GrilleWindow(), t, new Vector3(-0.6f, top + 1.0f, len / 2), new Vector3(0, 180, 0));
            }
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
            var reed = M("M_ReedMat"); var beam = M("M_Wood_Dark");
            var openings = new HashSet<int> { 12, 24 }; // gaps in the matting: pools of sunlight
            for (float z = MedinaLayout.SoukStart; z < MedinaLayout.SoukEnd; z += 1f)
            {
                if (z + 1 > MedinaLayout.SabatZ0 && z < MedinaLayout.SabatZ1) continue;
                float zc = z + 0.5f, hw = MedinaLayout.HalfWidth(zc);
                var piece = Group($"Canopy_{z:0}", c, MedinaLayout.Centre(zc) + Vector3.up * MedinaLayout.CanopyHeight, Quaternion.LookRotation(MedinaLayout.Tangent(zc)));
                Box("Beam", piece.transform, new Vector3(hw * 2 + 0.6f, 0.12f, 0.12f), beam, new Vector3(0, 0, -0.5f));
                if (Mathf.RoundToInt(z) % 3 == 0) Box("Purlin", piece.transform, new Vector3(0.08f, 0.08f, 1.02f), beam, new Vector3(Mathf.Sin(z) * 0.6f, 0.1f, 0));
                if (openings.Contains(Mathf.RoundToInt(z))) continue;
                var q = Mesh("Reeds", piece.transform, MedinaMeshes.Quad("quad_reed", 1, 1, true), reed, new Vector3(0, 0.08f, -0.5f), new Vector3(90, Mathf.RoundToInt(z) % 2 == 0 ? 0 : 180, 0), new Vector3(hw * 2 + 0.5f, 1.03f, 1));
                q.transform.localRotation = Quaternion.Euler(90, 0, 0);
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
                BuildModuleContent(new Spec { height = 7.2f, plaster = sx < 0 ? "M_Plaster_Sand" : "M_Plaster_White", potX = 0f, potLeaf = sx < 0 ? "M_Leaf_Jasmine" : "M_Leaf_Bougainvillea" }, t, width);
            }
            var L = Group("Placette_Left", P).transform; var R = Group("Placette_Right", P).transform;
            BuildModule(new Spec { side = -1, z0 = z0, z1 = 37, height = 7.6f, plaster = "M_Plaster_White", windowsLow = new[] { 0.6f }, spill = "M_Leaf_Bougainvillea", climber = "M_Leaf_Bougainvillea", climberX = -1.5f }, L);
            var fountain = new Spec { side = -1, z0 = 37, z1 = 41.5f, height = 7.0f, plaster = "M_Plaster_Ochre", windowsHigh = new[] { -1.2f, 1.2f } };
            BuildModule(fountain, L);
            BuildFountain(ModuleRoot(fountain, L, "Sabil_Fountain"));
            BuildModule(new Spec { side = -1, z0 = 41.5f, z1 = z1 + 0.3f, height = 8f, plaster = "M_Plaster_White", door = "Green", doorX = 0.2f, mouchX = 0.2f, mouchMat = "M_Shutter_Green", wallLantern = true, wallLanternX = -1.4f }, L);

            BuildModule(new Spec { side = 1, z0 = z0, z1 = 36.5f, height = 7.4f, plaster = "M_Plaster_Ochre", windowsLow = new[] { -0.8f }, climber = "M_Leaf_Jasmine", climberX = 1.0f }, R);
            BuildModule(new Spec { side = 1, z0 = 36.5f, z1 = 41.5f, height = 7f, plaster = "M_Plaster_White", door = "Blue", doorX = 1.2f, windowsHigh = new[] { -1.0f, 1.2f }, mouchX = -1.0f, mouchMat = "M_Wood_Dark" }, R);
            BuildModule(new Spec { side = 1, z0 = 41.5f, z1 = z1 + 0.3f, height = 8.4f, plaster = "M_Plaster_Sand", windowsLow = new[] { 0.3f }, spill = "M_Leaf_Jasmine" }, R);

            // square life: bench, baskets, stools, potted plants
            var life = Group("Square_Props", P).transform;
            Box("StoneBench", life, new Vector3(2.0f, 0.45f, 0.5f), M("M_Kadhal"), new Vector3(phw - 0.3f, 0.225f, 34.8f), new Vector3(0, 90, 0), true);
            PrefabFactory.Place(MedinaProps.Stool(), life, new Vector3(phw - 1.1f, 0, 39.0f), new Vector3(0, 12, 0));
            PrefabFactory.Place(MedinaProps.Basket(1.4f), life, new Vector3(phw - 0.5f, 0, 38.2f));
            PrefabFactory.Place(MedinaProps.Basket(1.1f), life, new Vector3(phw - 0.55f, 0.27f, 38.25f), new Vector3(0, 30, 0));
            PrefabFactory.Place(MedinaProps.Jar("M_Terracotta", "jar"), life, new Vector3(phw - 0.45f, 0, 39.6f), new Vector3(0, 33, 0), 1.6f);
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.1f), life, new Vector3(-phw + 0.5f, 0, 35.5f));
        }

        static void BuildFountain(Transform t)
        {
            // public wall fountain (sabil): tiled niche in a striped stone arch, marble basin, brass spout
            float w = 1.7f, spring = 1.9f;
            var g = Group("Fountain", t).transform;
            Box("TilePanel", g, new Vector3(w + 0.2f, 2.9f, 0.04f), M("M_Tile_Qallaline"), new Vector3(0, 1.45f, -0.02f));
            Mesh("Arch", g, MedinaMeshes.ArchFrame("fountain_arch", w, spring, 0.15f, 0.3f, 0.4f, 28, 9), M("M_Voussoir"), new Vector3(0, 0, -0.2f));
            float top = MedinaMeshes.ArchTop(w, spring, 0.15f);
            Box("Alfiz_T", g, new Vector3(w + 1.0f, 0.22f, 0.3f), M("M_Kadhal"), new Vector3(0, top + 0.45f, -0.16f));
            Box("Alfiz_L", g, new Vector3(0.22f, top + 0.56f, 0.3f), M("M_Kadhal"), new Vector3(-w / 2 - 0.39f, (top + 0.56f) / 2, -0.16f));
            Box("Alfiz_R", g, new Vector3(0.22f, top + 0.56f, 0.3f), M("M_Kadhal"), new Vector3(w / 2 + 0.39f, (top + 0.56f) / 2, -0.16f));
            Box("Plaque", g, new Vector3(1.2f, 0.4f, 0.05f), M("M_Marble"), new Vector3(0, top + 0.95f, -0.04f));
            var hood = Group("TileHood", g, new Vector3(0, top + 1.45f, -0.25f), Quaternion.Euler(26, 0, 0));
            Box("Tiles", hood.transform, new Vector3(w + 1.4f, 0.05f, 0.55f), M("M_Glaze_Green"), Vector3.zero);
            for (int i = 0; i < 9; i++)
                Cylinder("Ridge", hood.transform, 0.028f, 0.55f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(w + 1.2f) / 2, (w + 1.2f) / 2, i / 8f), 0.03f, 0), new Vector3(90, 0, 0));
            // basin
            var marble = M("M_Marble");
            Box("Basin_Front", g, new Vector3(w + 0.1f, 0.62f, 0.1f), marble, new Vector3(0, 0.31f, -0.8f), null, true);
            Box("Basin_L", g, new Vector3(0.1f, 0.62f, 0.75f), marble, new Vector3(-w / 2 - 0.0f, 0.31f, -0.45f), null, true);
            Box("Basin_R", g, new Vector3(0.1f, 0.62f, 0.75f), marble, new Vector3(w / 2 + 0.0f, 0.31f, -0.45f), null, true);
            Box("Basin_Lip", g, new Vector3(w + 0.22f, 0.06f, 0.16f), marble, new Vector3(0, 0.64f, -0.82f));
            Box("Basin_Floor", g, new Vector3(w, 0.3f, 0.75f), M("M_Kadhal"), new Vector3(0, 0.15f, -0.45f));
            Mesh("Water", g, MedinaMeshes.Quad("quad_water", w - 0.1f, 0.68f), M("M_Water"), new Vector3(0, 0.52f, -0.77f), new Vector3(90, 0, 0), null, false, false);
            Cylinder("Spout", g, 0.025f, 0.24f, M("M_Brass"), new Vector3(0, 1.2f, -0.14f), new Vector3(90, 0, 0));
            Mesh("Rosette", g, MedinaMeshes.Torus("torus_rosette", 0.06f, 0.015f), M("M_Brass"), new Vector3(0, 1.2f, -0.04f));
            Mesh("Stream", g, MedinaKit.CylinderMesh, M("M_Glass_Clear"), new Vector3(0, 0.86f, -0.26f), null, new Vector3(0.018f, 0.34f, 0.018f), false, false);
            Cylinder("Cup_Chain", g, 0.004f, 0.5f, M("M_Iron_Black"), new Vector3(0.55f, 1.0f, -0.1f));
            PrefabFactory.Place(MedinaProps.CopperPot("M_Brass", false), g, new Vector3(0.55f, 0.66f, -0.8f), null, 0.4f);
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.0f, "M_Glaze_Green"), g, new Vector3(-w / 2 - 0.75f, 0, -0.35f));
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Bougainvillea", 1.0f), g, new Vector3(w / 2 + 0.75f, 0, -0.35f));
        }

        // ================================================================== the first door (focal point)
        static void BuildMonumentalDoor()
        {
            float z = MedinaLayout.PlacetteEnd, W = MedinaLayout.PlacetteHalfWidth * 2 + 0.8f, H = 10.5f;
            var t = Group("MonumentalDoor_Facade", _env, new Vector3(0, 0, z), Quaternion.LookRotation(Vector3.forward)).transform;
            var wall = M("M_Plaster_White"); var k = M("M_Kadhal");
            Box("Wall", t, new Vector3(W, H, 3f), wall, new Vector3(0, H / 2, 1.5f), null, true);
            Box("Plinth", t, new Vector3(W, 0.6f, 0.06f), k, new Vector3(0, 0.3f, -0.03f));
            Box("Cornice", t, new Vector3(W, 0.2f, 0.3f), wall, new Vector3(0, H - 0.1f, -0.12f));

            float dw = MedinaLayout.MonumentalDoorWidth, ds = MedinaLayout.MonumentalDoorSpring, hs = 0.25f;
            float top = MedinaMeshes.ArchTop(dw, ds, hs);
            var door = Group("TheFirstDoor", t).transform;
            Mesh("DoorLeaf", door, MedinaMeshes.ExtrudedPanel("door_monumental_panel", MedinaMeshes.ArchOutline(dw, ds, hs), 0.14f), M("M_Door_Monumental"), new Vector3(0, 0, -0.1f));
            Mesh("StripedArch", door, MedinaMeshes.ArchFrame("door_monumental_arch", dw, ds, hs, 0.42f, 0.5f, 32, 11), M("M_Voussoir"), new Vector3(0, 0, -0.25f));
            // alfiz: rectangular stone frame enclosing the arch, spandrels in carved plaster
            float ax = dw / 2 + 0.7f, aTop = top + 0.6f;
            Box("Alfiz_T", door, new Vector3(ax * 2 + 0.3f, 0.3f, 0.34f), k, new Vector3(0, aTop, -0.2f));
            Box("Alfiz_L", door, new Vector3(0.3f, aTop + 0.15f, 0.34f), k, new Vector3(-ax, (aTop + 0.15f) / 2, -0.2f));
            Box("Alfiz_R", door, new Vector3(0.3f, aTop + 0.15f, 0.34f), k, new Vector3(ax, (aTop + 0.15f) / 2, -0.2f));
            Box("Spandrels", door, new Vector3(ax * 2 - 0.3f, aTop - ds, 0.04f), M("M_Stucco"), new Vector3(0, ds + (aTop - ds) / 2, -0.03f));
            // khoukha knockers: a heavy ring and a lighter one (folk tradition: different sounds for different visitors)
            MedinaProps.Knocker(door, new Vector3(0.32f, 1.62f, -0.18f), 0.09f);
            MedinaProps.Knocker(door, new Vector3(0.32f, 1.1f, -0.18f), 0.06f);
            // steps
            Box("Step_1", door, new Vector3(dw + 1.6f, 0.14f, 0.7f), M("M_Marble"), new Vector3(0, 0.07f, -0.55f), null, true);
            Box("Step_2", door, new Vector3(dw + 0.9f, 0.14f, 0.4f), M("M_Marble"), new Vector3(0, 0.21f, -0.4f), null, true);

            // flanking Qallaline tile panels framed in stone, stone benches below (dukkana)
            foreach (var sx in new[] { -1f, 1f })
            {
                float px = sx * (ax + 1.15f);
                Box("TilePanel", t, new Vector3(1.4f, 2.2f, 0.04f), M("M_Tile_Qallaline"), new Vector3(px, 1.75f, -0.02f));
                Box("TileFrame_T", t, new Vector3(1.6f, 0.1f, 0.1f), k, new Vector3(px, 2.9f, -0.05f));
                Box("TileFrame_B", t, new Vector3(1.6f, 0.1f, 0.1f), k, new Vector3(px, 0.6f, -0.05f));
                Box("TileFrame_L", t, new Vector3(0.1f, 2.4f, 0.1f), k, new Vector3(px - 0.75f, 1.75f, -0.05f));
                Box("TileFrame_R", t, new Vector3(0.1f, 2.4f, 0.1f), k, new Vector3(px + 0.75f, 1.75f, -0.05f));
                Box("Dukkana", t, new Vector3(1.5f, 0.45f, 0.5f), k, new Vector3(px, 0.225f, -0.25f), null, true);
                PrefabFactory.Place(MedinaProps.WallLantern(), t, new Vector3(sx * (ax + 0.05f), 3.95f, -0.2f));
                PrefabFactory.Place(MedinaProps.Jar("M_Glaze_Green", "jar"), t, new Vector3(sx * (W / 2 - 0.9f), 0, -0.45f), new Vector3(0, sx * 30, 0), 1.6f);
                PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.3f), t, new Vector3(sx * (W / 2 - 1.6f), 0, -0.4f));
                PrefabFactory.Place(MedinaProps.GrilleWindow(), t, new Vector3(sx * (ax + 1.15f), 5.0f, 0));
            }
            // marble plaque (the ancient inscription - text added in Milestone 3), carved frieze, tiled hood
            Box("Plaque", t, new Vector3(2.0f, 0.75f, 0.08f), M("M_Marble"), new Vector3(0, aTop + 0.85f, -0.08f));
            Box("PlaqueFrame", t, new Vector3(2.2f, 0.95f, 0.05f), k, new Vector3(0, aTop + 0.85f, -0.03f));
            Box("Frieze", t, new Vector3(W - 1.6f, 0.75f, 0.06f), M("M_Stucco"), new Vector3(0, aTop + 2.0f, -0.03f));
            var hood = Group("TileHood", t, new Vector3(0, aTop + 2.65f, -0.35f), Quaternion.Euler(26, 0, 0));
            Box("Tiles", hood.transform, new Vector3(W - 1.0f, 0.06f, 0.75f), M("M_Glaze_Green"), Vector3.zero);
            for (int i = 0; i < 22; i++)
                Cylinder("Ridge", hood.transform, 0.032f, 0.75f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(W - 1.2f) / 2, (W - 1.2f) / 2, i / 21f), 0.04f, 0), new Vector3(90, 0, 0));
            for (int i = 0; i < 6; i++)
                Cube("Bracket", t, new Vector3(0.08f, 0.22f, 0.4f), M("M_Wood_Dark"), new Vector3(Mathf.Lerp(-(W - 1.4f) / 2, (W - 1.4f) / 2, i / 5f), aTop + 2.5f, -0.2f));
            PrefabFactory.Place(MedinaProps.Spill("M_Leaf_Bougainvillea", 3.0f, 99), t, new Vector3(-2.8f, H - 0.1f, -0.1f));

            // a warm accent so the door reads as the destination even in shade
            var accent = Group("DoorAccentLight", t, new Vector3(0, 5.5f, -4.5f), Quaternion.Euler(35, 0, 0)).AddComponent<Light>();
            accent.type = LightType.Spot; accent.spotAngle = 55; accent.innerSpotAngle = 25; accent.range = 12; accent.intensity = 3.5f;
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

        static void Dust(string name, Vector3 centre, Vector3 size, int max)
        {
            var go = Group(name, _fx, centre);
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
        public static readonly Quaternion SunRotation = Quaternion.Euler(40f, 18f, 0f);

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
            Shot(parent, "CM_05_Inscription_CloseUp", new Vector3(0.3f, 4.6f, 40.6f), new Vector3(0, 6.1f, 47f), 34f, 10);
            Shot(parent, "CM_06_Fountain_Detail", new Vector3(-1.4f, 1.6f, 37.0f), new Vector3(-4.4f, 1.3f, 39.3f), 45f, 10);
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

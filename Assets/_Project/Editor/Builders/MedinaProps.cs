using UnityEngine;
using static PortesDeTunisie.EditorTools.MedinaKit;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Reusable prefabs: doors, windows, lanterns, craft objects of the souks, plants.
    /// Every prefab pivot sits at its base; architectural elements face -Z (towards the street).
    /// </summary>
    public static class MedinaProps
    {
        static Material M(string n) => MedinaMaterials.Get(n);
        const string Arch = "Architecture", Props = "Props", Plants = "Plants", Lights = "Lighting";

        // ================================================================== architecture

        /// <summary>Studded house door in a grey kadhal-stone horseshoe frame, with a brass ring knocker.</summary>
        public static GameObject HouseDoor(string colour) => PrefabFactory.Get(Arch, $"P_Door_House_{colour}", () =>
        {
            float w = MedinaLayout.HouseDoorWidth, s = MedinaLayout.HouseDoorSpring;
            var root = new GameObject();
            var outline = MedinaMeshes.ArchOutline(w, s, 0.2f);
            Mesh("Door", root.transform, MedinaMeshes.ExtrudedPanel("door_house_panel", outline, 0.08f), M($"M_Door_{colour}"), new Vector3(0, 0, -0.06f));
            Mesh("Frame", root.transform, MedinaMeshes.ArchFrame("door_house_frame", w, s, 0.2f, 0.22f, 0.32f), M("M_Kadhal"), new Vector3(0, 0, -0.14f));
            Box("Threshold", root.transform, new Vector3(w + 0.6f, 0.12f, 0.45f), M("M_Kadhal"), new Vector3(0, 0.06f, -0.22f));
            Knocker(root.transform, new Vector3(w * 0.22f, 1.3f, -0.115f), 0.065f);
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.4f, -0.15f); bc.size = new Vector3(w + 0.44f, 2.8f, 0.32f);
            return root;
        });

        public static void Knocker(Transform parent, Vector3 pos, float radius)
        {
            var k = Group("Knocker", parent, pos);
            Mesh("Ring", k.transform, MedinaMeshes.Torus($"torus_{radius:0.000}", radius, radius * 0.13f), M("M_Brass"), new Vector3(0, -radius, -0.015f), new Vector3(0, 0, 0));
            Cylinder("Plate", k.transform, radius * 0.55f, 0.012f, M("M_Brass"), Vector3.zero, new Vector3(90, 0, 0));
            Sphere("Boss", k.transform, radius * 0.22f, M("M_Brass"), new Vector3(0, -radius * 2f, -0.02f));
        }

        /// <summary>Window with a bulging blue iron grille, half-open shutters, stone surround and a small green-tiled hood.</summary>
        public static GameObject GrilleWindow() => PrefabFactory.Get(Arch, "P_Window_Grille", () =>
        {
            var root = new GameObject();
            float w = 0.8f, h = 1.0f;
            var t = root.transform;
            Box("Recess", t, new Vector3(w, h, 0.05f), M("M_Interior_Dark"), new Vector3(0, h / 2, 0.0f));
            Box("Shutter_L", t, new Vector3(w * 0.5f, h, 0.03f), M("M_Shutter_Blue"), new Vector3(-w * 0.32f, h / 2, -0.06f), new Vector3(0, -35, 0));
            Box("Shutter_R", t, new Vector3(w * 0.5f, h, 0.03f), M("M_Shutter_Blue"), new Vector3(w * 0.32f, h / 2, -0.06f), new Vector3(0, 35, 0));
            Box("Frame_T", t, new Vector3(w + 0.24f, 0.12f, 0.14f), M("M_Kadhal"), new Vector3(0, h + 0.06f, -0.07f));
            Box("Frame_L", t, new Vector3(0.12f, h, 0.14f), M("M_Kadhal"), new Vector3(-w / 2 - 0.06f, h / 2, -0.07f));
            Box("Frame_R", t, new Vector3(0.12f, h, 0.14f), M("M_Kadhal"), new Vector3(w / 2 + 0.06f, h / 2, -0.07f));
            Box("Sill", t, new Vector3(w + 0.34f, 0.08f, 0.26f), M("M_Kadhal"), new Vector3(0, -0.04f, -0.12f));
            var g = Group("Grille", t);
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Lerp(-w / 2 + 0.05f, w / 2 - 0.05f, i / 6f);
                Cylinder("Bar", g.transform, 0.011f, h + 0.06f, M("M_Iron_Blue"), new Vector3(x, h / 2, -0.2f));
            }
            for (int j = 0; j < 4; j++)
            {
                float y = Mathf.Lerp(0.08f, h - 0.08f, j / 3f);
                Cylinder("Rail", g.transform, 0.011f, w + 0.02f, M("M_Iron_Blue"), new Vector3(0, y, -0.2f), new Vector3(0, 0, 90));
                // returns to the wall so the grille "bulges" out
                Cylinder("Ret_L", g.transform, 0.01f, 0.2f, M("M_Iron_Blue"), new Vector3(-w / 2 - 0.005f, y, -0.1f), new Vector3(90, 0, 0));
                Cylinder("Ret_R", g.transform, 0.01f, 0.2f, M("M_Iron_Blue"), new Vector3(w / 2 + 0.005f, y, -0.1f), new Vector3(90, 0, 0));
            }
            // small scrolls at the top, a typical flourish
            for (int i = -1; i <= 1; i += 2)
                Mesh("Scroll", g.transform, MedinaMeshes.Torus("torus_scroll", 0.07f, 0.009f), M("M_Iron_Blue"), new Vector3(i * 0.16f, h - 0.13f, -0.2f));
            // green glazed tile hood
            var hood = Group("Hood", t, new Vector3(0, h + 0.2f, -0.16f), Quaternion.Euler(28, 0, 0));
            Box("Tiles", hood.transform, new Vector3(w + 0.5f, 0.05f, 0.38f), M("M_Glaze_Green"), Vector3.zero);
            for (int i = 0; i < 7; i++)
                Cylinder("Ridge", hood.transform, 0.025f, 0.38f, M("M_Glaze_Green"), new Vector3(Mathf.Lerp(-(w + 0.4f) / 2, (w + 0.4f) / 2, i / 6f), 0.03f, 0), new Vector3(90, 0, 0));
            Cube("Bracket_L", t, new Vector3(0.06f, 0.18f, 0.25f), M("M_Wood_Dark"), new Vector3(-w / 2 - 0.12f, h + 0.1f, -0.12f));
            Cube("Bracket_R", t, new Vector3(0.06f, 0.18f, 0.25f), M("M_Wood_Dark"), new Vector3(w / 2 + 0.12f, h + 0.1f, -0.12f));
            CombineByMaterial(root, "window_grille");
            return root;
        });

        /// <summary>Closed wooden lattice balcony (moucharabieh) on corbels.</summary>
        public static GameObject Moucharabieh(string frameMat) => PrefabFactory.Get(Arch, $"P_Moucharabieh_{frameMat.Replace("M_", "")}", () =>
        {
            var root = new GameObject(); var t = root.transform;
            float w = 1.5f, h = 1.7f, d = 0.55f;
            var lat = M("M_Moucharabieh"); var fr = M(frameMat);
            Box("Inner", t, new Vector3(w - 0.1f, h - 0.1f, 0.05f), M("M_Interior_Dark"), new Vector3(0, h / 2, -0.02f));
            Box("Base", t, new Vector3(w + 0.1f, 0.12f, d + 0.05f), fr, new Vector3(0, 0.06f, -d / 2));
            Box("Roof", t, new Vector3(w + 0.25f, 0.1f, d + 0.18f), fr, new Vector3(0, h + 0.05f, -d / 2 - 0.06f));
            Box("Cornice", t, new Vector3(w + 0.15f, 0.08f, d + 0.1f), fr, new Vector3(0, h - 0.04f, -d / 2 - 0.02f));
            foreach (var x in new[] { -w / 2, w / 2 })
                Box("Post", t, new Vector3(0.07f, h, 0.07f), fr, new Vector3(x, h / 2, -d + 0.035f));
            // lattice: front + two sides. Turned spindles are suggested with thin rods + small beads.
            var g = Group("Lattice", t);
            float step = 0.075f;
            for (float x = -w / 2 + step; x < w / 2 - 0.01f; x += step)
                Cube("V", g.transform, new Vector3(0.018f, h - 0.5f, 0.018f), lat, new Vector3(x, 0.12f + (h - 0.5f) / 2, -d + 0.03f));
            for (float y = 0.2f; y < h - 0.35f; y += step)
                Cube("H", g.transform, new Vector3(w, 0.014f, 0.014f), lat, new Vector3(0, y, -d + 0.03f));
            for (float x = -w / 2 + step; x < w / 2 - 0.01f; x += step * 2)
                for (float y = 0.2f + step * 0.5f; y < h - 0.4f; y += step * 2)
                    Cube("Bead", g.transform, new Vector3(0.03f, 0.03f, 0.03f), lat, new Vector3(x, y, -d + 0.03f), new Vector3(0, 0, 45));
            foreach (var sx in new[] { -1f, 1f })
            {
                for (float z = -d + step; z < -0.02f; z += step)
                    Cube("SV", g.transform, new Vector3(0.018f, h - 0.5f, 0.018f), lat, new Vector3(sx * w / 2, 0.12f + (h - 0.5f) / 2, z));
                for (float y = 0.2f; y < h - 0.35f; y += step)
                    Cube("SH", g.transform, new Vector3(0.014f, 0.014f, d), lat, new Vector3(sx * w / 2, y, -d / 2));
            }
            // upper band of small arched panels
            Box("UpperPanel", t, new Vector3(w, 0.26f, 0.03f), fr, new Vector3(0, h - 0.22f, -d + 0.03f));
            // carved corbels
            foreach (var x in new[] { -w / 2 + 0.15f, w / 2 - 0.15f })
            {
                Cube("Corbel1", t, new Vector3(0.1f, 0.12f, d), fr, new Vector3(x, -0.06f, -d / 2));
                Cube("Corbel2", t, new Vector3(0.1f, 0.12f, d * 0.7f), fr, new Vector3(x, -0.18f, -d * 0.35f));
                Cube("Corbel3", t, new Vector3(0.1f, 0.12f, d * 0.4f), fr, new Vector3(x, -0.30f, -d * 0.2f));
            }
            CombineByMaterial(root, $"mouch_{frameMat}");
            return root;
        });

        // ================================================================== lighting

        /// <summary>Hanging brass-and-glass lantern with a warm point light.</summary>
        public static GameObject Lantern(bool coloured = false, float chain = 0.6f) => PrefabFactory.Get(Lights, $"P_Lantern{(coloured ? "_Coloured" : "")}_{chain:0.0}".Replace(',', '.'), () =>
        {
            // pivot = hook point (top). Body hangs below.
            var root = new GameObject(); var t = root.transform;
            float top = -chain;
            Cylinder("Chain", t, 0.006f, chain, M("M_Iron_Black"), new Vector3(0, -chain / 2, 0));
            Mesh("Ring", t, MedinaMeshes.Torus("torus_lring", 0.025f, 0.005f), M("M_Brass"), new Vector3(0, top - 0.02f, 0));
            Mesh("Dome", t, MedinaMeshes.Lathe("lantern_dome", new[] { new Vector2(0.115f, 0), new Vector2(0.09f, 0.05f), new Vector2(0.05f, 0.11f), new Vector2(0.02f, 0.16f), new Vector2(0.012f, 0.2f), new Vector2(0, 0.21f) }), M("M_Brass"), new Vector3(0, top - 0.25f, 0));
            Mesh("Glass", t, MedinaMeshes.Lathe("lantern_glass", new[] { new Vector2(0.06f, 0), new Vector2(0.095f, 0.05f), new Vector2(0.1f, 0.15f), new Vector2(0.08f, 0.24f), new Vector2(0.07f, 0.26f) }, 20, true, true), M(coloured ? "M_LanternGlow_Color" : "M_LanternGlow"), new Vector3(0, top - 0.51f, 0));
            Mesh("Base", t, MedinaMeshes.Lathe("lantern_base", new[] { new Vector2(0.0f, 0), new Vector2(0.03f, 0), new Vector2(0.03f, 0.03f), new Vector2(0.07f, 0.07f), new Vector2(0.11f, 0.08f), new Vector2(0.1f, 0.1f) }), M("M_Brass"), new Vector3(0, top - 0.6f, 0));
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * 360f;
                var strap = Group("Strap", t, new Vector3(0, top - 0.38f, 0), Quaternion.Euler(0, a, 0));
                Cube("S", strap.transform, new Vector3(0.012f, 0.27f, 0.006f), M("M_Brass"), new Vector3(0, 0, 0.1f));
            }
            Sphere("Finial", t, 0.02f, M("M_Brass"), new Vector3(0, top - 0.62f, 0));
            CombineByMaterial(root, $"lantern_{coloured}_{chain:0.0}".Replace(',', '.'));
            var l = PointLight("Light", t, new Vector3(0, top - 0.4f, 0), coloured ? new Color(1f, 0.62f, 0.38f) : new Color(1f, 0.74f, 0.45f), 1.6f, 4.5f);
            l.renderMode = LightRenderMode.Auto;
            return root;
        });

        /// <summary>Wall-mounted lantern on a wrought iron bracket (pivot at wall).</summary>
        public static GameObject WallLantern() => PrefabFactory.Get(Lights, "P_Lantern_Wall", () =>
        {
            var root = new GameObject(); var t = root.transform;
            Cube("Plate", t, new Vector3(0.12f, 0.2f, 0.03f), M("M_Iron_Black"), new Vector3(0, 0, -0.015f));
            Cylinder("Arm", t, 0.012f, 0.5f, M("M_Iron_Black"), new Vector3(0, 0.05f, -0.25f), new Vector3(90, 0, 0));
            Mesh("Curl", t, MedinaMeshes.Torus("torus_curl", 0.08f, 0.01f), M("M_Iron_Black"), new Vector3(0, -0.06f, -0.12f), new Vector3(0, 90, 0));
            var lan = PrefabFactory.Place(Lantern(false, 0.15f), t, new Vector3(0, 0.05f, -0.48f));
            return root;
        });

        // ================================================================== souk objects

        static readonly Vector2[] JarProfile = { new(0, 0), new(0.09f, 0), new(0.12f, 0.03f), new(0.18f, 0.15f), new(0.2f, 0.28f), new(0.17f, 0.42f), new(0.1f, 0.52f), new(0.07f, 0.56f), new(0.09f, 0.6f), new(0.08f, 0.615f), new(0.06f, 0.6f), new(0, 0.58f) };
        static readonly Vector2[] VaseProfile = { new(0, 0), new(0.06f, 0), new(0.08f, 0.02f), new(0.12f, 0.1f), new(0.12f, 0.16f), new(0.07f, 0.24f), new(0.05f, 0.3f), new(0.07f, 0.34f), new(0.06f, 0.345f), new(0, 0.33f) };
        static readonly Vector2[] PlateProfile = { new(0, 0), new(0.07f, 0), new(0.08f, 0.012f), new(0.17f, 0.035f), new(0.18f, 0.045f), new(0.165f, 0.042f), new(0, 0.018f) };
        static readonly Vector2[] BowlProfile = { new(0, 0), new(0.05f, 0), new(0.06f, 0.01f), new(0.11f, 0.06f), new(0.12f, 0.08f), new(0.11f, 0.08f), new(0.06f, 0.03f), new(0, 0.025f) };

        public static GameObject Jar(string mat, string shape = "jar") => PrefabFactory.Get(Props, $"P_{shape}_{mat.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var prof = shape switch { "vase" => VaseProfile, "plate" => PlateProfile, "bowl" => BowlProfile, _ => JarProfile };
            Mesh("Body", root.transform, MedinaMeshes.Lathe($"lathe_{shape}", prof, 28), M(mat), Vector3.zero);
            if (shape == "jar")
                foreach (var s in new[] { -1f, 1f })
                    Mesh("Handle", root.transform, MedinaMeshes.Torus("torus_handle", 0.06f, 0.012f), M(mat), new Vector3(s * 0.15f, 0.47f, 0), new Vector3(0, 0, 0));
            if (shape == "plate")
            {
                // painted motif ring on the plate face
                Mesh("Motif", root.transform, MedinaMeshes.Torus("torus_platemotif", 0.11f, 0.008f), M(mat == "M_Glaze_Yellow" ? "M_Glaze_Blue" : "M_Glaze_Yellow"), new Vector3(0, 0.035f, 0), new Vector3(90, 0, 0));
            }
            return root;
        });

        /// <summary>The red felt chechia, flat-topped, with its black silk tassel.</summary>
        public static GameObject Chechia() => PrefabFactory.Get(Props, "P_Chechia", () =>
        {
            var root = new GameObject();
            Mesh("Felt", root.transform, MedinaMeshes.Lathe("lathe_chechia", new[] { new Vector2(0.098f, 0), new Vector2(0.097f, 0.01f), new Vector2(0.092f, 0.1f), new Vector2(0.088f, 0.115f), new Vector2(0.075f, 0.12f), new Vector2(0, 0.121f) }, 28, false, false), M("M_Felt_Red"), Vector3.zero);
            Sphere("Button", root.transform, 0.012f, M("M_Felt_Black"), new Vector3(0, 0.121f, 0));
            Cylinder("Tassel", root.transform, 0.012f, 0.11f, M("M_Felt_Black"), new Vector3(0.07f, 0.07f, 0), new Vector3(0, 0, -20));
            return root;
        });

        public static GameObject ChechiaForm() => PrefabFactory.Get(Props, "P_ChechiaForm", () =>
        {
            var root = new GameObject();
            Mesh("Form", root.transform, MedinaMeshes.Lathe("lathe_form", new[] { new Vector2(0, 0), new Vector2(0.06f, 0), new Vector2(0.06f, 0.15f), new Vector2(0.09f, 0.16f), new Vector2(0.087f, 0.27f), new Vector2(0, 0.275f) }), M("M_Wood"), Vector3.zero);
            var c = PrefabFactory.Place(Chechia(), root.transform, new Vector3(0, 0.16f, 0));
            return root;
        });

        public static GameObject PerfumeBottle(string glass, float scale) => PrefabFactory.Get(Props, $"P_Perfume_{glass.Replace("M_Glass_", "")}_{scale:0.0}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            Mesh("Glass", root.transform, MedinaMeshes.Lathe("lathe_bottle", new[] { new Vector2(0, 0), new Vector2(0.026f, 0), new Vector2(0.032f, 0.02f), new Vector2(0.032f, 0.055f), new Vector2(0.014f, 0.078f), new Vector2(0.008f, 0.105f), new Vector2(0.011f, 0.11f), new Vector2(0, 0.112f) }, 18), M(glass), Vector3.zero, null, Vector3.one * scale, false, false);
            Mesh("Stopper", root.transform, MedinaMeshes.Lathe("lathe_stopper", new[] { new Vector2(0, 0), new Vector2(0.009f, 0), new Vector2(0.016f, 0.02f), new Vector2(0.004f, 0.05f), new Vector2(0, 0.052f) }, 12), M("M_Brass"), new Vector3(0, 0.11f * scale, 0), null, Vector3.one * scale);
            return root;
        });

        public static GameObject CopperTray(float radius) => PrefabFactory.Get(Props, $"P_CopperTray_{radius:0.00}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            float k = radius / 0.27f;
            Mesh("Tray", root.transform, MedinaMeshes.Lathe("lathe_tray", new[] { new Vector2(0, 0), new Vector2(0.24f, 0), new Vector2(0.27f, 0.025f), new Vector2(0.262f, 0.03f), new Vector2(0.24f, 0.01f), new Vector2(0, 0.008f) }, 36), M("M_Copper"), Vector3.zero, null, new Vector3(k, k, k));
            Mesh("Engraving", root.transform, MedinaMeshes.Torus("torus_engr", 0.17f, 0.004f), M("M_Brass"), new Vector3(0, 0.01f * k, 0), new Vector3(90, 0, 0), Vector3.one * k);
            return root;
        });

        public static GameObject CopperPot(string mat, bool jug) => PrefabFactory.Get(Props, $"P_{(jug ? "Jug" : "Pot")}_{mat.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var prof = jug
                ? new[] { new Vector2(0, 0), new Vector2(0.06f, 0), new Vector2(0.09f, 0.08f), new Vector2(0.085f, 0.16f), new Vector2(0.035f, 0.24f), new Vector2(0.025f, 0.3f), new Vector2(0.04f, 0.33f), new Vector2(0, 0.325f) }
                : new[] { new Vector2(0, 0), new Vector2(0.1f, 0), new Vector2(0.15f, 0.07f), new Vector2(0.155f, 0.15f), new Vector2(0.11f, 0.22f), new Vector2(0.125f, 0.24f), new Vector2(0.11f, 0.245f), new Vector2(0, 0.235f) };
            Mesh("Body", root.transform, MedinaMeshes.Lathe(jug ? "lathe_jug" : "lathe_pot", prof, 28), M(mat), Vector3.zero);
            if (jug)
            {
                Cylinder("Spout", root.transform, 0.012f, 0.2f, M(mat), new Vector3(0.09f, 0.2f, 0), new Vector3(0, 0, -40));
                Mesh("Handle", root.transform, MedinaMeshes.Torus("torus_jughandle", 0.07f, 0.01f), M(mat), new Vector3(-0.08f, 0.2f, 0));
            }
            else
                foreach (var s in new[] { -1f, 1f })
                    Mesh("Handle", root.transform, MedinaMeshes.Torus("torus_pothandle", 0.035f, 0.008f), M(mat), new Vector3(s * 0.16f, 0.2f, 0));
            return root;
        });

        public static GameObject Basket(float scale) => PrefabFactory.Get(Props, $"P_Basket_{scale:0.0}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            Mesh("Basket", root.transform, MedinaMeshes.Lathe("lathe_basket", new[] { new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.21f, 0.17f), new Vector2(0.22f, 0.19f), new Vector2(0.2f, 0.19f), new Vector2(0.14f, 0.025f), new Vector2(0, 0.02f) }, 28), M("M_Basket"), Vector3.zero, null, Vector3.one * scale);
            Mesh("Rim", root.transform, MedinaMeshes.Torus("torus_basketrim", 0.215f, 0.012f), M("M_Wood"), new Vector3(0, 0.19f * scale, 0), new Vector3(90, 0, 0), Vector3.one * scale);
            return root;
        });

        /// <summary>Small bowl heaped with a coloured powder or incense (perfumer's display).</summary>
        public static GameObject HeapBowl(string heapMat) => PrefabFactory.Get(Props, $"P_HeapBowl_{heapMat.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            PrefabFactory.Place(Jar("M_Glaze_White", "bowl"), root.transform, Vector3.zero);
            Sphere("Heap", root.transform, 0.1f, M(heapMat), new Vector3(0, 0.06f, 0), new Vector3(1.1f, 0.55f, 1.1f));
            return root;
        });

        public static GameObject Stool() => PrefabFactory.Get(Props, "P_Stool", () =>
        {
            var root = new GameObject(); var t = root.transform;
            Cube("Seat", t, new Vector3(0.4f, 0.05f, 0.4f), M("M_Wood"), new Vector3(0, 0.38f, 0));
            foreach (var x in new[] { -0.17f, 0.17f }) foreach (var z in new[] { -0.17f, 0.17f })
                Cube("Leg", t, new Vector3(0.04f, 0.38f, 0.04f), M("M_Wood_Dark"), new Vector3(x, 0.19f, z));
            Cube("Weave", t, new Vector3(0.36f, 0.02f, 0.36f), M("M_Basket"), new Vector3(0, 0.41f, 0));
            CombineByMaterial(root, "stool");
            root.AddComponent<BoxCollider>().center = new Vector3(0, 0.2f, 0);
            root.GetComponent<BoxCollider>().size = new Vector3(0.4f, 0.42f, 0.4f);
            return root;
        });

        // ================================================================== plants

        static void LeafCards(Transform t, string mat, Vector3 centre, float size, int cards, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < cards; i++)
            {
                float yaw = i * 180f / cards + (float)rng.NextDouble() * 20f;
                Mesh("Leaves", t, MedinaMeshes.Quad("quad_leaf", 1, 1, true), M(mat), centre + new Vector3(0, -size * 0.5f, 0), new Vector3((float)rng.NextDouble() * 10 - 5, yaw, 0), Vector3.one * size);
            }
        }

        public static GameObject PottedPlant(string leafMat, float size, string potMat = "M_Terracotta") => PrefabFactory.Get(Plants, $"P_Pot_{leafMat.Replace("M_Leaf_", "")}_{size:0.0}_{potMat.Replace("M_", "")}".Replace(',', '.'), () =>
        {
            var root = new GameObject(); var t = root.transform;
            Mesh("Pot", t, MedinaMeshes.Lathe("lathe_flowerpot", new[] { new Vector2(0, 0), new Vector2(0.12f, 0), new Vector2(0.16f, 0.26f), new Vector2(0.19f, 0.28f), new Vector2(0.19f, 0.32f), new Vector2(0.165f, 0.32f), new Vector2(0.155f, 0.29f), new Vector2(0, 0.28f) }, 24), M(potMat), Vector3.zero);
            Cylinder("Soil", t, 0.15f, 0.01f, M("M_Soil"), new Vector3(0, 0.29f, 0));
            Cylinder("Stem", t, 0.015f, size * 0.5f, M("M_Stem"), new Vector3(0, 0.3f + size * 0.25f, 0));
            LeafCards(t, leafMat, new Vector3(0, 0.3f + size * 0.75f, 0), size, 3, 5);
            root.AddComponent<CapsuleCollider>().center = new Vector3(0, 0.2f, 0);
            var cc = root.GetComponent<CapsuleCollider>(); cc.radius = 0.2f; cc.height = 0.5f;
            return root;
        });

        /// <summary>Climbing plant spread against a wall (wall plane = local z 0, street = -Z).</summary>
        public static GameObject Climber(string leafMat, float width, float height, int seed) => PrefabFactory.Get(Plants, $"P_Climber_{leafMat.Replace("M_Leaf_", "")}_{width:0.0}x{height:0.0}_{seed}".Replace(',', '.'), () =>
        {
            var root = new GameObject(); var t = root.transform;
            var rng = new System.Random(seed);
            // trunk
            Cylinder("Trunk", t, 0.03f, height * 0.7f, M("M_Stem"), new Vector3(0, height * 0.35f, -0.05f));
            int n = Mathf.RoundToInt(width * height * 4f);
            for (int i = 0; i < n; i++)
            {
                float y = Mathf.Lerp(height * 0.25f, height, Mathf.Sqrt((float)rng.NextDouble()));
                float spread = Mathf.Lerp(0.25f, 1f, y / height) * width * 0.5f;
                float x = ((float)rng.NextDouble() * 2 - 1) * spread;
                float s = 0.45f + (float)rng.NextDouble() * 0.4f;
                Mesh("Leaves", t, MedinaMeshes.Quad("quad_leaf", 1, 1, true), M(leafMat), new Vector3(x, y - s * 0.5f, -0.06f - (float)rng.NextDouble() * 0.18f), new Vector3(-10 + (float)rng.NextDouble() * 30, (float)rng.NextDouble() * 50 - 25, (float)rng.NextDouble() * 360), Vector3.one * s);
            }
            CombineByMaterial(root, $"climber_{leafMat}_{seed}");
            return root;
        });

        /// <summary>Foliage spilling over a parapet (pivot at the parapet edge).</summary>
        public static GameObject Spill(string leafMat, float width, int seed) => PrefabFactory.Get(Plants, $"P_Spill_{leafMat.Replace("M_Leaf_", "")}_{width:0.0}_{seed}".Replace(',', '.'), () =>
        {
            var root = new GameObject(); var t = root.transform;
            var rng = new System.Random(seed);
            int n = Mathf.RoundToInt(width * 9);
            for (int i = 0; i < n; i++)
            {
                float x = ((float)rng.NextDouble() * 2 - 1) * width * 0.5f;
                float drop = (float)rng.NextDouble() * 1.4f * (1 - Mathf.Abs(x) / (width * 0.6f));
                float s = 0.5f + (float)rng.NextDouble() * 0.45f;
                Mesh("Leaves", t, MedinaMeshes.Quad("quad_leaf", 1, 1, true), M(leafMat), new Vector3(x, -drop - s * 0.3f, -0.1f - (float)rng.NextDouble() * 0.3f), new Vector3((float)rng.NextDouble() * 40 - 20, (float)rng.NextDouble() * 60 - 30, (float)rng.NextDouble() * 360), Vector3.one * s);
            }
            CombineByMaterial(root, $"spill_{leafMat}_{seed}");
            return root;
        });
    }
}

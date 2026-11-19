using System.Collections.Generic;
using UnityEngine;
using static PortesDeTunisie.EditorTools.MedinaKit;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>Procedural meshes specific to the Zitouna quarter (saved with the shared generated meshes, prefix "zit_").</summary>
    public static class ZitounaMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new();
        public static void ClearCache() => Cache.Clear();

        static Mesh Keep(string key, System.Func<Mesh> build)
        {
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = MedinaMeshes.SaveMesh(key, build());
            Cache[key] = m;
            return m;
        }

        /// <summary>Lathe with top-down planar UVs (0..1 across the widest diameter): painted plates, bowls and trays
        /// show their circular design on the face. Smooth normals, both caps optional.</summary>
        public static Mesh LathePlanar(string key, Vector2[] profile, int sides = 40) => Keep(key, () =>
        {
            float rmax = 0.0001f; foreach (var p in profile) rmax = Mathf.Max(rmax, p.x);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < profile.Length; i++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x);
                    v.Add(p); uv.Add(new Vector2(p.x / (2f * rmax) + 0.5f, p.z / (2f * rmax) + 0.5f));
                }
            int row = sides + 1;
            for (int i = 0; i < profile.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * row + s, b = a + 1, c = a + row, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        });

        /// <summary>Cloth hanging from its top edge with soft vertical folds and a slight belly. Double sided.</summary>
        public static Mesh Drape(string key, float w, float h, float folds, float depth) => Keep(key, () =>
        {
            int nx = 24, ny = 10;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int side = 0; side < 2; side++)
            {
                int s0 = v.Count;
                for (int j = 0; j <= ny; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float u = i / (float)nx, vv = j / (float)ny;
                        float z = Mathf.Sin(u * Mathf.PI * folds * 2f) * depth * (0.4f + 0.6f * (1 - vv)) + Mathf.Sin(u * Mathf.PI) * depth * 0.6f * (1 - vv);
                        v.Add(new Vector3((u - 0.5f) * w, -h + vv * h, z));
                        uv.Add(new Vector2(u, vv));
                    }
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        int a = s0 + j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                        if (side == 0) t.AddRange(new[] { a, c, b, b, c, d }); else t.AddRange(new[] { a, b, c, b, d, c });
                    }
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        });
    }

    /// <summary>
    /// Merchandise and shop furniture of the souk around the Zitouna (Prefabs/Merchandise, Prefabs/Shops, Prefabs/Decorations).
    /// Pivots sit at the base of each object; wall-hung items face -Z.
    /// </summary>
    public static class ZitounaProps
    {
        static Material M(string n) => ZitounaMaterials.Get(n);
        const string Cer = "Merchandise/Ceramics", Pot = "Merchandise/Pottery", Tex = "Merchandise/Textiles", Cop = "Merchandise/Copper", Wood = "Merchandise/Wood", Shops = "Shops", Deco = "Decorations";

        static string L(int i) => ((char)('A' + i)).ToString();

        // ------------------------------------------------------------------ profiles (radius, height), metres
        static readonly Vector2[] PlateP = { new(0, 0.0f), new(0.065f, 0f), new(0.07f, 0.01f), new(0.1f, 0.018f), new(0.17f, 0.034f), new(0.185f, 0.046f), new(0.18f, 0.05f), new(0.165f, 0.042f), new(0.09f, 0.026f), new(0, 0.022f) };
        static readonly Vector2[] BowlP = { new(0, 0), new(0.045f, 0), new(0.05f, 0.012f), new(0.1f, 0.05f), new(0.125f, 0.085f), new(0.128f, 0.092f), new(0.118f, 0.09f), new(0.09f, 0.055f), new(0.04f, 0.026f), new(0, 0.022f) };
        static readonly Vector2[] TrayP = { new(0, 0), new(0.3f, 0), new(0.33f, 0.022f), new(0.325f, 0.028f), new(0.3f, 0.01f), new(0, 0.008f) };
        static readonly Dictionary<string, Vector2[]> Vessels = new()
        {
            ["vase"] = new Vector2[] { new(0, 0), new(0.06f, 0), new(0.07f, 0.015f), new(0.12f, 0.09f), new(0.13f, 0.16f), new(0.1f, 0.25f), new(0.055f, 0.31f), new(0.05f, 0.37f), new(0.075f, 0.42f), new(0.07f, 0.425f), new(0.045f, 0.4f), new(0, 0.38f) },
            ["jar"] = new Vector2[] { new(0, 0), new(0.08f, 0), new(0.1f, 0.03f), new(0.165f, 0.13f), new(0.18f, 0.24f), new(0.15f, 0.36f), new(0.09f, 0.43f), new(0.075f, 0.47f), new(0.085f, 0.5f), new(0.075f, 0.505f), new(0.06f, 0.48f), new(0, 0.46f) },
            ["albarello"] = new Vector2[] { new(0, 0), new(0.075f, 0), new(0.085f, 0.03f), new(0.07f, 0.06f), new(0.075f, 0.24f), new(0.085f, 0.27f), new(0.06f, 0.3f), new(0.065f, 0.33f), new(0.05f, 0.33f), new(0, 0.31f) },
            ["bottle"] = new Vector2[] { new(0, 0), new(0.05f, 0), new(0.06f, 0.02f), new(0.095f, 0.1f), new(0.09f, 0.17f), new(0.04f, 0.24f), new(0.025f, 0.33f), new(0.035f, 0.36f), new(0.025f, 0.36f), new(0, 0.34f) },
        };

        // ================================================================== ceramics
        /// <summary>Hand-painted plate, design A..F (see ProceduralTextures.PlateDesign). Lies flat, face up.</summary>
        public static GameObject PaintedPlate(int design) => PrefabFactory.Get(Cer, $"P_Cer_Plate_{L(design)}", () =>
        {
            var root = new GameObject();
            Mesh("Plate", root.transform, ZitounaMeshes.LathePlanar("zit_plate", PlateP), M($"M_Cer_Plate_{L(design)}"), Vector3.zero);
            return root;
        });

        public static GameObject PaintedBowl(int design) => PrefabFactory.Get(Cer, $"P_Cer_Bowl_{L(design)}", () =>
        {
            var root = new GameObject();
            Mesh("Bowl", root.transform, ZitounaMeshes.LathePlanar("zit_bowl", BowlP), M($"M_Cer_Plate_{L(design)}"), Vector3.zero);
            return root;
        });

        /// <summary>Painted vessel (vase, jar, albarello, bottle) with band design A..C.</summary>
        public static GameObject PaintedVessel(string shape, int band) => PrefabFactory.Get(Cer, $"P_Cer_{shape}_{L(band)}", () =>
        {
            var root = new GameObject();
            var mat = M($"M_Cer_Band_{L(band)}");
            Mesh("Body", root.transform, MedinaMeshes.Lathe($"zit_{shape}", Vessels[shape], 32), mat, Vector3.zero);
            if (shape == "jar")
                foreach (var s in new[] { -1f, 1f })
                    Mesh("Handle", root.transform, MedinaMeshes.Torus("zit_torus_jarhandle", 0.055f, 0.012f), M(band == 1 ? "M_Glaze_Green" : "M_Glaze_Cobalt"), new Vector3(s * 0.15f, 0.39f, 0), new Vector3(0, 0, s * 20f));
            return root;
        });

        /// <summary>Single-colour glazed ware (green, honey, turquoise, white...).</summary>
        public static GameObject GlazedVessel(string shape, string mat) => PrefabFactory.Get(Cer, $"P_Glazed_{shape}_{mat.Replace("M_Glaze_", "")}", () =>
        {
            var root = new GameObject();
            if (shape == "plate") Mesh("Body", root.transform, ZitounaMeshes.LathePlanar("zit_plate", PlateP), M(mat), Vector3.zero);
            else if (shape == "bowl") Mesh("Body", root.transform, ZitounaMeshes.LathePlanar("zit_bowl", BowlP), M(mat), Vector3.zero);
            else Mesh("Body", root.transform, MedinaMeshes.Lathe($"zit_{shape}", Vessels[shape], 32), M(mat), Vector3.zero);
            if (shape == "jar")
                foreach (var s in new[] { -1f, 1f })
                    Mesh("Handle", root.transform, MedinaMeshes.Torus("zit_torus_jarhandle", 0.055f, 0.012f), M(mat), new Vector3(s * 0.15f, 0.39f, 0), new Vector3(0, 0, s * 20f));
            return root;
        });

        /// <summary>Stack of plates of one design.</summary>
        public static GameObject PlateStack(int design, int count) => PrefabFactory.Get(Cer, $"P_Cer_PlateStack_{L(design)}_{count}", () =>
        {
            var root = new GameObject();
            for (int i = 0; i < count; i++)
                PrefabFactory.Place(PaintedPlate(design), root.transform, new Vector3(0.003f * Mathf.Sin(i * 2.1f), i * 0.03f, 0.003f * Mathf.Cos(i * 1.7f)), new Vector3(0, i * 37f, 0));
            return root;
        });

        /// <summary>Framed tile panel hung on a wall (faces -Z, pivot bottom centre). A field of tiles inside a border row.</summary>
        public static GameObject TilePanel(string field, int cols, int rows, string frame = "M_Stone_Kadhal") => PrefabFactory.Get(Deco, $"P_TilePanel_{field.Replace("M_Tile_", "")}_{cols}x{rows}_{frame.Replace("M_", "")}", () =>
        {
            var root = new GameObject(); var t = root.transform;
            const float tile = 0.15f;
            float fw = cols * tile, fh = rows * tile, bw = fw + 2 * tile, bh = fh + 2 * tile;
            Box("Border", t, new Vector3(bw, bh, 0.02f), M("M_Tile_Border"), new Vector3(0, bh / 2, -0.012f));
            Box("Field", t, new Vector3(fw, fh, 0.02f), M(field), new Vector3(0, bh / 2, -0.016f));
            var fr = new MeshBuilder(1);
            fr.BevelBox(0, new Vector3(0, bh + 0.04f, -0.03f), new Vector3(bw + 0.16f, 0.08f, 0.07f), 0.01f, Quaternion.identity);
            fr.BevelBox(0, new Vector3(0, -0.04f, -0.03f), new Vector3(bw + 0.16f, 0.08f, 0.07f), 0.01f, Quaternion.identity);
            fr.BevelBox(0, new Vector3(-bw / 2 - 0.04f, bh / 2, -0.03f), new Vector3(0.08f, bh, 0.07f), 0.01f, Quaternion.identity);
            fr.BevelBox(0, new Vector3(bw / 2 + 0.04f, bh / 2, -0.03f), new Vector3(0.08f, bh, 0.07f), 0.01f, Quaternion.identity);
            fr.ToObject("Frame", t, $"zit_tileframe_{cols}x{rows}", new[] { M(frame) });
            return root;
        });

        /// <summary>Stack of loose tiles (tile maker's stock).</summary>
        public static GameObject TileStack(string mat, int count) => PrefabFactory.Get(Cer, $"P_TileStack_{mat.Replace("M_Tile_", "")}_{count}", () =>
        {
            var root = new GameObject();
            for (int i = 0; i < count; i++)
                Box("Tile", root.transform, new Vector3(0.15f, 0.014f, 0.15f), M(mat), new Vector3(0.004f * Mathf.Sin(i * 3.1f), 0.007f + i * 0.0145f, 0.004f * Mathf.Cos(i * 2.3f)), new Vector3(0, (i % 3) * 2.5f - 2.5f, 0));
            CombineByMaterial(root, $"zit_tilestack_{mat}_{count}");
            return root;
        });

        // ================================================================== pottery (unglazed earthenware)
        static readonly Vector2[] StorageJarP = { new(0, 0), new(0.11f, 0), new(0.14f, 0.05f), new(0.26f, 0.25f), new(0.3f, 0.45f), new(0.28f, 0.62f), new(0.2f, 0.78f), new(0.13f, 0.85f), new(0.12f, 0.9f), new(0.145f, 0.93f), new(0.13f, 0.945f), new(0.105f, 0.92f), new(0, 0.9f) };
        static readonly Vector2[] WaterJarP = { new(0, 0), new(0.07f, 0), new(0.09f, 0.03f), new(0.16f, 0.14f), new(0.17f, 0.26f), new(0.13f, 0.38f), new(0.065f, 0.45f), new(0.05f, 0.52f), new(0.065f, 0.56f), new(0.055f, 0.565f), new(0.04f, 0.54f), new(0, 0.52f) };
        static readonly Vector2[] PitcherP = { new(0, 0), new(0.055f, 0), new(0.065f, 0.02f), new(0.1f, 0.1f), new(0.095f, 0.18f), new(0.05f, 0.26f), new(0.042f, 0.31f), new(0.055f, 0.34f), new(0.045f, 0.345f), new(0, 0.33f) };
        static readonly Vector2[] BrazierP = { new(0, 0), new(0.09f, 0), new(0.1f, 0.1f), new(0.07f, 0.13f), new(0.14f, 0.2f), new(0.17f, 0.24f), new(0.15f, 0.245f), new(0.12f, 0.21f), new(0, 0.19f) };
        static readonly Vector2[] BasinP = { new(0, 0), new(0.14f, 0), new(0.16f, 0.02f), new(0.27f, 0.16f), new(0.29f, 0.18f), new(0.27f, 0.185f), new(0.25f, 0.165f), new(0.14f, 0.035f), new(0, 0.03f) };
        static readonly Vector2[] PotP = { new(0, 0), new(0.08f, 0), new(0.1f, 0.03f), new(0.14f, 0.12f), new(0.13f, 0.19f), new(0.11f, 0.22f), new(0.12f, 0.24f), new(0.1f, 0.245f), new(0, 0.23f) };

        /// <summary>Earthenware: "storage" (large jar), "water" (two-handled water jar), "pitcher", "brazier", "basin", "pot".</summary>
        public static GameObject Earthenware(string kind, string mat = "M_Terracotta") => PrefabFactory.Get(Pot, $"P_Earth_{kind}_{mat.Replace("M_", "")}", () =>
        {
            var root = new GameObject(); var t = root.transform;
            var m = M(mat);
            var prof = kind switch { "storage" => StorageJarP, "water" => WaterJarP, "pitcher" => PitcherP, "brazier" => BrazierP, "basin" => BasinP, _ => PotP };
            Mesh("Body", t, MedinaMeshes.Lathe($"zit_earth_{kind}", prof, 32), m, Vector3.zero);
            switch (kind)
            {
                case "storage":
                    for (int i = 0; i < 3; i++) // incised bands
                        Mesh("Band", t, MedinaMeshes.Torus("zit_torus_storageband", 1f, 0.008f, 40, 6), m, new Vector3(0, 0.36f + i * 0.08f, 0), new Vector3(90, 0, 0), new Vector3(0.302f - i * 0.006f, 0.302f - i * 0.006f, 0.302f));
                    foreach (var s in new[] { -1f, 1f })
                        Mesh("Lug", t, MedinaMeshes.Torus("zit_torus_lug", 0.05f, 0.016f), m, new Vector3(s * 0.235f, 0.72f, 0), new Vector3(0, 0, s * 35f));
                    break;
                case "water":
                    foreach (var s in new[] { -1f, 1f })
                        Mesh("Handle", t, MedinaMeshes.Torus("zit_torus_waterhandle", 0.06f, 0.012f), m, new Vector3(s * 0.11f, 0.43f, 0), new Vector3(0, 0, s * 15f));
                    break;
                case "pitcher":
                    Mesh("Handle", t, MedinaMeshes.Torus("zit_torus_pitcher", 0.06f, 0.011f), m, new Vector3(-0.085f, 0.24f, 0), new Vector3(0, 0, -10f));
                    Cylinder("Spout", t, 0.012f, 0.1f, m, new Vector3(0.06f, 0.3f, 0), new Vector3(0, 0, -50));
                    break;
                case "brazier":
                    for (int i = 0; i < 3; i++) // pierced air holes suggested by dark dots
                        Sphere("Hole", t, 0.016f, M("M_Recess_Dark"), new Vector3(Mathf.Cos(i * 2.09f) * 0.098f, 0.06f, Mathf.Sin(i * 2.09f) * 0.098f), new Vector3(1, 1, 0.3f));
                    break;
            }
            var b = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var p in prof) b.Encapsulate(new Vector3(p.x, p.y, p.x));
            if (kind == "storage" || kind == "water")
            {
                var cc = root.AddComponent<CapsuleCollider>();
                cc.radius = b.max.x * 0.9f; cc.height = Mathf.Max(cc.radius * 2, b.max.y); cc.center = new Vector3(0, b.max.y / 2, 0);
            }
            return root;
        });

        /// <summary>Nested stack of basins or pots, as potters pile them.</summary>
        public static GameObject EarthStack(string kind, string mat, int count) => PrefabFactory.Get(Pot, $"P_EarthStack_{kind}_{mat.Replace("M_", "")}_{count}", () =>
        {
            var root = new GameObject();
            float step = kind == "basin" ? 0.05f : 0.2f;
            for (int i = 0; i < count; i++) PrefabFactory.Place(Earthenware(kind, mat), root.transform, new Vector3(0, i * step, 0), new Vector3(0, i * 29f, 0), 1f - i * 0.02f);
            return root;
        });

        // ================================================================== textiles
        public static GameObject Cushion(string mat) => PrefabFactory.Get(Tex, $"P_Cushion_{mat.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(1);
            mb.BevelBox(0, new Vector3(0, 0.075f, 0), new Vector3(0.5f, 0.15f, 0.5f), 0.06f, Quaternion.identity);
            mb.ToObject("Cushion", root.transform, "zit_cushion", new[] { M(mat) });
            foreach (var x in new[] { -0.25f, 0.25f }) foreach (var z in new[] { -0.25f, 0.25f })
                Sphere("Tassel", root.transform, 0.018f, M("M_Felt_Red"), new Vector3(x, 0.075f, z));
            return root;
        });

        /// <summary>Carpet or cloth hanging from its top edge (pivot = top centre), facing -Z.</summary>
        public static GameObject Hanging(string mat, float w, float h) => PrefabFactory.Get(Tex, $"P_Hanging_{mat.Replace("M_", "")}_{w:0.0}x{h:0.0}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            Mesh("Cloth", root.transform, ZitounaMeshes.Drape($"zit_drape_{w:0.0}x{h:0.0}".Replace(',', '.'), w, h, Mathf.Max(1, Mathf.Round(w * 2.5f)), 0.02f), M(mat), Vector3.zero, null, null, false, true);
            Cylinder("Rod", root.transform, 0.012f, w + 0.12f, M("M_WoodAged"), new Vector3(0, 0.01f, 0), new Vector3(0, 0, 90));
            return root;
        });

        public static GameObject Rolled(string mat, float length) => PrefabFactory.Get(Tex, $"P_Rolled_{mat.Replace("M_", "")}_{length:0.0}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            Mesh("Roll", root.transform, CylinderMesh, M(mat), new Vector3(0, 0.1f, 0), new Vector3(0, 0, 90), new Vector3(0.2f, length / 2f, 0.2f));
            return root;
        });

        // ================================================================== copper and brass
        public static GameObject EngravedTray(float radius) => PrefabFactory.Get(Cop, $"P_BrassTray_{radius:0.00}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            float k = radius / 0.33f;
            Mesh("Tray", root.transform, ZitounaMeshes.LathePlanar("zit_tray", TrayP, 48), M("M_Brass_Engraved"), Vector3.zero, null, Vector3.one * k);
            return root;
        });

        /// <summary>Engraved brass tray on its folding wooden stand: the traditional low tea table.</summary>
        public static GameObject TrayTable() => PrefabFactory.Get(Cop, "P_BrassTrayTable", () =>
        {
            var root = new GameObject(); var t = root.transform;
            // two crossed X-frames of turned wood
            foreach (var yaw in new[] { 0f, 90f })
            {
                var leg = Group("Legs", t, Vector3.zero, Quaternion.Euler(0, yaw, 0)).transform;
                Cube("LegA", leg, new Vector3(0.03f, 0.56f, 0.03f), M("M_Wood_Dark"), new Vector3(0, 0.23f, 0), new Vector3(0, 0, 38f));
                Cube("LegB", leg, new Vector3(0.03f, 0.56f, 0.03f), M("M_Wood_Dark"), new Vector3(0, 0.23f, 0), new Vector3(0, 0, -38f));
            }
            Cube("Strap", t, new Vector3(0.5f, 0.04f, 0.04f), M("M_Leather"), new Vector3(0, 0.44f, 0));
            PrefabFactory.Place(EngravedTray(0.33f), t, new Vector3(0, 0.46f, 0));
            PrefabFactory.Place(MedinaProps.CopperPot("M_Brass", true), t, new Vector3(0.08f, 0.488f, 0.05f), new Vector3(0, 40, 0), 0.7f);
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.25f, 0); bc.size = new Vector3(0.62f, 0.5f, 0.62f);
            return root;
        });

        // ================================================================== wood
        public static GameObject PaintedChest(string paint) => PrefabFactory.Get(Wood, $"P_Chest_{paint.Replace("M_Wood_", "")}", () =>
        {
            var root = new GameObject(); var t = root.transform;
            var mb = new MeshBuilder(3);
            mb.BevelBox(0, new Vector3(0, 0.22f, 0), new Vector3(0.9f, 0.4f, 0.48f), 0.012f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(0, 0.46f, 0), new Vector3(0.94f, 0.08f, 0.52f), 0.015f, Quaternion.identity);
            foreach (var x in new[] { -0.38f, 0.38f }) foreach (var z in new[] { -0.2f, 0.2f })
                mb.BevelBox(1, new Vector3(x, 0.02f, z), new Vector3(0.08f, 0.04f, 0.08f), 0.01f, Quaternion.identity);
            // painted panels and brass corner plates
            foreach (var x in new[] { -0.24f, 0.24f })
                mb.BevelBox(2, new Vector3(x, 0.22f, -0.243f), new Vector3(0.3f, 0.24f, 0.006f), 0.002f, Quaternion.identity);
            mb.ToObject("Chest", t, $"zit_chest", new[] { M(paint), M("M_Wood_Dark"), M("M_Glaze_Yellow") });
            foreach (var x in new[] { -0.45f, 0.45f })
                Cube("Corner", t, new Vector3(0.03f, 0.42f, 0.03f), M("M_Brass_Aged"), new Vector3(x, 0.24f, -0.245f));
            Cube("Lock", t, new Vector3(0.07f, 0.08f, 0.01f), M("M_Brass_Aged"), new Vector3(0, 0.38f, -0.25f));
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.25f, 0); bc.size = new Vector3(0.94f, 0.5f, 0.52f);
            return root;
        });

        /// <summary>Low round table (meida) in olive wood.</summary>
        public static GameObject LowTable() => PrefabFactory.Get(Wood, "P_LowTable", () =>
        {
            var root = new GameObject(); var t = root.transform;
            Mesh("Top", t, MedinaMeshes.Lathe("zit_meida_top", new[] { new Vector2(0, 0), new Vector2(0.3f, 0), new Vector2(0.32f, 0.02f), new Vector2(0.31f, 0.04f), new Vector2(0, 0.04f) }, 32, true, true), M("M_Wood_Olive"), new Vector3(0, 0.26f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                Mesh("Leg", t, MedinaMeshes.Lathe("zit_meida_leg", new[] { new Vector2(0, 0), new Vector2(0.022f, 0), new Vector2(0.018f, 0.08f), new Vector2(0.026f, 0.13f), new Vector2(0.016f, 0.2f), new Vector2(0.022f, 0.26f), new Vector2(0, 0.26f) }, 10), M("M_Wood_Olive"), new Vector3(Mathf.Cos(a) * 0.22f, 0, Mathf.Sin(a) * 0.22f));
            }
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.15f, 0); bc.size = new Vector3(0.62f, 0.3f, 0.62f);
            return root;
        });

        public static GameObject WoodBowl() => PrefabFactory.Get(Wood, "P_WoodBowl", () =>
        {
            var root = new GameObject();
            Mesh("Bowl", root.transform, MedinaMeshes.Lathe("zit_woodbowl", new[] { new Vector2(0, 0), new Vector2(0.06f, 0), new Vector2(0.11f, 0.05f), new Vector2(0.12f, 0.07f), new Vector2(0.105f, 0.07f), new Vector2(0.05f, 0.025f), new Vector2(0, 0.02f) }, 28), M("M_Wood_Olive"), Vector3.zero);
            return root;
        });

        // ================================================================== shop furniture
        /// <summary>Wall shelf on two carved brackets (pivot = shelf top, back edge at z = 0, shelf towards -Z).</summary>
        public static GameObject Shelf(float w, float d) => PrefabFactory.Get(Shops, $"P_Shelf_{w:0.00}x{d:0.00}".Replace(',', '.'), () =>
        {
            var root = new GameObject(); var t = root.transform;
            var mb = new MeshBuilder(1);
            mb.BevelBox(0, new Vector3(0, -0.018f, -d / 2), new Vector3(w, 0.036f, d), 0.006f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(0, 0.012f, -d + 0.012f), new Vector3(w, 0.024f, 0.018f), 0.004f, Quaternion.identity); // lip
            foreach (var x in new[] { -w / 2 + 0.12f, w / 2 - 0.12f })
            {
                mb.BevelBox(0, new Vector3(x, -0.09f, -0.03f), new Vector3(0.04f, 0.14f, 0.05f), 0.006f, Quaternion.identity);
                mb.BevelBox(0, new Vector3(x, -0.07f, -d * 0.35f), new Vector3(0.035f, 0.035f, d * 0.6f), 0.006f, Quaternion.Euler(-28, 0, 0));
            }
            mb.ToObject("Shelf", t, $"zit_shelf_{w:0.00}x{d:0.00}".Replace(',', '.'), new[] { M("M_WoodAged") });
            return root;
        });

        /// <summary>Wooden display table (pivot = floor, top at h).</summary>
        public static GameObject DisplayTable(float w, float d, float h) => PrefabFactory.Get(Shops, $"P_DisplayTable_{w:0.0}x{d:0.0}x{h:0.00}".Replace(',', '.'), () =>
        {
            var root = new GameObject(); var t = root.transform;
            var mb = new MeshBuilder(1);
            mb.BevelBox(0, new Vector3(0, h - 0.025f, 0), new Vector3(w, 0.05f, d), 0.008f, Quaternion.identity);
            foreach (var x in new[] { -w / 2 + 0.06f, w / 2 - 0.06f }) foreach (var z in new[] { -d / 2 + 0.06f, d / 2 - 0.06f })
                mb.BevelBox(0, new Vector3(x, (h - 0.05f) / 2, z), new Vector3(0.06f, h - 0.05f, 0.06f), 0.008f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(0, 0.12f, 0), new Vector3(w - 0.12f, 0.03f, d - 0.12f), 0.006f, Quaternion.identity);
            mb.ToObject("Table", t, $"zit_table_{w:0.0}x{d:0.0}x{h:0.00}".Replace(',', '.'), new[] { M("M_Wood_Dark") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h / 2, 0); bc.size = new Vector3(w, h, d);
            return root;
        });

        /// <summary>Three-tier stepped stand used to show vessels outside the shop (pivot = floor, front = -Z).</summary>
        public static GameObject TieredStand(float w) => PrefabFactory.Get(Shops, $"P_TieredStand_{w:0.0}".Replace(',', '.'), () =>
        {
            var root = new GameObject(); var t = root.transform;
            var mb = new MeshBuilder(1);
            for (int i = 0; i < 3; i++)
                mb.BevelBox(0, new Vector3(0, 0.15f + i * 0.15f, i * 0.22f), new Vector3(w, 0.3f + i * 0.3f, 0.24f), 0.01f, Quaternion.identity);
            mb.ToObject("Stand", t, $"zit_stand_{w:0.0}".Replace(',', '.'), new[] { M("M_WoodAged") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.45f, 0.22f); bc.size = new Vector3(w, 0.9f, 0.7f);
            return root;
        });

        /// <summary>Wrought iron bracket holding a painted plate: the ceramic merchant's pictorial sign (no lettering).</summary>
        public static GameObject PlateSign(int design) => PrefabFactory.Get(Deco, $"P_PlateSign_{L(design)}", () =>
        {
            var root = new GameObject(); var t = root.transform;
            Cube("Plate", t, new Vector3(0.1f, 0.16f, 0.02f), M("M_Iron_Black"), new Vector3(0, 0, -0.01f));
            Cylinder("Arm", t, 0.01f, 0.6f, M("M_Iron_Black"), new Vector3(0, 0.02f, -0.3f), new Vector3(90, 0, 0));
            Mesh("Scroll", t, MedinaMeshes.Torus("torus_curl", 0.08f, 0.01f), M("M_Iron_Black"), new Vector3(0, -0.08f, -0.14f), new Vector3(0, 90, 0));
            Cylinder("Hook", t, 0.005f, 0.08f, M("M_Iron_Black"), new Vector3(0, -0.02f, -0.5f));
            // plate hangs edge-on to the wall, so it reads from both directions of the lane
            PrefabFactory.Place(PaintedPlate(design), t, new Vector3(0.025f, -0.27f, -0.5f), new Vector3(0, 0, 90), 1.1f);
            return root;
        });
    }
}

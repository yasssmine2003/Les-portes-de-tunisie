using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Plan of the Zitouna quarter, in its own local frame:
    ///   local +Z = walking direction, from the fountain square towards the mosque (world +X, i.e. "real" west:
    ///   the visitor approaches the mosque's eastern facade, as in rue Jamaa ez-Zitouna);
    ///   local +X = world -Z (the player's right). Real orientation of the mosque is kept: prayer hall to the
    ///   south (local -X, qibla wall at the far left), courtyard to the north, minaret at the north-west corner.
    ///
    ///   z  0..3     gateway from the fountain square (vaulted passage through the old R_32 facade)
    ///   z  3..24    vaulted souk lane (ceramics, pottery, textiles, brass, woodcraft) - half width 2.1
    ///   z 24..31.5  sunlit forecourt (pottery yard, carpet merchant) - half width 8.5
    ///   z 31.5..33.6 steps up to the 1637 loggia (eastern gallery), platform at y = 1.19
    ///   z 37.1..38.1 eastern wall of the mosque, z 38.1..69.1 courtyard with galleries, prayer hall at x -13.5..-26.5
    /// Dimensions are a game-scale adaptation of the real monument (about 5000 m2 in reality).
    /// </summary>
    public static class ZitounaLayout
    {
        public static readonly Vector3 Origin = new(MedinaLayout.PlacetteHalfWidth, 0f, 34.25f);
        public static readonly Quaternion Rotation = Quaternion.Euler(0f, 90f, 0f);
        public static Vector3 W(Vector3 local) => Origin + Rotation * local;
        public static Vector3 W(float x, float y, float z) => W(new Vector3(x, y, z));
        /// <summary>Local size to world (axis swap, for world-aligned boxes such as camera zones).</summary>
        public static Vector3 WSize(Vector3 s) => new(s.z, s.y, s.x);

        // gateway and lane
        public const float GateLen = 3f, GateHalf = 1.2f, GateSpring = 2.75f, GateHs = 0.12f, GateWallH = 7.4f;
        public const float LaneStart = 3f, LaneShopsEnd = 21f, LaneEnd = 24f, LaneHalf = 2.1f, LaneWallH = 3.9f;
        // forecourt, steps and loggia
        public const float ForeStart = 24f, StepsZ0 = 31.5f, StepsZ1 = 33.6f, ForeHalf = 8.5f;
        public const int StepCount = 7;
        public const float StepRise = 0.17f;
        public const float PlatformY = StepCount * StepRise; // 1.19
        public const float LoggiaZ0 = 33.6f, LoggiaZ1 = 37.1f, LoggiaColH = 2.75f, LoggiaTop = 4.6f;
        public const float EastWallZ0 = 37.1f, EastWallZ1 = 38.1f, MosqueWallH = 8.6f;
        // courtyard (sahn) and galleries
        public const float CourtZ0 = 41.6f, CourtZ1 = 65.6f, CourtHalfX = 9.5f, GalleryDepth = 3.5f, GalleryTop = 5.4f;
        public const float SouthArcadeX = -9.5f, PrayerWallX = -13.5f, QiblaX = -26.5f, NorthArcadeX = 9.5f, NorthWallX = 13f;
        public const float WestWallZ = 69.1f;
        public const float DomeZ = 53.6f, CentralAisle = 4.8f, SideAisle = 3.2f;
        public static readonly Vector2 MinaretXZ = new(13f, 67.6f);
        public const float MinaretSide = 6f;

        /// <summary>z of the arcade lines between the prayer hall aisles (aligned with the south gallery columns).</summary>
        public static List<float> AisleLines()
        {
            var z = new List<float> { DomeZ - CentralAisle / 2, DomeZ + CentralAisle / 2 };
            for (int i = 1; i <= 4; i++) { z.Insert(0, DomeZ - CentralAisle / 2 - i * SideAisle); z.Add(DomeZ + CentralAisle / 2 + i * SideAisle); }
            return z; // 38.4 .. 68.8
        }
    }

    /// <summary>Materials of the Zitouna quarter (Assets/_Project/Art/Materials/Zitouna). Same conventions as MedinaMaterials.</summary>
    public static class ZitounaMaterials
    {
        public const string Folder = "Assets/_Project/Art/Materials/Zitouna";
        static readonly Dictionary<string, Material> Cache = new();
        public static void ClearCache() => Cache.Clear();
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Color Hex(string h) => MedinaMaterials.Hex(h);

        static Texture2D T(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return MedinaAssetUtil.Load(ProceduralTextures.ZitounaFolder, name) ?? MedinaAssetUtil.Load(ProceduralTextures.Folder, name);
        }

        public static Material Opaque(string name, string albedo, Color tint, float smooth = 0.25f, float metal = 0f, float tiling = 1f, float normalScale = 1f, string normal = "auto")
        {
            MedinaAssetUtil.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Lit); AssetDatabase.CreateAsset(m, path); } else m.shader = Lit;
            m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 0);
            m.SetOverrideTag("RenderType", "Opaque");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.Zero); m.SetInt("_ZWrite", 1);
            m.renderQueue = -1;
            m.SetTexture("_BaseMap", T(albedo));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            m.SetTextureScale("_BaseMap", Vector2.one * tiling);
            var n = T(normal == "auto" ? (albedo != null ? albedo + "_N" : null) : normal);
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", normalScale); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetFloat("_EnvironmentReflections", 1); m.SetFloat("_SpecularHighlights", 1);
            EditorUtility.SetDirty(m);
            Cache[name] = m;
            return m;
        }

        public static void CreateAll()
        {
            ClearCache();
            // painted ceramics: glossy tin glaze (high smoothness, faint normal from paint relief and crackle)
            for (int i = 0; i < 6; i++) Opaque($"M_Cer_Plate_{(char)('A' + i)}", $"T_Cer_Plate_{(char)('A' + i)}", Color.white, 0.88f, 0, 1f, 0.35f);
            for (int i = 0; i < 3; i++) Opaque($"M_Cer_Band_{(char)('A' + i)}", $"T_Cer_Band_{(char)('A' + i)}", Color.white, 0.86f, 0, 1f, 0.35f);
            Opaque("M_Glaze_Turquoise", "T_Grain", Hex("#2b8c88"), 0.86f, 0, 1f, 0.3f);
            Opaque("M_Glaze_Honey", "T_Grain", Hex("#c58a33"), 0.86f, 0, 1f, 0.3f);
            Opaque("M_Glaze_Cobalt", "T_Grain", Hex("#1d3c84"), 0.88f, 0, 1f, 0.3f);
            Opaque("M_Glaze_Manganese", "T_Grain", Hex("#4a2a22"), 0.82f, 0, 1f, 0.3f);
            // tiles: textures hold 2x2 tiles of 15 cm, meshes use metre UVs
            Opaque("M_Tile_Star", "T_Tile_Star", Color.white, 0.84f, 0, 1f / 0.3f, 0.6f);
            Opaque("M_Tile_Floral", "T_Tile_Floral", Color.white, 0.84f, 0, 1f / 0.3f, 0.6f);
            Opaque("M_Tile_Border", "T_Tile_Border", Color.white, 0.84f, 0, 1f / 0.3f, 0.6f);
            // unglazed earthenware: matte, porous
            Opaque("M_Terracotta_Pale", "T_Grain", Hex("#d2a47a"), 0.12f, 0, 1f, 0.8f);
            Opaque("M_Terracotta_Dark", "T_Grain", Hex("#94512f"), 0.15f, 0, 1f, 0.8f);
            // stone and marble of the mosque
            Opaque("M_MarbleSlabs", "T_MarbleSlabs", Color.white, 0.5f, 0, 0.25f, 0.6f);
            Opaque("M_Marble_Grey", "T_Marble", Hex("#b9b6ae"), 0.72f, 0, 1f, 0.3f);
            Opaque("M_Marble_Rose", "T_Marble", Hex("#d9b8a6"), 0.72f, 0, 1f, 0.3f);
            Opaque("M_Marble_Green", "T_Marble", Hex("#9fae9a"), 0.72f, 0, 1f, 0.3f);
            Opaque("M_Plaster_Mosque", "T_Plaster", Hex("#efe7d6"), 0.12f, 0, 0.5f, 0.8f);
            Opaque("M_Plaster_Minaret", "T_Plaster", Hex("#e4d6bb"), 0.12f, 0, 0.5f, 0.9f);
            Opaque("M_Hasira", "T_HasiraMat", Color.white, 0.12f, 0, 0.5f, 0.8f);
            Opaque("M_Ceiling_Wood", "T_WoodAged", Hex("#b59a7c"), 0.2f, 0, 1f, 1f);
            // metal and wood crafts
            var eb = Opaque("M_Brass_Engraved", "T_EngravedBrass", Color.white, 0.75f, 1f, 1f, 0.6f);
            Opaque("M_Wood_PaintedRed", "T_WoodPainted", Hex("#8c3326"), 0.25f, 0, 1f, 1f);
            Opaque("M_Wood_PaintedGreen", "T_WoodPainted", Hex("#3f5e3c"), 0.25f, 0, 1f, 1f);
            Opaque("M_Wood_Olive", "T_Wood", Hex("#c9a77a"), 0.35f, 0, 1f, 0.8f);
            Opaque("M_Mergoum_Red", "T_Mergoum_Red", Color.white, 0.05f, 0, 1f, 0.7f);
            Opaque("M_Mergoum_Indigo", "T_Mergoum_Indigo", Color.white, 0.05f, 0, 1f, 0.7f);
            Opaque("M_Pigment_Cobalt", "T_Grain", Hex("#22408a"), 0.05f, 0, 2f, 0.5f);
            Opaque("M_Pigment_Green", "T_Grain", Hex("#3f7a3a"), 0.05f, 0, 2f, 0.5f);
            Opaque("M_Pigment_Yellow", "T_Grain", Hex("#d3a032"), 0.05f, 0, 2f, 0.5f);
            Opaque("M_Pigment_Manganese", "T_Grain", Hex("#3f2620"), 0.05f, 0, 2f, 0.5f);
            Opaque("M_Hall_Shadow", "T_Plaster", Hex("#6b5a48"), 0.05f, 0, 0.5f, 0.5f);
            AssetDatabase.SaveAssets();
        }

        public static Material Get(string name)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");
            if (m == null) return MedinaMaterials.Get(name); // shared Medina palette
            Cache[name] = m;
            return m;
        }
    }
}

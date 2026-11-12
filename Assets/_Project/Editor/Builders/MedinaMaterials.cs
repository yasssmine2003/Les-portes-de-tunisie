using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Creates / updates the URP materials of the Medina. Palette: warm ochre, sand, terracotta,
    /// aged wood, deep teal and Tunis blue, muted green, warm brass.
    /// </summary>
    public static class MedinaMaterials
    {
        public const string Folder = "Assets/_Project/Art/Materials/Medina";
        static readonly Dictionary<string, Material> Cache = new();
        public static void ClearCache() => Cache.Clear();

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Shader ParticlesUnlit => Shader.Find("Universal Render Pipeline/Particles/Unlit");

        static Texture2D T(string name) => string.IsNullOrEmpty(name) ? null : MedinaAssetUtil.Load(ProceduralTextures.Folder, name);
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static Material GetOrCreate(string name, Shader shader)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            MedinaAssetUtil.EnsureFolder(Folder);
            string path = $"{Folder}/{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shader;
            Cache[name] = m;
            return m;
        }

        /// <summary>Opaque PBR material. tiling = texture repeats per UV unit (meshes use metre UVs).</summary>
        public static Material Opaque(string name, string albedo, Color tint, float smooth = 0.25f, float metal = 0f, float tiling = 1f, float normalScale = 1f, string normal = "auto")
        {
            var m = GetOrCreate(name, Lit);
            m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 0);
            m.SetOverrideTag("RenderType", "Opaque");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.Zero); m.SetInt("_ZWrite", 1);
            m.renderQueue = -1;
            ApplyCommon(m, albedo, tint, smooth, metal, tiling, normalScale, normal);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Alpha-tested material (foliage, reed matting) — casts patterned shadows.</summary>
        public static Material Cutout(string name, string albedo, Color tint, float cutoff = 0.5f, bool doubleSided = true, float smooth = 0.1f)
        {
            var m = GetOrCreate(name, Lit);
            m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.SetFloat("_Cull", doubleSided ? 0 : 2);
            m.renderQueue = (int)RenderQueue.AlphaTest;
            ApplyCommon(m, albedo, tint, smooth, 0, 1, 1, null);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Alpha-blended material (glass flasks, water).</summary>
        public static Material Transparent(string name, Color tint, float smooth = 0.9f, string albedo = null)
        {
            var m = GetOrCreate(name, Lit);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_AlphaClip", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            ApplyCommon(m, albedo, tint, smooth, 0, 1, 1, null);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Glowing material (lantern glass, embers).</summary>
        public static Material Emissive(string name, Color baseColor, Color emission, float intensity)
        {
            var m = Opaque(name, null, baseColor, 0.6f, 0f, 1, 1, null);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Additive unlit (fake volumetric sun shafts, dust).</summary>
        public static Material Additive(string name, string tex, Color tint)
        {
            var m = GetOrCreate(name, ParticlesUnlit);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2); // additive
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0); m.SetFloat("_Cull", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            var t = T(tex);
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void ApplyCommon(Material m, string albedo, Color tint, float smooth, float metal, float tiling, float normalScale, string normal)
        {
            var a = T(albedo);
            m.SetTexture("_BaseMap", a);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetTextureScale("_BaseMap", Vector2.one * tiling);
            string nName = normal == "auto" ? (albedo != null ? albedo + "_N" : null) : normal;
            var n = T(nName);
            if (n != null)
            {
                m.SetTexture("_BumpMap", n);
                m.SetFloat("_BumpScale", normalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetFloat("_EnvironmentReflections", 1);
            m.SetFloat("_SpecularHighlights", 1);
        }

        // ------------------------------------------------------------------ the palette
        public static class Palette
        {
            public static readonly Color LimeWhite = Hex("#f1ebdf");
            public static readonly Color Sand = Hex("#e6d2ac");
            public static readonly Color Ochre = Hex("#dcb47a");
            public static readonly Color Terracotta = Hex("#cf9472");
            public static readonly Color DoorYellow = Hex("#d6a443");   // ochre-yellow door
            public static readonly Color DoorTeal = Hex("#2b7079");     // deep teal
            public static readonly Color DoorGreen = Hex("#4d6b47");    // muted green
            public static readonly Color TunisBlue = Hex("#2f5f8a");    // iron grilles / shutters
            public static readonly Color Brass = Hex("#c9a253");
            public static readonly Color Copper = Hex("#b8694a");
        }

        /// <summary>Builds every shared material once (call after textures exist).</summary>
        public static void CreateAll()
        {
            // walls: plaster texture is 2 m per tile -> tiling 0.5 with metre UVs
            Opaque("M_Plaster_White", "T_Plaster", Palette.LimeWhite, 0.12f, 0, 0.5f, 0.8f);
            Opaque("M_Plaster_Sand", "T_Plaster", Palette.Sand, 0.12f, 0, 0.5f, 0.8f);
            Opaque("M_Plaster_Ochre", "T_Plaster", Palette.Ochre, 0.12f, 0, 0.5f, 0.8f);
            Opaque("M_Plaster_Terracotta", "T_Plaster", Palette.Terracotta, 0.12f, 0, 0.5f, 0.8f);
            Opaque("M_Plaster_Interior", "T_Plaster", Hex("#c8a882"), 0.08f, 0, 0.5f, 0.6f);
            Opaque("M_Cobble", "T_Cobble", Color.white, 0.22f, 0, 1f / 3f, 1.2f);
            Opaque("M_Kadhal", "T_Kadhal", Color.white, 0.2f, 0, 0.5f, 1f);
            Opaque("M_Voussoir", "T_Voussoir", Color.white, 0.25f, 0, 1f, 0.6f);
            Opaque("M_Marble", "T_Marble", Color.white, 0.7f, 0, 1f, 0.3f);
            Opaque("M_Wood", "T_Wood", Color.white, 0.18f, 0, 1f, 1f);
            Opaque("M_Wood_Dark", "T_Wood", Hex("#8a7462"), 0.2f, 0, 1f, 1f);
            Opaque("M_Shutter_Blue", "T_WoodPainted", Palette.TunisBlue, 0.22f, 0, 1f, 1f);
            Opaque("M_Shutter_Green", "T_WoodPainted", Palette.DoorGreen, 0.22f, 0, 1f, 1f);
            Opaque("M_Moucharabieh", "T_Wood", Hex("#c9b8a2"), 0.2f, 0, 2f, 1f);
            Opaque("M_Tile_Qallaline", "T_QallalineTile", Color.white, 0.82f, 0, 1f / 0.3f, 0.6f); // texture = 2x2 tiles of 15 cm
            Opaque("M_Stucco", "T_CarvedStucco", Hex("#efe6d2"), 0.1f, 0, 1f, 1.2f);
            Opaque("M_Iron_Blue", null, Palette.TunisBlue, 0.35f, 0.4f);
            Opaque("M_Iron_Black", null, Hex("#1c1b1a"), 0.35f, 0.6f);
            Opaque("M_Brass", "T_Hammered", Palette.Brass, 0.72f, 1f, 1f, 0.4f);
            Opaque("M_Copper", "T_Hammered", Palette.Copper, 0.68f, 1f, 1f, 0.6f);
            Opaque("M_Terracotta", "T_Grain", Hex("#b8683f"), 0.2f, 0, 1f, 0.7f);
            Opaque("M_Glaze_Green", "T_Grain", Hex("#3f7a4f"), 0.85f, 0, 1f, 0.3f);
            Opaque("M_Glaze_Yellow", "T_Grain", Hex("#d9a531"), 0.85f, 0, 1f, 0.3f);
            Opaque("M_Glaze_Blue", "T_Grain", Hex("#2c5a96"), 0.85f, 0, 1f, 0.3f);
            Opaque("M_Glaze_White", "T_Grain", Hex("#ece5d4"), 0.85f, 0, 1f, 0.3f);
            Opaque("M_Felt_Red", "T_Grain", Hex("#a3221f"), 0.1f, 0, 2f, 0.5f);   // chechia felt
            Opaque("M_Felt_Black", "T_Grain", Hex("#1d1715"), 0.1f, 0, 2f, 0.5f);
            Opaque("M_Basket", "T_ReedMat", Hex("#d6b37a"), 0.15f, 0, 1f, 1f, null);
            Opaque("M_Leather", "T_Grain", Hex("#7a4a2c"), 0.35f, 0, 1f, 0.6f);
            Opaque("M_Kilim_Red", "T_Kilim_Red", Color.white, 0.05f, 0, 1f, 0.7f);
            Opaque("M_Kilim_Indigo", "T_Kilim_Indigo", Color.white, 0.05f, 0, 1f, 0.7f);
            Opaque("M_Kilim_Ochre", "T_Kilim_Ochre", Color.white, 0.05f, 0, 1f, 0.7f);
            Opaque("M_Fouta", "T_Fouta", Color.white, 0.05f, 0, 1f, 0.5f);
            Opaque("M_Awning", "T_Awning", Color.white, 0.05f, 0, 1f, 0.5f);
            Opaque("M_Interior_Dark", "T_Plaster", Hex("#5a4636"), 0.05f, 0, 0.5f, 0.5f);
            Opaque("M_Soil", "T_Grain", Hex("#5b4330"), 0.05f, 0, 1f, 1f);
            Opaque("M_Stem", "T_Wood", Hex("#5a4a32"), 0.1f, 0, 1f, 0.5f);
            Cutout("M_ReedMat", "T_ReedMat", Color.white, 0.5f);
            Cutout("M_Leaf_Jasmine", "T_Leaf_Jasmine", Color.white, 0.45f);
            Cutout("M_Leaf_Bougainvillea", "T_Leaf_Bougainvillea", Color.white, 0.45f);
            Transparent("M_Glass_Amber", new Color(0.85f, 0.55f, 0.2f, 0.55f));
            Transparent("M_Glass_Teal", new Color(0.2f, 0.55f, 0.55f, 0.55f));
            Transparent("M_Glass_Rose", new Color(0.8f, 0.35f, 0.45f, 0.55f));
            Transparent("M_Glass_Clear", new Color(0.9f, 0.92f, 0.88f, 0.35f));
            Transparent("M_Water", new Color(0.22f, 0.38f, 0.36f, 0.75f), 0.95f);
            Emissive("M_LanternGlow", Hex("#ffcf8a"), Hex("#ffb05a"), 4f);
            Emissive("M_LanternGlow_Color", Hex("#e88a5a"), Hex("#ff7a3a"), 3f);
            Additive("M_SunShaft", "T_BeamGradient", new Color(1f, 0.82f, 0.55f, 0.16f));
            Additive("M_Dust", "T_SoftDot", new Color(1f, 0.9f, 0.7f, 0.5f));
            CreateArchitecture();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Aged metal with metallic (R) / smoothness (A) map.</summary>
        public static Material Metal(string name, string tex, Color tint, float normalScale = 0.5f)
        {
            var m = Opaque(name, tex, tint, 1f, 1f, 1f, normalScale);
            var ms = T(tex + "_MS");
            m.SetTexture("_MetallicGlossMap", ms);
            m.SetFloat("_SmoothnessTextureChannel", 0);
            if (ms != null) m.EnableKeyword("_METALLICSPECGLOSSMAP"); else m.DisableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Alpha-blended decal-like material (grime, run-off, plaster loss). Receives light, casts nothing.</summary>
        public static Material Decal(string name, string tex, Color tint, bool normal = false)
        {
            var m = Transparent(name, tint, 0.05f, tex);
            if (normal && T(tex + "_N") != null) { m.SetTexture("_BumpMap", T(tex + "_N")); m.EnableKeyword("_NORMALMAP"); }
            m.renderQueue = (int)RenderQueue.Transparent - 50;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static class DoorPaint
        {
            public static readonly Color Teal = Hex("#2d6e72");       // monumental: deep blue-green
            public static readonly Color Blue = Hex("#2a5f93");       // traditional Tunis blue
            public static readonly Color Ochre = Hex("#c9973c");      // ochre-yellow
            public static readonly Color Green = Hex("#4f6f4a");      // muted green
            public static readonly Color BlueGreen = Hex("#3c7f86");  // workshop
        }

        static void CreateArchitecture()
        {
            // painted planks: 1 m tile, metre UVs
            Opaque("M_DoorPaint_Teal", "T_DoorPlanks", DoorPaint.Teal, 0.32f, 0, 1f, 1f);
            Opaque("M_DoorPaint_Blue", "T_DoorPlanks", DoorPaint.Blue, 0.32f, 0, 1f, 1f);
            Opaque("M_DoorPaint_Ochre", "T_DoorPlanks", DoorPaint.Ochre, 0.3f, 0, 1f, 1f);
            Opaque("M_DoorPaint_Green", "T_DoorPlanks", DoorPaint.Green, 0.3f, 0, 1f, 1f);
            Opaque("M_DoorPaint_BlueGreen", "T_DoorPlanks", DoorPaint.BlueGreen, 0.3f, 0, 1f, 1f);
            Opaque("M_WoodAged", "T_WoodAged", Color.white, 0.22f, 0, 1f, 1f);
            Opaque("M_WoodAged_Dark", "T_WoodAged", Hex("#9c8a78"), 0.25f, 0, 1f, 1f);
            Opaque("M_Stone_Light", "T_Limestone", Hex("#e3d6bc"), 0.18f, 0, 1f, 0.9f);
            Opaque("M_Stone_Kadhal", "T_Limestone", Hex("#a39d90"), 0.2f, 0, 1f, 1f);
            Opaque("M_Stone_Dark", "T_Limestone", Hex("#5d5a55"), 0.25f, 0, 1f, 1f);
            Opaque("M_Mortar", "T_Grain", Hex("#6f6352"), 0.05f, 0, 2f, 0.5f);
            Opaque("M_Flagstone", "T_Flagstone", Color.white, 0.2f, 0, 1f / 3f, 1f);
            Opaque("M_Recess_Dark", "T_Plaster", Hex("#3a2c22"), 0.05f, 0, 0.5f, 0.5f);
            Opaque("M_Sign_Coppersmith", "T_Sign_Coppersmith", Color.white, 0.2f, 0, 1f, 1f, null);
            Metal("M_Brass_Aged", "T_Brass", Color.white);
            Metal("M_Bronze_Aged", "T_Bronze", Color.white);
            Metal("M_Iron_Aged", "T_Iron", Color.white, 0.7f);
            Decal("M_Grime", "T_Grime", new Color(1, 1, 1, 0.85f));
            Decal("M_GroundGrime", "T_Grime", new Color(1, 1, 1, 0.55f));
            Decal("M_Streak", "T_Streak", new Color(1, 1, 1, 0.75f));
            Decal("M_PlasterPatch", "T_PlasterPatch", Color.white, true);
        }

        public static Material Get(string name)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");
            if (m == null) Debug.LogError($"[Medina] Missing material {name}");
            Cache[name] = m;
            return m;
        }
    }
}

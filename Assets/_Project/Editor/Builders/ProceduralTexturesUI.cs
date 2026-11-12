using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>Interface artwork generated in code: parchment sheets, ornament divider, key badge, vignette, star,
    /// and the weathered engraved marble of the inscription plaque.</summary>
    public static partial class ProceduralTextures
    {
        public const string UIFolder = "Assets/_Project/UI/Textures";

        static Sprite SaveSprite(string name, int w, int h, Color[] px, Vector4 border = default)
        {
            MedinaAssetUtil.SaveTexture(UIFolder, name, w, h, px, MedinaAssetUtil.TexKind.AlbedoAlpha, true);
            string path = $"{UIFolder}/{name}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.spriteBorder = border;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Aged paper with fibres, foxing stains, darkened and slightly torn edges.</summary>
        public static Sprite Parchment(string name, int w, int h, float edgeRough, int seed)
        {
            var col = new Color[w * h];
            ForEach(w, h, (x, y, u, v) =>
            {
                // distance to border in pixels, roughened
                float bx = Mathf.Min(x, w - 1 - x), by = Mathf.Min(y, h - 1 - y);
                float edge = Mathf.Min(bx, by);
                float rough = (Fbm(u * 3f, v * 3f, 8, 5, seed) - 0.5f) * edgeRough;
                float e = edge + rough;
                float alpha = SStep(2f, 10f, e);
                float burn = 1f - SStep(6f, 70f, e);
                float fib = Value(u * w * 0.5f, v * 6f, (int)(w * 0.5f), seed + 1) * 0.5f + Value(u * 7f, v * h * 0.4f, 7, seed + 2) * 0.5f;
                float mott = Fbm(u, v, 4, 5, seed + 3);
                float fox = SStep(0.72f, 0.86f, Fbm(u, v, 10, 4, seed + 4)) * (1f - SStep(60f, 160f, e) * 0.7f);
                Color paper = Color.Lerp(Hex("#e9d9b4"), Hex("#f4e8cb"), mott);
                paper = Mul(paper, 0.94f + fib * 0.08f);
                paper = Color.Lerp(paper, Hex("#c29a63"), fox * 0.12f);
                paper = Color.Lerp(paper, Hex("#8a5e33"), burn * 0.65f);
                paper.a = alpha;
                col[y * w + x] = paper;
            });
            return SaveSprite(name, w, h, col);
        }

        /// <summary>Ink rule with a central eight-pointed star and dots.</summary>
        public static Sprite Divider()
        {
            const int W = 512, H = 48; var col = new Color[W * H];
            Color ink = Hex("#5a3a1e");
            ForEach(W, H, (x, y, u, v) =>
            {
                float cx = (u - 0.5f) * W, cy = (v - 0.5f) * H;
                float a = 0;
                float taper = 1f - Mathf.Abs(u - 0.5f) * 2f;
                if (Mathf.Abs(cy) < 1.2f * taper + 0.3f && Mathf.Abs(cx) > 26) a = SStep(0f, 0.15f, taper);
                // eight-pointed star (two squares)
                float r = 16f;
                float s1 = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy));
                float s2 = Mathf.Max(Mathf.Abs(cx + cy), Mathf.Abs(cx - cy)) * 0.7071f;
                float star = Mathf.Min(s1, s2);
                if (star < r * 0.62f) a = 1f;
                if (star < r * 0.36f) a = 0f;
                if (star < r * 0.18f) a = 1f;
                foreach (var dx in new[] { -46f, 46f, -64f, 64f })
                    if (Vector2.Distance(new Vector2(cx, cy), new Vector2(dx, 0)) < 3.2f) a = 1f;
                col[y * W + x] = new Color(ink.r, ink.g, ink.b, a * 0.9f);
            });
            return SaveSprite("UI_Divider", W, H, col);
        }

        public static Sprite KeyBadge()
        {
            const int S = 128; var col = new Color[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                Color c = Hex("#7a2a18");
                if (d > 0.82f) c = Hex("#c79a4b");
                float a = 1f - SStep(0.94f, 1f, d);
                c = Mul(c, 1.05f - d * 0.15f); c.a = a;
                col[y * S + x] = c;
            });
            return SaveSprite("UI_KeyBadge", S, S, col);
        }

        public static Sprite Vignette()
        {
            const int S = 256; var col = new Color[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 1.41f;
                float a = Mathf.Lerp(0.55f, 1f, SStep(0.2f, 1f, d));
                col[y * S + x] = new Color(1, 1, 1, a);
            });
            return SaveSprite("UI_Vignette", S, S, col);
        }

        public static Sprite Star()
        {
            const int S = 128; var col = new Color[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float cx = (u - 0.5f) * 2f, cy = (v - 0.5f) * 2f;
                float s1 = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy));
                float s2 = Mathf.Max(Mathf.Abs(cx + cy), Mathf.Abs(cx - cy)) * 0.7071f;
                float star = Mathf.Min(s1, s2);
                float a = 1f - SStep(0.66f, 0.7f, star);
                float inner = SStep(0.3f, 0.34f, star) * (1f - SStep(0.5f, 0.54f, star));
                col[y * S + x] = new Color(1, 1, 1, Mathf.Clamp01(a - inner * 0.65f));
            });
            return SaveSprite("UI_Star", S, S, col);
        }

        /// <summary>Marble plaque with weathered, no longer legible engraved lines (no fake script).</summary>
        public static void PlaqueWorn()
        {
            const int W = 1024, H = 384; var col = new Color[W * H]; var hgt = new float[W * H];
            ForEach(W, H, (x, y, u, v) =>
            {
                float n = Fbm(u, v * 0.375f, 4, 6, 616);
                float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 2f + v * 0.8f + n * 1.4f) * Mathf.PI)), 14f);
                float b = 0.9f - vein * 0.2f + (n - 0.5f) * 0.06f;
                // three engraved bands made of short worn strokes
                float carve = 0;
                for (int line = 0; line < 3; line++)
                {
                    float ly = 0.27f + line * 0.23f;
                    if (Mathf.Abs(v - ly) < 0.07f && u > 0.08f && u < 0.92f)
                    {
                        float stroke = Value(u * 110f, line * 3.1f, 110, 900 + line);
                        float tall = Value(u * 55f, line * 7.3f + 2f, 55, 950 + line);
                        float hgtBand = Mathf.Lerp(0.02f, 0.065f, tall);
                        if (stroke > 0.52f && Mathf.Abs(v - ly) < hgtBand) carve = Mathf.Max(carve, SStep(0.52f, 0.6f, stroke));
                    }
                }
                float worn = SStep(0.45f, 0.75f, Fbm(u, v, 6, 4, 777));   // weathering erases parts
                carve *= 1f - worn * 0.85f;
                float border = Mathf.Min(Mathf.Min(u, 1 - u) * W, Mathf.Min(v, 1 - v) * H);
                float frame = (border > 18 && border < 24) ? 0.7f : 0f;
                float c = Mathf.Max(carve, frame);
                col[y * W + x] = new Color(b, b * 0.985f, b * 0.96f) * (1f - c * 0.32f);
                col[y * W + x].a = 1;
                hgt[y * W + x] = -c * 0.8f + n * 0.05f;
            });
            Save("T_PlaqueWorn", W, H, col, hgt, 6f, false, true, false);
        }

        public static UIArt GenerateUI()
        {
            PlaqueWorn();
            return new UIArt
            {
                parchment = Parchment("UI_Parchment", 1024, 680, 26f, 1201),
                parchmentSmall = Parchment("UI_ParchmentSmall", 512, 128, 8f, 1202),
                divider = Divider(), keyBadge = KeyBadge(), vignette = Vignette(), star = Star(),
            };
        }

        public struct UIArt { public Sprite parchment, parchmentSmall, divider, keyBadge, vignette, star; }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Original procedural textures for the Medina of Tunis. All patterns are generated in code
    /// (no third-party art), tileable, and paired with height-derived normal maps.
    /// Temporary-but-polished: meant to be swapped for scanned PBR sets (e.g. Poly Haven CC0) later.
    /// </summary>
    public static partial class ProceduralTextures
    {
        public const string Folder = "Assets/_Project/Art/Textures/Generated";

        // ================================================================== noise
        static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }
        static float Hash01(int x, int y, int seed) => (Hash(x, y, seed) & 0xFFFFFF) / 16777215f;
        static int Wrap(int a, int p) => ((a % p) + p) % p;
        static float Smooth(float t) => t * t * (3f - 2f * t);
        /// <summary>GLSL-style smoothstep(edge0, edge1, x). (Mathf.SmoothStep interpolates instead.)</summary>
        static float SStep(float e0, float e1, float x) => Smooth(Mathf.Clamp01((x - e0) / (e1 - e0)));

        /// <summary>Tileable value noise; x,y in cell units, period in cells.</summary>
        public static float Value(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = Smooth(x - xi), fy = Smooth(y - yi);
            int x0 = Wrap(xi, period), x1 = Wrap(xi + 1, period), y0 = Wrap(yi, period), y1 = Wrap(yi + 1, period);
            float a = Hash01(x0, y0, seed), b = Hash01(x1, y0, seed), c = Hash01(x0, y1, seed), d = Hash01(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Tileable fBm over u,v in [0,1].</summary>
        public static float Fbm(float u, float v, int baseFreq, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0, amp = 0.5f, norm = 0; int f = baseFreq;
            for (int o = 0; o < octaves; o++)
            {
                sum += Value(u * f, v * f, f, seed + o * 131) * amp;
                norm += amp; amp *= gain; f *= 2;
            }
            return sum / norm;
        }

        public struct Cell { public float f1, f2; public Vector2 point; public uint id; }

        /// <summary>Tileable Voronoi with `cells` cells per side.</summary>
        public static Cell Voronoi(float u, float v, int cellsX, int cellsY, int seed, float jitter = 0.85f)
        {
            float x = u * cellsX, y = v * cellsY;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            var c = new Cell { f1 = 9, f2 = 9 };
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = xi + dx, cy = yi + dy;
                    int wx = Wrap(cx, cellsX), wy = Wrap(cy, cellsY);
                    float px = cx + 0.5f + (Hash01(wx, wy, seed) - 0.5f) * jitter;
                    float py = cy + 0.5f + (Hash01(wx, wy, seed + 7) - 0.5f) * jitter;
                    float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < c.f1) { c.f2 = c.f1; c.f1 = d; c.point = new Vector2(px, py); c.id = Hash(wx, wy, seed + 3); }
                    else if (d < c.f2) c.f2 = d;
                }
            return c;
        }

        // ================================================================== helpers
        static Color[] NormalFromHeight(float[] hgt, int w, int h, float strength, bool wrap = true)
        {
            var n = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int xl = wrap ? Wrap(x - 1, w) : Mathf.Max(0, x - 1), xr = wrap ? Wrap(x + 1, w) : Mathf.Min(w - 1, x + 1);
                    int yd = wrap ? Wrap(y - 1, h) : Mathf.Max(0, y - 1), yu = wrap ? Wrap(y + 1, h) : Mathf.Min(h - 1, y + 1);
                    float dx = (hgt[y * w + xr] - hgt[y * w + xl]) * strength;
                    float dy = (hgt[yu * w + x] - hgt[yd * w + x]) * strength;
                    var v = new Vector3(-dx, -dy, 1f).normalized;
                    n[y * w + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1);
                }
            return n;
        }

        static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        static void Save(string name, int w, int h, Color[] albedo, float[] height, float normalStrength, bool alpha = false, bool clamp = false, bool wrapNormal = true)
        {
            MedinaAssetUtil.SaveTexture(Folder, name, w, h, albedo, alpha ? MedinaAssetUtil.TexKind.AlbedoAlpha : MedinaAssetUtil.TexKind.Albedo, clamp);
            if (height != null)
                MedinaAssetUtil.SaveTexture(Folder, name + "_N", w, h, NormalFromHeight(height, w, h, normalStrength, wrapNormal), MedinaAssetUtil.TexKind.Normal, clamp);
        }

        static void ForEach(int w, int h, Action<int, int, float, float> f)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    f(x, y, (x + 0.5f) / w, (y + 0.5f) / h);
        }

        // ================================================================== generators

        /// <summary>Grey kadhal limestone ashlar used for door frames, plinths and the central gutter. 1 tile = 2 m.</summary>
        public static void Kadhal()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                int rows = 6; float rv = v * rows; int row = Mathf.FloorToInt(rv);
                float off = (row % 2) * 0.5f; float cu = u * 4 + off; int blk = Mathf.FloorToInt(cu);
                float fu = cu - blk, fv = rv - row;
                float joint = Mathf.Min(Mathf.Min(fu, 1 - fu) * 2.4f, Mathf.Min(fv, 1 - fv) * 1.0f);
                float j = SStep(0.0f, 0.035f, joint);
                float tone = Hash01(Wrap(blk, 4), row, 9) * 0.12f;
                float n = Fbm(u, v, 16, 5, 55); float speck = Value(u * 300, v * 300, 300, 66);
                float b = 0.62f + tone + (n - 0.5f) * 0.14f + (speck > 0.82f ? -0.08f : 0);
                Color c = new Color(b * 0.96f, b * 0.95f, b * 0.9f);
                col[y * S + x] = Color.Lerp(Hex("#6a645a"), c, j);
                hgt[y * S + x] = j * (0.8f + n * 0.2f);
            });
            Save("T_Kadhal", S, S, col, hgt, 5f);
        }

        /// <summary>Two-tone voussoir texture: left half pale limestone, right half dark kadhal (alternating arch stones).</summary>
        public static void Voussoir()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                bool dark = u >= 0.5f;
                float n = Fbm(u, v, 8, 5, 91);
                float b = dark ? 0.42f + n * 0.12f : 0.80f + n * 0.1f;
                col[y * S + x] = dark ? new Color(b * 0.95f, b * 0.95f, b * 0.92f) : new Color(b, b * 0.96f, b * 0.88f);
                hgt[y * S + x] = n;
            });
            Save("T_Voussoir", S, S, col, hgt, 2f);
        }

        /// <summary>Aged vertical planks. 1 tile = 1 m.</summary>
        public static void Wood(string name, bool painted)
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float pu = u * 6; int plank = Mathf.FloorToInt(pu); float fu = pu - plank;
                float gap = SStep(0f, 0.04f, Mathf.Min(fu, 1 - fu));
                float grain = Value(u * 6 * 14 + Hash01(plank, 0, 1) * 30, v * 3, 3, 17 + plank);
                grain = Mathf.Abs(Mathf.Sin((grain * 12f + u * 40) ));
                float n = Fbm(u, v, 16, 4, 77 + plank);
                Color wood = Color.Lerp(Hex("#4a3424"), Hex("#7a5a3e"), grain * 0.5f + n * 0.5f);
                wood = Mul(wood, 0.85f + Hash01(plank, 3, 2) * 0.3f);
                float h = gap * (0.8f + grain * 0.1f + n * 0.1f);
                if (painted)
                {
                    float chip = Fbm(u, v, 12, 5, 999);
                    float paint = SStep(0.24f, 0.28f, chip);
                    Color pc = new Color(0.92f, 0.92f, 0.9f) * (0.9f + n * 0.12f);
                    wood = Color.Lerp(wood, pc, paint);
                    h += paint * 0.15f;
                }
                col[y * S + x] = Color.Lerp(Mul(wood, 0.3f), wood, gap);
                hgt[y * S + x] = h;
            });
            Save(name, S, S, col, hgt, 4f);
        }

        /// <summary>
        /// Painted ceramic tile inspired by the Qallaline workshops of Tunis (17th-19th c.):
        /// hand-painted squares in cobalt, green, ochre-yellow and manganese on white glaze.
        /// One texture = 2x2 tiles; corner quarter-motifs join into circles across tiles.
        /// </summary>
        public static void QallalineTile()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            Color white = Hex("#efe9d8"), blue = Hex("#24508f"), green = Hex("#3f7a4f"), yellow = Hex("#d9a531"), manganese = Hex("#4a2e2a");
            ForEach(S, S, (x, y, u, v) =>
            {
                float tu = (u * 2f) % 1f, tv = (v * 2f) % 1f;
                float grout = Mathf.Min(Mathf.Min(tu, 1 - tu), Mathf.Min(tv, 1 - tv));
                Vector2 p = new Vector2(tu - 0.5f, tv - 0.5f);
                float r = p.magnitude; float ang = Mathf.Atan2(p.y, p.x);
                Color c = white;
                // corner quarter circles (form full circles across 4 tiles)
                float cd = Mathf.Min(Mathf.Min(new Vector2(tu, tv).magnitude, new Vector2(1 - tu, tv).magnitude), Mathf.Min(new Vector2(tu, 1 - tv).magnitude, new Vector2(1 - tu, 1 - tv).magnitude));
                if (cd < 0.30f) c = blue;
                if (cd < 0.22f) c = white;
                if (cd < 0.15f) c = green;
                // central 8-petal rosette
                float petal = 0.30f * (0.65f + 0.35f * Mathf.Abs(Mathf.Cos(ang * 4f)));
                if (r < petal) c = yellow;
                if (r < petal && r > petal - 0.025f) c = manganese;
                if (r < 0.08f) c = blue;
                if (r < 0.035f) c = white;
                // thin manganese outlines on rings
                if (Mathf.Abs(cd - 0.30f) < 0.008f || Mathf.Abs(cd - 0.15f) < 0.008f) c = manganese;
                // fine diagonal leaves between motifs
                float diag = Mathf.Abs(Mathf.Abs(p.x) - Mathf.Abs(p.y));
                if (diag < 0.025f && r > 0.33f && cd > 0.32f) c = green;
                float glaze = Fbm(u, v, 16, 4, 515);
                c = Mul(c, 0.93f + glaze * 0.1f);
                float g = SStep(0.0f, 0.012f, grout);
                col[y * S + x] = Color.Lerp(Hex("#9a907c"), c, g);
                hgt[y * S + x] = g * (0.9f + glaze * 0.05f);
            });
            Save("T_QallalineTile", S, S, col, hgt, 6f);
        }

        /// <summary>Flat-woven kilim / mergoum-inspired geometric textile (lozenges and stepped bands).</summary>
        public static void Kilim(string name, Color a, Color b, Color c, Color bg, int seed)
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float bandV = v * 8f; int band = Mathf.FloorToInt(bandV); float fv = bandV - band;
                Color cc = bg;
                if (band % 2 == 0)
                {
                    // lozenges row
                    float lu = (u * 6f) % 1f - 0.5f, lv = fv - 0.5f;
                    float d = Mathf.Abs(lu) + Mathf.Abs(lv);
                    if (d < 0.45f) cc = a;
                    if (d < 0.32f) cc = bg;
                    if (d < 0.2f) cc = c;
                    if (d < 0.08f) cc = b;
                }
                else
                {
                    // stepped zigzag band
                    float zig = Mathf.Abs(((u * 12f) % 2f) - 1f);
                    float step = Mathf.Floor(zig * 4f) / 4f;
                    if (Mathf.Abs(fv - 0.5f) < 0.12f + step * 0.25f) cc = b;
                    if (fv < 0.08f || fv > 0.92f) cc = c;
                }
                // weave texture
                float weave = (Mathf.Sin(x * 1.6f) * 0.5f + 0.5f) * (Mathf.Sin(y * 0.8f) * 0.5f + 0.5f);
                float n = Fbm(u, v, 8, 4, seed);
                cc = Mul(cc, 0.82f + weave * 0.12f + n * 0.12f);
                col[y * S + x] = cc;
                hgt[y * S + x] = weave * 0.5f + n * 0.5f;
            });
            Save(name, S, S, col, hgt, 2f);
        }

        /// <summary>Striped cotton fouta / awning cloth.</summary>
        public static void Stripes(string name, Color[] stripes, int seed)
        {
            const int S = 256; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                int i = Mathf.FloorToInt(u * stripes.Length * 2) % stripes.Length;
                float weave = (Mathf.Sin(x * 2.2f) * 0.5f + 0.5f) * (Mathf.Sin(y * 2.2f) * 0.5f + 0.5f);
                float n = Fbm(u, v, 4, 3, seed);
                col[y * S + x] = Mul(stripes[i], 0.85f + weave * 0.1f + n * 0.1f);
                hgt[y * S + x] = weave;
            });
            Save(name, S, S, col, hgt, 1.5f);
        }

        /// <summary>Reed / cane matting used as souk shade: alpha-cut so the sun throws striped light onto the street.</summary>
        public static void ReedMat()
        {
            const int S = 512; var col = new Color[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float reeds = u * 48f; int reed = Mathf.FloorToInt(reeds); float fr = reeds - reed;
                float rnd = Hash01(reed, 0, 71);
                bool gap = rnd < 0.22f || fr < 0.08f || fr > 0.92f;
                // tie strings across
                float tie = Mathf.Abs(((v * 4f) % 1f) - 0.5f);
                bool tieHere = tie < 0.012f;
                float n = Fbm(u, v, 16, 3, 72);
                Color c = Color.Lerp(Hex("#8a6c42"), Hex("#c9a36a"), rnd * 0.6f + n * 0.4f) * (0.75f + Mathf.Sin(fr * Mathf.PI) * 0.35f);
                if (tieHere) { c = Hex("#4a3a28"); gap = false; }
                float holes = Fbm(u, v, 8, 4, 73);
                if (holes > 0.66f && !tieHere) gap = true; // worn patches -> sun shafts
                c.a = gap ? 0f : 1f;
                col[y * S + x] = c;
            });
            Save("T_ReedMat", S, S, col, null, 0, true);
        }

        /// <summary>Climbing plant leaf card (jasmine / bougainvillea foliage) with alpha.</summary>
        public static void LeafCard(string name, Color leafA, Color leafB, Color flower, float flowerAmount, int seed)
        {
            const int S = 512; var col = new Color[S * S];
            for (int i = 0; i < col.Length; i++) col[i] = new Color(leafA.r, leafA.g, leafA.b, 0);
            var rng = new System.Random(seed);
            for (int k = 0; k < 420; k++)
            {
                float cx = (float)rng.NextDouble() * S, cy = (float)rng.NextDouble() * S;
                // keep a rough round silhouette
                float dc = new Vector2(cx - S / 2f, cy - S / 2f).magnitude / (S / 2f);
                if (dc > 0.92f + (float)rng.NextDouble() * 0.08f) continue;
                bool isFlower = rng.NextDouble() < flowerAmount;
                float len = isFlower ? 9 + (float)rng.NextDouble() * 6 : 14 + (float)rng.NextDouble() * 14, wid = isFlower ? len : len * 0.45f;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2;
                Color c = isFlower ? Mul(flower, 0.8f + (float)rng.NextDouble() * 0.3f) : Color.Lerp(leafA, leafB, (float)rng.NextDouble()) * (0.75f + (float)rng.NextDouble() * 0.35f);
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                int r = (int)len + 1;
                for (int y = (int)cy - r; y <= cy + r; y++)
                    for (int x = (int)cx - r; x <= cx + r; x++)
                    {
                        if (x < 0 || y < 0 || x >= S || y >= S) continue;
                        float dx = x - cx, dy = y - cy;
                        float lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;
                        float e = (lx * lx) / (len * len) + (ly * ly) / (wid * wid);
                        if (e < 1f)
                        {
                            float shade = 0.85f + 0.15f * (1 - e) + (isFlower ? 0 : (lx / len) * 0.1f);
                            var cc = Mul(c, shade); cc.a = 1f;
                            col[y * S + x] = cc;
                        }
                    }
            }
            Save(name, S, S, col, null, 0, true, true);
        }

        /// <summary>Soft vertical gradient used by fake volumetric sun shafts (additive).</summary>
        public static void BeamGradient()
        {
            const int W = 64, H = 256; var col = new Color[W * H];
            ForEach(W, H, (x, y, u, v) =>
            {
                float edge = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2.2f);
                float fade = SStep(0f, 0.25f, v) * SStep(1f, 0.6f, v);
                float a = edge * fade;
                col[y * W + x] = new Color(a, a, a, a);
            });
            MedinaAssetUtil.SaveTexture(Folder, "T_BeamGradient", W, H, col, MedinaAssetUtil.TexKind.AlbedoAlpha, true);
        }

        /// <summary>Soft round dot for dust motes.</summary>
        public static void SoftDot()
        {
            const int S = 64; var col = new Color[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                float a = Mathf.Clamp01(1 - d); a *= a;
                col[y * S + x] = new Color(1, 1, 1, a);
            });
            MedinaAssetUtil.SaveTexture(Folder, "T_SoftDot", S, S, col, MedinaAssetUtil.TexKind.AlbedoAlpha, true);
        }

        /// <summary>
        /// Carved plaster panel (naqsh hdida): interlaced geometric lattice of eight-pointed stars,
        /// a technique used to decorate Tunisian palace and house interiors. Mostly a normal/AO effect.
        /// </summary>
        public static void CarvedStucco()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float tu = (u * 4f) % 1f - 0.5f, tv = (v * 4f) % 1f - 0.5f;
                Vector2 p = new Vector2(tu, tv);
                // star = union of square and 45deg rotated square
                float sq1 = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
                Vector2 q = new Vector2(p.x + p.y, p.x - p.y) * 0.7071f;
                float sq2 = Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y));
                float star = Mathf.Min(sq1, sq2);
                float lines = Mathf.Min(Mathf.Abs(star - 0.30f), Mathf.Abs(star - 0.18f));
                float diag = Mathf.Min(Mathf.Abs(Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.98f), 1f);
                float carve = SStep(0.012f, 0.03f, Mathf.Min(lines, diag * 0.7f));
                float dot = p.magnitude < 0.06f ? 0.6f : 1f;
                float n = Fbm(u, v, 16, 3, 818);
                float h = carve * dot;
                hgt[y * S + x] = h;
                float b = 0.88f * (0.55f + 0.45f * h) + n * 0.06f;
                col[y * S + x] = new Color(b, b * 0.97f, b * 0.9f);
            });
            Save("T_CarvedStucco", S, S, col, hgt, 6f);
        }

        /// <summary>White marble with soft grey veins (plaques, column shafts, fountain).</summary>
        public static void Marble()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float n = Fbm(u, v, 4, 6, 616);
                float vein = Mathf.Abs(Mathf.Sin((u * 2f + v * 1f + n * 1.4f) * Mathf.PI));
                vein = Mathf.Pow(1f - vein, 14f);
                float b = 0.92f - vein * 0.22f + (n - 0.5f) * 0.06f;
                col[y * S + x] = new Color(b, b * 0.985f, b * 0.96f);
                hgt[y * S + x] = n * 0.1f;
            });
            Save("T_Marble", S, S, col, hgt, 0.5f);
        }

        /// <summary>Hand-hammered metal normal map (dinanderie: copper and brass beaten by hand).</summary>
        public static void Hammered()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                var c = Voronoi(u, v, 18, 18, 909, 0.9f);
                float h = 1f - Mathf.Clamp01(c.f1 * 1.6f); h = h * h;
                float n = Fbm(u, v, 8, 4, 910);
                hgt[y * S + x] = h * 0.8f + n * 0.2f;
                float b = 0.85f + n * 0.25f - (1 - h) * 0.1f;
                col[y * S + x] = new Color(b, b, b);
            });
            Save("T_Hammered", S, S, col, hgt, 3f);
        }

        /// <summary>Generic grainy noise used for terracotta, glazes and leather.</summary>
        public static void Grain()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float n = Fbm(u, v, 8, 5, 121); float g = Value(u * 256, v * 256, 256, 122);
                float b = 0.82f + (n - 0.5f) * 0.25f + (g - 0.5f) * 0.08f;
                col[y * S + x] = new Color(b, b, b);
                hgt[y * S + x] = n * 0.7f + g * 0.3f;
            });
            Save("T_Grain", S, S, col, hgt, 2f);
        }

        public static void GenerateAll()
        {
            PlasterAged(); CobbleV2(); Kadhal(); Voussoir();
            Wood("T_Wood", false); Wood("T_WoodPainted", true);
            GenerateArchitecture();
            QallalineTile();
            Kilim("T_Kilim_Red", Hex("#9c2b23"), Hex("#2f3a5c"), Hex("#d4a24a"), Hex("#e8dcc0"), 1);
            Kilim("T_Kilim_Indigo", Hex("#2b3f66"), Hex("#a8352b"), Hex("#e2c27a"), Hex("#c9b48e"), 2);
            Kilim("T_Kilim_Ochre", Hex("#b5782e"), Hex("#4c2f2a"), Hex("#2f5d55"), Hex("#efe3c8"), 3);
            Stripes("T_Fouta", new[] { Hex("#e9dfc8"), Hex("#2c6c74"), Hex("#e9dfc8"), Hex("#b8432f") }, 4);
            Stripes("T_Awning", new[] { Hex("#e6dac0"), Hex("#c48a3a") }, 5);
            ReedMat();
            LeafCard("T_Leaf_Jasmine", Hex("#3c5a2c"), Hex("#5d7a3a"), Hex("#f3f0e6"), 0.25f, 31);
            LeafCard("T_Leaf_Bougainvillea", Hex("#3d5a2a"), Hex("#56703a"), Hex("#b8306a"), 0.45f, 32);
            BeamGradient(); SoftDot(); CarvedStucco(); Marble(); Hammered(); Grain();
        }
    }
}

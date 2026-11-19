using System;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Original procedural textures for the Zitouna quarter (Milestone 5): hand-painted ceramics in the palette of the
    /// Qallaline workshops of Tunis (cobalt, green, ochre-yellow and manganese on a white tin glaze), tiles, the antique
    /// marble slabs of the mosque courtyard, reed mats, engraved brass and a flat-woven mergoum.
    /// All patterns are generated in code (no third-party art). Painted designs are original interpretations of
    /// traditional motif families (rosettes, eight-pointed stars, tulips and carnations, scallops, scrolls); they are
    /// not copies of specific museum pieces. They carry no inscriptions.
    /// </summary>
    public static partial class ProceduralTextures
    {
        public const string ZitounaFolder = "Assets/_Project/Art/Textures/Zitouna";

        static void SaveZ(string name, int w, int h, Color[] albedo, float[] height, float normalStrength, bool clamp = false)
        {
            MedinaAssetUtil.SaveTexture(ZitounaFolder, name, w, h, albedo, MedinaAssetUtil.TexKind.Albedo, clamp);
            if (height != null)
                MedinaAssetUtil.SaveTexture(ZitounaFolder, name + "_N", w, h, NormalFromHeight(height, w, h, normalStrength, !clamp), MedinaAssetUtil.TexKind.Normal, clamp);
        }

        // ------------------------------------------------------------------ ceramic palette
        static readonly Color CWhite = Hex("#eee7d4"), CCobalt = Hex("#1d3c84"), CBlue = Hex("#2d5c9a"), CTurq = Hex("#2b8c88"),
            CGreen = Hex("#3c7638"), CYellow = Hex("#d6a233"), CHoney = Hex("#c58a33"), CMang = Hex("#4a2a22");

        /// <summary>Paint layer: colour + whether it is raised paint (for the normal map).</summary>
        struct Paint { public Color c; public float h; public Paint(Color c, float h = 1f) { this.c = c; this.h = h; } }

        static float Brush(float u, float v, int seed) => (Fbm(u, v, 8, 3, seed) - 0.5f) * 0.012f;

        // ================================================================== painted plates (planar UVs, centre = 0.5,0.5)
        public static void CeramicPlate(string name, int design, int seed)
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float px = u - 0.5f, py = v - 0.5f;
                float r = Mathf.Sqrt(px * px + py * py) + Brush(u, v, seed);
                float a = Mathf.Atan2(py, px); if (a < 0) a += Mathf.PI * 2f;
                var p = PlateDesign(design, r, a, px, py);
                float glaze = Fbm(u, v, 24, 3, seed + 5);
                var c = Mul(p.c, 0.94f + glaze * 0.1f);
                // fine crackle of the tin glaze, very subtle
                var cell = Voronoi(u, v, 40, 40, seed + 9);
                float crack = 1f - SStep(0.0f, 0.02f, cell.f2 - cell.f1);
                c = Color.Lerp(c, Mul(c, 0.86f), crack * 0.35f);
                col[y * S + x] = c;
                hgt[y * S + x] = p.h * 0.6f + glaze * 0.4f - crack * 0.1f;
            });
            SaveZ(name, S, S, col, hgt, 1.2f, true);
        }

        static Paint PlateDesign(int design, float r, float a, float px, float py)
        {
            float Seg(int n) { float f = a / (Mathf.PI * 2f) * n; return f - Mathf.Floor(f); }
            bool Ring(float r0, float w) => Mathf.Abs(r - r0) < w;
            switch (design)
            {
                case 0: // rosette and scallops: cobalt rim, yellow scallops, eight cobalt petals
                {
                    if (r > 0.455f) return new Paint(CCobalt);
                    if (Ring(0.45f, 0.006f) || Ring(0.395f, 0.005f) || Ring(0.29f, 0.005f)) return new Paint(CMang);
                    if (r > 0.40f) { float f = Seg(24); return (Mathf.Abs(f - 0.5f) < 0.18f && Ring(0.425f, 0.012f)) ? new Paint(CMang) : new Paint(CWhite, 0); }
                    if (r > 0.29f)
                    {
                        float f = Seg(12), arc = 0.085f * (1f - Mathf.Pow(2f * Mathf.Abs(f - 0.5f), 2f));
                        float d = r - 0.30f;
                        if (d < arc && d > arc - 0.012f) return new Paint(CMang);
                        if (d < arc) return new Paint(CYellow);
                        return Mathf.Abs(f - 0.5f) > 0.46f ? new Paint(CGreen) : new Paint(CWhite, 0);
                    }
                    float petal = 0.27f * (0.5f + 0.5f * Mathf.Abs(Mathf.Cos(a * 4f)));
                    if (r < 0.07f) return r < 0.035f ? new Paint(CYellow) : new Paint(CGreen);
                    if (Mathf.Abs(r - petal) < 0.008f) return new Paint(CMang);
                    if (r < petal) return r < petal * 0.55f ? new Paint(CTurq) : new Paint(CCobalt);
                    return new Paint(CWhite, 0);
                }
                case 1: // eight-pointed star (two interlaced squares), turquoise rim, lozenge band
                {
                    if (r > 0.46f) return new Paint(CTurq);
                    if (Ring(0.455f, 0.005f) || Ring(0.36f, 0.005f)) return new Paint(CMang);
                    if (r > 0.36f)
                    {
                        float f = Seg(16); float lz = Mathf.Abs(f - 0.5f) * 2f + Mathf.Abs(r - 0.41f) / 0.045f;
                        if (lz < 0.8f) return lz < 0.45f ? new Paint(CYellow) : new Paint(CCobalt);
                        return new Paint(CWhite, 0);
                    }
                    float c45 = 0.7071f;
                    float sq1 = Mathf.Max(Mathf.Abs(px), Mathf.Abs(py));
                    float sq2 = Mathf.Max(Mathf.Abs(px * c45 + py * c45), Mathf.Abs(-px * c45 + py * c45));
                    float star = Mathf.Min(sq1, sq2);
                    if (Mathf.Abs(star - 0.23f) < 0.007f || Mathf.Abs(star - 0.15f) < 0.006f) return new Paint(CMang);
                    if (star < 0.15f) return r < 0.05f ? new Paint(CYellow) : new Paint(CTurq);
                    if (star < 0.23f) return new Paint(CCobalt);
                    if (r < 0.33f && Mathf.Abs(Seg(8) - 0.5f) < 0.08f) return new Paint(CGreen);
                    return new Paint(CWhite, 0);
                }
                case 2: // honey-yellow ground with green radial brush strokes and manganese rings
                {
                    float f = Seg(12);
                    if (r > 0.46f) return new Paint(CGreen);
                    if (Ring(0.40f, 0.006f) || Ring(0.18f, 0.006f) || Ring(0.455f, 0.004f)) return new Paint(CMang);
                    if (r > 0.18f && r < 0.40f)
                    {
                        float stroke = Mathf.Abs(f - 0.5f) * 2f; // 0 at centre of stroke
                        float width = Mathf.Lerp(0.15f, 0.45f, (r - 0.18f) / 0.22f);
                        if (stroke < width) return new Paint(CGreen);
                        return new Paint(CHoney, 0.3f);
                    }
                    if (r < 0.06f) return new Paint(CGreen);
                    return Mathf.Abs(Seg(6) - 0.5f) < 0.12f && r < 0.16f ? new Paint(CMang) : new Paint(CHoney, 0.3f);
                }
                case 3: // six tulips radiating from a yellow heart, cobalt and green double rim
                {
                    if (r > 0.465f) return new Paint(CCobalt);
                    if (r > 0.44f) return new Paint(CGreen);
                    if (Ring(0.44f, 0.004f)) return new Paint(CMang);
                    // tulip in the local frame of the nearest of 6 axes
                    float step = Mathf.PI * 2f / 6f;
                    float k = Mathf.Round(a / step) * step;
                    float lx = Mathf.Cos(-k) * px - Mathf.Sin(-k) * py, ly = Mathf.Sin(-k) * px + Mathf.Cos(-k) * py; // lx along axis
                    // stem
                    if (lx > 0.07f && lx < 0.24f && Mathf.Abs(ly) < 0.007f) return new Paint(CGreen);
                    // leaves
                    float lf = (lx - 0.17f) / 0.07f, lyl = Mathf.Abs(ly) - 0.035f;
                    if (Mathf.Abs(lf) < 1f && Mathf.Abs(lyl) < 0.025f * (1f - lf * lf) && ly * (lx - 0.17f) >= -0.02f) return new Paint(CGreen);
                    // flower head: three petals
                    float hx = lx - 0.31f;
                    float e = (hx * hx) / (0.075f * 0.075f) + (ly * ly) / (0.05f * 0.05f);
                    float side = (Mathf.Pow(hx + 0.01f, 2) / (0.06f * 0.06f)) + Mathf.Pow(Mathf.Abs(ly) - 0.045f, 2) / (0.028f * 0.028f);
                    if (e < 1f && e > 0.75f) return new Paint(CMang);
                    if (e < 1f) return hx > 0.03f ? new Paint(CYellow) : new Paint(CBlue);
                    if (side < 1f) return new Paint(CCobalt);
                    if (r < 0.07f) return r < 0.03f ? new Paint(CMang) : new Paint(CYellow);
                    return new Paint(CWhite, 0);
                }
                case 4: // turquoise ground, deep-blue wave border, white medallion with a cobalt cross-flower
                {
                    if (r > 0.465f) return new Paint(CCobalt);
                    float wave = 0.40f + 0.025f * Mathf.Sin(a * 14f);
                    if (Mathf.Abs(r - wave) < 0.014f) return new Paint(CCobalt);
                    if (r > wave) return new Paint(CTurq, 0.5f);
                    if (r > 0.25f) return Mathf.Abs(Seg(20) - 0.5f) < 0.1f && Ring(0.32f, 0.02f) ? new Paint(CWhite) : new Paint(CTurq, 0.5f);
                    if (Ring(0.25f, 0.007f)) return new Paint(CMang);
                    float cross = Mathf.Min(Mathf.Abs(px), Mathf.Abs(py));
                    float diag = Mathf.Min(Mathf.Abs(px + py), Mathf.Abs(px - py)) * 0.7071f;
                    if (cross < 0.03f + r * 0.12f && r < 0.2f) return new Paint(CCobalt);
                    if (diag < 0.012f && r < 0.21f && r > 0.06f) return new Paint(CGreen);
                    if (r < 0.04f) return new Paint(CYellow);
                    return new Paint(CWhite, 0);
                }
                default: // cobalt ground, white zigzag ring, yellow dots, green core
                {
                    if (r > 0.46f) return new Paint(CYellow);
                    if (Ring(0.455f, 0.004f)) return new Paint(CMang);
                    float zig = 0.34f + 0.03f * (Mathf.Abs(Seg(18) - 0.5f) * 4f - 1f);
                    if (Mathf.Abs(r - zig) < 0.016f) return new Paint(CWhite);
                    if (Ring(0.41f, 0.02f) && Mathf.Abs(Seg(24) - 0.5f) < 0.16f) return new Paint(CYellow);
                    if (Ring(0.2f, 0.018f) && Mathf.Abs(Seg(16) - 0.5f) < 0.2f) return new Paint(CWhite);
                    if (r < 0.1f) return r < 0.05f ? new Paint(CYellow) : new Paint(CGreen);
                    return new Paint(CCobalt, 0.6f);
                }
            }
        }

        // ================================================================== painted vessels (cylindrical lathe UVs: u around, v bottom->top)
        public static void CeramicBands(string name, int design, int seed)
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float b = Brush(u * 2f, v, seed);
                float vv = v + b;
                var p = BandDesign(design, u, vv);
                float glaze = Fbm(u, v, 16, 3, seed + 3);
                // runs of glaze collecting towards the foot
                float drip = SStep(0.12f, 0.02f, v) * (0.5f + 0.5f * Value(u * 40f, 0, 40, seed + 8));
                var c = Mul(p.c, (0.93f + glaze * 0.1f) * (1f - drip * 0.18f));
                col[y * S + x] = c;
                hgt[y * S + x] = p.h * 0.6f + glaze * 0.4f;
            });
            SaveZ(name, S, S, col, hgt, 1.2f);
        }

        static Paint BandDesign(int design, float u, float v)
        {
            float Rep(int n) { float f = u * n; return f - Mathf.Floor(f); }
            bool Line(float v0, float w) => Mathf.Abs(v - v0) < w;
            switch (design)
            {
                case 0: // white ground: cobalt foot and neck, floral medallion frieze on the shoulder
                {
                    if (v < 0.1f || v > 0.8f) return new Paint(CCobalt);
                    if (Line(0.1f, 0.006f) || Line(0.8f, 0.006f) || Line(0.33f, 0.005f) || Line(0.66f, 0.005f)) return new Paint(CMang);
                    if (v > 0.2f && v < 0.3f) return Mathf.Abs(Rep(24) - 0.5f) < 0.18f ? new Paint(CGreen) : new Paint(CWhite, 0);
                    if (v > 0.34f && v < 0.65f)
                    {
                        float fx = (Rep(6) - 0.5f) * 2f, fy = (v - 0.495f) / 0.15f;
                        float rr = Mathf.Sqrt(fx * fx * 0.55f + fy * fy);
                        float ang = Mathf.Atan2(fy, fx);
                        float petal = 0.75f * (0.6f + 0.4f * Mathf.Abs(Mathf.Cos(ang * 3f)));
                        if (Mathf.Abs(rr - petal) < 0.05f) return new Paint(CMang);
                        if (rr < petal) return rr < 0.25f ? new Paint(CYellow) : new Paint(CCobalt);
                        if (Mathf.Abs(fx) > 0.92f && Mathf.Abs(fy) < 0.7f) return new Paint(CGreen);
                        return new Paint(CWhite, 0);
                    }
                    if (v > 0.68f && v < 0.78f) return Mathf.Abs(Rep(18) - 0.5f) < 0.2f && Line(0.73f, 0.025f) ? new Paint(CYellow) : new Paint(CWhite, 0);
                    return new Paint(CWhite, 0);
                }
                case 1: // green and yellow gadroons between manganese rings (glazed ware)
                {
                    if (v < 0.08f) return new Paint(CHoney, 0.4f);
                    if (Line(0.2f, 0.006f) || Line(0.7f, 0.006f) || Line(0.74f, 0.004f)) return new Paint(CMang);
                    if (v > 0.2f && v < 0.7f)
                    {
                        float f = Rep(14); float bulge = Mathf.Sin((v - 0.2f) / 0.5f * Mathf.PI);
                        return Mathf.Abs(f - 0.5f) < 0.22f * (0.6f + 0.4f * bulge) ? new Paint(CGreen) : new Paint(CYellow, 0.5f);
                    }
                    if (v > 0.74f) return new Paint(CGreen);
                    return new Paint(CYellow, 0.5f);
                }
                default: // turquoise ground, cobalt chevrons with white dots, yellow lip
                {
                    if (v > 0.86f) return new Paint(CYellow);
                    if (Line(0.86f, 0.005f) || Line(0.28f, 0.005f) || Line(0.62f, 0.005f)) return new Paint(CMang);
                    if (v > 0.3f && v < 0.6f)
                    {
                        float f = Rep(10); float zig = 0.45f + 0.08f * (Mathf.Abs(f - 0.5f) * 4f - 1f);
                        if (Mathf.Abs(v - zig) < 0.035f) return new Paint(CCobalt);
                        if (Mathf.Abs(v - zig - 0.09f) < 0.012f && Mathf.Abs(Rep(20) - 0.5f) < 0.2f) return new Paint(CWhite);
                    }
                    if (v < 0.12f) return new Paint(CCobalt);
                    return new Paint(CTurq, 0.5f);
                }
            }
        }

        // ================================================================== tiles: one texture = 2x2 tiles of 15 cm
        public static void ZitounaTile(string name, int design, int seed)
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float tu = (u * 2f) % 1f, tv = (v * 2f) % 1f;
                float grout = Mathf.Min(Mathf.Min(tu, 1 - tu), Mathf.Min(tv, 1 - tv));
                float b = Brush(u * 2f, v * 2f, seed) * 0.6f;
                var p = TileDesign(design, tu + b, tv + b);
                float glaze = Fbm(u, v, 16, 4, seed);
                var c = Mul(p.c, 0.92f + glaze * 0.12f);
                float g = SStep(0.0f, 0.012f, grout);
                col[y * S + x] = Color.Lerp(Hex("#9a907c"), c, g);
                hgt[y * S + x] = g * (0.85f + p.h * 0.08f + glaze * 0.05f);
            });
            SaveZ(name, S, S, col, hgt, 6f);
        }

        static Paint TileDesign(int design, float tu, float tv)
        {
            float px = tu - 0.5f, py = tv - 0.5f, r = Mathf.Sqrt(px * px + py * py);
            float cd = Mathf.Min(Mathf.Min(new Vector2(tu, tv).magnitude, new Vector2(1 - tu, tv).magnitude), Mathf.Min(new Vector2(tu, 1 - tv).magnitude, new Vector2(1 - tu, 1 - tv).magnitude));
            switch (design)
            {
                case 0: // eight-pointed star; corner quarter-octagons join into green octagons across four tiles
                {
                    float c45 = 0.7071f;
                    float star = Mathf.Min(Mathf.Max(Mathf.Abs(px), Mathf.Abs(py)), Mathf.Max(Mathf.Abs(px * c45 + py * c45), Mathf.Abs(-px * c45 + py * c45)));
                    float cx = Mathf.Min(tu, 1 - tu), cy = Mathf.Min(tv, 1 - tv);
                    float oct = Mathf.Max(Mathf.Max(cx, cy), (cx + cy) * c45);
                    if (Mathf.Abs(star - 0.3f) < 0.012f || Mathf.Abs(oct - 0.2f) < 0.012f) return new Paint(CMang);
                    if (star < 0.3f) return star < 0.12f ? new Paint(CYellow) : new Paint(CCobalt);
                    if (oct < 0.2f) return oct < 0.09f ? new Paint(CWhite) : new Paint(CGreen);
                    return new Paint(CWhite, 0);
                }
                case 1: // four-petalled flower with turquoise leaves, carnation buds in the corners
                {
                    float ang = Mathf.Atan2(py, px);
                    float petal = 0.26f * (0.45f + 0.55f * Mathf.Abs(Mathf.Cos(ang * 2f)));
                    if (Mathf.Abs(r - petal) < 0.012f && r > 0.06f) return new Paint(CMang);
                    if (r < petal) return r < 0.07f ? new Paint(CYellow) : new Paint(CBlue);
                    float leaf = 0.34f * (0.3f + 0.7f * Mathf.Abs(Mathf.Sin(ang * 2f)));
                    if (r < leaf && Mathf.Abs(Mathf.Sin(ang * 2f)) > 0.8f) return new Paint(CTurq);
                    if (cd < 0.17f) return cd < 0.1f ? new Paint(CYellow) : (cd > 0.155f ? new Paint(CMang) : new Paint(CGreen));
                    return new Paint(CWhite, 0);
                }
                default: // border tile: cobalt edges, green running scroll, yellow dots
                {
                    if (tv < 0.14f || tv > 0.86f) return new Paint(CCobalt);
                    if (Mathf.Abs(tv - 0.14f) < 0.01f || Mathf.Abs(tv - 0.86f) < 0.01f) return new Paint(CMang);
                    float scroll = 0.5f + 0.2f * Mathf.Sin(tu * Mathf.PI * 2f);
                    if (Mathf.Abs(tv - scroll) < 0.035f) return new Paint(CGreen);
                    float dx = ((tu + 0.25f) % 0.5f) - 0.25f, dy = tv - (0.5f - 0.2f * Mathf.Sin((tu) * Mathf.PI * 2f));
                    if (dx * dx + dy * dy < 0.006f) return new Paint(CYellow);
                    return new Paint(CWhite, 0);
                }
            }
        }

        // ================================================================== antique marble slabs (courtyard, 1 texture = 4 m)
        public static void MarbleSlabs()
        {
            const int S = 1024; const float M = 4f;
            var col = new Color[S * S]; var hgt = new float[S * S];
            var rng = new System.Random(5150);
            // rows of irregular height, each split into slabs of irregular length (tiling in both directions)
            var rows = new System.Collections.Generic.List<(float y0, float y1, float[] xs, int seed)>();
            float yy = 0;
            while (yy < M - 0.01f)
            {
                float h = Mathf.Min(M - yy, 0.45f + (float)rng.NextDouble() * 0.5f);
                if (M - (yy + h) < 0.35f) h = M - yy;
                // slab joints cover one period [off, off + M); points before `off` wrap around
                var xs = new System.Collections.Generic.List<float>();
                float off = (float)rng.NextDouble() * 0.6f, xx = off;
                while (xx < M + off - 0.01f) { xs.Add(xx); float l = 0.55f + (float)rng.NextDouble() * 0.9f; if (M + off - (xx + l) < 0.4f) l = M + off - xx; xx += l; }
                xs.Add(M + off);
                rows.Add((yy, yy + h, xs.ToArray(), rng.Next()));
                yy += h;
            }
            Color[] tints = { Hex("#e9e4d8"), Hex("#ddd6c6"), Hex("#e6dcc6"), Hex("#cfcbc2"), Hex("#efe9dc"), Hex("#d8cfbd") };
            ForEach(S, S, (x, y, u, v) =>
            {
                float mx = u * M, my = v * M;
                var row = rows[0];
                foreach (var rw in rows) if (my >= rw.y0 && my < rw.y1) { row = rw; break; }
                if (mx < row.xs[0]) mx += M;
                int k = 0; float x0 = row.xs[0], x1 = row.xs[1];
                for (int i = 0; i < row.xs.Length - 1; i++)
                    if (mx >= row.xs[i] && mx < row.xs[i + 1]) { k = i; x0 = row.xs[i]; x1 = row.xs[i + 1]; break; }
                int sid = (row.seed + k * 7919) & 0x7fffffff;
                float edge = Mathf.Min(Mathf.Min(mx - x0, x1 - mx), Mathf.Min(my - row.y0, row.y1 - my));
                float joint = SStep(0.004f, 0.016f, edge);
                Color baseC = tints[sid % tints.Length];
                // veining: warped sine bands, direction per slab
                float ang = (sid % 360) * Mathf.Deg2Rad;
                float t = (mx * Mathf.Cos(ang) + my * Mathf.Sin(ang)) * 3f + Fbm(u, v, 6, 5, sid % 97) * 6f;
                float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(t)), 14f);
                float cloud = Fbm(u, v, 12, 4, 300 + sid % 31);
                var c = Color.Lerp(baseC, Mul(baseC, 0.78f), cloud * 0.5f);
                c = Color.Lerp(c, Hex("#8d877c"), vein * 0.55f);
                // wear: polished paths and dirt in the joints
                float dirt = Fbm(u, v, 5, 4, 911);
                c = Mul(c, 0.92f + dirt * 0.12f);
                // corners of some slabs are chipped
                float chip = Value(mx * 9f, my * 9f, 36, sid % 53);
                float chipped = edge < 0.03f && chip > 0.8f ? 1f : 0f;
                col[y * S + x] = Color.Lerp(Hex("#6c6458"), c, joint * (1f - chipped * 0.6f));
                hgt[y * S + x] = joint * (0.9f - chipped * 0.3f) + cloud * 0.04f;
            });
            SaveZ("T_MarbleSlabs", S, S, col, hgt, 5f);
        }

        // ================================================================== reed mats (prayer hall floor), 1 texture = 2 m
        public static void HasiraMat()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            Color straw = Hex("#c9ad74"), strawDark = Hex("#9b7f4c");
            ForEach(S, S, (x, y, u, v) =>
            {
                float reed = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 320f));
                float binder = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 24f)) > 0.97f ? 1f : 0f;
                float n = Fbm(u, v, 16, 4, 77);
                Color c = Color.Lerp(strawDark, straw, 0.4f + reed * 0.5f + n * 0.2f);
                // sober coloured bands woven into the mat
                float band = (v * 4f) % 1f;
                if (band > 0.46f && band < 0.5f) c = Color.Lerp(c, Hex("#7a2a22"), 0.75f);
                if (band > 0.52f && band < 0.535f) c = Color.Lerp(c, Hex("#2f4a3a"), 0.75f);
                c = Color.Lerp(c, strawDark * 0.8f, binder * 0.7f);
                col[y * S + x] = c;
                hgt[y * S + x] = reed * 0.7f - binder * 0.3f + n * 0.2f;
            });
            SaveZ("T_HasiraMat", S, S, col, hgt, 3f);
        }

        // ================================================================== engraved brass tray (planar UVs)
        public static void EngravedBrass()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            Color brass = Hex("#c9a253");
            ForEach(S, S, (x, y, u, v) =>
            {
                float px = u - 0.5f, py = v - 0.5f, r = Mathf.Sqrt(px * px + py * py), a = Mathf.Atan2(py, px);
                float groove = 0;
                foreach (var rr in new[] { 0.44f, 0.41f, 0.3f, 0.27f, 0.12f }) groove = Mathf.Max(groove, 1f - SStep(0.0f, 0.004f, Mathf.Abs(r - rr)));
                // lobed arabesque band between 0.3 and 0.41
                float lobe = 0.355f + 0.04f * Mathf.Cos(a * 12f);
                if (r > 0.3f && r < 0.41f) groove = Mathf.Max(groove, 1f - SStep(0.0f, 0.004f, Mathf.Abs(r - lobe)));
                // eight-point star in the centre
                float c45 = 0.7071f;
                float star = Mathf.Min(Mathf.Max(Mathf.Abs(px), Mathf.Abs(py)), Mathf.Max(Mathf.Abs(px * c45 + py * c45), Mathf.Abs(-px * c45 + py * c45)));
                groove = Mathf.Max(groove, 1f - SStep(0.0f, 0.004f, Mathf.Abs(star - 0.16f)));
                // dotted punch work
                float dots = (r > 0.12f && r < 0.27f && Mathf.Abs(((a / (Mathf.PI * 2f) * 48f) % 1f) - 0.5f) < 0.1f && Mathf.Abs(r - 0.2f) < 0.008f) ? 1 : 0;
                groove = Mathf.Max(groove, dots);
                float ham = Voronoi(u, v, 30, 30, 404).f1;
                var c = Mul(brass, 0.9f + ham * 0.15f);
                col[y * S + x] = Color.Lerp(c, Hex("#4a3a1e"), groove * 0.7f);
                hgt[y * S + x] = 1f - groove * 0.6f + ham * 0.1f;
            });
            SaveZ("T_EngravedBrass", S, S, col, hgt, 4f, true);
        }

        // ================================================================== flat-woven mergoum (applied 0..1 over the whole carpet)
        public static void Mergoum(string name, Color ground, Color a, Color b, Color c, int seed)
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                Color cc = ground;
                float bx = Mathf.Min(u, 1 - u), by = Mathf.Min(v, 1 - v), border = Mathf.Min(bx, by);
                if (border < 0.03f) cc = a;
                else if (border < 0.09f)
                {
                    float t = (bx < by ? v : u) * 18f; float zig = Mathf.Abs((t % 1f) - 0.5f) * 2f;
                    cc = Mathf.Abs((border - 0.03f) / 0.06f - zig) < 0.25f ? b : c;
                }
                else if (border < 0.1f) cc = a;
                else
                {
                    // three stacked lozenges with hooked outlines
                    float fy = (v - 0.1f) / 0.8f * 3f; int cell = Mathf.FloorToInt(fy); float ly = fy - cell - 0.5f, lx = (u - 0.5f) / 0.8f * 1.25f;
                    float d = Mathf.Abs(lx) * 1.4f + Mathf.Abs(ly);
                    if (d < 0.48f) cc = a;
                    if (d < 0.40f) cc = c;
                    if (d < 0.30f) cc = b;
                    if (d < 0.12f) cc = c;
                    float hook = Mathf.Abs(d - 0.44f) < 0.02f && Mathf.Abs(Mathf.Sin((lx + ly) * 40f)) > 0.6f ? 1 : 0;
                    if (hook > 0) cc = ground;
                    if (d > 0.5f && Mathf.Abs(((u * 10f) % 1f) - 0.5f) < 0.08f && Mathf.Abs(((v * 14f) % 1f) - 0.5f) < 0.08f) cc = b;
                }
                float weave = (Mathf.Sin(x * 1.7f) * 0.5f + 0.5f) * (Mathf.Sin(y * 0.9f) * 0.5f + 0.5f);
                float n = Fbm(u, v, 8, 4, seed);
                col[y * S + x] = Mul(cc, 0.82f + weave * 0.12f + n * 0.12f);
                hgt[y * S + x] = weave * 0.5f + n * 0.5f;
            });
            SaveZ(name, S, S, col, hgt, 2f, true);
        }

        public static void GenerateZitouna()
        {
            for (int i = 0; i < 6; i++) CeramicPlate($"T_Cer_Plate_{(char)('A' + i)}", i, 600 + i * 13);
            for (int i = 0; i < 3; i++) CeramicBands($"T_Cer_Band_{(char)('A' + i)}", i, 700 + i * 17);
            ZitounaTile("T_Tile_Star", 0, 801); ZitounaTile("T_Tile_Floral", 1, 802); ZitounaTile("T_Tile_Border", 2, 803);
            MarbleSlabs(); HasiraMat(); EngravedBrass();
            Mergoum("T_Mergoum_Red", Hex("#8f2a20"), Hex("#1f1a18"), Hex("#e8dcc2"), Hex("#c98a35"), 901);
            Mergoum("T_Mergoum_Indigo", Hex("#263a5e"), Hex("#e2d4b4"), Hex("#a8352b"), Hex("#d4a24a"), 902);
        }
    }
}

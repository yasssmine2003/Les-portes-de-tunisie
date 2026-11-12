using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Milestone 3 texture set: aged materials for doors and architecture (painted planks over visible grain,
    /// natural aged wood, limestone blocks, aged lime plaster, paving, flagstones, grime/run-off decals,
    /// broken-plaster patches, aged brass / bronze / iron with metallic-smoothness maps, workshop sign).
    /// </summary>
    public static partial class ProceduralTextures
    {
        // ------------------------------------------------------------------ shared wood helpers
        /// <summary>Plank layout of a 1 m tile: irregular widths, wrapped so the tile repeats.</summary>
        static float[] PlankEdges(int seed, int count)
        {
            var w = new float[count]; float sum = 0;
            for (int i = 0; i < count; i++) { w[i] = 0.75f + Hash01(i, 0, seed) * 0.6f; sum += w[i]; }
            var e = new float[count + 1]; float acc = 0;
            for (int i = 0; i < count; i++) { e[i] = acc / sum; acc += w[i]; }
            e[count] = 1f; return e;
        }

        static int PlankAt(float[] edges, float u, out float fu, out float edgeDist)
        {
            int i = 0; while (i < edges.Length - 2 && u >= edges[i + 1]) i++;
            float a = edges[i], b = edges[i + 1];
            fu = (u - a) / (b - a); edgeDist = Mathf.Min(u - a, b - u);
            return i;
        }

        /// <summary>Grain intensity 0..1 running along V (vertical planks). Tileable.</summary>
        static float Grain(float u, float v, int plank, int seed)
        {
            float warp = Fbm(u, v, 2, 3, seed + plank * 17) * 2.2f + Fbm(u, v, 8, 3, seed + 3) * 0.25f;
            float rings = Mathf.Abs(Mathf.Sin((u * 90f + warp + plank * 3.1f) * Mathf.PI));
            rings = Mathf.Pow(rings, 0.35f);
            float fine = Value(u * 400f, v * 6f, 400, seed + 5 + plank);
            return Mathf.Clamp01(rings * 0.7f + fine * 0.3f);
        }

        /// <summary>
        /// Painted door planks (1 m tile, near-white paint tinted by the material): brush streaks along the planks,
        /// grain telegraphing through the paint, paint worn off along plank joints and in a few patches.
        /// </summary>
        public static void PaintedPlanks()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            var edges = PlankEdges(401, 6);
            ForEach(S, S, (x, y, u, v) =>
            {
                int p = PlankAt(edges, u, out float fu, out float ed);
                float gap = SStep(0.0f, 0.006f, ed);
                float g = Grain(u, v, p, 410);
                float brush = Fbm(u * 1f, v, 64, 3, 420 + p) * 0.5f + Fbm(u, v, 8, 3, 421) * 0.5f;
                float wear = Fbm(u, v, 12, 5, 430);
                float edgeWear = 1f - SStep(0.002f, 0.012f, ed);          // joints rub first
                float chipped = SStep(0.735f, 0.75f, wear + edgeWear * 0.12f);   // paint lost only in a few worn spots
                Color wood = Color.Lerp(Hex("#3f2b1d"), Hex("#7b5a3c"), g) * (0.85f + Hash01(p, 1, 3) * 0.3f);
                Color primer = Hex("#c9bba0");
                Color paint = new Color(0.94f, 0.93f, 0.9f) * (0.9f + brush * 0.12f - (1 - g) * 0.04f);
                float primerShow = SStep(0.66f, 0.72f, wear + edgeWear * 0.12f) * (1 - chipped);
                Color c = Color.Lerp(paint, primer, primerShow * 0.7f);
                c = Color.Lerp(c, wood, chipped);
                c = Color.Lerp(Mul(c, 0.35f), c, gap);
                col[y * S + x] = c;
                hgt[y * S + x] = gap * (0.55f + g * 0.03f + brush * 0.04f + (1 - chipped) * 0.1f);
            });
            Save("T_DoorPlanks", S, S, col, hgt, 4f);
        }

        /// <summary>Natural aged wood: irregular planks, grain, knots, weathered grey edges, drying cracks.</summary>
        public static void WoodAged()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            var edges = PlankEdges(501, 5);
            ForEach(S, S, (x, y, u, v) =>
            {
                int p = PlankAt(edges, u, out float fu, out float ed);
                float gap = SStep(0.0f, 0.007f, ed);
                // knots: one or two per plank
                float knot = 0;
                for (int k = 0; k < 2; k++)
                {
                    float kx = Mathf.Lerp(edges[p], edges[p + 1], 0.3f + Hash01(p, k, 7) * 0.4f), ky = Hash01(p, k, 8);
                    float dx = (u - kx) * 6f, dy = Mathf.DeltaAngle(0, (v - ky) * 360f) / 360f * 2.2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    knot = Mathf.Max(knot, Mathf.Exp(-d * d * 900f));
                }
                float g = Grain(u + knot * 0.01f, v, p, 510);
                float weather = Fbm(u, v, 6, 4, 520);
                float crack = 1f - SStep(0.0f, 0.015f, Mathf.Abs(Fbm(u * 1f, v, 32, 2, 530 + p) - 0.5f)) * 1f;
                crack *= SStep(0.6f, 0.7f, Fbm(u, v, 4, 3, 540 + p));
                Color dark = Hex("#2c2016"), mid = Hex("#5a4230"), light = Hex("#8a6b4c");
                Color c = Color.Lerp(dark, Color.Lerp(mid, light, g), 0.35f + g * 0.65f);
                c *= 0.82f + Hash01(p, 2, 9) * 0.32f;
                c = Color.Lerp(c, Hex("#7d776c"), SStep(0.55f, 0.85f, weather) * 0.45f);   // silvering
                c = Color.Lerp(c, dark, knot * 0.8f + crack * 0.7f);
                c = Color.Lerp(Mul(c, 0.3f), c, gap);
                col[y * S + x] = c;
                hgt[y * S + x] = gap * (0.6f + g * 0.25f - crack * 0.3f + knot * 0.1f);
            });
            Save("T_WoodAged", S, S, col, hgt, 5f);
        }

        /// <summary>Limestone surface for cut blocks (tinted pale or grey kadhal by the material). 1 m tile.</summary>
        public static void Limestone()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float n = Fbm(u, v, 6, 6, 610);
                float tool = Fbm(u, v, 48, 2, 611);                       // chisel dressing
                var pit = Voronoi(u, v, 90, 90, 612, 0.9f);
                float pits = (1f - SStep(0.03f, 0.12f, pit.f1)) * (Hash01((int)(pit.id & 0xffff), 1, 3) > 0.9f ? 0.6f : 0f);
                float fossil = Value(u * 220, v * 220, 220, 613) > 0.93f ? 0.5f : 0f;
                float stain = SStep(0.58f, 0.8f, Fbm(u, v, 3, 4, 614));
                float b = 0.86f + (n - 0.5f) * 0.18f + (tool - 0.5f) * 0.05f - pits * 0.18f - fossil * 0.05f - stain * 0.1f;
                col[y * S + x] = new Color(b, b * 0.975f, b * 0.93f);
                hgt[y * S + x] = n * 0.4f + tool * 0.25f - pits * 0.35f;
            });
            Save("T_Limestone", S, S, col, hgt, 5f);
        }

        /// <summary>Aged lime plaster (neutral, tinted per facade): trowel lumps, older wash, rain run-off, hairline cracks.</summary>
        public static void PlasterAged()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                float mott = Fbm(u, v, 4, 5, 11);
                float trowel = Fbm(u, v, 10, 4, 23);
                float grain = Value(u * 512, v * 512, 512, 5);
                float older = SStep(0.6f, 0.72f, Fbm(u, v, 3, 4, 41));
                float runoff = Fbm(u * 1f, v * 0.25f, 24, 3, 44);            // vertical streaks
                runoff = SStep(0.55f, 0.75f, Fbm(u, v * 0.125f, 20, 2, 45)) * runoff;
                var cr = Voronoi(u, v, 7, 7, 47, 0.95f);
                float crackLine = 1f - SStep(0.004f, 0.012f, cr.f2 - cr.f1);
                float crackMask = SStep(0.7f, 0.76f, Fbm(u, v, 5, 3, 48)) * 0.6f;
                float crack = crackLine * crackMask;
                float b = 0.91f + (mott - 0.5f) * 0.14f + (grain - 0.5f) * 0.04f - runoff * 0.12f;
                Color c = new Color(b, b * 0.985f, b * 0.95f);
                c = Color.Lerp(c, Mul(Hex("#d8c19c"), b + 0.03f), older * 0.4f);
                c = Color.Lerp(c, Mul(c, 0.78f), crack);
                col[y * S + x] = c;
                hgt[y * S + x] = mott * 0.55f + trowel * 0.35f + grain * 0.05f - older * 0.06f - crack * 0.25f;
            });
            Save("T_Plaster", S, S, col, hgt, 4f);
        }

        /// <summary>Medina paving: irregular worn limestone setts of varied size, sandy joints with grit. 1 tile = 3 m.</summary>
        public static void CobbleV2()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            Color[] stones = { Hex("#aa9e88"), Hex("#968c7a"), Hex("#b7ab93"), Hex("#a09682"), Hex("#8b8576"), Hex("#bba98b"), Hex("#9f9178") };
            ForEach(S, S, (x, y, u, v) =>
            {
                var c = Voronoi(u, v, 13, 10, 101, 0.85f);
                float edge = c.f2 - c.f1;
                float stone = SStep(0.02f, 0.075f, edge + (Fbm(u, v, 32, 3, 150) - 0.5f) * 0.04f);
                Color sc = stones[c.id % stones.Length];
                float n = Fbm(u, v, 32, 4, 202);
                float macro = Fbm(u, v, 3, 3, 303);
                float dome = Mathf.Sqrt(Mathf.Clamp01(edge * 4.5f));
                sc = Mul(sc, 0.8f + n * 0.25f + dome * 0.08f);
                sc = Color.Lerp(sc, Hex("#cdbfa3"), SStep(0.55f, 0.8f, macro) * dome * 0.35f);   // polished by feet
                float chip = SStep(0.75f, 0.8f, Fbm(u, v, 24, 3, 250)) * (1 - dome);
                sc = Color.Lerp(sc, Mul(sc, 0.7f), chip);
                float grit = Value(u * 300, v * 300, 300, 404);
                Color m = Color.Lerp(Hex("#6e624f"), Hex("#9a8b72"), grit);
                col[y * S + x] = Color.Lerp(m, sc, stone);
                hgt[y * S + x] = stone * (0.45f + dome * 0.45f + n * 0.1f - chip * 0.2f) + grit * 0.05f;
            });
            Save("T_Cobble", S, S, col, hgt, 8f);
        }

        /// <summary>Rectangular limestone flagstones in courses (the small square). 1 tile = 3 m.</summary>
        public static void Flagstone()
        {
            const int S = 1024; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                int rows = 6; float rv = v * rows; int row = Mathf.FloorToInt(rv); float fv = rv - row;
                int cols = 3 + (row % 3 == 0 ? 1 : 0);
                float off = Hash01(row, 0, 71);
                float cu = (u + off) * cols; int blk = Mathf.FloorToInt(cu); float fu = cu - blk;
                float joint = Mathf.Min(Mathf.Min(fu, 1 - fu) / cols * 3f, Mathf.Min(fv, 1 - fv) / rows * 6f);
                float j = SStep(0.004f, 0.02f, joint + (Fbm(u, v, 24, 2, 72) - 0.5f) * 0.006f);
                float tone = Hash01(blk % cols, row, 73);
                float n = Fbm(u, v, 12, 5, 74);
                float worn = Fbm(u, v, 3, 3, 75);
                float b = 0.62f + tone * 0.14f + (n - 0.5f) * 0.12f + SStep(0.5f, 0.8f, worn) * 0.06f;
                Color sc = new Color(b, b * 0.96f, b * 0.88f);
                col[y * S + x] = Color.Lerp(Hex("#5e5444"), sc, j);
                hgt[y * S + x] = j * (0.8f + n * 0.2f) - (1 - j) * 0.1f;
            });
            Save("T_Flagstone", S, S, col, hgt, 6f);
        }

        /// <summary>Rising grime at the foot of walls: dark at the bottom, ragged fading edge (alpha decal, tiles in X).</summary>
        public static void Grime()
        {
            const int W = 512, H = 256; var col = new Color[W * H];
            ForEach(W, H, (x, y, u, v) =>
            {
                float n = Fbm(u, v, 8, 5, 701);
                float splash = Fbm(u, v, 24, 3, 702);
                float a = Mathf.Pow(Mathf.Clamp01(1f - v + (n - 0.5f) * 0.45f), 1.8f) * (0.65f + splash * 0.35f);
                col[y * W + x] = new Color(0.22f + n * 0.06f, 0.17f + n * 0.04f, 0.11f, Mathf.Clamp01(a));
            });
            MedinaAssetUtil.SaveTexture(Folder, "T_Grime", W, H, col, MedinaAssetUtil.TexKind.AlbedoAlpha);
        }

        /// <summary>Vertical rain run-off streak (under sills, spouts and cornices). Alpha decal.</summary>
        public static void Streak()
        {
            const int W = 128, H = 512; var col = new Color[W * H];
            ForEach(W, H, (x, y, u, v) =>
            {
                float lines = Fbm(u, v * 0.2f, 16, 3, 711);
                float centre = 1f - Mathf.Abs(u - 0.5f) * 2f;
                float a = SStep(0.35f, 0.9f, lines) * Mathf.Pow(centre, 1.5f) * Mathf.Pow(v, 0.6f) * SStep(0f, 0.15f, 1f - v);
                col[y * W + x] = new Color(0.25f, 0.21f, 0.16f, a * 0.8f);
            });
            MedinaAssetUtil.SaveTexture(Folder, "T_Streak", W, H, col, MedinaAssetUtil.TexKind.AlbedoAlpha, true);
        }

        /// <summary>Patch where the plaster has fallen off, exposing rubble masonry. Alpha decal + normal.</summary>
        public static void PlasterPatch()
        {
            const int S = 512; var col = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f);
                float r = p.magnitude * 2f;
                float shape = 1f - r + (Fbm(u, v, 6, 5, 801) - 0.5f) * 0.9f;
                float inside = SStep(0.0f, 0.04f, shape);
                float rim = SStep(0.0f, 0.04f, shape) * (1f - SStep(0.04f, 0.12f, shape));
                var vc = Voronoi(u, v, 9, 9, 802, 0.9f);
                float stone = SStep(0.03f, 0.1f, vc.f2 - vc.f1);
                Color sc = Color.Lerp(Hex("#8d8270"), Hex("#b3a68e"), Hash01((int)(vc.id & 0xffff), 0, 1)) * (0.85f + Fbm(u, v, 16, 3, 803) * 0.25f);
                Color mortar = Hex("#9b8e78");
                Color c = Color.Lerp(mortar, sc, stone);
                c = Color.Lerp(c, Hex("#e6dcc8"), rim * 0.8f);
                c.a = inside;
                col[y * S + x] = c;
                hgt[y * S + x] = inside * (stone * 0.6f - 0.4f) + rim * 0.5f;
            });
            Save("T_PlasterPatch", S, S, col, hgt, 6f, true, true, false);
        }

        /// <summary>Aged metal: albedo + metallic/smoothness map (R = metallic, A = smoothness).
        /// Clean metal on raised areas, dark patina / rust in hollows.</summary>
        public static void AgedMetal(string name, Color clean, Color patina, float cleanSmooth, float patinaAmount, int seed)
        {
            const int S = 512; var col = new Color[S * S]; var ms = new Color[S * S]; var hgt = new float[S * S];
            ForEach(S, S, (x, y, u, v) =>
            {
                var c = Voronoi(u, v, 14, 14, seed, 0.9f);
                float hammer = 1f - Mathf.Clamp01(c.f1 * 1.5f); hammer *= hammer;
                float n = Fbm(u, v, 8, 5, seed + 1);
                float p = SStep(1f - patinaAmount - 0.08f, 1f - patinaAmount + 0.08f, Fbm(u, v, 6, 5, seed + 2) * 0.7f + (1 - hammer) * 0.3f);
                Color a = Color.Lerp(Mul(clean, 0.9f + n * 0.2f), Mul(patina, 0.8f + n * 0.3f), p);
                col[y * S + x] = a;
                float metal = Mathf.Lerp(1f, 0.25f, p);
                float smooth = Mathf.Lerp(cleanSmooth, 0.25f, p) * (0.9f + hammer * 0.1f);
                ms[y * S + x] = new Color(metal, 0, 0, smooth);
                hgt[y * S + x] = hammer * 0.6f + n * 0.4f - p * 0.15f;
            });
            Save(name, S, S, col, hgt, 3f);
            MedinaAssetUtil.SaveTexture(Folder, name + "_MS", S, S, ms, MedinaAssetUtil.TexKind.Linear);
        }

        /// <summary>Painted wooden trade sign of a coppersmith: a ewer and a tray in copper paint, dotted border.
        /// (A pictogram rather than text, as artisans' signs could be read by everyone.)</summary>
        public static void SignCoppersmith()
        {
            const int W = 512, H = 256; var col = new Color[W * H];
            ForEach(W, H, (x, y, u, v) =>
            {
                float g = Grain(u, v * 0.5f, 0, 901);
                Color board = Color.Lerp(Hex("#c9a46a"), Hex("#e1c28c"), g * 0.6f) * (0.9f + Fbm(u, v, 8, 3, 902) * 0.15f);
                float ax = (u - 0.5f) * 2f, ay = (v - 0.5f) * 2f;
                Color c = board;
                // border band + dots
                float bx = Mathf.Min(u, 1 - u) * W, by = Mathf.Min(v, 1 - v) * H;
                float border = Mathf.Min(bx, by);
                if (border < 14) c = Hex("#2f5d55");
                if (border > 20 && border < 24) c = Hex("#7a3a22");
                // ewer (ibrik) silhouette left of centre
                Vector2 e = new Vector2((u - 0.38f) * W / H, v - 0.45f);
                float body = new Vector2(e.x, e.y * 1.2f).magnitude;
                bool ewer = body < 0.2f || (Mathf.Abs(e.x) < 0.05f && e.y > 0.1f && e.y < 0.33f) || (Mathf.Abs(e.x) < 0.09f && e.y > 0.31f && e.y < 0.35f)
                            || (e.x > 0.15f && e.x < 0.32f && Mathf.Abs(e.y - (0.05f + (e.x - 0.15f) * 1.0f)) < 0.025f)
                            || (Mathf.Abs(e.x) < 0.12f && e.y < -0.2f && e.y > -0.25f);
                // tray right of centre
                Vector2 t = new Vector2((u - 0.68f) * W / H, v - 0.48f);
                float tr = t.magnitude;
                bool tray = tr < 0.24f && tr > 0.04f && !(tr > 0.17f && tr < 0.19f);
                if (ewer || tray) c = Color.Lerp(Hex("#a8532f"), Hex("#d9874f"), Mathf.Clamp01(0.5f - e.x * 1.5f + (tray ? t.y : 0)));
                if (tray && tr < 0.08f) c = Hex("#7a3a22");
                float wear = SStep(0.66f, 0.7f, Fbm(u, v, 10, 4, 903));
                c = Color.Lerp(c, board * 0.9f, wear * 0.7f);
                col[y * W + x] = c;
            });
            MedinaAssetUtil.SaveTexture(Folder, "T_Sign_Coppersmith", W, H, col, MedinaAssetUtil.TexKind.Albedo, true);
        }

        public static void GenerateArchitecture()
        {
            PaintedPlanks(); WoodAged(); Limestone(); Flagstone();
            Grime(); Streak(); PlasterPatch();
            AgedMetal("T_Brass", Hex("#c8a25a"), Hex("#4e4532"), 0.78f, 0.35f, 1001);
            AgedMetal("T_Bronze", Hex("#9c6a3e"), Hex("#3b4a3c"), 0.65f, 0.45f, 1002);
            AgedMetal("T_Iron", Hex("#2d2b29"), Hex("#5a3622"), 0.5f, 0.3f, 1003);
            SignCoppersmith();
        }
    }
}

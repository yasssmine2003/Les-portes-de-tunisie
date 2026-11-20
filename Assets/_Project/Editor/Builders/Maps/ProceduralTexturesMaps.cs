using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Phase 2 : cartes et pictogrammes dessinés en code, à l'encre et à l'aquarelle.
    /// La carte de la Tunisie et l'encart du golfe de Tunis sont tracés à partir de coordonnées géographiques réelles
    /// (côte, frontières, îles, chott, Dorsale, Medjerda), simplifiées comme sur une carte ancienne :
    /// projection équirectangulaire corrigée de la latitude, mêmes emprises que MapConfig (pour placer les lieux au bon endroit).
    /// </summary>
    public static partial class ProceduralTextures
    {
        public const string MapFolder = "Assets/_Project/UI/Textures/Maps";

        // ---- emprises (identiques à MapConfig)
        public static readonly Rect CountryBounds = new(7.2f, 30.0f, 4.8f, 7.6f);
        public static readonly Rect GulfBounds = new(10.05f, 36.68f, 0.42f, 0.32f);

        // ---- Tunisie : côte (du nord-ouest à la frontière libyenne), puis frontière terrestre (lat, lon)
        static readonly Vector2[] TunisiaCoast =
        {
            G(36.94f, 8.60f), G(36.95f, 8.75f), G(37.03f, 9.05f), G(37.24f, 9.20f), G(37.28f, 9.65f), G(37.33f, 9.86f), G(37.20f, 10.05f),
            G(37.18f, 10.22f), G(37.05f, 10.24f), G(36.96f, 10.20f), G(36.88f, 10.35f), G(36.80f, 10.30f), G(36.74f, 10.35f), G(36.73f, 10.45f),
            G(36.78f, 10.56f), G(36.95f, 10.82f), G(37.08f, 11.04f), G(36.85f, 11.11f), G(36.62f, 10.95f), G(36.45f, 10.74f), G(36.40f, 10.62f),
            G(36.20f, 10.48f), G(35.95f, 10.55f), G(35.83f, 10.64f), G(35.77f, 10.83f), G(35.60f, 10.98f), G(35.50f, 11.07f), G(35.24f, 11.11f),
            G(34.95f, 11.00f), G(34.74f, 10.77f), G(34.50f, 10.55f), G(34.29f, 10.07f), G(34.05f, 10.02f), G(33.88f, 10.10f), G(33.70f, 10.45f),
            G(33.62f, 10.70f), G(33.50f, 11.11f), G(33.30f, 11.30f), G(33.17f, 11.56f),
        };
        static readonly Vector2[] TunisiaLandBorder =
        {
            G(32.70f, 11.45f), G(32.40f, 11.15f), G(32.00f, 10.75f), G(31.50f, 10.25f), G(30.80f, 10.00f), G(30.24f, 9.55f), G(30.90f, 9.15f),
            G(31.60f, 8.80f), G(32.30f, 8.30f), G(33.10f, 7.75f), G(33.90f, 7.52f), G(34.20f, 7.85f), G(34.65f, 8.25f), G(35.25f, 8.33f),
            G(35.85f, 8.32f), G(36.45f, 8.22f),
        };

        // ---- golfe de Tunis : la terre (ouest et sud), la mer au nord-est (lat, lon)
        static readonly Vector2[] GulfLand =
        {
            G(37.05f, 10.00f), G(37.05f, 10.15f), G(36.96f, 10.20f), G(36.93f, 10.27f), G(36.905f, 10.29f), G(36.885f, 10.325f), G(36.875f, 10.355f),
            G(36.862f, 10.352f), G(36.852f, 10.333f), G(36.835f, 10.322f), G(36.815f, 10.312f), G(36.803f, 10.306f), G(36.79f, 10.30f), G(36.76f, 10.31f),
            G(36.735f, 10.34f), G(36.72f, 10.40f), G(36.73f, 10.50f), G(36.60f, 10.50f), G(36.60f, 10.00f),
        };

        /// <summary>Point géographique (latitude, longitude).</summary>
        static Vector2 G(float lat, float lon) => new(lat, lon);

        // ------------------------------------------------------------------ géométrie
        static Vector2 Px(Vector2 latLon, Rect b, int w, int h) => new((latLon.y - b.x) / b.width * w, (latLon.x - b.y) / b.height * h);

        static bool Inside(Vector2 p, List<Vector2> poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }

        static float SegDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        static float PolylineDistance(Vector2 p, List<Vector2> line, bool closed = false)
        {
            float d = float.MaxValue;
            int n = closed ? line.Count : line.Count - 1;
            for (int i = 0; i < n; i++) d = Mathf.Min(d, SegDistance(p, line[i], line[(i + 1) % line.Count]));
            return d;
        }

        static float EllipseValue(Vector2 p, Vector2 c, float rx, float ry) { var d = p - c; return Mathf.Sqrt(d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry)); }

        static Color Mix(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t)); }

        static readonly Color MapInk = new(0.2f, 0.12f, 0.07f), MapSea = new(0.66f, 0.78f, 0.74f), MapLand = new(0.89f, 0.81f, 0.63f), MapOther = new(0.86f, 0.82f, 0.73f), MapSalt = new(0.93f, 0.91f, 0.86f), MapRiver = new(0.32f, 0.47f, 0.52f);

        /// <summary>Rose des vents : quatre grandes pointes, quatre petites, chacune moitié encre moitié papier.</summary>
        static float CompassInk(Vector2 p, Vector2 c, float R, out bool dark)
        {
            dark = false;
            Vector2 d = p - c; float r = d.magnitude;
            if (Mathf.Abs(r - R * 1.02f) < 1.2f || Mathf.Abs(r - R * 0.95f) < 0.8f) { dark = true; return 1f; }
            float a = Mathf.Atan2(d.y, d.x);
            for (int k = 0; k < 8; k++)
            {
                float ak = k * Mathf.PI / 4f, len = k % 2 == 0 ? R : R * 0.62f, wid = k % 2 == 0 ? R * 0.16f : R * 0.12f;
                Vector2 dir = new(Mathf.Cos(ak), Mathf.Sin(ak)), side = new(-dir.y, dir.x);
                float along = Vector2.Dot(d, dir), across = Vector2.Dot(d, side);
                if (along < 0 || along > len) continue;
                float half = wid * (1f - along / len);
                if (Mathf.Abs(across) <= half)
                {
                    bool edge = Mathf.Abs(Mathf.Abs(across) - half) < 0.9f || along > len - 1.2f;
                    dark = edge || across > 0;
                    return 1f;
                }
            }
            return 0f;
        }

        // ------------------------------------------------------------------ la Tunisie
        public static Sprite MapTunisia()
        {
            const int W = 536, H = 1024;
            var b = CountryBounds;
            var land = new List<Vector2>(); foreach (var q in TunisiaCoast) land.Add(Px(q, b, W, H)); foreach (var q in TunisiaLandBorder) land.Add(Px(q, b, W, H));
            var coast = new List<Vector2>(); foreach (var q in TunisiaCoast) coast.Add(Px(q, b, W, H));
            var border = new List<Vector2> { Px(TunisiaCoast[^1], b, W, H) }; foreach (var q in TunisiaLandBorder) border.Add(Px(q, b, W, H)); border.Add(Px(TunisiaCoast[0], b, W, H));
            // pays voisins (Algérie, Libye) : tout ce qui est à l'ouest et au sud de la frontière
            var other = new List<Vector2> { Px(G(36.94f, 8.60f), b, W, H), Px(G(36.92f, 7.0f), b, W, H), Px(G(29.8f, 7.0f), b, W, H), Px(G(29.8f, 12.2f), b, W, H), Px(G(32.85f, 12.2f), b, W, H), Px(G(33.17f, 11.56f), b, W, H) };
            for (int i = TunisiaLandBorder.Length - 1; i >= 0; i--) other.Add(Px(TunisiaLandBorder[i], b, W, H));
            Vector2 djerba = Px(G(33.80f, 10.88f), b, W, H), kerk = Px(G(34.70f, 11.22f), b, W, H), chott = Px(G(33.75f, 8.45f), b, W, H);
            float djRx = 0.19f / b.width * W, djRy = 0.13f / b.height * H, kRx = 0.16f / b.width * W, kRy = 0.07f / b.height * H, chRx = 0.7f / b.width * W, chRy = 0.17f / b.height * H;
            var river = new List<Vector2>(); // la Medjerda, de l'Algérie au golfe de Tunis
            foreach (var q in new[] { G(36.35f, 8.30f), G(36.48f, 8.75f), G(36.52f, 9.10f), G(36.62f, 9.45f), G(36.72f, 9.80f), G(36.88f, 9.95f), G(37.02f, 10.10f), G(37.10f, 10.21f) }) river.Add(Px(q, b, W, H));
            var ridge = new List<Vector2>(); // la Dorsale, du sud-ouest au cap Bon
            for (int i = 0; i < 10; i++) ridge.Add(Px(Vector2.Lerp(G(35.15f, 8.55f), G(36.45f, 10.25f), i / 9f), b, W, H));
            Vector2 rose = Px(G(36.55f, 11.62f), b, W, H);

            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float n = Fbm(x / (float)W * 2.2f, y / (float)H * 4f, 5, 4, 41);
                    bool isLand = Inside(p, land) || EllipseValue(p, djerba, djRx, djRy) < 1f || EllipseValue(p, kerk, kRx, kRy) < 1f;
                    bool isOther = !isLand && Inside(p, other);
                    float dc = Mathf.Min(PolylineDistance(p, coast), Mathf.Min(Mathf.Abs(EllipseValue(p, djerba, djRx, djRy) - 1f) * djRy, Mathf.Abs(EllipseValue(p, kerk, kRx, kRy) - 1f) * kRy));
                    Color c;
                    if (isLand)
                    {
                        c = MapLand * (0.92f + 0.12f * n);
                        float ch = EllipseValue(p, chott, chRx, chRy);
                        if (ch < 1f) c = Mix(c, MapSalt, 0.75f * (1 - ch * ch));
                        if (Mathf.Abs(ch - 1f) * chRy < 0.8f) c = Mix(c, MapInk, 0.45f);
                    }
                    else if (isOther) c = MapOther * (0.94f + 0.08f * n);
                    else
                    {
                        c = MapSea * (0.9f + 0.14f * n);
                        // hachures côtières à l'ancienne : lignes parallèles à la côte
                        if (dc < 28f && dc > 3f && Mathf.Repeat(dc, 5.5f) < 0.9f) c = Mix(c, MapInk, 0.28f * (1f - dc / 28f));
                    }
                    // encre : côte, frontière (pointillés), Medjerda, Dorsale
                    if (dc < 1.7f && !isOther) c = Mix(c, MapInk, 0.9f);
                    float db = PolylineDistance(p, border);
                    if (db < 1.3f && Mathf.Repeat((p.x + p.y) * 0.18f, 2f) < 1.2f) c = Mix(c, MapInk, 0.75f);
                    if (isLand && PolylineDistance(p, river) < 1.1f) c = Mix(c, MapRiver, 0.85f);
                    if (isLand)
                        foreach (var m in ridge)
                        {
                            Vector2 d = p - m; // petits monts en chevron
                            if (d.y > -2 && d.y < 7 && Mathf.Abs(Mathf.Abs(d.x) - (7 - d.y) * 0.8f) < 0.9f) c = Mix(c, MapInk, 0.7f);
                        }
                    if (CompassInk(p, rose, 34f, out bool dark) > 0) c = dark ? Mix(c, MapInk, 0.9f) : Mix(c, new Color(0.97f, 0.93f, 0.82f), 0.85f);
                    // bords usés : le dessin se fond dans le parchemin
                    float edge = Mathf.Min(Mathf.Min(x, W - 1 - x) / (W * 0.05f), Mathf.Min(y, H - 1 - y) / (H * 0.03f));
                    c.a = Mathf.Clamp01(edge * (0.75f + 0.5f * n));
                    px[y * W + x] = c;
                }
            return SaveSpriteIn(MapFolder, "MAP_Tunisie", W, H, px);
        }

        // ------------------------------------------------------------------ le golfe de Tunis
        public static Sprite MapGulf()
        {
            const int W = 1024, H = 975;
            var b = GulfBounds;
            var land = new List<Vector2>(); foreach (var q in GulfLand) land.Add(Px(q, b, W, H));
            var coast = new List<Vector2>(); for (int i = 1; i < GulfLand.Length - 3; i++) coast.Add(Px(GulfLand[i], b, W, H));
            Vector2 lake = Px(G(36.817f, 10.24f), b, W, H), sebkha = Px(G(36.90f, 10.205f), b, W, H);
            float lRx = 0.058f / b.width * W, lRy = 0.022f / b.height * H, sRx = 0.03f / b.width * W, sRy = 0.012f / b.height * H;
            Vector2 medina = Px(G(36.798f, 10.171f), b, W, H), sidi = Px(G(36.871f, 10.345f), b, W, H), carthage = Px(G(36.853f, 10.323f), b, W, H);
            Vector2 rose = Px(G(36.955f, 10.43f), b, W, H);
            var rng = new System.Random(7);
            var town = new List<(Vector2 p, float r)>();
            for (int i = 0; i < 120; i++) town.Add((medina + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 70f, 2.2f + (float)rng.NextDouble() * 2f));
            for (int i = 0; i < 40; i++) town.Add((sidi + new Vector2((float)rng.NextDouble() - 0.8f, (float)rng.NextDouble() - 0.5f) * 30f, 1.8f + (float)rng.NextDouble() * 1.5f));
            for (int i = 0; i < 30; i++) town.Add((carthage + new Vector2((float)rng.NextDouble() - 0.7f, (float)rng.NextDouble() - 0.5f) * 34f, 1.6f + (float)rng.NextDouble() * 1.4f));

            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float n = Fbm(x / (float)W * 3f, y / (float)H * 3f, 6, 4, 77);
                    bool isLand = Inside(p, land);
                    float lk = EllipseValue(p, lake, lRx, lRy), sb = EllipseValue(p, sebkha, sRx, sRy);
                    bool water = !isLand || lk < 1f;
                    float dc = Mathf.Min(PolylineDistance(p, coast), Mathf.Abs(lk - 1f) * lRy);
                    Color c;
                    if (water)
                    {
                        c = MapSea * (0.9f + 0.14f * n);
                        if (dc < 46f && dc > 4f && Mathf.Repeat(dc, 8f) < 1.3f) c = Mix(c, MapInk, 0.26f * (1f - dc / 46f));
                    }
                    else
                    {
                        c = MapLand * (0.92f + 0.12f * n);
                        if (sb < 1f) c = Mix(c, MapSalt, 0.8f * (1 - sb * sb));
                        foreach (var (tp, tr) in town) if ((p - tp).sqrMagnitude < tr * tr) { c = Mix(c, MapInk, 0.55f); break; }
                    }
                    if (dc < 2.2f) c = Mix(c, MapInk, 0.9f);
                    if (CompassInk(p, rose, 52f, out bool dark) > 0) c = dark ? Mix(c, MapInk, 0.9f) : Mix(c, new Color(0.97f, 0.93f, 0.82f), 0.85f);
                    float edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y)) / 24f;
                    c.a = Mathf.Clamp01(edge * (0.8f + 0.4f * n));
                    px[y * W + x] = c;
                }
            return SaveSpriteIn(MapFolder, "MAP_GolfeDeTunis", W, H, px);
        }

        // ------------------------------------------------------------------ pictogrammes (blancs, teintés à l'affichage)
        static Sprite Glyph(string name, int size, Func<Vector2, float> alpha)
        {
            var px = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                // suréchantillonnage 2×2 pour des bords nets
                float a = 0;
                for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++) a += alpha(new Vector2((x + 0.25f + sx * 0.5f) / size, (y + 0.25f + sy * 0.5f) / size));
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(a / 4f));
            }
            return SaveSpriteIn(MapFolder, name, size, size, px);
        }

        /// <summary>Arc outrepassé de porte (silhouette pleine).</summary>
        public static Sprite GlyphArch() => Glyph("ICON_Arch", 128, p =>
        {
            Vector2 c = new(0.5f, 0.56f);
            bool inArch = (p - c).magnitude < 0.36f && p.y > 0.4f;
            bool inBody = Mathf.Abs(p.x - 0.5f) < 0.3f && p.y > 0.08f && p.y <= 0.58f;
            bool frame = inArch || inBody;
            bool hole = ((p - c).magnitude < 0.25f && p.y > 0.5f) || (Mathf.Abs(p.x - 0.5f) < 0.19f && p.y > 0.08f && p.y <= 0.6f);
            return frame && !hole ? 1f : hole && Mathf.Abs(p.x - 0.5f) < 0.17f && p.y > 0.1f ? 0.45f : 0f;
        });

        /// <summary>Minaret carré à lanternon.</summary>
        public static Sprite GlyphMinaret() => Glyph("ICON_Minaret", 64, p =>
            (Mathf.Abs(p.x - 0.5f) < 0.17f && p.y > 0.06f && p.y < 0.72f) || (Mathf.Abs(p.x - 0.5f) < 0.22f && p.y > 0.66f && p.y < 0.74f) ||
            (Mathf.Abs(p.x - 0.5f) < 0.1f && p.y >= 0.74f && p.y < 0.86f) || ((p - new Vector2(0.5f, 0.9f)).magnitude < 0.05f) ? 1f : 0f);

        /// <summary>Chéchia (le Bey).</summary>
        public static Sprite GlyphFez() => Glyph("ICON_Fez", 64, p =>
        {
            float half = Mathf.Lerp(0.3f, 0.24f, (p.y - 0.18f) / 0.5f);
            bool cap = p.y > 0.18f && p.y < 0.68f && Mathf.Abs(p.x - 0.5f) < half;
            bool tassel = SegDistance(p, new Vector2(0.5f, 0.68f), new Vector2(0.74f, 0.42f)) < 0.04f;
            return cap || tassel ? 1f : 0f;
        });

        /// <summary>Épingle de marqueur (pointe en bas).</summary>
        public static Sprite GlyphPin() => Glyph("ICON_Pin", 64, p =>
        {
            Vector2 c = new(0.5f, 0.66f);
            bool head = (p - c).magnitude < 0.26f && (p - c).magnitude > 0.1f;
            bool point = p.y < 0.5f && p.y > 0.05f && Mathf.Abs(p.x - 0.5f) < (p.y - 0.05f) * 0.42f;
            return head || point ? 1f : 0f;
        });

        /// <summary>Flèche du joueur (pointe vers le haut = nord quand le joueur regarde vers +Z).</summary>
        public static Sprite GlyphArrow() => Glyph("ICON_Arrow", 64, p =>
        {
            float w = (0.9f - p.y) * 0.5f;
            bool body = p.y > 0.12f && p.y < 0.9f && Mathf.Abs(p.x - 0.5f) < w;
            bool notch = p.y < 0.38f && Mathf.Abs(p.x - 0.5f) < (0.38f - p.y) * 1.4f;
            return body && !notch ? 1f : 0f;
        });

        /// <summary>Sceau de cire rouge, bord irrégulier, étoile à huit branches en relief.</summary>
        public static Sprite WaxSeal()
        {
            const int S = 128; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                Vector2 d = new((x + 0.5f) / S - 0.5f, (y + 0.5f) / S - 0.5f);
                float a = Mathf.Atan2(d.y, d.x), r = d.magnitude;
                float R = 0.42f + 0.035f * Mathf.Sin(a * 7f) + 0.02f * Mathf.Sin(a * 13f + 1.3f);
                if (r > R) { px[y * S + x] = new Color(0, 0, 0, 0); continue; }
                Color wax = new(0.55f, 0.08f, 0.07f);
                float shade = 0.85f + 0.25f * Mathf.Clamp01(-d.x - d.y + 0.2f) - 0.3f * Mathf.Clamp01((r - R * 0.8f) / (R * 0.2f));
                // étoile en relief au centre
                float star = 0;
                for (int k = 0; k < 2; k++)
                {
                    float rot = k * Mathf.PI / 4f;
                    Vector2 q = new(d.x * Mathf.Cos(rot) - d.y * Mathf.Sin(rot), d.x * Mathf.Sin(rot) + d.y * Mathf.Cos(rot));
                    if (Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y)) < 0.16f) star = 1;
                }
                if (Mathf.Abs(r - 0.27f) < 0.012f) star = 0.6f;
                Color c = wax * (shade + star * 0.25f);
                c.a = Mathf.Clamp01((R - r) * S * 0.6f);
                px[y * S + x] = c;
            }
            return SaveSpriteIn(MapFolder, "ICON_WaxSeal", S, S, px);
        }

        /// <summary>Empreinte de pied (semelle et orteils), pour le chemin doré.</summary>
        public static Texture2D FootprintTexture()
        {
            const int W = 64, H = 128; var px = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                Vector2 p = new((x + 0.5f) / W, (y + 0.5f) / H);
                float a = 0;
                if (EllipseValue(p, new Vector2(0.5f, 0.42f), 0.3f, 0.3f) < 1f) a = 1;             // plante
                if (EllipseValue(p, new Vector2(0.5f, 0.14f), 0.22f, 0.11f) < 1f) a = 1;            // talon
                for (int t = 0; t < 4; t++)
                    if (EllipseValue(p, new Vector2(0.28f + t * 0.15f, 0.8f - Mathf.Abs(t - 1.2f) * 0.035f), 0.07f, 0.06f) < 1f) a = 1; // orteils
                px[y * W + x] = new Color(1, 1, 1, a);
            }
            return MedinaAssetUtil.SaveTexture(MapFolder, "T_Footprint", W, H, px, MedinaAssetUtil.TexKind.AlbedoAlpha, true);
        }

        // ------------------------------------------------------------------ illustrations des lieux
        public static Sprite LocationMedina()
        {
            const int W = 512, H = 384; float h = H / (float)W;
            var p = new InkPainter(W, H);
            Color stone = new(0.86f, 0.74f, 0.52f, 0.6f), green = new(0.36f, 0.52f, 0.36f, 0.55f), sky = new(0.62f, 0.76f, 0.82f, 0.35f);
            p.WashPoly(sky, 0.03f, V2(0f, 0.55f * h), V2(1f, 0.55f * h), V2(1f, h), V2(0f, h));
            // minaret carré à lanternon (silhouette d'inspiration hafside), arcades et toits en terrasse
            p.WashPoly(stone, 0.01f, V2(0.6f, 0.25f * h), V2(0.7f, 0.25f * h), V2(0.7f, 0.86f * h), V2(0.6f, 0.86f * h));
            p.Poly(0.004f, V2(0.6f, 0.25f * h), V2(0.6f, 0.86f * h), V2(0.7f, 0.86f * h), V2(0.7f, 0.25f * h));
            p.Poly(0.004f, V2(0.585f, 0.86f * h), V2(0.715f, 0.86f * h), V2(0.715f, 0.89f * h), V2(0.585f, 0.89f * h), V2(0.585f, 0.86f * h));
            p.WashPoly(green, 0.01f, V2(0.625f, 0.89f * h), V2(0.675f, 0.89f * h), V2(0.675f, 0.95f * h), V2(0.625f, 0.95f * h));
            p.Poly(0.0035f, V2(0.625f, 0.89f * h), V2(0.625f, 0.95f * h), V2(0.65f, 0.98f * h), V2(0.675f, 0.95f * h), V2(0.675f, 0.89f * h));
            for (int i = 0; i < 3; i++) p.Arc(V2(0.62f + i * 0.03f, 0.7f * h), 0.009f, 0, 180, 0.0025f);
            p.WashPoly(new Color(0.95f, 0.92f, 0.85f, 0.6f), 0.01f, V2(0.05f, 0.05f), V2(0.95f, 0.05f), V2(0.95f, 0.3f * h), V2(0.05f, 0.3f * h));
            p.Line(V2(0.05f, 0.3f * h), V2(0.95f, 0.3f * h), 0.004f);
            for (int i = 0; i < 7; i++) p.Arc(V2(0.12f + i * 0.12f, 0.16f * h), 0.045f, 0f, 180f, 0.004f);
            for (int i = 0; i < 8; i++) p.Line(V2(0.075f + i * 0.12f, 0.05f), V2(0.075f + i * 0.12f, 0.16f * h), 0.004f);
            p.WashEllipse(V2(0.25f, 0.42f * h), 0.06f, 0.05f, new Color(0.95f, 0.93f, 0.88f, 0.7f));
            p.Arc(V2(0.25f, 0.36f * h), 0.06f, 0f, 180f, 0.004f);
            return SaveSpriteIn(MapFolder, "LOC_Medina", W, H, p.Render(InkBrown, 101));
        }

        public static Sprite LocationSidiBou()
        {
            const int W = 512, H = 384; float h = H / (float)W;
            var p = new InkPainter(W, H);
            Color sea = new(0.3f, 0.52f, 0.68f, 0.55f), lime = new(0.98f, 0.97f, 0.94f, 0.75f), blue = new(0.16f, 0.38f, 0.66f, 0.85f), pink = new(0.82f, 0.3f, 0.52f, 0.7f);
            p.WashPoly(sea, 0.02f, V2(0f, 0.45f * h), V2(1f, 0.45f * h), V2(1f, 0.6f * h), V2(0f, 0.6f * h));
            for (int i = 0; i < 5; i++) p.Arc(V2(0.65f + i * 0.06f, 0.5f * h), 0.02f, 20, 160, 0.0025f);
            // maison blanche à porte bleue cloutée, dôme, bougainvillier
            p.WashPoly(lime, 0.01f, V2(0.06f, 0.04f), V2(0.56f, 0.04f), V2(0.56f, 0.72f * h), V2(0.06f, 0.72f * h));
            p.Poly(0.004f, V2(0.06f, 0.04f), V2(0.06f, 0.72f * h), V2(0.56f, 0.72f * h), V2(0.56f, 0.04f));
            p.WashEllipse(V2(0.42f, 0.72f * h), 0.08f, 0.07f, lime);
            p.Arc(V2(0.42f, 0.72f * h), 0.08f, 0f, 180f, 0.004f);
            p.WashPoly(blue, 0.008f, V2(0.18f, 0.04f), V2(0.34f, 0.04f), V2(0.34f, 0.42f * h), V2(0.18f, 0.42f * h));
            p.Arc(V2(0.26f, 0.42f * h), 0.08f, 0f, 180f, 0.004f);
            p.WashEllipse(V2(0.26f, 0.42f * h), 0.08f, 0.06f, blue);
            p.Line(V2(0.26f, 0.04f), V2(0.26f, 0.5f * h), 0.003f);
            for (int r = 0; r < 5; r++) for (int c = 0; c < 2; c++) p.Circle(V2(0.21f + c * 0.1f, (0.1f + r * 0.065f) * h), 0.004f, 0.002f);
            p.WashPoly(blue, 0.008f, V2(0.06f, 0.04f), V2(0.56f, 0.04f), V2(0.56f, 0.065f), V2(0.06f, 0.065f));
            for (int i = 0; i < 14; i++)
            {
                var c = V2(0.5f + Mathf.Cos(i * 1.7f) * 0.06f, (0.62f + Mathf.Sin(i * 2.3f) * 0.06f) * h);
                p.WashEllipse(c, 0.022f, 0.02f, pink);
            }
            return SaveSpriteIn(MapFolder, "LOC_SidiBouSaid", W, H, p.Render(InkBrown, 103));
        }

        static Vector2 V2(float x, float y) => new(x, y);
    }
}

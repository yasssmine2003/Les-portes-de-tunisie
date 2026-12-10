using System;
using UnityEngine;
using PortesDeTunisie.EditorTools;
using PT = PortesDeTunisie.EditorTools.ProceduralTextures;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Textures procédurales propres à Sidi Bou Saïd (Assets/SidiBou/Art/Textures) :
    /// chaux appliquée en couches épaisses, pavés de calcaire posés en rangs, pierre usée des marches,
    /// planches peintes écaillées (teinte appliquée par le matériau), enseignes peintes, houle lointaine.
    /// Chaque albédo a sa carte de normales (_N) calculée à partir d'une carte de hauteur.
    /// </summary>
    public static class TexturesSB
    {
        public const string Dossier = "Assets/SidiBou/Art/Textures";

        static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }
        static int Wrap(int a, int p) => ((a % p) + p) % p;
        static float SStep(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static void PourChaque(int w, int h, Action<int, int, float, float> f)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) f(x, y, (x + 0.5f) / w, (y + 0.5f) / h);
        }

        static Color[] Normales(float[] hgt, int w, int h, float force)
        {
            var n = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (hgt[y * w + Wrap(x + 1, w)] - hgt[y * w + Wrap(x - 1, w)]) * force;
                    float dy = (hgt[Wrap(y + 1, h) * w + x] - hgt[Wrap(y - 1, h) * w + x]) * force;
                    var v = new Vector3(-dx, -dy, 1f).normalized;
                    n[y * w + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1);
                }
            return n;
        }

        static void Sauver(string nom, int w, int h, Color[] albedo, float[] hauteur, float force, bool alpha = false)
        {
            MedinaAssetUtil.SaveTexture(Dossier, nom, w, h, albedo, alpha ? MedinaAssetUtil.TexKind.AlbedoAlpha : MedinaAssetUtil.TexKind.Albedo);
            if (hauteur != null) MedinaAssetUtil.SaveTexture(Dossier, nom + "_N", w, h, Normales(hauteur, w, h, force), MedinaAssetUtil.TexKind.Normal);
        }

        public static Texture2D Charger(string nom) => MedinaAssetUtil.Load(Dossier, nom);

        public static void ToutGenerer()
        {
            Chaux(); Paves(); PierreMarche(); PlanchesPeintes(); Enseigne("T_SB_Enseigne_Ceramique", 0); Enseigne("T_SB_Enseigne_Cages", 1); Enseigne("T_SB_Enseigne_Cafe", 2); Houle(); Tomettes();
        }

        // ================================================================== chaux (1 tuile = 2 m)
        /// <summary>
        /// Chaux blanche passée et repassée chaque année : surface ondulée et grasse (bosses douces des couches),
        /// traces de brosse, petits éclats, fines fissures de retrait. Blanc cassé, jamais blanc pur ;
        /// légèrement bleuté dans les creux (azurage traditionnel) et grisé par endroits.
        /// </summary>
        public static void Chaux()
        {
            const int N = 1024;
            var col = new Color[N * N]; var hgt = new float[N * N];
            Color baseC = Hex("#f4f1ea"), bleu = Hex("#e3e7ec"), gris = Hex("#d9d4ca"), creme = Hex("#f2ead9");
            PourChaque(N, N, (x, y, u, v) =>
            {
                float bosses = PT.Fbm(u, v, 3, 4, 11);                       // couches épaisses
                float brosse = PT.Fbm(u * 1f, v * 1f + PT.Fbm(u, v, 2, 2, 5) * 0.05f, 16, 3, 17); // traces de brosse
                float stries = PT.Value(u * 6f, v * 90f, 90, 23);            // coups de brosse verticaux allongés
                float grain = PT.Fbm(u, v, 128, 2, 29);
                var cell = PT.Voronoi(u, v, 9, 9, 41, 0.9f);
                float fissure = 1f - SStep(0.0f, 0.012f, cell.f2 - cell.f1);  // réseau de fines fissures
                float masqueFiss = SStep(0.62f, 0.75f, PT.Fbm(u, v, 4, 3, 43)); // seulement par plaques
                fissure *= masqueFiss;
                float eclat = SStep(0.82f, 0.86f, PT.Fbm(u, v, 48, 2, 53));   // petits éclats de chaux
                float h = bosses * 0.6f + brosse * 0.1f + grain * 0.05f - fissure * 0.04f - eclat * 0.04f;
                hgt[y * N + x] = h;
                float sale = SStep(0.45f, 0.8f, PT.Fbm(u, v, 5, 4, 61));
                Color c = Color.Lerp(baseC, creme, PT.Fbm(u, v, 2, 3, 71) * 0.6f);
                c = Color.Lerp(c, bleu, SStep(0.5f, 0.2f, bosses) * 0.55f);  // azurage dans les creux
                c = Color.Lerp(c, gris, sale * 0.25f + fissure * 0.15f + eclat * 0.12f);
                float k = 0.965f + grain * 0.05f;
                col[y * N + x] = new Color(c.r * k, c.g * k, c.b * k, 1);
            });
            Sauver("T_SB_Chaux", N, N, col, hgt, 3f);
        }

        // ================================================================== pavés (1 tuile = 2 m)
        /// <summary>Pavés de calcaire beige-gris posés en rangs décalés, arêtes arrondies par l'usure, joints de sable sombre.</summary>
        public static void Paves()
        {
            const int N = 1024;
            var col = new Color[N * N]; var hgt = new float[N * N];
            const int rangs = 14;                      // 2 m / 14 = 14 cm par rang
            Color[] pierres = { Hex("#c9bfae"), Hex("#d4cab6"), Hex("#b8ad9b"), Hex("#ddd2bd"), Hex("#c2b39c"), Hex("#cdc6ba"), Hex("#bfb6a8") };
            Color joint = Hex("#9a8e79");
            PourChaque(N, N, (x, y, u, v) =>
            {
                // déformation douce : les rangs ondulent, les pavés ne sont pas des rectangles parfaits
                float wv = v * rangs + (PT.Fbm(u, v, 6, 2, 3) - 0.5f) * 0.35f; int r = Mathf.FloorToInt(wv); float fv = wv - r; int rw = Wrap(r, rangs);
                int nb = 9 + (int)(Hash01(rw, 0, 7) * 3);
                float wu = u * nb + Hash01(rw, 1, 9) + (PT.Fbm(u, v, 8, 2, 5) - 0.5f) * 0.25f;
                int c = Mathf.FloorToInt(wu); float fu = wu - c; int cw = Wrap(c, nb);
                float lu = Mathf.Min(fu, 1 - fu) * (rangs / (float)nb), lv = Mathf.Min(fv, 1 - fv);   // distances au joint (unités de rang)
                // coins arrondis : distance « arrondie » au bord
                float rr = 0.18f;
                float dx = Mathf.Max(rr - lu, 0), dy = Mathf.Max(rr - lv, 0);
                float d = rr - Mathf.Sqrt(dx * dx + dy * dy) + (PT.Value(u * 90, v * 90, 90, 11) - 0.5f) * 0.05f;
                float bombe = SStep(0.0f, 0.13f, d);
                float id = Hash01(cw, rw, 13);
                float usure = PT.Fbm(u, v, 32, 3, 17);
                hgt[y * N + x] = bombe * (0.6f + 0.25f * Mathf.Sqrt(Mathf.Clamp01(d * 4f))) + usure * 0.08f * bombe;
                Color p = pierres[(int)(id * pierres.Length) % pierres.Length];
                p = Color.Lerp(p, Hex("#9c927f"), SStep(0.55f, 0.85f, PT.Fbm(u, v, 6, 3, 31)) * 0.3f);   // zones plus foncées
                p *= 0.92f + usure * 0.14f;
                p = Color.Lerp(p, Hex("#a69a86"), (1 - SStep(0.02f, 0.1f, d)) * 0.5f);                    // arêtes salies
                Color cc = Color.Lerp(joint * (0.9f + usure * 0.2f), p, bombe);
                cc.a = 1; col[y * N + x] = cc;
            });
            Sauver("T_SB_Paves", N, N, col, hgt, 3.5f);
        }

        // ================================================================== pierre des marches (1 tuile = 1 m)
        public static void PierreMarche()
        {
            const int N = 512;
            var col = new Color[N * N]; var hgt = new float[N * N];
            Color a = Hex("#c9bba1"), b = Hex("#a89a84");
            PourChaque(N, N, (x, y, u, v) =>
            {
                float f = PT.Fbm(u, v, 4, 5, 101), g = PT.Fbm(u, v, 48, 2, 103);
                float pores = SStep(0.7f, 0.78f, PT.Fbm(u, v, 64, 2, 107));
                float strate = PT.Value(u * 3, v * 40, 40, 109) * 0.5f;
                hgt[y * N + x] = f * 0.6f + g * 0.2f + strate * 0.15f - pores * 0.2f;
                Color c = Color.Lerp(a, b, f * 0.8f + strate * 0.3f) * (0.92f + g * 0.14f);
                c = Color.Lerp(c, Hex("#5d5447"), pores * 0.5f);
                c.a = 1; col[y * N + x] = c;
            });
            Sauver("T_SB_PierreMarche", N, N, col, hgt, 4f);
        }

        // ================================================================== planches peintes (1 tuile = 1 m)
        /// <summary>
        /// Planches verticales peintes (12 cm), peinture en couches : l'albédo est clair (teinté par le matériau),
        /// les écaillures laissent voir le bois gris (sombre, peu affecté par la teinte) et une sous-couche plus pâle.
        /// </summary>
        public static void PlanchesPeintes()
        {
            const int N = 512;
            var col = new Color[N * N]; var hgt = new float[N * N];
            PourChaque(N, N, (x, y, u, v) =>
            {
                float wu = u * 8f; int p = Mathf.FloorToInt(wu); float fu = wu - p;
                float rainure = 1f - SStep(0.0f, 0.04f, Mathf.Min(fu, 1 - fu));
                float fil = PT.Value(u * 8 * 6 + Hash01(p, 0, 3) * 10, v * 3, 48, 5 + p) * 0.5f + PT.Fbm(u, v, 64, 2, 7) * 0.5f;
                float ecaille = SStep(0.68f, 0.72f, PT.Fbm(u + p * 0.13f, v, 12, 4, 21));
                float sousCouche = SStep(0.6f, 0.64f, PT.Fbm(u + p * 0.13f, v, 12, 4, 21)) * (1 - ecaille);
                float coulure = SStep(0.55f, 0.9f, PT.Value(u * 40, v * 3, 40, 31)) * 0.06f;
                hgt[y * N + x] = 0.6f - rainure * 0.5f - ecaille * 0.12f + fil * 0.05f + coulure;
                Color peinture = new Color(0.93f, 0.93f, 0.93f) * (0.94f + fil * 0.08f);
                Color sous = new Color(0.78f, 0.82f, 0.84f);
                Color bois = Hex("#5c5246") * (0.8f + fil * 0.4f);
                Color c = Color.Lerp(Color.Lerp(peinture, sous, sousCouche), bois, ecaille);
                c = Color.Lerp(c, c * 0.45f, rainure);
                c.a = 1; col[y * N + x] = c;
            });
            Sauver("T_SB_PlanchesPeintes", N, N, col, hgt, 6f);
        }

        // ================================================================== enseignes peintes (512 x 256)
        /// <summary>Planche peinte en blanc, liseré bleu, pictogramme : 0 = assiette décorée, 1 = cage d'oiseau.</summary>
        public static void Enseigne(string nom, int motif)
        {
            const int W = 512, H = 256;
            var col = new Color[W * H];
            Color fond = Hex("#efe9dc"), bleu = Hex("#1f5c9e"), jaune = Hex("#d8a536"), vert = Hex("#3e7a52");
            PourChaque(W, H, (x, y, u, v) =>
            {
                float px = u * 2f, py = v;                   // 2:1
                float bord = Mathf.Min(Mathf.Min(px, 2 - px), Mathf.Min(py, 1 - py));
                Color c = fond * (0.93f + PT.Fbm(u, v, 16, 3, 5) * 0.1f);
                if (bord < 0.06f && bord > 0.035f) c = bleu;
                if (bord < 0.02f) c = Hex("#6b5a46");
                // médaillons décoratifs aux extrémités
                foreach (float cx in new[] { 0.28f, 1.72f })
                {
                    float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, 0.5f));
                    if (d < 0.11f && d > 0.085f) c = bleu;
                    if (d < 0.05f) c = jaune;
                }
                var q = new Vector2(px - 1f, py - 0.5f);
                if (motif == 0)
                {
                    float d = q.magnitude;
                    if (d < 0.34f) c = Color.Lerp(fond, Color.white, 0.4f);
                    if (d < 0.34f && d > 0.3f) c = bleu;
                    if (d < 0.26f && d > 0.23f) c = jaune;
                    float a = Mathf.Atan2(q.y, q.x);
                    float petale = 0.12f + 0.07f * Mathf.Cos(a * 8);
                    if (d < petale) c = bleu;
                    if (d < 0.05f) c = jaune;
                    if (d > 0.16f && d < 0.21f && Mathf.Cos(a * 16) > 0.3f) c = vert;
                }
                else if (motif == 2)
                {
                    // théière et verre de café-thé : bec cintré, couvercle, petit verre fumant
                    float x0 = q.x + 0.15f, y0 = q.y + 0.05f;
                    float e = (x0 * x0) / (0.17f * 0.17f) + (y0 * y0) / (0.15f * 0.15f);
                    if (e < 1f) c = bleu;
                    if (y0 > 0.12f && y0 < 0.2f && Mathf.Abs(x0) < 0.07f - (y0 - 0.12f) * 0.5f) c = bleu;
                    if (Mathf.Abs(y0 - 0.22f) < 0.025f && Mathf.Abs(x0) < 0.02f) c = jaune;
                    float bx = x0 - 0.16f; if (bx > 0 && bx < 0.18f && Mathf.Abs(y0 - (bx * 0.9f)) < 0.025f) c = bleu;     // bec
                    float hx = x0 + 0.2f; if (Mathf.Abs(Mathf.Sqrt(hx * hx + y0 * y0) - 0.07f) < 0.018f && hx < 0) c = bleu; // anse
                    float gx = q.x - 0.42f, gy = q.y + 0.1f;
                    if (gy > -0.1f && gy < 0.08f && Mathf.Abs(gx) < 0.045f + gy * 0.12f) c = gy > 0.04f ? Color.Lerp(fond, Color.white, 0.5f) : Hex("#b0602a");
                    if (Mathf.Abs(gy - 0.08f) < 0.008f && Mathf.Abs(gx) < 0.06f) c = jaune;
                    for (int k = 0; k < 2; k++) { float sx = gx + 0.015f - k * 0.03f - Mathf.Sin(gy * 30f) * 0.01f; if (gy > 0.12f && gy < 0.3f && Mathf.Abs(sx) < 0.006f) c = Color.Lerp(c, bleu, 0.5f); }
                    if (y0 < -0.16f && y0 > -0.19f && Mathf.Abs(q.x) < 0.5f) c = vert;
                }
                else
                {
                    // cage en dôme : arceaux et barreaux bleus, anneau en haut, oiseau jaune
                    float x0 = q.x, y0 = q.y + 0.3f;
                    float rx = 0.24f, ry = 0.5f;
                    float e = (x0 * x0) / (rx * rx) + ((y0 - 0.12f) * (y0 - 0.12f)) / (ry * ry * 0.36f);
                    bool dansDome = y0 > 0.12f && e < 1f;
                    bool dansCorps = y0 >= 0f && y0 <= 0.12f && Mathf.Abs(x0) < rx;
                    if ((dansDome || dansCorps) && (Mathf.Abs(Mathf.Repeat(x0 + 0.5f, 0.06f) - 0.03f) < 0.007f)) c = bleu;
                    if (dansDome && Mathf.Abs(e - 1f) < 0.08f) c = bleu;
                    if (Mathf.Abs(y0) < 0.012f && Mathf.Abs(x0) < rx + 0.02f) c = bleu;
                    if (Mathf.Abs(y0 - 0.12f) < 0.01f && Mathf.Abs(x0) < rx) c = bleu;
                    float dAnneau = Vector2.Distance(new Vector2(x0, y0), new Vector2(0, 0.46f));
                    if (dAnneau < 0.04f && dAnneau > 0.025f) c = bleu;
                    if (Vector2.Distance(new Vector2(x0 * 1.3f, y0), new Vector2(0, 0.17f)) < 0.05f) c = jaune;
                }
                c.a = 1; col[y * W + x] = c;
            });
            MedinaAssetUtil.SaveTexture(Dossier, nom, W, H, col, MedinaAssetUtil.TexKind.Albedo, true);
        }

        // ================================================================== houle (normales, 1 tuile = 8 m)
        public static void Houle()
        {
            const int N = 512;
            var hgt = new float[N * N]; var col = new Color[N * N];
            PourChaque(N, N, (x, y, u, v) =>
            {
                float h = PT.Fbm(u, v, 4, 5, 201) * 0.6f + PT.Fbm(u * 1f, v, 16, 3, 203) * 0.4f;
                hgt[y * N + x] = h;
                float c = 0.85f + h * 0.15f; col[y * N + x] = new Color(c, c, c, 1);
            });
            Sauver("T_SB_Houle", N, N, col, hgt, 3f);
        }

        // ================================================================== carreaux de terre cuite (seuils, banquette), 1 tuile = 0,6 m
        public static void Tomettes()
        {
            const int N = 512;
            var col = new Color[N * N]; var hgt = new float[N * N];
            PourChaque(N, N, (x, y, u, v) =>
            {
                float wu = u * 3, wv = v * 3; int cx = Mathf.FloorToInt(wu), cy = Mathf.FloorToInt(wv);
                float fu = wu - cx, fv = wv - cy;
                float d = Mathf.Min(Mathf.Min(fu, 1 - fu), Mathf.Min(fv, 1 - fv));
                float b = SStep(0.0f, 0.05f, d);
                float id = Hash01(cx, cy, 5);
                float g = PT.Fbm(u, v, 32, 3, 9);
                hgt[y * N + x] = b * 0.8f + g * 0.1f;
                Color t = Color.Lerp(Hex("#b5603c"), Hex("#c97b50"), id) * (0.9f + g * 0.18f);
                Color c = Color.Lerp(Hex("#d8cdb8"), t, b);
                c.a = 1; col[y * N + x] = c;
            });
            Sauver("T_SB_Tomettes", N, N, col, hgt, 5f);
        }

        // ================================================================== bambalouni fraîchement frit
        /// <summary>
        /// Pâte levée juste frite : mie dorée claire et mate sur les faces, bords un peu plus dorés (là où l'huile saisit
        /// en premier), petites bulles de friture claires, aucune zone brune. UV du beignet : u = tour de l'anneau (×4),
        /// v = tour du boudin (0 = bord extérieur, 0,25 = dessus, 0,5 = bord du trou, 0,75 = dessous). La teinte de cuisson
        /// est appliquée en jeu par-dessus (FriturierBambalouni) : l'albédo reste proche du blanc chaud.
        /// </summary>
        public static void Bambalouni()
        {
            const int N = 256;
            var col = new Color[N * N]; var hgt = new float[N * N];
            PourChaque(N, N, (x, y, u, v) =>
            {
                // bords (extérieur v≈0, trou v≈0,5) : légèrement plus dorés ; faces : plus claires
                float bord = Mathf.Pow(Mathf.Abs(Mathf.Cos(v * Mathf.PI * 2f)), 3f);
                float g = PT.Fbm(u, v, 12, 4, 31);                       // marbrure douce de la cuisson
                float mie = PT.Fbm(u, v, 48, 3, 37);                     // grain fin de la pâte levée
                // bulles de friture : petites cloques plus claires (cellules)
                float bulle = 0f;
                float cu = u * 22f, cv = v * 22f; int ix = Mathf.FloorToInt(cu), iy = Mathf.FloorToInt(cv);
                for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                {
                    int px = Wrap(ix + ox, 22), py = Wrap(iy + oy, 22);
                    if (Hash01(px, py, 41) > 0.55f) continue;
                    float bx = ix + ox + Hash01(px, py, 42), by = iy + oy + Hash01(px, py, 43);
                    float r = 0.18f + 0.22f * Hash01(px, py, 44);
                    float d = Mathf.Sqrt((cu - bx) * (cu - bx) + (cv - by) * (cv - by)) / r;
                    bulle = Mathf.Max(bulle, 1f - SStep(0.6f, 1f, d));
                }
                hgt[y * N + x] = mie * 0.35f + g * 0.25f + bulle * 0.45f;
                Color face = Hex("#fff3d6"), arete = Hex("#f6d89a");
                Color c = Color.Lerp(face, arete, bord * 0.75f + g * 0.15f);
                c *= 0.95f + mie * 0.07f;
                c = Color.Lerp(c, Hex("#fff8e6"), bulle * 0.35f);       // cloques : pâte plus claire, à peine saisie
                c.a = 1; col[y * N + x] = c;
            });
            Sauver("T_SB_Bambalouni", N, N, col, hgt, 0.6f);   // relief doux : mie lisse, pas de croûte
        }
    }
}

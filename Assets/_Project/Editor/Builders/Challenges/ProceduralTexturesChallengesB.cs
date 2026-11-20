using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Illustrations des défis 2 à 4 : carreau peint de style Qallaline (et son intrus), et les dessins des cartes patrimoine
    /// (souk el Attarine, panneau de carreaux, ruelle à sabat). Palette Qallaline documentée : bleu, vert, jaune ocre,
    /// contours brun de manganèse sur fond crème (le contour brun est un choix artistique, comme pour la Zitouna).
    /// </summary>
    public static partial class ProceduralTextures
    {
        static readonly Color Cream = new(0.95f, 0.92f, 0.84f), Manganese = new(0.23f, 0.16f, 0.15f);
        static readonly Color Cobalt = new(0.18f, 0.31f, 0.56f), QGreen = new(0.31f, 0.49f, 0.29f), Ochre = new(0.85f, 0.64f, 0.23f);

        /// <summary>Couleur d'un point (u, v) du carreau : le quart d'une rosace dont le cœur est le coin bas-gauche.</summary>
        static Color TilePixel(float u, float v, bool intruder, int seed)
        {
            Color petal = intruder ? QGreen : Cobalt, leaf = intruder ? Cobalt : QGreen;
            float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u) * Mathf.Rad2Deg;
            Color c = Cream;
            // feuilles (0°, 30°, 60°, 90°) puis pétales (15°, 45°, 75°)
            foreach (var ac in new[] { 0f, 30f, 60f, 90f })
                if (r > 0.5f && r < 0.8f) { float w = 9f * Mathf.Sin(Mathf.PI * (r - 0.5f) / 0.3f); float f = Mathf.Abs(a - ac) / Mathf.Max(0.01f, w); if (f < 1f) c = f > 0.8f ? Manganese : leaf; }
            foreach (var ac in new[] { 15f, 45f, 75f })
                if (r > 0.23f && r < 0.62f) { float w = 12.5f * Mathf.Sin(Mathf.PI * (r - 0.23f) / 0.39f); float f = Mathf.Abs(a - ac) / Mathf.Max(0.01f, w); if (f < 1f) c = f > 0.82f ? Manganese : petal; }
            if (r < 0.17f) c = Ochre;
            else if (r < 0.205f) c = Manganese;
            if (Mathf.Abs(r - 0.85f) < 0.016f) c = Manganese;
            // étoile au coin opposé (elle se complète avec les rosaces voisines) et demi-fleurons verts aux deux autres coins
            float dStar = Mathf.Abs(u - 1f) + Mathf.Abs(v - 1f);
            if (dStar < 0.29f) c = dStar > 0.255f ? Manganese : dStar < 0.08f ? petal : Ochre;
            foreach (var corner in new[] { new Vector2(1, 0), new Vector2(0, 1) })
            {
                float d = (new Vector2(u, v) - corner).magnitude;
                if (d < 0.13f) c = d > 0.105f ? Manganese : leaf;
            }
            // émail : légères variations, craquelure fine, bord du carreau un peu plus sombre
            float n = Fbm(u, v, 8, 3, seed);
            c *= 0.94f + 0.08f * n;
            float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            c *= Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(edge / 0.03f));
            c.a = 1f;
            return c;
        }

        public static Sprite QallalineTile(bool intruder)
        {
            const int S = 256; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                px[y * S + x] = TilePixel((x + 0.5f) / S, (y + 0.5f) / S, intruder, intruder ? 913 : 911);
            return SaveChallengeSprite(intruder ? "UI_Tile_Rosette_Intrus" : "UI_Tile_Rosette", S, S, px);
        }

        /// <summary>Carte « Le panneau de Qallaline » : quatre carreaux tournés qui forment une rosace, dans un cadre de bois.</summary>
        public static Sprite HeritageQallaline()
        {
            const int W = 512, H = 384; var px = new Color[W * H];
            float size = 300f, x0 = (W - size) / 2f, y0 = (H - size) / 2f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float fx = (x - x0) / size, fy = (y - y0) / size;
                if (fx < -0.06f || fx > 1.06f || fy < -0.06f || fy > 1.06f) { px[y * W + x] = new Color(0, 0, 0, 0); continue; }
                if (fx < 0 || fx > 1 || fy < 0 || fy > 1) { px[y * W + x] = new Color(0.4f, 0.26f, 0.14f) * (0.85f + 0.15f * Fbm(fx * 3, fy * 3, 6, 2, 5)); continue; }
                // quatre carreaux, chacun tourné pour que son coin-cœur vise le centre
                float u = fx * 2f, v = fy * 2f; int cx = u < 1 ? 0 : 1, cy = v < 1 ? 0 : 1;
                u -= cx; v -= cy;
                float tu = cx == 0 ? 1 - u : u, tv = cy == 0 ? 1 - v : v; // miroir vers le centre (équivalent aux quarts de tour pour ce motif symétrique)
                float joint = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                px[y * W + x] = joint < 0.008f ? new Color(0.86f, 0.82f, 0.72f) : TilePixel(tu, tv, false, 900 + cx + cy * 2);
            }
            return SaveChallengeSprite("HC_Illustration_Qallaline", W, H, px);
        }

        /// <summary>Carte « Le souk el Attarine » : flacons sur l'étagère, un mechmoum de jasmin, l'alambic.</summary>
        public static Sprite HeritageAttarine()
        {
            const int W = 512, H = 384; float h = H / (float)W;
            var p = new InkPainter(W, H);
            Color amber = new(0.72f, 0.42f, 0.16f, 0.6f), rose = new(0.85f, 0.45f, 0.55f, 0.55f), pale = new(0.95f, 0.88f, 0.6f, 0.55f);
            p.Line(V(0.05f, 0.55f * h), V(0.95f, 0.55f * h), 0.004f);
            Color[] glass = { amber, rose, pale, amber, pale, rose };
            for (int i = 0; i < 6; i++)
            {
                float x = 0.12f + i * 0.15f, b = 0.55f * h, tall = 0.12f + (i % 3) * 0.03f;
                p.WashPoly(glass[i], 0.012f, V(x - 0.035f, b), V(x + 0.035f, b), V(x + 0.035f, b + tall * h * 1.3f), V(x - 0.035f, b + tall * h * 1.3f));
                p.Poly(0.0035f, V(x - 0.035f, b), V(x - 0.035f, b + tall * h * 1.3f), V(x - 0.012f, b + tall * h * 1.45f), V(x - 0.012f, b + tall * h * 1.6f),
                       V(x + 0.012f, b + tall * h * 1.6f), V(x + 0.012f, b + tall * h * 1.45f), V(x + 0.035f, b + tall * h * 1.3f), V(x + 0.035f, b));
            }
            // mechmoum : petit bouquet de jasmin sur sa tige
            for (int i = 0; i < 9; i++)
            {
                var c = V(0.3f + Mathf.Cos(i * 0.7f) * 0.05f, (0.3f + Mathf.Sin(i * 0.7f) * 0.06f) * h + 0.02f);
                p.WashEllipse(c, 0.018f, 0.018f, new Color(1f, 1f, 0.95f, 0.9f));
                p.Circle(c, 0.018f, 0.0025f);
            }
            p.Line(V(0.3f, 0.2f * h), V(0.3f, 0.06f * h), 0.004f);
            // alambic
            p.WashEllipse(V(0.72f, 0.22f * h), 0.1f, 0.07f, new Color(0.7f, 0.45f, 0.3f, 0.5f));
            p.Ellipse(V(0.72f, 0.22f * h), 0.1f, 0.07f, 0.004f);
            p.Poly(0.004f, V(0.72f, 0.29f * h), V(0.72f, 0.38f * h), V(0.85f, 0.42f * h), V(0.92f, 0.3f * h));
            return SaveChallengeSprite("HC_Illustration_Attarine", W, H, p.Render(InkBrown, 31));
        }

        /// <summary>Carte « Ruelles, impasses et sabats » : une ruelle qui file sous un passage couvert.</summary>
        public static Sprite HeritageSabat()
        {
            const int W = 512, H = 384; float h = H / (float)W;
            var p = new InkPainter(W, H);
            Color lime = new(0.96f, 0.93f, 0.86f, 0.6f), shade = new(0.55f, 0.45f, 0.35f, 0.35f), blue = new(0.25f, 0.42f, 0.62f, 0.6f);
            // murs en perspective
            p.WashPoly(lime, 0.01f, V(0.05f, 0.02f), V(0.38f, 0.3f * h), V(0.38f, 0.82f * h), V(0.05f, 0.98f * h));
            p.WashPoly(shade, 0.01f, V(0.95f, 0.02f), V(0.62f, 0.3f * h), V(0.62f, 0.82f * h), V(0.95f, 0.98f * h));
            p.Poly(0.004f, V(0.05f, 0.02f), V(0.38f, 0.3f * h), V(0.62f, 0.3f * h), V(0.95f, 0.02f));
            p.Line(V(0.38f, 0.3f * h), V(0.38f, 0.82f * h), 0.004f); p.Line(V(0.62f, 0.3f * h), V(0.62f, 0.82f * h), 0.004f);
            // le sabat : une pièce posée sur un arc, au-dessus de la ruelle
            p.WashPoly(new Color(0.85f, 0.7f, 0.45f, 0.55f), 0.01f, V(0.38f, 0.55f * h), V(0.62f, 0.55f * h), V(0.62f, 0.8f * h), V(0.38f, 0.8f * h));
            p.Arc(V(0.5f, 0.48f * h), 0.12f, 0f, 180f, 0.005f);
            p.Line(V(0.38f, 0.8f * h), V(0.62f, 0.8f * h), 0.004f);
            p.WashPoly(blue, 0.008f, V(0.47f, 0.64f * h), V(0.53f, 0.64f * h), V(0.53f, 0.72f * h), V(0.47f, 0.72f * h));
            // une porte bleue cloutée sur le mur de gauche
            p.WashPoly(blue, 0.008f, V(0.15f, 0.12f * h), V(0.27f, 0.2f * h), V(0.27f, 0.52f * h), V(0.15f, 0.5f * h));
            p.Poly(0.0035f, V(0.15f, 0.12f * h), V(0.15f, 0.5f * h), V(0.27f, 0.52f * h), V(0.27f, 0.2f * h));
            for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) p.Circle(V(0.18f + j * 0.05f, (0.22f + i * 0.07f) * h), 0.004f, 0.002f);
            return SaveChallengeSprite("HC_Illustration_Ruelles", W, H, p.Render(InkBrown, 47));
        }
    }
}

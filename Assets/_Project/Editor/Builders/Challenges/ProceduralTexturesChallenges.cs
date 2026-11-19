using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Illustrations de la Phase 1, dessinées en code « à l'encre et à l'aquarelle » (aucune ressource tierce) :
    /// pictogrammes des cinq étapes de la chéchia, illustration de la carte patrimoine, disque doux, médaillon de la jauge.
    /// Un petit peintre vectoriel : des traits (distance à des segments / arcs) pour l'encre, des aplats bruités pour le lavis.
    /// Placeholders soignés : chaque sprite peut être remplacé par une vraie illustration du même nom.
    /// </summary>
    public static partial class ProceduralTextures
    {
        public const string ChallengeUIFolder = "Assets/_Project/UI/Textures/Challenges";

        // =================================================================== peintre
        class InkPainter
        {
            readonly int _w, _h;
            readonly List<(Func<Vector2, float> sdf, float width)> _ink = new();
            readonly List<(Func<Vector2, float> sdf, Color color, float soft)> _wash = new();
            public InkPainter(int w, int h) { _w = w; _h = h; }

            // coordonnées normalisées : (0,0) en bas à gauche, (1, h/w) en haut à droite
            public void Line(Vector2 a, Vector2 b, float w) => _ink.Add((p => SegDist(p, a, b), w));
            public void Poly(float w, params Vector2[] pts) { for (int i = 0; i < pts.Length - 1; i++) Line(pts[i], pts[i + 1], w); }
            public void Circle(Vector2 c, float r, float w) => _ink.Add((p => Mathf.Abs((p - c).magnitude - r), w));
            public void Ellipse(Vector2 c, float rx, float ry, float w) => _ink.Add((p => Mathf.Abs(EllipseNorm(p, c, rx, ry) - 1f) * Mathf.Min(rx, ry), w));
            public void Arc(Vector2 c, float r, float a0, float a1, float w) => _ink.Add((p =>
            {
                Vector2 d = p - c; float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (InArc(a, a0, a1)) return Mathf.Abs(d.magnitude - r);
                Vector2 e0 = c + Dir(a0) * r, e1 = c + Dir(a1) * r;
                return Mathf.Min((p - e0).magnitude, (p - e1).magnitude);
            }, w));
            public void WashEllipse(Vector2 c, float rx, float ry, Color col, float soft = 0.02f) => _wash.Add((p => (EllipseNorm(p, c, rx, ry) - 1f) * Mathf.Min(rx, ry), col, soft));
            public void WashPoly(Color col, float soft, params Vector2[] pts) => _wash.Add((p => PolyDist(p, pts), col, soft));

            public Color[] Render(Color ink, int seed)
            {
                var px = new Color[_w * _h];
                float inv = 1f / _w;
                for (int y = 0; y < _h; y++)
                    for (int x = 0; x < _w; x++)
                    {
                        var p = new Vector2((x + 0.5f) * inv, (y + 0.5f) * inv);
                        float n = Fbm(x / (float)_w, y / (float)_h, 6, 4, seed);
                        // lavis : couleur douce, bords irréguliers, granulation
                        Color c = new Color(0, 0, 0, 0);
                        foreach (var w in _wash)
                        {
                            float d = w.sdf(p) + (n - 0.5f) * 0.02f;
                            float a = Mathf.Clamp01(0.5f - d / w.soft) * w.color.a * (0.75f + 0.35f * n);
                            c = Over(c, new Color(w.color.r, w.color.g, w.color.b, a));
                        }
                        // encre : trait légèrement tremblé, plus dense au centre
                        float inkA = 0;
                        foreach (var l in _ink)
                        {
                            float d = l.sdf(p) - l.width * (0.85f + 0.3f * n);
                            inkA = Mathf.Max(inkA, Mathf.Clamp01(0.5f - d * _w * 0.9f));
                        }
                        inkA *= 0.86f + 0.14f * n;
                        c = Over(c, new Color(ink.r, ink.g, ink.b, inkA));
                        px[y * _w + x] = c;
                    }
                return px;
            }

            static Color Over(Color dst, Color src)
            {
                float a = src.a + dst.a * (1 - src.a);
                if (a < 1e-5f) return new Color(0, 0, 0, 0);
                Color c = (src * src.a + dst * dst.a * (1 - src.a)) / a;
                c.a = a; return c;
            }
            static Vector2 Dir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            static bool InArc(float a, float a0, float a1)
            {
                float span = Mathf.Repeat(a1 - a0, 360f), rel = Mathf.Repeat(a - a0, 360f);
                return rel <= span;
            }
            static float EllipseNorm(Vector2 p, Vector2 c, float rx, float ry) { var d = p - c; return Mathf.Sqrt(d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry)); }
            static float SegDist(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                return (p - (a + ab * t)).magnitude;
            }
            static float PolyDist(Vector2 p, Vector2[] v)
            {
                float d = float.MaxValue; bool inside = false;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
                {
                    d = Mathf.Min(d, SegDist(p, v[i], v[j]));
                    if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x) inside = !inside;
                }
                return inside ? -d : d;
            }
        }

        static readonly Color InkBrown = new(0.16f, 0.1f, 0.06f);
        static readonly Color WashRed = new(0.64f, 0.13f, 0.11f, 0.75f);
        static readonly Color WashWater = new(0.35f, 0.55f, 0.65f, 0.45f);
        static readonly Color WashWool = new(0.85f, 0.78f, 0.62f, 0.7f);
        static readonly Color WashGreen = new(0.45f, 0.55f, 0.35f, 0.55f);
        static readonly Color WashWood = new(0.6f, 0.42f, 0.24f, 0.6f);

        static Sprite SaveChallengeSprite(string name, int w, int h, Color[] px) =>
            SaveSpriteIn(ChallengeUIFolder, name, w, h, px);

        static Sprite SaveSpriteIn(string folder, string name, int w, int h, Color[] px)
        {
            MedinaAssetUtil.SaveTexture(folder, name, w, h, px, MedinaAssetUtil.TexKind.AlbedoAlpha, true);
            string path = $"{folder}/{name}.png";
            var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            imp.textureType = UnityEditor.TextureImporterType.Sprite;
            imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Vector2 V(float x, float y) => new(x, y);

        // =================================================================== sprites utilitaires
        public static Sprite UIDot()
        {
            const int S = 64; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float d = new Vector2(x + 0.5f - S / 2f, y + 0.5f - S / 2f).magnitude / (S / 2f);
                float a = Mathf.Clamp01((1f - d) * 6f);           // disque net au bord doux
                px[y * S + x] = new Color(1, 1, 1, a);
            }
            return SaveSpriteIn(UIFolder, "UI_Dot", S, S, px);
        }

        /// <summary>Médaillon (anneau gravé) des cases de fragments de la jauge.</summary>
        public static Sprite UIMedallion()
        {
            const int S = 128; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float d = new Vector2(x + 0.5f - S / 2f, y + 0.5f - S / 2f).magnitude / (S / 2f);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) * 22f);
                float fill = Mathf.Clamp01((0.84f - d) * 30f) * 0.28f;
                float dots = 0;
                float ang = Mathf.Atan2(y - S / 2f, x - S / 2f);
                if (Mathf.Abs(d - 0.9f) < 0.08f) dots = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sin(ang * 8f)) * 3f) * 0.3f;
                px[y * S + x] = new Color(1, 1, 1, Mathf.Max(ring, Mathf.Max(fill, dots)));
            }
            return SaveSpriteIn(UIFolder, "UI_Medallion", S, S, px);
        }

        // =================================================================== étapes de la chéchia (256 × 256)
        public static Sprite[] ChechiaStepIcons() => new[]
        {
            Icon("UI_Chechia_1_Tricot", p =>
            {
                p.WashEllipse(V(0.36f, 0.36f), 0.2f, 0.19f, WashWool);
                p.Circle(V(0.36f, 0.36f), 0.19f, 0.008f);
                for (int i = 0; i < 4; i++) p.Arc(V(0.36f, 0.36f), 0.05f + i * 0.035f, 200 + i * 20, 340 + i * 15, 0.005f); // fil enroulé
                p.Line(V(0.42f, 0.18f), V(0.86f, 0.86f), 0.009f); p.Line(V(0.62f, 0.14f), V(0.62f, 0.9f), 0.009f);  // aiguilles
                p.Circle(V(0.86f, 0.86f), 0.018f, 0.007f); p.Circle(V(0.62f, 0.9f), 0.018f, 0.007f);
                for (int i = 0; i < 5; i++) p.Arc(V(0.7f + 0.0f, 0.5f + i * 0.06f), 0.03f, 180, 360, 0.006f);       // mailles
                p.Poly(0.005f, V(0.48f, 0.5f), V(0.56f, 0.62f), V(0.66f, 0.62f));
            }),
            Icon("UI_Chechia_2_Foulage", p =>
            {
                p.WashPoly(WashWater, 0.02f, V(0.14f, 0.42f), V(0.86f, 0.42f), V(0.78f, 0.14f), V(0.22f, 0.14f));
                p.Poly(0.009f, V(0.1f, 0.46f), V(0.22f, 0.12f), V(0.78f, 0.12f), V(0.9f, 0.46f));                    // bassin
                p.Line(V(0.08f, 0.46f), V(0.92f, 0.46f), 0.009f);
                for (int i = 0; i < 3; i++) p.Arc(V(0.3f + i * 0.2f, 0.36f), 0.07f, 20, 160, 0.006f);                 // vaguelettes
                foreach (var c in new[] { V(0.3f, 0.58f), V(0.5f, 0.66f), V(0.66f, 0.56f), V(0.42f, 0.74f) }) p.Circle(c, 0.03f, 0.005f); // savon
                p.WashEllipse(V(0.5f, 0.3f), 0.16f, 0.06f, WashRed);                                                  // le bonnet dans l'eau
                p.Ellipse(V(0.5f, 0.3f), 0.16f, 0.06f, 0.006f);
            }),
            Icon("UI_Chechia_3_Cardage", p =>
            {
                p.WashEllipse(V(0.5f, 0.64f), 0.13f, 0.17f, WashGreen);
                p.Ellipse(V(0.5f, 0.64f), 0.13f, 0.17f, 0.008f);                                                     // tête de chardon
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f * Mathf.PI * 2; var c = V(0.5f, 0.64f);
                    var d = new Vector2(Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.17f);
                    p.Line(c + d, c + d * 1.32f, 0.005f);                                                             // épines
                }
                for (int i = 0; i < 4; i++) p.Line(V(0.4f + i * 0.065f, 0.52f), V(0.44f + i * 0.065f, 0.76f), 0.004f); // écailles
                p.Line(V(0.5f, 0.47f), V(0.5f, 0.12f), 0.009f);                                                       // tige
                p.Poly(0.006f, V(0.5f, 0.28f), V(0.36f, 0.36f), V(0.3f, 0.32f));
                p.Poly(0.006f, V(0.5f, 0.22f), V(0.66f, 0.3f), V(0.72f, 0.26f));
            }),
            Icon("UI_Chechia_4_Teinture", p =>
            {
                p.WashPoly(WashRed, 0.015f, V(0.22f, 0.56f), V(0.78f, 0.56f), V(0.72f, 0.2f), V(0.28f, 0.2f));
                p.Poly(0.009f, V(0.18f, 0.6f), V(0.26f, 0.18f), V(0.74f, 0.18f), V(0.82f, 0.6f));                     // chaudron
                p.Ellipse(V(0.5f, 0.6f), 0.32f, 0.05f, 0.008f);
                p.Line(V(0.3f, 0.18f), V(0.26f, 0.1f), 0.008f); p.Line(V(0.7f, 0.18f), V(0.74f, 0.1f), 0.008f);
                for (int i = 0; i < 3; i++) p.Poly(0.005f, V(0.36f + i * 0.14f, 0.7f), V(0.33f + i * 0.14f, 0.78f), V(0.38f + i * 0.14f, 0.86f)); // vapeur
                p.Line(V(0.6f, 0.62f), V(0.84f, 0.9f), 0.008f);                                                       // bâton
            }),
            Icon("UI_Chechia_5_Forme", p =>
            {
                p.WashPoly(WashWood, 0.015f, V(0.3f, 0.12f), V(0.7f, 0.12f), V(0.7f, 0.42f), V(0.3f, 0.42f));
                p.Poly(0.008f, V(0.3f, 0.12f), V(0.7f, 0.12f), V(0.7f, 0.42f));                                       // forme en bois (kaleb)
                p.Line(V(0.3f, 0.12f), V(0.3f, 0.42f), 0.008f);
                p.WashPoly(WashRed, 0.015f, V(0.27f, 0.42f), V(0.73f, 0.42f), V(0.69f, 0.7f), V(0.31f, 0.7f));
                p.Poly(0.008f, V(0.27f, 0.42f), V(0.31f, 0.7f), V(0.69f, 0.7f), V(0.73f, 0.42f), V(0.27f, 0.42f));    // la chéchia
                p.Ellipse(V(0.5f, 0.7f), 0.19f, 0.03f, 0.006f);
                p.Poly(0.007f, V(0.5f, 0.72f), V(0.62f, 0.8f), V(0.74f, 0.66f), V(0.76f, 0.5f));                      // gland de soie
                for (int i = 0; i < 3; i++) p.Line(V(0.76f, 0.5f), V(0.72f + i * 0.04f, 0.4f), 0.004f);
            }),
        };

        static Sprite Icon(string name, Action<InkPainter> draw)
        {
            const int S = 256;
            var p = new InkPainter(S, S);
            draw(p);
            return SaveChallengeSprite(name, S, S, p.Render(InkBrown, name.GetHashCode() & 0xffff));
        }

        // =================================================================== illustration de la carte patrimoine (512 × 384)
        public static Sprite HeritageChechia()
        {
            const int W = 512, H = 384;
            var p = new InkPainter(W, H);
            float h = H / (float)W; // hauteur normalisée (0.75)
            // étagère de la vitrine et rangée de chéchias
            p.WashPoly(WashWood, 0.02f, V(0.04f, 0.5f * h), V(0.96f, 0.5f * h), V(0.96f, 0.47f * h), V(0.04f, 0.47f * h));
            p.Line(V(0.04f, 0.5f * h), V(0.96f, 0.5f * h), 0.004f);
            for (int i = 0; i < 6; i++)
            {
                float x = 0.1f + i * 0.155f;
                p.WashPoly(new Color(WashRed.r, WashRed.g, WashRed.b, 0.55f), 0.012f, V(x - 0.05f, 0.5f * h), V(x + 0.05f, 0.5f * h), V(x + 0.042f, 0.64f * h), V(x - 0.042f, 0.64f * h));
                p.Poly(0.0035f, V(x - 0.05f, 0.5f * h), V(x - 0.042f, 0.64f * h), V(x + 0.042f, 0.64f * h), V(x + 0.05f, 0.5f * h));
            }
            // la grande chéchia sur sa forme, au premier plan
            p.WashPoly(WashWood, 0.02f, V(0.38f, 0.06f * h), V(0.62f, 0.06f * h), V(0.62f, 0.2f * h), V(0.38f, 0.2f * h));
            p.Poly(0.005f, V(0.38f, 0.2f * h), V(0.38f, 0.06f * h), V(0.62f, 0.06f * h), V(0.62f, 0.2f * h));
            p.WashPoly(WashRed, 0.015f, V(0.35f, 0.2f * h), V(0.65f, 0.2f * h), V(0.62f, 0.4f * h), V(0.38f, 0.4f * h));
            p.Poly(0.006f, V(0.35f, 0.2f * h), V(0.38f, 0.4f * h), V(0.62f, 0.4f * h), V(0.65f, 0.2f * h), V(0.35f, 0.2f * h));
            p.Ellipse(V(0.5f, 0.4f * h), 0.12f, 0.018f, 0.004f);
            p.Poly(0.0045f, V(0.5f, 0.41f * h), V(0.58f, 0.46f * h), V(0.67f, 0.38f * h), V(0.68f, 0.28f * h));
            for (int i = 0; i < 4; i++) p.Line(V(0.68f, 0.28f * h), V(0.65f + i * 0.02f, 0.2f * h), 0.0028f);
            // chardon et peigne posés à côté
            p.WashEllipse(V(0.2f, 0.16f * h), 0.04f, 0.055f, WashGreen);
            p.Ellipse(V(0.2f, 0.16f * h), 0.04f, 0.055f, 0.004f);
            p.Line(V(0.2f, 0.1f * h), V(0.27f, 0.02f * h), 0.004f);
            p.WashEllipse(V(0.82f, 0.13f * h), 0.08f, 0.05f, WashWool);
            p.Ellipse(V(0.82f, 0.13f * h), 0.08f, 0.05f, 0.004f);
            for (int i = 0; i < 3; i++) p.Arc(V(0.82f, 0.13f * h), 0.025f + i * 0.018f, 190, 330, 0.003f);
            return SaveChallengeSprite("HC_Illustration_Chechia", W, H, p.Render(InkBrown, 77));
        }
    }
}

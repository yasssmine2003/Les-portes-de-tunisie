using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Maillage = PortesDeTunisie.Sahara.EditorTools.MatmataSA.Maillage;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Oasis inspirée de Ksar Ghilane : une source chaude dans un creux entre les dunes, son bassin naturel et le ruisseau
    /// qui s'en échappe, une palmeraie de dattiers à plusieurs étages, roseaux, sol tassé et humide, un abri de palmes.
    /// Décor seulement. Les palmiers sont groupés en quelques maillages (deux niveaux de détail), l'eau est un seul plan
    /// transparent dont les rides défilent (EauOasis).
    /// </summary>
    public static class OasisSA
    {
        public static readonly Vector2 Centre = new Vector2(0f, 440f);
        public const float Rayon = 62f;
        public const string DossierArt = "Assets/Sahara/Art/Oasis";
        public const string DossierMaillages = "Assets/Sahara/Scenes/Sahara_GrandErg_Douz/Oasis";

        static float Lisse(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float Pn(float x, float z) => Mathf.PerlinNoise(x + 731.3f, z + 517.9f);

        // ================================================================== plan de l'oasis
        static float? _sol;
        /// <summary>Niveau moyen du fond du creux (relief d'origine).</summary>
        public static float Sol
        {
            get
            {
                if (_sol == null) { float s = 0; int n = 0; for (float a = -25; a <= 25; a += 5) for (float b = -25; b <= 25; b += 5) { s += DunesSA.Hauteur(Centre.x + a, Centre.y + b); n++; } _sol = s / n; }
                return _sol.Value;
            }
        }
        public static float Eau => Sol - 0.32f;

        /// <summary>Contour du bassin (rayon selon l'angle, en étoile) : forme naturelle allongée.</summary>
        public static float RayonBassin(float th) => 12.5f * (1f + 0.24f * Mathf.Sin(2f * th + 1.1f) + 0.12f * Mathf.Sin(3f * th + 2.3f) + 0.06f * Mathf.Sin(5f * th + 0.4f) + 0.03f * Mathf.Sin(9f * th));
        static float Th(Vector2 l) => Mathf.Atan2(l.x, l.y);
        /// <summary>Distance (approchée) au bord du bassin, négative dans l'eau.</summary>
        public static float DistanceRive(Vector2 l) => l.magnitude - RayonBassin(Th(l));

        // le ruisseau : part du bassin vers le sud-est, serpente entre les palmiers
        static List<Vector2> _ruisseau;
        public static List<Vector2> Ruisseau
        {
            get
            {
                if (_ruisseau != null) return _ruisseau;
                _ruisseau = new List<Vector2>();
                float th0 = 150f * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Sin(th0), Mathf.Cos(th0)); var perp = new Vector2(dir.y, -dir.x);
                float r0 = RayonBassin(th0) - 1.5f;
                for (int i = 0; i <= 40; i++)
                {
                    float s = i / 40f * 38f;
                    _ruisseau.Add(dir * (r0 + s) + perp * (2.2f * Mathf.Sin(s * 0.17f) + 1.2f * Mathf.Sin(s * 0.41f + 1f)) * Lisse(0f, 6f, s));
                }
                return _ruisseau;
            }
        }
        static (float d, float t) DistanceRuisseau(Vector2 l)
        {
            var r = Ruisseau; float best = 1e9f, bt = 0;
            for (int i = 0; i < r.Count - 1; i++)
            {
                var a = r[i]; var b = r[i + 1]; var ab = b - a;
                float u = Mathf.Clamp01(Vector2.Dot(l - a, ab) / ab.sqrMagnitude);
                float d = Vector2.Distance(l, a + ab * u);
                if (d < best) { best = d; bt = (i + u) / (r.Count - 1); }
            }
            return (best, bt);
        }
        static float NiveauRuisseau(float t) => Eau - 0.04f - 0.5f * t;

        // sentiers de sable entre les palmiers (vers le bassin, vers l'abri)
        public static readonly Vector2[][] Sentiers =
        {
            new[] { new Vector2(-62f, -38f), new Vector2(-42f, -27f), new Vector2(-27f, -16f), new Vector2(-15f, -9f) },
            new[] { new Vector2(-30f, -18f), new Vector2(-29f, -6f), new Vector2(-26f, 3f) },
            new[] { new Vector2(52f, 18f), new Vector2(34f, 10f), new Vector2(17f, 6f) },
        };
        public static readonly Vector2 Abri = new Vector2(-25f, 8f);
        public static readonly Vector2 Affleurement = new Vector2(30f, 44f);

        static float DistanceSentier(Vector2 l)
        {
            float best = 1e9f;
            foreach (var s in Sentiers)
                for (int i = 0; i < s.Length - 1; i++)
                {
                    var ab = s[i + 1] - s[i]; float u = Mathf.Clamp01(Vector2.Dot(l - s[i], ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, Vector2.Distance(l, s[i] + ab * u));
                }
            return best;
        }

        public static bool Exclu(float x, float z, float marge = 0f) => Vector2.Distance(new Vector2(x, z), Centre) < Rayon + marge;

        /// <summary>Hauteur voulue du sol (repère monde), à partir du relief d'origine : relançable.</summary>
        static float HauteurVoulue(float x, float z, out float poids)
        {
            var l = new Vector2(x - Centre.x, z - Centre.y);
            float nat = DunesSA.Hauteur(x, z);
            float r = l.magnitude + 8f * (Pn(x / 40f, z / 40f) - 0.5f);
            poids = 1f - Lisse(42f, Rayon + 8f, r);
            if (poids <= 0f) return nat;
            // fond du creux : légères ondulations, il remonte doucement vers les dunes
            float fond = Sol + 0.35f * (Pn(x / 9f, z / 9f) - 0.5f) + 0.9f * Lisse(18f, 55f, r);
            float h = Mathf.Lerp(nat, fond, poids);
            // bassin
            float sd = DistanceRive(l);
            float berge = Eau - 0.08f + (h - (Eau - 0.08f)) * Lisse(0f, 6.5f, sd);
            if (sd < 0f) berge = Eau - 0.08f - 1.15f * Lisse(0f, 6f, -sd) - 0.2f * Pn(x / 3f, z / 3f);
            h = Mathf.Min(h, berge);
            // ruisseau
            var (dc, t) = DistanceRuisseau(l);
            if (dc < 6f)
            {
                float yc = NiveauRuisseau(t);
                float g = yc - 0.3f + (h - yc + 0.3f) * Lisse(0f, 1.9f, dc) + 0.7f * Lisse(0.9f, 1f, t);
                h = Mathf.Min(h, g);
            }
            return h;
        }

        // ================================================================== terrain
        public static string RetoucherTerrain(Terrain t)
        {
            var td = t.terrainData; Vector3 o = t.transform.position;
            float pas = td.size.x / (td.heightmapResolution - 1);
            float rayon = Rayon + 12f;
            int i0 = Mathf.FloorToInt((Centre.x - rayon - o.x) / pas), j0 = Mathf.FloorToInt((Centre.y - rayon - o.z) / pas);
            int n = Mathf.CeilToInt(2 * rayon / pas) + 1;
            var h = td.GetHeights(i0, j0, n, n); int touches = 0;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = o.x + (i0 + i) * pas, z = o.z + (j0 + j) * pas;
                    float y = HauteurVoulue(x, z, out float w);
                    if (w <= 0f) continue;
                    h[j, i] = (y - o.y) / td.size.y; touches++;
                }
            td.SetHeights(i0, j0, h);

            int iReg = Array.FindIndex(td.terrainLayers, l => l != null && l.name.Contains("RegTasse"));
            if (iReg >= 0)
            {
                float pa = td.size.x / td.alphamapResolution;
                int a0 = Mathf.FloorToInt((Centre.x - rayon - o.x) / pa), b0 = Mathf.FloorToInt((Centre.y - rayon - o.z) / pa);
                int na = Mathf.CeilToInt(2 * rayon / pa);
                var al = td.GetAlphamaps(a0, b0, na, na); int nc = td.alphamapLayers;
                for (int b = 0; b < na; b++)
                    for (int a = 0; a < na; a++)
                    {
                        float x = o.x + (a0 + a + 0.5f) * pa, z = o.z + (b0 + b + 0.5f) * pa;
                        var l = new Vector2(x - Centre.x, z - Centre.y);
                        float sd = DistanceRive(l) + 6f * (Pn(x / 8f, z / 8f) - 0.5f);
                        // terre tassée et sombre sous la palmeraie, plus dense près de l'eau ; sentiers de sable clair
                        float w = Mathf.Max(0.95f * (1f - Lisse(4f, 26f, sd)), 0.6f * (1f - Lisse(30f, 46f, l.magnitude + 10f * (Pn(x / 15f, z / 15f) - 0.5f))));
                        w = Mathf.Max(w, 0.9f * (1f - Lisse(1.5f, 6f, DistanceRuisseau(l).d)));
                        w *= Lisse(1.0f, 2.6f, DistanceSentier(l) + 1.2f * (Pn(x / 2f, z / 2f) - 0.5f));
                        float ancien = al[b, a, iReg];
                        if (w <= ancien) continue;
                        float reste = 1f - ancien, k = reste > 1e-4f ? (1f - w) / reste : 0f;
                        for (int c = 0; c < nc; c++) al[b, a, c] = c == iReg ? w : al[b, a, c] * k;
                    }
                td.SetAlphamaps(a0, b0, al);
            }
            EditorUtility.SetDirty(td);
            return $"terrain de l'oasis retouché ({touches} points), eau à {Eau:0.00} m";
        }

        // ================================================================== matériaux
        static Texture2D Tex(string nom, bool normale = false, bool alpha = false, int max = 1024)
        {
            string p = $"{DossierArt}/Textures/{nom}.png";
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) throw new Exception("Texture absente : " + p);
            bool change = false;
            var type = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; change = true; }
            if (imp.maxTextureSize != max) { imp.maxTextureSize = max; change = true; }
            if (alpha && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; change = true; }
            if (alpha && !imp.mipMapsPreserveCoverage) { imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.45f; change = true; }
            if (imp.textureCompression != TextureImporterCompression.CompressedHQ) { imp.textureCompression = TextureImporterCompression.CompressedHQ; change = true; }
            if (change) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        enum Mode { Opaque, Decoupe, Transparent }

        static Material Mat(string nom, Texture2D tex, Color teinte, float lisse, Mode mode, bool deuxFaces = false, Texture2D normale = null, float relief = 1f)
        {
            MedinaAssetUtil.EnsureFolder(DossierArt);
            string chemin = $"{DossierArt}/M_OA_{nom}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0f);
            if (normale != null) { m.SetTexture("_BumpMap", normale); m.SetFloat("_BumpScale", relief); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetFloat("_Cull", deuxFaces ? 0f : 2f);
            m.SetFloat("_AlphaClip", mode == Mode.Decoupe ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.45f);
            if (mode == Mode.Decoupe) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            if (mode == Mode.Transparent)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
            }
            else
            {
                m.SetFloat("_Surface", 0f); m.SetFloat("_SrcBlend", 1f); m.SetFloat("_DstBlend", 0f); m.SetFloat("_ZWrite", 1f);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", mode == Mode.Decoupe ? "TransparentCutout" : "Opaque");
                m.renderQueue = mode == Mode.Decoupe ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
                m.SetShaderPassEnabled("ShadowCaster", true); m.SetShaderPassEnabled("DepthOnly", true);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public class Materiaux
        {
            public Material stipe, palmeA, palmeB, seche, dattes, eau, berge, roseau, herbe, pierre;
            public Material[] Palmier => new[] { stipe, palmeA, palmeB, seche, dattes };
            public Material[] objets;   // 0 terre cuite, 1 alfa, 2 margoum, 3 bois, 4 cailloux, 5 palme sèche, 6 cendre, 7 pierre
        }

        public static Materiaux Materiaux_()
        {
            var mm = MatmataSA.Materiaux_();
            var blanc = Texture2D.whiteTexture;
            var palme = Tex("T_OA_Palme", alpha: true); var seche = Tex("T_OA_PalmeSeche", alpha: true, max: 512);
            var r = new Materiaux
            {
                stipe = Mat("Stipe", Tex("T_OA_Stipe_Albedo", max: 512), Color.white, 0.12f, Mode.Opaque, normale: Tex("T_OA_Stipe_Normal", normale: true, max: 512), relief: 1.2f),
                palmeA = Mat("Palme", palme, Color.white, 0.28f, Mode.Decoupe, true),
                palmeB = Mat("Palme_Glauque", palme, new Color(0.92f, 0.98f, 0.95f), 0.32f, Mode.Decoupe, true),
                seche = Mat("Palme_Seche", seche, Color.white, 0.1f, Mode.Decoupe, true),
                dattes = Mat("Dattes", blanc, new Color(0.40f, 0.24f, 0.11f), 0.35f, Mode.Opaque),
                eau = Mat("Eau", blanc, new Color(0.25f, 0.34f, 0.27f, 0.66f), 0.93f, Mode.Transparent, normale: Tex("T_OA_Eau_Normal", normale: true, max: 512), relief: 0.35f),
                berge = Mat("Berge_Humide", Tex("T_OA_Berge", max: 512), Color.white, 0.55f, Mode.Transparent),
                roseau = Mat("Roseau", blanc, new Color(0.50f, 0.53f, 0.30f), 0.25f, Mode.Opaque, true),
                pierre = AssetDatabase.LoadAssetAtPath<Material>(KsarSA.DossierArt + "/M_KS_Pierre.mat") ?? mm.pierre,
            };
            // rides croisées : la carte de détail défile dans l'autre sens (EauOasis)
            r.eau.SetTexture("_DetailNormalMap", Tex("T_OA_Eau_Normal", normale: true, max: 512)); r.eau.SetFloat("_DetailNormalMapScale", 0.25f);
            r.eau.SetTexture("_DetailAlbedoMap", null); r.eau.EnableKeyword("_DETAIL_MULX2");
            r.eau.SetTextureScale("_BaseMap", Vector2.one * 0.085f); r.eau.SetTextureScale("_DetailAlbedoMap", Vector2.one * 0.23f);
            var drinn = AssetDatabase.LoadAssetAtPath<Material>("Assets/Sahara/Art/Vegetation/M_SA_Drinn.mat");
            string cheminHerbe = $"{DossierArt}/M_OA_Herbe.mat";
            var herbe = AssetDatabase.LoadAssetAtPath<Material>(cheminHerbe);
            if (herbe == null && drinn != null) { herbe = new Material(drinn); AssetDatabase.CreateAsset(herbe, cheminHerbe); }
            if (herbe != null) { herbe.CopyPropertiesFromMaterial(drinn); herbe.SetColor("_BaseColor", new Color(0.78f, 0.98f, 0.62f)); EditorUtility.SetDirty(herbe); }
            r.herbe = herbe;
            var cendre = mm.fond;
            r.objets = new[] { mm.terreCuite, mm.halfa, mm.margoum, mm.bois, mm.pierre, r.seche, cendre, r.pierre };
            AssetDatabase.SaveAssets();
            return r;
        }

        // ================================================================== dattier
        public class Palmier { public Vector3 pied; public float hauteur, inclinaison, azimut; public int graine; public bool seches, verteB; }

        /// <summary>Sous-maillages : 0 stipe, 1 palmes A, 2 palmes B, 3 palmes sèches, 4 dattes.</summary>
        public static void Dattier(Maillage m, Palmier p, Vector3 origine, bool detail)
        {
            var r = new System.Random(p.graine); float R() => (float)r.NextDouble();
            Vector3 o = p.pied - origine;
            var dIncl = new Vector3(Mathf.Sin(p.azimut), 0, Mathf.Cos(p.azimut));
            float H = p.hauteur, dec = H * Mathf.Sin(p.inclinaison);
            Vector3 C(float t) => o + Vector3.up * (H * t - 0.35f) + dIncl * (dec * Mathf.Pow(t, 1.5f)) + new Vector3(0.15f * Mathf.Sin(t * 5f + p.graine), 0, 0.15f * Mathf.Cos(t * 4f + p.graine)) * t;
            Vector3 T(float t) => (C(Mathf.Min(1f, t + 0.01f)) - C(Mathf.Max(0f, t - 0.01f))).normalized;

            // stipe : évasé au pied, bases de palmes en losanges
            int cotes = detail ? 10 : 6, anneaux = detail ? 14 : 6;
            var id = new int[anneaux + 1, cotes + 1];
            for (int k = 0; k <= anneaux; k++)
            {
                float t = k / (float)anneaux; var c = C(t); var tg = T(t);
                var s = Vector3.Cross(tg, Vector3.forward).normalized; var nn = Vector3.Cross(tg, s);
                float ray = Mathf.Lerp(0.30f, 0.24f, t) + 0.16f * Mathf.Exp(-t * H / 0.6f) + 0.05f * Lisse(0.93f, 1f, t);
                for (int a = 0; a <= cotes; a++)
                {
                    float an = a / (float)cotes * Mathf.PI * 2f;
                    id[k, a] = m.Sommet(c + (s * Mathf.Cos(an) + nn * Mathf.Sin(an)) * ray * (1f + 0.04f * Mathf.Sin(an * 3f + k)), new Vector2(a / (float)cotes * 2f, t * H / 1.7f));
                }
            }
            for (int k = 0; k < anneaux; k++)
                for (int a = 0; a < cotes; a++)
                {
                    var mil = (m.v[id[k, a]] + m.v[id[k + 1, a + 1]]) * 0.5f;
                    m.Quad(0, id[k, a], id[k, a + 1], id[k + 1, a + 1], id[k + 1, a], mil - C((k + 0.5f) / anneaux));
                }
            var sommet = C(1f); var axe = T(1f);
            // cœur : bourrelet de bases de palmes au sommet
            var coeur = new List<Vector2> { new(0.24f, -0.9f), new(0.42f, -0.5f), new(0.38f, -0.1f), new(0.22f, 0.25f), new(0.05f, 0.45f), new(0.001f, 0.46f) };
            m.Tour(0, sommet, coeur, cotes, 2f, 1.2f, p.graine);

            // palmes vertes en spirale (angle d'or) : les jeunes dressées, les anciennes retombantes
            int n = detail ? 34 + r.Next(8) : 18;
            int rangs = detail ? 7 : 4;
            for (int i = 0; i < n; i++)
            {
                float f = (i + R() * 0.5f) / n;
                float az = i * 137.5f * Mathf.Deg2Rad * (detail ? 1f : 2f) + R() * 0.3f;
                float el = Mathf.Lerp(68f, -22f, f) + (R() - 0.5f) * 16f;
                float L = Mathf.Lerp(2.4f, 4.3f, Mathf.Sqrt(f)) * (0.85f + 0.3f * R()) * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(H / 9f));
                var horiz = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az));
                var depart = sommet - axe * (0.15f + 0.55f * f) + horiz * 0.22f;
                Fronde(m, (i + p.graine) % 3 == 0 && p.verteB ? 2 : 1, depart, horiz, el, L, Mathf.Lerp(0.05f, 0.16f, f) * (0.8f + 0.4f * R()), 0.5f, rangs, detail ? 0.25f : 0.3f);
            }
            // jupe de palmes sèches pendantes (palmiers non élagués)
            if (p.seches)
            {
                int ns = detail ? 7 + r.Next(5) : 4;
                for (int i = 0; i < ns; i++)
                {
                    float az = R() * Mathf.PI * 2f; var horiz = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az));
                    Fronde(m, 3, sommet - axe * (0.8f + 0.6f * R()) + horiz * 0.25f, horiz, -62f - 18f * R(), 2.4f + 0.8f * R(), 0.03f, 0.3f, detail ? 5 : 3, 0.14f);
                }
            }
            // régimes de dattes sous la couronne
            if (detail && H > 6.5f && p.graine % 5 < 2)
            {
                int nd = 2 + r.Next(3);
                for (int i = 0; i < nd; i++)
                {
                    float az = R() * Mathf.PI * 2f; var horiz = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az));
                    var a = sommet - axe * 0.55f + horiz * 0.3f; var b = a + horiz * 0.55f + Vector3.down * 0.25f;
                    MatmataSA.Rondin(m, 4, a, b, 0.035f, 5);
                    var grappe = new List<Vector2> { new(0.001f, 0f), new(0.07f, -0.04f), new(0.12f, -0.18f), new(0.11f, -0.36f), new(0.05f, -0.48f), new(0.001f, -0.5f) };
                    m.Tour(4, b, grappe.Select(q => new Vector2(q.x, q.y)).ToList(), 8, 3f, 0.3f, az, (an, y) => 1f + 0.12f * Mathf.Sin(an * 5f + y * 20f));
                }
            }
        }

        /// <summary>Palme : bande pliée en V le long d'un rachis qui s'incurve sous son poids.</summary>
        static void Fronde(Maillage m, int s, Vector3 depart, Vector3 horiz, float elevation, float L, float courbure, float pli, int rangs, float largeur)
        {
            float el = elevation * Mathf.Deg2Rad;
            var dir = (horiz * Mathf.Cos(el) + Vector3.up * Mathf.Sin(el)).normalized;
            var p = depart; float hw = L * largeur, cp = Mathf.Cos(pli), sp = Mathf.Sin(pli);
            int prec0 = -1, prec1 = -1, prec2 = -1;
            for (int k = 0; k <= rangs; k++)
            {
                float t = k / (float)rangs;
                var cote = Vector3.Cross(dir, Vector3.up); if (cote.sqrMagnitude < 1e-4f) cote = Vector3.Cross(dir, horiz); cote.Normalize();
                var haut = Vector3.Cross(cote, dir).normalized; if (haut.y < 0) haut = -haut;
                int a = m.Sommet(p - cote * hw * cp + haut * hw * sp, new Vector2(0f, t));
                int b = m.Sommet(p, new Vector2(0.5f, t));
                int c = m.Sommet(p + cote * hw * cp + haut * hw * sp, new Vector2(1f, t));
                if (k > 0) { m.Quad(s, prec0, prec1, b, a, haut); m.Quad(s, prec1, prec2, c, b, haut); }
                prec0 = a; prec1 = b; prec2 = c;
                p += dir * (L / rangs);
                dir = (dir + Vector3.down * courbure * (1f + t)).normalized;
            }
        }

        /// <summary>Rejet de dattier au pied des grands : une touffe de palmes sans stipe.</summary>
        internal static void Rejet(Maillage m, Vector3 o, float taille, int graine)
        {
            var r = new System.Random(graine);
            int n = 8 + r.Next(5);
            for (int i = 0; i < n; i++)
            {
                float az = i * 137.5f * Mathf.Deg2Rad + (float)r.NextDouble(); var horiz = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az));
                float f = i / (float)n;
                Fronde(m, 1, o + horiz * 0.08f, horiz, Mathf.Lerp(78f, 35f, f), taille * (0.7f + 0.4f * (float)r.NextDouble()), 0.07f + 0.08f * f, 0.5f, 4, 0.25f);
            }
        }

        // ================================================================== eau et berges
        public static Mesh Eau_(Vector3 origine)
        {
            var m = new Maillage(1);
            int na = 72, nr = 6;
            float y = Eau - origine.y;
            var id = new int[nr + 1, na + 1];
            Vector2 UV(Vector3 q) => new Vector2(q.x + origine.x, q.z + origine.z);
            int ic = m.Sommet(new Vector3(Centre.x - origine.x, y, Centre.y - origine.z), UV(new Vector3(Centre.x - origine.x, 0, Centre.y - origine.z)));
            for (int k = 1; k <= nr; k++)
                for (int a = 0; a <= na; a++)
                {
                    float th = a / (float)na * Mathf.PI * 2f, rr = (RayonBassin(th) + 0.9f) * k / nr;
                    var q = new Vector3(Centre.x + Mathf.Sin(th) * rr - origine.x, y, Centre.y + Mathf.Cos(th) * rr - origine.z);
                    id[k, a] = m.Sommet(q, UV(q));
                }
            for (int a = 0; a < na; a++) m.Tri(0, ic, id[1, a], id[1, a + 1], Vector3.up);
            for (int k = 1; k < nr; k++) for (int a = 0; a < na; a++) m.Quad(0, id[k, a], id[k, a + 1], id[k + 1, a + 1], id[k + 1, a], Vector3.up);
            // le ruisseau : bande d'eau qui descend doucement
            var rs = Ruisseau; int prev0 = -1, prev1 = -1;
            for (int i = 0; i < rs.Count; i++)
            {
                var a = rs[Mathf.Max(0, i - 1)]; var b = rs[Mathf.Min(rs.Count - 1, i + 1)];
                var d = (b - a).normalized; var pp = new Vector2(d.y, -d.x);
                float t = i / (float)(rs.Count - 1), yc = NiveauRuisseau(t) - origine.y, hw = 0.85f;
                var q0 = new Vector3(Centre.x + rs[i].x + pp.x * hw - origine.x, yc, Centre.y + rs[i].y + pp.y * hw - origine.z);
                var q1 = new Vector3(Centre.x + rs[i].x - pp.x * hw - origine.x, yc, Centre.y + rs[i].y - pp.y * hw - origine.z);
                int i0 = m.Sommet(q0, UV(q0)), i1 = m.Sommet(q1, UV(q1));
                if (i > 0) m.Quad(0, prev0, prev1, i1, i0, Vector3.up);
                prev0 = i0; prev1 = i1;
            }
            var mesh = m.Construire("SM_Oasis_Eau");
            mesh.normals = Enumerable.Repeat(Vector3.up, mesh.vertexCount).ToArray(); mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>Sol mouillé autour du bassin : anneau collé au terrain, assombri par une texture transparente.</summary>
        public static Mesh Berge(Vector3 origine, Func<float, float, float> sol)
        {
            var m = new Maillage(1);
            int na = 96, nr = 5;
            var id = new int[nr + 1, na + 1];
            for (int a = 0; a <= na; a++)
                for (int k = 0; k <= nr; k++)
                {
                    float th = a / (float)na * Mathf.PI * 2f, v = k / (float)nr;
                    float rr = RayonBassin(th) - 0.6f + v * 4.6f;
                    float x = Centre.x + Mathf.Sin(th) * rr, z = Centre.y + Mathf.Cos(th) * rr;
                    float y = Mathf.Max(sol(x, z), Eau + 0.01f) + 0.03f;
                    id[k, a] = m.Sommet(new Vector3(x, y, z) - origine, new Vector2(a / (float)na * 14f, v));
                }
            for (int k = 0; k < nr; k++) for (int a = 0; a < na; a++) m.Quad(0, id[k, a], id[k, a + 1], id[k + 1, a + 1], id[k + 1, a], Vector3.up);
            return m.Construire("SM_Oasis_Berge");
        }

        // ================================================================== placement
        public class Plan
        {
            public readonly List<Palmier> palmiers = new();
            public readonly List<(Vector3 p, float taille, int graine)> rejets = new();
            public readonly List<(Vector3 p, float r)> roseaux = new();
        }

        public static Plan Placer(Func<float, float, float> sol)
        {
            var plan = new Plan(); var r = new System.Random(77); float R() => (float)r.NextDouble();
            var pts = new List<Vector2>();
            bool Libre(Vector2 l, float marge)
            {
                if (DistanceRive(l) < marge) return false;
                if (DistanceRuisseau(l).d < marge + 0.6f) return false;
                if (DistanceSentier(l) < 2.0f) return false;
                if (Vector2.Distance(l, Abri) < 5.5f || Vector2.Distance(l, Affleurement) < 8f) return false;
                return true;
            }
            int essais = 0;
            while (plan.palmiers.Count < 92 && essais++ < 20000)
            {
                var l = new Vector2((R() * 2 - 1) * 60f, (R() * 2 - 1) * 60f);
                float sd = DistanceRive(l), rr = l.magnitude;
                if (rr > 56f) continue;
                // plus dense près de l'eau et au nord (abri des dunes), clairsemé vers le sable
                float dens = (1f - Lisse(6f, 40f, sd)) * (0.75f + 0.25f * Mathf.Cos(Th(l) - 0.3f)) * (0.6f + 0.6f * Pn(l.x / 18f, l.y / 18f));
                if (R() > dens) continue;
                if (!Libre(l, 2.2f)) continue;
                float esp = 3.3f + 2.5f * Lisse(10f, 40f, sd);
                if (pts.Any(q => Vector2.Distance(q, l) < esp)) continue;
                pts.Add(l);
                Ajouter(l);
                if (R() < 0.16f)
                {
                    // touffe : un second stipe né du même pied
                    float a = R() * 6.28f; var l2 = l + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.9f;
                    Ajouter(l2, 0.75f);
                }
                if (R() < 0.35f) { float a = R() * 6.28f; var l3 = l + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (1.1f + R()); plan.rejets.Add((P(l3), 1.2f + 1.2f * R(), r.Next())); }
            }
            void Ajouter(Vector2 l, float echelle = 1f)
            {
                var vers = l.normalized;
                float az = Mathf.Atan2(vers.x, vers.y) + (R() - 0.5f) * 2.2f;
                plan.palmiers.Add(new Palmier
                {
                    pied = P(l), hauteur = (6f + 9.5f * Mathf.Pow(R(), 0.8f)) * echelle, inclinaison = (R() * R() * 15f + 1f) * Mathf.Deg2Rad * (echelle < 1f ? 2f : 1f),
                    azimut = az, graine = r.Next(), seches = R() < 0.45f, verteB = R() < 0.5f,
                });
            }
            Vector3 P(Vector2 l) { float x = Centre.x + l.x, z = Centre.y + l.y; return new Vector3(x, sol(x, z), z); }

            // jeunes palmiers isolés aux franges
            for (int k = 0; k < 18; k++)
            {
                var l = new Vector2((R() * 2 - 1) * 55f, (R() * 2 - 1) * 55f);
                if (l.magnitude < 20f || l.magnitude > 54f || !Libre(l, 2f)) continue;
                plan.rejets.Add((P(l), 1.6f + 1.4f * R(), r.Next()));
            }
            // roseaux le long de la rive et du ruisseau
            for (int k = 0; k < 64; k++)
            {
                float th = R() * Mathf.PI * 2f; float rr = RayonBassin(th) + (R() - 0.35f) * 1.6f;
                var l = new Vector2(Mathf.Sin(th), Mathf.Cos(th)) * rr;
                if (DistanceSentier(l) < 2.5f) continue;
                plan.roseaux.Add((P(l), 0.6f + 0.7f * R()));
            }
            var rs = Ruisseau;
            for (int k = 0; k < 26; k++)
            {
                int i = r.Next(rs.Count - 2); var d = (rs[i + 1] - rs[i]).normalized; var pp = new Vector2(d.y, -d.x);
                var l = rs[i] + pp * ((R() < 0.5f ? -1f : 1f) * (1.0f + 0.8f * R()));
                plan.roseaux.Add((P(l), 0.5f + 0.5f * R()));
            }
            return plan;
        }

        /// <summary>Touffe de roseaux : lames effilées, légèrement couchées vers l'extérieur.</summary>
        public static void Roseaux(Maillage m, int s, Vector3 o, float rayon, int graine)
        {
            var r = new System.Random(graine); float R() => (float)r.NextDouble();
            int n = 10 + r.Next(8);
            for (int i = 0; i < n; i++)
            {
                float a = R() * 6.28f, d = R() * rayon * 0.6f;
                var pied = o + new Vector3(Mathf.Sin(a) * d, -0.05f, Mathf.Cos(a) * d);
                var pente = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (0.15f + 0.35f * R());
                float h = 0.9f + 1.2f * R(), w = 0.035f + 0.02f * R();
                var dir = (Vector3.up + pente).normalized; var cote = Vector3.Cross(dir, new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a))).normalized;
                cote = new Vector3(Mathf.Cos(a + R()), 0, -Mathf.Sin(a + R())) * w;
                var mi = pied + dir * h * 0.55f + pente * h * 0.15f; var top = pied + dir * h + pente * h * 0.4f;
                int i0 = m.Sommet(pied - cote, new Vector2(0, 0)), i1 = m.Sommet(pied + cote, new Vector2(1, 0));
                int i2 = m.Sommet(mi - cote * 0.7f, new Vector2(0, 0.5f)), i3 = m.Sommet(mi + cote * 0.7f, new Vector2(1, 0.5f));
                int i4 = m.Sommet(top, new Vector2(0.5f, 1));
                var n0 = Vector3.Cross(cote, dir);
                m.Quad(s, i0, i1, i3, i2, n0); m.Tri(s, i2, i3, i4, n0);
            }
        }

        static void Rocher(Maillage m, int s, Vector3 o, float r, float h, float g, int seg = 10)
        {
            var prof = new List<Vector2> { new(0.001f, -h * 0.3f), new(r * 0.95f, -h * 0.3f), new(r, h * 0.15f), new(r * 0.85f, h * 0.55f), new(r * 0.55f, h * 0.88f), new(r * 0.2f, h), new(0.001f, h * 1.01f) };
            m.Tour(s, o, prof, seg, 2.4f, 1.6f, g, (a, y) => 1f + 0.2f * Mathf.Sin(a * 2f + g) + 0.12f * Mathf.Sin(a * 3f + g * 1.7f) + 0.07f * Mathf.Sin(a * 5f + g * 0.3f) + 0.05f * Mathf.Sin(y * 4f + a));
        }

        /// <summary>Rochers : blocs au bord de l'eau, affleurement de grès au pied de la dune, pierres du foyer.</summary>
        public static Mesh Rochers(Vector3 origine, Func<float, float, float> sol)
        {
            var m = new Maillage(1); var r = new System.Random(19); float R() => (float)r.NextDouble();
            Vector3 P(Vector2 l, float dy = 0f) { float x = Centre.x + l.x, z = Centre.y + l.y; return new Vector3(x, sol(x, z) + dy, z) - origine; }
            foreach (float thd in new[] { 20f, 48f, 95f, 128f, 205f, 232f, 300f, 318f, 345f })
            {
                float th = (thd + (R() - 0.5f) * 10f) * Mathf.Deg2Rad;
                var l = new Vector2(Mathf.Sin(th), Mathf.Cos(th)) * (RayonBassin(th) + 0.4f);
                if (DistanceSentier(l) < 2f) continue;
                Rocher(m, 0, P(l, -0.15f), 0.6f + 0.7f * R(), 0.45f + 0.5f * R(), R() * 6f);
                if (R() < 0.6f) Rocher(m, 0, P(l + new Vector2(R() - 0.5f, R() - 0.5f) * 1.6f, -0.1f), 0.3f + 0.3f * R(), 0.25f + 0.25f * R(), R() * 6f, 8);
            }
            // pierres plates où l'on puise l'eau, au bout du sentier
            var bout = Sentiers[0][^1];
            for (int k = 0; k < 5; k++)
            {
                var l = bout + (new Vector2(14f, 9f).normalized * (0.6f + k * 0.55f)) + new Vector2(R() - 0.5f, R() - 0.5f) * 0.5f;
                Rocher(m, 0, P(l, -0.05f), 0.35f + 0.15f * R(), 0.12f, R() * 6f, 8);
            }
            // affleurement de grès : quelques gros blocs émoussés par le vent
            for (int k = 0; k < 7; k++)
            {
                var l = Affleurement + new Vector2(R() - 0.5f, R() - 0.5f) * 9f;
                Rocher(m, 0, P(l, -0.4f), 1.3f + 1.8f * R(), 1.2f + 2.2f * R(), R() * 6f, 12);
            }
            return m.Construire("SM_Oasis_Rochers");
        }

        /// <summary>Halte : abri de troncs et de palmes, nattes, jarres, couffins, foyer éteint.</summary>
        public static Mesh Halte(Vector3 origine, Func<float, float, float> sol)
        {
            // 0 terre cuite, 1 alfa, 2 margoum, 3 bois, 4 cailloux, 5 palme sèche, 6 cendre, 7 pierre
            var m = new Maillage(8); var r = new System.Random(3); float R() => (float)r.NextDouble();
            Vector3 P(Vector2 l, float dy = 0f) { float x = Centre.x + l.x, z = Centre.y + l.y; return new Vector3(x, sol(x, z) + dy, z) - origine; }
            float a = 25f * Mathf.Deg2Rad; var ax = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); var az = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            Vector2 L(float u, float v) => Abri + ax * u + az * v;
            // poteaux de stipe et traverses
            var poteaux = new[] { L(-2.1f, -1.5f), L(2.1f, -1.5f), L(-2.1f, 1.5f), L(2.1f, 1.5f) };
            var hauts = new Vector3[4];
            for (int i = 0; i < 4; i++) { var b = P(poteaux[i], -0.3f); hauts[i] = P(poteaux[i], 2.25f + (i < 2 ? 0.1f : -0.05f)); MatmataSA.Rondin(m, 3, b, hauts[i], 0.1f, 7); }
            MatmataSA.Rondin(m, 3, hauts[0] + Vector3.up * 0.05f, hauts[1] + Vector3.up * 0.05f, 0.07f, 6);
            MatmataSA.Rondin(m, 3, hauts[2] + Vector3.up * 0.05f, hauts[3] + Vector3.up * 0.05f, 0.07f, 6);
            for (int i = 0; i < 6; i++)
            {
                float u = -2.0f + 4f * i / 5f; var p0 = Vector3.Lerp(hauts[0], hauts[1], (u + 2.1f) / 4.2f); var p1 = Vector3.Lerp(hauts[2], hauts[3], (u + 2.1f) / 4.2f);
                MatmataSA.Rondin(m, 3, p0 + Vector3.up * 0.12f, p1 + Vector3.up * 0.12f, 0.035f, 5);
            }
            // toit de palmes sèches posées à plat, débordantes
            for (int i = 0; i < 11; i++)
            {
                float u = -2.5f + 5f * i / 10f + (R() - 0.5f) * 0.2f;
                var p0 = P(L(u, -2.1f), 2.48f + 0.05f * R()); var p1 = P(L(u + (R() - 0.5f) * 0.4f, 2.2f), 2.3f + 0.05f * R());
                var dirF = (p1 - p0).normalized; var horiz = new Vector3(dirF.x, 0, dirF.z).normalized;
                Fronde(m, 5, p0, horiz, Mathf.Asin(Mathf.Clamp(dirF.y, -1, 1)) * Mathf.Rad2Deg, 4.6f, 0.0f, 0.12f, 5, 0.16f);
            }
            // brise-vent de palmes dressées côté dune (zriba)
            for (int i = 0; i < 12; i++)
            {
                float u = -2.6f + 5.2f * i / 11f;
                var pied = P(L(u, 2.3f + 0.15f * Mathf.Sin(i * 2f)), -0.2f);
                Fronde(m, 5, pied, new Vector3(az.x, 0, az.y), 80f + 8f * (R() - 0.5f), 2.3f + 0.4f * R(), 0.0f, 0.1f, 4, 0.15f);
            }
            // nattes, jarres, couffins, cruche
            MatmataSA.Tapis(m, P(L(-0.5f, 0.1f), 0.0f), a + 0.05f, 2.6f, 1.5f);
            MatmataSA.Tapis(m, P(L(1.2f, 0.6f), 0.02f), a + 1.4f, 1.6f, 1.0f);
            MatmataSA.Jarre(m, P(L(-1.9f, 1.4f)), 0.75f, 0.28f, 1f);
            MatmataSA.Jarre(m, P(L(-1.35f, 1.65f)), 0.62f, 0.25f, 2f);
            MatmataSA.Cruche(m, P(L(1.9f, -1.2f)), 0.42f, 3f);
            MatmataSA.Couffin(m, P(L(1.6f, 1.5f)), 0.25f, 0.3f);
            MatmataSA.Couffin(m, P(L(0.9f, 1.75f)), 0.2f, 0.26f);
            // foyer éteint : cercle de pierres, cendres, tisons
            var f = L(0f, -3.6f);
            for (int k = 0; k < 8; k++) { float t = k / 8f * 6.28f; Rocher(m, 7, P(f + new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * 0.48f, -0.04f), 0.13f, 0.12f, t, 6); }
            var cendre = new List<Vector2> { new(0.001f, 0.0f), new(0.38f, 0.0f), new(0.36f, 0.025f), new(0.001f, 0.04f) };
            m.Tour(6, P(f, 0.0f), cendre, 14, 1f, 1f);
            for (int k = 0; k < 3; k++) { float t = k * 2.1f; var c0 = P(f + new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * 0.3f, 0.05f); var c1 = P(f - new Vector2(Mathf.Sin(t), Mathf.Cos(t)) * 0.12f, 0.08f); MatmataSA.Rondin(m, 6, c0, c1, 0.03f, 5); }
            return m.Construire("SM_Oasis_Halte");
        }
    }
}

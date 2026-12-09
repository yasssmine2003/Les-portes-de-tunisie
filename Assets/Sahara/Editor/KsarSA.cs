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
    /// Ksar de greniers collectifs inspiré de Ksar Ouled Soltane (Tataouine) : quatre corps de ghorfas voûtées
    /// empilées sur deux à quatre niveaux autour d'une cour fermée, escaliers extérieurs, coursive sur corbeaux de palmier,
    /// porte monumentale à skifa voûtée. Décor seulement : quelques boîtes de collision, aucune interaction.
    ///
    /// Repère « ksar » : X le long des grands corps (0..L), Z en travers (0..W), Y = 0 au sol de la cour.
    /// Chaque corps est construit dans son repère local (x le long de la façade, z en profondeur depuis la façade
    /// sur cour, y vers le haut) puis placé par une application d'axes. Toutes les surfaces passent par le même
    /// champ de déformation (enduit irrégulier, fruit des murs) : les arêtes communes restent jointives.
    /// </summary>
    public static class KsarSA
    {
        public static readonly Vector2 Site = new Vector2(552f, 8f);
        public const float Orientation = 44f;                 // la porte (face ouest du repère) regarde le point de départ
        public const float L = 50f, W = 34f, D = 7f;
        const float Retrait = 0.3f, Arrondi = 0.13f, Pied = -0.9f, Tuile = 3.3f;
        public const string DossierArt = "Assets/Sahara/Art/Ksar";
        public const string DossierMaillages = "Assets/Sahara/Scenes/Sahara_GrandErg_Douz/Ksar";

        // ================================================================== repères
        static float? _sol;
        /// <summary>Niveau de la cour : moyenne du relief d'origine sur l'emprise.</summary>
        public static float Sol
        {
            get
            {
                if (_sol == null)
                {
                    float s = 0; int n = 0;
                    for (float x = 0; x <= L; x += 2.5f) for (float z = 0; z <= W; z += 2.5f) { var p = VersMonde(new Vector3(x, 0, z), 0f); s += DunesSA.Hauteur(p.x, p.z); n++; }
                    _sol = s / n;
                }
                return _sol.Value;
            }
        }
        static Quaternion Rot => Quaternion.Euler(0f, Orientation, 0f);
        public static Vector3 Centre => new Vector3(Site.x, Sol, Site.y);
        static Vector3 VersMonde(Vector3 k, float sol) => new Vector3(Site.x, sol, Site.y) + Rot * (k - new Vector3(L / 2, 0, W / 2));
        public static Vector3 VersMonde(Vector3 k) => VersMonde(k, Sol);
        public static Vector2 VersKsar(float x, float z)
        {
            var v = Quaternion.Inverse(Rot) * new Vector3(x - Site.x, 0, z - Site.y);
            return new Vector2(v.x + L / 2, v.z + W / 2);
        }
        /// <summary>Distance signée au rectangle de l'emprise (négative dedans).</summary>
        public static float DistanceEmprise(float x, float z)
        {
            var k = VersKsar(x, z);
            float qx = Mathf.Abs(k.x - L / 2) - L / 2, qz = Mathf.Abs(k.y - W / 2) - W / 2;
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0);
        }
        public static bool Exclu(float x, float z, float marge = 5f) => DistanceEmprise(x, z) < marge;
        /// <summary>Point du repère ksar → espace du maillage (objet centré sur l'emprise).</summary>
        static Vector3 M(Vector3 k) => k - new Vector3(L / 2, 0, W / 2);

        static float Lisse(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // ================================================================== terrain
        /// <summary>Aplanit le sol de la cour et du pied des murs, raccord doux vers l'erg ; reg tassé peint autour. Relançable.</summary>
        public static string RetoucherTerrain(Terrain t)
        {
            var td = t.terrainData; Vector3 o = t.transform.position;
            float pas = td.size.x / (td.heightmapResolution - 1);
            const float rayon = 52f, fondu = 16f;
            int i0 = Mathf.FloorToInt((Site.x - rayon - o.x) / pas), j0 = Mathf.FloorToInt((Site.y - rayon - o.z) / pas);
            int n = Mathf.CeilToInt(2 * rayon / pas) + 1;
            var h = td.GetHeights(i0, j0, n, n);
            float G = Sol; int touches = 0;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = o.x + (i0 + i) * pas, z = o.z + (j0 + j) * pas;
                    float d = DistanceEmprise(x, z);
                    float w = 1f - Lisse(1.5f, fondu, d);
                    if (w <= 0f) continue;                       // hors de l'influence : on ne touche à rien (la maison troglodyte est loin)
                    float nat = DunesSA.Hauteur(x, z);
                    float cible = G + 0.12f * Mathf.Clamp01(d / 4f) * (Mathf.PerlinNoise(x * 0.11f + 300f, z * 0.11f + 300f) - 0.3f);
                    h[j, i] = Mathf.Lerp(nat, cible, w) / td.size.y; touches++;
                }
            td.SetHeights(i0, j0, h);

            int iReg = Array.FindIndex(td.terrainLayers, l => l != null && l.name.Contains("RegTasse"));
            if (iReg >= 0)
            {
                float pa = td.size.x / td.alphamapResolution;
                int a0 = Mathf.FloorToInt((Site.x - rayon - o.x) / pa), b0 = Mathf.FloorToInt((Site.y - rayon - o.z) / pa);
                int na = Mathf.CeilToInt(2 * rayon / pa);
                var al = td.GetAlphamaps(a0, b0, na, na); int nc = td.alphamapLayers;
                for (int b = 0; b < na; b++)
                    for (int a = 0; a < na; a++)
                    {
                        float x = o.x + (a0 + a + 0.5f) * pa, z = o.z + (b0 + b + 0.5f) * pa;
                        float d = DistanceEmprise(x, z) + 4f * (Mathf.PerlinNoise(x / 6f + 50f, z / 6f + 80f) - 0.5f);
                        float w = 0.92f * (1f - Lisse(2f, 11f, d));
                        float ancien = al[b, a, iReg];
                        if (w <= ancien) continue;                   // ne fait que monter le reg : relançable, ne défait pas la maison
                        float reste = 1f - ancien, k = reste > 1e-4f ? (1f - w) / reste : 0f;
                        for (int c = 0; c < nc; c++) al[b, a, c] = c == iReg ? w : al[b, a, c] * k;
                    }
                td.SetAlphamaps(a0, b0, al);
            }
            EditorUtility.SetDirty(td);
            return $"terrain du ksar retouché ({touches} points), cour au niveau {G:0.00} m";
        }

        // ================================================================== matériaux
        static Texture2D Tex(string nom, bool normale = false, bool lineaire = false, int max = 1024)
        {
            string p = $"{DossierArt}/Textures/{nom}.png";
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) throw new Exception("Texture absente : " + p);
            bool change = false;
            var type = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; change = true; }
            if (imp.sRGBTexture != (!normale && !lineaire)) { imp.sRGBTexture = !normale && !lineaire; change = true; }
            if (imp.maxTextureSize != max) { imp.maxTextureSize = max; change = true; }
            if (imp.anisoLevel != 8) { imp.anisoLevel = 8; change = true; }
            if (imp.textureCompression != TextureImporterCompression.CompressedHQ) { imp.textureCompression = TextureImporterCompression.CompressedHQ; change = true; }
            if (change) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static Material Mat(string nom, string tex, Color teinte, float lisse, float relief, float ao = 1f)
        {
            MedinaAssetUtil.EnsureFolder(DossierArt);
            string chemin = $"{DossierArt}/M_KS_{nom}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetTexture("_BaseMap", Tex($"T_KS_{tex}_Albedo")); m.SetColor("_BaseColor", teinte);
            m.SetTexture("_BumpMap", Tex($"T_KS_{tex}_Normal", normale: true)); m.SetFloat("_BumpScale", relief); m.EnableKeyword("_NORMALMAP");
            var ms = Tex($"T_KS_{tex}_Masque", lineaire: true, max: 512);
            m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0f);
            m.SetTexture("_OcclusionMap", ms); m.SetFloat("_OcclusionStrength", ao); m.EnableKeyword("_OCCLUSIONMAP");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public class Materiaux { public Material[] corpsA, corpsB, objets; }

        /// <summary>Sous-maillages des corps : 0 enduit, 1 embrasures (plus sombres), 2 fond des ghorfas, 3 pierre, 4 bois.</summary>
        public static Materiaux Materiaux_()
        {
            var mm = MatmataSA.Materiaux_();
            var enduitA = Mat("Enduit", "Enduit", Color.white, 1f, 1.1f);
            var enduitB = Mat("Enduit_Patine", "Enduit", new Color(0.94f, 0.91f, 0.87f), 1f, 1.1f);
            var embrasure = Mat("Enduit_Embrasure", "Enduit", new Color(0.74f, 0.68f, 0.62f), 0.7f, 0.9f);
            var fond = Mat("Fond_Ghorfa", "Enduit", new Color(0.30f, 0.26f, 0.22f), 0.3f, 0.6f);
            var pierre = Mat("Pierre", "Pierre", Color.white, 1f, 1.2f);
            AssetDatabase.SaveAssets();
            return new Materiaux
            {
                corpsA = new[] { enduitA, embrasure, fond, pierre, mm.bois },
                corpsB = new[] { enduitB, embrasure, fond, pierre, mm.bois },
                objets = new[] { mm.terreCuite, mm.halfa, mm.margoum, mm.bois, mm.pierre, mm.chaux, mm.fond, enduitA, pierre },
            };
        }

        // ================================================================== corps de ghorfas
        class Porte
        {
            public float xc, l, hp, fleche, seuil;
            public bool arc, fermee, poutre, portail, garde;
            public float XL => xc - l / 2; public float XR => xc + l / 2;
            public float Haut(float x)
            {
                float t = Mathf.Clamp((x - xc) / (l / 2), -1f, 1f);
                return seuil + hp + (arc ? fleche * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) : 0f);
            }
            public float Sommet => seuil + hp + (arc ? fleche : 0f);
        }

        class Volee { public float xa, xb, ya, yb, zi, ze; public bool massif; }
        class Boite { public float x0, x1, y0, y1, z0, z1; public int dessus; public bool arriere; }

        class Corps
        {
            public string nom; public float len, prof; public System.Random r;
            public Func<Vector3, Vector3> P, V;
            public float[] x; public int[] niv; public float[][] bas, H, fl;
            public Porte[][] portes; public int portail = -1;
            public float du, dv, sx, sy;
            public readonly List<Volee> volees = new(); public readonly List<Boite> boites = new();
            public readonly List<(Vector3 a, Vector3 b, float r)> rondins = new();
            public int N => niv.Length;
            public float Z(int l) => l * Retrait;
            public float Rnd => (float)r.NextDouble();
            public int Col(float xx) { for (int c = 0; c < N; c++) if (xx >= x[c] && xx <= x[c + 1]) return c; return -1; }
            public float Cr(int c, int l, float xx)
            {
                float x0 = x[c], x1 = x[c + 1], w = x1 - x0;
                float t = Mathf.Clamp((xx - (x0 + x1) * 0.5f) / (w * 0.5f), -1f, 1f);
                float crete = bas[c][l] + H[c][l];
                return crete - fl[c][l] + fl[c][l] * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Mathf.PI * t), 0.55f);
            }
            public float Crete(int c, int l) => bas[c][l] + H[c][l];
            /// <summary>Enduit irrégulier et fruit des murs : un seul champ pour tout le corps (arêtes jointives).</summary>
            public Vector3 Def(Vector3 p)
            {
                float n1 = Mathf.PerlinNoise(p.x * 0.42f + sx, p.y * 0.42f + sy) - 0.5f;
                float n2 = Mathf.PerlinNoise(p.x * 1.6f + sx + 40f, p.y * 1.6f + sy) - 0.5f;
                float n3 = Mathf.PerlinNoise(p.z * 0.55f + sx + 90f, p.y * 0.55f + sy + 20f) - 0.5f;
                float n4 = Mathf.PerlinNoise(p.x * 0.3f + sx + 7f, p.z * 0.3f + sy + 70f) - 0.5f;
                float y = Mathf.Max(p.y, 0f), fz = Mathf.Clamp01(p.z / prof);
                float dz = 0.13f * n1 + 0.045f * n2 + 0.016f * y * (1f - fz) - 0.024f * y * fz;
                return new Vector3(p.x + 0.09f * n3, p.y + 0.035f * n4, p.z + dz);
            }
        }

        static Maillage _m; static Corps _b;

        static Vector3 Pm(Vector3 loc) => M(_b.P(_b.Def(loc)));
        static int Sm(Vector3 loc, Vector2 uv) => _m.Sommet(Pm(loc), uv);
        static Vector2 UVF(Vector3 l) => new Vector2(l.x + _b.du, l.y + _b.dv) / Tuile;
        static Vector2 UVC(Vector3 l) => new Vector2(l.z + _b.du, l.y + _b.dv) / Tuile;
        static Vector2 UVH(Vector3 l) => new Vector2(l.x + _b.du, l.z + _b.dv) / Tuile;

        static void Grille(int s, Vector3[,] p, Vector2[,] uv, Func<int, int, Vector3> vers)
        {
            int ni = p.GetLength(0), nj = p.GetLength(1); var id = new int[ni, nj];
            for (int i = 0; i < ni; i++) for (int j = 0; j < nj; j++) id[i, j] = Sm(p[i, j], uv[i, j]);
            for (int i = 0; i < ni - 1; i++)
                for (int j = 0; j < nj - 1; j++)
                    _m.Quad(s, id[i, j], id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], _b.V(vers(i, j)));
        }

        /// <summary>Quad à sommets propres (faces planes : marches, paliers).</summary>
        static void Q(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 vers, Func<Vector3, Vector2> uv)
            => _m.Quad(s, Sm(a, uv(a)), Sm(b, uv(b)), Sm(c, uv(c)), Sm(d, uv(d)), _b.V(vers));

        /// <summary>Pan de façade plan (z constant) entre deux courbes.</summary>
        static void Region(int s, float xa, float xb, int nx, Func<float, float> bas, Func<float, float> haut, float z, int ny, Vector3 vers)
        {
            if (xb - xa < 0.005f) return;
            // rangées serrées : les pans voisins, déformés par le même champ, restent jointifs le long des trumeaux
            float span = 0; for (int i = 0; i <= 4; i++) { float xx = Mathf.Lerp(xa, xb, i / 4f); span = Mathf.Max(span, haut(xx) - bas(xx)); }
            ny = Mathf.Max(ny, Mathf.CeilToInt(span / 0.6f));
            var p = new Vector3[nx + 1, ny + 1]; var uv = new Vector2[nx + 1, ny + 1];
            for (int i = 0; i <= nx; i++)
            {
                float xx = Mathf.Lerp(xa, xb, i / (float)nx), y0 = bas(xx), y1 = Mathf.Max(haut(xx), y0);
                for (int j = 0; j <= ny; j++) { p[i, j] = new Vector3(xx, Mathf.Lerp(y0, y1, j / (float)ny), z); uv[i, j] = UVF(p[i, j]); }
            }
            Grille(s, p, uv, (i, j) => vers);
        }

        static List<Vector2> Contour(Porte p, int n = 10)
        {
            var c = new List<Vector2> { new(p.XL, p.seuil) };
            for (int k = 0; k <= n; k++) { float xx = Mathf.Lerp(p.XL, p.XR, k / (float)n); c.Add(new Vector2(xx, p.Haut(xx))); }
            c.Add(new Vector2(p.XR, p.seuil)); c.Add(new Vector2(p.XL, p.seuil));
            return c;
        }

        /// <summary>Embrasure : le contour de l'ouverture extrudé en profondeur (faces tournées vers l'axe de l'ouverture).</summary>
        static void Embrasure(int s, Porte p, float z0, float z1)
        {
            var c = Contour(p); int n = c.Count;
            var pts = new Vector3[n, 2]; var uv = new Vector2[n, 2]; float lg = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) lg += Vector2.Distance(c[i], c[i - 1]);
                for (int j = 0; j < 2; j++) { float z = j == 0 ? z0 : z1; pts[i, j] = new Vector3(c[i].x, c[i].y, z); uv[i, j] = new Vector2(lg + _b.du, z + _b.dv) / Tuile; }
            }
            float ym = p.seuil + p.hp * 0.55f;
            Grille(s, pts, uv, (i, j) => { var mi = (c[i] + c[i + 1]) * 0.5f; return new Vector3(p.xc - mi.x, ym - mi.y, 0f); });
        }

        static void Bouchon(int s, Porte p, float z, Vector3 vers, float tuile)
        {
            var c = Contour(p); c.RemoveAt(c.Count - 1);
            var ctr = new Vector3(p.xc, p.seuil + p.hp * 0.5f, z);
            int ic = _m.Sommet(Pm(ctr), new Vector2(ctr.x, ctr.y) / tuile);
            var id = c.Select(q => { var v = new Vector3(q.x, q.y, z); return _m.Sommet(Pm(v), new Vector2(v.x, v.y) / tuile); }).ToList();
            for (int i = 0; i < id.Count; i++) _m.Tri(s, ic, id[i], id[(i + 1) % id.Count], _b.V(vers));
        }

        static void Rondin(Vector3 a, Vector3 b, float r) => MatmataSA.Rondin(_m, 4, Pm(a), Pm(b), r, 7);

        /// <summary>Face d'une ghorfa sur la cour (niveau l), son ouverture et son embrasure.</summary>
        static void Cellule(int c, int l)
        {
            float z = _b.Z(l), x0 = _b.x[c], x1 = _b.x[c + 1];
            Func<float, float> bas = l == 0 ? (_ => Pied) : (xx => _b.Cr(c, l - 1, xx));
            Func<float, float> haut = xx => _b.Cr(c, l, xx) - Arrondi;
            var av = new Vector3(0, 0, -1);
            var p = _b.portes[c][l];
            if (p == null) { Region(0, x0, x1, 6, bas, haut, z, 5, av); return; }
            Region(0, x0, p.XL, 3, bas, haut, z, 5, av);
            Region(0, p.XR, x1, 3, bas, haut, z, 5, av);
            if (p.seuil > bas(p.xc) + 0.01f) Region(0, p.XL, p.XR, 5, bas, _ => p.seuil, z, 2, av);
            Region(0, p.XL, p.XR, 10, p.Haut, haut, z, 3, av);

            if (p.portail) { Embrasure(1, p, z, _b.prof); return; }
            if (p.fermee)
            {
                Embrasure(1, p, z, z + 0.34f);
                Bouchon(4, p, z + 0.34f, av, 1.1f);
                // deux traverses clouées sur les planches
                foreach (float f in new[] { 0.25f, 0.72f })
                {
                    float y = p.seuil + p.hp * f;
                    _b.rondins.Add((new Vector3(p.XL + 0.06f, y, z + 0.31f), new Vector3(p.XR - 0.06f, y, z + 0.31f), 0.028f));
                }
            }
            else
            {
                Embrasure(1, p, z, z + 0.42f);
                Embrasure(2, p, z + 0.42f, z + 1.9f);
                Bouchon(2, p, z + 1.9f, av, Tuile);
            }
            if (!p.arc) _b.rondins.Add((new Vector3(p.XL - 0.24f, p.Sommet + 0.08f, z - 0.03f), new Vector3(p.XR + 0.24f, p.Sommet + 0.1f, z - 0.03f), 0.075f));
            if (p.poutre) _b.rondins.Add((new Vector3(p.xc + 0.05f, p.Sommet + 0.34f, z + 0.3f), new Vector3(p.xc, p.Sommet + 0.38f, z - 0.62f), 0.06f));
        }

        static List<Vector2> ProfilDessus(int c, int l)
        {
            bool sommet = l == _b.niv[c] - 1;
            float za = _b.Z(l), zb = sommet ? _b.prof : _b.Z(l + 1);
            var pr = new List<Vector2>();
            for (int k = 0; k <= 3; k++) { float th = k / 3f * Mathf.PI * 0.5f; pr.Add(new Vector2(za + Arrondi * (1 - Mathf.Cos(th)), -Arrondi + Arrondi * Mathf.Sin(th))); }
            if (sommet)
                for (int k = 0; k <= 3; k++) { float th = k / 3f * Mathf.PI * 0.5f; pr.Add(new Vector2(zb - Arrondi + Arrondi * Mathf.Sin(th), -Arrondi + Arrondi * Mathf.Cos(th))); }
            else pr.Add(new Vector2(zb, 0f));
            return pr;
        }

        /// <summary>Dessus de voûte : le replat devant le niveau suivant, ou la voûte en berceau du dernier niveau.</summary>
        static void Dessus(int c, int l)
        {
            var pr = ProfilDessus(c, l); int nx = 8, nj = pr.Count;
            var p = new Vector3[nx + 1, nj]; var uv = new Vector2[nx + 1, nj];
            for (int i = 0; i <= nx; i++)
            {
                float xx = Mathf.Lerp(_b.x[c], _b.x[c + 1], i / (float)nx), cr = _b.Cr(c, l, xx), lg = 0;
                for (int j = 0; j < nj; j++)
                {
                    if (j > 0) lg += Vector2.Distance(pr[j], pr[j - 1]);
                    p[i, j] = new Vector3(xx, cr + pr[j].y, pr[j].x);
                    uv[i, j] = new Vector2(xx + _b.du, cr - Arrondi + lg + _b.dv) / Tuile;
                }
            }
            Grille(0, p, uv, (i, j) => { var d = pr[j + 1] - pr[j]; return new Vector3(0f, d.x, -d.y); });
        }

        /// <summary>Contour supérieur d'une colonne (profondeur, hauteur) au droit d'un trumeau.</summary>
        static List<Vector2> Silhouette(int c, float xx)
        {
            var s = new List<Vector2>();
            for (int l = 0; l < _b.niv[c]; l++)
            {
                float cr = _b.Cr(c, l, xx);
                foreach (var q in ProfilDessus(c, l)) s.Add(new Vector2(q.x, cr + q.y));
            }
            return s;
        }

        static void Pignon(int c, bool droite)
        {
            float xx = droite ? _b.x[c + 1] : _b.x[c];
            var s = Silhouette(c, xx); int n = s.Count;
            var p = new Vector3[n, 2]; var uv = new Vector2[n, 2];
            for (int i = 0; i < n; i++)
            {
                p[i, 0] = new Vector3(xx, Pied, s[i].x); p[i, 1] = new Vector3(xx, s[i].y, s[i].x);
                uv[i, 0] = UVC(p[i, 0]); uv[i, 1] = UVC(p[i, 1]);
            }
            var vers = new Vector3(droite ? 1 : -1, 0, 0);
            Grille(0, p, uv, (i, j) => vers);
        }

        static void Arriere(int c)
        {
            int top = _b.niv[c] - 1; float x0 = _b.x[c], x1 = _b.x[c + 1], z = _b.prof;
            Func<float, float> bas = _ => Pied, haut = xx => _b.Cr(c, top, xx) - Arrondi;
            var ar = new Vector3(0, 0, 1);
            var p = _b.portes[c][0];
            if (p != null && p.portail)
            {
                Region(0, x0, p.XL, 4, bas, haut, z, 6, ar);
                Region(0, p.XR, x1, 4, bas, haut, z, 6, ar);
                Region(0, p.XL, p.XR, 10, p.Haut, haut, z, 4, ar);
                return;
            }
            // mur aveugle percé çà et là d'une petite lucarne d'aération sous la voûte
            float w = x1 - x0; int lv = _b.r.Next(Mathf.Max(1, top), top + 1);
            if (_b.Rnd > 0.55f || w < 1.6f) { Region(0, x0, x1, 6, bas, haut, z, 6, ar); return; }
            var lu = new Porte { l = 0.26f + 0.12f * _b.Rnd, hp = 0.32f + 0.14f * _b.Rnd, xc = (x0 + x1) / 2 + (_b.Rnd - 0.5f) * 0.4f };
            lu.seuil = _b.Crete(c, lv) - _b.fl[c][lv] - 0.35f - lu.hp;
            Region(0, x0, lu.XL, 4, bas, haut, z, 6, ar);
            Region(0, lu.XR, x1, 4, bas, haut, z, 6, ar);
            Region(0, lu.XL, lu.XR, 2, bas, _ => lu.seuil, z, 4, ar);
            Region(0, lu.XL, lu.XR, 2, lu.Haut, haut, z, 3, ar);
            Embrasure(1, lu, z, z - 0.3f);
            Bouchon(2, lu, z - 0.3f, ar, Tuile);
        }

        // ------------------------------------------------------------------ escaliers, paliers, coursives
        static void ConstruireVolee(Volee v)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(v.yb - v.ya) / 0.24f));
            float marche = (v.yb - v.ya) / n, giron = (v.xb - v.xa) / n, sens = Mathf.Sign(giron);
            // volées hautes : maçonnerie pleine posée sur le palier inférieur (dessous horizontal), lisible comme un escalier bâti
            Func<float, float> dessous = xx => v.massif ? Pied : v.ya - 0.6f;
            for (int i = 0; i < n; i++)
            {
                float xa = v.xa + i * giron, xb = xa + giron, y0 = v.ya + i * marche, y1 = y0 + marche;
                // giron de pierre légèrement débordant, contremarche, flanc enduit
                Q(3, new Vector3(xa, y1, v.ze), new Vector3(xb, y1, v.ze), new Vector3(xb, y1, v.zi), new Vector3(xa, y1, v.zi), Vector3.up, UVH);
                Q(3, new Vector3(xa, y0, v.ze), new Vector3(xa, y1, v.ze), new Vector3(xa, y1, v.zi), new Vector3(xa, y0, v.zi), new Vector3(-sens, 0, 0), UVC);
                Q(0, new Vector3(xa, dessous(xa), v.ze), new Vector3(xb, dessous(xb), v.ze), new Vector3(xb, y1, v.ze), new Vector3(xa, y1, v.ze), new Vector3(0, 0, -1), UVF);
            }
            if (!v.massif)
                Q(0, new Vector3(v.xa, dessous(v.xa), v.ze), new Vector3(v.xb, dessous(v.xb), v.ze), new Vector3(v.xb, dessous(v.xb), v.zi), new Vector3(v.xa, dessous(v.xa), v.zi), Vector3.down, UVH);
        }

        static void ConstruireBoite(Boite b)
        {
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            Q(b.dessus, P(b.x0, b.y1, b.z0), P(b.x1, b.y1, b.z0), P(b.x1, b.y1, b.z1), P(b.x0, b.y1, b.z1), Vector3.up, UVH);
            Q(0, P(b.x0, b.y0, b.z0), P(b.x1, b.y0, b.z0), P(b.x1, b.y1, b.z0), P(b.x0, b.y1, b.z0), new Vector3(0, 0, -1), UVF);
            Q(0, P(b.x0, b.y0, b.z0), P(b.x0, b.y0, b.z1), P(b.x0, b.y1, b.z1), P(b.x0, b.y1, b.z0), new Vector3(-1, 0, 0), UVC);
            Q(0, P(b.x1, b.y0, b.z0), P(b.x1, b.y0, b.z1), P(b.x1, b.y1, b.z1), P(b.x1, b.y1, b.z0), new Vector3(1, 0, 0), UVC);
            if (b.arriere) Q(0, P(b.x0, b.y0, b.z1), P(b.x1, b.y0, b.z1), P(b.x1, b.y1, b.z1), P(b.x0, b.y1, b.z1), new Vector3(0, 0, 1), UVF);
            if (b.y0 > Pied + 0.01f) Q(0, P(b.x0, b.y0, b.z0), P(b.x1, b.y0, b.z0), P(b.x1, b.y0, b.z1), P(b.x0, b.y0, b.z1), Vector3.down, UVH);
        }

        /// <summary>Volées successives le long de la façade, chacune menant à la porte d'une ghorfa du niveau supérieur.</summary>
        static float Escalier(float xDepart, int sens, int kMax)
        {
            float x = xDepart, y = 0f;
            for (int k = 1; k <= kMax; k++)
            {
                int c = -1; float run = 0, X = 0, yk = y + 2.8f;
                for (int it = 0; it < 4; it++)
                {
                    int n = Mathf.CeilToInt((yk - y) / 0.25f); run = n * 0.3f;
                    X = x + sens * (run + 0.75f);
                    int c2 = _b.Col(X); if (c2 < 0) return x;
                    c = c2; yk = _b.bas[c][Mathf.Min(k, _b.niv[c] - 1)] + 0.22f;
                }
                if (c < 0 || _b.niv[c] <= k) return x;
                float zi = _b.Z(k) + 0.18f;
                _b.volees.Add(new Volee { xa = x, xb = x + sens * run, ya = y, yb = yk, zi = zi, ze = -0.8f, massif = k == 1 });
                float la = x + sens * run, lb = x + sens * (run + 1.5f);
                _b.boites.Add(new Boite { x0 = Mathf.Min(la, lb), x1 = Mathf.Max(la, lb), y0 = Pied, y1 = yk, z0 = -0.92f, z1 = zi, dessus = 3 });
                ForcerPorte(c, k, X, yk);
                x = lb; y = yk;
            }
            return x;
        }

        static void ForcerPorte(int c, int k, float X, float seuil)
        {
            float x0 = _b.x[c], x1 = _b.x[c + 1];
            var p = _b.portes[c][k] ?? NouvellePorte(c, k);
            if (p == null) return;
            p.seuil = seuil;
            p.xc = Mathf.Clamp(X, x0 + 0.3f + p.l / 2, x1 - 0.3f - p.l / 2);
            Ajuster(p, c, k); p.garde = true;
            _b.portes[c][k] = p;
        }

        static void Coursive(float xa, float xb, int k, float y)
        {
            float x0 = Mathf.Min(xa, xb), x1 = Mathf.Max(xa, xb), zi = _b.Z(k) + 0.18f, ze = _b.Z(k) - 0.85f;
            _b.boites.Add(new Boite { x0 = x0, x1 = x1, y0 = y - 0.2f, y1 = y, z0 = ze, z1 = zi, dessus = 3 });
            for (float xx = x0 + 0.5f; xx < x1 - 0.3f; xx += 1.15f)
                _b.rondins.Add((new Vector3(xx, y - 0.3f, zi + 0.2f), new Vector3(xx + 0.03f, y - 0.29f, ze - 0.14f), 0.075f));
            for (int c = 0; c < _b.N; c++)
            {
                var p = _b.portes[c][k];
                if (p == null || p.XR < x0 + 0.2f || p.XL > x1 - 0.2f) continue;
                p.seuil = y; Ajuster(p, c, k);
            }
        }

        static Porte NouvellePorte(int c, int l)
        {
            float w = _b.x[c + 1] - _b.x[c];
            var p = new Porte
            {
                l = Mathf.Min(0.72f + 0.22f * _b.Rnd, w - 0.9f),
                hp = (l == 0 ? 1.35f : 1.1f) + 0.3f * _b.Rnd,
                arc = _b.Rnd < 0.55f,
                fermee = _b.Rnd < 0.38f,
                poutre = l >= 2 && _b.Rnd < 0.45f,
            };
            p.fleche = p.arc ? 0.14f + 0.12f * _b.Rnd : 0f;
            p.seuil = l == 0 ? 0.22f + 0.1f * _b.Rnd : _b.bas[c][l] + 0.2f + 0.1f * _b.Rnd;
            p.xc = (_b.x[c] + _b.x[c + 1]) * 0.5f + (_b.Rnd - 0.5f) * Mathf.Max(0f, w - p.l - 0.9f);
            return Ajuster(p, c, l) ? p : null;
        }

        /// <summary>Garde l'ouverture sous la voûte de sa ghorfa (réduit la hauteur au besoin).</summary>
        static bool Ajuster(Porte p, int c, int l)
        {
            float lim = Mathf.Min(_b.Cr(c, l, p.XL), _b.Cr(c, l, p.XR)) - 0.32f;
            if (p.seuil + p.hp > lim) p.hp = lim - p.seuil;
            float limC = _b.Cr(c, l, p.xc) - 0.3f;
            if (p.Sommet > limC) p.fleche = Mathf.Max(0f, limC - p.seuil - p.hp);
            if (p.fleche < 0.06f) { p.arc = false; p.fleche = 0f; }
            return p.hp > 0.85f;
        }

        /// <summary>Supprime les ouvertures cachées par un escalier, un palier ou un corps voisin.</summary>
        static void Masquer(Func<int, int, Porte, bool> cachee)
        {
            for (int c = 0; c < _b.N; c++)
                for (int l = 0; l < _b.niv[c]; l++)
                {
                    var p = _b.portes[c][l];
                    if (p != null && !p.portail && !p.garde && cachee(c, l, p)) _b.portes[c][l] = null;
                }
        }

        static bool CacheeParEscalier(int c, int l, Porte p)
        {
            foreach (var b in _b.boites)
                if (p.XR > b.x0 - 0.1f && p.XL < b.x1 + 0.1f && p.seuil < b.y1 - 0.05f && b.y0 <= Pied + 0.01f) return true;
            foreach (var v in _b.volees)
            {
                float a = Mathf.Min(v.xa, v.xb), bb = Mathf.Max(v.xa, v.xb);
                if (p.XR < a - 0.1f || p.XL > bb + 0.1f) continue;
                if (v.massif) return true;
                float yMin = Mathf.Min(v.ya, v.yb) - 0.6f, yMax = Mathf.Max(v.ya, v.yb);
                if (p.Sommet > yMin - 0.15f && p.seuil < yMax) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ génération d'un corps
        static Corps NouveauCorps(string nom, float len, float prof, int graine, int nivMax, float pMax, Func<Vector3, Vector3> P, Func<Vector3, Vector3> V, bool portail = false, float coin = 0f)
        {
            var b = new Corps { nom = nom, len = len, prof = prof, r = new System.Random(graine), P = P, V = V };
            b.du = graine * 0.37f % 3f; b.dv = graine * 0.61f % 3f; b.sx = 100f + graine * 13.1f; b.sy = 200f + graine * 7.7f;
            // trumeaux : ghorfas de 2,2 à 2,8 m, la porte du ksar au milieu (3,8 m)
            var xs = new List<float> { 0f };
            void Remplir(float fin)
            {
                float a0 = xs[^1]; int k = Mathf.Max(1, Mathf.RoundToInt((fin - a0) / 2.5f));
                var w = Enumerable.Range(0, k).Select(_ => 2.2f + 0.6f * (float)b.r.NextDouble()).ToArray(); float sw = w.Sum();
                float acc = a0; for (int i = 0; i < k; i++) { acc += w[i] / sw * (fin - a0); xs.Add(i == k - 1 ? fin : acc); }
            }
            float xPortail = len / 2 - 1.9f;
            if (portail) { Remplir(xPortail); xs.Add(xPortail + 3.8f); }
            Remplir(len);
            b.x = xs.ToArray(); int n = b.x.Length - 1;
            if (portail) for (int c = 0; c < n; c++) if (Mathf.Abs(b.x[c] - xPortail) < 0.01f) b.portail = c;

            // niveaux par groupes de 2 à 5 ghorfas : ruptures de hauteur comme dans un ksar bâti par familles
            b.niv = new int[n]; float decal = 0;
            var decalCol = new float[n];
            for (int c = 0; c < n;)
            {
                int g = 2 + b.r.Next(4); int nv = b.Rnd < pMax ? nivMax : nivMax - 1; decal = (b.Rnd - 0.5f) * 0.22f;
                for (int k = 0; k < g && c < n; k++, c++) { b.niv[c] = nv; decalCol[c] = decal; }
            }
            // angles extérieurs : les ghorfas d'angle descendent au niveau des corps courts (pas de « tour » d'angle)
            if (coin > 0f) for (int c = 0; c < n; c++) if (b.x[c] < coin || b.x[c + 1] > len - coin) b.niv[c] = Mathf.Min(b.niv[c], nivMax - 1);
            if (b.portail >= 0) b.niv[b.portail] = nivMax;
            b.bas = new float[n][]; b.H = new float[n][]; b.fl = new float[n][]; b.portes = new Porte[n][];
            for (int c = 0; c < n; c++)
            {
                int nv = b.niv[c]; float w = b.x[c + 1] - b.x[c];
                b.bas[c] = new float[nv]; b.H[c] = new float[nv]; b.fl[c] = new float[nv]; b.portes[c] = new Porte[nv];
                float y = 0;
                for (int l = 0; l < nv; l++)
                {
                    bool sommet = l == nv - 1;
                    b.bas[c][l] = y;
                    b.H[c][l] = (l == 0 ? 2.65f : 2.35f) + decalCol[c] + (b.Rnd - 0.5f) * 0.24f;
                    if (c == b.portail && l == 0) b.H[c][l] = 4.3f;
                    b.fl[c][l] = w * (sommet ? 0.27f : 0.2f) + 0.08f * b.Rnd;
                    y += b.H[c][l] + 0.2f;
                }
            }
            _b = b;
            for (int c = 0; c < n; c++)
                for (int l = 0; l < b.niv[c]; l++)
                {
                    if (c == b.portail && l == 0)
                    {
                        b.portes[c][l] = new Porte { xc = (b.x[c] + b.x[c + 1]) / 2, l = 2.6f, hp = 2.75f, fleche = 0.75f, arc = true, seuil = 0.06f, portail = true };
                        continue;
                    }
                    b.portes[c][l] = NouvellePorte(c, l);
                }
            return b;
        }

        static Mesh Construire(Corps b)
        {
            _b = b; _m = new Maillage(5);
            for (int c = 0; c < b.N; c++)
            {
                for (int l = 0; l < b.niv[c]; l++) { Cellule(c, l); Dessus(c, l); }
                Pignon(c, false); Pignon(c, true);
                Arriere(c);
            }
            foreach (var v in b.volees) ConstruireVolee(v);
            foreach (var bx in b.boites) ConstruireBoite(bx);
            foreach (var (a, bb, r) in b.rondins) Rondin(a, bb, r);
            if (b.portail >= 0) Portail(b);
            return Souder(_m.Construire("SM_Ksar_" + b.nom));
        }

        /// <summary>Lisse les normales entre pans voisins (sommets confondus, angle &lt; 50°) : plus de coutures aux trumeaux.</summary>
        static Mesh Souder(Mesh mesh)
        {
            var v = mesh.vertices; var n = mesh.normals;
            var groupes = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 200f);
                if (!groupes.TryGetValue(k, out var g)) groupes[k] = g = new List<int>();
                g.Add(i);
            }
            var res = (Vector3[])n.Clone();
            foreach (var g in groupes.Values)
            {
                if (g.Count < 2) continue;
                foreach (int i in g)
                {
                    Vector3 s = Vector3.zero;
                    foreach (int j in g) if (Vector3.Dot(n[i], n[j]) > 0.64f) s += n[j];
                    res[i] = s.normalized;
                }
            }
            mesh.normals = res; mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>Porte du ksar : vantaux de palmier dans la skifa, contreforts, rondins en saillie, banquettes.</summary>
        static void Portail(Corps b)
        {
            var p = b.portes[b.portail][0]; float z = b.prof;
            float zp = z - 0.7f, demi = p.l / 2;
            // tympan maçonné au-dessus du linteau, linteau de palmier
            float yl = p.seuil + p.hp - 0.05f;
            Region(1, p.XL, p.XR, 10, _ => yl, p.Haut, zp, 3, new Vector3(0, 0, 1));
            Region(1, p.XL, p.XR, 10, _ => yl, p.Haut, zp - 0.05f, 3, new Vector3(0, 0, -1));
            Rondin(new Vector3(p.XL - 0.1f, yl - 0.05f, zp + 0.06f), new Vector3(p.XR + 0.1f, yl - 0.04f, zp + 0.06f), 0.11f);
            // vantail gauche fermé, vantail droit ouvert vers la cour
            void Vantail(Vector3 c, Vector3 dr, float lg)
            {
                var dn = Vector3.Cross(Vector3.up, dr).normalized;
                _m.Pave(4, Pm(c), _b.V(dr).normalized, Vector3.up, _b.V(dn).normalized, new Vector3(lg / 2, (yl - 0.05f - p.seuil) / 2, 0.045f), 1.1f);
            }
            float hv = (yl - 0.05f + p.seuil) / 2;
            Vantail(new Vector3(p.XL + demi / 2, hv, zp - 0.1f), Vector3.right, demi - 0.04f);
            float a = 72f * Mathf.Deg2Rad; var dir = new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a));
            Vantail(new Vector3(p.XR, hv, zp - 0.1f) + dir * (demi / 2), dir, demi - 0.04f);
            // contreforts et banquettes de pierre de part et d'autre, rondins en saillie au-dessus de l'arc
            foreach (float s in new[] { -1f, 1f })
            {
                float xc = p.xc + s * (demi + 0.5f);
                ConstruireBoite(new Boite { x0 = xc - 0.45f, x1 = xc + 0.45f, y0 = Pied, y1 = p.Sommet + 0.75f, z0 = z - 0.3f, z1 = z + 0.55f, dessus = 0, arriere = true });
                float xb = p.xc + s * (demi + 2.0f);
                ConstruireBancExterieur(xb - 1.0f, xb + 1.0f, z);
            }
            for (int k = 0; k < 5; k++)
            {
                float xx = p.XL - 0.2f + (p.l + 0.4f) * k / 4f;
                Rondin(new Vector3(xx, p.Sommet + 0.55f, z - 0.4f), new Vector3(xx + 0.02f, p.Sommet + 0.57f, z + 0.42f), 0.065f);
            }
        }

        static void ConstruireBancExterieur(float x0, float x1, float z)
        {
            Vector3 P(float x, float y, float zz) => new Vector3(x, y, zz);
            float y1 = 0.45f, z1 = z + 0.6f, z0 = z - 0.1f;
            Q(3, P(x0, y1, z0), P(x1, y1, z0), P(x1, y1, z1), P(x0, y1, z1), Vector3.up, UVH);
            Q(3, P(x0, Pied, z1), P(x1, Pied, z1), P(x1, y1, z1), P(x0, y1, z1), new Vector3(0, 0, 1), UVF);
            Q(3, P(x0, Pied, z0), P(x0, Pied, z1), P(x0, y1, z1), P(x0, y1, z0), new Vector3(-1, 0, 0), UVC);
            Q(3, P(x1, Pied, z0), P(x1, Pied, z1), P(x1, y1, z1), P(x1, y1, z0), new Vector3(1, 0, 0), UVC);
        }

        // ================================================================== le ksar
        public class Resultat
        {
            public readonly List<(string nom, Mesh mesh, bool patine)> corps = new();
            public Mesh objets;
            public readonly List<(Vector3 centre, Vector3 taille)> collisions = new();   // espace du maillage
        }

        static void Collision(Corps b, Vector3 a, Vector3 c, Resultat res)
        {
            var p = M(b.P(a)); var q = M(b.P(c));
            res.collisions.Add(((p + q) * 0.5f, new Vector3(Mathf.Abs(p.x - q.x), Mathf.Abs(p.y - q.y), Mathf.Abs(p.z - q.z))));
        }

        /// <summary>Construit les quatre corps, les objets de la cour et les rochers du pied des murs.</summary>
        public static Resultat Construire(Func<Vector2, float> solKsar)
        {
            var res = new Resultat();
            float lc = W - 2 * D + 2f, zs = D - 1f, pc = D - 0.25f;
            var A = NouveauCorps("Sud", L, D, 11, 4, 0.75f, p => new Vector3(p.x, p.y, D - p.z), v => new Vector3(v.x, v.y, -v.z), coin: D + 0.5f);
            var B = NouveauCorps("Nord", L, D, 23, 4, 0.5f, p => new Vector3(L - p.x, p.y, W - D + p.z), v => new Vector3(-v.x, v.y, v.z), coin: D + 0.5f);
            var C = NouveauCorps("Ouest_Porte", lc, pc, 37, 3, 0.6f, p => new Vector3(D - p.z, p.y, zs + p.x), v => new Vector3(-v.z, v.y, v.x), portail: true);
            var E = NouveauCorps("Est", lc, pc, 41, 3, 0.75f, p => new Vector3(L - D + p.z, p.y, zs + p.x), v => new Vector3(v.z, v.y, v.x));

            // ouvertures cachées par les corps voisins aux angles de la cour
            foreach (var b in new[] { A, B }) { _b = b; Masquer((c, l, p) => p.XL < D + 0.4f || p.XR > L - D - 0.4f); }
            foreach (var b in new[] { C, E }) { _b = b; Masquer((c, l, p) => p.XL < 1.5f || p.XR > lc - 1.5f); }

            // escaliers : grand escalier à trois volées au sud, deux volées au nord, une volée et sa coursive à l'est
            _b = A; Escalier(13f, 1, 3); Masquer(CacheeParEscalier);
            _b = B; Escalier(33f, -1, 2); Masquer(CacheeParEscalier);
            _b = E; float fin = Escalier(2.2f, 1, 1);
            float yC = E.boites.Count > 0 ? E.boites[^1].y1 : 3f;
            Coursive(fin, Mathf.Min(fin + 8f, lc - 2.2f), 1, yC);
            Masquer(CacheeParEscalier);
            // échelle de palmier au nord, vers une ghorfa du premier niveau
            _b = B; int cE = B.Col(20f);
            if (cE >= 0 && B.niv[cE] > 1)
            {
                ForcerPorte(cE, 1, 20f, B.bas[cE][1] + 0.22f);
                var p = B.portes[cE][1];
                if (p != null)
                    foreach (float s in new[] { -1f, 1f })
                        B.rondins.Add((new Vector3(p.xc + s * 0.24f, 0f, -1.15f), new Vector3(p.xc + s * 0.24f, p.seuil + 0.55f, B.Z(1) - 0.06f), 0.045f));
                if (p != null)
                    for (float y = 0.32f; y < p.seuil + 0.3f; y += 0.33f)
                    {
                        float t = y / (p.seuil + 0.55f), z = Mathf.Lerp(-1.15f, B.Z(1) - 0.06f, t);
                        B.rondins.Add((new Vector3(p.xc - 0.26f, y, z), new Vector3(p.xc + 0.26f, y, z), 0.025f));
                    }
                // les ghorfas du rez-de-chaussée derrière l'échelle restent visibles
            }

            foreach (var (b, patine) in new[] { (A, false), (B, true), (C, true), (E, false) })
            {
                res.corps.Add((b.nom, Construire(b), patine));
                // collisions : le corps entier (la skifa de la porte reste ouverte)
                float hMin = Enumerable.Range(0, b.N).Min(c => b.Crete(c, b.niv[c] - 1));
                if (b.portail < 0) Collision(b, new Vector3(0, Pied, -0.05f), new Vector3(b.len, hMin, b.prof), res);
                else
                {
                    var p = b.portes[b.portail][0];
                    Collision(b, new Vector3(0, Pied, -0.05f), new Vector3(p.XL, hMin, b.prof + 0.5f), res);
                    Collision(b, new Vector3(p.XR, Pied, -0.05f), new Vector3(b.len, hMin, b.prof + 0.5f), res);
                    Collision(b, new Vector3(p.XL, p.Sommet, -0.05f), new Vector3(p.XR, hMin, b.prof), res);
                }
                foreach (var v in b.volees) Collision(b, new Vector3(Mathf.Min(v.xa, v.xb), Pied, v.ze), new Vector3(Mathf.Max(v.xa, v.xb), Mathf.Max(v.ya, v.yb), v.zi), res);
                foreach (var bx in b.boites) Collision(b, new Vector3(bx.x0, Pied, bx.z0), new Vector3(bx.x1, bx.y1, bx.z1), res);
            }
            res.objets = Objets(solKsar, C, res);
            return res;
        }

        // ================================================================== objets : greniers, pierres, éboulis
        static Vector3 K(float x, float z, Func<Vector2, float> sol) => M(new Vector3(x, sol(new Vector2(x, z)), z));

        static void Caillou(Maillage m, Vector3 o, float r, float h, float g, int s = 8)
        {
            var prof = new List<Vector2> { new(0.001f, 0f), new(r * 0.92f, 0f), new(r, h * 0.3f), new(r * 0.8f, h * 0.72f), new(r * 0.42f, h * 0.96f), new(0.001f, h) };
            m.Tour(s, o - Vector3.up * h * 0.22f, prof, 9, 1.2f, 0.8f, g, (a, y) => 1f + 0.22f * Mathf.Sin(a * 2f + g) + 0.13f * Mathf.Sin(a * 3f + g * 1.7f) + 0.08f * Mathf.Sin(a * 5f + g * 0.3f));
        }

        static void Eboulis(Maillage m, Vector3 o, float r, float h, float g)
        {
            var prof = new List<Vector2> { new(0.001f, -0.1f), new(r, -0.1f), new(r * 0.85f, h * 0.15f), new(r * 0.5f, h * 0.6f), new(r * 0.15f, h), new(0.001f, h) };
            m.Tour(7, o, prof, 14, 2f, 1.5f, g, (a, y) => 1f + 0.2f * Mathf.Sin(a * 2f + g) + 0.1f * Mathf.Sin(a * 4f + g));
            var rnd = new System.Random((int)(g * 1000));
            for (int k = 0; k < 6; k++)
            {
                float an = (float)rnd.NextDouble() * 6.28f, d = r * (0.5f + 0.6f * (float)rnd.NextDouble());
                Caillou(m, o + new Vector3(Mathf.Sin(an) * d, h * 0.1f, Mathf.Cos(an) * d), 0.12f + 0.12f * (float)rnd.NextDouble(), 0.12f + 0.1f * (float)rnd.NextDouble(), an, 8);
            }
        }

        static Mesh Objets(Func<Vector2, float> sol, Corps porte, Resultat res)
        {
            // 0 terre cuite, 1 alfa, 2 margoum, 3 bois, 4 cailloux, 5 chaux, 6 fond, 7 enduit, 8 pierre du ksar
            var m = new Maillage(9);
            var rnd = new System.Random(5);
            float R() => (float)rnd.NextDouble();

            // jarres et couffins de grain au pied des ghorfas
            void Jarres(float x, float z, int n, float dx)
            {
                for (int k = 0; k < n; k++)
                {
                    var o = K(x + k * dx + (R() - 0.5f) * 0.2f, z + (R() - 0.5f) * 0.25f, sol);
                    if (R() < 0.7f) { MatmataSA.Jarre(m, o, 0.78f + 0.25f * R(), 0.30f + 0.06f * R(), R() * 6f); res.collisions.Add((o + Vector3.up * 0.45f, new Vector3(0.6f, 0.9f, 0.6f))); }
                    else MatmataSA.Cruche(m, o, 0.42f + 0.1f * R(), R() * 6f);
                }
            }
            Jarres(31.0f, D + 0.55f, 4, 0.72f);
            Jarres(17.5f, W - D - 0.55f, 3, -0.7f);
            Jarres(L - D - 0.6f, 21.5f, 2, 0f);
            foreach (var (x, z) in new[] { (10.5f, D + 0.7f), (11.3f, D + 1.1f), (L - D - 0.8f, 13.0f), (L - D - 1.3f, 13.6f), (26.0f, W - D - 0.8f), (36.0f, 16.0f) })
                MatmataSA.Couffin(m, K(x, z, sol), 0.24f + 0.06f * R(), 0.3f + 0.08f * R());

            // meule de pierre posée contre un mur, mortier de pierre
            var meule = new List<Vector2> { new(0.09f, 0f), new(0.52f, 0f), new(0.55f, 0.08f), new(0.52f, 0.17f), new(0.09f, 0.17f), new(0.09f, 0.0f) };
            m.Tour(8, K(14.5f, W - D - 1.1f, sol), meule, 20, 2f, 0.6f, 0.3f);
            m.Tour(8, K(14.6f, W - D - 1.1f, sol) + Vector3.up * 0.17f, meule.Select(q => new Vector2(q.x * 0.92f, q.y * 0.9f)).ToList(), 20, 2f, 0.6f, 1.1f);
            var mortier = new List<Vector2> { new(0.001f, 0f), new(0.3f, 0f), new(0.34f, 0.35f), new(0.3f, 0.42f), new(0.2f, 0.42f), new(0.17f, 0.2f), new(0.001f, 0.2f) };
            m.Tour(8, K(33.5f, D + 2.0f, sol), mortier, 14, 1.5f, 0.6f, 0.7f, (a, y) => 1f + 0.05f * Mathf.Sin(a * 3f));

            // dalles usées de la skifa vers le centre de la cour
            var pp = porte.portes[porte.portail][0];
            float zPorte = D - 1f + pp.xc;
            for (float x = 0.6f; x < D + 7f; x += 0.55f + 0.2f * R())
                for (int k = -2; k <= 2; k++)
                {
                    if (R() < (x < D ? 0.1f : 0.45f)) continue;
                    float z = zPorte + k * 0.5f + (R() - 0.5f) * 0.2f, a = R() * 0.6f;
                    var c = K(x, z, sol) + Vector3.up * 0.015f;
                    m.Pave(8, c, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), Vector3.up, new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)), new Vector3(0.2f + 0.08f * R(), 0.035f, 0.17f + 0.07f * R()), 1.2f);
                }

            // éboulis d'enduit et de moellons au pied des murs (dehors et dans la cour)
            foreach (var (x, z, r) in new[] { (3f, -0.9f, 1.4f), (19f, -1.1f, 1.0f), (38f, -0.8f, 1.6f), (L + 0.9f, 9f, 1.3f), (L + 1.0f, 25f, 1.0f), (12f, W + 1.0f, 1.5f), (33f, W + 0.9f, 1.1f), (-0.4f, 7.5f, 1.0f), (-0.4f, 26f, 1.2f), (D + 0.6f, D + 0.8f, 0.8f), (L - D - 0.7f, W - D - 0.7f, 0.9f) })
                Eboulis(m, K(x, z, sol), r, r * 0.38f, x * 0.37f + z);

            // pierres éparses autour du ksar
            for (int k = 0; k < 70; k++)
            {
                float t = R(), side = R(); float x, z;
                float marge = 1.5f + 9f * R() * R();
                if (side < 0.35f) { x = t * L; z = -marge; }
                else if (side < 0.7f) { x = t * L; z = W + marge; }
                else if (side < 0.85f) { x = -marge; z = t * W; }
                else { x = L + marge; z = t * W; }
                if (x < 0.2f && Mathf.Abs(z - zPorte) < 4f) continue;
                Caillou(m, K(x, z, sol), 0.1f + 0.35f * R() * R(), 0.08f + 0.2f * R() * R(), R() * 6f, 4);
            }
            for (int k = 0; k < 18; k++)
                Caillou(m, K(D + 0.5f + R() * (L - 2 * D - 1), D + 0.4f + R() * (W - 2 * D - 0.8f), sol), 0.07f + 0.12f * R(), 0.06f + 0.08f * R(), R() * 6f, 4);
            return m.Construire("SM_Ksar_Objets");
        }
    }
}

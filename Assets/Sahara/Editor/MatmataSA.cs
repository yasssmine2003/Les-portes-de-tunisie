using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Maison troglodyte inspirée de Matmata : une cour circulaire creusée dans une couche de lœss compact
    /// (≈ 10,5 m de diamètre, 6,6 m de profondeur), des pièces voûtées taillées horizontalement dans ses parois,
    /// deux greniers en hauteur, une citerne, et une entrée par un tunnel court puis une tranchée à marches.
    ///
    /// Repère local : origine au centre de la cour, au niveau du sol (y = 0), azimut θ compté depuis le nord (+z)
    /// dans le sens horaire ; la paroi est décrite par son rayon R(θ, y).
    /// Tout est généré ici (géométrie, matériaux, retouches locales du terrain) ; voir SaharaBuilder.Matmata.cs.
    /// </summary>
    public static class MatmataSA
    {
        // ------------------------------------------------------------------ dimensions
        /// <summary>Centre de la cour (x, z) : fond plat du couloir, au sud-est du « fond du couloir » du parcours.</summary>
        public static readonly Vector2 Centre = new Vector2(485f, 72f);
        public const float Profondeur = 6.6f;
        const float RayonMoyen = 5.25f;

        /// <summary>Azimut de l'entrée (vers le nord-ouest : le voyageur arrive du couloir).</summary>
        public const float AzEntree = 309f;
        const float LongueurTunnel = 4.0f;
        const int Marches = 26;
        const float Giron = 0.34f;
        const float SeuilTunnel = 0.30f;                    // le tunnel monte de 30 cm vers la tranchée
        public static float DebutTranchee => RayonParoi(AzEntree * Mathf.Deg2Rad, -Profondeur + 1f) + LongueurTunnel;
        public static float FinTranchee => DebutTranchee + Marches * Giron;
        static float Contremarche => (Profondeur - SeuilTunnel - 0.07f) / Marches;   // la dernière marche reste 7 cm sous le collet

        public const string DossierArt = "Assets/Sahara/Art/Matmata";
        public const string DossierMaillages = "Assets/Sahara/Scenes/Sahara_GrandErg_Douz/Matmata";

        /// <summary>UV identiques à la couche « reg tassé » du terrain (tuile 3,7 m, décalage (1,3 ; 0,2), tuile centrale en (−768, −768)).</summary>
        public static Vector2 UVSol(Vector3 local) => new Vector2(Centre.x + local.x + 768f + 1.3f, Centre.y + local.z + 768f + 0.2f) / 3.7f;
        static Vector3 Dir(float az) => new Vector3(Mathf.Sin(az), 0f, Mathf.Cos(az));
        static float Lisse(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float F(float x, float y, int o = 2) => DunesSA.Fbm(x, y, o);

        // ------------------------------------------------------------------ la paroi de la cour
        /// <summary>Rayon de la paroi à l'azimut θ (radians) et à la hauteur y (0 = sol, −Profondeur = fond).</summary>
        public static float RayonParoi(float th, float y)
        {
            float sx = Mathf.Sin(th), cz = Mathf.Cos(th);
            float r = RayonMoyen + 0.30f * Mathf.Cos(2f * (th - 0.6f))            // plan légèrement ovale
                      + 0.26f * F(sx * 1.3f + 5f, cz * 1.3f + 9f);                    // creusement inégal
            float h = Mathf.Clamp01((y + Profondeur) / Profondeur);
            r += 0.22f * h;                                                            // fruit : la paroi s'évase vers le haut
            float levre = Mathf.Clamp01((y + 0.65f) / 0.65f);
            r += 0.45f * levre * levre;                                                // bord arrondi par l'érosion
            float pied = Mathf.Clamp01(1f - (y + Profondeur) / 0.5f);
            r -= 0.30f * pied * pied;                                                  // congé au pied de la paroi
            // surface taillée à la main : bosses, reprises d'outil, strates horizontales du lœss
            float X = sx * RayonMoyen, Z = cz * RayonMoyen;
            r += 0.10f * F(X / 1.7f + y * 0.37f + 40f, Z / 1.7f - y * 0.53f + 7f, 3);
            r += 0.035f * F(X / 0.45f + y * 0.9f + 3f, Z / 0.45f - y * 1.1f, 2);
            r += 0.03f * Mathf.Sin(2f * Mathf.PI * y / 0.62f + 2.2f * F(X / 6f + 1f, Z / 6f + 4f));
            return r;
        }

        static Vector3 SurfaceParoi(float th, float y, float retrait = 0f) => Dir(th) * (RayonParoi(th, y) - retrait) + Vector3.up * y;

        // ------------------------------------------------------------------ distance aux ouvertures (sol)
        /// <summary>Repère de la tranchée : s le long de l'axe d'entrée depuis le centre, l latéral.</summary>
        static void Tranchee(Vector2 p, out float s, out float l)
        {
            var d = new Vector2(Mathf.Sin(AzEntree * Mathf.Deg2Rad), Mathf.Cos(AzEntree * Mathf.Deg2Rad));
            // l est compté depuis l'axe courbe de la tranchée (même sens que L = up × D)
            s = Vector2.Dot(p, d); l = Vector2.Dot(p, new Vector2(d.y, -d.x)) - Decalage(s);
        }

        /// <summary>Écart latéral de l'axe de la tranchée (creusée à la main : elle ne file pas droit). Nul au débouché du tunnel.</summary>
        public static float Decalage(float s)
        {
            float t = s - DebutTranchee;
            return Lisse(0f, 2.5f, t) * (0.28f * Mathf.Sin(t * 0.42f + 0.4f) - 0.11f + 0.12f * F(s / 3f + 31f, 2.7f));
        }

        /// <summary>Demi-largeur de la tranchée à la hauteur y (évasée en haut, bord arrondi).</summary>
        static float DemiLargeur(float s, float y)
        {
            float t = Mathf.Clamp01((y + 0.5f) / 0.5f);
            return 0.86f + 0.17f * Mathf.Clamp01(1f + y / Profondeur) + 0.32f * t * t + 0.13f * F(s / 2.6f + 17f, y / 3.5f + 3f) + 0.035f * F(s / 0.5f + 2f, y / 0.5f + 9f);
        }

        /// <summary>Distance signée (m, horizontale) au bord des ouvertures au niveau du sol : &lt; 0 dans la cour ou la tranchée.</summary>
        public static float DistanceOuverture(Vector2 local)
        {
            float r = local.magnitude, th = Mathf.Atan2(local.x, local.y);
            float dCour = r - RayonParoi(th, 0f);
            Tranchee(local, out float s, out float l);
            float s0 = DebutTranchee, s1 = FinTranchee - 0.5f * Giron;          // le collet mord sur la dernière marche
            float dl = Mathf.Abs(l) - DemiLargeur(s, 0f), ds = Mathf.Max(s0 - s, s - s1);
            const float arrondi = 0.7f;                                           // coins arrondis : pas de rectangle net
            float qx = dl + arrondi, qy = ds + arrondi;
            float dTr = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - arrondi;
            return Mathf.Min(dCour, dTr);
        }

        /// <summary>Vrai si (x, z) monde est dans l'emprise de la maison et de ses abords (pas de plantes ni de cailloux).</summary>
        public static bool Exclu(float x, float z, float marge = 12f) =>
            Mathf.Abs(x - Centre.x) < 60f && Mathf.Abs(z - Centre.y) < 60f && DistanceOuverture(new Vector2(x - Centre.x, z - Centre.y)) < marge;

        // ------------------------------------------------------------------ niveau du sol
        static float? _sol;
        /// <summary>Altitude du sol autour de la cour (moyenne du relief sur 12 m).</summary>
        public static float Sol
        {
            get
            {
                if (_sol.HasValue) return _sol.Value;
                float s = 0; int n = 0;
                for (float x = -12; x <= 12; x += 2) for (float z = -12; z <= 12; z += 2)
                        if (x * x + z * z <= 144) { s += DunesSA.Hauteur(Centre.x + x, Centre.y + z); n++; }
                _sol = s / n; return _sol.Value;
            }
        }
        public static Vector3 Origine => new Vector3(Centre.x, Sol, Centre.y);

        /// <summary>Déblais d'excavation entassés autour (m au-dessus du sol), en dehors de l'arrivée de la tranchée.</summary>
        static float Deblais(Vector2 local, float d)
        {
            Tranchee(local, out float s, out float l);
            float arrivee = Lisse(3f, 7f, Vector2.Distance(new Vector2(s, l), new Vector2(FinTranchee + 2f, 0f)));
            float tas = Mathf.Clamp01(0.45f + 1.3f * F(local.x / 6f + 3f, local.y / 6f + 11f));
            return 0.6f * Lisse(3.2f, 5.5f, d) * (1f - Lisse(7f, 12f, d)) * tas * arrivee;
        }

        /// <summary>Hauteur du « collet » de terre tassée qui borde les ouvertures (au-dessus du sol ; plonge sous le terrain au-delà).</summary>
        static float Collet(Vector2 local, float d)
        {
            float bord = 2.75f + 0.3f * F(local.x / 2.2f + 8f, local.y / 2.2f + 2f);
            float bosse = (DansCour(local) ? 0.16f : 0.035f) * Lisse(0f, 0.6f, d) * (1f - Lisse(0.9f, bord, d));
            return 0.015f + bosse - 0.3f * Lisse(bord - 0.2f, bord + 0.4f, d);
        }
        static bool DansCour(Vector2 local) => local.magnitude < DebutTranchee - 1.5f;

        // ================================================================== terrain : relief, trous, sol
        /// <summary>
        /// Retouche la tuile centrale autour de la maison : sol aplani au niveau de la cour, buttes de déblais,
        /// trous du terrain sur la cour et la tranchée (cachés par le collet), reg tassé peint autour.
        /// Recalculé à partir de la fonction de relief : l'opération peut être relancée sans effet cumulatif.
        /// </summary>
        public static string RetoucherTerrain(Terrain t)
        {
            var td = t.terrainData; Vector3 o = t.transform.position;
            float pas = td.size.x / (td.heightmapResolution - 1);
            const float rayon = 42f;
            int i0 = Mathf.FloorToInt((Centre.x - rayon - o.x) / pas), j0 = Mathf.FloorToInt((Centre.y - rayon - o.z) / pas);
            int n = Mathf.CeilToInt(2 * rayon / pas) + 1;
            var h = new float[n, n];
            float G = Sol;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = o.x + (i0 + i) * pas, z = o.z + (j0 + j) * pas;
                    var loc = new Vector2(x - Centre.x, z - Centre.y);
                    float d = DistanceOuverture(loc);
                    float cible = G + (d > 0 ? Deblais(loc, d) : 0f);
                    float w = 1f - Lisse(9f, 26f, Mathf.Max(d, 0f));
                    h[j, i] = Mathf.Lerp(DunesSA.Hauteur(x, z), cible, w) / td.size.y;
                }
            td.SetHeights(i0, j0, h);

            // trous : toute maille qui touche une ouverture
            int nt = n - 1;
            var trous = new bool[nt, nt]; int nTrous = 0;
            for (int j = 0; j < nt; j++)
                for (int i = 0; i < nt; i++)
                {
                    float x = o.x + (i0 + i) * pas, z = o.z + (j0 + j) * pas;
                    bool ouvert = false;
                    for (int b = 0; b <= 4 && !ouvert; b++)
                        for (int a = 0; a <= 4 && !ouvert; a++)
                            ouvert = DistanceOuverture(new Vector2(x + a * pas / 4f - Centre.x, z + b * pas / 4f - Centre.y)) < 0.12f;
                    trous[j, i] = !ouvert; if (ouvert) nTrous++;
                }
            td.SetHoles(i0, j0, trous);

            // sol : reg tassé autour de la maison (couche existante du terrain, aucune couche ajoutée)
            int iReg = Array.FindIndex(td.terrainLayers, l => l != null && l.name.Contains("RegTasse"));
            if (iReg >= 0)
            {
                float pa = td.size.x / td.alphamapResolution;
                int a0 = Mathf.FloorToInt((Centre.x - rayon - o.x) / pa), b0 = Mathf.FloorToInt((Centre.y - rayon - o.z) / pa);
                int na = Mathf.CeilToInt(2 * rayon / pa);
                var al = td.GetAlphamaps(a0, b0, na, na);
                int nc = td.alphamapLayers;
                for (int b = 0; b < na; b++)
                    for (int a = 0; a < na; a++)
                    {
                        float x = o.x + (a0 + a + 0.5f) * pa, z = o.z + (b0 + b + 0.5f) * pa;
                        var loc = new Vector2(x - Centre.x, z - Centre.y);
                        float d = DistanceOuverture(loc) + 3f * F(x / 7f + 2f, z / 7f + 5f);
                        float w = 0.9f * (1f - Lisse(3.5f, 10f, d));
                        // repartir des poids de la scène construite (première couche seule : le matériau du terrain fait le reste),
                        // pour que la retouche puisse être relancée sans s'accumuler
                        for (int c = 0; c < nc; c++) al[b, a, c] = c == 0 ? 1f : 0f;
                        float ancien = al[b, a, iReg];
                        float reg = Mathf.Max(ancien, w);
                        float reste = 1f - ancien, k = reste > 1e-4f ? (1f - reg) / reste : 0f;
                        for (int c = 0; c < nc; c++) al[b, a, c] = c == iReg ? reg : al[b, a, c] * k;
                    }
                td.SetAlphamaps(a0, b0, al);
            }
            EditorUtility.SetDirty(td);
            return $"terrain retouché sur {2 * rayon:0} m, {nTrous} mailles ouvertes (trous de {pas:0.0} m), sol au niveau {G:0.00} m";
        }

        // ================================================================== matériaux
        static Texture2D Tex(string nom, bool normale = false, bool lineaire = false, int max = 2048)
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

        static Material Mat(string nom, string tex, Color teinte, float lisse = 1f, bool cartes = true, float relief = 1f, int max = 2048)
        {
            MedinaAssetUtil.EnsureFolder(DossierArt);
            string chemin = $"{DossierArt}/M_MA_{nom}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetTexture("_BaseMap", Tex($"T_MA_{tex}_Albedo", max: max)); m.SetColor("_BaseColor", teinte);
            if (cartes)
            {
                m.SetTexture("_BumpMap", Tex($"T_MA_{tex}_Normal", normale: true, max: max)); m.SetFloat("_BumpScale", relief); m.EnableKeyword("_NORMALMAP");
                var ms = Tex($"T_MA_{tex}_Masque", lineaire: true, max: 1024);
                m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0f);
                m.SetTexture("_OcclusionMap", ms); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
            }
            else { m.SetFloat("_Smoothness", 0.12f * lisse); m.SetFloat("_Metallic", 0f); }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Collet des abords : mêmes textures et même placage que la couche « reg tassé » du terrain (raccord invisible).</summary>
        static Material MatTerrain()
        {
            string chemin = $"{DossierArt}/M_MA_Sol_Abords.mat", d = TerrainSA.Dossier;
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/T_SA_RegTasse_Albedo.png")); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/T_SA_RegTasse_Normal.png")); m.SetFloat("_BumpScale", 0.8f); m.EnableKeyword("_NORMALMAP");
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/T_SA_RegTasse_Masque.png");
            m.SetTexture("_OcclusionMap", ms); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength", 1f);
            m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", 0.06f); m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true; EditorUtility.SetDirty(m);
            return m;
        }

        public class Materiaux
        {
            public Material paroi, interieur, fond, sol, abords, chaux, bois, terreCuite, margoum, halfa, pierre;
        }

        public static Materiaux Materiaux_()
        {
            var mm = new Materiaux
            {
                paroi = Mat("Paroi", "Paroi", Color.white, 1f, relief: 1.15f),
                // l'intérieur des pièces ne reçoit presque que le rebond de la cour : teinte assombrie (pas de lumière ajoutée)
                interieur = Mat("Paroi_Interieur", "Paroi", new Color(0.78f, 0.72f, 0.65f), 0.6f, relief: 1.0f),
                fond = Mat("Paroi_Fond", "Paroi", new Color(0.52f, 0.47f, 0.42f), 0.3f, relief: 0.8f),
                sol = Mat("Sol_Cour", "Sol", new Color(1.12f, 1.05f, 0.96f), 1f, relief: 0.9f, max: 1024),
                abords = MatTerrain(),
                chaux = Mat("Chaux", "Chaux", new Color(0.86f, 0.84f, 0.80f), 1f, relief: 0.7f, max: 1024),
                bois = Mat("Bois_Palmier", "Bois", Color.white, 1f, relief: 1.0f, max: 1024),
                terreCuite = Mat("TerreCuite", "TerreCuite", Color.white, 1f, relief: 0.5f, max: 1024),
                margoum = Mat("Margoum", "Margoum", Color.white, 0.5f, cartes: false, max: 512),
                halfa = Mat("Halfa", "Halfa", Color.white, 0.5f, cartes: false, max: 512),
                pierre = AssetDatabase.LoadAssetAtPath<Material>("Assets/Sahara/Art/Vegetation/M_SA_Cailloux.mat"),
            };
            if (mm.pierre == null) mm.pierre = mm.paroi;
            AssetDatabase.SaveAssets();
            return mm;
        }

        // ================================================================== constructeur de maillages
        /// <summary>Maillage à sous-maillages ; chaque face est orientée vers une direction voulue (pas d'erreur d'enroulement).</summary>
        public class Maillage
        {
            public readonly List<Vector3> v = new();
            public readonly List<Vector2> uv = new();
            public readonly List<List<int>> sous = new();
            public Maillage(int nSous) { for (int i = 0; i < nSous; i++) sous.Add(new List<int>()); }

            public int Sommet(Vector3 p, Vector2 t) { v.Add(p); uv.Add(t); return v.Count - 1; }

            public void Tri(int s, int a, int b, int c, Vector3 vers)
            {
                var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (n.sqrMagnitude < 1e-12f) return;
                var l = sous[s];
                if (Vector3.Dot(n, vers) >= 0f) { l.Add(a); l.Add(b); l.Add(c); } else { l.Add(a); l.Add(c); l.Add(b); }
            }
            public void Quad(int s, int a, int b, int c, int d, Vector3 vers) { Tri(s, a, b, c, vers); Tri(s, a, c, d, vers); }

            /// <summary>Quad à sommets propres (arêtes vives), UV planes en mètres / tuile.</summary>
            public void QuadLibre(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 vers, float tuile = 1f, Vector3? axeU = null)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                var u = axeU ?? (Mathf.Abs(n.y) > 0.7f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized);
                var w = Vector3.Cross(n, u).normalized;
                Vector2 T(Vector3 p) => new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, w)) / tuile;
                Quad(s, Sommet(a, T(a)), Sommet(b, T(b)), Sommet(c, T(c)), Sommet(d, T(d)), vers);
            }

            /// <summary>Pavé orienté (repère dr, du, dn ; demi-tailles), toutes faces vers l'extérieur.</summary>
            public void Pave(int s, Vector3 c, Vector3 dr, Vector3 du, Vector3 dn, Vector3 demi, float tuile = 1f)
            {
                Vector3 X = dr * demi.x, Y = du * demi.y, Z = dn * demi.z;
                Vector3 P(int i, int j, int k) => c + X * i + Y * j + Z * k;
                void Face(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 n, Vector3 axe) => QuadLibre(s, a, b, cc, d, n, tuile, axe);
                Face(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), -dn, dr);
                Face(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), dn, dr);
                Face(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), -dr, dn);
                Face(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), dr, dn);
                Face(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), du, dr);
                Face(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), -du, dr);
            }

            /// <summary>Solide de révolution (profil (rayon, hauteur) du bas vers le haut), UV u = tour, v = hauteur.</summary>
            public void Tour(int s, Vector3 o, IList<Vector2> profil, int segments, float tuileU, float tuileV, float phase = 0f, Func<float, float, float> bosse = null)
            {
                int n = profil.Count; var idx = new int[n, segments + 1];
                float longueur = 0f; var cumul = new float[n];
                for (int k = 1; k < n; k++) { longueur += Vector2.Distance(profil[k], profil[k - 1]); cumul[k] = longueur; }
                for (int k = 0; k < n; k++)
                    for (int a = 0; a <= segments; a++)
                    {
                        float ang = phase + a / (float)segments * Mathf.PI * 2f;
                        float r = profil[k].x * (bosse != null ? bosse(ang, profil[k].y) : 1f);
                        idx[k, a] = Sommet(o + new Vector3(Mathf.Sin(ang) * r, profil[k].y, Mathf.Cos(ang) * r), new Vector2(a / (float)segments * tuileU, cumul[k] / tuileV));
                    }
                for (int k = 0; k < n - 1; k++)
                    for (int a = 0; a < segments; a++)
                    {
                        float ang = phase + (a + 0.5f) / segments * Mathf.PI * 2f;
                        Vector2 dp = profil[k + 1] - profil[k];
                        // normale du profil (vers l'extérieur si le profil monte, vers l'intérieur s'il redescend dans le col)
                        var radial = new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang));
                        Vector3 vers = (radial * dp.y - Vector3.up * dp.x).normalized;
                        Quad(s, idx[k, a], idx[k, a + 1], idx[k + 1, a + 1], idx[k + 1, a], vers);
                    }
            }

            /// <summary>Quad aux UV données par une fonction de la position (placage continu entre maillages).</summary>
            public void QuadF(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 vers, Func<Vector3, Vector2> f)
                => Quad(s, Sommet(a, f(a)), Sommet(b, f(b)), Sommet(c, f(c)), Sommet(d, f(d)), vers);

            public Mesh Construire(string nom)
            {
                var m = new Mesh { name = nom, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetUVs(0, uv);
                m.subMeshCount = sous.Count;
                for (int i = 0; i < sous.Count; i++) m.SetTriangles(sous[i], i);
                m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
                return m;
            }
        }

        // ================================================================== ouvertures taillées dans la paroi
        public enum Fermeture { Ouverte, Porte, PorteEntrouverte }

        public class Ouverture
        {
            public string nom;
            public float az;            // degrés
            public float bas;           // hauteur du seuil au-dessus du fond de la cour
            public float largeur, hauteur, fleche;
            public float profondeurPiece; // 0 : niche simple
            public bool auSol, chaux, tunnel;
            public Fermeture fermeture;
            public float Th => az * Mathf.Deg2Rad;
            public float YBas => -Profondeur + bas;
        }

        /// <summary>Les ouvertures de la cour : pièces, entrée, greniers, niches, prises de pied.</summary>
        public static List<Ouverture> Ouvertures()
        {
            var l = new List<Ouverture>
            {
                new() { nom = "Piece_Nord", az = 22f, largeur = 1.55f, hauteur = 2.30f, fleche = 0.62f, profondeurPiece = 3.2f, auSol = true, chaux = true, fermeture = Fermeture.Porte },
                new() { nom = "Piece_Est", az = 80f, largeur = 1.90f, hauteur = 2.50f, fleche = 0.80f, profondeurPiece = 4.2f, auSol = true },
                new() { nom = "Piece_SudEst", az = 140f, largeur = 1.40f, hauteur = 2.15f, fleche = 0.58f, profondeurPiece = 3.4f, auSol = true, fermeture = Fermeture.PorteEntrouverte },
                new() { nom = "Piece_Sud", az = 196f, largeur = 1.70f, hauteur = 2.30f, fleche = 0.70f, profondeurPiece = 3.6f, auSol = true },
                new() { nom = "Piece_Ouest", az = 252f, largeur = 1.50f, hauteur = 2.20f, fleche = 0.60f, profondeurPiece = 3.0f, auSol = true, chaux = true, fermeture = Fermeture.Porte },
                new() { nom = "Entree", az = AzEntree, largeur = 1.45f, hauteur = 2.30f, fleche = 0.62f, auSol = true, tunnel = true },
                new() { nom = "Grenier_Est", az = 108f, bas = 3.75f, largeur = 0.95f, hauteur = 1.15f, fleche = 0.42f, profondeurPiece = 2.2f },
                new() { nom = "Grenier_Sud", az = 166f, bas = 3.95f, largeur = 0.85f, hauteur = 1.05f, fleche = 0.38f, profondeurPiece = 2.0f },
                new() { nom = "Niche_1", az = 50f, bas = 1.25f, largeur = 0.46f, hauteur = 0.58f, fleche = 0.2f, profondeurPiece = 0.38f },
                new() { nom = "Niche_2", az = 224f, bas = 1.15f, largeur = 0.52f, hauteur = 0.62f, fleche = 0.22f, profondeurPiece = 0.42f },
                new() { nom = "Niche_Lampe", az = 284f, bas = 1.45f, largeur = 0.30f, hauteur = 0.38f, fleche = 0.13f, profondeurPiece = 0.26f },
            };
            return l;
        }

        /// <summary>Contour (s, y) d'une ouverture : bas-gauche, bas-droite, montant droit, arc, montant gauche. Légèrement irrégulier.</summary>
        static List<Vector2> Contour(Ouverture o, float dilatation = 0f)
        {
            var p = new List<Vector2>();
            float w = o.largeur * 0.5f + dilatation, h = o.hauteur + dilatation, f = o.fleche + dilatation * 0.5f;
            float graine = o.az * 0.37f;
            float Irr(float t) => 1f + 0.025f * F(t * 2.5f + graine, graine * 0.7f + 3f);
            float yb = o.auSol ? -1.0f : -dilatation;               // au sol, le contour plonge sous le fond (seuil caché)
            p.Add(new Vector2(-w, yb)); p.Add(new Vector2(w, yb));
            if (o.auSol) p.Add(new Vector2(w * Irr(0f), 0f));
            int nMont = 4;
            for (int k = 1; k <= nMont; k++) { float y = Mathf.Lerp(0f, h - f, k / (float)nMont); p.Add(new Vector2(w * Irr(y), y)); }
            int nArc = 14;
            for (int k = 1; k < nArc; k++)
            {
                float a = k / (float)nArc * Mathf.PI;
                p.Add(new Vector2(Mathf.Cos(a) * w * Irr(a + 5f), h - f + Mathf.Sin(a) * f * Irr(a + 9f)));
            }
            for (int k = nMont; k >= 1; k--) { float y = Mathf.Lerp(0f, h - f, k / (float)nMont); p.Add(new Vector2(-w * Irr(y + 11f), y)); }
            if (o.auSol) p.Add(new Vector2(-w * Irr(11f), 0f));
            return p;
        }

        static bool Dans(List<Vector2> poly, Vector2 q)
        {
            bool dedans = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) dedans = !dedans;
            return dedans;
        }

        /// <summary>Rayon de référence d'une ouverture (pour convertir s en angle).</summary>
        static float RayonRef(Ouverture o) => RayonParoi(o.Th, o.YBas + o.hauteur * 0.5f);

        /// <summary>Point de la paroi correspondant à (s, y) d'une ouverture (y compté depuis son seuil).</summary>
        static Vector3 PointParoi(Ouverture o, Vector2 sy, float retrait = 0f)
        {
            float th = o.Th + sy.x / RayonRef(o);
            return SurfaceParoi(th, o.YBas + Mathf.Max(sy.y, o.auSol ? 0f : sy.y), retrait);
        }

        // ================================================================== la cour : paroi et fond
        public static Mesh ParoiCour(List<Ouverture> ouvertures)
        {
            var m = new Maillage(1);
            const int nTh = 176; const float pasY = 0.2f;
            int nY = Mathf.CeilToInt(Profondeur / pasY);
            var id = new int[nTh + 1, nY + 1];
            for (int j = 0; j <= nY; j++)
                for (int i = 0; i <= nTh; i++)
                {
                    float th = i / (float)nTh * Mathf.PI * 2f, y = -Profondeur + j * Profondeur / nY;
                    id[i, j] = m.Sommet(SurfaceParoi(th, y), new Vector2(th * RayonMoyen / 2.6f, y / 2.6f));
                }
            var dilates = new List<(Ouverture, List<Vector2>)>();
            foreach (var o in ouvertures) dilates.Add((o, Contour(o, 0.11f)));
            for (int j = 0; j < nY; j++)
                for (int i = 0; i < nTh; i++)
                {
                    float th = (i + 0.5f) / nTh * Mathf.PI * 2f, y = -Profondeur + (j + 0.5f) * Profondeur / nY;
                    bool trou = false;
                    foreach (var (o, c) in dilates)
                    {
                        float dth = Mathf.DeltaAngle(o.az, th * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        if (Mathf.Abs(dth) > 0.6f) continue;
                        if (Dans(c, new Vector2(dth * RayonRef(o), y - o.YBas))) { trou = true; break; }
                    }
                    if (trou) continue;
                    m.Quad(0, id[i, j], id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], -Dir(th));
                }
            return m.Construire("MA_Paroi_Cour");
        }

        public static Mesh FondCour()
        {
            var m = new Maillage(1);
            const int nTh = 96, nR = 14;
            int centre = m.Sommet(new Vector3(0, -Profondeur - 0.07f, 0), Vector2.zero);
            var id = new int[nTh + 1, nR + 1];
            for (int k = 1; k <= nR; k++)
                for (int i = 0; i <= nTh; i++)
                {
                    float th = i / (float)nTh * Mathf.PI * 2f, t = k / (float)nR;
                    float r = (RayonParoi(th, -Profondeur) + 0.06f) * t;
                    var p = Dir(th) * r;
                    // terre battue en très légère cuvette vers la bouche de la citerne
                    float y = -Profondeur - 0.07f * (1f - t * t) + 0.015f * F(p.x / 0.9f + 4f, p.z / 0.9f + 1f);
                    p.y = y; id[i, k] = m.Sommet(p, new Vector2(p.x, p.z) / 2.2f);
                }
            var jupe = new int[nTh + 1];
            for (int i = 0; i <= nTh; i++)
            {
                float th = i / (float)nTh * Mathf.PI * 2f;
                var p = Dir(th) * (RayonParoi(th, -Profondeur) + 0.6f); p.y = -Profondeur - 0.04f;
                jupe[i] = m.Sommet(p, new Vector2(p.x, p.z) / 2.2f);
            }
            for (int i = 0; i < nTh; i++)
            {
                m.Tri(0, centre, id[i, 1], id[i + 1, 1], Vector3.up);
                for (int k = 1; k < nR; k++) m.Quad(0, id[i, k], id[i + 1, k], id[i + 1, k + 1], id[i, k + 1], Vector3.up);
                m.Quad(0, id[i, nR], id[i + 1, nR], jupe[i + 1], jupe[i], Vector3.up);
            }
            return m.Construire("MA_Fond_Cour");
        }

        // ================================================================== pièces, niches, encadrements, chaux
        /// <summary>
        /// Sous-maillages : 0 paroi (ébrasement), 1 intérieur, 2 fond, 3 chaux.
        /// Chaque ouverture : un collet de terre épaissi autour (chaulé ou non), l'ébrasement, puis la pièce voûtée plus large.
        /// </summary>
        public static Mesh Pieces(List<Ouverture> ouvertures)
        {
            var m = new Maillage(4);
            foreach (var o in ouvertures)
            {
                if (o.tunnel) { Encadrement(m, o, 0); continue; }
                var c = Contour(o);
                Vector3 N = Dir(o.Th), R = Vector3.Cross(Vector3.up, N);
                bool niche = o.profondeurPiece < 1f;
                float ebrasement = niche ? o.profondeurPiece : 0.75f;
                bool fermee = o.fermeture == Fermeture.Porte;
                float profondeurVue = fermee ? 0.95f : ebrasement;               // derrière une porte fermée : un fond sombre, loin derrière les planches

                // anneau 0 sur la paroi, puis extrusion selon N
                int n = c.Count;
                var a0 = new Vector3[n];
                for (int k = 0; k < n; k++) a0[k] = PointParoi(o, c[k]);
                float Seuil(float y) => o.auSol ? Mathf.Max(y, 0f) : y;
                var basePt = SurfaceParoi(o.Th, o.YBas);
                // profondeur de référence de chaque point : le long de N depuis la paroi
                var anneaux = new List<Vector3[]> { a0 };
                var profs = new List<float> { 0f };
                var pasProf = new List<float>();
                foreach (float d in new[] { 0.25f, 0.5f }) if (d < profondeurVue - 0.05f) pasProf.Add(d);
                pasProf.Add(profondeurVue);
                foreach (float d in pasProf)
                {
                    var a = new Vector3[n];
                    for (int k = 0; k < n; k++)
                    {
                        var p = basePt + R * c[k].x + Vector3.up * Seuil(c[k].y);
                        float dSurf = Vector3.Dot(a0[k] - basePt, N);
                        a[k] = p + N * (Mathf.Max(dSurf, 0f) + d) + Vector3.up * (o.auSol ? 0f : 0f);
                        if (o.auSol && c[k].y < 0f) a[k].y = o.YBas;
                    }
                    anneaux.Add(a); profs.Add(d);
                }
                // seuil au sol : les points du contour sous le fond sont ramenés au niveau du seuil
                if (o.auSol) for (int k = 0; k < n; k++) if (c[k].y < 0f) a0[k] = SurfaceParoi(o.Th + c[k].x / RayonRef(o), o.YBas) - N * 0.02f;

                Bande(m, anneaux, 0, basePt, N, o);
                var dernier = anneaux[anneaux.Count - 1];

                if (niche) { Bouchon(m, dernier, 2, N, o.chaux ? 0 : 0); }
                else if (fermee) { Bouchon(m, dernier, 2, N, 0); }
                else
                {
                    // la pièce : voûte plus large et plus haute, puis le fond
                    var piece = new List<Vector3[]>();
                    float largeurPiece = o.auSol ? 1.75f : 1.45f, hauteurPiece = o.auSol ? 1.18f : 1.1f;
                    foreach (float d in new[] { 0f, o.profondeurPiece * 0.5f, o.profondeurPiece })
                    {
                        var a = new Vector3[n];
                        for (int k = 0; k < n; k++)
                        {
                            float y = Seuil(c[k].y);
                            var q = new Vector2(c[k].x * largeurPiece, y * hauteurPiece);
                            var p = basePt + R * q.x + Vector3.up * q.y + N * (ebrasement + d);
                            if (o.auSol && c[k].y < 0f) p.y = o.YBas;
                            a[k] = p;
                        }
                        piece.Add(a);
                    }
                    // couronne qui relie l'ébrasement à la pièce (revers du mur, face vers la cour)
                    for (int k = 0; k < n; k++)
                    {
                        int k2 = (k + 1) % n;
                        if (o.auSol && c[k].y < 0f && c[k2].y < 0f) continue;
                        Quadr(m, 1, dernier[k], dernier[k2], piece[0][k2], piece[0][k], N);
                    }
                    var axe = basePt + Vector3.up * o.hauteur * 0.5f;
                    for (int r = 0; r < piece.Count - 1; r++)
                        for (int k = 0; k < n; k++)
                        {
                            int k2 = (k + 1) % n;
                            var milieu = (piece[r][k] + piece[r + 1][k2]) * 0.5f;
                            var axeLocal = axe + N * Vector3.Dot(milieu - axe, N);
                            Quadr(m, r == 0 ? 1 : 2, piece[r][k], piece[r][k2], piece[r + 1][k2], piece[r + 1][k], axeLocal - milieu);
                        }
                    Bouchon(m, piece[piece.Count - 1], 2, N, 2);
                }
                Encadrement(m, o, o.chaux ? 3 : 0);
                if (o.chaux) Badigeon(m, o);
            }
            return m.Construire("MA_Pieces");
        }

        static void Quadr(Maillage m, int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 vers, float tuile = 2.6f)
            => m.QuadLibre(s, a, b, c, d, vers, tuile);

        /// <summary>Parois de l'ébrasement entre anneaux successifs (faces tournées vers l'axe de l'ouverture).</summary>
        static void Bande(Maillage m, List<Vector3[]> anneaux, int s, Vector3 basePt, Vector3 N, Ouverture o)
        {
            int n = anneaux[0].Length;
            var axe = basePt + Vector3.up * (o.auSol ? o.hauteur * 0.45f : o.hauteur * 0.5f);
            for (int r = 0; r < anneaux.Count - 1; r++)
                for (int k = 0; k < n; k++)
                {
                    int k2 = (k + 1) % n;
                    var milieu = (anneaux[r][k] + anneaux[r + 1][k2]) * 0.5f;
                    var axeLocal = axe + N * Vector3.Dot(milieu - axe, N);
                    var vers = axeLocal - milieu;
                    if (vers.sqrMagnitude < 1e-6f) vers = -N;
                    Quadr(m, s, anneaux[r][k], anneaux[r][k2], anneaux[r + 1][k2], anneaux[r + 1][k], vers);
                }
        }

        /// <summary>Bouche un anneau (éventail depuis son centre), face vers la cour.</summary>
        static void Bouchon(Maillage m, Vector3[] a, int s, Vector3 N, int _)
        {
            var c = Vector3.zero; foreach (var p in a) c += p; c /= a.Length;
            int ic = m.Sommet(c, new Vector2(0.5f, 0.5f));
            var R = Vector3.Cross(Vector3.up, N);
            var id = new int[a.Length];
            for (int k = 0; k < a.Length; k++) id[k] = m.Sommet(a[k], new Vector2(Vector3.Dot(a[k], R), a[k].y) / 2.6f);
            for (int k = 0; k < a.Length; k++) m.Tri(s, ic, id[k], id[(k + 1) % a.Length], -N);
        }

        /// <summary>Collet de terre épaissi autour de l'ouverture : du bord de l'ébrasement à la paroi (bombé de 5 cm).</summary>
        static void Encadrement(Maillage m, Ouverture o, int s)
        {
            var c0 = Contour(o); var c1 = Contour(o, 0.08f); var c2 = Contour(o, 0.24f);
            int n = c0.Count;
            var a = new int[n]; var b = new int[n]; var d = new int[n];
            Vector3 N = Dir(o.Th);
            for (int k = 0; k < n; k++)
            {
                Vector3 p0 = PointParoi(o, c0[k]), p1 = PointParoi(o, c1[k], 0.05f), p2 = PointParoi(o, c2[k], 0.004f);
                a[k] = m.Sommet(p0, new Vector2(c0[k].x, c0[k].y) / 1.3f);
                b[k] = m.Sommet(p1, new Vector2(c1[k].x, c1[k].y) / 1.3f);
                d[k] = m.Sommet(p2, new Vector2(c2[k].x, c2[k].y) / 1.3f);
            }
            for (int k = 0; k < n; k++)
            {
                int k2 = (k + 1) % n;
                if (o.auSol && (c0[k].y < 0f || c0[k2].y < 0f)) continue;   // pas de collet sur le seuil
                m.Quad(s, a[k], a[k2], b[k2], b[k], -N);
                m.Quad(s, b[k], b[k2], d[k2], d[k], -N);
            }
        }

        /// <summary>Badigeon de chaux usé autour de la porte : plaque qui épouse la paroi, au contour irrégulier.</summary>
        static void Badigeon(Maillage m, Ouverture o)
        {
            var dedans = Contour(o, 0.2f);
            const float pas = 0.035f;
            float w = o.largeur * 0.5f + 0.55f, hMax = o.hauteur + 0.45f;
            int ni = Mathf.CeilToInt(2 * w / pas), nj = Mathf.CeilToInt(hMax / pas);
            var id = new int[ni + 1, nj + 1];
            for (int j = 0; j <= nj; j++) for (int i = 0; i <= ni; i++) id[i, j] = -1;
            float g = o.az * 0.13f;
            bool Garde(float s, float y)
            {
                if (Dans(dedans, new Vector2(s, y))) return false;
                // distance approximative au contour de l'ouverture
                float dx = Mathf.Max(0f, Mathf.Abs(s) - o.largeur * 0.5f), dy = Mathf.Max(0f, y - o.hauteur);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float limite = (0.2f + 0.1f * F(s / 0.55f + g, y / 0.55f + g * 2f, 2) + 0.035f * F(s / 0.12f + g, y / 0.12f, 2)) * Lisse(0.08f, 0.45f, y);
                return dist < limite;
            }
            Vector3 N = Dir(o.Th);
            for (int j = 0; j < nj; j++)
                for (int i = 0; i < ni; i++)
                {
                    float s = -w + (i + 0.5f) * pas, y = (j + 0.5f) * pas;
                    if (!Garde(s, y)) continue;
                    int I(int ii, int jj)
                    {
                        if (id[ii, jj] < 0)
                        {
                            var q = new Vector2(-w + ii * pas, jj * pas);
                            id[ii, jj] = m.Sommet(PointParoi(o, q, 0.012f), q / 1.3f);
                        }
                        return id[ii, jj];
                    }
                    m.Quad(3, I(i, j), I(i + 1, j), I(i + 1, j + 1), I(i, j + 1), -N);
                }
        }

        // ================================================================== l'entrée : tunnel et tranchée à marches
        static float SolTunnel(float s, float sParoi) => -Profondeur + SeuilTunnel * Mathf.Clamp01((s - sParoi) / (DebutTranchee - sParoi));

        /// <summary>Sous-maillages : 0 paroi de terre, 1 marches et sol de terre battue.</summary>
        public static Mesh Entree(Ouverture porte, out Mesh rampe)
        {
            var m = new Maillage(2);
            Vector3 D = Dir(AzEntree * Mathf.Deg2Rad), L = Vector3.Cross(Vector3.up, D);   // L : à droite en descendant vers la cour… (indifférent)
            float s0 = DebutTranchee, s1 = FinTranchee;
            var c = Contour(porte);
            int n = c.Count;
            float sParoi = RayonParoi(porte.Th, porte.YBas + 1f);

            // --- tunnel : de la paroi de la cour (anneau sur la surface) au front de la tranchée
            var anneaux = new List<Vector3[]>();
            int nAnn = 9;
            for (int r = 0; r <= nAnn; r++)
            {
                var a = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    float y = Mathf.Max(c[k].y, 0f);
                    if (r == 0) { a[k] = PointParoi(porte, c[k]); if (c[k].y < 0f) a[k].y = -Profondeur; continue; }
                    float s = Mathf.Lerp(sParoi, s0, r / (float)nAnn);
                    float plancher = SolTunnel(s, sParoi);
                    // le tunnel se resserre un peu et s'abaisse légèrement au milieu (creusé à la main)
                    float pinc = 1f - 0.04f * Mathf.Sin(r / (float)nAnn * Mathf.PI);
                    a[k] = D * s + L * (c[k].x * pinc) + Vector3.up * (plancher + y * pinc);
                    if (c[k].y < 0f) a[k].y = plancher;
                    // l'anneau 0 suit la courbe de la paroi : rattraper la profondeur pour les premiers anneaux
                }
                anneaux.Add(a);
            }
            for (int r = 0; r < anneaux.Count - 1; r++)
                for (int k = 0; k < n; k++)
                {
                    int k2 = (k + 1) % n;
                    bool solK = c[k].y < 0f && c[k2].y < 0f;
                    var milieu = (anneaux[r][k] + anneaux[r + 1][k2]) * 0.5f;
                    float sMil = Vector3.Dot(milieu, D);
                    var axe = D * sMil + Vector3.up * (SolTunnel(sMil, sParoi) + porte.hauteur * 0.45f);
                    Quadr(m, solK ? 1 : 0, anneaux[r][k], anneaux[r][k2], anneaux[r + 1][k2], anneaux[r + 1][k], axe - milieu);
                }

            // --- front de la tranchée (mur plat à s0) percé de l'arc du tunnel
            {
                float yb = SolTunnel(s0, sParoi);
                var arc = new List<Vector2>(); foreach (var p in c) arc.Add(new Vector2(p.x, p.y));
                var arcDil = Contour(porte, 0.1f);
                const float pas = 0.12f;
                int ni = Mathf.CeilToInt(2.9f / pas), nj = Mathf.CeilToInt(-yb / pas);
                var id = new int[ni + 1, nj + 1];
                for (int j = 0; j <= nj; j++)
                    for (int i = 0; i <= ni; i++)
                    {
                        float y = yb + j * (-0.06f - yb) / nj, lat = Mathf.Lerp(-1f, 1f, i / (float)ni) * DemiLargeur(s0, y);
                        float bombe = 0.03f * F(lat / 0.6f + 2f, y / 0.6f + 8f, 2);
                        var p = D * (s0 + bombe) + L * (lat + Decalage(s0)) + Vector3.up * y;
                        id[i, j] = m.Sommet(p, new Vector2(lat, y) / 2.6f);
                    }
                for (int j = 0; j < nj; j++)
                    for (int i = 0; i < ni; i++)
                    {
                        float y = yb + (j + 0.5f) * (-0.06f - yb) / nj, lat = Mathf.Lerp(-1f, 1f, (i + 0.5f) / ni) * DemiLargeur(s0, y);
                        if (Dans(arcDil, new Vector2(lat, y - yb))) continue;
                        m.Quad(0, id[i, j], id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], D);
                    }
                // collet autour de l'arc côté tranchée
                var dernier = anneaux[anneaux.Count - 1];
                var c1 = Contour(porte, 0.08f); var c2 = Contour(porte, 0.24f);
                for (int k = 0; k < n; k++)
                {
                    int k2 = (k + 1) % n;
                    if (c[k].y < 0f || c[k2].y < 0f) continue;
                    Vector3 P1(int kk) => D * (s0 + 0.07f) + L * c1[kk].x + Vector3.up * (yb + c1[kk].y);
                    Vector3 P2(int kk) => D * (s0 + 0.035f) + L * c2[kk].x + Vector3.up * (yb + c2[kk].y);
                    Quadr(m, 0, dernier[k], dernier[k2], P1(k2), P1(k), D);
                    Quadr(m, 0, P1(k), P1(k2), P2(k2), P2(k), D);
                }
            }

            // --- parois latérales de la tranchée
            float Rampe(float s) => -Profondeur + SeuilTunnel + (s - s0) / Giron * Contremarche;
            foreach (float cote in new[] { -1f, 1f })
            {
                const float pasS = 0.2f, pasY = 0.2f;
                int ni = Mathf.CeilToInt((s1 - s0) / pasS) + 2;
                int nj = Mathf.CeilToInt(Profondeur / pasY);
                var id = new int[ni + 1, nj + 1];
                for (int i = 0; i <= ni; i++)
                {
                    float s = s0 - 0.05f + i * pasS;
                    float bas = Mathf.Min(Rampe(s) - 0.3f, 0f);
                    for (int j = 0; j <= nj; j++)
                    {
                        float y = Mathf.Lerp(bas, -0.06f, j / (float)nj);          // le sommet reste sous le collet
                        float lat = cote * DemiLargeur(s, y) + Decalage(s);
                        id[i, j] = m.Sommet(D * s + L * lat + Vector3.up * y, new Vector2(s, y) / 2.6f);
                    }
                }
                for (int i = 0; i < ni; i++)
                    for (int j = 0; j < nj; j++)
                        m.Quad(0, id[i, j], id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], -L * cote);
            }

            // --- marches taillées (girons légèrement inégaux, nez émoussés)
            var rnd = new System.Random(309);
            for (int k = 0; k < Marches; k++)
            {
                float sa = s0 + k * Giron, sb = sa + Giron;
                float haut = -Profondeur + SeuilTunnel + (k + 1) * Contremarche + (k == Marches - 1 ? 0f : (float)(rnd.NextDouble() - 0.5) * 0.03f);
                float bas = Rampe(sa) - 0.35f;
                float yl = Mathf.Min(haut - 0.3f, -0.55f); float lg = Mathf.Max(DemiLargeur(sa, yl), DemiLargeur(sb, yl)) + 0.08f;
                float usure = 0.03f + (float)rnd.NextDouble() * 0.07f;            // nez plus ou moins émoussés
                Vector3 c0 = D * sa + L * Decalage(sa) + Vector3.up * haut, c1 = D * sb + L * Decalage(sa) + Vector3.up * haut;
                Vector3 Lg = L * lg, devant = D * usure, chute = Vector3.down * usure;
                // giron
                m.QuadF(1, c0 + devant - Lg, c0 + devant + Lg, c1 + Lg, c1 - Lg, Vector3.up, UVSol);
                // nez émoussé (chanfrein) puis contremarche, tournés vers la cour
                m.QuadF(1, c0 + chute - Lg, c0 + chute + Lg, c0 + devant + Lg, c0 + devant - Lg, (Vector3.up - D).normalized, UVSol);
                Vector3 r0 = D * sa + L * Decalage(sa) + Vector3.up * (haut - Contremarche - 0.02f);
                m.QuadLibre(1, r0 - Lg, r0 + Lg, c0 + chute + Lg, c0 + chute - Lg, -D, 1.1f, L);
                _ = bas;
            }
            // sol du tunnel prolongé sous la première marche (palier)
            {
                float yb = SolTunnel(s0, sParoi);
                float lg = DemiLargeur(s0, yb) + 0.05f;
                m.QuadLibre(1, D * (s0 - 0.3f) + L * -lg + Vector3.up * yb, D * (s0 - 0.3f) + L * lg + Vector3.up * yb,
                               D * (s0 + 0.02f) + L * lg + Vector3.up * yb, D * (s0 + 0.02f) + L * -lg + Vector3.up * yb, Vector3.up, 1.1f, L);
            }

            // --- rampe de collision (lisse) sous les marches
            var mr = new Maillage(1);
            {
                float lg = 1.0f;
                float y0 = SolTunnel(s0, sParoi);
                int nr = 12; var prev = D * (s0 - 0.4f) + Vector3.up * y0;
                for (int k = 1; k <= nr + 1; k++)
                {
                    float s = k <= nr ? Mathf.Lerp(s0, s1, k / (float)nr) : s1 + 0.8f;
                    var cur = D * s + L * Decalage(Mathf.Min(s, s1)) + Vector3.up * (k <= nr ? Mathf.Lerp(y0, 0.02f, k / (float)nr) : 0.02f);
                    mr.QuadLibre(0, prev - L * lg, prev + L * lg, cur + L * lg, cur - L * lg, Vector3.up);
                    prev = cur;
                }
            }
            rampe = mr.Construire("MA_Entree_Rampe");
            return m.Construire("MA_Entree");
        }

        // ================================================================== abords : collet de terre tassée par-dessus les bords
        /// <summary>
        /// Grille de 0,4 m sur l'emprise : couvre les mailles ouvertes du terrain (bords en escalier), borde la cour
        /// d'un collet arrondi et plonge sous le reg à ≈ 2,5 m du bord. Les sommets intérieurs sont ramenés sur le bord.
        /// </summary>
        public static Mesh Abords(Func<Vector2, float> terrainLocal)
        {
            var m = new Maillage(1);
            const float pas = 0.4f;
            Vector3 D = Dir(AzEntree * Mathf.Deg2Rad);
            var pts = new List<Vector2> { Vector2.zero, new Vector2(D.x, D.z) * (FinTranchee + 1f) };
            float xmin = -RayonMoyen - 5f, xmax = RayonMoyen + 5f, zmin = xmin, zmax = xmax;
            foreach (var p in pts) { xmin = Mathf.Min(xmin, p.x - 5f); xmax = Mathf.Max(xmax, p.x + 5f); zmin = Mathf.Min(zmin, p.y - 5f); zmax = Mathf.Max(zmax, p.y + 5f); }
            int ni = Mathf.CeilToInt((xmax - xmin) / pas), nj = Mathf.CeilToInt((zmax - zmin) / pas);
            var dist = new float[ni + 1, nj + 1];
            for (int j = 0; j <= nj; j++) for (int i = 0; i <= ni; i++) dist[i, j] = DistanceOuverture(new Vector2(xmin + i * pas, zmin + j * pas));
            var id = new int[ni + 1, nj + 1];
            for (int j = 0; j <= nj; j++) for (int i = 0; i <= ni; i++) id[i, j] = -1;
            int Sommet(int i, int j)
            {
                if (id[i, j] >= 0) return id[i, j];
                var q = new Vector2(xmin + i * pas, zmin + j * pas);
                float d = dist[i, j];
                if (d < 0.02f)
                {
                    // ramener le sommet sur le bord (légèrement en retrait pour recouvrir la lèvre de la paroi)
                    var gr = new Vector2(DistanceOuverture(q + new Vector2(0.05f, 0)) - DistanceOuverture(q - new Vector2(0.05f, 0)),
                                         DistanceOuverture(q + new Vector2(0, 0.05f)) - DistanceOuverture(q - new Vector2(0, 0.05f)));
                    if (gr.sqrMagnitude > 1e-8f) q -= gr.normalized * (d + 0.04f);
                    d = -0.04f;
                }
                float y = d < 0 ? -0.03f : Collet(q, d);
                if (d > 0.8f && terrainLocal != null)
                {
                    // au-delà du collet, le maillage se pose sur le terrain puis passe 4 cm dessous : aucune marche visible
                    float t = Lisse(0.8f, 2.4f, d);
                    y = Mathf.Lerp(y, Mathf.Min(y, terrainLocal(q) - 0.03f - 0.15f * Lisse(2.2f, 3.0f, d)), t);
                }
                id[i, j] = m.Sommet(new Vector3(q.x, y, q.y), UVSol(new Vector3(q.x, 0, q.y)));
                return id[i, j];
            }
            for (int j = 0; j < nj; j++)
                for (int i = 0; i < ni; i++)
                {
                    float d00 = dist[i, j], d10 = dist[i + 1, j], d11 = dist[i + 1, j + 1], d01 = dist[i, j + 1];
                    float dmin = Mathf.Min(Mathf.Min(d00, d10), Mathf.Min(d11, d01)), dmax = Mathf.Max(Mathf.Max(d00, d10), Mathf.Max(d11, d01));
                    if (dmax < 0f) continue;               // entièrement dans l'ouverture
                    if (dmin > 3.4f) continue;             // au-delà, le terrain suffit
                    m.Quad(0, Sommet(i, j), Sommet(i + 1, j), Sommet(i + 1, j + 1), Sommet(i, j + 1), Vector3.up);
                }
            return m.Construire("MA_Abords");
        }

        // ================================================================== portes en bois de palmier
        /// <summary>Sous-maillages : 0 bois, 1 terre (tympan au-dessus du linteau), 2 chaux (tympan chaulé).</summary>
        public static Mesh Portes(List<Ouverture> ouvertures)
        {
            var m = new Maillage(3);
            var rnd = new System.Random(1957);
            foreach (var o in ouvertures)
            {
                if (o.fermeture == Fermeture.Ouverte) continue;
                Vector3 N = Dir(o.Th), R = Vector3.Cross(Vector3.up, N), U = Vector3.up;
                var basePt = SurfaceParoi(o.Th, o.YBas);
                float profondeur = 0.55f;
                Vector3 plan = basePt + N * (profondeur + Mathf.Max(0f, Vector3.Dot(SurfaceParoi(o.Th, o.YBas + 1f) - basePt, N)));
                float w = o.largeur * 0.985f, hPorte = o.hauteur - o.fleche - 0.04f;
                // linteau : rondin de palmier noyé dans les jambages
                var lin = plan + U * (hPorte + 0.08f) - N * 0.02f;
                Rondin(m, 0, lin - R * (w * 0.5f + 0.2f), lin + R * (w * 0.5f + 0.2f), 0.085f, 10);
                // tympan (sous l'arc, au-dessus du linteau)
                {
                    var c = Contour(o);
                    var ptsArc = new List<Vector3>();
                    foreach (var q in c) if (q.y >= hPorte + 0.06f) ptsArc.Add(plan + R * q.x + U * q.y + N * 0.04f);
                    var g = plan + R * (-w * 0.5f) + U * (hPorte + 0.17f) + N * 0.04f;
                    var d = plan + R * (w * 0.5f) + U * (hPorte + 0.17f) + N * 0.04f;
                    var contour = new List<Vector3> { d }; contour.AddRange(ptsArc); contour.Add(g);
                    var centre = (g + d) * 0.5f;
                    int ic = m.Sommet(centre, Vector2.zero);
                    var ids = new List<int>(); foreach (var p in contour) ids.Add(m.Sommet(p, new Vector2(Vector3.Dot(p, R), p.y) / 1.3f));
                    for (int k = 0; k < ids.Count - 1; k++) m.Tri(o.chaux ? 2 : 1, ic, ids[k], ids[k + 1], -N);
                }
                // vantail : planches verticales de stipe de palmier, deux traverses
                float angle = o.fermeture == Fermeture.PorteEntrouverte ? 38f : 0f;
                var charniere = plan - R * (w * 0.5f);
                var rot = Quaternion.AngleAxis(-angle, U);
                Vector3 Rv = rot * R, Nv = rot * N;
                int nPl = o.largeur > 1.6f ? 6 : 5;
                float lp = w / nPl;
                for (int k = 0; k < nPl; k++)
                {
                    float h = hPorte - 0.02f - (float)rnd.NextDouble() * 0.05f;
                    var c = charniere + Rv * (lp * (k + 0.5f)) + U * (h * 0.5f + 0.01f) + Nv * (0.025f + (float)rnd.NextDouble() * 0.008f);
                    m.Pave(0, c, Rv, U, Nv, new Vector3(lp * 0.5f - 0.006f, h * 0.5f, 0.024f), 1.4f);
                }
                foreach (float hy in new[] { 0.32f, hPorte - 0.38f })
                    m.Pave(0, charniere + Rv * (w * 0.5f) + U * hy - Nv * 0.012f, Rv, U, Nv, new Vector3(w * 0.5f - 0.04f, 0.055f, 0.022f), 1.4f);
            }
            return m.Construire("MA_Portes");
        }

        /// <summary>Cylindre couché entre deux points (rondin), UV le long du tronc.</summary>
        public static void Rondin(Maillage m, int s, Vector3 a, Vector3 b, float r, int seg)
        {
            var axe = (b - a); float L = axe.magnitude; axe /= L;
            var p1 = Vector3.Cross(axe, Mathf.Abs(axe.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var p2 = Vector3.Cross(axe, p1);
            var ia = new int[seg + 1]; var ib = new int[seg + 1];
            for (int k = 0; k <= seg; k++)
            {
                float t = k / (float)seg * Mathf.PI * 2f;
                var off = (p1 * Mathf.Cos(t) + p2 * Mathf.Sin(t)) * r * (1f + 0.06f * Mathf.Sin(t * 3f + L));
                ia[k] = m.Sommet(a + off, new Vector2(k / (float)seg, 0));
                ib[k] = m.Sommet(b + off, new Vector2(k / (float)seg, L / 1.2f));
            }
            for (int k = 0; k < seg; k++)
            {
                float t = (k + 0.5f) / seg * Mathf.PI * 2f;
                m.Quad(s, ia[k], ia[k + 1], ib[k + 1], ib[k], p1 * Mathf.Cos(t) + p2 * Mathf.Sin(t));
            }
        }

        // ================================================================== objets de la vie quotidienne
        /// <summary>Sous-maillages : 0 terre cuite, 1 alfa, 2 margoum, 3 bois, 4 pierre, 5 chaux (margelle de la citerne), 6 fond sombre.</summary>
        public static Mesh Objets(List<Ouverture> ouvertures, out List<(Vector3 centre, Vector3 taille)> obstacles)
        {
            var m = new Maillage(7);
            obstacles = new List<(Vector3, Vector3)>();
            float F0 = -Profondeur;
            Vector3 AuSol(float az, float r) { var p = Dir(az * Mathf.Deg2Rad) * r; p.y = F0 - 0.02f; return p; }

            // jarres de réserve (huile, grain) près de la grande pièce, une cruche à eau (gargoulette) à l'ombre
            Jarre(m, AuSol(93f, 4.45f), 0.92f, 0.36f, 1.3f);
            Jarre(m, AuSol(101f, 4.2f), 0.74f, 0.30f, 4.1f);
            obstacles.Add((AuSol(93f, 4.45f) + Vector3.up * 0.45f, new Vector3(0.7f, 0.9f, 0.7f)));
            obstacles.Add((AuSol(101f, 4.2f) + Vector3.up * 0.37f, new Vector3(0.6f, 0.75f, 0.6f)));
            Cruche(m, AuSol(205f, 4.55f), 0.42f, 2.2f);
            // cruche dans la niche n° 1
            var niche = ouvertures.Find(o => o.nom == "Niche_1");
            var pn = SurfaceParoi(niche.Th, niche.YBas) + Dir(niche.Th) * 0.16f; pn.y = niche.YBas + 0.005f;
            Cruche(m, pn, 0.30f, 0.7f);

            // margoum étendu devant la grande pièce, un autre roulé contre la paroi
            Tapis(m, AuSol(80f, 3.55f), 80f * Mathf.Deg2Rad, 1.45f, 0.95f);
            {
                var c = AuSol(178f, 4.55f); var t = Dir(178f * Mathf.Deg2Rad); var tan = Vector3.Cross(Vector3.up, t);
                Rondin(m, 2, c + Vector3.up * 0.13f - tan * 0.6f, c + Vector3.up * 0.13f + tan * 0.6f, 0.12f, 12);
            }

            // vannerie d'alfa (couffin) et moulin à bras en pierre (rha) près de la pièce sud, mortier en bois
            Couffin(m, AuSol(188f, 4.0f), 0.30f, 0.34f);
            {
                var c = AuSol(212f, 3.85f);
                m.Tour(4, c, new[] { new Vector2(0.001f, 0f), new Vector2(0.32f, 0f), new Vector2(0.33f, 0.07f), new Vector2(0.31f, 0.09f), new Vector2(0.001f, 0.09f) }, 18, 2f, 1f);
                m.Tour(4, c + Vector3.up * 0.095f, new[] { new Vector2(0.001f, 0f), new Vector2(0.30f, 0f), new Vector2(0.30f, 0.075f), new Vector2(0.06f, 0.085f), new Vector2(0.001f, 0.085f) }, 18, 2f, 1f);
                Rondin(m, 3, c + Vector3.up * 0.17f + Dir(1.2f) * 0.22f, c + Vector3.up * 0.33f + Dir(1.2f) * 0.22f, 0.022f, 8);
                obstacles.Add((c + Vector3.up * 0.1f, new Vector3(0.66f, 0.2f, 0.66f)));
                var mo = AuSol(222f, 4.25f);
                m.Tour(3, mo, new[] { new Vector2(0.001f, 0), new Vector2(0.11f, 0), new Vector2(0.09f, 0.06f), new Vector2(0.10f, 0.18f), new Vector2(0.13f, 0.30f), new Vector2(0.10f, 0.30f), new Vector2(0.07f, 0.12f), new Vector2(0.001f, 0.12f) }, 14, 1f, 0.6f);
                Rondin(m, 3, mo + new Vector3(0.02f, 0.10f, 0.0f), mo + new Vector3(0.10f, 0.52f, 0.05f), 0.025f, 8);
            }

            // citerne (majen) : margelle chaulée, bouche sombre, pierre plate qui la couvre à moitié
            {
                var c = new Vector3(0.95f, F0 - 0.05f, -1.15f);
                m.Tour(5, c, new[] { new Vector2(0.30f, -0.02f), new Vector2(0.40f, 0.0f), new Vector2(0.41f, 0.14f), new Vector2(0.37f, 0.21f), new Vector2(0.29f, 0.22f), new Vector2(0.26f, 0.14f), new Vector2(0.25f, -0.4f) }, 22, 2f, 1f);
                m.Tour(6, c + Vector3.down * 0.4f, new[] { new Vector2(0.001f, 0f), new Vector2(0.27f, 0f) }, 22, 1f, 1f);
                var dalle = c + new Vector3(0.12f, 0.245f, 0.05f);
                m.Pave(5, dalle, Quaternion.Euler(0, 23, 0) * Vector3.right, Vector3.up, Quaternion.Euler(0, 23, 0) * Vector3.forward, new Vector3(0.36f, 0.035f, 0.25f), 1f);
                obstacles.Add((c + Vector3.up * 0.15f, new Vector3(0.9f, 0.32f, 0.9f)));
            }
            return m.Construire("MA_Objets");
        }

        static float Bosse(float ang, float y, float g) => 1f + 0.018f * Mathf.Sin(ang * 3f + g) + 0.012f * Mathf.Sin(y * 9f + g * 2f);

        /// <summary>Grande jarre de réserve : panse ovoïde, col court, ouverture sombre.</summary>
        internal static void Jarre(Maillage m, Vector3 o, float h, float panse, float g)
        {
            var prof = new List<Vector2>
            {
                new(0.001f, 0f), new(panse * 0.42f, 0f), new(panse * 0.72f, h * 0.12f), new(panse * 0.95f, h * 0.34f), new(panse, h * 0.5f),
                new(panse * 0.88f, h * 0.7f), new(panse * 0.55f, h * 0.86f), new(panse * 0.36f, h * 0.92f), new(panse * 0.40f, h * 0.97f),
                new(panse * 0.42f, h), new(panse * 0.33f, h * 0.995f), new(panse * 0.30f, h * 0.9f),
            };
            m.Tour(0, o, prof, 22, 2f, 1.2f, g, (a, y) => Bosse(a, y, g));
            m.Tour(6, o + Vector3.up * h * 0.9f, new[] { new Vector2(0.001f, 0f), new Vector2(panse * 0.31f, 0f) }, 22, 1f, 1f, g);
        }

        /// <summary>Cruche à eau (gargoulette) : panse ronde, col étroit, anse.</summary>
        internal static void Cruche(Maillage m, Vector3 o, float h, float g)
        {
            var prof = new List<Vector2>
            {
                new(0.001f, 0f), new(h * 0.18f, 0f), new(h * 0.30f, h * 0.18f), new(h * 0.33f, h * 0.38f), new(h * 0.26f, h * 0.62f),
                new(h * 0.10f, h * 0.78f), new(h * 0.09f, h * 0.92f), new(h * 0.12f, h), new(h * 0.08f, h * 0.99f), new(h * 0.07f, h * 0.9f),
            };
            m.Tour(0, o, prof, 18, 2f, 1f, g, (a, y) => Bosse(a, y, g));
            var a0 = o + new Vector3(h * 0.08f, h * 0.86f, 0); var a1 = o + new Vector3(h * 0.30f, h * 0.70f, 0); var a2 = o + new Vector3(h * 0.27f, h * 0.48f, 0);
            Rondin(m, 0, a0, a1, h * 0.025f, 6); Rondin(m, 0, a1, a2, h * 0.025f, 6);
        }

        /// <summary>Couffin d'alfa cousu en spirale, ouvert.</summary>
        internal static void Couffin(Maillage m, Vector3 o, float r, float h)
        {
            var prof = new List<Vector2> { new(0.001f, 0f), new(r * 0.8f, 0f), new(r, h * 0.25f), new(r * 1.05f, h), new(r * 1.0f, h * 1.02f), new(r * 0.95f, h * 0.98f), new(r * 0.9f, h * 0.3f), new(r * 0.72f, h * 0.06f), new(0.001f, h * 0.06f) };
            m.Tour(1, o, prof, 20, 3f, 0.25f, 0.4f, (a, y) => 1f + 0.03f * Mathf.Sin(a * 2f + 1f));
            // deux anses tressées
            var t = Vector3.Cross(Vector3.up, (o - new Vector3(0, o.y, 0)).normalized);
            foreach (float sgn in new[] { -1f, 1f })
            {
                var b = o + Vector3.up * h + t * r * 0.98f * sgn;
                Rondin(m, 1, b + (o - b).normalized * 0f, b + Vector3.up * 0.10f + t * -0.05f * sgn, 0.018f, 6);
            }
        }

        /// <summary>Margoum posé au sol : légèrement gondolé, bord frangé.</summary>
        internal static void Tapis(Maillage m, Vector3 c, float th, float lg, float la)
        {
            Vector3 N = Dir(th), R = Vector3.Cross(Vector3.up, N);
            int ni = 16, nj = 10; var id = new int[ni + 1, nj + 1];
            for (int j = 0; j <= nj; j++)
                for (int i = 0; i <= ni; i++)
                {
                    float u = i / (float)ni, w = j / (float)nj;
                    var p = c + R * ((u - 0.5f) * lg) + N * ((w - 0.5f) * la);
                    p.y += 0.012f + 0.012f * Mathf.Sin(u * 9f + w * 3f) * Mathf.Sin(w * 6f) + (i == 0 || i == ni ? -0.008f : 0f);
                    id[i, j] = m.Sommet(p, new Vector2(u * 1.5f, w));
                }
            for (int j = 0; j < nj; j++) for (int i = 0; i < ni; i++) m.Quad(2, id[i, j], id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], Vector3.up);
        }
    }
}

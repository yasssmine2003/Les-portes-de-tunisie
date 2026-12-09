using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Plantes et pierres de l'erg, construites par le code (maillages enregistrés en assets, matériaux URP instanciés) :
    ///  - drinn (Stipagrostis pungens) : touffes raides gris-vert aux pointes paille, la graminée des dunes vives ;
    ///  - rtem (Retama raetam) : buisson en balai de tiges vert-gris, dans les couloirs abrités ;
    ///  - arta (Calligonum) : arbuste aux rameaux rougeâtres enchevêtrés, sans feuilles ;
    ///  - buisson mort, gris ; cailloux du reg (patine du désert) ; dalles de croûte gypseuse.
    /// </summary>
    public static class VegetationSA
    {
        public const string Dossier = "Assets/Sahara/Art/Vegetation";
        const string DossierPrefabs = "Assets/Sahara/Prefabs/Vegetation";

        // ---------------------------------------------------------------- matériaux
        static Texture2D Degrade(string nom, Color bas, Color milieu, Color haut, Color sombre, float partSombre, int seed)
        {
            const int W = 64, H = 128;
            var px = new Color[W * H];
            var r = new System.Random(seed);
            // chaque colonne = une « fibre » : légère variation de teinte et quelques brins secs plus sombres
            var col = new float[W]; var sec = new bool[W];
            for (int x = 0; x < W; x++) { col[x] = (float)r.NextDouble() * 2f - 1f; sec[x] = r.NextDouble() < partSombre; }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (H - 1f);
                    Color c = v < 0.5f ? Color.Lerp(bas, milieu, v / 0.5f) : Color.Lerp(milieu, haut, (v - 0.5f) / 0.5f);
                    if (sec[x]) c = Color.Lerp(c, sombre, 0.75f);
                    c *= 1f + 0.08f * col[x];
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            var dossierTex = Dossier + "/Textures"; MedinaAssetUtil.EnsureFolder(dossierTex);
            return MedinaAssetUtil.SaveTexture(dossierTex, nom, W, H, px, MedinaAssetUtil.TexKind.Albedo, clamp: true);
        }

        static Material Materiau(string nom, Texture2D tex, Color couleur, float lisse, bool deuxFaces)
        {
            MedinaAssetUtil.EnsureFolder(Dossier);
            string chemin = $"{Dossier}/{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", couleur);
            m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            if (deuxFaces) { m.SetFloat("_Cull", (float)CullMode.Off); m.doubleSidedGI = true; }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- maillages
        class Constructeur
        {
            public readonly List<Vector3> v = new(); public readonly List<Vector3> n = new(); public readonly List<Vector2> uv = new();
            public readonly List<int> t = new();

            /// <summary>Lame effilée à deux segments, normales tirées vers le haut (une touffe éclairée comme un volume).</summary>
            public void Lame(Vector3 pied, Vector3 dir, Vector3 courbe, float longueur, float largeur, Vector3 cote)
            {
                int i0 = v.Count;
                Vector3 m = pied + dir * (longueur * 0.55f) + courbe * 0.25f;
                Vector3 p = pied + dir * longueur + courbe;
                cote = cote.normalized;
                Vector3 nn = Vector3.Cross(cote, dir).normalized; nn = (nn + Vector3.up * 1.6f).normalized;
                v.Add(pied - cote * largeur); v.Add(pied + cote * largeur);
                v.Add(m - cote * largeur * 0.6f); v.Add(m + cote * largeur * 0.6f);
                v.Add(p);
                for (int k = 0; k < 5; k++) n.Add(nn);
                uv.Add(new Vector2(0.2f, 0f)); uv.Add(new Vector2(0.8f, 0f)); uv.Add(new Vector2(0.25f, 0.55f)); uv.Add(new Vector2(0.75f, 0.55f)); uv.Add(new Vector2(0.5f, 1f));
                t.AddRange(new[] { i0, i0 + 2, i0 + 1, i0 + 1, i0 + 2, i0 + 3, i0 + 2, i0 + 4, i0 + 3 });
            }

            /// <summary>Tige en deux rubans croisés, de la base vers la pointe, en plusieurs segments (courbe).</summary>
            public void Tige(IList<Vector3> points, float largeurBase, float u)
            {
                for (int croix = 0; croix < 2; croix++)
                {
                    int i0 = v.Count;
                    for (int s = 0; s < points.Count; s++)
                    {
                        Vector3 dir = (s < points.Count - 1 ? points[s + 1] - points[s] : points[s] - points[s - 1]).normalized;
                        Vector3 cote = Vector3.Cross(dir, croix == 0 ? Vector3.right : Vector3.forward);
                        if (cote.sqrMagnitude < 1e-4f) cote = Vector3.Cross(dir, Vector3.up);
                        cote.Normalize();
                        float f = s / (points.Count - 1f);
                        float l = largeurBase * Mathf.Lerp(1f, 0.25f, f);
                        Vector3 nn = (Vector3.Cross(cote, dir).normalized + Vector3.up * 0.8f + (points[s] - points[0]).normalized * 0.6f).normalized;
                        v.Add(points[s] - cote * l); v.Add(points[s] + cote * l);
                        n.Add(nn); n.Add(nn);
                        uv.Add(new Vector2(u, f)); uv.Add(new Vector2(u + 0.02f, f));
                        if (s > 0) { int a = i0 + (s - 1) * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
                    }
                }
            }

            /// <summary>Caillou : icosaèdre subdivisé, déformé (aplati, bosselé).</summary>
            public void Caillou(Vector3 centre, Vector3 taille, System.Random r, int subdiv = 1)
            {
                var (sv, st) = Icosphere(subdiv);
                int i0 = v.Count;
                float a = (float)r.NextDouble() * 10f, b = (float)r.NextDouble() * 10f;
                var rot = Quaternion.Euler((float)r.NextDouble() * 20f - 10f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 20f - 10f);
                var pts = new Vector3[sv.Count];
                for (int k = 0; k < sv.Count; k++)
                {
                    Vector3 p = sv[k];
                    float bosse = 1f + 0.22f * (Mathf.PerlinNoise(p.x * 1.7f + a + 1024f, p.z * 1.7f + b + 1024f) - 0.5f) + 0.12f * (Mathf.PerlinNoise(p.y * 3.1f + b + 1024f, p.x * 3.1f + a + 1024f) - 0.5f);
                    p *= bosse; if (p.y < -0.2f) p.y = -0.2f - (p.y + 0.2f) * 0.3f; // base aplatie
                    pts[k] = centre + rot * Vector3.Scale(p, taille);
                }
                // normales à facettes douces : on recalcule à la fin avec RecalculateNormals sur ce sous-ensemble
                foreach (var p in pts) { v.Add(p); n.Add(Vector3.up); uv.Add(new Vector2(p.x, p.z)); }
                foreach (var idx in st) t.Add(i0 + idx);
                // normales locales
                var acc = new Vector3[pts.Length];
                for (int k = 0; k < st.Count; k += 3)
                {
                    Vector3 nn = Vector3.Cross(pts[st[k + 1]] - pts[st[k]], pts[st[k + 2]] - pts[st[k]]);
                    acc[st[k]] += nn; acc[st[k + 1]] += nn; acc[st[k + 2]] += nn;
                }
                for (int k = 0; k < pts.Length; k++) n[i0 + k] = acc[k].normalized;
            }

            public Mesh Mesh(string nom)
            {
                var m = new Mesh { name = nom, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateBounds(); m.RecalculateTangents();
                return m;
            }
        }

        static (List<Vector3>, List<int>) Icosphere(int subdiv)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3> { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var t = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int s = 0; s < subdiv; s++)
            {
                var cache = new Dictionary<long, int>(); var nt = new List<int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (cache.TryGetValue(key, out int r)) return r;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized); cache[key] = v.Count - 1; return v.Count - 1;
                }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                t = nt;
            }
            return (v, t);
        }

        static Mesh Sauver(Mesh m)
        {
            var dossier = Dossier + "/Maillages"; MedinaAssetUtil.EnsureFolder(dossier);
            string chemin = $"{dossier}/{m.name}.asset";
            AssetDatabase.DeleteAsset(chemin); AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        static GameObject Prefab(string nom, Mesh mesh, Material mat)
        {
            MedinaAssetUtil.EnsureFolder(DossierPrefabs);
            var go = new GameObject(nom);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
            var p = PrefabUtility.SaveAsPrefabAsset(go, $"{DossierPrefabs}/{nom}.prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        // ---------------------------------------------------------------- espèces
        static Mesh Drinn(string nom, int seed, int lames, float hMin, float hMax, float rayon)
        {
            var r = new System.Random(seed); var c = new Constructeur();
            for (int i = 0; i < lames; i++)
            {
                float ang = (float)r.NextDouble() * Mathf.PI * 2f, rr = Mathf.Sqrt((float)r.NextDouble()) * rayon;
                var pied = new Vector3(Mathf.Cos(ang) * rr, -0.04f, Mathf.Sin(ang) * rr);
                // brins raides : l'inclinaison croît vers le bord de la touffe
                float incl = Mathf.Lerp(6f, 38f, rr / rayon + (float)r.NextDouble() * 0.25f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(ang) * Mathf.Sin(incl), Mathf.Cos(incl), Mathf.Sin(ang) * Mathf.Sin(incl)).normalized;
                float L = Mathf.Lerp(hMin, hMax, Mathf.Pow((float)r.NextDouble(), 0.7f)) * (1f - 0.35f * rr / rayon);
                var courbe = new Vector3(Mathf.Cos(ang), -0.6f, Mathf.Sin(ang)) * (L * 0.08f * (float)r.NextDouble());
                var cote = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang));
                c.Lame(pied, dir, courbe, L, 0.006f + 0.004f * (float)r.NextDouble(), cote);
            }
            return Sauver(c.Mesh(nom));
        }

        static Mesh Buisson(string nom, int seed, int tiges, float hauteur, float evasement, float tortueux, int segments)
        {
            var r = new System.Random(seed); var c = new Constructeur();
            for (int i = 0; i < tiges; i++)
            {
                float ang = (float)r.NextDouble() * Mathf.PI * 2f;
                float pied = (float)r.NextDouble() * 0.12f;
                float incl = Mathf.Lerp(5f, evasement, Mathf.Pow((float)r.NextDouble(), 0.8f)) * Mathf.Deg2Rad;
                float L = hauteur * Mathf.Lerp(0.55f, 1.05f, (float)r.NextDouble());
                var pts = new List<Vector3>();
                Vector3 p = new Vector3(Mathf.Cos(ang) * pied, -0.05f, Mathf.Sin(ang) * pied);
                Vector3 d = new Vector3(Mathf.Cos(ang) * Mathf.Sin(incl), Mathf.Cos(incl), Mathf.Sin(ang) * Mathf.Sin(incl));
                for (int s = 0; s <= segments; s++)
                {
                    pts.Add(p);
                    // les tiges s'écartent et retombent un peu vers la pointe ; « tortueux » les fait zigzaguer
                    d += new Vector3(Mathf.Cos(ang), -0.25f, Mathf.Sin(ang)) * (0.12f / segments)
                       + new Vector3((float)r.NextDouble() - 0.5f, ((float)r.NextDouble() - 0.5f) * 0.4f, (float)r.NextDouble() - 0.5f) * tortueux;
                    d.Normalize();
                    p += d * (L / segments);
                }
                c.Tige(pts, 0.012f + 0.01f * (float)r.NextDouble(), (float)r.NextDouble() * 0.96f);
            }
            return Sauver(c.Mesh(nom));
        }

        static Mesh Cailloux(string nom, int seed, int nombre, float tMin, float tMax, float rayon)
        {
            var r = new System.Random(seed); var c = new Constructeur();
            for (int i = 0; i < nombre; i++)
            {
                float ang = (float)r.NextDouble() * Mathf.PI * 2f, rr = (float)r.NextDouble() * rayon;
                float s = Mathf.Lerp(tMin, tMax, Mathf.Pow((float)r.NextDouble(), 2f));
                c.Caillou(new Vector3(Mathf.Cos(ang) * rr, -s * 0.25f, Mathf.Sin(ang) * rr), new Vector3(s, s * Mathf.Lerp(0.45f, 0.8f, (float)r.NextDouble()), s * Mathf.Lerp(0.7f, 1.1f, (float)r.NextDouble())), r, 0);
            }
            return Sauver(c.Mesh(nom));
        }

        public static Mesh Dalle(string nom, int seed, Vector3 taille)
        {
            var r = new System.Random(seed); var c = new Constructeur();
            c.Caillou(Vector3.zero, taille, r, 3);
            var m = c.Mesh(nom);
            // UV en projection de boîte (la croûte est texturée sans couture visible sur ses faces principales)
            var vs = m.vertices; var ns = m.normals; var uv = new Vector2[vs.Length];
            for (int i = 0; i < vs.Length; i++)
            {
                var a = new Vector3(Mathf.Abs(ns[i].x), Mathf.Abs(ns[i].y), Mathf.Abs(ns[i].z));
                uv[i] = a.y >= a.x && a.y >= a.z ? new Vector2(vs[i].x, vs[i].z) : a.x >= a.z ? new Vector2(vs[i].z, vs[i].y) : new Vector2(vs[i].x, vs[i].y);
                uv[i] *= 0.35f;
            }
            m.uv = uv; m.RecalculateTangents();
            return Sauver(m);
        }

        public class Kit
        {
            public GameObject[] drinn, cailloux, buissons;
            public Material croute;
        }

        public static Kit Construire()
        {
            var kit = new Kit();
            // couleurs relevées sur photos de drinn, rtem et arta du Nefzaoua (valeurs d'albédo, sRGB)
            var texDrinn = Degrade("T_SA_Drinn", new Color(0.36f, 0.31f, 0.24f), new Color(0.56f, 0.57f, 0.45f), new Color(0.80f, 0.73f, 0.56f), new Color(0.47f, 0.40f, 0.31f), 0.3f, 11);
            var texDrinnSec = Degrade("T_SA_DrinnSec", new Color(0.38f, 0.32f, 0.25f), new Color(0.66f, 0.60f, 0.46f), new Color(0.84f, 0.77f, 0.62f), new Color(0.50f, 0.43f, 0.33f), 0.5f, 12);
            var texRetam = Degrade("T_SA_Retam", new Color(0.33f, 0.28f, 0.22f), new Color(0.44f, 0.50f, 0.38f), new Color(0.55f, 0.60f, 0.46f), new Color(0.40f, 0.38f, 0.30f), 0.2f, 13);
            var texArta = Degrade("T_SA_Arta", new Color(0.36f, 0.24f, 0.18f), new Color(0.50f, 0.33f, 0.25f), new Color(0.52f, 0.55f, 0.38f), new Color(0.42f, 0.30f, 0.24f), 0.25f, 14);
            var texMort = Degrade("T_SA_BuissonMort", new Color(0.40f, 0.35f, 0.30f), new Color(0.58f, 0.53f, 0.47f), new Color(0.66f, 0.62f, 0.56f), new Color(0.35f, 0.31f, 0.27f), 0.3f, 15);
            var texPierre = Degrade("T_SA_Pierre", new Color(0.30f, 0.20f, 0.14f), new Color(0.38f, 0.26f, 0.18f), new Color(0.45f, 0.33f, 0.24f), new Color(0.24f, 0.17f, 0.13f), 0.3f, 16);

            var mDrinn = Materiau("M_SA_Drinn", texDrinn, Color.white, 0.12f, true);
            var mDrinnSec = Materiau("M_SA_DrinnSec", texDrinnSec, Color.white, 0.12f, true);
            var mRetam = Materiau("M_SA_Retam", texRetam, Color.white, 0.1f, true);
            var mArta = Materiau("M_SA_Arta", texArta, Color.white, 0.1f, true);
            var mMort = Materiau("M_SA_BuissonMort", texMort, Color.white, 0.08f, true);
            var mPierre = Materiau("M_SA_Cailloux", texPierre, Color.white, 0.32f, false);

            kit.drinn = new[]
            {
                Prefab("P_SA_Drinn_A", Drinn("SA_Drinn_A", 21, 60, 0.35f, 0.85f, 0.22f), mDrinn),
                Prefab("P_SA_Drinn_B", Drinn("SA_Drinn_B", 22, 40, 0.25f, 0.6f, 0.16f), mDrinnSec),
                Prefab("P_SA_Drinn_C", Drinn("SA_Drinn_C", 23, 80, 0.4f, 1.0f, 0.32f), mDrinn),
            };
            kit.cailloux = new[]
            {
                Prefab("P_SA_Cailloux_A", Cailloux("SA_Cailloux_A", 31, 7, 0.025f, 0.09f, 0.35f), mPierre),
                Prefab("P_SA_Cailloux_B", Cailloux("SA_Cailloux_B", 32, 4, 0.05f, 0.16f, 0.3f), mPierre),
            };
            kit.buissons = new[]
            {
                Prefab("P_SA_Retam_A", Buisson("SA_Retam_A", 41, 110, 1.7f, 38f, 0.05f, 4), mRetam),
                Prefab("P_SA_Retam_B", Buisson("SA_Retam_B", 42, 80, 1.2f, 44f, 0.06f, 4), mRetam),
                Prefab("P_SA_Arta_A", Buisson("SA_Arta_A", 43, 70, 1.3f, 50f, 0.35f, 6), mArta),
                Prefab("P_SA_Arta_B", Buisson("SA_Arta_B", 44, 50, 0.9f, 55f, 0.4f, 6), mArta),
                Prefab("P_SA_BuissonMort", Buisson("SA_BuissonMort", 45, 35, 0.7f, 60f, 0.45f, 5), mMort),
            };

            // croûte gypseuse : la photo de reg, éclaircie et grisée
            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>(TerrainSA.Dossier + "/T_SA_RegTasse_Albedo.png");
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(TerrainSA.Dossier + "/T_SA_RegTasse_Normal.png");
            var mc = Materiau("M_SA_CrouteGypseuse", alb, new Color(1.45f, 1.38f, 1.3f), 0.12f, false);
            mc.SetTexture("_BumpMap", nor); mc.SetFloat("_BumpScale", 1.4f); mc.EnableKeyword("_NORMALMAP");
            kit.croute = mc;
            return kit;
        }
    }
}

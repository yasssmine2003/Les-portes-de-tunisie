using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>Préfabs de Sidi Bou Saïd (Assets/SidiBou/Prefabs/Rue), construits une fois par génération.</summary>
    public static class PrefabSB
    {
        public const string Dossier = "Assets/SidiBou/Prefabs/Rue";
        static readonly Dictionary<string, GameObject> Cache = new();
        public static void ViderCache() => Cache.Clear();

        public static GameObject Get(string nom, Func<GameObject> construire)
        {
            if (Cache.TryGetValue(nom, out var p) && p != null) return p;
            MedinaAssetUtil.EnsureFolder(Dossier);
            var go = construire(); go.name = nom;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Dossier}/{nom}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return Cache[nom] = prefab;
        }

        /// <summary>Préfab existant du projet (Médina, Zitouna), chargé en lecture seule : il n'est jamais reconstruit ni réenregistré.</summary>
        public static GameObject Projet(string cheminRelatif)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{cheminRelatif}.prefab");
            if (p == null) Debug.LogWarning($"[SidiBou] Préfab introuvable : {cheminRelatif}");
            return p;
        }

        public static GameObject Poser(GameObject prefab, Transform parent, Vector3 pos, Vector3? euler = null, float echelle = 1f, string nom = null)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = Vector3.one * echelle;
            if (nom != null) go.name = nom;
            return go;
        }
    }

    /// <summary>
    /// Objets de la rue : cages d'oiseaux de Sidi Bou Saïd (base de bois peint, barreaux et dôme de fil, fleuron),
    /// objets en bois d'olivier, enseignes peintes sur potence de fer forgé, banquette chaulée.
    /// </summary>
    public static class ObjetsSB
    {
        // ================================================================== cages
        public enum FormeCage { Coupole, Bulbe, Minaret }

        /// <summary>
        /// Cage d'oiseau de Sidi Bou Saïd. Pivot = dessous de la base (posée) ; l'anneau de suspension est au sommet.
        /// Fil blanc ou bleu, base et cerclages en bois peint blanc, fleuron tourné.
        /// </summary>
        public static GameObject Cage(FormeCage forme, float rayon, float hCorps, bool filBleu, int graine)
        {
            string nom = $"P_SB_Cage_{forme}_{(int)(rayon * 100)}_{(int)(hCorps * 100)}_{(filBleu ? "Bleu" : "Blanc")}";
            return PrefabSB.Get(nom, () =>
            {
                var root = new GameObject();
                var g = new GeoSB(3); // 0 bois blanc, 1 fil, 2 bois d'olivier (perchoir, fond)
                float r = rayon, fil = 0.0032f;
                // socle mouluré et pieds tournés
                g.Tour(0, new[] { new Vector2(r + 0.02f, 0.02f), new Vector2(r + 0.025f, 0.035f), new Vector2(r + 0.012f, 0.05f), new Vector2(r + 0.005f, 0.055f) }, Matrix4x4.identity, 32, true, true);
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + Mathf.PI / 4; g.Sphere(0, new Vector3(Mathf.Cos(a) * r * 0.8f, 0.012f, Mathf.Sin(a) * r * 0.8f), new Vector3(0.016f, 0.012f, 0.016f), 6); }
                g.Tour(2, new[] { new Vector2(r, 0.055f), new Vector2(0, 0.056f) }, Matrix4x4.identity, 32, false, false);
                // barreaux verticaux
                int n = Mathf.Max(16, Mathf.RoundToInt(2 * Mathf.PI * r / 0.028f));
                float y0 = 0.055f, y1 = y0 + hCorps;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    g.Barre(1, d * r + Vector3.up * y0, d * r + Vector3.up * y1, fil, 4);
                }
                // cerclages de bois (bas, milieu) et anneau de fil
                g.Tore(0, r + 0.004f, 0.009f, Matrix4x4.TRS(new Vector3(0, y0 + 0.03f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 40, 6);
                g.Tore(0, r + 0.004f, 0.008f, Matrix4x4.TRS(new Vector3(0, y1, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 40, 6);
                g.Tore(1, r + 0.002f, 0.003f, Matrix4x4.TRS(new Vector3(0, y0 + hCorps * 0.55f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 40, 4);
                // dôme : méridiens de fil
                float hd = forme switch { FormeCage.Bulbe => r * 1.45f, FormeCage.Minaret => r * 1.1f, _ => r * 0.95f };
                Vector2 Profil(float t) // t de 0 (base du dôme) à 1 (sommet) -> (rayon, hauteur)
                {
                    switch (forme)
                    {
                        case FormeCage.Bulbe:
                        {
                            float rr = r * (1f + 0.22f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.6f))) * Mathf.Pow(1 - t, 0.8f);
                            return new Vector2(Mathf.Max(0.004f, rr), hd * t);
                        }
                        case FormeCage.Minaret:
                            return new Vector2(Mathf.Max(0.004f, r * Mathf.Cos(t * Mathf.PI / 2) * (1f - 0.15f * t)), hd * Mathf.Sin(t * Mathf.PI / 2));
                        default:
                            return new Vector2(Mathf.Max(0.004f, r * Mathf.Cos(t * Mathf.PI / 2)), hd * Mathf.Sin(t * Mathf.PI / 2));
                    }
                }
                int nm = n / 2;
                for (int i = 0; i < nm; i++)
                {
                    float a = i / (float)nm * Mathf.PI * 2;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var pts = new List<Vector3>();
                    for (int k = 0; k <= 12; k++) { var p = Profil(k / 12f * 0.96f); pts.Add(d * p.x + Vector3.up * (y1 + p.y)); }
                    g.Tige(1, pts, fil, 4);
                }
                foreach (var t in new[] { 0.35f, 0.7f })
                {
                    var p = Profil(t);
                    g.Tore(1, p.x, 0.0028f, Matrix4x4.TRS(new Vector3(0, y1 + p.y, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 32, 4);
                }
                // volutes décoratives entre les barreaux, sous le dôme
                for (int i = 0; i < n; i += 2)
                {
                    float a = (i + 0.5f) / n * Mathf.PI * 2;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    g.Tore(1, 0.011f, 0.0022f, Matrix4x4.TRS(d * (r + 0.001f) + Vector3.up * (y1 - 0.025f), Quaternion.LookRotation(d), Vector3.one), 10, 3);
                }
                // fleuron tourné et anneau de suspension
                float ys = y1 + hd * 0.97f;
                g.Tour(0, new[] { new Vector2(0.02f, 0), new Vector2(0.026f, 0.015f), new Vector2(0.012f, 0.04f), new Vector2(0.018f, 0.055f), new Vector2(0.006f, 0.075f), new Vector2(0, 0.08f) }, Matrix4x4.Translate(new Vector3(0, ys - 0.01f, 0)), 12, true, false);
                g.Tore(1, 0.022f, 0.0035f, Matrix4x4.TRS(new Vector3(0, ys + 0.1f, 0), Quaternion.identity, Vector3.one), 14, 4);
                // petite porte (cadre de fil) et perchoirs
                float ap = 0.3f;
                Vector3 dp = new Vector3(Mathf.Cos(ap), 0, Mathf.Sin(ap));
                Vector3 tp = Vector3.Cross(Vector3.up, dp).normalized;
                Vector3 bp = dp * (r + 0.004f) + Vector3.up * (y0 + 0.05f);
                g.Tige(1, new[] { bp - tp * 0.045f, bp - tp * 0.045f + Vector3.up * 0.1f, bp + tp * 0.045f + Vector3.up * 0.1f, bp + tp * 0.045f, bp - tp * 0.045f }, 0.0038f, 4);
                g.Barre(2, new Vector3(-r * 0.9f, y0 + hCorps * 0.4f, 0), new Vector3(r * 0.9f, y0 + hCorps * 0.4f, 0), 0.006f, 6);
                g.Barre(2, new Vector3(0, y0 + hCorps * 0.7f, -r * 0.85f), new Vector3(0, y0 + hCorps * 0.7f, r * 0.85f), 0.005f, 6);
                // mangeoire de terre cuite
                g.Tour(2, new[] { new Vector2(0.03f, 0), new Vector2(0.035f, 0.025f), new Vector2(0.03f, 0.026f), new Vector2(0, 0.015f) }, Matrix4x4.Translate(new Vector3(r * 0.45f, y0, -r * 0.3f)), 12, true, false);
                g.VersObjet("Cage", root.transform, nom.Replace("P_SB_", "cage_"), new[] { M.Get("M_SB_BoisBlanc"), M.Get(filBleu ? "M_SB_FerBleu" : "M_SB_FerBlanc"), M.Get("M_SB_BoisOlivier") }, false, false);
                return root;
            });
        }

        /// <summary>Hauteur totale d'une cage, de la base à l'anneau (pour la suspendre).</summary>
        public static float HauteurCage(FormeCage forme, float rayon, float hCorps)
        {
            float hd = forme switch { FormeCage.Bulbe => rayon * 1.45f, FormeCage.Minaret => rayon * 1.1f, _ => rayon * 0.95f };
            return 0.055f + hCorps + hd * 0.97f + 0.12f;
        }

        // ================================================================== bois d'olivier
        public static GameObject PlancheOlivier(int variante) => PrefabSB.Get($"P_SB_Planche_{variante}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            float l = variante == 0 ? 0.42f : 0.32f, w = variante == 0 ? 0.2f : 0.16f;
            // planche à découper : rectangle aux coins arrondis + poignée percée (contour en éventail)
            var c = new List<Vector2>();
            int seg = 5; float rc = 0.03f;
            Vector2[] coins = { new(l / 2 - rc, w / 2 - rc), new(-l / 2 + rc, w / 2 - rc), new(-l / 2 + rc, -w / 2 + rc), new(l / 2 - rc, -w / 2 + rc) };
            for (int k = 0; k < 4; k++)
                for (int i = 0; i <= seg; i++) { float a = (k * 90f + 90f * i / seg) * Mathf.Deg2Rad; c.Add(coins[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rc); }
            g.Prisme(0, c, 0, 0.022f, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(0, 0, -0.022f)), true, true, true);
            // poignée
            var p = new List<Vector2>();
            for (int i = 0; i <= 10; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / 10f; p.Add(new Vector2(l / 2 + Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.04f)); }
            p.Insert(0, new Vector2(l / 2 - 0.01f, -0.04f)); p.Add(new Vector2(l / 2 - 0.01f, 0.04f));
            g.Prisme(0, p, 0, 0.022f, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(0, 0, -0.022f)), true, true, true);
            g.VersObjet("Planche", root.transform, $"olivier_planche_{variante}", new[] { M.Get(variante == 0 ? "M_SB_BoisOlivier" : "M_SB_BoisOlivierFonce") });
            return root;
        });

        public static GameObject Cuillere(float longueur) => PrefabSB.Get($"P_SB_Cuillere_{(int)(longueur * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            // cuilleron (demi-ellipsoïde creusé suggéré) + manche effilé ; couchée à plat, le long de X
            g.Sphere(0, new Vector3(longueur * 0.42f, 0.012f, 0), new Vector3(0.045f, 0.012f, 0.032f), 8);
            g.Barre(0, new Vector3(longueur * 0.38f, 0.012f, 0), new Vector3(-longueur * 0.5f, 0.012f, 0), 0.008f, 6);
            g.Sphere(0, new Vector3(-longueur * 0.5f, 0.012f, 0), new Vector3(0.012f, 0.01f, 0.012f), 6);
            g.VersObjet("Cuillere", root.transform, $"olivier_cuillere_{(int)(longueur * 100)}", new[] { M.Get("M_SB_BoisOlivier") });
            return root;
        });

        public static GameObject Mortier() => PrefabSB.Get("P_SB_Mortier", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0, 0), new Vector2(0.065f, 0), new Vector2(0.07f, 0.02f), new Vector2(0.055f, 0.05f), new Vector2(0.075f, 0.13f), new Vector2(0.08f, 0.16f), new Vector2(0.065f, 0.16f), new Vector2(0.05f, 0.08f), new Vector2(0, 0.075f) }, Matrix4x4.identity, 24, true, false);
            // pilon appuyé dans le mortier
            g.Tour(0, new[] { new Vector2(0, 0), new Vector2(0.025f, 0.01f), new Vector2(0.028f, 0.05f), new Vector2(0.014f, 0.09f), new Vector2(0.016f, 0.2f), new Vector2(0.02f, 0.22f), new Vector2(0, 0.23f) }, Matrix4x4.TRS(new Vector3(0.01f, 0.08f, 0), Quaternion.Euler(0, 0, -18), Vector3.one), 14, false, false);
            g.VersObjet("Mortier", root.transform, "olivier_mortier", new[] { M.Get("M_SB_BoisOlivier") });
            return root;
        });

        public static GameObject Plateau(float rayon) => PrefabSB.Get($"P_SB_Plateau_{(int)(rayon * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0, 0), new Vector2(rayon - 0.02f, 0), new Vector2(rayon, 0.015f), new Vector2(rayon, 0.03f), new Vector2(rayon - 0.015f, 0.03f), new Vector2(rayon - 0.02f, 0.012f), new Vector2(0, 0.01f) }, Matrix4x4.identity, 36, true, false);
            g.VersObjet("Plateau", root.transform, $"olivier_plateau_{(int)(rayon * 100)}", new[] { M.Get("M_SB_BoisOlivierFonce") });
            return root;
        });

        // ================================================================== enseigne sur potence
        /// <summary>Enseigne peinte suspendue à une potence de fer forgé scellée dans le mur (pivot = mur, enseigne perpendiculaire à la façade).</summary>
        public static GameObject Enseigne(string matFace) => PrefabSB.Get($"P_SB_Enseigne_{matFace.Replace("M_SB_Enseigne_", "")}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3); // fer noir, bois, face peinte
            float bras = 0.85f;
            g.Bloc(0, new Vector3(0, 0, -0.01f), new Vector3(0.06f, 0.3f, 0.02f), 0.004f, Quaternion.identity);
            g.Barre(0, new Vector3(0, 0.1f, -0.01f), new Vector3(0, 0.1f, -bras), 0.012f, 6);
            g.Barre(0, new Vector3(0, -0.12f, -0.01f), new Vector3(0, 0.1f, -bras * 0.62f), 0.009f, 6); // jambe de force
            g.Tore(0, 0.07f, 0.007f, Matrix4x4.TRS(new Vector3(0, 0.03f, -0.16f), Quaternion.Euler(0, 90, 0), Vector3.one), 16, 5);
            g.Tore(0, 0.05f, 0.006f, Matrix4x4.TRS(new Vector3(0, 0.05f, -0.42f), Quaternion.Euler(0, 90, 0), Vector3.one), 14, 5);
            g.Sphere(0, new Vector3(0, 0.1f, -bras), Vector3.one * 0.02f, 6);
            float bw = 0.62f, bh = 0.31f, bz = -0.48f, by = 0.1f - 0.12f - bh / 2;
            foreach (var z in new[] { bz - bw / 2 + 0.06f, bz + bw / 2 - 0.06f })
                g.Tige(0, new[] { new Vector3(0, 0.1f, z), new Vector3(0, by + bh / 2 + 0.02f, z) }, 0.004f, 4);
            g.Bloc(1, new Vector3(0, by, bz), new Vector3(0.035f, bh + 0.04f, bw + 0.04f), 0.008f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f })
            {
                float x = sx * 0.019f;
                var face = new[] { new Vector3(x, by - bh / 2, bz - bw / 2), new Vector3(x, by - bh / 2, bz + bw / 2), new Vector3(x, by + bh / 2, bz + bw / 2), new Vector3(x, by + bh / 2, bz - bw / 2) };
                var uv = sx < 0 ? new[] { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) } : new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                g.Poly(2, face, new Vector3(sx, 0, 0), uv);
            }
            g.VersObjet("Enseigne", root.transform, $"enseigne_{matFace}", new[] { M.Get("M_SB_FerNoir"), M.Get("M_SB_BoisSombre"), M.Get(matFace) });
            return root;
        });

        // ================================================================== lanterne murale de fer et verre
        /// <summary>Lanterne murale en fer noir à verres (pivot = mur), avec sa lumière chaude, éteinte en journée (faible).</summary>
        public static GameObject LanterneMurale() => PrefabSB.Get("P_SB_LanterneMurale", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3); // fer, verre (émissif doux), laiton
            g.Bloc(0, new Vector3(0, 0, -0.012f), new Vector3(0.1f, 0.18f, 0.024f), 0.004f, Quaternion.identity);
            g.Tige(0, new[] { new Vector3(0, 0.03f, -0.02f), new Vector3(0, 0.05f, -0.2f), new Vector3(0, 0.02f, -0.3f) }, 0.01f, 6);
            g.Tore(0, 0.06f, 0.007f, Matrix4x4.TRS(new Vector3(0, -0.02f, -0.12f), Quaternion.Euler(0, 90, 0), Vector3.one), 14, 5, 300);
            var c = new Vector3(0, -0.2f, -0.3f);
            // corps hexagonal : montants, verres, chapeau en pointe, culot
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * Mathf.PI / 3, a1 = (i + 1) * Mathf.PI / 3;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.09f, p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.09f;
                g.Barre(0, c + p0 + Vector3.down * 0.13f, c + p0 * 1.15f + Vector3.up * 0.1f, 0.006f, 4);
                g.Poly(1, new[] { c + p0 * 0.98f + Vector3.down * 0.12f, c + p1 * 0.98f + Vector3.down * 0.12f, c + p1 * 1.13f + Vector3.up * 0.09f, c + p0 * 1.13f + Vector3.up * 0.09f }, (p0 + p1).normalized);
            }
            g.Tour(0, new[] { new Vector2(0.115f, 0.1f), new Vector2(0.12f, 0.115f), new Vector2(0.06f, 0.2f), new Vector2(0.015f, 0.25f), new Vector2(0, 0.26f) }, Matrix4x4.Translate(c), 6, true, false);
            g.Tour(0, new[] { new Vector2(0, -0.2f), new Vector2(0.03f, -0.19f), new Vector2(0.095f, -0.14f), new Vector2(0.1f, -0.125f), new Vector2(0, -0.125f) }, Matrix4x4.Translate(c), 6, false, false);
            g.Sphere(2, c + Vector3.up * 0.27f, Vector3.one * 0.018f, 6);
            g.Tore(0, 0.02f, 0.004f, Matrix4x4.TRS(c + Vector3.up * 0.3f, Quaternion.identity, Vector3.one), 10, 4);
            g.VersObjet("Lanterne", root.transform, "lanterne_murale", new[] { M.Get("M_SB_FerNoir"), M.Get("M_SB_VerreLanterne"), M.Get("M_SB_Laiton") });
            var lg = new GameObject("Lumiere"); lg.transform.SetParent(root.transform, false); lg.transform.localPosition = c;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.74f, 0.45f); l.intensity = 0.35f; l.range = 2.6f; l.shadows = LightShadows.None;
            return root;
        });

        // ================================================================== banquette maçonnée (dukkana)
        /// <summary>Banquette de maçonnerie chaulée contre le mur, assise de carreaux de terre cuite (pivot = sol, contre le mur, vers -Z).</summary>
        public static GameObject Banquette(float longueur) => PrefabSB.Get($"P_SB_Banquette_{(int)(longueur * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3); // chaux, tomettes, bleu (bande peinte)
            float h = 0.42f, p = 0.42f;
            g.Bloc(0, new Vector3(0, (h - 0.05f) / 2, -p / 2), new Vector3(longueur, h - 0.05f, p), 0.05f, Quaternion.identity);
            g.Bloc(1, new Vector3(0, h - 0.025f, -p / 2 - 0.01f), new Vector3(longueur + 0.04f, 0.05f, p + 0.04f), 0.012f, Quaternion.identity);
            // bande de soubassement peinte en bleu, typique des banquettes et des marches
            g.Bloc(2, new Vector3(0, 0.06f, -p - 0.003f), new Vector3(longueur - 0.06f, 0.12f, 0.01f), 0.002f, Quaternion.identity);
            g.VersObjet("Banquette", root.transform, $"banquette_{(int)(longueur * 100)}", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_SB_Tomettes"), M.Get("M_SB_BleuVolet") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h / 2, -p / 2); bc.size = new Vector3(longueur, h, p);
            return root;
        });
    }
}

using System.Collections.Generic;
using UnityEngine;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Objets des marchands de rue de Sidi Bou Saïd.
    /// Bambalouni : anneau de pâte levée irrégulier, gonflé, à fond plat (il flotte en cuisant), roulé dans le sucre cristallisé ;
    /// grande poêle de fer noirci et son huile, gasaa de bois avec la pâte levée, plat de sucre, pain de sucre dans son papier bleu,
    /// sac de semoule, baguette pour retourner et sortir les beignets.
    /// Mechmoum : petit dôme serré de boutons de jasmin (rosés, encore fermés) et de quelques fleurs ouvertes, chacun piqué sur
    /// une fine tige d'alfa, les tiges réunies en faisceau et serrées d'un fil ; plateau de vannerie où les bouquets sont piqués
    /// dans un linge humide.
    /// </summary>
    public static class VendeursSB
    {
        // ================================================================== bambalouni
        /// <summary>Anneau de pâte irrégulier (pas un tore parfait) : tube plus ou moins épais, bord qui ondule, dessous aplati.</summary>
        static void Anneau(GeoSB g, int sub, System.Random rng, float R, float r, int seg = 28, int segTube = 12)
        {
            var bosses = new float[5]; var phases = new float[5];
            for (int i = 0; i < 5; i++) { bosses[i] = (float)rng.NextDouble() * 0.16f; phases[i] = (float)rng.NextDouble() * 6.28f; }
            float Bruit(float u) { float s = 0; for (int i = 0; i < 5; i++) s += Mathf.Sin(u * (i + 1) + phases[i]) * bosses[i] / (i + 1); return s; }
            Vector3 P(float u, float v)
            {
                float tube = r * (1f + Bruit(u) * 1.2f + Bruit(v * 0.5f + u) * 0.15f);
                float rr = R * (1f + Bruit(u + 2f) * 0.25f) + Mathf.Cos(v) * tube;
                float y = Mathf.Sin(v) * tube * (Mathf.Sin(v) < 0 ? 0.62f : 0.95f) + Bruit(u * 2f + 1f) * 0.004f;   // dessous aplati
                return new Vector3(Mathf.Cos(u) * rr, y + tube * 0.62f, Mathf.Sin(u) * rr);
            }
            float du = Mathf.PI * 2 / seg, dv = Mathf.PI * 2 / segTube;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < segTube; j++)
                {
                    float u0 = i * du, u1 = (i + 1) * du, v0 = j * dv, v1 = (j + 1) * dv;
                    Vector3 N(float u, float v)
                    {
                        // ×1000 : sur un beignet de 12 cm le produit vectoriel est minuscule et .normalized le ramenait à zéro
                        // (normales nulles : pâte presque noire, comme brûlée)
                        var a = (P(u + 0.01f, v) - P(u - 0.01f, v)) * 1000f; var b = (P(u, v + 0.01f) - P(u, v - 0.01f)) * 1000f;
                        var n = Vector3.Cross(a, b).normalized;
                        var centre = new Vector3(Mathf.Cos(u) * R, r * 0.62f, Mathf.Sin(u) * R);
                        return Vector3.Dot(n, P(u, v) - centre) < 0 ? -n : n;
                    }
                    g.QuadLisse(sub, P(u0, v0), P(u0, v1), P(u1, v1), P(u1, v0), N(u0, v0), N(u0, v1), N(u1, v1), N(u1, v0),
                        new Vector2(u0 / 6.28f * 4, v0 / 6.28f), new Vector2(u0 / 6.28f * 4, v1 / 6.28f), new Vector2(u1 / 6.28f * 4, v1 / 6.28f), new Vector2(u1 / 6.28f * 4, v0 / 6.28f));
                }
        }

        /// <summary>Remet vers l'extérieur les normales des maillages de pâte déjà enregistrés (elles pointaient vers
        /// l'intérieur : beignet éclairé à l'envers, sombre). Forme inchangée ; sans effet si elles sont déjà correctes.</summary>
        public static string RedresserNormalesBambalouni()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("bambalouni_pate_ t:Mesh"))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;
                var v = mesh.vertices; var n = mesh.normals;
                float lon = 0f; foreach (var x in n) lon += x.magnitude; lon /= Mathf.Max(1, n.Length);
                // centre du boudin pour chaque sommet (rayon moyen de l'anneau, à la hauteur du milieu de la pâte)
                float R = 0f, yMin = float.MaxValue, yMax = float.MinValue;
                foreach (var q in v) { R += new Vector2(q.x, q.z).magnitude; yMin = Mathf.Min(yMin, q.y); yMax = Mathf.Max(yMax, q.y); }
                R /= v.Length; float yc = (yMin + yMax) * 0.5f;
                Vector3 Dehors(Vector3 w) { var xz = new Vector3(w.x, 0, w.z).normalized * R; return w - new Vector3(xz.x, yc, xz.z); }
                // normales lisses : faces orientées vers l'extérieur, cumulées sur les sommets confondus (quads séparés)
                var cumul = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
                Vector3Int Cle(Vector3 w) => new Vector3Int(Mathf.RoundToInt(w.x * 20000), Mathf.RoundToInt(w.y * 20000), Mathf.RoundToInt(w.z * 20000));
                int retournees = 0, total = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var t = mesh.GetTriangles(sm);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                        var fn = Vector3.Cross((b - a) * 1000f, (c - a) * 1000f);
                        total++;
                        if (Vector3.Dot(fn, Dehors((a + b + c) / 3f)) < 0) { fn = -fn; retournees++; int k = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = k; }
                        foreach (var q in new[] { a, b, c }) { var key = Cle(q); cumul[key] = (cumul.TryGetValue(key, out var somme) ? somme : Vector3.zero) + fn; }
                    }
                    mesh.SetTriangles(t, sm);
                }
                n = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) n[i] = cumul.TryGetValue(Cle(v[i]), out var acc) ? acc.normalized : Dehors(v[i]).normalized;
                mesh.normals = n;
                mesh.RecalculateBounds();
                UnityEditor.EditorUtility.SetDirty(mesh);
                sb.AppendLine($"{path} : normales lisses vers l'extérieur recalculées ({retournees}/{total} triangles réorientés)");
            }
            UnityEditor.AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        /// <summary>Un bambalouni (Ø 12 cm) : enfant « Pate » (teinte de cuisson réglée en jeu), enfant « Sucre » (cristaux sur le dessus).</summary>
        public static GameObject Bambalouni(int variante) => PrefabSB.Get($"P_SB_Bambalouni_{variante}", () =>
        {
            var root = new GameObject();
            var rng = new System.Random(500 + variante);
            var g = new GeoSB(1);
            Anneau(g, 0, rng, 0.041f + variante * 0.002f, 0.019f);
            g.VersObjet("Pate", root.transform, $"bambalouni_pate_{variante}", new[] { M.Get("M_SB_Pate") }, false, true);
            var s = new GeoSB(1);
            for (int i = 0; i < 170; i++)
            {
                float u = (float)rng.NextDouble() * Mathf.PI * 2, v = Mathf.Lerp(-0.2f, 2.4f, (float)rng.NextDouble());
                float R = 0.041f + variante * 0.002f, r = 0.0195f;
                var p = new Vector3(Mathf.Cos(u) * (R + Mathf.Cos(v) * r), Mathf.Sin(v) * r * 0.95f + r * 0.62f + 0.0012f, Mathf.Sin(u) * (R + Mathf.Cos(v) * r));
                float t = 0.0012f + (float)rng.NextDouble() * 0.0014f;
                s.Bloc(0, p, new Vector3(t, t, t), 0f, Quaternion.Euler((float)rng.NextDouble() * 90, (float)rng.NextDouble() * 90, 0));
            }
            s.VersObjet("Sucre", root.transform, $"bambalouni_sucre_{variante}", new[] { M.Get("M_SB_Sucre") }, false, false);
            return root;
        });

        /// <summary>Grande poêle de fer noirci (Ø 52 cm) à deux anses, pleine d'huile (enfant « Huile », surface à 6,5 cm). Pivot = dessous.</summary>
        public static GameObject Poele() => PrefabSB.Get("P_SB_PoeleFriture", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0f, 0.004f), new Vector2(0.2f, 0f), new Vector2(0.235f, 0.012f), new Vector2(0.255f, 0.05f), new Vector2(0.262f, 0.092f) }, Matrix4x4.identity, 40, false, false);
            g.Tour(0, new[] { new Vector2(0.252f, 0.09f), new Vector2(0.245f, 0.05f), new Vector2(0.226f, 0.016f), new Vector2(0.19f, 0.008f), new Vector2(0f, 0.01f) }, Matrix4x4.identity, 40, false, false);
            g.Tore(0, 0.258f, 0.0055f, Matrix4x4.TRS(new Vector3(0, 0.092f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 40, 6);
            foreach (var sx in new[] { -1f, 1f })
                g.Tore(0, 0.04f, 0.006f, Matrix4x4.TRS(new Vector3(sx * 0.268f, 0.075f, 0), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, sx > 0 ? -90 : 90), Vector3.one), 14, 6, 180f);
            g.VersObjet("Poele", root.transform, "vendeur_poele", new[] { M.Get("M_SB_FerPoele") });
            var h = new GeoSB(1);
            h.Tour(0, new[] { new Vector2(0.247f, 0.065f), new Vector2(0f, 0.065f) }, Matrix4x4.identity, 40, false, false);
            h.VersObjet("Huile", root.transform, "vendeur_huile", new[] { M.Get("M_SB_Huile") }, false, false);
            return root;
        });

        /// <summary>Gasaa : large jatte de bois où lève la pâte, une boule entamée et des pâtons prêts, un voile de farine. Pivot = dessous.</summary>
        public static GameObject JatteDePate() => PrefabSB.Get("P_SB_JatteDePate", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            g.Tour(0, new[] { new Vector2(0.14f, 0f), new Vector2(0.2f, 0.03f), new Vector2(0.23f, 0.09f), new Vector2(0.235f, 0.11f), new Vector2(0.222f, 0.112f), new Vector2(0.215f, 0.09f), new Vector2(0.19f, 0.04f), new Vector2(0.13f, 0.02f), new Vector2(0f, 0.02f) }, Matrix4x4.identity, 36, true, false);
            // la pâte levée, souple, qui épouse la jatte, un creux là où le marchand prélève
            g.Tour(1, new[] { new Vector2(0.205f, 0.07f), new Vector2(0.17f, 0.095f), new Vector2(0.1f, 0.112f), new Vector2(0f, 0.118f) }, Matrix4x4.TRS(new Vector3(0, 0, 0), Quaternion.identity, new Vector3(1, 1, 1)), 30, false, false);
            g.SphereOrientee(2, new Vector3(0.06f, 0.112f, -0.05f), new Vector3(0.05f, 0.006f, 0.04f), Quaternion.Euler(0, 30, 0), 8);  // farine
            foreach (var (x, z) in new[] { (-0.08f, 0.06f), (-0.03f, 0.1f), (0.04f, 0.09f) }) g.Sphere(1, new Vector3(x, 0.118f, z), new Vector3(0.024f, 0.016f, 0.024f), 10);
            g.VersObjet("Jatte", root.transform, "vendeur_jatte", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_PateCrue"), M.Get("M_SB_Farine") });
            return root;
        });

        /// <summary>Plat de terre où l'on roule les beignets : un dôme de sucre cristallisé. Pivot = dessous.</summary>
        public static GameObject PlatDeSucre() => PrefabSB.Get("P_SB_PlatDeSucre", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            g.Tour(0, new[] { new Vector2(0.07f, 0f), new Vector2(0.115f, 0.02f), new Vector2(0.135f, 0.048f), new Vector2(0.128f, 0.05f), new Vector2(0.11f, 0.026f), new Vector2(0.06f, 0.012f), new Vector2(0f, 0.012f) }, Matrix4x4.identity, 30, true, false);
            g.Tour(1, new[] { new Vector2(0.118f, 0.03f), new Vector2(0.09f, 0.048f), new Vector2(0.04f, 0.058f), new Vector2(0f, 0.06f) }, Matrix4x4.identity, 30, false, false);
            g.VersObjet("Plat", root.transform, "vendeur_platsucre", new[] { M.Get("M_SB_Tomettes"), M.Get("M_SB_Sucre") });
            return root;
        });

        /// <summary>Trois piécettes en petite pile (deux kharroubas de cuivre, un nasri d'argent), frappées, le bord ourlé. Pivot = centre.</summary>
        public static GameObject Piecettes() => PrefabSB.Get("P_SB_Piecettes", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            Vector2[] profil(float r) => new[] { new Vector2(0f, 0.0013f), new Vector2(r * 0.8f, 0.0011f), new Vector2(r * 0.86f, 0.0015f), new Vector2(r, 0.0013f), new Vector2(r, 0.0003f), new Vector2(r * 0.86f, 0f), new Vector2(0f, 0f) };
            g.Tour(0, profil(0.0105f), Matrix4x4.TRS(new Vector3(0, -0.002f, 0), Quaternion.Euler(4, 0, 2), Vector3.one), 20, false, false);
            g.Tour(0, profil(0.0098f), Matrix4x4.TRS(new Vector3(0.006f, -0.0005f, 0.003f), Quaternion.Euler(-6, 0, 5), Vector3.one), 20, false, false);
            g.Tour(1, profil(0.0085f), Matrix4x4.TRS(new Vector3(-0.004f, 0.001f, 0.004f), Quaternion.Euler(3, 0, -7), Vector3.one), 20, false, false);
            g.VersObjet("Piecettes", root.transform, "vendeur_piecettes", new[] { M.Get("M_Copper"), M.Get("M_SB_Argent") });
            return root;
        });

        /// <summary>Pain de sucre conique dans son papier bleu (le sucre s'achète ainsi aux XVIIIe et XIXe siècles), la pointe entamée.</summary>
        public static GameObject PainDeSucre() => PrefabSB.Get("P_SB_PainDeSucre", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            g.Tour(0, new[] { new Vector2(0.062f, 0f), new Vector2(0.06f, 0.03f), new Vector2(0.042f, 0.15f), new Vector2(0.036f, 0.17f) }, Matrix4x4.identity, 20, true, false);
            g.Tour(1, new[] { new Vector2(0.034f, 0.168f), new Vector2(0.018f, 0.23f), new Vector2(0.008f, 0.25f), new Vector2(0f, 0.252f) }, Matrix4x4.identity, 20, false, false);
            g.Tore(2, 0.047f, 0.0018f, Matrix4x4.TRS(new Vector3(0, 0.12f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 20, 4);
            g.VersObjet("PainDeSucre", root.transform, "vendeur_paindesucre", new[] { M.Get("M_SB_PapierBleu"), M.Get("M_SB_Sucre"), M.Get("M_SB_Fil") });
            return root;
        });

        /// <summary>Sac de toile ouvert, bord roulé, plein de semoule ou de farine. Pivot = dessous.</summary>
        public static GameObject Sac(float h) => PrefabSB.Get($"P_SB_Sac_{(int)(h * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            g.Tour(0, new[] { new Vector2(0.15f, 0f), new Vector2(0.19f, h * 0.15f), new Vector2(0.2f, h * 0.6f), new Vector2(0.185f, h * 0.92f), new Vector2(0.2f, h), new Vector2(0.21f, h * 0.94f), new Vector2(0.2f, h * 0.88f) }, Matrix4x4.identity, 18, true, false);
            g.Tour(1, new[] { new Vector2(0.19f, h * 0.9f), new Vector2(0.12f, h * 0.95f), new Vector2(0f, h * 0.97f) }, Matrix4x4.identity, 18, false, false);
            g.VersObjet("Sac", root.transform, $"vendeur_sac_{(int)(h * 100)}", new[] { M.Get("M_SB_ToileSac"), M.Get("M_SB_Farine") });
            return root;
        });

        /// <summary>Baguette de bois (50 cm) pour retourner et sortir les beignets. Pivot = poignée, le long de +Y.</summary>
        public static GameObject Baguette() => PrefabSB.Get("P_SB_Baguette", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            g.Barre(0, new Vector3(0, -0.06f, 0), new Vector3(0, 0.46f, 0), 0.0065f, 6);
            g.VersObjet("Baguette", root.transform, "vendeur_baguette", new[] { M.Get("M_SB_BoisSombre") }, false, false);
            return root;
        });

        // ================================================================== mechmoum
        /// <summary>
        /// Géométrie d'un mechmoum (≈ 14 cm) dans le repère <paramref name="m"/> (pivot = bout du faisceau de tiges, +Y vers les fleurs).
        /// Sous-maillages : boutons, fleurs ouvertes, tiges, fil.
        /// </summary>
        public static void Bouquet(GeoSB g, int sBouton, int sFleur, int sTige, int sFil, Matrix4x4 m, System.Random rng, float echelle = 1f)
        {
            Vector3 T(Vector3 p) => m.MultiplyPoint3x4(p * echelle);
            Quaternion rot = m.rotation;
            float R = 0.025f;
            Vector3 c = new Vector3(0, 0.082f, 0);
            // faisceau de tiges d'alfa et fil enroulé
            g.Barre(sTige, T(Vector3.zero), T(new Vector3(0, 0.058f, 0)), 0.0042f * echelle, 7);
            for (int i = 0; i < 4; i++) g.Tore(sFil, 0.0046f * echelle, 0.00085f * echelle, m * Matrix4x4.TRS(new Vector3(0, (0.034f + i * 0.005f) * echelle, 0), Quaternion.Euler(90 + (i % 2) * 8, 0, 0), Vector3.one), 12, 4);
            // boutons sur le dôme (fibonacci), chacun au bout d'une fine tige qui rejoint le faisceau
            int n = 96;
            for (int i = 0; i < n; i++)
            {
                float y = 1f - (i + 0.5f) / n * 1.3f;                 // du sommet jusqu'un peu sous l'équateur
                float rr = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), a = i * 2.39996f;
                var dir = new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr).normalized;
                var p = c + dir * R * (0.9f + (float)rng.NextDouble() * 0.08f);
                var q = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler((float)rng.NextDouble() * 14 - 7, 0, (float)rng.NextDouble() * 14 - 7);
                bool ouverte = y > 0.2f && rng.NextDouble() < 0.12;
                if (ouverte)
                {
                    // fleur ouverte : cinq pétales en étoile autour d'un petit coeur
                    for (int k = 0; k < 5; k++)
                    {
                        var qp = q * Quaternion.Euler(0, k * 72f, 0);
                        g.SphereOrientee(sFleur, T(p + q * Vector3.up * 0.003f + qp * new Vector3(0, 0, 0.0062f)), new Vector3(0.0034f, 0.001f, 0.0062f) * echelle, rot * qp * Quaternion.Euler(-12f, 0, 0), 6);
                    }
                    g.Sphere(sBouton, T(p + q * Vector3.up * 0.003f), Vector3.one * 0.0018f * echelle, 4);
                }
                else g.SphereOrientee(sBouton, T(p + q * Vector3.up * 0.002f), new Vector3(0.0036f, 0.0058f, 0.0036f) * echelle, rot * q, 6);
                if (y < 0.1f) g.Barre(sTige, T(new Vector3(0, 0.056f, 0)), T(c + dir * R * 0.75f), 0.0006f * echelle, 4);
            }
            // le coeur du dôme (ne laisse pas voir le vide entre les boutons)
            g.Sphere(sBouton, T(c), Vector3.one * R * 0.93f * echelle, 12);
        }

        /// <summary>Un mechmoum seul (porté, présenté, acheté). Pivot = bout des tiges, +Y vers les fleurs.</summary>
        public static GameObject Mechmoum() => PrefabSB.Get("P_SB_Mechmoum", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(4);
            Bouquet(g, 0, 1, 2, 3, Matrix4x4.identity, new System.Random(31));
            g.VersObjet("Mechmoum", root.transform, "vendeur_mechmoum", new[] { M.Get("M_SB_BoutonJasmin"), M.Get("M_SB_Jasmin"), M.Get("M_SB_TigeAlfa"), M.Get("M_SB_Fil") }, false, false);
            return root;
        });

        /// <summary>
        /// Plateau rond de vannerie (Ø 36 cm) : un linge humide en dôme, où sont piqués une quinzaine de mechmoums en couronnes.
        /// Pivot = centre du fond, posé à plat.
        /// </summary>
        public static GameObject PlateauMechmoum() => PrefabSB.Get("P_SB_PlateauMechmoum", () =>
        {
            var root = new GameObject();
            var v = new GeoSB(2);
            v.Tour(0, new[] { new Vector2(0f, 0.004f), new Vector2(0.17f, 0f), new Vector2(0.18f, 0.035f), new Vector2(0.172f, 0.038f), new Vector2(0.162f, 0.008f), new Vector2(0f, 0.01f) }, Matrix4x4.identity, 36, false, false);
            v.Tore(0, 0.178f, 0.006f, Matrix4x4.TRS(new Vector3(0, 0.036f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 36, 6);
            v.Tour(1, new[] { new Vector2(0.158f, 0.01f), new Vector2(0.14f, 0.04f), new Vector2(0.08f, 0.062f), new Vector2(0f, 0.068f) }, Matrix4x4.identity, 28, false, false);
            v.VersObjet("Plateau", root.transform, "vendeur_plateau_jasmin", new[] { M.Get("M_SB_Natte"), M.Get("M_SB_Tablier_Blanc") });
            var g = new GeoSB(4);
            var rng = new System.Random(77);
            void Piquer(float r, float a, float incl)
            {
                float y = 0.068f - (r / 0.16f) * (r / 0.16f) * 0.05f;
                var pos = new Vector3(Mathf.Cos(a) * r, y - 0.03f, Mathf.Sin(a) * r);
                var q = Quaternion.AngleAxis(incl, new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a))) * Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                Bouquet(g, 0, 1, 2, 3, Matrix4x4.TRS(pos, q, Vector3.one), rng, 0.92f);
            }
            for (int i = 0; i < 9; i++) Piquer(0.122f, i * Mathf.PI * 2 / 9, -24f);
            for (int i = 0; i < 5; i++) Piquer(0.058f, i * Mathf.PI * 2 / 5 + 0.3f, -10f);
            Piquer(0f, 0f, 0f);
            g.VersObjet("Mechmoums", root.transform, "vendeur_plateau_mechmoums", new[] { M.Get("M_SB_BoutonJasmin"), M.Get("M_SB_Jasmin"), M.Get("M_SB_TigeAlfa"), M.Get("M_SB_Fil") }, false, true);
            return root;
        });
    }
}

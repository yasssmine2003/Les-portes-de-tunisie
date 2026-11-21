using System.Collections.Generic;
using UnityEngine;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// L'atelier du cagier de Sidi Bou Saïd. Ce qu'on y montre (reconstitution) : la cage se fait en quatre temps —
    /// la base de bois tournée et percée, les barreaux de fil plantés dans la base, le dôme cintré sur un gabarit
    /// de bois et ligaturé, enfin les volutes décoratives et la peinture (blanc et bleu). L'établi porte les rouleaux
    /// de fil, la pince, le petit marteau, le gabarit en cylindre, les cercles de bois et le pot de peinture.
    /// </summary>
    public static class AtelierSB
    {
        // ================================================================== cages : les stades de fabrication
        /// <summary>
        /// Cage à un stade donné : 0 = base de bois percée, 1 = base + barreaux de fil nu, 2 = cage montée en fil nu
        /// (avant peinture), 3 = cage finie (peinte, volutes). Pivot = dessous de la base.
        /// </summary>
        public static GameObject CageStade(int stade, float r = 0.16f, float h = 0.24f)
        {
            string nom = $"P_SB_CageStade_{stade}_{(int)(r * 100)}";
            if (stade >= 3) return ObjetsSB.Cage(ObjetsSB.FormeCage.Coupole, r, h, true, 0);
            return PrefabSB.Get(nom, () =>
            {
                var root = new GameObject();
                var g = new GeoSB(3); // 0 bois brut, 1 fil nu, 2 ligatures
                float fil = 0.0032f, y0 = 0.055f, y1 = y0 + h;
                g.Tour(0, new[] { new Vector2(r + 0.02f, 0.02f), new Vector2(r + 0.025f, 0.035f), new Vector2(r + 0.012f, 0.05f), new Vector2(r + 0.005f, 0.055f) }, Matrix4x4.identity, 32, true, true);
                int n = Mathf.Max(16, Mathf.RoundToInt(2 * Mathf.PI * r / 0.028f));
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    if (stade == 0) { g.Sphere(2, d * r + Vector3.up * 0.056f, new Vector3(0.004f, 0.001f, 0.004f), 4); continue; } // trous percés
                    // stade 1 : barreaux de longueurs encore inégales, pas encore recoupés
                    float hb = stade == 1 ? h + 0.03f + (i % 3) * 0.02f : h;
                    g.Barre(1, d * r + Vector3.up * y0, d * r + Vector3.up * (y0 + hb), fil, 4);
                }
                if (stade == 2)
                {
                    g.Tore(1, r, 0.0028f, Matrix4x4.TRS(new Vector3(0, y1, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 40, 4);
                    g.Tore(1, r, 0.0028f, Matrix4x4.TRS(new Vector3(0, y0 + h * 0.55f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 40, 4);
                    float hd = r * 0.95f;
                    for (int i = 0; i < n / 2; i++)
                    {
                        float a = i / (float)(n / 2) * Mathf.PI * 2; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        var pts = new List<Vector3>();
                        for (int k = 0; k <= 12; k++) { float t = k / 12f * 0.96f; pts.Add(d * Mathf.Max(0.004f, r * Mathf.Cos(t * Mathf.PI / 2)) + Vector3.up * (y1 + hd * Mathf.Sin(t * Mathf.PI / 2))); }
                        g.Tige(1, pts, fil, 4);
                    }
                    // ligatures de fil fin aux croisements (petits anneaux)
                    for (int i = 0; i < n; i += 2) { float a = i / (float)n * Mathf.PI * 2; g.Sphere(2, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r + Vector3.up * y1, Vector3.one * 0.0055f, 4); }
                }
                g.VersObjet("Cage", root.transform, nom.Replace("P_SB_", "cage_"), new[] { M.Get("M_SB_BoisNaturel"), M.Get("M_SB_FerNu"), M.Get("M_SB_FerNu") }, false, false);
                return root;
            });
        }

        /// <summary>
        /// La grande cage « palais » : corps carré à arcades de fil, coupole centrale et quatre petites coupoles d'angle
        /// surmontées de fleurons — la pièce maîtresse de l'atelier (ses coupoles rappellent celles du village).
        /// </summary>
        public static GameObject CagePalais() => PrefabSB.Get("P_SB_CagePalais", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3); // bois blanc, fil blanc, fil bleu
            float c = 0.3f, h = 0.42f, y0 = 0.07f, y1 = y0 + h, fil = 0.0035f;
            // socle mouluré carré, pieds tournés
            g.Bloc(0, new Vector3(0, 0.04f, 0), new Vector3(c * 2 + 0.06f, 0.05f, c * 2 + 0.06f), 0.012f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, 0.065f, 0), new Vector3(c * 2 + 0.02f, 0.02f, c * 2 + 0.02f), 0.006f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) g.Sphere(0, new Vector3(sx * c, 0.012f, sz * c), new Vector3(0.025f, 0.015f, 0.025f), 8);
            // quatre faces : barreaux, arcades cintrées en fil bleu, bandeau de bois en haut
            for (int f = 0; f < 4; f++)
            {
                var q = Quaternion.Euler(0, f * 90f, 0);
                Vector3 P(float x, float y) => q * new Vector3(x, y, -c);
                for (int i = 0; i <= 12; i++) { float x = Mathf.Lerp(-c, c, i / 12f); g.Barre(1, P(x, y0), P(x, y1), fil, 4); }
                // arcades : trois arcs outrepassés par face
                for (int a = 0; a < 3; a++)
                {
                    float cx = -c + c / 3f + a * (2 * c / 3f), rr = c / 3f - 0.012f, ys = y0 + h * 0.5f;
                    var pts = new List<Vector3> { P(cx - rr, y0 + 0.01f), P(cx - rr, ys) };
                    for (int k = 1; k <= 12; k++) { float t = Mathf.PI * k / 12f; pts.Add(P(cx - Mathf.Cos(t) * rr, ys + Mathf.Sin(t) * rr * 1.25f)); }
                    pts.Add(P(cx + rr, y0 + 0.01f));
                    g.Tige(2, pts, fil * 1.1f, 4);
                }
                g.Barre(0, P(-c - 0.01f, y1), P(c + 0.01f, y1), 0.01f, 6);
                g.Barre(1, P(-c, y0 + h * 0.86f), P(c, y0 + h * 0.86f), fil, 4);
                // frise de petites volutes
                for (int i = 0; i < 8; i++) g.Tore(2, 0.016f, 0.0025f, Matrix4x4.TRS(P(-c + c / 8f + i * c / 4f, y0 + h * 0.93f), q, Vector3.one), 10, 3);
            }
            // terrasse et coupole centrale (méridiens), anneau et fleuron
            void Coupole(Vector3 centre, float r, float hd, int mer)
            {
                for (int i = 0; i < mer; i++)
                {
                    float a = i / (float)mer * Mathf.PI * 2; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var pts = new List<Vector3>();
                    for (int k = 0; k <= 10; k++) { float t = k / 10f * 0.95f; float rr = r * (1f + 0.15f * Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 1.8f))) * Mathf.Pow(1 - t, 0.8f); pts.Add(centre + d * Mathf.Max(0.003f, rr) + Vector3.up * hd * t); }
                    g.Tige(1, pts, fil, 4);
                }
                g.Tore(0, r + 0.006f, 0.007f, Matrix4x4.TRS(centre, Quaternion.Euler(90, 0, 0), Vector3.one), 28, 5);
                g.Tour(0, new[] { new Vector2(0.016f, 0), new Vector2(0.02f, 0.012f), new Vector2(0.008f, 0.032f), new Vector2(0.013f, 0.044f), new Vector2(0, 0.06f) }, Matrix4x4.Translate(centre + Vector3.up * hd * 0.93f), 10, true, false);
            }
            Coupole(new Vector3(0, y1, 0), c * 0.62f, c * 0.95f, 16);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                Coupole(new Vector3(sx * (c - 0.06f), y1, sz * (c - 0.06f)), 0.05f, 0.08f, 8);
            g.Tore(1, 0.03f, 0.004f, Matrix4x4.TRS(new Vector3(0, y1 + c * 0.95f + 0.1f, 0), Quaternion.identity, Vector3.one), 14, 4);
            // perchoirs et mangeoire
            g.Barre(0, new Vector3(-c * 0.8f, y0 + h * 0.35f, 0), new Vector3(c * 0.8f, y0 + h * 0.35f, 0), 0.007f, 6);
            g.Barre(0, new Vector3(0, y0 + h * 0.62f, -c * 0.8f), new Vector3(0, y0 + h * 0.62f, c * 0.8f), 0.006f, 6);
            g.VersObjet("CagePalais", root.transform, "cage_palais", new[] { M.Get("M_SB_BoisBlanc"), M.Get("M_SB_FerBlanc"), M.Get("M_SB_FerBleu") }, false, false);
            return root;
        });

        // ================================================================== oiseau
        /// <summary>
        /// Petit oiseau de cage (canari jaune ou chardonneret à masque rouge) : corps, tête (pivot séparé pour l'animation),
        /// bec, queue, ailes (pivot séparé). Pivot = pattes, sur le perchoir. Environ 12 cm.
        /// </summary>
        public static GameObject Oiseau(bool chardonneret) => PrefabSB.Get(chardonneret ? "P_SB_Oiseau_Chardonneret" : "P_SB_Oiseau_Canari", () =>
        {
            var root = new GameObject();
            string plume = chardonneret ? "M_SB_PlumeBrune" : "M_SB_PlumeJaune";
            var corps = new GeoSB(2);
            corps.Sphere(0, new Vector3(0, 0.032f, 0), new Vector3(0.022f, 0.024f, 0.034f), 10);
            corps.Prisme(0, new List<Vector2> { new(-0.008f, 0), new(0.008f, 0), new(0.012f, 0.045f), new(-0.012f, 0.045f) }, -0.002f, 0.002f, Matrix4x4.TRS(new Vector3(0, 0.03f, -0.03f), Quaternion.Euler(-70, 0, 0), Vector3.one), true, true, true); // queue
            corps.Barre(1, new Vector3(-0.007f, 0.012f, 0), new Vector3(-0.007f, 0f, 0.004f), 0.0016f, 4);  // pattes
            corps.Barre(1, new Vector3(0.007f, 0.012f, 0), new Vector3(0.007f, 0f, 0.004f), 0.0016f, 4);
            corps.VersObjet("Corps", root.transform, $"oiseau_corps_{plume}", new[] { M.Get(plume), M.Get("M_SB_Bec") });
            var tete = new GameObject("Tete").transform; tete.SetParent(root.transform, false); tete.localPosition = new Vector3(0, 0.05f, 0.022f);
            var gt = new GeoSB(4);
            gt.Sphere(0, Vector3.zero, Vector3.one * 0.016f, 10);
            gt.Tour(1, new[] { new Vector2(0.006f, 0), new Vector2(0, 0.014f) }, Matrix4x4.TRS(new Vector3(0, -0.002f, 0.012f), Quaternion.Euler(90, 0, 0), Vector3.one), 8, true, false); // bec
            foreach (var sx in new[] { -1f, 1f }) gt.Sphere(2, new Vector3(sx * 0.011f, 0.003f, 0.007f), Vector3.one * 0.0035f, 6);   // yeux
            if (chardonneret) gt.Sphere(3, new Vector3(0, -0.001f, 0.009f), new Vector3(0.013f, 0.011f, 0.008f), 8);              // masque rouge
            gt.VersObjet("Tete", tete, $"oiseau_tete_{chardonneret}", new[] { M.Get(plume), M.Get("M_SB_Bec"), M.Get("M_SB_FerNoir"), M.Get("M_SB_PlumeRouge") });
            var ailes = new GameObject("Ailes").transform; ailes.SetParent(root.transform, false); ailes.localPosition = new Vector3(0, 0.035f, -0.004f);
            var ga = new GeoSB(1);
            foreach (var sx in new[] { -1f, 1f }) ga.Sphere(0, new Vector3(sx * 0.018f, 0, -0.006f), new Vector3(0.006f, 0.016f, 0.026f), 8);
            ga.VersObjet("Ailes", ailes, $"oiseau_ailes_{chardonneret}", new[] { M.Get(chardonneret ? "M_SB_PlumeAile" : "M_SB_PlumeJaune") });
            return root;
        });

        // ================================================================== établi et outils
        /// <summary>Établi massif en bois d'olivier, chargé : rouleaux de fil, faisceau de baguettes, pince, marteau, gabarit, cercles, peinture. Pivot = sol, plateau à 0,82 m, face avant vers -Z.</summary>
        public static GameObject Etabli() => PrefabSB.Get("P_SB_Etabli", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(6); // 0 bois, 1 fil nu, 2 fer noir, 3 peinture bleue, 4 terre cuite, 5 bois clair
            float L = 1.7f, P = 0.72f, H = 0.82f;
            g.Bloc(0, new Vector3(0, H - 0.04f, 0), new Vector3(L, 0.08f, P), 0.012f, Quaternion.Euler(0, 0, 0.3f));
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f }) g.Bloc(0, new Vector3(sx * (L / 2 - 0.08f), (H - 0.08f) / 2, sz * (P / 2 - 0.07f)), new Vector3(0.09f, H - 0.08f, 0.09f), 0.012f, Quaternion.identity);
            foreach (var sz in new[] { -1f, 1f }) g.Bloc(0, new Vector3(0, 0.16f, sz * (P / 2 - 0.07f)), new Vector3(L - 0.2f, 0.06f, 0.05f), 0.008f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, 0.2f, 0), new Vector3(L - 0.2f, 0.025f, P - 0.15f), 0.006f, Quaternion.identity); // tablette basse
            float y = H;
            // rouleaux de fil (couronnes) posés à plat et sous l'établi
            foreach (var (x, z, r) in new[] { (-0.62f, 0.18f, 0.11f), (-0.6f, 0.16f, 0.1f), (0.1f, 0.22f, 0.08f) })
                for (int k = 0; k < 5; k++) g.Tore(1, r - k * 0.004f, 0.006f, Matrix4x4.TRS(new Vector3(x, y + 0.006f + k * 0.008f, z), Quaternion.Euler(90, 0, k * 13f), Vector3.one), 28, 4);
            for (int k = 0; k < 6; k++) g.Tore(1, 0.14f - k * 0.004f, 0.007f, Matrix4x4.TRS(new Vector3(0.45f, 0.24f + k * 0.009f, 0.05f), Quaternion.Euler(90, 0, k * 17f), Vector3.one), 30, 4);
            // faisceau de baguettes de fil droites, liées
            for (int i = 0; i < 14; i++) { float o = (i % 4) * 0.006f, p = (i / 4) * 0.006f; g.Barre(1, new Vector3(-0.3f + o, y + 0.006f + p, -0.24f), new Vector3(0.45f + o, y + 0.006f + p, -0.2f), 0.0028f, 4); }
            g.Tore(2, 0.016f, 0.003f, Matrix4x4.TRS(new Vector3(0.05f, y + 0.012f, -0.225f), Quaternion.Euler(0, 87, 0), Vector3.one), 10, 3);
            // pince (deux branches croisées)
            Vector3 pc = new Vector3(0.32f, y + 0.012f, -0.05f);
            g.Barre(2, pc + new Vector3(-0.09f, 0, -0.03f), pc + new Vector3(0.07f, 0, 0.02f), 0.006f, 5);
            g.Barre(2, pc + new Vector3(-0.09f, 0, 0.02f), pc + new Vector3(0.07f, 0, -0.01f), 0.006f, 5);
            g.Sphere(2, pc + new Vector3(0.035f, 0, 0.005f), new Vector3(0.01f, 0.008f, 0.01f), 6);
            // petit marteau
            g.Barre(5, new Vector3(0.55f, y + 0.012f, -0.15f), new Vector3(0.75f, y + 0.012f, -0.1f), 0.008f, 6);
            g.Bloc(2, new Vector3(0.55f, y + 0.016f, -0.15f), new Vector3(0.03f, 0.03f, 0.08f), 0.005f, Quaternion.Euler(0, 14, 0));
            // gabarit : cylindre de bois sur sa planchette, chevilles pour cintrer les arceaux
            g.Bloc(5, new Vector3(-0.15f, y + 0.015f, 0.15f), new Vector3(0.36f, 0.03f, 0.26f), 0.006f, Quaternion.identity);
            g.Tour(5, new[] { new Vector2(0.09f, 0), new Vector2(0.09f, 0.14f), new Vector2(0.075f, 0.16f), new Vector2(0, 0.16f) }, Matrix4x4.Translate(new Vector3(-0.15f, y + 0.03f, 0.15f)), 20, false, true);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; g.Barre(0, new Vector3(-0.15f + Mathf.Cos(a) * 0.13f, y + 0.03f, 0.15f + Mathf.Sin(a) * 0.1f), new Vector3(-0.15f + Mathf.Cos(a) * 0.13f, y + 0.08f, 0.15f + Mathf.Sin(a) * 0.1f), 0.006f, 5); }
            // arceau en cours de cintrage sur le gabarit
            var arc = new List<Vector3>(); for (int k = 0; k <= 14; k++) { float t = Mathf.PI * k / 14f; arc.Add(new Vector3(-0.15f + Mathf.Cos(t) * 0.092f, y + 0.12f + Mathf.Sin(t) * 0.0f, 0.15f + Mathf.Sin(t) * 0.092f)); }
            g.Tige(1, arc, 0.003f, 4);
            // cercles de bois empilés (bases à percer)
            for (int k = 0; k < 4; k++) g.Tore(5, 0.15f, 0.012f, Matrix4x4.TRS(new Vector3(0.62f, y + 0.012f + k * 0.024f, 0.2f), Quaternion.Euler(90, 0, 0), Vector3.one), 28, 6);
            // pot de peinture bleue, pinceau
            g.Tour(4, new[] { new Vector2(0.045f, 0), new Vector2(0.05f, 0.08f), new Vector2(0.055f, 0.09f), new Vector2(0.045f, 0.09f) }, Matrix4x4.Translate(new Vector3(-0.42f, y, -0.18f)), 14, true, false);
            g.Tour(3, new[] { new Vector2(0.044f, 0.07f), new Vector2(0, 0.07f) }, Matrix4x4.Translate(new Vector3(-0.42f, y, -0.18f)), 14, false, false);
            g.Barre(5, new Vector3(-0.42f, y + 0.06f, -0.18f), new Vector3(-0.35f, y + 0.2f, -0.13f), 0.005f, 5);
            g.Barre(3, new Vector3(-0.42f, y + 0.06f, -0.18f), new Vector3(-0.43f, y + 0.04f, -0.185f), 0.009f, 6);
            // taches de peinture et chutes de fil sur le plateau
            for (int i = 0; i < 9; i++) g.Sphere(3, new Vector3(-0.5f + i * 0.11f, y + 0.0005f, -0.3f + (i % 3) * 0.12f), new Vector3(0.012f + (i % 2) * 0.008f, 0.0008f, 0.01f), 6);
            for (int i = 0; i < 7; i++) g.Barre(1, new Vector3(0.0f + i * 0.04f, y + 0.003f, 0.0f + (i % 3) * 0.03f), new Vector3(0.05f + i * 0.04f, y + 0.003f, 0.03f + (i % 2) * 0.02f), 0.0025f, 4);
            g.VersObjet("Etabli", root.transform, "atelier_etabli", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_FerNu"), M.Get("M_SB_FerNoir"), M.Get("M_SB_BleuVolet"), M.Get("M_Terracotta"), M.Get("M_SB_BoisNaturel") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, H / 2, 0); bc.size = new Vector3(L, H, P);
            return root;
        });

        /// <summary>Râtelier mural : planche chevillée où pendent pinces, maillet, scie, rouleaux et arceaux. Pivot = mur, face vers -Z.</summary>
        public static GameObject Ratelier() => PrefabSB.Get("P_SB_Ratelier", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(4); // planche, fer, fil, bois clair
            g.Bloc(0, new Vector3(0, 0, -0.012f), new Vector3(1.2f, 0.5f, 0.024f), 0.006f, Quaternion.identity);
            for (int i = 0; i < 7; i++) g.Barre(3, new Vector3(-0.5f + i * 0.165f, 0.12f, -0.024f), new Vector3(-0.5f + i * 0.165f, 0.13f, -0.08f), 0.007f, 5);
            // pinces suspendues
            foreach (var x in new[] { -0.5f, -0.335f })
            {
                g.Barre(1, new Vector3(x - 0.01f, 0.11f, -0.07f), new Vector3(x - 0.03f, -0.08f, -0.06f), 0.006f, 5);
                g.Barre(1, new Vector3(x + 0.01f, 0.11f, -0.07f), new Vector3(x + 0.03f, -0.08f, -0.06f), 0.006f, 5);
            }
            // maillet
            g.Barre(3, new Vector3(-0.17f, 0.12f, -0.07f), new Vector3(-0.17f, -0.1f, -0.06f), 0.009f, 6);
            g.Tour(3, new[] { new Vector2(0.035f, 0), new Vector2(0.035f, 0.1f), new Vector2(0, 0.1f) }, Matrix4x4.TRS(new Vector3(-0.22f, -0.13f, -0.06f), Quaternion.Euler(0, 0, -90), Vector3.one), 12, true, true);
            // petite scie à métaux
            g.Bloc(1, new Vector3(0.0f, 0.0f, -0.05f), new Vector3(0.2f, 0.012f, 0.004f), 0.001f, Quaternion.Euler(0, 0, -80));
            g.Tige(1, new[] { new Vector3(-0.01f, 0.12f, -0.06f), new Vector3(0.04f, 0.1f, -0.06f), new Vector3(0.04f, -0.1f, -0.06f), new Vector3(0.01f, -0.1f, -0.06f) }, 0.004f, 4);
            // rouleaux de fil et arceaux suspendus
            g.Tore(2, 0.08f, 0.006f, Matrix4x4.TRS(new Vector3(0.17f, 0.04f, -0.075f), Quaternion.identity, Vector3.one), 24, 4);
            g.Tore(2, 0.075f, 0.006f, Matrix4x4.TRS(new Vector3(0.18f, 0.03f, -0.08f), Quaternion.Euler(0, 0, 20), Vector3.one), 24, 4);
            for (int k = 0; k < 3; k++) g.Tore(2, 0.12f + k * 0.015f, 0.003f, Matrix4x4.TRS(new Vector3(0.42f, 0.12f - 0.12f - k * 0.015f, -0.07f - k * 0.004f), Quaternion.identity, Vector3.one), 24, 3, 180f);
            g.VersObjet("Ratelier", root.transform, "atelier_ratelier", new[] { M.Get("M_SB_BoisNaturel"), M.Get("M_SB_FerNoir"), M.Get("M_SB_FerNu"), M.Get("M_SB_BoisOlivier") });
            return root;
        });

        /// <summary>Potence de bois d'olivier devant l'atelier (deux poteaux, traverse, crochets) pour suspendre les cages. Pivot = sol, traverse le long de X à 2,45 m.</summary>
        public static GameObject Potence(float largeur) => PrefabSB.Get($"P_SB_Potence_{(int)(largeur * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            float h = 2.45f;
            foreach (var sx in new[] { -1f, 1f })
            {
                g.Bloc(0, new Vector3(sx * largeur / 2, h / 2, 0), new Vector3(0.1f, h, 0.1f), 0.015f, Quaternion.Euler(0, 0, sx * 0.6f));
                g.Bloc(0, new Vector3(sx * (largeur / 2 - 0.2f), h - 0.2f, 0), new Vector3(0.06f, 0.4f, 0.06f), 0.01f, Quaternion.Euler(0, 0, sx * 45f)); // jambes de force
                g.Bloc(1, new Vector3(sx * largeur / 2, 0.15f, 0), new Vector3(0.24f, 0.3f, 0.24f), 0.04f, Quaternion.identity);  // pied chaulé
            }
            g.Bloc(0, new Vector3(0, h + 0.05f, 0), new Vector3(largeur + 0.3f, 0.1f, 0.12f), 0.015f, Quaternion.identity);
            g.VersObjet("Potence", root.transform, $"atelier_potence_{(int)(largeur * 100)}", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_ChauxChaude") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(-largeur / 2, 0.6f, 0); bc.size = new Vector3(0.3f, 1.2f, 0.3f);
            var bc2 = root.AddComponent<BoxCollider>(); bc2.center = new Vector3(largeur / 2, 0.6f, 0); bc2.size = new Vector3(0.3f, 1.2f, 0.3f);
            return root;
        });

        /// <summary>Banc de bois (planches, pieds tournés), pivot = sol, assise à 0,44 m, dossier contre le mur (+Z).</summary>
        public static GameObject BancBois(float longueur) => PrefabSB.Get($"P_SB_BancBois_{(int)(longueur * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            for (int i = 0; i < 3; i++) g.Bloc(0, new Vector3(0, 0.44f, -0.06f - i * 0.12f), new Vector3(longueur, 0.035f, 0.11f), 0.008f, Quaternion.Euler(0, 0, (i - 1) * 0.4f));
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -0.08f, -0.32f }) g.Tour(1, new[] { new Vector2(0.025f, 0), new Vector2(0.022f, 0.15f), new Vector2(0.03f, 0.22f), new Vector2(0.02f, 0.42f), new Vector2(0, 0.43f) }, Matrix4x4.Translate(new Vector3(sx * (longueur / 2 - 0.1f), 0, z)), 10, true, false);
                g.Bloc(1, new Vector3(sx * (longueur / 2 - 0.1f), 0.15f, -0.2f), new Vector3(0.04f, 0.04f, 0.28f), 0.006f, Quaternion.identity);
            }
            g.VersObjet("Banc", root.transform, $"banc_bois_{(int)(longueur * 100)}", new[] { M.Get("M_SB_BleuVolet"), M.Get("M_SB_BoisSombre") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.23f, -0.2f); bc.size = new Vector3(longueur, 0.46f, 0.4f);
            return root;
        });
    }
}

using System.Collections.Generic;
using UnityEngine;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Objets du café et du panorama. Service du thé (théière d'étain, verres liserés d'or avec thé, menthe et pignons,
    /// sucrier, assiette de makroudh), service du café d'époque (zezoua de cuivre, petites tasses), mobilier
    /// (chaises bleues à assise de paille, guéridons à plateau de carreaux, colonnes peintes, traversins, kanoun),
    /// et le lointain du panorama (goéland, pins, cyprès, palmiers, rochers).
    /// </summary>
    public static class CafeSB
    {
        // ================================================================== service du thé
        public static GameObject Theiere() => PrefabSB.Get("P_SB_Theiere", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            // corps renflé, épaule, couvercle bombé et bouton tourné
            g.Tour(0, new[] { new Vector2(0.035f, 0), new Vector2(0.05f, 0.006f), new Vector2(0.062f, 0.035f), new Vector2(0.06f, 0.07f), new Vector2(0.045f, 0.1f), new Vector2(0.032f, 0.108f), new Vector2(0.034f, 0.114f) }, Matrix4x4.identity, 28, true, false);
            g.Tour(0, new[] { new Vector2(0.034f, 0.112f), new Vector2(0.026f, 0.13f), new Vector2(0.012f, 0.142f), new Vector2(0.007f, 0.147f), new Vector2(0.011f, 0.158f), new Vector2(0, 0.162f) }, Matrix4x4.identity, 20, false, false);
            g.Tore(0, 0.034f, 0.0025f, Matrix4x4.TRS(new Vector3(0, 0.113f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 24, 4);
            // bec long et cintré (pour verser de haut)
            var bec = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float t = i / 10f; bec.Add(new Vector3(0.05f + t * 0.085f, 0.04f + t * 0.06f + t * t * 0.03f, 0)); }
            for (int i = 0; i < bec.Count - 1; i++) g.Barre(0, bec[i], bec[i + 1], Mathf.Lerp(0.011f, 0.0045f, i / 10f), 8);
            // anse : demi-anneau, avec un manchon isolant de bois sombre
            g.Tore(0, 0.038f, 0.0045f, Matrix4x4.TRS(new Vector3(-0.058f, 0.07f, 0), Quaternion.identity, Vector3.one), 16, 5, 200f);
            g.Barre(1, new Vector3(-0.094f, 0.055f, 0), new Vector3(-0.09f, 0.095f, 0), 0.0075f, 6);
            g.VersObjet("Theiere", root.transform, "cafe_theiere", new[] { M.Get("M_SB_Etain"), M.Get("M_SB_BoisSombre") }, false, false);
            return root;
        });

        /// <summary>Verre à thé (7 cm) : verre transparent liseré d'or, thé ambré, quelques pignons qui flottent, un brin de menthe.</summary>
        public static GameObject VerreThe(bool menthe, bool pignons) => PrefabSB.Get($"P_SB_VerreThe_{(menthe ? "M" : "")}{(pignons ? "P" : "")}", () =>
        {
            var root = new GameObject();
            var verre = new GeoSB(1);
            verre.Tour(0, new[] { new Vector2(0.02f, 0), new Vector2(0.022f, 0.004f), new Vector2(0.019f, 0.02f), new Vector2(0.021f, 0.05f), new Vector2(0.024f, 0.07f) }, Matrix4x4.identity, 20, true, false);
            verre.VersObjet("Verre", root.transform, "cafe_verre", new[] { M.Get("M_SB_Verre") }, false, false);
            var g = new GeoSB(4); // thé, or, menthe, pignons
            g.Tour(0, new[] { new Vector2(0.018f, 0.003f), new Vector2(0.0175f, 0.02f), new Vector2(0.0195f, 0.05f), new Vector2(0.0205f, 0.058f), new Vector2(0, 0.0585f) }, Matrix4x4.identity, 18, true, true);
            g.Tore(1, 0.0238f, 0.0012f, Matrix4x4.TRS(new Vector3(0, 0.069f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 20, 3);
            g.Tore(1, 0.0205f, 0.0009f, Matrix4x4.TRS(new Vector3(0, 0.035f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 20, 3);
            if (menthe)
            {
                g.Barre(2, new Vector3(0.004f, 0.045f, 0.002f), new Vector3(0.011f, 0.092f, 0.006f), 0.0012f, 4);
                foreach (var (p, r) in new[] { (new Vector3(0.012f, 0.094f, 0.006f), 10f), (new Vector3(0.006f, 0.085f, 0.012f), -30f), (new Vector3(0.016f, 0.082f, -0.002f), 50f), (new Vector3(0.002f, 0.074f, 0.003f), 120f) })
                    g.Sphere(2, p, new Vector3(0.007f, 0.0016f, 0.0045f), 6);
            }
            if (pignons)
                for (int i = 0; i < 7; i++) { float a = i * 2.4f, rr = 0.004f + (i % 3) * 0.004f; g.Sphere(3, new Vector3(Mathf.Cos(a) * rr, 0.0592f, Mathf.Sin(a) * rr), new Vector3(0.0028f, 0.0016f, 0.0016f), 5); }
            g.VersObjet("The", root.transform, $"cafe_the_{menthe}_{pignons}", new[] { M.Get("M_SB_The"), M.Get("M_SB_Laiton"), M.Get("M_SB_Menthe"), M.Get("M_SB_Pignon") }, false, false);
            return root;
        });

        public static GameObject AssiettePatisseries() => PrefabSB.Get("P_SB_AssiettePatisseries", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            g.Tour(0, new[] { new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.075f, 0.012f), new Vector2(0.08f, 0.016f), new Vector2(0.072f, 0.014f), new Vector2(0, 0.006f) }, Matrix4x4.identity, 28, true, false);
            g.Tore(1, 0.062f, 0.0025f, Matrix4x4.TRS(new Vector3(0, 0.012f, 0), Quaternion.Euler(90, 0, 0), Vector3.one), 24, 3);
            // makroudh (losanges de semoule fourrés aux dattes, dorés au miel)
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3 + 0.3f, r = i < 5 ? 0.035f : 0f;
                g.Bloc(2, new Vector3(Mathf.Cos(a) * r, 0.018f + (i == 5 ? 0.012f : 0), Mathf.Sin(a) * r), new Vector3(0.03f, 0.012f, 0.022f), 0.005f, Quaternion.Euler(0, a * Mathf.Rad2Deg + 45f, 0));
            }
            g.VersObjet("Assiette", root.transform, "cafe_assiette_patisseries", new[] { M.Get("M_Glaze_White"), M.Get("M_Glaze_Blue"), M.Get("M_SB_Patisserie") });
            return root;
        });

        public static GameObject Sucrier() => PrefabSB.Get("P_SB_Sucrier", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0.02f, 0), new Vector2(0.035f, 0.01f), new Vector2(0.038f, 0.04f), new Vector2(0.03f, 0.05f), new Vector2(0.032f, 0.054f), new Vector2(0.02f, 0.064f), new Vector2(0.006f, 0.068f), new Vector2(0.009f, 0.076f), new Vector2(0, 0.08f) }, Matrix4x4.identity, 20, true, false);
            g.VersObjet("Sucrier", root.transform, "cafe_sucrier", new[] { M.Get("M_SB_Etain") });
            return root;
        });

        /// <summary>Plateau de thé complet : plateau de laiton gravé, théière, quatre verres (menthe et pignons), sucrier, assiette de makroudh.</summary>
        public static GameObject PlateauThe() => PrefabSB.Get("P_SB_PlateauThe", () =>
        {
            var root = new GameObject();
            PrefabSB.Poser(PrefabSB.Projet("Merchandise/Copper/P_BrassTray_0.24"), root.transform, Vector3.zero);
            PrefabSB.Poser(Theiere(), root.transform, new Vector3(-0.06f, 0.012f, 0.05f), new Vector3(0, 30, 0));
            for (int i = 0; i < 4; i++) PrefabSB.Poser(VerreThe(i != 3, i < 2), root.transform, new Vector3(0.07f + (i % 2) * 0.05f, 0.012f, -0.05f + (i / 2) * 0.06f));
            PrefabSB.Poser(Sucrier(), root.transform, new Vector3(-0.1f, 0.012f, -0.08f));
            return root;
        });

        // ================================================================== le café d'époque
        /// <summary>Zezoua (petite cafetière de cuivre à long manche) et deux tasses sur leurs soucoupes.</summary>
        public static GameObject ServiceCafe() => PrefabSB.Get("P_SB_ServiceCafe", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            g.Tour(0, new[] { new Vector2(0.03f, 0), new Vector2(0.032f, 0.03f), new Vector2(0.024f, 0.055f), new Vector2(0.03f, 0.075f), new Vector2(0.028f, 0.078f) }, Matrix4x4.identity, 20, true, false);
            g.Barre(1, new Vector3(-0.03f, 0.06f, 0), new Vector3(-0.17f, 0.085f, 0), 0.004f, 6);
            g.Barre(2, new Vector3(-0.12f, 0.078f, 0), new Vector3(-0.18f, 0.087f, 0), 0.007f, 6);
            foreach (var x in new[] { 0.08f, 0.15f })
            {
                g.Tour(1, new[] { new Vector2(0, 0), new Vector2(0.026f, 0), new Vector2(0.03f, 0.006f), new Vector2(0, 0.004f) }, Matrix4x4.Translate(new Vector3(x, 0, 0.02f)), 18, true, false);
                g.Tour(1, new[] { new Vector2(0.012f, 0.004f), new Vector2(0.018f, 0.02f), new Vector2(0.02f, 0.04f) }, Matrix4x4.Translate(new Vector3(x, 0, 0.02f)), 16, true, false);
                g.Tour(0, new[] { new Vector2(0.017f, 0.034f), new Vector2(0, 0.034f) }, Matrix4x4.Translate(new Vector3(x, 0, 0.02f)), 14, false, false);
            }
            g.VersObjet("Cafe", root.transform, "cafe_service_cafe", new[] { M.Get("M_Copper"), M.Get("M_Glaze_White"), M.Get("M_SB_BoisSombre") });
            return root;
        });

        // ================================================================== mobilier
        /// <summary>Chaise de bois peint (bleue ou blanche), assise de paille tressée, dossier à trois barreaux. Pivot = sol, face vers +Z.</summary>
        public static GameObject Chaise(bool bleue) => PrefabSB.Get($"P_SB_Chaise_{(bleue ? "Bleue" : "Blanche")}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            float s = 0.42f, h = 0.45f;
            foreach (var x in new[] { -s / 2 + 0.02f, s / 2 - 0.02f })
            {
                g.Bloc(0, new Vector3(x, h / 2, s / 2 - 0.02f), new Vector3(0.032f, h, 0.032f), 0.006f, Quaternion.identity);
                g.Bloc(0, new Vector3(x, 0.47f, -s / 2 + 0.02f), new Vector3(0.034f, 0.94f, 0.034f), 0.006f, Quaternion.Euler(-4, 0, 0));
            }
            foreach (var z in new[] { -s / 2 + 0.02f, s / 2 - 0.02f }) g.Bloc(0, new Vector3(0, h - 0.02f, z), new Vector3(s, 0.03f, 0.03f), 0.005f, Quaternion.identity);
            foreach (var x in new[] { -s / 2 + 0.02f, s / 2 - 0.02f }) g.Bloc(0, new Vector3(x, h - 0.02f, 0), new Vector3(0.03f, 0.03f, s), 0.005f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, 0.14f, 0), new Vector3(s - 0.04f, 0.022f, 0.022f), 0.004f, Quaternion.identity);
            for (int i = 0; i < 3; i++) g.Bloc(0, new Vector3(0, 0.62f + i * 0.11f, -s / 2 + 0.025f - (0.62f + i * 0.11f - 0.47f) * 0.07f), new Vector3(s - 0.05f, 0.035f, 0.016f), 0.004f, Quaternion.Euler(-4, 0, 0));
            g.Bloc(1, new Vector3(0, h - 0.005f, 0), new Vector3(s - 0.05f, 0.022f, s - 0.05f), 0.008f, Quaternion.identity);
            g.VersObjet("Chaise", root.transform, $"cafe_chaise_{bleue}", new[] { M.Get(bleue ? "M_SB_BleuVolet" : "M_SB_BoisBlanc"), M.Get("M_SB_Natte") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.3f, 0); bc.size = new Vector3(s, 0.6f, s);
            return root;
        });

        /// <summary>Guéridon rond : plateau de carreaux de faïence cerclé de bois, pied tourné peint en bleu. Pivot = sol, plateau à 0,7 m.</summary>
        public static GameObject TableRonde() => PrefabSB.Get("P_SB_TableRonde", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            float r = 0.32f, h = 0.7f;
            g.Tour(0, new[] { new Vector2(r, h - 0.035f), new Vector2(r + 0.012f, h - 0.02f), new Vector2(r + 0.01f, h), new Vector2(r - 0.005f, h + 0.002f) }, Matrix4x4.identity, 36, true, false);
            var dessus = new List<Vector3>(); for (int i = 0; i < 36; i++) { float a = i * Mathf.PI * 2 / 36; dessus.Add(new Vector3(Mathf.Cos(a) * (r - 0.004f), h - 0.003f, Mathf.Sin(a) * (r - 0.004f))); }
            g.Eventail(1, new Vector3(0, h - 0.003f, 0), dessus, Vector3.up);
            g.Tour(2, new[] { new Vector2(0.2f, 0), new Vector2(0.2f, 0.02f), new Vector2(0.06f, 0.05f), new Vector2(0.035f, 0.12f), new Vector2(0.045f, 0.3f), new Vector2(0.03f, 0.5f), new Vector2(0.05f, 0.62f), new Vector2(0.12f, h - 0.035f) }, Matrix4x4.identity, 16, true, false);
            g.VersObjet("Table", root.transform, "cafe_table_ronde", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_Tile_Star"), M.Get("M_SB_FerBleu") });
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h / 2, 0); bc.size = new Vector3(r * 1.6f, h, r * 1.6f);
            return root;
        });

        /// <summary>Colonne du café : base et chapiteau chaulés, fût peint de bandes vertes et rouges (référence au décor actuel du café des Nattes).</summary>
        public static GameObject Colonne(float hauteur) => PrefabSB.Get($"P_SB_ColonneCafe_{(int)(hauteur * 100)}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            g.Bloc(0, new Vector3(0, 0.06f, 0), new Vector3(0.34f, 0.12f, 0.34f), 0.02f, Quaternion.identity);
            g.Tour(0, new[] { new Vector2(0.14f, 0.12f), new Vector2(0.14f, 0.15f), new Vector2(0.12f, 0.19f) }, Matrix4x4.identity, 20, false, false);
            float y0 = 0.19f, y1 = hauteur - 0.36f; int bandes = 9;
            for (int i = 0; i < bandes; i++)
            {
                float a = Mathf.Lerp(y0, y1, i / (float)bandes), b = Mathf.Lerp(y0, y1, (i + 1) / (float)bandes);
                float ra = Mathf.Lerp(0.12f, 0.105f, i / (float)bandes), rb = Mathf.Lerp(0.12f, 0.105f, (i + 1) / (float)bandes);
                g.Tour(i % 2 == 0 ? 1 : 2, new[] { new Vector2(ra, a), new Vector2(rb, b) }, Matrix4x4.identity, 20, false, false);
            }
            g.Tour(0, new[] { new Vector2(0.105f, y1), new Vector2(0.115f, y1 + 0.03f), new Vector2(0.11f, y1 + 0.06f), new Vector2(0.16f, y1 + 0.2f), new Vector2(0.2f, y1 + 0.28f) }, Matrix4x4.identity, 20, false, false);
            g.Bloc(0, new Vector3(0, hauteur - 0.04f, 0), new Vector3(0.44f, 0.08f, 0.44f), 0.015f, Quaternion.identity);
            g.VersObjet("Colonne", root.transform, $"cafe_colonne_{(int)(hauteur * 100)}", new[] { M.Get("M_SB_Chaux"), M.Get("M_SB_PeintVert"), M.Get("M_SB_PeintRouge") });
            var bc = root.AddComponent<CapsuleCollider>(); bc.radius = 0.17f; bc.height = hauteur; bc.center = new Vector3(0, hauteur / 2, 0);
            return root;
        });

        public static GameObject Traversin(string mat) => PrefabSB.Get($"P_SB_Traversin_{mat.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            g.Tour(0, new[] { new Vector2(0, -0.32f), new Vector2(0.06f, -0.315f), new Vector2(0.085f, -0.29f), new Vector2(0.09f, -0.2f), new Vector2(0.09f, 0.2f), new Vector2(0.085f, 0.29f), new Vector2(0.06f, 0.315f), new Vector2(0, 0.32f) }, Matrix4x4.TRS(new Vector3(0, 0.09f, 0), Quaternion.Euler(0, 0, 90), Vector3.one), 16, false, false);
            foreach (var x in new[] { -0.33f, 0.33f }) g.Sphere(1, new Vector3(x, 0.09f, 0), Vector3.one * 0.022f, 6);
            g.VersObjet("Traversin", root.transform, $"cafe_traversin_{mat}", new[] { M.Get(mat), M.Get("M_Felt_Red") });
            return root;
        });

        /// <summary>Kanoun : brasero de terre cuite aux braises rougeoyantes, bouilloire de cuivre posée dessus, petite lumière chaude.</summary>
        public static GameObject Kanoun() => PrefabSB.Get("P_SB_Kanoun", () =>
        {
            var root = new GameObject();
            PrefabSB.Poser(PrefabSB.Projet("Merchandise/Pottery/P_Earth_brazier_Terracotta_Dark"), root.transform, Vector3.zero);
            var g = new GeoSB(2);
            for (int i = 0; i < 9; i++) { float a = i * 2.3f, r = 0.03f + (i % 3) * 0.025f; g.Sphere(0, new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r), new Vector3(0.028f, 0.018f, 0.024f), 6); }
            g.Tour(1, new[] { new Vector2(0.05f, 0), new Vector2(0.075f, 0.03f), new Vector2(0.08f, 0.08f), new Vector2(0.05f, 0.13f), new Vector2(0.03f, 0.14f), new Vector2(0, 0.145f) }, Matrix4x4.Translate(new Vector3(0, 0.215f, 0)), 24, true, false);
            g.Tore(1, 0.06f, 0.004f, Matrix4x4.TRS(new Vector3(0, 0.38f, 0), Quaternion.Euler(0, 90, 0), Vector3.one), 16, 4, 180f);
            g.Barre(1, new Vector3(0.07f, 0.29f, 0), new Vector3(0.13f, 0.33f, 0), 0.008f, 6);
            g.VersObjet("Braises", root.transform, "cafe_kanoun", new[] { M.Get("M_SB_Braise"), M.Get("M_Copper") });
            var l = new GameObject("Lueur").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, 0.3f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.2f); l.intensity = 0.6f; l.range = 1.6f; l.shadows = LightShadows.None;
            return root;
        });

        /// <summary>Étagère murale de verres retournés et de petites tasses (pivot = mur, face vers -Z).</summary>
        public static GameObject EtagereVerres() => PrefabSB.Get("P_SB_EtagereVerres", () =>
        {
            var root = new GameObject();
            var bois = new GeoSB(1); var verres = new GeoSB(1); var tasses = new GeoSB(1);
            for (int r = 0; r < 2; r++)
            {
                float y = r * 0.32f;
                bois.Bloc(0, new Vector3(0, y, -0.1f), new Vector3(1.0f, 0.03f, 0.2f), 0.005f, Quaternion.identity);
                foreach (var x in new[] { -0.4f, 0.4f }) bois.Bloc(0, new Vector3(x, y - 0.07f, -0.04f), new Vector3(0.03f, 0.12f, 0.06f), 0.004f, Quaternion.identity);
                for (int i = 0; i < 10; i++)
                {
                    float x = -0.43f + i * 0.095f;
                    if (r == 0) verres.Tour(0, new[] { new Vector2(0.024f, 0), new Vector2(0.021f, 0.02f), new Vector2(0.019f, 0.05f), new Vector2(0.022f, 0.066f), new Vector2(0.02f, 0.07f), new Vector2(0, 0.07f) }, Matrix4x4.Translate(new Vector3(x, y + 0.015f, -0.1f)), 14, false, false);
                    else if (i % 2 == 0) tasses.Tour(0, new[] { new Vector2(0.02f, 0), new Vector2(0.018f, 0.02f), new Vector2(0.012f, 0.04f), new Vector2(0, 0.04f) }, Matrix4x4.Translate(new Vector3(x, y + 0.015f, -0.1f)), 14, false, false);
                }
            }
            bois.VersObjet("Planches", root.transform, "cafe_etagere_bois", new[] { M.Get("M_SB_BoisOlivierFonce") });
            verres.VersObjet("Verres", root.transform, "cafe_etagere_verres", new[] { M.Get("M_SB_Verre") }, false, false);
            tasses.VersObjet("Tasses", root.transform, "cafe_etagere_tasses", new[] { M.Get("M_Glaze_White") });
            return root;
        });

        // ================================================================== panorama
        /// <summary>Goéland (envergure 1,2 m) : corps, tête, bec jaune, deux ailes sur pivots séparés (battements).</summary>
        public static GameObject Goeland() => PrefabSB.Get("P_SB_Goeland", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(3);
            g.Sphere(0, Vector3.zero, new Vector3(0.07f, 0.065f, 0.22f), 10);
            g.Sphere(0, new Vector3(0, 0.03f, 0.2f), Vector3.one * 0.05f, 8);
            g.Tour(1, new[] { new Vector2(0.012f, 0), new Vector2(0, 0.05f) }, Matrix4x4.TRS(new Vector3(0, 0.025f, 0.24f), Quaternion.Euler(90, 0, 0), Vector3.one), 6, true, false);
            g.Prisme(2, new List<Vector2> { new(-0.05f, 0), new(0.05f, 0), new(0.07f, 0.1f), new(-0.07f, 0.1f) }, -0.005f, 0.005f, Matrix4x4.TRS(new Vector3(0, 0, -0.2f), Quaternion.Euler(-90, 0, 0), Vector3.one), true, true, true);
            g.VersObjet("Corps", root.transform, "goeland_corps", new[] { M.Get("M_SB_GoelandBlanc"), M.Get("M_SB_PlumeJaune"), M.Get("M_SB_GoelandGris") });
            foreach (var (nom, sx) in new[] { ("AileGauche", -1f), ("AileDroite", 1f) })
            {
                var pivot = new GameObject(nom).transform; pivot.SetParent(root.transform, false); pivot.localPosition = new Vector3(sx * 0.05f, 0.02f, 0.02f);
                var a = new GeoSB(2);
                a.Prisme(0, new List<Vector2> { new(0, -0.08f), new(sx * 0.32f, -0.07f), new(sx * 0.32f, 0.06f), new(0, 0.1f) }, -0.006f, 0.006f, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), true, true, true);
                a.Prisme(1, new List<Vector2> { new(sx * 0.32f, -0.06f), new(sx * 0.58f, -0.02f), new(sx * 0.58f, 0.02f), new(sx * 0.32f, 0.05f) }, -0.005f, 0.005f, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), true, true, true);
                a.VersObjet(nom, pivot, $"goeland_{nom}", new[] { M.Get("M_SB_GoelandGris"), M.Get("M_SB_PlumeAile") });
            }
            return root;
        });

        /// <summary>Arbres du coteau : 0 = pin parasol, 1 = cyprès, 2 = palmier, 3 = olivier. Pivot = pied.</summary>
        public static GameObject Arbre(int sorte) => PrefabSB.Get($"P_SB_Arbre_{sorte}", () =>
        {
            var root = new GameObject();
            var g = new GeoSB(2);
            switch (sorte)
            {
                case 0:
                {
                    // pin parasol : tronc incliné, deux charpentières, houppier plat fait de touffes
                    g.Tige(1, new[] { Vector3.zero, new Vector3(0.3f, 3f, 0.1f), new Vector3(0.5f, 5.4f, 0.2f) }, 0.22f, 7);
                    g.Tige(1, new[] { new Vector3(0.5f, 5.4f, 0.2f), new Vector3(1.8f, 6.0f, 0.6f) }, 0.12f, 6);
                    g.Tige(1, new[] { new Vector3(0.5f, 5.4f, 0.2f), new Vector3(-1.2f, 5.9f, -0.5f) }, 0.12f, 6);
                    var rp = new System.Random(5);
                    for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 0.4f + (i % 4) * 0.75f; g.SphereOrientee(0, new Vector3(0.4f + Mathf.Cos(a) * r, 6.1f + (float)rp.NextDouble() * 0.5f, 0.2f + Mathf.Sin(a) * r), new Vector3(1.1f, 0.5f, 1.0f), Quaternion.Euler(0, i * 37f, 0), 8); }
                    break;
                }
                case 1:
                    g.Barre(1, Vector3.zero, new Vector3(0, 1f, 0), 0.15f, 6);
                    g.Tour(0, new[] { new Vector2(0, 0.5f), new Vector2(0.75f, 1.5f), new Vector2(0.8f, 3.5f), new Vector2(0.55f, 6f), new Vector2(0.2f, 7.6f), new Vector2(0, 8.1f) }, Matrix4x4.identity, 10, false, false);
                    break;
                case 2:
                    g.Tige(1, new[] { Vector3.zero, new Vector3(0.2f, 3f, 0), new Vector3(0.55f, 6.5f, 0) }, 0.2f, 8);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 40f;
                        var q = Quaternion.Euler(0, a, 0);
                        Vector3 base0 = new Vector3(0.55f, 6.5f, 0);
                        // palme arquée : ellipsoïde allongé, incliné vers le bas
                        g.SphereOrientee(0, base0 + q * new Vector3(1.3f, -0.4f, 0), new Vector3(1.6f, 0.07f, 0.3f), q * Quaternion.Euler(0, 0, -22f - (i % 3) * 8f), 6);
                    }
                    break;
                default:
                {
                    // olivier : tronc noueux qui se divise, feuillage gris-vert léger fait de petites touffes
                    g.Tige(1, new[] { Vector3.zero, new Vector3(0.15f, 0.6f, 0.1f), new Vector3(0.05f, 1.2f, 0.2f) }, 0.2f, 7);
                    foreach (var d in new[] { new Vector3(0.8f, 2.1f, 0.3f), new Vector3(-0.7f, 2.0f, 0.5f), new Vector3(0.1f, 2.3f, -0.7f) }) g.Tige(1, new[] { new Vector3(0.05f, 1.2f, 0.2f), d }, 0.09f, 6);
                    var ro = new System.Random(9);
                    for (int i = 0; i < 16; i++) { float a = i * 2.4f, r = 0.3f + (i % 4) * 0.4f; g.SphereOrientee(0, new Vector3(Mathf.Cos(a) * r, 2.1f + (float)ro.NextDouble() * 0.9f, Mathf.Sin(a) * r), new Vector3(0.55f, 0.38f, 0.5f), Quaternion.Euler(0, i * 41f, 0), 7); }
                    break;
                }
            }
            g.VersObjet("Arbre", root.transform, $"arbre_{sorte}", new[] { M.Get(sorte == 3 ? "M_SB_FeuillageOlivier" : sorte == 2 ? "M_SB_Palme" : "M_SB_PinVert"), M.Get("M_SB_Tronc") }, false, true);
            return root;
        });
    }
}

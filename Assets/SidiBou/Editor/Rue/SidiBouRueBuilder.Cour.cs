using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;
using P = PortesDeTunisie.SidiBou.EditorTools.PrefabSB;
using A = PortesDeTunisie.SidiBou.EditorTools.ArchiSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// ÉTAPE 2 — LA COUR DES ARTISANS, L'ATELIER DU CAGIER ET L'ESCALIER FLEURI.
    /// Au fond de l'impasse de la première rue, un passage couvert (linteau d'olivier, vantaux bleus ouverts) mène à
    /// une petite cour carrée, calme, qui n'est pas un souk : quelques maisons, l'atelier du cagier en point focal
    /// (au nord, au soleil), un banc, une rosace de galets. Au nord-est, un escalier fleuri monte entre deux maisons ;
    /// la maison de droite est basse : la mer se devine par-dessus son acrotère à mesure qu'on monte, puis s'ouvre en
    /// grand sur la terrasse du Manar (le nom ancien de la colline, Jebel el-Manar).
    ///   passage  x 5 → 7,5 ; z 25 → 26,6           cour  x 7,5 → 16,5 ; z 20 → 31,5 (niveau 1,7)
    ///   escalier x 12,3 → 14,7 ; z 31,5 → 39,8 (deux volées, palier à z 35 → 36,4) ; terrasse x 12,3 → 21 ; z 39,8 → 44,5 (niveau 5,5)
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        const float XP0 = 5f, XP1 = 7.5f, ZP0 = 25.0f, ZP1 = 26.6f;
        const float XC0 = 7.5f, XC1 = 16.5f, ZC0 = 20f, ZC1 = 31.5f;
        const float XS0 = 12.3f, XS1 = 14.7f, ZS0 = 31.5f, ZPal0 = 35.0f, ZPal1 = 36.4f, ZS1 = 39.8f;
        const float YPal = YC + 1.87f, YD = YC + 3.8f;
        const float XM1 = 21f, ZM1 = 44.5f;
        const float YFond = -14f;   // pied des murs vus de loin (la pente descend vers la mer)

        /// <summary>Retire les drapeaux « statique » d'un objet et de ses enfants (objets animés : oiseaux, cages qui bougent, feuillages, personnages).</summary>
        static void NonStatique(GameObject go)
        {
            if (go == null) return;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        static GameObject Vent(GameObject go, float amplitude, float vitesse = 0.8f)
        {
            if (go == null) return null;
            NonStatique(go);
            var b = go.AddComponent<BalancementVent>(); b.amplitude = amplitude; b.vitesse = vitesse;
            return go;
        }

        // ==================================================================== le passage vers la cour
        static void Passage()
        {
            var f = FacadeLibre("Passage_VersLaCour", new Vector3(XP0, YC, (ZP0 + ZP1) / 2), Vector3.right, ZFin - ZEsc2Fin);
            var baie = A.Ouverture.Rect(0, 0, ZP1 - ZP0, 2.45f, XP1 - XP0);
            Batir(f, "passage", new List<A.Ouverture> { baie }, new OptionsMur { H = 5.6f, chaux = "M_SB_ChauxChaude", collision = false });
            // piédroits de pierre et gros linteau d'olivier, abouts de solives
            var cadre = new GeoSB(2);
            foreach (var sx in new[] { -1f, 1f }) cadre.Bloc(1, new Vector3(sx * (baie.largeur / 2 + 0.1f), baie.naissance / 2, -0.03f), new Vector3(0.2f, baie.naissance, 0.09f), 0.015f, Quaternion.identity);
            cadre.Bloc(0, new Vector3(0, baie.naissance + 0.12f, -0.05f), new Vector3(baie.largeur + 0.7f, 0.24f, 0.14f), 0.025f, Quaternion.Euler(0, 0, 0.7f));
            for (int i = 0; i < 3; i++) cadre.Bloc(0, new Vector3(-0.45f + i * 0.45f, baie.naissance + 0.42f, -0.07f), new Vector3(0.12f, 0.12f, 0.16f), 0.02f, Quaternion.identity);
            cadre.VersObjet("Encadrement", f.t, "passage_cadre", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_PierreGrise") });
            var t = Groupe("Passage_Interieur", _env);
            Dalle(t, "Paves_Passage", XP0, XP1, ZP0, ZP1, YC);
            var seuil = new GeoSB(1);
            seuil.Bloc(0, new Vector3(XP0 + 0.12f, YC + 0.035f, (ZP0 + ZP1) / 2), new Vector3(0.3f, 0.07f, ZP1 - ZP0 + 0.1f), 0.02f, Quaternion.identity);
            seuil.VersObjet("Seuil", t, "passage_seuil", new[] { M.Get("M_SB_PierreMarche") });
            // plafond de rondins et de nattes (la sqifa des maisons villageoises)
            var plafond = new GeoSB(2);
            for (float x = XP0 + 0.3f; x < XP1 - 0.1f; x += 0.36f) plafond.Barre(0, new Vector3(x, YC + 2.38f, ZP0), new Vector3(x, YC + 2.38f, ZP1), 0.055f, 7);
            plafond.Poly(1, new[] { new Vector3(XP0 + 0.15f, YC + 2.44f, ZP0), new Vector3(XP1, YC + 2.44f, ZP0), new Vector3(XP1, YC + 2.44f, ZP1), new Vector3(XP0 + 0.15f, YC + 2.44f, ZP1) }, Vector3.down);
            plafond.VersObjet("Plafond", t, "passage_plafond", new[] { M.Get("M_SB_BoisSombre"), M.Get("M_SB_Natte") });
            P.Poser(P.Projet("Lighting/P_Lantern_0.3"), t, new Vector3(6.4f, YC + 2.33f, (ZP0 + ZP1) / 2), null, 1f, "Lanterne_Passage");
            // les deux vantaux du portail, ouverts et rabattus contre les murs du passage
            var d = new PorteSB { Id = "Portail", Largeur = 0.8f, Naissance = 2.38f, Cintree = false, Vantail = "M_SB_BleuPorte", Motif = MotifClous.Panneaux, DeuxAnneaux = false, RayonClou = 0.015f };
            foreach (var (z, yaw) in new[] { (ZP0 + 0.012f, 180f), (ZP1 - 0.012f, 0f) })
            {
                var v = PortesSB.Vantail(d, $"portail_vantail_{(int)yaw}");
                v.transform.SetParent(t, false);
                v.transform.localPosition = new Vector3(XP0 + 0.3f + 0.4f, YC + 0.04f, z);
                v.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                PortesSB.Ferrures(d, v.transform);
            }
            // masses de part et d'autre (collisions)
            Bloqueur("Masse_Sud", t, new Vector3((XP0 + XP1) / 2, YC + 2f, ZP0 - 0.2f), new Vector3(XP1 - XP0, 4f, 0.4f));
            Bloqueur("Masse_Nord", t, new Vector3((XP0 + XP1) / 2, YC + 2f, ZP1 + 0.2f), new Vector3(XP1 - XP0, 4f, 0.4f));
            Reperes["Passage"] = f.t;
        }

        // ==================================================================== la cour
        static void Cour()
        {
            var t = Groupe("Cour_DesArtisans", _env);
            Dalle(t, "Paves_Cour", XC0, XC1, ZC0, ZC1, YC);
            Rosace(t, new Vector3(12.0f, YC, 25.4f));
            var contact = new GeoSB(1);
            void Bande(Vector3 a, Vector3 b, Vector3 dedans)
            {
                Vector3 dd = dedans.normalized; float l = Vector3.Distance(a, b);
                contact.Poly(0, new[] { a + Vector3.up * 0.012f - dd * 0.05f, b + Vector3.up * 0.012f - dd * 0.05f, b + Vector3.up * 0.012f + dd * 0.5f, a + Vector3.up * 0.012f + dd * 0.5f }, Vector3.up,
                    new[] { new Vector2(0, 0), new Vector2(l * 0.5f, 0), new Vector2(l * 0.5f, 1), new Vector2(0, 1) });
            }
            Bande(new Vector3(XC0, YC, ZC0), new Vector3(XC0, YC, ZP0), Vector3.right);
            Bande(new Vector3(XC0, YC, ZP1), new Vector3(XC0, YC, ZC1), Vector3.right);
            Bande(new Vector3(XC1, YC, ZC0), new Vector3(XC1, YC, ZC1), Vector3.left);
            Bande(new Vector3(XC0, YC, ZC0), new Vector3(XC1, YC, ZC0), Vector3.forward);
            Bande(new Vector3(XC0, YC, ZC1), new Vector3(XS0, YC, ZC1), Vector3.back);
            var gc = contact.VersObjet("ContactSol", t, "cour_contact", new[] { M.Get("M_GroundGrime") }, false, false);
            GameObjectUtility.SetStaticEditorFlags(gc, StaticEditorFlags.BatchingStatic);

            // ---- ouest, au sud du passage : petite maison, fenêtre grillée, jasmin
            var w1 = FacadeLibre("Cour_MaisonOuest", new Vector3(XC0, YC, (ZC0 + ZP0) / 2), Vector3.left, ZP0 - ZC0);
            float L1(float z) => z - (ZC0 + ZP0) / 2;
            Batir(w1, "cour_w1", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Grille, L1(21.8f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Petite, L1(23.9f), 3.0f) },
                new OptionsMur { H = 4.8f, chaux = "M_SB_ChauxBleutee", prof = 2.5f, angleD = true });
            Fen(w1, A.TypeFenetre.Grille, L1(21.8f), 1.0f, "cour_w1_g");
            Fen(w1, A.TypeFenetre.Petite, L1(23.9f), 3.0f, "cour_w1_p");
            Vent(P.Poser(P.Projet("Plants/P_Climber_Jasmine_1.8x3.6_327"), w1.t, new Vector3(L1(24.1f), 0, -0.02f), null, 1.05f, "Jasmin_Ouest"), 1.2f);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.1_Terracotta"), w1.t, new Vector3(L1(24.1f), 0, -0.3f), null, 0.85f);
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_0.9_Terracotta"), w1.t, new Vector3(L1(20.6f), 0, -0.32f), new Vector3(0, 60, 0), 0.8f);

            // ---- ouest, au nord du passage : étagère de bois d'olivier, tissage, grande jarre
            var w2 = FacadeLibre("Cour_MurOuest", new Vector3(XC0, YC, (ZP1 + ZC1) / 2), Vector3.left, ZC1 - ZP1);
            float L2(float z) => z - (ZP1 + ZC1) / 2;
            Batir(w2, "cour_w2", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Volets, L2(29.6f), 3.0f), A.OuvertureFenetre(A.TypeFenetre.Lucarne, L2(30.9f), 1.75f) },
                new OptionsMur { H = 5.4f, chaux = "M_SB_Chaux", prof = 2.5f, angleG = true });
            Fen(w2, A.TypeFenetre.Volets, L2(29.6f), 3.0f, "cour_w2_v");
            Fen(w2, A.TypeFenetre.Lucarne, L2(30.9f), 1.75f, "cour_w2_l");
            P.Poser(P.Projet("Shops/P_Shelf_1.60x0.25"), w2.t, new Vector3(L2(29.3f), 1.3f, 0f), null, 1f, "Etagere_Olivier");
            P.Poser(ObjetsSB.Mortier(), w2.t, new Vector3(L2(28.75f), 1.3f, -0.13f), new Vector3(0, 20, 0));
            P.Poser(P.Projet("Merchandise/Wood/P_WoodBowl"), w2.t, new Vector3(L2(29.15f), 1.3f, -0.13f), null, 0.95f);
            var planche = P.Poser(ObjetsSB.PlancheOlivier(0), w2.t, new Vector3(L2(29.65f), 1.31f, -0.04f), null);
            if (planche) planche.transform.localRotation = Quaternion.Euler(-78, 0, 0);
            P.Poser(ObjetsSB.Plateau(0.13f), w2.t, new Vector3(L2(29.95f), 1.3f, -0.12f), null);
            Vent(P.Poser(P.Projet("Merchandise/Textiles/P_Hanging_Mergoum_Red_0.6x0.9"), w2.t, new Vector3(L2(27.7f), 2.25f, -0.07f), null, 1f, "Tissage"), 1.5f, 0.6f);
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta"), w2.t, new Vector3(L2(31.0f), 0, -0.4f), new Vector3(0, 70, 0), 0.95f, "Jarre");
            P.Poser(ObjetsSB.LanterneMurale(), w2.t, new Vector3(L2(27.05f), 2.65f, 0), null, 1f, "Lanterne_Cour");

            // ---- est : la maison aux bougainvilliers (porte bleue, grand bougainvillier)
            var e1 = FacadeLibre("Cour_MaisonAuxBougainvilliers", new Vector3(XC1, YC, (ZC0 + 25.5f) / 2), Vector3.right, 25.5f - ZC0);
            float E1(float z) => (ZC0 + 25.5f) / 2 - z;
            var porte = new PorteSB { Id = "Ward", Largeur = 1.15f, Naissance = 2.1f, Outre = 0.12f, Cadre = CadrePorte.Chaux, Motif = MotifClous.Grande, Khoukha = false, DeuxAnneaux = true, Tableau = 0.32f, RayonClou = 0.015f };
            Batir(e1, "cour_e1", new List<A.Ouverture> { porte.Ouverture(E1(23.7f)), A.OuvertureFenetre(A.TypeFenetre.Volets, E1(23.7f), 3.3f), A.OuvertureFenetre(A.TypeFenetre.Grille, E1(21.3f), 1.0f) },
                new OptionsMur { H = 6.3f, chaux = "M_SB_ChauxChaude", y0 = YFond - YC, dos = true, gargouilles = new[] { E1(21.0f) } });
            var pw = PortesSB.Construire(e1.t, porte); pw.transform.localPosition = new Vector3(E1(23.7f), 0, 0); Reperes["PorteWard"] = pw.transform;
            Fen(e1, A.TypeFenetre.Volets, E1(23.7f), 3.3f, "cour_e1_v");
            Fen(e1, A.TypeFenetre.Grille, E1(21.3f), 1.0f, "cour_e1_g");
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_327"), e1.t, new Vector3(E1(25.0f), 0, -0.02f), null, 1.75f, "GrandBougainvillier"), 0.8f, 0.5f);
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_7"), e1.t, new Vector3(E1(24.7f), 0.6f, -0.05f), new Vector3(0, 0, 8), 1.45f, "GrandBougainvillier_2"), 1f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_3.0_99"), e1.t, new Vector3(E1(23.9f), 6.25f, -0.1f), null, 1.1f, "Bougainvillier_Acrotere"), 1.5f, 0.7f);
            var bac = new GeoSB(1);
            bac.Bloc(0, new Vector3(E1(24.95f), 0.25f, -0.3f), new Vector3(0.75f, 0.5f, 0.55f), 0.07f, Quaternion.identity);
            bac.VersObjet("Bac", e1.t, "cour_e1_bac", new[] { M.Get("M_SB_ChauxChaude") }, true);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.2_Glaze_Green"), e1.t, new Vector3(E1(22.75f), 0, -0.36f), new Vector3(0, 30, 0), 0.85f);

            // ---- est : la maison du banc (le voisin assis, le thé)
            var e2 = FacadeLibre("Cour_MaisonDuBanc", new Vector3(XC1, YC, (25.5f + ZC1) / 2), Vector3.right, ZC1 - 25.5f);
            float E2(float z) => (25.5f + ZC1) / 2 - z;
            Batir(e2, "cour_e2", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Grille, E2(27.0f), 1.05f), A.OuvertureFenetre(A.TypeFenetre.Petite, E2(30.2f), 3.1f) },
                new OptionsMur { H = 5.0f, chaux = "M_SB_ChauxBleutee", y0 = YFond - YC, dos = true });
            Fen(e2, A.TypeFenetre.Grille, E2(27.0f), 1.05f, "cour_e2_g");
            Fen(e2, A.TypeFenetre.Petite, E2(30.2f), 3.1f, "cour_e2_p");
            P.Poser(AtelierSB.BancBois(1.7f), e2.t, new Vector3(E2(29.3f), 0, -0.02f), null, 1f, "Banc");
            var voisin = PersonnageAssis(e2.t, "PNJ_LeVoisin", new Vector3(E2(29.0f), 0.46f, -0.24f));
            P.Poser(P.Projet("Merchandise/Wood/P_LowTable"), e2.t, new Vector3(E2(29.6f), 0, -0.85f), null, 1f, "TableBasse");
            P.Poser(P.Projet("Merchandise/Copper/P_BrassTray_0.20"), e2.t, new Vector3(E2(29.6f), 0.3f, -0.85f), null, 1f);
            P.Poser(P.Projet("Props/P_Jug_Brass"), e2.t, new Vector3(E2(29.55f), 0.31f, -0.83f), new Vector3(0, 70, 0), 0.7f);
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_1.0_Terracotta"), e2.t, new Vector3(E2(30.9f), 0, -0.34f), null, 0.85f);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), e2.t, new Vector3(E2(27.9f), 0, -0.3f), new Vector3(0, 120, 0), 0.7f);

            // ---- sud : petite maison, niche à carreaux et assiettes peintes (le seul étalage de la cour)
            var s1 = FacadeLibre("Cour_MaisonSud", new Vector3((4.5f + 11.5f) / 2, YC, ZC0), Vector3.back, 11.5f - 4.5f);   // prolongée sous la maison ouest : pas de vide vu depuis la terrasse de la rue
            float S1(float x) => (4.5f + 11.5f) / 2 - x;
            var niche = A.Ouverture.Arc(S1(9.6f), 0.95f, 0.85f, 0.95f, 0.12f, 0.3f);
            Batir(s1, "cour_s1", new List<A.Ouverture> { niche, A.OuvertureFenetre(A.TypeFenetre.Petite, S1(8.2f), 3.0f) },
                new OptionsMur { H = 4.6f, chaux = "M_SB_Chaux", y0 = YFond - YC, dos = true });
            Fen(s1, A.TypeFenetre.Petite, S1(8.2f), 3.0f, "cour_s1_p");
            var fn = new GeoSB(1);
            fn.Prisme(0, GeoSB.ContourArc(0.85f, 0.95f, 0.12f, 18), 0.29f, 0.3f, Matrix4x4.Translate(new Vector3(niche.cx, niche.bas, 0)), true, false, false, new Vector2(0, 0.5f));
            fn.VersObjet("FondDeNiche", s1.t, "cour_niche_fond", new[] { M.Get("M_Tile_Star") });
            P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_vase_B"), s1.t, new Vector3(niche.cx - 0.18f, niche.bas, 0.15f), null, 0.85f);
            P.Poser(P.Projet("Merchandise/Ceramics/P_Glazed_albarello_Turquoise"), s1.t, new Vector3(niche.cx + 0.2f, niche.bas, 0.16f), new Vector3(0, 40, 0), 0.75f);
            var ass = Groupe("Assiettes", s1.t);
            string[] dz = { "A", "C", "E", "B", "F", "D", "A" };
            var posA = new[] { (-0.75f, 1.35f, 0.9f), (0.75f, 1.35f, 0.9f), (-0.8f, 1.85f, 0.85f), (0.8f, 1.85f, 0.85f), (0f, 2.45f, 1.3f), (-0.55f, 2.35f, 0.8f), (0.55f, 2.35f, 0.8f) };
            for (int i = 0; i < posA.Length; i++)
            {
                var go = P.Poser(P.Projet($"Merchandise/Ceramics/P_Cer_Plate_{dz[i]}"), ass, new Vector3(niche.cx + posA[i].Item1, posA[i].Item2, -0.035f), null, posA[i].Item3);
                if (go) go.transform.localRotation = Quaternion.Euler(-82f, 0, 0) * Quaternion.Euler(0, i * 51f, 0);
                if (i == 4) Reperes["AssietteMaitresse"] = go != null ? go.transform : null;
            }
            P.Poser(P.Projet("Shops/P_DisplayTable_0.9x0.5x0.34"), s1.t, new Vector3(niche.cx, 0, -0.45f), null, 1f, "Etalage");
            P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_Bowl_B"), s1.t, new Vector3(niche.cx - 0.25f, 0.34f, -0.42f), new Vector3(0, 20, 0), 0.9f);
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_pitcher_Terracotta"), s1.t, new Vector3(niche.cx + 0.05f, 0.34f, -0.38f), new Vector3(0, 200, 0), 0.9f);
            P.Poser(P.Projet("Merchandise/Ceramics/P_Glazed_bowl_Honey"), s1.t, new Vector3(niche.cx + 0.3f, 0.34f, -0.5f), null, 0.85f);
            P.Poser(ObjetsSB.Cuillere(0.28f), s1.t, new Vector3(niche.cx + 0.1f, 0.34f, -0.6f), new Vector3(0, 75, 0));

            // ---- sud-est : maison à volets bleus, tapis mis à aérer, lanterne
            var s2 = FacadeLibre("Cour_MaisonSudEst", new Vector3((11.5f + 19.5f) / 2, YC, ZC0), Vector3.back, 8f);
            float S2(float x) => (11.5f + 19.5f) / 2 - x;
            Batir(s2, "cour_s2", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Volets, S2(14.3f), 2.9f), A.OuvertureFenetre(A.TypeFenetre.Lucarne, S2(12.0f), 3.3f) },
                new OptionsMur { H = 5.5f, chaux = "M_SB_ChauxChaude", y0 = YFond - YC, dos = true, gargouilles = new[] { S2(15.8f) } });
            Fen(s2, A.TypeFenetre.Volets, S2(14.3f), 2.9f, "cour_s2_v");
            Fen(s2, A.TypeFenetre.Lucarne, S2(12.0f), 3.3f, "cour_s2_l");
            Vent(P.Poser(P.Projet("Merchandise/Textiles/P_Hanging_Kilim_Ochre_0.6x1.4"), s2.t, new Vector3(S2(12.85f), 2.35f, -0.07f), null, 1f, "Tapis_AAerer"), 1.4f, 0.55f);
            P.Poser(ObjetsSB.LanterneMurale(), s2.t, new Vector3(S2(15.95f), 2.45f, 0), null, 1f, "Lanterne_SudEst");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.3_Terracotta"), s2.t, new Vector3(S2(16.1f), 0, -0.38f), null, 0.9f);
            P.Poser(P.Projet("Merchandise/Pottery/P_EarthStack_pot_Terracotta_3"), s2.t, new Vector3(S2(11.9f), 0, -0.35f), new Vector3(0, 25, 0), 1f);
            Reperes["Cour"] = t;
        }

        /// <summary>Rosace de galets au centre de la cour : anneau de pierre, seize rayons de galets clairs et sombres, coeur de pierre.</summary>
        static void Rosace(Transform parent, Vector3 c)
        {
            var g = new GeoSB(3);
            float r0 = 0.32f, r1 = 1.32f, r2 = 1.48f, y = c.y + 0.006f;
            Vector3 P(float a, float r) => c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r) + Vector3.up * (y - c.y);
            int n = 16, sub = 4;
            for (int i = 0; i < n; i++)
                for (int k = 0; k < sub; k++)
                {
                    float a0 = (i + k / (float)sub) * Mathf.PI * 2 / n, a1 = (i + (k + 1) / (float)sub) * Mathf.PI * 2 / n;
                    g.Poly(i % 2 == 0 ? 1 : 2, new[] { P(a0, r0), P(a0, r1), P(a1, r1), P(a1, r0) }, Vector3.up);
                    g.Poly(0, new[] { P(a0, r1), P(a0, r2), P(a1, r2), P(a1, r1) }, Vector3.up);
                }
            var coeur = new List<Vector3>(); for (int i = 0; i < 24; i++) coeur.Add(P(i * Mathf.PI * 2 / 24, r0));
            g.Eventail(0, c + Vector3.up * (y - c.y), coeur, Vector3.up);
            // filets de pierre entre les rayons
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; g.Bloc(0, (P(a, r0) + P(a, r1)) / 2 + Vector3.up * 0.002f, new Vector3(0.05f, 0.012f, r1 - r0), 0.004f, Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0)); }
            g.VersObjet("Rosace", parent, "cour_rosace", new[] { M.Get("M_SB_PierreGrise"), M.Get("M_SB_GaletsSombres"), M.Get("M_SB_GaletsClairs") });
        }

        // ==================================================================== l'atelier du cagier (point focal, au nord)
        static void AtelierDuCagier()
        {
            float xc = (XC0 + XS0) / 2;
            var f = FacadeLibre("Atelier_DuCagier", new Vector3(xc, YC, ZC1), Vector3.forward, XS0 - XC0);
            float LX(float x) => x - xc;
            var baie = A.Ouverture.Rect(LX(9.8f), 0, 2.7f, 2.35f, 0.36f);
            Batir(f, "atelier", new List<A.Ouverture> { baie, A.OuvertureFenetre(A.TypeFenetre.Volets, LX(8.7f), 3.35f), A.OuvertureFenetre(A.TypeFenetre.Petite, LX(11.35f), 3.65f) },
                new OptionsMur { H = 5.6f, chaux = "M_SB_Chaux", gargouilles = new[] { LX(11.9f) } });
            Fen(f, A.TypeFenetre.Volets, LX(8.7f), 3.35f, "atelier_v");
            Fen(f, A.TypeFenetre.Petite, LX(11.35f), 3.65f, "atelier_p");
            // linteau d'olivier, piédroits de pierre, planche peinte de l'enseigne
            var cadre = new GeoSB(3);
            foreach (var sx in new[] { -1f, 1f }) cadre.Bloc(1, new Vector3(baie.cx + sx * (baie.largeur / 2 + 0.1f), baie.naissance / 2, -0.035f), new Vector3(0.2f, baie.naissance, 0.09f), 0.015f, Quaternion.identity);
            cadre.Bloc(0, new Vector3(baie.cx, baie.naissance + 0.12f, -0.055f), new Vector3(baie.largeur + 0.65f, 0.24f, 0.15f), 0.025f, Quaternion.Euler(0, 0, -0.5f));
            float ye = baie.naissance + 0.52f;
            cadre.Bloc(0, new Vector3(baie.cx, ye, -0.02f), new Vector3(1.16f, 0.36f, 0.035f), 0.008f, Quaternion.identity);
            cadre.Poly(2, new[] { new Vector3(baie.cx + 0.55f, ye - 0.155f, -0.039f), new Vector3(baie.cx - 0.55f, ye - 0.155f, -0.039f), new Vector3(baie.cx - 0.55f, ye + 0.155f, -0.039f), new Vector3(baie.cx + 0.55f, ye + 0.155f, -0.039f) }, Vector3.back,
                new[] { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) });
            cadre.VersObjet("Encadrement", f.t, "atelier_cadre", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_PierreGrise"), M.Get("M_SB_Enseigne_Cages") });
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_35"), f.t, new Vector3(LX(8.4f), 5.55f, -0.1f), null, 1f, "Bougainvillier_Atelier"), 1.4f, 0.7f);
            P.Poser(ObjetsSB.LanterneMurale(), f.t, new Vector3(LX(12.0f), 2.55f, 0), null, 1f, "Lanterne_Atelier");

            var inter = Interieur(f, "atelier", baie, 3.2f, "M_SB_Tomettes");
            Reperes["Atelier"] = inter;
            float z0 = baie.tableau, zf = z0 + 3.2f;
            // vantaux bleus cloutés ouverts, rabattus contre les murs de l'atelier
            var dv = new PorteSB { Id = "Atelier", Largeur = 1.36f, Naissance = 2.35f, Cintree = false, Vantail = "M_SB_BleuPorte", Motif = MotifClous.Maison, DeuxAnneaux = false, RayonClou = 0.015f };
            foreach (var sx in new[] { -1f, 1f })
            {
                var v = PortesSB.Vantail(dv, $"atelier_vantail_{(sx < 0 ? "g" : "d")}");
                v.transform.SetParent(inter, false);
                v.transform.localPosition = new Vector3(sx * (baie.largeur / 2 - 0.1f), 0.06f, z0 + 0.69f);
                v.transform.localRotation = Quaternion.Euler(0, sx < 0 ? -90f : 90f, 0);
            }
            // l'établi et l'artisan derrière, tourné vers la cour
            P.Poser(AtelierSB.Etabli(), inter, new Vector3(0.25f, 0, 1.75f), null, 1f, "Etabli");
            var artisan = Artisan(inter, "PNJ_AmSalah_LeCagier", new Vector3(0.25f, 0, 2.5f));
            Reperes["Artisan"] = artisan;
            var c2 = P.Poser(AtelierSB.CageStade(2, 0.14f, 0.2f), inter, new Vector3(0.33f, 0.82f, 1.73f), new Vector3(0, 25, 0), 1f, "Cage_EnCours_Stade2");
            P.Poser(AtelierSB.CageStade(0, 0.15f), inter, new Vector3(-0.15f, 0.215f, 1.78f), new Vector3(0, 0, 0), 1f, "Cage_Stade0_Base");
            P.Poser(AtelierSB.CageStade(1, 0.15f, 0.22f), inter, new Vector3(1.45f, 0, 2.35f), new Vector3(0, 40, 0), 1f, "Cage_Stade1_Barreaux");
            P.Poser(AtelierSB.CageStade(2, 0.17f, 0.25f), inter, new Vector3(-1.25f, 0, 2.6f), new Vector3(0, -30, 0), 1f, "Cage_Stade2_Montee");
            // mur du fond : râtelier d'outils, étagères de cages finies
            P.Poser(AtelierSB.Ratelier(), inter, new Vector3(-0.75f, 1.7f, zf - 0.005f), null, 1f, "Ratelier");
            P.Poser(P.Projet("Shops/P_Shelf_1.60x0.25"), inter, new Vector3(0.9f, 1.3f, zf - 0.01f), null, 1f, "Etagere_1");
            P.Poser(P.Projet("Shops/P_Shelf_1.60x0.25"), inter, new Vector3(0.9f, 1.9f, zf - 0.01f), null, 1f, "Etagere_2");
            for (int i = 0; i < 3; i++) P.Poser(ObjetsSB.Cage((ObjetsSB.FormeCage)i, 0.1f, 0.15f, i != 1, 0), inter, new Vector3(0.4f + i * 0.5f, 1.3f, zf - 0.14f), new Vector3(0, i * 50f, 0), 1f);
            for (int i = 0; i < 2; i++) P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Bulbe, 0.11f, 0.16f, i == 0, 0), inter, new Vector3(0.6f + i * 0.6f, 1.9f, zf - 0.14f), new Vector3(0, i * 70f, 0), 1f);
            // cages pendues aux rondins du plafond (hauteurs variées), une avec un oiseau
            var fils = new GeoSB(1);
            float hp = 2.75f - 0.07f;
            foreach (var (x, z, chute, forme, bleu) in new[] { (-0.85f, 1.0f, 0.55f, ObjetsSB.FormeCage.Coupole, false), (0.95f, 0.95f, 0.35f, ObjetsSB.FormeCage.Minaret, true), (-0.35f, 0.75f, 0.2f, ObjetsSB.FormeCage.Bulbe, false) })
            {
                float r = 0.13f, h = 0.2f, hc = ObjetsSB.HauteurCage(forme, r, h);
                fils.Barre(0, new Vector3(x, hp, z0 + z), new Vector3(x, hp - chute, z0 + z), 0.003f, 4);
                var cg = P.Poser(ObjetsSB.Cage(forme, r, h, bleu, 0), inter, new Vector3(x, hp - chute - hc, z0 + z), new Vector3(0, x * 40f, 0), 1f, $"Cage_Plafond_{forme}");
                if (forme == ObjetsSB.FormeCage.Minaret) Oiseaux(cg, r, h, false, 1);
            }
            fils.VersObjet("Fils", inter, "atelier_fils", new[] { M.Get("M_SB_FerNoir") });
            P.Poser(P.Projet("Props/P_Basket_1.1"), inter, new Vector3(-1.5f, 0, 2.05f), null, 1f, "Corbeille_Chutes");
            P.Poser(P.Projet("Props/P_Stool"), inter, new Vector3(-0.6f, 0, 2.7f), new Vector3(0, 20, 0), 1f);

            // ---- devant l'atelier : la potence de bois et ses cages, la grande cage « palais », les cages posées
            var dehors = Groupe("Devant_Atelier", f.t);
            float zp = -1.25f;
            P.Poser(AtelierSB.Potence(3.0f), dehors, new Vector3(baie.cx, 0, zp), null, 1f, "Potence");
            float yb = 2.5f;
            var fils2 = new GeoSB(1);
            foreach (var (x, chute, forme, bleu, r, h, oiseau) in new[]
            {
                (-1.22f, 0.55f, ObjetsSB.FormeCage.Bulbe, true, 0.14f, 0.2f, false),
                (-0.65f, 0.0f, ObjetsSB.FormeCage.Coupole, false, 0.13f, 0.18f, true),
                (0.05f, 0.0f, ObjetsSB.FormeCage.Minaret, true, 0.12f, 0.17f, false),
                (0.7f, 0.0f, ObjetsSB.FormeCage.Coupole, true, 0.12f, 0.17f, false),
                (1.25f, 0.6f, ObjetsSB.FormeCage.Bulbe, false, 0.15f, 0.22f, true),
            })
            {
                float hc = ObjetsSB.HauteurCage(forme, r, h);
                fils2.Barre(0, new Vector3(baie.cx + x, yb, zp), new Vector3(baie.cx + x, yb - chute, zp), 0.003f, 4);
                var pivot = Groupe($"Suspension_{forme}_{x:0.0}", dehors, new Vector3(baie.cx + x, yb - chute, zp));
                var cg = P.Poser(ObjetsSB.Cage(forme, r, h, bleu, 0), pivot, new Vector3(0, -hc, 0), new Vector3(0, x * 70f, 0), 1f, "Cage");
                Vent(pivot.gameObject, 2.2f, 0.9f);
                if (oiseau) Oiseaux(cg, r, h, x > 0, 1);
            }
            fils2.VersObjet("Fils", dehors, "atelier_fils_potence", new[] { M.Get("M_SB_FerNoir") });
            // socle chaulé et la cage palais, avec deux chardonnerets
            var socle = new GeoSB(2);
            socle.Bloc(0, new Vector3(LX(7.98f), 0.3f, -0.45f), new Vector3(0.75f, 0.6f, 0.75f), 0.06f, Quaternion.identity);
            socle.Bloc(1, new Vector3(LX(7.98f), 0.615f, -0.45f), new Vector3(0.8f, 0.03f, 0.8f), 0.01f, Quaternion.identity);
            socle.VersObjet("Socle", dehors, "atelier_socle", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_SB_Tomettes") }, true);
            var palais = P.Poser(AtelierSB.CagePalais(), dehors, new Vector3(LX(7.98f), 0.63f, -0.45f), new Vector3(0, 8, 0), 1f, "Cage_Palais");
            Reperes["CagePalais"] = palais != null ? palais.transform : null;
            if (palais)
            {
                NonStatique(palais);
                var perches = new[] { new Vector3(-0.12f, 0.224f, 0), new Vector3(0.12f, 0.224f, 0), new Vector3(0, 0.336f, -0.12f), new Vector3(0, 0.336f, 0.12f) };
                OiseauDans(palais.transform, true, perches, 0);
                OiseauDans(palais.transform, false, perches, 2);
            }
            P.Poser(P.Projet("Props/P_Stool"), dehors, new Vector3(LX(11.85f), 0, -0.42f), new Vector3(0, -10, 0), 1f, "Tabouret");
            P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Coupole, 0.16f, 0.24f, false, 0), dehors, new Vector3(LX(11.85f), 0.43f, -0.42f), new Vector3(0, 20, 0), 1f, "Cage_Tabouret");
            P.Poser(AtelierSB.CageStade(3, 0.12f, 0.17f), dehors, new Vector3(LX(11.95f), 0, -0.95f), new Vector3(0, 60, 0), 1f, "Cage_AuSol");
            var am = new GameObject("Ambiance_Atelier"); am.transform.SetParent(dehors, false); am.transform.localPosition = new Vector3(baie.cx, 2f, 0.5f);
        }

        /// <summary>Un oiseau (ou deux) dans une cage ronde : perchoirs aux hauteurs de la cage générée.</summary>
        static void Oiseaux(GameObject cage, float r, float h, bool chardonneret, int nombre)
        {
            if (cage == null) return;
            NonStatique(cage);
            float y0 = 0.055f;
            var perches = new[] { new Vector3(-r * 0.45f, y0 + h * 0.4f + 0.006f, 0), new Vector3(r * 0.45f, y0 + h * 0.4f + 0.006f, 0), new Vector3(0, y0 + h * 0.7f + 0.005f, -r * 0.4f), new Vector3(0, y0 + h * 0.7f + 0.005f, r * 0.4f) };
            for (int i = 0; i < nombre; i++) OiseauDans(cage.transform, chardonneret ^ (i == 1), perches, i * 2);
        }

        static void OiseauDans(Transform cage, bool chardonneret, Vector3[] perches, int depart)
        {
            var o = P.Poser(AtelierSB.Oiseau(chardonneret), cage, perches[depart % perches.Length], null, 1f, chardonneret ? "Chardonneret" : "Canari");
            if (o == null) return;
            NonStatique(o);
            var src = o.AddComponent<AudioSource>();
            src.spatialBlend = 1f; src.minDistance = 1.2f; src.maxDistance = 14f; src.rolloffMode = AudioRolloffMode.Logarithmic; src.playOnAwake = false; src.volume = 0.55f;
            var b = o.AddComponent<OiseauEnCage>();
            var ps = perches.ToList(); for (int i = 0; i < depart; i++) { ps.Add(ps[0]); ps.RemoveAt(0); }
            b.perchoirs = ps.ToArray();
            b.tete = o.transform.Find("Tete"); b.ailes = o.transform.Find("Ailes");
            b.chants = chardonneret
                ? new[] { AudioSB.Charger("SB_Chant_Chardonneret_0"), AudioSB.Charger("SB_Chant_Chardonneret_1") }
                : new[] { AudioSB.Charger("SB_Chant_Canari_0"), AudioSB.Charger("SB_Chant_Canari_1"), AudioSB.Charger("SB_Chant_Canari_2") };
        }

        // ==================================================================== habitants
        /// <summary>
        /// Base des habitants : une instance du personnage du Bey (le préfab n'est pas modifié), dépaquetée, sans
        /// contrôleur ni script de joueur, avec une jebba d'une autre couleur. Retourne la racine.
        /// </summary>
        static GameObject Habitant(Transform parent, string nom, string robe, string ceinture = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Player_Bey.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nom;
            foreach (var c in go.GetComponents<MonoBehaviour>().ToList()) Object.DestroyImmediate(c);
            var cc = go.GetComponent<CharacterController>(); if (cc) Object.DestroyImmediate(cc);
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "MapAndKey" || t.name == "CameraTarget").ToList()) Object.DestroyImmediate(t.gameObject);
            var mRobe = M.Get(robe); var mCeinture = M.Get(ceinture ?? robe);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name == "M_Char_Jebba") mats[i] = mRobe;
                    else if (mats[i] != null && mats[i].name == "M_Kilim_Red") mats[i] = mCeinture;
                r.sharedMaterials = mats;
            }
            NonStatique(go);
            return go;
        }

        /// <summary>Am Salah, le cagier, debout derrière son établi, les mains à l'ouvrage, tablier de cuir.</summary>
        static Transform Artisan(Transform parent, string nom, Vector3 pos)
        {
            var go = Habitant(parent, nom, "M_SB_Robe_Artisan", "M_SB_Tablier");
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var corps = go.transform.Find("Visual/Body");
            var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.28f; cap.height = 1.76f; cap.center = new Vector3(0, 0.88f, 0);
            var src = go.AddComponent<AudioSource>(); src.spatialBlend = 1f; src.minDistance = 1f; src.maxDistance = 10f; src.volume = 0.6f; src.playOnAwake = false;
            var v = go.AddComponent<PersonnageVivant>(); v.activite = PersonnageVivant.Activite.TravailDuFil;
            v.corps = corps; v.tete = corps != null ? corps.Find("Head") : null; v.brasGauche = corps != null ? corps.Find("ArmLeft") : null; v.brasDroit = corps != null ? corps.Find("ArmRight") : null;
            v.bruitsOutil = new[] { AudioSB.Charger("SB_Outil_Pince_0"), AudioSB.Charger("SB_Outil_Pince_1"), AudioSB.Charger("SB_Outil_Pince_2") };
            return go.transform;
        }

        /// <summary>Un voisin assis sur le banc : robe raccourcie, cuisses et jambes ajoutées, pieds posés devant. Pivot = assise.</summary>
        static Transform PersonnageAssis(Transform parent, string nom, Vector3 assise)
        {
            var go = Habitant(parent, nom, "M_SB_Robe_Voisin");
            const float hanche = 0.9f;
            go.transform.localPosition = assise - Vector3.up * hanche; go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var corps = go.transform.Find("Visual/Body");
            if (corps != null)
            {
                var robe = corps.Find("Robe");
                if (robe != null) robe.localScale = new Vector3(1.05f, 0.4f, 1.05f);
                var g = new GeoSB(1);
                g.Bloc(0, new Vector3(0, hanche + 0.06f, 0.2f), new Vector3(0.44f, 0.16f, 0.46f), 0.06f, Quaternion.identity);   // cuisses sous le burnous
                g.Bloc(0, new Vector3(0, hanche * 0.5f + 0.02f, 0.4f), new Vector3(0.4f, hanche - 0.04f, 0.15f), 0.05f, Quaternion.Euler(-4, 0, 0)); // jambes
                NonStatique(g.VersObjet("Jambes", corps, "pnj_assis_jambes", new[] { M.Get("M_SB_Robe_Voisin") }));
                foreach (var n in new[] { "FootLeft", "FootRight" }) { var p = corps.Find(n); if (p) p.localPosition = new Vector3(p.localPosition.x, 0f, 0.46f); }
            }
            var v = go.AddComponent<PersonnageVivant>(); v.activite = PersonnageVivant.Activite.AssisAuRepos;
            v.corps = corps; v.tete = corps != null ? corps.Find("Head") : null; v.brasGauche = corps != null ? corps.Find("ArmLeft") : null; v.brasDroit = corps != null ? corps.Find("ArmRight") : null;
            return go.transform;
        }

        /// <summary>Le chat du quartier, endormi sur le palier (le préfab du chat est instancié et dépaqueté, pas modifié).</summary>
        static void ChatEndormi(Transform parent, Vector3 pos, float cap)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Cat_Qattous.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Chat_Endormi";
            foreach (var c in go.GetComponentsInChildren<Component>(true).Where(c => !(c is Transform || c is MeshFilter || c is MeshRenderer)).ToList()) Object.DestroyImmediate(c);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, cap, 0);
            var corps = go.transform.Find("Body");
            if (corps != null)
            {
                corps.localPosition = new Vector3(0, 0.085f, 0);
                foreach (var n in new[] { "LegFL", "LegFR" }) { var l = corps.Find(n); if (l) l.localRotation = Quaternion.Euler(80, 0, 0); }
                foreach (var n in new[] { "LegBL", "LegBR" }) { var l = corps.Find(n); if (l) l.localRotation = Quaternion.Euler(-70, 0, n == "LegBL" ? -25 : 25); }
                var tete = corps.Find("Head"); if (tete) { tete.localPosition += new Vector3(0, -0.06f, 0.03f); tete.localRotation = Quaternion.Euler(18, -25, 8); }
                var queue = corps.Find("Tail"); if (queue) queue.localRotation = Quaternion.Euler(70, 60, 0);
                var ch = go.AddComponent<ChatAssoupi>(); ch.corps = corps; ch.tete = tete; ch.queue = queue;
            }
            NonStatique(go);
        }

        // ==================================================================== l'escalier fleuri
        static void EscalierFleuri()
        {
            var t = Groupe("Escalier_Fleuri", _env);
            EscalierIrregulier(t, "Volee_1", ZS0, ZPal0, YC, YPal, XS0, XS1, 11, 31);
            Dalle(t, "Palier", XS0, XS1, ZPal0, ZPal1, YPal);
            var nez = new GeoSB(1); nez.Bloc(0, new Vector3((XS0 + XS1) / 2, YPal - 0.01f, ZPal1 - 0.09f), new Vector3(XS1 - XS0 - 0.02f, 0.03f, 0.18f), 0.01f, Quaternion.identity);
            nez.VersObjet("BordurePalier", t, "esc_fleuri_palier_bordure", new[] { M.Get("M_SB_PierreMarche") });
            EscalierIrregulier(t, "Volee_2", ZPal1, ZS1, YPal, YD, XS0, XS1, 11, 47);

            // ---- maison de gauche (haute) : fenêtres à des hauteurs qui suivent l'escalier, porte bleue sur le palier
            float zc = (ZS0 + ZS1) / 2;
            // légèrement en retrait de la façade de l'atelier (son pignon ne doit pas masquer la devanture)
            float zco = (ZS0 + 0.02f + ZS1) / 2;
            var fo = FacadeLibre("Escalier_MaisonOuest", new Vector3(XS0, YC, zco), Vector3.left, ZS1 - ZS0 - 0.02f);
            float LO(float z) => z - zco;
            var pp = new PorteSB { Id = "Palier", Largeur = 0.95f, Naissance = 1.92f, Outre = 0.15f, Vantail = "M_SB_BleuVolet", Cadre = CadrePorte.Chaux, Motif = MotifClous.Panneaux, DeuxAnneaux = false, Tableau = 0.28f, RayonClou = 0.014f };
            var op = pp.Ouverture(LO(35.7f)); op.bas = YPal - YC;
            Batir(fo, "esc_ouest", new List<A.Ouverture> { op, A.OuvertureFenetre(A.TypeFenetre.Petite, LO(32.7f), 2.5f), A.OuvertureFenetre(A.TypeFenetre.Grille, LO(33.9f), 4.3f), A.OuvertureFenetre(A.TypeFenetre.Volets, LO(38.3f), 5.0f) },
                new OptionsMur { H = 7.4f, prof = 0.9f, chaux = "M_SB_Chaux", soubassement = false, gargouilles = new[] { LO(36.8f) } });
            var pg = PortesSB.Construire(fo.t, pp); pg.transform.localPosition = new Vector3(LO(35.7f), YPal - YC, 0); Reperes["PortePalier"] = pg.transform;
            Fen(fo, A.TypeFenetre.Petite, LO(32.7f), 2.5f, "esc_o_p");
            Fen(fo, A.TypeFenetre.Grille, LO(33.9f), 4.3f, "esc_o_g");
            Fen(fo, A.TypeFenetre.Volets, LO(38.3f), 5.0f, "esc_o_v");
            P.Poser(ObjetsSB.LanterneMurale(), fo.t, new Vector3(LO(36.45f), YPal - YC + 2.25f, 0), null, 1f, "Lanterne_Palier");
            // le bougainvillier qui grimpe depuis la cour et couvre le bas de la maison
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_-93"), fo.t, new Vector3(LO(32.1f), 0.1f, -0.02f), null, 1.7f, "Bougainvillier_Escalier"), 0.8f, 0.55f);
            var bac = new GeoSB(1); bac.Bloc(0, new Vector3(XS0 - 0.3f, YC + 0.22f, ZC1 - 0.32f), new Vector3(0.6f, 0.44f, 0.6f), 0.06f, Quaternion.identity);
            bac.VersObjet("Bac_Bougainvillier", t, "esc_bac", new[] { M.Get("M_SB_ChauxChaude") }, true);

            // ---- maison de droite (basse) : la mer apparaîtra par-dessus son acrotère fleuri
            var fe = FacadeLibre("Escalier_MaisonEst", new Vector3(XS1, YC, zc), Vector3.right, ZS1 - ZS0);
            float LE(float z) => zc - z;
            Batir(fe, "esc_est", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Petite, LE(33.0f), 2.1f), A.OuvertureFenetre(A.TypeFenetre.Lucarne, LE(37.6f), 2.75f) },
                new OptionsMur { H = 3.7f, prof = XM1 - XS1, chaux = "M_SB_ChauxChaude", soubassement = false, angleD = true, y0 = YFond - YC, dos = true, bandeau = 3.25f });
            // Garde-corps invisible au-dessus du toit de la maison basse : son toit est presque au niveau du haut de l'escalier
            // et de la terrasse du Manar (10 cm), l'acrotère n'est qu'un décor ; sans lui on montait sur le toit et l'on tombait
            // dans le vide à son extrémité est (constaté par le banc d'essai du déplacement).
            var garde = new GameObject("Garde_ToitEst_Invisible");
            garde.transform.SetParent(t, false);
            garde.transform.position = new Vector3((XS1 + XM1) / 2, YC + 3.7f + 0.6f, (ZS0 + ZS1) / 2);
            garde.AddComponent<BoxCollider>().size = new Vector3(XM1 - XS1, 1.2f, ZS1 - ZS0);
            Fen(fe, A.TypeFenetre.Petite, LE(33.0f), 2.1f, "esc_e_p");
            Fen(fe, A.TypeFenetre.Lucarne, LE(37.6f), 2.75f, "esc_e_l");
            // pots sur l'acrotère, bougainvillier qui déborde : ils encadrent les premiers éclats de mer
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_1.0_Terracotta"), fe.t, new Vector3(LE(36.3f), 3.82f, 0.12f), null, 0.75f, "Pot_Acrotere_1");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), fe.t, new Vector3(LE(38.6f), 3.82f, 0.12f), new Vector3(0, 90, 0), 0.7f, "Pot_Acrotere_2");
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_3"), fe.t, new Vector3(LE(34.6f), 3.75f, -0.08f), null, 0.9f, "Bougainvillier_Acrotere_Est"), 1.6f, 0.7f);
            // petite coupole blanche sur le toit-terrasse (vue depuis la terrasse du Manar)
            var toit = new GeoSB(1);
            // petite coupole sur tambour octogonal (une pièce couverte sur le toit-terrasse)
            toit.Tour(0, new[] { new Vector2(0.95f, 0), new Vector2(0.95f, 0.55f), new Vector2(1.02f, 0.6f), new Vector2(1.02f, 0.68f), new Vector2(0.9f, 0.7f) }, Matrix4x4.Translate(new Vector3(18.4f, YC + 3.7f, 35.2f)), 8, false, true);
            toit.Sphere(0, new Vector3(18.4f, YC + 4.4f, 35.2f), new Vector3(0.9f, 0.75f, 0.9f), 14);
            toit.Tour(0, new[] { new Vector2(0.05f, 0), new Vector2(0.07f, 0.06f), new Vector2(0.03f, 0.2f), new Vector2(0, 0.24f) }, Matrix4x4.Translate(new Vector3(18.4f, YC + 5.12f, 35.2f)), 8, false, false);
            toit.VersObjet("Coupole", t, "esc_coupole", new[] { M.Get("M_SB_Chaux") });
            // angle nord-est de la cour (pignon de la maison basse) : lanterne et jasmin
            var pignon = Groupe("Pignon_NordEst", t, new Vector3(15.6f, YC, ZC1), Quaternion.LookRotation(Vector3.forward));
            P.Poser(ObjetsSB.LanterneMurale(), pignon, new Vector3(0.3f, 2.5f, 0), null, 1f, "Lanterne_Angle");
            Vent(P.Poser(P.Projet("Plants/P_Climber_Jasmine_1.8x3.6_322"), pignon, new Vector3(-0.2f, 0, -0.02f), null, 0.95f, "Jasmin_Angle"), 1.2f);

            // ---- treille : une poutre d'olivier en travers de l'escalier, jasmin qui retombe
            var treille = new GeoSB(1);
            treille.Barre(0, new Vector3(XS0, YC + 3.35f, 33.6f), new Vector3(XS1, YC + 3.35f, 33.6f), 0.07f, 7);
            treille.Barre(0, new Vector3(XS0, YC + 3.05f, 33.6f), new Vector3(XS0, YC + 3.35f, 33.9f), 0.04f, 6);
            treille.VersObjet("Treille", t, "esc_treille", new[] { M.Get("M_SB_BoisOlivierFonce") });

            // ---- pots de terre cuite sur quelques marches (en alternance), jamais au milieu du passage
            var potsT = new[] { "Plants/P_Pot_Jasmine_0.9_Terracotta", "Plants/P_Pot_Bougainvillea_0.9_Terracotta", "Plants/P_Pot_Jasmine_1.0_Glaze_Green" };
            int k = 0;
            foreach (var (volee, marche, droite) in new[] { (1, 1, true), (1, 4, true), (1, 6, false), (1, 8, true), (2, 2, true), (2, 6, true), (2, 9, false) })
            {
                float zz0 = volee == 1 ? ZS0 : ZPal1, zz1 = volee == 1 ? ZPal0 : ZS1, yy0 = volee == 1 ? YC : YPal, yy1 = volee == 1 ? YPal : YD;
                float pz = (zz1 - zz0) / 11f, py = (yy1 - yy0) / 11f;
                var pot = P.Poser(P.Projet(potsT[k++ % 3]), t, new Vector3(droite ? XS1 - 0.24f : XS0 + 0.24f, yy0 + (marche + 1) * py, zz0 + marche * pz + pz * 0.62f), new Vector3(0, k * 70f, 0), 0.6f, $"Pot_Marche_{volee}_{marche}");
                Vent(pot, 1.2f, 0.9f);
            }
            ChatEndormi(t, new Vector3(XS1 - 0.32f, YPal, ZPal0 + 0.75f), -100f);
            // collisions des murs au-dessus des marches (les maisons sont pleines)
            Reperes["Escalier"] = t;
        }

        /// <summary>
        /// Marches irrégulières : giron et hauteur qui varient légèrement d'une marche à l'autre (somme exacte conservée),
        /// nez en trois ou quatre pierres de longueurs inégales, légèrement désaxées et creusées par l'usure au milieu,
        /// rive chaulée côté ouest seulement. Une collision en marches par marche (le personnage monte sans à-coups).
        /// </summary>
        static void EscalierIrregulier(Transform parent, string nom, float z0, float z1, float y0, float y1, float x0, float x1, int n, int graine)
        {
            var rng = new System.Random(graine);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var gz = new float[n]; var gy = new float[n]; float sz = 0, sy = 0;
            for (int i = 0; i < n; i++) { gz[i] = R(0.92f, 1.08f); gy[i] = R(0.94f, 1.06f); sz += gz[i]; sy += gy[i]; }
            for (int i = 0; i < n; i++) { gz[i] *= (z1 - z0) / sz; gy[i] *= (y1 - y0) / sy; }
            var t = Groupe(nom, parent);
            var pierre = new GeoSB(1); var giron = new GeoSB(1); var chaux = new GeoSB(1);
            float za = z0, yb = y0;
            for (int i = 0; i < n; i++)
            {
                float pz = gz[i], py = gy[i], yTop = yb + py;
                float lacet = R(-0.8f, 0.8f);
                // nez de marche en pierres de longueurs inégales
                int nb = rng.NextDouble() < 0.5 ? 3 : 4;
                var coupes = new List<float> { x0 + 0.1f, x1 - 0.02f };
                for (int k = 1; k < nb; k++) coupes.Add(Mathf.Lerp(x0 + 0.1f, x1 - 0.02f, k / (float)nb + R(-0.06f, 0.06f)));
                coupes.Sort();
                float prof = R(0.16f, 0.21f);
                for (int k = 0; k < coupes.Count - 1; k++)
                {
                    float xa = coupes[k], xb = coupes[k + 1], mid = (xa + xb) / 2;
                    float usure = Mathf.Abs(mid - (x0 + x1) / 2) < 0.6f ? R(0.006f, 0.016f) : R(0f, 0.004f);
                    pierre.Bloc(0, new Vector3(mid, yTop - py / 2 - usure / 2 - 0.004f, za + prof / 2), new Vector3(xb - xa - 0.008f, py + 0.008f - usure, prof), R(0.018f, 0.03f), Quaternion.Euler(R(-0.6f, 0.6f), lacet, R(-0.5f, 0.5f)));
                }
                float zg = i == n - 1 ? za + pz : za + pz + 0.06f;
                giron.Bloc(0, new Vector3((x0 + x1) / 2, yTop - py / 2 - 0.02f, za + pz / 2 + 0.03f), new Vector3(x1 - x0, py + 0.02f, pz + 0.06f), 0f, Quaternion.identity);
                giron.Poly(0, new[] { new Vector3(x0, yTop - 0.004f, za + prof), new Vector3(x1, yTop - 0.004f, za + prof), new Vector3(x1, yTop - 0.004f, zg), new Vector3(x0, yTop - 0.004f, zg) }, Vector3.up,
                    new[] { new Vector2(za + prof, x0), new Vector2(za + prof, x1), new Vector2(zg, x1), new Vector2(zg, x0) });
                chaux.Bloc(0, new Vector3(x0 + 0.055f, yTop - py / 2, za + pz / 2), new Vector3(0.11f, py + 0.02f, pz + 0.002f), 0.02f, Quaternion.identity);
                var bc = t.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3((x0 + x1) / 2, (yTop + y0 - 0.6f) / 2, za + pz / 2); bc.size = new Vector3(x1 - x0, yTop - y0 + 0.6f, pz);
                za += pz; yb = yTop;
            }
            pierre.VersObjet("NezDeMarche", t, $"esc_{nom}_pierre", new[] { M.Get("M_SB_PierreMarche") });
            giron.VersObjet("Giron", t, $"esc_{nom}_giron", new[] { M.Get("M_SB_Paves") });
            chaux.VersObjet("Rive", t, $"esc_{nom}_rive", new[] { M.Get("M_SB_ChauxSoubassement") });
        }

        // ==================================================================== la terrasse du Manar : la mer, enfin
        static void TerrasseDuManar()
        {
            var t = Groupe("Terrasse_DuManar", _env);
            Dalle(t, "Paves_Manar", XS0, XM1, ZS1, ZM1, YD);
            // mur ouest (suite de la maison haute) et maison du nord (la porte où le chemin continuera)
            var fo = FacadeLibre("Manar_MurOuest", new Vector3(XS0, YD, (ZS1 + ZM1) / 2), Vector3.left, ZM1 - ZS1);
            Batir(fo, "manar_o", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Lucarne, 0.4f, 1.6f) }, new OptionsMur { H = 3.3f, chaux = "M_SB_ChauxBleutee" });
            Fen(fo, A.TypeFenetre.Lucarne, 0.4f, 1.6f, "manar_o_l");
            float xn = (XS0 + XM1) / 2;
            var fn = FacadeLibre("Manar_MaisonNord", new Vector3(xn, YD, ZM1), Vector3.forward, XM1 - XS0);
            float LN(float x) => x - xn;
            var pm = new PorteSB { Id = "Manar", Largeur = 1.2f, Naissance = 2.15f, Outre = 0.1f, Cadre = CadrePorte.Chaux, Motif = MotifClous.Maison, DeuxAnneaux = true, Tableau = 0.3f, RayonClou = 0.015f };
            // étape 3 : la porte est devenue un passage sous la maison (vers la placette du café)
            Batir(fn, "manar_n", new List<A.Ouverture> { A.Ouverture.Rect(LN(15.0f), 0, 1.5f, 2.45f, 3.0f), A.OuvertureFenetre(A.TypeFenetre.Volets, LN(17.9f), 1.25f) },
                new OptionsMur { H = 4.4f, chaux = "M_SB_Chaux", y0 = YFond - YD, angleD = true, collision = false, gargouilles = new[] { LN(19.6f) } });
            var lm = new GeoSB(2);
            foreach (var sx in new[] { -1f, 1f }) lm.Bloc(1, new Vector3(LN(15.0f) + sx * 0.85f, 1.225f, -0.03f), new Vector3(0.2f, 2.45f, 0.09f), 0.015f, Quaternion.identity);
            lm.Bloc(0, new Vector3(LN(15.0f), 2.57f, -0.05f), new Vector3(2.15f, 0.24f, 0.14f), 0.025f, Quaternion.Euler(0, 0, 0.6f));
            lm.VersObjet("Encadrement_Passage", fn.t, "manar_passage_cadre", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_PierreGrise") });
            var plaf = new GeoSB(1);
            for (float z = ZM1 + 0.25f; z < ZM1 + 2.9f; z += 0.4f) plaf.Barre(0, new Vector3(14.25f, YD + 2.38f, z), new Vector3(15.75f, YD + 2.38f, z), 0.05f, 7);
            plaf.VersObjet("Rondins_Passage", fn.t.parent, "manar_passage_rondins", new[] { M.Get("M_SB_BoisSombre") });
            Dalle(fn.t.parent, "Paves_PassageManar", 14.25f, 15.75f, ZM1, ZM1 + 3f, YD);
            Reperes["PassageManar"] = fn.t;
            Fen(fn, A.TypeFenetre.Volets, LN(17.9f), 1.25f, "manar_n_v");
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_7"), fn.t, new Vector3(LN(20.15f), 0, -0.02f), null, 1.45f, "Bougainvillier_Manar"), 0.9f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_8"), fn.t, new Vector3(LN(19.4f), 4.35f, -0.1f), null, 1f), 1.4f, 0.7f);
            P.Poser(ObjetsSB.Banquette(1.5f), fn.t, new Vector3(LN(13.4f), 0, 0), null, 1f, "Banquette_Manar");
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Kilim_Red"), fn.t, new Vector3(LN(13.1f), 0.42f, -0.24f), null, 0.9f);
            // parapets (est et sud) posés sur le mur de soutènement chaulé qui descend jusqu'à la pente
            var g = new GeoSB(1);
            float ep = 0.32f, hp = 0.85f, hb = 0.45f;   // à l'est, muret bas + rambarde de fer bleu : on voit les toits à travers
            g.Bloc(0, new Vector3(XM1 + ep / 2, (YFond + YD + hb - 0.08f) / 2, (ZS1 + ZM1) / 2), new Vector3(ep, YD + hb - 0.08f - YFond, ZM1 - ZS1 + ep), 0.04f, Quaternion.identity);
            var ram = new GeoSB(1);
            float yr0 = YD + hb - 0.02f, yr1 = YD + 1.02f, xr = XM1 + ep / 2;
            ram.Barre(0, new Vector3(xr, yr1, ZS1 - ep / 2), new Vector3(xr, yr1, ZM1), 0.018f, 6);
            ram.Barre(0, new Vector3(xr, yr0 + 0.06f, ZS1 - ep / 2), new Vector3(xr, yr0 + 0.06f, ZM1), 0.012f, 6);
            for (float z = ZS1 - 0.1f; z < ZM1 - 0.02f; z += 0.12f) ram.Barre(0, new Vector3(xr, yr0, z), new Vector3(xr, yr1, z), 0.008f, 5);
            for (float z = ZS1 + 0.02f; z < ZM1 - 0.1f; z += 0.24f)
            {
                ram.Tore(0, 0.05f, 0.006f, Matrix4x4.TRS(new Vector3(xr, yr1 - 0.11f, z + 0.06f), Quaternion.Euler(0, 90, 0), Vector3.one), 12, 4);
                ram.Tore(0, 0.05f, 0.006f, Matrix4x4.TRS(new Vector3(xr, yr0 + 0.17f, z + 0.06f), Quaternion.Euler(0, 90, 0), Vector3.one), 12, 4);
            }
            ram.VersObjet("Rambarde", t, "manar_rambarde", new[] { M.Get("M_SB_FerBleu") });
            g.Bloc(0, new Vector3((XS1 + XM1) / 2 + ep / 2, YD + (hp - 0.08f) / 2 - 0.2f, ZS1 - ep / 2), new Vector3(XM1 - XS1 + ep, hp - 0.08f + 0.4f, ep), 0.04f, Quaternion.identity);
            g.VersObjet("Parapets", t, "manar_parapets", new[] { M.Get("M_SB_Chaux") }, true);
            var cap = new GeoSB(1);
            var fE = Groupe("Chaperon_Est", t, new Vector3(XM1, YD, (ZS1 + ZM1) / 2), Quaternion.LookRotation(Vector3.right));
            A.Acrotere(cap, 0, -(ZM1 - ZS1) / 2 - ep, (ZM1 - ZS1) / 2, hb - 0.1f, -0.01f, ep + 0.02f);
            cap.VersObjet("Chaperon", fE, "manar_chaperon_e", new[] { M.Get("M_SB_Chaux") });
            var cap2 = new GeoSB(1);
            var fS = Groupe("Chaperon_Sud", t, new Vector3((XS1 + XM1) / 2, YD, ZS1), Quaternion.LookRotation(Vector3.back));
            A.Acrotere(cap2, 0, -(XM1 - XS1) / 2 - ep, (XM1 - XS1) / 2, hp - 0.1f, -0.01f, ep + 0.02f);
            cap2.VersObjet("Chaperon", fS, "manar_chaperon_s", new[] { M.Get("M_SB_Chaux") });
            Bloqueur("Bloqueur_Est", t, new Vector3(XM1 + 0.2f, YD + 1.5f, (ZS1 + ZM1) / 2), new Vector3(0.5f, 3f, ZM1 - ZS1));
            Bloqueur("Bloqueur_Sud", t, new Vector3((XS1 + XM1) / 2, YD + 1.5f, ZS1 - 0.15f), new Vector3(XM1 - XS1, 3f, 0.4f));
            // la grande jarre, les pots sur le chaperon : de beaux premiers plans pour la vue
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta_Pale"), t, new Vector3(XM1 - 0.45f, YD, ZM1 - 0.55f), new Vector3(0, 40, 0), 1f, "Jarre_Manar");
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_1.0_Terracotta"), t, new Vector3(XM1 - 0.35f, YD, ZS1 + 0.45f), null, 0.85f, "Pot_Terrasse_Est");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), t, new Vector3(17.2f, YD + hp - 0.03f, ZS1 - 0.16f), new Vector3(0, 50, 0), 0.7f, "Pot_Parapet_Sud");
            // le vent du large : ambiance sonore 2D douce sur toute la zone, plus présente en haut
            var vent = new GameObject("Ambiance_VentDuLarge"); vent.transform.SetParent(t, false); vent.transform.position = new Vector3(18f, YD + 2f, 42f);
            var sv = vent.AddComponent<AudioSource>(); sv.clip = AudioSB.Charger("SB_Ambiance_Vent"); sv.loop = true; sv.playOnAwake = true; sv.volume = 0.45f; sv.spatialBlend = 0.6f; sv.minDistance = 8f; sv.maxDistance = 60f;
            Reperes["Terrasse_Manar"] = t;
        }

        // ==================================================================== gameplay de la cour
        static DiscoveryData Decouverte(string fichier, string id, string titre, string categorie, string inscription, bool fictive, string recit, string histoire)
        {
            const string dossier = "Assets/SidiBou/Data/Decouvertes";
            MedinaAssetUtil.EnsureFolder(dossier);
            string chemin = $"{dossier}/{fichier}.asset";
            var d = AssetDatabase.LoadAssetAtPath<DiscoveryData>(chemin);
            if (d == null) { d = ScriptableObject.CreateInstance<DiscoveryData>(); AssetDatabase.CreateAsset(d, chemin); }
            d.id = id; d.title = titre; d.category = categorie; d.region = "Sidi Bou Saïd";
            d.inscription = inscription; d.inscriptionIsFictional = fictive; d.narrative = recit; d.historicalNote = histoire;
            EditorUtility.SetDirty(d);
            return d;
        }

        static void CourGameplay(Transform cams, Transform systemes)
        {
            // ---- les systèmes de découverte (journal, interface), comme dans la Médina
            var journal = systemes.gameObject.AddComponent<DiscoveryJournal>();
            var ui = systemes.gameObject.AddComponent<GameUI>();
            ui.theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/UITheme_Medina.asset");
            ui.showControlsHint = true;

            var dCage = Decouverte("DISC_SB_Cages", "sidibou.cages", "Les cages de Sidi Bou Saïd", "Artisanat",
                "« L'oiseau chante mieux dans une cage qui ressemble à une maison. »", true,
                "Am Salah tourne la grande cage vers toi : « Regarde, ya weldi. La coupole du milieu, ce sont les coupoles du village. Les quatre petites, ce sont les minarets. Un oiseau qui vit dans un palais, il chante comme un sultan. »",
                "Les cages rondes à coupole, en bois et en fil de fer peints de blanc et de bleu, sont aujourd'hui l'un des objets les plus associés à Sidi Bou Saïd. En Tunisie, on garde volontiers des oiseaux chanteurs ; le chardonneret, appelé maknine, est particulièrement apprécié pour son chant.\n\nReconstitution : l'ancienneté de cet artisanat au village n'est pas documentée avec précision. Sa présence au XVIIIe siècle est une hypothèse du jeu, et le dicton est inventé.");
            var dArtisan = Decouverte("DISC_SB_Cagier", "sidibou.cagier", "Le travail du cagier", "Savoir-faire",
                "", true,
                "Am Salah ne lève pas les yeux de son ouvrage : « D'abord la base, en bois tourné, percée tout autour. Puis les barreaux, plantés un par un. Le dôme, je le cintre sur ce cylindre de bois, et je ligature chaque croisement. À la fin, les volutes, et la peinture. Une grande cage, c'est une semaine. Une petite, deux jours, si les enfants ne viennent pas me déranger. »",
                "Les étapes montrées dans l'atelier (base percée, barreaux, arceaux cintrés sur un gabarit, ligatures, volutes, peinture) suivent la fabrication traditionnelle telle qu'on peut encore l'observer chez les artisans tunisiens. L'organisation de l'atelier au XVIIIe siècle, les outils exacts et les durées citées sont une reconstitution.");
            var dAssiette = Decouverte("DISC_SB_Assiette", "sidibou.assiette", "L'assiette peinte", "Objet",
                "", false,
                "La voisine a accroché ses plus belles assiettes autour de la niche. « Celle du milieu vient de Tunis, des ateliers de Qallaline. Ma mère l'a reçue pour son mariage. »",
                "Aux XVIIe et XVIIIe siècles, les ateliers de céramique du quartier de Qallaline, à Tunis, produisent des carreaux et de la vaisselle émaillés, aux décors peints en vert, jaune, bleu et brun de manganèse. On en trouve dans les palais comme dans les maisons. Les décors des assiettes de cette cour sont des interprétations dans cet esprit.");
            var dPorte = Decouverte("DISC_SB_Porte", "sidibou.porte", "Les clous de la porte", "Architecture",
                "", false,
                "Sur la porte de la maison aux bougainvilliers, les clous dessinent un arc, des colonnes et une rosace, comme une façade de palais en miniature.",
                "Les clous à grosse tête servaient d'abord à fixer les planches du vantail sur son bâti ; leurs alignements sont devenus décoratifs, en arcs, losanges, rosaces et croissants.\n\nReconstitution : le bleu et le blanc qui font aujourd'hui l'image du village ont été généralisés et protégés au XXe siècle (le baron Rodolphe d'Erlanger, puis un décret de 1915). Au XVIIIe siècle, les portes étaient plus variées : bleues, vertes, ou de bois nu.");
            var dGolfe = Decouverte("DISC_SB_Golfe", "sidibou.golfe", "Le golfe de Tunis", "Paysage",
                "", false,
                "Du haut de l'escalier, d'un coup, toute la mer. Les toits blancs descendent vers l'eau, des barques glissent sous le vent, et la montagne aux deux cornes ferme le golfe à l'horizon.",
                "Sidi Bou Saïd occupe le promontoire du cap Carthage, que l'on appelait Jebel el-Manar, « la montagne du phare ». Le village doit son nom au saint soufi Abou Saïd el-Béji, qui s'y retira au XIIIe siècle. Au sud s'étendent les ruines de Carthage ; à l'horizon, le djebel Bou Kornine (« le père aux deux cornes ») et la presqu'île du cap Bon ferment le golfe de Tunis.");
            journal.catalogue = new List<DiscoveryData> { dCage, dArtisan, dAssiette, dPorte, dGolfe };

            var gcams = Groupe("Decouvertes", cams);
            var rt = Groupe("Decouvertes", _jeu);
            void Interaction(string nom, DiscoveryData d, string invite, Vector3 point, Vector3 ancre, Vector3 cam, Vector3 vise, float fov, float portee, float angle = 80f)
            {
                var c = CamFixe(gcams, "CM_Gros_" + nom, cam, vise, fov, 0);
                var go = Groupe("Decouverte_" + nom, rt, point);
                var a = Groupe("Invite", go); a.position = ancre;
                var di = go.gameObject.AddComponent<DiscoveryInteractable>();
                di.discovery = d; di.promptText = invite; di.promptAnchor = a; di.closeUpCamera = c; di.range = portee; di.maxFacingAngle = angle;
            }
            Vector3 palais = Reperes.TryGetValue("CagePalais", out var tp) && tp != null ? tp.position : new Vector3(8f, YC + 0.63f, 31.05f);
            Interaction("CagePalais", dCage, "Examiner la cage", new Vector3(palais.x + 0.15f, YC, palais.z - 1.05f), palais + Vector3.up * 0.85f,
                palais + new Vector3(0.95f, 0.75f, -1.2f), palais + Vector3.up * 0.38f, 40f, 1.9f);
            Vector3 art = Reperes.TryGetValue("Artisan", out var ta) && ta != null ? ta.position : new Vector3(10.05f, YC, 34f);
            Interaction("Artisan", dArtisan, "Observer le travail du cagier", new Vector3(art.x, YC, ZC1 - 0.35f), art + Vector3.up * 1.95f,
                new Vector3(art.x - 0.85f, YC + 1.55f, ZC1 + 0.75f), new Vector3(art.x + 0.05f, YC + 1.0f, art.z - 0.65f), 46f, 2.2f);
            Vector3 assiette = Reperes.TryGetValue("AssietteMaitresse", out var tas) && tas != null ? tas.position : new Vector3(9.6f, YC + 2.45f, ZC0 + 0.04f);
            Interaction("Assiette", dAssiette, "Regarder l'assiette", new Vector3(assiette.x, YC, ZC0 + 1.25f), assiette + Vector3.up * 0.35f,
                new Vector3(assiette.x + 0.6f, YC + 1.65f, ZC0 + 1.55f), assiette + Vector3.down * 0.35f, 42f, 1.9f);
            Vector3 pw = Reperes.TryGetValue("PorteWard", out var tw) && tw != null ? tw.position : new Vector3(XC1, YC, 23.7f);
            Interaction("PorteBleue", dPorte, "Observer les clous de la porte", new Vector3(XC1 - 1.1f, YC, pw.z), new Vector3(XC1 - 0.1f, YC + 1.95f, pw.z),
                new Vector3(XC1 - 1.45f, YC + 1.45f, pw.z - 0.45f), new Vector3(XC1, YC + 1.35f, pw.z + 0.05f), 36f, 1.9f);
            Interaction("Golfe", dGolfe, "Contempler le golfe", new Vector3(XM1 - 1.0f, YD, 42.1f), new Vector3(XM1 + 0.3f, YD + 1.2f, 42.1f),
                new Vector3(XM1 - 1.6f, YD + 1.75f, 42.6f), new Vector3(70f, YD - 14f, 28f), 56f, 2.4f, 110f);

            // ---- zones de caméra de la cour (cadrages composés, la caméra pivote pour suivre le voyageur)
            var zones = cams.Find("Zones");
            // le passage : la caméra attend dans la cour et regarde le voyageur en sortir
            Zone(zones, "Passage", new Vector3((XP0 + XP1) / 2, YC + 2f, (ZP0 + ZP1) / 2), new Vector3(XP1 - XP0 + 0.3f, 5f, ZP1 - ZP0 + 0.4f), 3, new Vector3(10.9f, YC + 2.6f, 24.9f), new Vector3(6.2f, YC + 1.2f, 25.9f), 54f);
            // la cour : depuis l'angle sud-ouest, en surplomb ; l'atelier au soleil et l'escalier en fond de cadre
            Zone(zones, "Cour", new Vector3((XC0 + XC1) / 2, YC + 2f, 24.85f), new Vector3(XC1 - XC0, 5f, 9.7f), 1, new Vector3(8.15f, YC + 3.7f, 20.55f), new Vector3(12.6f, YC + 1.2f, 30.5f), 58f);
            // devant l'atelier : plan plus serré, l'atelier en trois quarts
            Zone(zones, "Atelier", new Vector3((XC0 + XS0) / 2, YC + 2f, 30.6f), new Vector3(XS0 - XC0, 5f, 1.8f), 2, new Vector3(12.6f, YC + 2.15f, 27.3f), new Vector3(9.4f, YC + 1.4f, 32.2f), 52f);
            // pied de l'escalier : contre-plongée depuis la cour, entre les deux maisons, la treille et les fleurs
            Zone(zones, "EscalierBas", new Vector3((XS0 + XS1) / 2, YC + 2.5f, 33.3f), new Vector3(XS1 - XS0 + 0.4f, 6f, 3.8f), 2, new Vector3(13.2f, YC + 1.45f, 27.6f), new Vector3(13.6f, YPal + 1.8f, 38.5f), 52f);
            // seconde volée : la caméra sur le palier, elle regarde monter ; la mer reste cachée derrière l'acrotère
            Zone(zones, "EscalierHaut", new Vector3((XS0 + XS1) / 2, YPal + 2f, 37.7f), new Vector3(XS1 - XS0 + 0.4f, 6f, 4.6f), 2, new Vector3(12.85f, YPal + 1.75f, 34.1f), new Vector3(13.7f, YD + 1.4f, 43.5f), 54f);
            // la révélation : en haut, la caméra se place derrière le voyageur et s'ouvre sur le golfe
            Zone(zones, "Revelation", new Vector3((XS0 + XM1) / 2, YD + 2f, (ZS1 + ZM1) / 2), new Vector3(XM1 - XS0 + 0.4f, 5f, ZM1 - ZS1 + 0.2f), 3, new Vector3(12.95f, YD + 1.85f, 43.85f), new Vector3(48f, YD - 7f, 33.5f), 62f);

            // ---- plans de contrôle qualité de la cour
            var qc = cams.Find("_QC");
            CamFixe(qc, "QC_20_Cour_DepuisLePassage", new Vector3(7.2f, YC + 1.7f, 25.6f), new Vector3(13f, YC + 1.6f, 29f), 60f, -10);
            CamFixe(qc, "QC_21_Atelier", new Vector3(11.4f, YC + 1.6f, 28.6f), new Vector3(9.6f, YC + 1.4f, 32.4f), 54f, -10);
            CamFixe(qc, "QC_22_Atelier_Etabli", new Vector3(9.55f, YC + 1.6f, 31.9f), new Vector3(10.2f, YC + 0.95f, 33.3f), 50f, -10);
            CamFixe(qc, "QC_23_CagePalais", palais + new Vector3(0.8f, 0.6f, -1.0f), palais + Vector3.up * 0.4f, 42f, -10);
            CamFixe(qc, "QC_24_Escalier", new Vector3(13.4f, YC + 1.5f, 29.6f), new Vector3(13.6f, YPal + 1.4f, 38f), 56f, -10);
            CamFixe(qc, "QC_25_Revelation", new Vector3(14.2f, YD + 1.7f, 41.0f), new Vector3(60f, YD - 9f, 32f), 62f, -10);
            CamFixe(qc, "QC_26_Banc_Voisin", new Vector3(13.6f, YC + 1.5f, 27.4f), new Vector3(XC1, YC + 0.9f, 29.2f), 50f, -10);

            // ---- étapes supplémentaires du parcours de test (les « Interaction » sont réellement déclenchées par le test)
            var route = _jeu.Find("ParcoursDeTest");
            var etapes = new (string, Vector3)[]
            {
                ("Etape_10_LePassage", new Vector3(6.3f, YC, 25.8f)),
                ("Etape_11_LaCour", new Vector3(11.4f, YC, 24.2f)),
                ("Etape_12_Interaction_CagePalais", new Vector3(palais.x + 0.15f, YC, palais.z - 1.05f)),
                ("Etape_13_Interaction_Artisan", new Vector3(art.x, YC, ZC1 - 0.45f)),
                ("Etape_14_Interaction_Assiette", new Vector3(assiette.x, YC, ZC0 + 1.3f)),
                ("Etape_15_Interaction_PorteBleue", new Vector3(XC1 - 1.1f, YC, pw.z)),
                ("Etape_16_PiedDeLEscalier", new Vector3(13.5f, YC, 30.7f)),
                ("Etape_17_LePalier", new Vector3(13.3f, YPal, 35.7f)),
                ("Etape_18_HautDeLEscalier", new Vector3(13.5f, YD, 40.5f)),
                ("Etape_19_Interaction_Golfe", new Vector3(XM1 - 1.0f, YD, 42.1f)),
            };
            foreach (var (n, p) in etapes) Groupe(n, route, p);
            // marqueur de la suite du chemin (la porte de la maison du nord)
            // ambiance : oiseaux lointains sur toute la cour (2D, très doux)
            var amb = new GameObject("Ambiance_OiseauxLointains"); amb.transform.SetParent(_jeu, false); amb.transform.position = new Vector3(12f, YC + 3f, 27f);
            var sa = amb.AddComponent<AudioSource>(); sa.clip = AudioSB.Charger("SB_Ambiance_OiseauxLointains"); sa.loop = true; sa.playOnAwake = true; sa.volume = 0.35f; sa.spatialBlend = 0.4f; sa.minDistance = 10f; sa.maxDistance = 50f;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;
using P = PortesDeTunisie.SidiBou.EditorTools.PrefabSB;
using A = PortesDeTunisie.SidiBou.EditorTools.ArchiSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// ÉTAPE 3 — LE CAFÉ ET LA VIE DU VILLAGE (zone 3), LA TERRASSE PANORAMIQUE ET LE GOLFE (zone 4).
    /// Depuis la terrasse du Manar, un passage sous la maison du nord mène à une placette ; de larges marches de pierre
    /// montent à la terrasse d'un café (inspiré de l'atmosphère du café des Nattes, en reconstitution), où l'on peut entrer.
    /// Une ruelle part vers l'est : à gauche une maison haute, à droite un simple parapet — la mer apparaît par-dessus
    /// les toits, puis la ruelle débouche sur une grande terrasse en surplomb, avec une pointe arrondie au-dessus du vide.
    /// En contrebas : le village qui descend en gradins, les pins et les cyprès, une crique rocheuse aux eaux turquoise
    /// où les barques des pêcheurs sont tirées au sec, le golfe, le Bou Kornine et le cap Bon.
    ///   placette x 12,3 → 21,5 ; z 47,5 → 51,5 (niveau 5,5)        marches du café x 15,5 → 18,5 ; z 51,5 → 53,3
    ///   terrasse du café z 51,5 → 57 (niveau 6,4)                   café (intérieur) x 12,8 → 21 ; z 57,4 → 64
    ///   ruelle panoramique x 21,5 → 27 ; z 54,2 → 56                terrasse panoramique x 27 → 38 ; z 46 → 60,5 + pointe
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        const float YE = YD + 0.9f;
        const float XQ0 = 12.3f, XQ1 = 21.5f, ZQ0 = 47.5f, ZQ1 = 51.5f, ZTC1 = 57f;
        const float XI0 = 12.8f, XI1 = 21.0f, ZI0 = 57.4f, ZI1 = 64.0f, HI = 3.5f;
        const float XR1 = 27f, ZR0 = 54.2f, ZR1 = 56f;
        const float XT1 = 38f, ZT0 = 46f, ZT1 = 60.5f;
        const float YFond2 = -27f;
        static readonly Vector3 CentrePointe = new Vector3(38f, 0, 48.2f);
        const float RPointe = 1.7f;

        /// <summary>Pente du coteau (polygone « Pente » du lointain) : altitude du terrain naturel à l'abscisse x.</summary>
        static float Coteau(float x) => -2f - (x - 3.6f) * (80f / 136.4f);

        static void Personnage(GameObject go, PersonnageVivant.Activite act, float decalage = 0f, AudioClip[] sons = null)
        {
            var corps = go.transform.Find("Visual/Body");
            var v = go.AddComponent<PersonnageVivant>(); v.activite = act; v.decalage = decalage;
            v.corps = corps; v.tete = corps != null ? corps.Find("Head") : null; v.brasGauche = corps != null ? corps.Find("ArmLeft") : null; v.brasDroit = corps != null ? corps.Find("ArmRight") : null;
            if (sons != null)
            {
                var src = go.AddComponent<AudioSource>(); src.spatialBlend = 1f; src.minDistance = 1f; src.maxDistance = 9f; src.volume = 0.5f; src.playOnAwake = false;
                v.bruitsOutil = sons;
            }
        }

        /// <summary>Habitant assis (banquette, chaise) : orienté par un lacet en degrés dans le repère du parent.</summary>
        static Transform Assis(Transform parent, string nom, Vector3 assise, float lacet, string robe, PersonnageVivant.Activite act, float decalage = 0f, AudioClip[] sons = null)
        {
            var t = PersonnageAssis(parent, nom, assise);
            t.localRotation = Quaternion.Euler(0, lacet, 0);
            var mats = t.GetComponentsInChildren<MeshRenderer>(true);
            var mRobe = M.Get(robe);
            foreach (var r in mats) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name == "M_SB_Robe_Voisin") ms[i] = mRobe; r.sharedMaterials = ms; }
            Object.DestroyImmediate(t.GetComponent<PersonnageVivant>());
            Personnage(t.gameObject, act, decalage, sons);
            return t;
        }

        static AudioClip[] Clips(string prefixe, int n) => Enumerable.Range(0, n).Select(i => AudioSB.Charger($"{prefixe}_{i}")).ToArray();

        // ==================================================================== la placette et la terrasse du café
        static void PlaceDuCafe()
        {
            var t = Groupe("Placette_DuCafe", _env);
            Dalle(t, "Paves_Placette", XQ0, XQ1, ZQ0, ZQ1, YD);
            // ---- sud : le dos de la maison du Manar, percé du passage
            float cs = (XQ0 + 21f) / 2;
            var fs = FacadeLibre("Placette_MaisonSud", new Vector3(cs, YD, ZQ0), Vector3.back, 21f - XQ0);
            float LS(float x) => cs - x;
            Batir(fs, "placette_s", new List<A.Ouverture> { A.Ouverture.Rect(LS(15.0f), 0, 1.5f, 2.45f, 0.02f), A.OuvertureFenetre(A.TypeFenetre.Grille, LS(19.2f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Petite, LS(13.4f), 2.9f) },
                new OptionsMur { H = 4.4f, prof = 0.3f, chaux = "M_SB_ChauxChaude", collision = false });
            Fen(fs, A.TypeFenetre.Grille, LS(19.2f), 1.0f, "placette_s_g");
            Fen(fs, A.TypeFenetre.Petite, LS(13.4f), 2.9f, "placette_s_p");
            var lin = new GeoSB(1);
            lin.Bloc(0, new Vector3(LS(15.0f), 2.57f, -0.05f), new Vector3(2.1f, 0.24f, 0.14f), 0.025f, Quaternion.Euler(0, 0, -0.6f));
            lin.VersObjet("Linteau", fs.t, "placette_s_linteau", new[] { M.Get("M_SB_BoisOlivierFonce") });
            P.Poser(ObjetsSB.LanterneMurale(), fs.t, new Vector3(LS(17.2f), 2.6f, 0), null, 1f, "Lanterne_Placette");
            // ---- ouest : grande maison sur deux niveaux (porte sur la placette, fenêtres au-dessus de la terrasse du café)
            float zo = (ZQ0 + ZTC1) / 2;
            var fo = FacadeLibre("Placette_MaisonOuest", new Vector3(XQ0, YD, zo), Vector3.left, ZTC1 - ZQ0);
            float LO(float z) => z - zo;
            var po = new PorteSB { Id = "Placette", Largeur = 1.05f, Naissance = 2.0f, Outre = 0.12f, Vantail = "M_SB_BleuPorte", Cadre = CadrePorte.Chaux, Motif = MotifClous.Panneaux, DeuxAnneaux = true, Tableau = 0.3f, RayonClou = 0.015f };
            Batir(fo, "placette_o", new List<A.Ouverture> { po.Ouverture(LO(49.3f)), A.OuvertureFenetre(A.TypeFenetre.Grille, LO(50.9f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Petite, LO(48.3f), 4.0f), A.OuvertureFenetre(A.TypeFenetre.Volets, LO(50.0f), 5.6f), A.OuvertureFenetre(A.TypeFenetre.Volets, LO(54.6f), 3.3f) },
                new OptionsMur { H = 8.6f, chaux = "M_SB_Chaux", soubassement = false, gargouilles = new[] { LO(52.4f) } });
            var pgo = PortesSB.Construire(fo.t, po); pgo.transform.localPosition = new Vector3(LO(49.3f), 0, 0);
            Fen(fo, A.TypeFenetre.Grille, LO(50.9f), 1.0f, "placette_o_g");
            Fen(fo, A.TypeFenetre.Petite, LO(48.3f), 4.0f, "placette_o_p");
            Fen(fo, A.TypeFenetre.Volets, LO(50.0f), 5.6f, "placette_o_v1");
            Fen(fo, A.TypeFenetre.Volets, LO(54.6f), 3.3f, "placette_o_v2");
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_-93"), fo.t, new Vector3(LO(56.2f), 0.9f, -0.02f), null, 1.6f, "Bougainvillier_Cafe"), 0.8f, 0.5f);
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_3.0_99"), fo.t, new Vector3(LO(55.0f), 8.55f, -0.1f), null, 1f), 1.4f, 0.6f);
            P.Poser(ObjetsSB.Banquette(1.6f), fo.t, new Vector3(LO(47.95f) + 0.85f, 0, 0), null, 1f, "Banquette_Placette");
            // ---- est : maison haute, puis le toit-terrasse bas qui borde la ruelle panoramique
            var fe = FacadeLibre("Placette_MaisonEst", new Vector3(XQ1 - 0.02f, YD, (44.5f + 52f) / 2), Vector3.right, 52f - 44.5f);
            float LE(float z) => (44.5f + 52f) / 2 - z;
            Batir(fe, "placette_e", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Grille, LE(49.2f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Petite, LE(50.9f), 3.0f) },
                new OptionsMur { H = 4.6f, prof = 2.5f, chaux = "M_SB_ChauxBleutee", y0 = YFond2 - YD, dos = true, angleG = true });
            Fen(fe, A.TypeFenetre.Grille, LE(49.2f), 1.0f, "placette_e_g");
            Fen(fe, A.TypeFenetre.Petite, LE(50.9f), 3.0f, "placette_e_p");
            var fps = FacadeLibre("Ruelle_ToitBas", new Vector3((XQ1 + XR1) / 2, YD, ZR0), Vector3.back, XR1 - XQ1);
            Batir(fps, "ruelle_toitbas", new List<A.Ouverture>(), new OptionsMur { H = YE - YD + 1.0f, prof = ZR0 - 44.5f, chaux = "M_SB_ChauxChaude", y0 = YFond2 - YD, dos = true, soubassement = false, bandeau = YE - YD + 0.62f });
            // sur le toit-terrasse bas : une petite coupole, des pots ; on le voit depuis la ruelle et la terrasse
            var toit = new GeoSB(1);
            toit.Tour(0, new[] { new Vector2(0.8f, 0), new Vector2(0.8f, 0.45f), new Vector2(0.86f, 0.5f), new Vector2(0.86f, 0.56f), new Vector2(0.76f, 0.58f) }, Matrix4x4.Translate(new Vector3(25.2f, YE + 1.0f, 48.6f)), 8, false, true);
            toit.Sphere(0, new Vector3(25.2f, YE + 1.58f, 48.6f), new Vector3(0.76f, 0.62f, 0.76f), 12);
            toit.VersObjet("Coupole_ToitBas", t, "ruelle_coupole", new[] { M.Get("M_SB_Chaux") });
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_1.0_Terracotta"), t, new Vector3(23.0f, YE + 1.0f, ZR0 - 0.18f), null, 0.65f, "Pot_Parapet_Ruelle_1");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), t, new Vector3(25.1f, YE + 1.0f, ZR0 - 0.18f), new Vector3(0, 60, 0), 0.6f, "Pot_Parapet_Ruelle_2");
            // collisions du passage (la maison du Manar est pleine de part et d'autre)
            Bloqueur("Masse_PassageManar_O", t, new Vector3((XQ0 + 14.25f) / 2, YD + 2f, 46f), new Vector3(14.25f - XQ0, 4f, 3f));
            Bloqueur("Masse_PassageManar_E", t, new Vector3((15.75f + 21f) / 2, YD + 2f, 46f), new Vector3(21f - 15.75f, 4f, 3f));
            // ---- l'olivier dans son bac chaulé, au milieu de la placette (l'ombre du rendez-vous)
            var bac = new GeoSB(2);
            bac.Tour(0, new[] { new Vector2(0.75f, 0), new Vector2(0.78f, 0.42f), new Vector2(0.84f, 0.46f), new Vector2(0.84f, 0.52f), new Vector2(0.7f, 0.52f), new Vector2(0.7f, 0.45f) }, Matrix4x4.Translate(new Vector3(19.6f, YD, 49.3f)), 20, false, false);
            bac.Tour(1, new[] { new Vector2(0.7f, 0.45f), new Vector2(0, 0.45f) }, Matrix4x4.Translate(new Vector3(19.6f, YD, 49.3f)), 20, false, false);
            var gb = bac.VersObjet("Bac_Olivier", t, "placette_bac", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_Soil") });
            var cb = gb.AddComponent<CapsuleCollider>(); cb.center = new Vector3(19.6f, YD + 0.5f, 49.3f); cb.radius = 0.85f; cb.height = 1f;
            Vent(P.Poser(CafeSB.Arbre(3), t, new Vector3(19.6f, YD + 0.45f, 49.3f), new Vector3(0, 30, 0), 0.9f, "Olivier"), 0.7f, 0.5f);

            // ---- les marches du café (larges, en pierre) et le mur de soutènement de la terrasse
            Escalier(t, "Marches_Cafe", ZQ1, 53.3f, YD, YE, 15.5f, 18.5f, 6);
            var sout = new GeoSB(2);
            foreach (var (x0, x1) in new[] { (XQ0, 15.5f), (18.5f, XQ1) })
            {
                sout.Bloc(0, new Vector3((x0 + x1) / 2, (YD + YE + 0.5f) / 2, ZQ1 + 0.15f), new Vector3(x1 - x0, YE + 0.5f - YD, 0.3f), 0.03f, Quaternion.identity);
                sout.Bloc(1, new Vector3((x0 + x1) / 2, YE + 0.52f, ZQ1 + 0.15f), new Vector3(x1 - x0 + 0.04f, 0.06f, 0.36f), 0.015f, Quaternion.identity);
            }
            foreach (var x in new[] { 15.5f, 18.5f }) sout.Bloc(0, new Vector3(x + (x < 17f ? -0.12f : 0.12f), (YD + YE) / 2, (ZQ1 + 53.3f) / 2), new Vector3(0.24f, YE - YD, 53.3f - ZQ1), 0.02f, Quaternion.identity);
            sout.VersObjet("Soutenement", t, "cafe_soutenement", new[] { M.Get("M_SB_Chaux"), M.Get("M_SB_PierreTaille") }, true);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.1_Terracotta"), t, new Vector3(15.15f, YD, ZQ1 - 0.35f), null, 0.85f);
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_1.0_Terracotta"), t, new Vector3(18.85f, YD, ZQ1 - 0.35f), new Vector3(0, 80, 0), 0.85f);
            // ---- la terrasse du café : dallage, treille de nattes, trois petites tables, desserte de service
            Dalle(t, "Paves_TerrasseCafe_O", XQ0, 15.5f, ZQ1 + 0.3f, ZTC1, YE);
            Dalle(t, "Paves_TerrasseCafe_E", 18.5f, XQ1, ZQ1 + 0.3f, ZTC1, YE);
            Dalle(t, "Paves_TerrasseCafe_C", 15.5f, 18.5f, 53.3f, ZTC1, YE);
            var treille = new GeoSB(3);
            foreach (var x in new[] { 12.65f, 15.25f })
            {
                treille.Bloc(0, new Vector3(x, YE + 1.3f, 52.0f), new Vector3(0.1f, 2.6f, 0.1f), 0.015f, Quaternion.identity);
                treille.Bloc(0, new Vector3(x, YE + 2.62f, (52.0f + ZTC1) / 2), new Vector3(0.09f, 0.1f, ZTC1 - 52.0f + 0.1f), 0.012f, Quaternion.identity);
            }
            treille.Bloc(0, new Vector3((12.65f + 15.25f) / 2, YE + 2.62f, 52.0f), new Vector3(2.8f, 0.1f, 0.1f), 0.012f, Quaternion.identity);
            for (float z = 52.4f; z < ZTC1 - 0.2f; z += 0.45f) treille.Barre(0, new Vector3(12.55f, YE + 2.7f, z), new Vector3(15.35f, YE + 2.7f, z), 0.025f, 6);
            treille.Poly(1, new[] { new Vector3(12.5f, YE + 2.74f, 51.95f), new Vector3(15.4f, YE + 2.74f, 51.95f), new Vector3(15.4f, YE + 2.74f, ZTC1), new Vector3(12.5f, YE + 2.74f, ZTC1) }, Vector3.down);
            treille.Poly(1, new[] { new Vector3(12.5f, YE + 2.745f, 51.95f), new Vector3(15.4f, YE + 2.745f, 51.95f), new Vector3(15.4f, YE + 2.745f, ZTC1), new Vector3(12.5f, YE + 2.745f, ZTC1) }, Vector3.up);
            treille.Bloc(2, new Vector3(12.65f, YE + 0.1f, 52.0f), new Vector3(0.24f, 0.2f, 0.24f), 0.03f, Quaternion.identity);
            treille.Bloc(2, new Vector3(15.25f, YE + 0.1f, 52.0f), new Vector3(0.24f, 0.2f, 0.24f), 0.03f, Quaternion.identity);
            var gt = treille.VersObjet("Treille", t, "cafe_treille", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_Natte"), M.Get("M_SB_ChauxChaude") });
            foreach (var x in new[] { 12.65f, 15.25f }) { var bc = gt.AddComponent<BoxCollider>(); bc.center = new Vector3(x, YE + 1f, 52.0f); bc.size = new Vector3(0.25f, 2f, 0.25f); }
            Vent(P.Poser(P.Projet("Plants/P_Spill_Jasmine_2.6_45"), t, new Vector3(13.95f, YE + 2.68f, 51.95f), null, 0.9f, "Jasmin_Treille_Cafe"), 1.5f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Climber_Jasmine_1.8x3.6_297"), t, new Vector3(15.25f, YE, 51.88f), null, 0.75f, "Jasmin_Poteau"), 1.2f, 0.7f);
            // tables : deux sous la treille, une au soleil près de la ruelle
            void Table(Vector3 c, (float dx, float dz, float lacet, bool bleue)[] chaises)
            {
                P.Poser(CafeSB.TableRonde(), t, c, null, 1f, "Gueridon");
                foreach (var ch in chaises) P.Poser(CafeSB.Chaise(ch.bleue), t, c + new Vector3(ch.dx, 0, ch.dz), new Vector3(0, ch.lacet, 0), 1f, "Chaise");
            }
            Table(new Vector3(13.75f, YE, 53.25f), new[] { (-0.72f, 0f, 90f, true), (0.7f, 0.1f, -95f, true) });
            Table(new Vector3(14.05f, YE, 55.55f), new[] { (-0.75f, 0f, 90f, true), (0.05f, -0.72f, 0f, false), (0.68f, 0.3f, -115f, true) });
            Table(new Vector3(20.15f, YE, 53.55f), new[] { (-0.72f, 0f, 90f, true), (0.1f, 0.74f, 180f, false) });
            P.Poser(CafeSB.VerreThe(true, true), t, new Vector3(13.85f, YE + 0.7f, 55.45f), null, 1f, "Verre_Visiteur");
            P.Poser(CafeSB.Theiere(), t, new Vector3(14.2f, YE + 0.7f, 55.7f), new Vector3(0, 200, 0), 1f);
            P.Poser(CafeSB.VerreThe(false, false), t, new Vector3(20.1f, YE + 0.7f, 53.45f), null, 1f, "Verre_Oublie");
            var visiteur = Assis(t, "PNJ_LeVisiteur", new Vector3(13.32f, YE + 0.46f, 55.55f), 90f, "M_SB_Robe_Visiteur", PersonnageVivant.Activite.AssisAuRepos);
            // desserte maçonnée contre la façade, à droite de la porte : plateau, café, verres propres
            var des = new GeoSB(2);
            des.Bloc(0, new Vector3(20.25f, YE + 0.4f, ZTC1 - 0.28f), new Vector3(1.6f, 0.8f, 0.5f), 0.04f, Quaternion.identity);
            des.Bloc(1, new Vector3(20.25f, YE + 0.82f, ZTC1 - 0.3f), new Vector3(1.66f, 0.05f, 0.56f), 0.012f, Quaternion.identity);
            des.VersObjet("Desserte", t, "cafe_desserte", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_SB_Tomettes") }, true);
            P.Poser(CafeSB.PlateauThe(), t, new Vector3(19.85f, YE + 0.845f, ZTC1 - 0.3f), new Vector3(0, 20, 0), 1f, "Plateau_Desserte");
            P.Poser(CafeSB.ServiceCafe(), t, new Vector3(20.65f, YE + 0.845f, ZTC1 - 0.32f), new Vector3(0, 180, 0), 1f, "Cafe_Desserte");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.2_Glaze_Green"), t, new Vector3(16.05f, YE, ZTC1 - 0.35f), null, 0.8f);
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_0.9_Terracotta"), t, new Vector3(17.95f, YE, ZTC1 - 0.35f), new Vector3(0, 40, 0), 0.75f);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), t, new Vector3(21.15f, YE, ZQ1 + 0.6f), null, 0.75f);
            ChatEndormi(t, new Vector3(18.85f, YE, 52.25f), 200f);
            // ---- un passant qui traverse la placette, s'arrête, repart
            var passant = Habitant(t, "PNJ_LePassant", "M_SB_Robe_Causeur2");
            var corps = passant.transform.Find("Visual/Body");
            var pr = passant.AddComponent<Promeneur>();
            pr.points = new[] { new Vector3(13.4f, YD, 48.4f), new Vector3(17.6f, YD, 48.3f), new Vector3(20.8f, YD, 50.9f) };
            pr.corps = corps; pr.tete = corps?.Find("Head"); pr.brasGauche = corps?.Find("ArmLeft"); pr.brasDroit = corps?.Find("ArmRight"); pr.piedGauche = corps?.Find("FootLeft"); pr.piedDroit = corps?.Find("FootRight");
            var sp = passant.AddComponent<AudioSource>(); sp.spatialBlend = 1f; sp.minDistance = 1f; sp.maxDistance = 8f; sp.playOnAwake = false;
            pr.pas = Clips("SB_Pas", 3);
            passant.transform.position = pr.points[0];
            Reperes["Placette"] = t;
        }

        // ==================================================================== le café
        static void LeCafe()
        {
            var t = Groupe("Cafe_DesNattes", _env);
            float xc = (XQ0 + XQ1) / 2;
            var f = FacadeLibre("Cafe_Facade", new Vector3(xc, YE, ZTC1), Vector3.forward, XQ1 - XQ0);
            float LX(float x) => x - xc;
            var porte = A.Ouverture.Rect(LX(17.0f), 0, 1.4f, 2.45f, ZI0 - ZTC1);
            Batir(f, "cafe", new List<A.Ouverture> { porte, A.OuvertureFenetre(A.TypeFenetre.Grille, LX(14.2f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Grille, LX(19.9f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Petite, LX(13.6f), 3.3f), A.OuvertureFenetre(A.TypeFenetre.Petite, LX(20.4f), 3.3f) },
                new OptionsMur { H = 4.8f, prof = ZI0 - ZTC1, chaux = "M_SB_Chaux", collision = false, gargouilles = new[] { LX(12.9f) } });
            Fen(f, A.TypeFenetre.Grille, LX(14.2f), 1.0f, "cafe_g1");
            Fen(f, A.TypeFenetre.Grille, LX(19.9f), 1.0f, "cafe_g2");
            Fen(f, A.TypeFenetre.Petite, LX(13.6f), 3.3f, "cafe_p1");
            Fen(f, A.TypeFenetre.Petite, LX(20.4f), 3.3f, "cafe_p2");
            // encadrement de la porte : piédroits de pierre, chambranle de bois peint en bleu, linteau, enseigne peinte
            var cad = new GeoSB(4);
            float px = porte.cx, lw = porte.largeur;
            foreach (var sx in new[] { -1f, 1f })
            {
                cad.Bloc(0, new Vector3(px + sx * (lw / 2 + 0.13f), porte.naissance / 2, -0.03f), new Vector3(0.24f, porte.naissance, 0.08f), 0.015f, Quaternion.identity);
                cad.Bloc(1, new Vector3(px + sx * (lw / 2 + 0.035f), porte.naissance / 2, -0.06f), new Vector3(0.07f, porte.naissance, 0.05f), 0.008f, Quaternion.identity);
            }
            cad.Bloc(1, new Vector3(px, porte.naissance + 0.035f, -0.06f), new Vector3(lw + 0.14f, 0.07f, 0.05f), 0.008f, Quaternion.identity);
            cad.Bloc(2, new Vector3(px, porte.naissance + 0.2f, -0.05f), new Vector3(lw + 0.75f, 0.24f, 0.13f), 0.025f, Quaternion.Euler(0, 0, 0.5f));
            float ye = porte.naissance + 0.66f;
            cad.Bloc(2, new Vector3(px, ye, -0.02f), new Vector3(1.24f, 0.4f, 0.04f), 0.01f, Quaternion.identity);
            cad.Poly(3, new[] { new Vector3(px + 0.59f, ye - 0.175f, -0.042f), new Vector3(px - 0.59f, ye - 0.175f, -0.042f), new Vector3(px - 0.59f, ye + 0.175f, -0.042f), new Vector3(px + 0.59f, ye + 0.175f, -0.042f) }, Vector3.back,
                new[] { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) });
            cad.VersObjet("Encadrement", f.t, "cafe_cadre", new[] { M.Get("M_SB_PierreTaille"), M.Get("M_SB_BleuVolet"), M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_Enseigne_Cafe") });
            P.Poser(ObjetsSB.LanterneMurale(), f.t, new Vector3(px - 1.15f, 2.55f, 0), null, 1f, "Lanterne_Cafe_G");
            P.Poser(ObjetsSB.LanterneMurale(), f.t, new Vector3(px + 1.15f, 2.55f, 0), null, 1f, "Lanterne_Cafe_D");
            // collisions de la façade (la porte reste libre)
            Bloqueur("Facade_Gauche", t, new Vector3((XQ0 + 16.3f) / 2, YE + 2.4f, (ZTC1 + ZI0) / 2), new Vector3(16.3f - XQ0, 4.8f, ZI0 - ZTC1));
            Bloqueur("Facade_Droite", t, new Vector3((17.7f + XQ1) / 2, YE + 2.4f, (ZTC1 + ZI0) / 2), new Vector3(XQ1 - 17.7f, 4.8f, ZI0 - ZTC1));
            Bloqueur("Facade_Linteau", t, new Vector3(17.0f, YE + 3.6f, (ZTC1 + ZI0) / 2), new Vector3(1.4f, 2.4f, ZI0 - ZTC1));

            // ---- l'intérieur : sol de terre cuite, lambris de carreaux, murs chaulés, plafond peint sur poutres
            var piece = new GeoSB(6); // 0 sol, 1 murs, 2 carreaux, 3 frise, 4 plafond peint, 5 poutres
            float y = YE;
            piece.Poly(0, new[] { new Vector3(XI0, y + 0.004f, ZI0), new Vector3(XI1, y + 0.004f, ZI0), new Vector3(XI1, y + 0.004f, ZI1), new Vector3(XI0, y + 0.004f, ZI1) }, Vector3.up);
            piece.Poly(0, new[] { new Vector3(16.3f, y + 0.004f, ZTC1), new Vector3(17.7f, y + 0.004f, ZTC1), new Vector3(17.7f, y + 0.004f, ZI0), new Vector3(16.3f, y + 0.004f, ZI0) }, Vector3.up);
            void MurInterieur(Vector3 a, Vector3 b, Vector3 dedans, float x0 = -1, float x1 = -1)
            {
                // un pan de mur vu de l'intérieur : lambris de carreaux (1,1 m), frise, chaux au-dessus
                piece.Poly(2, new[] { a + Vector3.up * y, b + Vector3.up * y, b + Vector3.up * (y + 1.1f), a + Vector3.up * (y + 1.1f) }, dedans);
                piece.Poly(3, new[] { a + Vector3.up * (y + 1.1f), b + Vector3.up * (y + 1.1f), b + Vector3.up * (y + 1.22f), a + Vector3.up * (y + 1.22f) }, dedans);
                piece.Poly(1, new[] { a + Vector3.up * (y + 1.22f), b + Vector3.up * (y + 1.22f), b + Vector3.up * (y + HI), a + Vector3.up * (y + HI) }, dedans);
            }
            MurInterieur(new Vector3(XI0, 0, ZI0), new Vector3(XI0, 0, ZI1), Vector3.right);
            MurInterieur(new Vector3(XI0, 0, ZI1), new Vector3(XI1, 0, ZI1), Vector3.back);
            MurInterieur(new Vector3(XI1, 0, ZI1), new Vector3(XI1, 0, ZI0), Vector3.left);
            MurInterieur(new Vector3(XI1, 0, ZI0), new Vector3(17.7f, 0, ZI0), Vector3.forward);
            MurInterieur(new Vector3(16.3f, 0, ZI0), new Vector3(XI0, 0, ZI0), Vector3.forward);
            piece.Poly(1, new[] { new Vector3(16.3f, y + 2.45f, ZI0), new Vector3(17.7f, y + 2.45f, ZI0), new Vector3(17.7f, y + HI, ZI0), new Vector3(16.3f, y + HI, ZI0) }, Vector3.forward);
            piece.Poly(4, new[] { new Vector3(XI0, y + HI, ZI0), new Vector3(XI1, y + HI, ZI0), new Vector3(XI1, y + HI, ZI1), new Vector3(XI0, y + HI, ZI1) }, Vector3.down);
            for (float z = ZI0 + 0.3f; z < ZI1 - 0.1f; z += 0.55f) piece.Bloc(5, new Vector3((XI0 + XI1) / 2, y + HI - 0.07f, z), new Vector3(XI1 - XI0, 0.13f, 0.11f), 0.012f, Quaternion.identity);
            // architrave sur les deux colonnes, consoles aux murs
            piece.Bloc(5, new Vector3((XI0 + XI1) / 2, y + 3.12f + 0.12f, 60.6f), new Vector3(XI1 - XI0, 0.24f, 0.3f), 0.02f, Quaternion.identity);
            foreach (var x in new[] { XI0 + 0.15f, XI1 - 0.15f }) piece.Bloc(5, new Vector3(x, y + 2.95f, 60.6f), new Vector3(0.3f, 0.3f, 0.26f), 0.02f, Quaternion.identity);
            var toitC = new GeoSB(1);
            toitC.Bloc(0, new Vector3((XQ0 + XQ1) / 2, YE + (HI + 0.03f + 4.8f) / 2, (ZTC1 + ZI1 + 0.4f) / 2), new Vector3(XQ1 - XQ0, 4.8f - HI - 0.03f, ZI1 + 0.4f - ZTC1), 0f, Quaternion.identity);
            toitC.Bloc(0, new Vector3(XI0 - 0.27f, YE + HI / 2, (ZI0 + ZI1) / 2), new Vector3(0.5f, HI, ZI1 - ZI0), 0f, Quaternion.identity);
            toitC.Bloc(0, new Vector3(XI1 + 0.27f, YE + HI / 2, (ZI0 + ZI1) / 2), new Vector3(0.5f, HI, ZI1 - ZI0), 0f, Quaternion.identity);
            toitC.Bloc(0, new Vector3((XI0 + XI1) / 2, YE + HI / 2, ZI1 + 0.22f), new Vector3(XI1 - XI0 + 1f, HI, 0.4f), 0f, Quaternion.identity);
            toitC.VersObjet("Masse_Toit", t, "cafe_toit", new[] { M.Get("M_SB_Chaux") });
            piece.VersObjet("Piece", t, "cafe_piece", new[] { M.Get("M_SB_Tomettes"), M.Get("M_SB_ChauxInterieur"), M.Get("M_Tile_Floral"), M.Get("M_Tile_Border"), M.Get("M_SB_PeintVert"), M.Get("M_SB_BoisSombre") });
            var sol = Groupe("Sol_Collision", t, new Vector3((XI0 + XI1) / 2, y - 0.25f, (ZTC1 + ZI1) / 2)).gameObject.AddComponent<BoxCollider>(); sol.size = new Vector3(XI1 - XI0 + 1f, 0.5f, ZI1 - ZTC1);
            Bloqueur("Mur_O", t, new Vector3(XI0 - 0.25f, y + 1.7f, (ZI0 + ZI1) / 2), new Vector3(0.5f, 3.4f, ZI1 - ZI0));
            Bloqueur("Mur_N", t, new Vector3((XI0 + XI1) / 2, y + 1.7f, ZI1 + 0.25f), new Vector3(XI1 - XI0, 3.4f, 0.5f));
            Bloqueur("Mur_E", t, new Vector3(XI1 + 0.25f, y + 1.7f, (ZI0 + ZI1) / 2), new Vector3(0.5f, 3.4f, ZI1 - ZI0));
            foreach (var x in new[] { 15.6f, 18.4f }) P.Poser(CafeSB.Colonne(3.12f), t, new Vector3(x, y, 60.6f), null, 1f, "Colonne");

            // ---- les banquettes maçonnées (dukkana) couvertes de nattes, coussins et traversins
            var dk = new GeoSB(3);
            void Dukkana(float x0, float x1, float z0, float z1)
            {
                dk.Bloc(0, new Vector3((x0 + x1) / 2, y + 0.19f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.38f, z1 - z0), 0.03f, Quaternion.identity);
                dk.Bloc(1, new Vector3((x0 + x1) / 2, y + 0.4f, (z0 + z1) / 2), new Vector3(x1 - x0 - 0.02f, 0.04f, z1 - z0 - 0.02f), 0.01f, Quaternion.identity);
                var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3((x0 + x1) / 2, y + 0.21f, (z0 + z1) / 2); bc.size = new Vector3(x1 - x0, 0.42f, z1 - z0);
            }
            Dukkana(XI0, 13.75f, 58.3f, ZI1);
            Dukkana(13.75f, 19.2f, 63.05f, ZI1);
            Dukkana(20.05f, XI1, 60.6f, ZI1);
            // bande bleue peinte au pied des banquettes
            dk.Poly(2, new[] { new Vector3(13.752f, y + 0.02f, 58.3f), new Vector3(13.752f, y + 0.02f, 63.05f), new Vector3(13.752f, y + 0.14f, 63.05f), new Vector3(13.752f, y + 0.14f, 58.3f) }, Vector3.right);
            dk.Poly(2, new[] { new Vector3(13.75f, y + 0.02f, 63.048f), new Vector3(19.2f, y + 0.02f, 63.048f), new Vector3(19.2f, y + 0.14f, 63.048f), new Vector3(13.75f, y + 0.14f, 63.048f) }, Vector3.back);
            dk.Poly(2, new[] { new Vector3(20.048f, y + 0.02f, 60.6f), new Vector3(20.048f, y + 0.02f, ZI1), new Vector3(20.048f, y + 0.14f, ZI1), new Vector3(20.048f, y + 0.14f, 60.6f) }, Vector3.left);
            dk.VersObjet("Banquettes", t, "cafe_dukkana", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_SB_Natte"), M.Get("M_SB_BleuVolet") });
            string[] tissus = { "M_Kilim_Red", "M_Mergoum_Indigo", "M_Kilim_Ochre", "M_Mergoum_Red" };
            int k = 0;
            for (float z = 58.9f; z < ZI1 - 0.4f; z += 0.72f) P.Poser(CafeSB.Traversin(tissus[k++ % 4]), t, new Vector3(XI0 + 0.13f, y + 0.42f, z), new Vector3(0, 90, 0), 1f);
            for (float x = 14.3f; x < 19.0f; x += 0.72f) P.Poser(CafeSB.Traversin(tissus[k++ % 4]), t, new Vector3(x, y + 0.42f, ZI1 - 0.13f), null, 1f);
            for (float z = 61.2f; z < ZI1 - 0.4f; z += 0.72f) P.Poser(CafeSB.Traversin(tissus[k++ % 4]), t, new Vector3(XI1 - 0.13f, y + 0.42f, z), new Vector3(0, 90, 0), 1f);
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Kilim_Red"), t, new Vector3(13.25f, y + 0.42f, 62.4f), new Vector3(0, 12, 0), 0.9f);
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Mergoum_Indigo"), t, new Vector3(18.4f, y + 0.42f, 63.5f), new Vector3(0, -8, 0), 0.9f);
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Kilim_Ochre"), t, new Vector3(20.5f, y + 0.42f, 61.6f), new Vector3(0, 30, 0), 0.9f);

            // ---- le comptoir du cafetier (kanoun, service du café, plateau de thé) et l'étagère de verres
            var cpt = new GeoSB(3);
            cpt.Bloc(0, new Vector3(19.65f, y + 0.45f, 58.85f), new Vector3(0.6f, 0.9f, 2.1f), 0.03f, Quaternion.identity);
            cpt.Poly(1, new[] { new Vector3(19.348f, y + 0.08f, 57.82f), new Vector3(19.348f, y + 0.08f, 59.88f), new Vector3(19.348f, y + 0.82f, 59.88f), new Vector3(19.348f, y + 0.82f, 57.82f) }, Vector3.left);
            cpt.Bloc(2, new Vector3(19.65f, y + 0.92f, 58.85f), new Vector3(0.68f, 0.05f, 2.18f), 0.012f, Quaternion.identity);
            var gc = cpt.VersObjet("Comptoir", t, "cafe_comptoir", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_Tile_Qallaline"), M.Get("M_SB_BoisOlivierFonce") });
            var bcc = gc.AddComponent<BoxCollider>(); bcc.center = new Vector3(19.65f, y + 0.47f, 58.85f); bcc.size = new Vector3(0.6f, 0.94f, 2.1f);
            P.Poser(CafeSB.Kanoun(), t, new Vector3(19.68f, y + 0.945f, 58.15f), null, 1f, "Kanoun");
            P.Poser(CafeSB.ServiceCafe(), t, new Vector3(19.62f, y + 0.945f, 58.8f), new Vector3(0, 90, 0), 1f, "Service_Cafe");
            P.Poser(CafeSB.PlateauThe(), t, new Vector3(19.63f, y + 0.945f, 59.45f), new Vector3(0, -90, 0), 1f, "Plateau_Comptoir");
            P.Poser(CafeSB.EtagereVerres(), t, new Vector3(XI1, y + 1.45f, 58.85f), new Vector3(0, 90, 0), 1f, "Etagere_Verres");
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_water_Terracotta"), t, new Vector3(20.7f, y, 57.75f), new Vector3(0, 40, 0), 1f, "Gargoulette");
            var cafetier = Habitant(t, "PNJ_AmHamadi_LeCafetier", "M_SB_Robe_Cafetier");
            cafetier.transform.position = new Vector3(20.45f, y, 58.95f); cafetier.transform.rotation = Quaternion.Euler(0, -90, 0);
            Personnage(cafetier, PersonnageVivant.Activite.ServiceDuThe, 0, Clips("SB_Verre", 3));
            P.Poser(CafeSB.Theiere(), cafetier.transform.Find("Visual/Body/ArmRight"), new Vector3(0.0f, -0.6f, 0.06f), new Vector3(0, -90, 0), 1f, "Theiere_EnMain");
            Reperes["Cafetier"] = cafetier.transform;

            // ---- trois coins différents : deux causeurs, un client seul devant son thé, un coin laissé libre
            Assis(t, "PNJ_Causeur_1", new Vector3(13.55f, y + 0.44f, 59.7f), 70f, "M_SB_Robe_Causeur1", PersonnageVivant.Activite.Conversation, 0f, Clips("SB_Verre", 3));
            Assis(t, "PNJ_Causeur_2", new Vector3(13.55f, y + 0.44f, 61.05f), 110f, "M_SB_Robe_Causeur2", PersonnageVivant.Activite.Conversation, 3.5f);
            P.Poser(P.Projet("Merchandise/Wood/P_LowTable"), t, new Vector3(14.6f, y, 60.4f), null, 1f, "Meida_Causeurs");
            P.Poser(CafeSB.PlateauThe(), t, new Vector3(14.6f, y + 0.3f, 60.4f), new Vector3(0, 60, 0), 1f);
            Assis(t, "PNJ_LeClient", new Vector3(16.3f, y + 0.44f, 63.3f), 180f, "M_SB_Robe_Pecheur", PersonnageVivant.Activite.AssisAuRepos);
            P.Poser(P.Projet("Merchandise/Wood/P_LowTable"), t, new Vector3(16.3f, y, 62.4f), null, 1f, "Meida_Client");
            P.Poser(CafeSB.Theiere(), t, new Vector3(16.12f, y + 0.3f, 62.5f), new Vector3(0, 150, 0), 1f);
            P.Poser(CafeSB.VerreThe(true, true), t, new Vector3(16.42f, y + 0.3f, 62.3f), null, 1f, "Verre_Client");
            P.Poser(CafeSB.VerreThe(true, false), t, new Vector3(16.5f, y + 0.3f, 62.5f), null, 1f);
            P.Poser(CafeSB.AssiettePatisseries(), t, new Vector3(16.25f, y + 0.3f, 62.22f), null, 1f);
            P.Poser(CafeSB.Sucrier(), t, new Vector3(16.05f, y + 0.3f, 62.25f), null, 1f);
            P.Poser(P.Projet("Props/P_Stool"), t, new Vector3(19.65f, y, 62.15f), new Vector3(0, 15, 0), 1f, "Tabouret");
            P.Poser(CafeSB.VerreThe(false, false), t, new Vector3(19.6f, y + 0.43f, 62.1f), null, 1f);
            P.Poser(CafeSB.VerreThe(false, false), t, new Vector3(19.7f, y + 0.43f, 62.22f), null, 1f);
            // lumières : lanterne suspendue à l'architrave, lampes murales, cage au canari près de la porte
            P.Poser(P.Projet("Lighting/P_Lantern_0.7"), t, new Vector3(17.0f, y + 3.0f, 60.6f), null, 1f, "Lanterne_Architrave");
            P.Poser(ObjetsSB.LanterneMurale(), t, new Vector3(XI0, y + 2.1f, 61.6f), new Vector3(0, -90, 0), 1f, "Lampe_O");
            P.Poser(ObjetsSB.LanterneMurale(), t, new Vector3(15.0f, y + 2.1f, ZI1), null, 1f, "Lampe_N");
            P.Poser(ObjetsSB.LanterneMurale(), t, new Vector3(XI1, y + 2.1f, 62.6f), new Vector3(0, 90, 0), 1f, "Lampe_E");
            P.Poser(P.Projet("Decorations/P_TilePanel_Floral_4x4_WoodAged"), t, new Vector3(18.6f, y + 1.4f, ZI1 - 0.01f), null, 1f, "Panneau_Carreaux");
            var fil = new GeoSB(1); fil.Barre(0, new Vector3(14.6f, y + HI, 58.4f), new Vector3(14.6f, y + HI - 0.55f, 58.4f), 0.003f, 4);
            fil.VersObjet("Fil_Cage", t, "cafe_fil_cage", new[] { M.Get("M_SB_FerNoir") });
            float hc = ObjetsSB.HauteurCage(ObjetsSB.FormeCage.Bulbe, 0.12f, 0.17f);
            var cage = P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Bulbe, 0.12f, 0.17f, true, 0), t, new Vector3(14.6f, y + HI - 0.55f - hc, 58.4f), null, 1f, "Cage_Cafe");
            Oiseaux(cage, 0.12f, 0.17f, false, 1);
            foreach (var (pos, i) in new[] { (new Vector3(14.2f, y + 2.6f, 61f), 1.1f), (new Vector3(18.8f, y + 2.6f, 59f), 1.0f) })
            {
                var l = Groupe("Lumiere_Douce", t, pos).gameObject.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(1f, 0.78f, 0.55f); l.intensity = i; l.range = 5.5f; l.shadows = LightShadows.None;
            }
            // vantaux de bois naturel ouverts et rabattus contre le mur intérieur
            var dv = new PorteSB { Id = "Cafe", Largeur = 0.7f, Naissance = 2.45f, Cintree = false, Vantail = "M_SB_BoisNaturel", Motif = MotifClous.Panneaux, DeuxAnneaux = false, RayonClou = 0.014f };
            foreach (var sx in new[] { -1f, 1f })
            {
                var v = PortesSB.Vantail(dv, $"cafe_vantail_{(sx < 0 ? "g" : "d")}");
                v.transform.SetParent(t, false);
                v.transform.localPosition = new Vector3(17.0f + sx * (0.7f + 0.36f), y + 0.02f, ZI0 + 0.012f);
                v.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }
            // ambiance : murmures, verres, oud très bas (dans le café seulement)
            foreach (var (nom, clip, vol, pos) in new[] { ("Ambiance_Conversations", "SB_Ambiance_Cafe", 0.35f, new Vector3(16f, y + 1.5f, 61f)), ("Ambiance_Oud", "SB_Musique_Oud", 0.12f, new Vector3(18.5f, y + 2f, 63f)) })
            {
                var go = new GameObject(nom); go.transform.SetParent(t, false); go.transform.position = pos;
                var s = go.AddComponent<AudioSource>(); s.clip = AudioSB.Charger(clip); s.loop = true; s.playOnAwake = true; s.volume = vol; s.spatialBlend = 1f; s.minDistance = 3f; s.maxDistance = 14f; s.rolloffMode = AudioRolloffMode.Linear;
            }
            // ambiance lumineuse du café : un volume local plus chaud et plus doux
            var volGo = Groupe("Volume_Cafe", t, new Vector3((XI0 + XI1) / 2, y + 1.75f, (ZI0 + ZI1) / 2));
            var bx = volGo.gameObject.AddComponent<BoxCollider>(); bx.isTrigger = true; bx.size = new Vector3(XI1 - XI0, HI, ZI1 - ZI0); volGo.gameObject.layer = 2;
            var vol2 = volGo.gameObject.AddComponent<Volume>(); vol2.isGlobal = false; vol2.priority = 5; vol2.blendDistance = 1.2f;
            string chemin = $"{DossierReglages}/VP_SidiBou_Cafe.asset";
            AssetDatabase.DeleteAsset(chemin);
            var pr = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(pr, chemin);
            T Ajout<T>() where T : VolumeComponent { var c = pr.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, pr); return c; }
            var wb = Ajout<WhiteBalance>(); wb.temperature.Override(14f);
            var ca = Ajout<ColorAdjustments>(); ca.postExposure.Override(0.2f); ca.saturation.Override(6f);
            var vg = Ajout<Vignette>(); vg.intensity.Override(0.26f);
            EditorUtility.SetDirty(pr); vol2.sharedProfile = pr;
            var rp = Groupe("Sonde_Cafe", t, new Vector3((XI0 + XI1) / 2, y + 1.6f, (ZI0 + ZI1) / 2)).gameObject.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked; rp.size = new Vector3(XI1 - XI0, HI, ZI1 - ZI0); rp.boxProjection = true; rp.resolution = 256;
            Reperes["Cafe"] = t;
        }

        // ==================================================================== la ruelle panoramique
        static void RuellePanoramique()
        {
            var t = Groupe("Ruelle_Panoramique", _env);
            Dalle(t, "Paves_Ruelle", XQ1, XR1, ZR0, ZR1, YE);
            var fn = FacadeLibre("Ruelle_MaisonNord", new Vector3((XQ1 + XR1) / 2, YE, ZR1), Vector3.forward, XR1 - XQ1);
            float LN(float x) => x - (XQ1 + XR1) / 2;
            var pn = new PorteSB { Id = "Ruelle", Largeur = 0.92f, Naissance = 1.95f, Outre = 0.15f, Vantail = "M_SB_BleuVolet", Cadre = CadrePorte.Chaux, Motif = MotifClous.Maison, DeuxAnneaux = false, Tableau = 0.28f, RayonClou = 0.014f };
            // la petite boutique du marchand de bambalouni (comptoir sur la ruelle) remplace la fenêtre grillée
            var baieBeignets = A.Ouverture.Arc(LN(25.05f), 0, 1.5f, 1.9f, 0.05f, 0.3f);
            Batir(fn, "ruelle_n", new List<A.Ouverture> { pn.Ouverture(LN(23.0f)), baieBeignets, A.OuvertureFenetre(A.TypeFenetre.Lucarne, LN(22.2f), 2.7f) },
                new OptionsMur { H = 4.2f, prof = ZT1 - ZR1, chaux = "M_SB_ChauxChaude", angleD = true, gargouilles = new[] { LN(24.4f) } });
            var pg = PortesSB.Construire(fn.t, pn); pg.transform.localPosition = new Vector3(LN(23.0f), 0, 0);
            Fen(fn, A.TypeFenetre.Lucarne, LN(22.2f), 2.7f, "ruelle_n_l");
            P.Poser(ObjetsSB.LanterneMurale(), fn.t, new Vector3(LN(23.85f), 2.5f, 0), null, 1f, "Lanterne_Ruelle");
            BoutiqueBambalouni(fn, baieBeignets);
            // la poutre fleurie au débouché de la ruelle : elle cadre la première grande vue
            var poutre = new GeoSB(1);
            poutre.Barre(0, new Vector3(26.2f, YE + 2.75f, ZR0 - 0.1f), new Vector3(26.2f, YE + 2.75f, ZR1 + 0.05f), 0.07f, 7);
            poutre.Bloc(0, new Vector3(26.2f, YE + 1.9f, ZR0 - 0.05f), new Vector3(0.1f, 1.8f, 0.1f), 0.012f, Quaternion.identity);
            poutre.VersObjet("Poutre", t, "ruelle_poutre", new[] { M.Get("M_SB_BoisOlivierFonce") });
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_3"), t, new Vector3(26.2f, YE + 2.8f, (ZR0 + ZR1) / 2), new Vector3(0, 90, 0), 0.75f, "Bougainvillier_Poutre"), 2f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_327"), fn.t, new Vector3(LN(26.4f), 0, -0.02f), null, 1.2f, "Bougainvillier_Ruelle"), 1f, 0.6f);
            Reperes["Ruelle"] = t;
        }

        // ==================================================================== la terrasse panoramique
        static void TerrassePanoramique()
        {
            var t = Groupe("Terrasse_Panoramique", _env);
            float y = YE;
            // ---- dallage de grandes pierres, bordure de pierre grise, la pointe arrondie
            var sol = new GeoSB(2);
            sol.Poly(0, new[] { new Vector3(XR1, y, ZT0), new Vector3(XT1, y, ZT0), new Vector3(XT1, y, ZT1), new Vector3(XR1, y, ZT1) }, Vector3.up);
            var disque = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / 24; disque.Add(new Vector3(CentrePointe.x + Mathf.Cos(a) * RPointe, y, CentrePointe.z + Mathf.Sin(a) * RPointe)); }
            sol.Eventail(0, new Vector3(CentrePointe.x, y, CentrePointe.z), disque, Vector3.up, false);
            foreach (var (a, b) in new[] { (new Vector3(XR1, y, ZT0 + 0.3f), new Vector3(XT1 - 0.3f, y, ZT0 + 0.3f)), (new Vector3(XT1 - 0.3f, y, ZT0 + 0.3f), new Vector3(XT1 - 0.3f, y, ZT1)) })
            {
                Vector3 d = (b - a).normalized, n = Vector3.Cross(Vector3.up, d) * 0.35f;
                sol.Poly(1, new[] { a + Vector3.up * 0.005f, b + Vector3.up * 0.005f, b + n + Vector3.up * 0.005f, a + n + Vector3.up * 0.005f }, Vector3.up);
            }
            var gs = sol.VersObjet("Dallage", t, "panorama_dallage", new[] { M.Get("M_SB_Dallage"), M.Get("M_SB_PierreGrise") });
            var bcs = gs.AddComponent<BoxCollider>(); bcs.center = new Vector3((XR1 + XT1) / 2, y - 0.25f, (ZT0 + ZT1) / 2); bcs.size = new Vector3(XT1 - XR1, 0.5f, ZT1 - ZT0);
            var cyl = gs.AddComponent<BoxCollider>(); cyl.center = new Vector3(CentrePointe.x + RPointe / 2, y - 0.25f, CentrePointe.z); cyl.size = new Vector3(RPointe, 0.5f, RPointe * 2);

            // ---- murs de soutènement (pierre en bas, chaux en haut) jusqu'au coteau, parapets
            var mur = new GeoSB(3); // chaux, pierre, chaperon
            float ep = 0.34f, hb = 0.45f, hp = 0.85f;
            // sud : parapet plein, banquette intégrée côté terrasse
            mur.Bloc(0, new Vector3((XR1 + XT1) / 2, (y - 3f + y + hp) / 2, ZT0 - ep / 2), new Vector3(XT1 - XR1 + ep, hp + 3f, ep), 0.04f, Quaternion.identity);
            mur.Bloc(1, new Vector3((XR1 + XT1) / 2, (YFond2 + y - 3f) / 2, ZT0 - ep / 2), new Vector3(XT1 - XR1 + ep, y - 3f - YFond2, ep + 0.1f), 0.06f, Quaternion.identity);
            mur.Bloc(2, new Vector3((XR1 + XT1) / 2 - 0.9f, y + hp + 0.03f, ZT0 - ep / 2), new Vector3(XT1 - XR1 - 1.8f + ep, 0.06f, ep + 0.06f), 0.015f, Quaternion.identity);
            // est : muret bas + rambarde bleue (et la pointe)
            float zEst0 = CentrePointe.z + RPointe;
            mur.Bloc(0, new Vector3(XT1 + ep / 2, (y - 3f + y + hb) / 2, (zEst0 + ZT1) / 2), new Vector3(ep, hb + 3f, ZT1 - zEst0), 0.04f, Quaternion.identity);
            mur.Bloc(1, new Vector3(XT1 + ep / 2, (YFond2 + y - 3f) / 2, (ZT0 + ZT1) / 2), new Vector3(ep + 0.1f, y - 3f - YFond2, ZT1 - ZT0 + ep), 0.06f, Quaternion.identity);
            mur.Bloc(0, new Vector3(XT1 + ep / 2, (y - 3f + y + hb) / 2, (ZT0 + CentrePointe.z - RPointe) / 2), new Vector3(ep, hb + 3f, CentrePointe.z - RPointe - ZT0), 0.04f, Quaternion.identity);
            // la pointe : tour de soutènement en demi-cercle, muret bas arrondi
            mur.Tour(1, new[] { new Vector2(RPointe + ep, YFond2), new Vector2(RPointe + ep, y - 3f) }, Matrix4x4.Translate(new Vector3(CentrePointe.x, 0, CentrePointe.z)), 24, false, false);
            mur.Tour(0, new[] { new Vector2(RPointe + ep, y - 3f), new Vector2(RPointe + ep, y + hb), new Vector2(RPointe, y + hb), new Vector2(RPointe, y) }, Matrix4x4.Translate(new Vector3(CentrePointe.x, 0, CentrePointe.z)), 24, false, false);
            mur.VersObjet("Murs_Parapets", t, "panorama_murs", new[] { M.Get("M_SB_Chaux"), M.Get("M_SB_Rocher"), M.Get("M_SB_PierreTaille") }, false);
            Bloqueur("Parapet_Sud", t, new Vector3((XR1 + XT1) / 2, y + 1.5f, ZT0 - ep / 2), new Vector3(XT1 - XR1, 3f, ep + 0.1f));
            Bloqueur("Parapet_Est_N", t, new Vector3(XT1 + 0.2f, y + 1.5f, (zEst0 + ZT1) / 2), new Vector3(0.5f, 3f, ZT1 - zEst0));
            Bloqueur("Parapet_Est_S", t, new Vector3(XT1 + 0.2f, y + 1.5f, (ZT0 + CentrePointe.z - RPointe) / 2), new Vector3(0.5f, 3f, CentrePointe.z - RPointe - ZT0));
            for (int i = 0; i < 6; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI * (i + 0.5f) / 6;
                Bloqueur($"Parapet_Pointe_{i}", t, new Vector3(CentrePointe.x + Mathf.Cos(a) * (RPointe + 0.2f), y + 1.5f, CentrePointe.z + Mathf.Sin(a) * (RPointe + 0.2f)), new Vector3(0.6f, 3f, 0.95f)).transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            // rambarde de fer bleu : côté est et autour de la pointe
            var ram = new GeoSB(1);
            float yr0 = y + hb - 0.02f, yr1 = y + 1.02f;
            void Rambarde(List<Vector3> chemin)
            {
                for (int i = 0; i < chemin.Count - 1; i++)
                {
                    ram.Barre(0, chemin[i] + Vector3.up * yr1, chemin[i + 1] + Vector3.up * yr1, 0.018f, 6);
                    ram.Barre(0, chemin[i] + Vector3.up * (yr0 + 0.06f), chemin[i + 1] + Vector3.up * (yr0 + 0.06f), 0.012f, 6);
                }
                float acc = 0;
                for (int i = 0; i < chemin.Count - 1; i++)
                {
                    float l = Vector3.Distance(chemin[i], chemin[i + 1]);
                    while (acc <= l) { var p = Vector3.Lerp(chemin[i], chemin[i + 1], acc / l); ram.Barre(0, p + Vector3.up * yr0, p + Vector3.up * yr1, 0.008f, 5); acc += 0.12f; }
                    acc -= l;
                }
            }
            Rambarde(new List<Vector3> { new Vector3(XT1 + ep / 2, 0, zEst0), new Vector3(XT1 + ep / 2, 0, ZT1) });
            var arc = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / 24; arc.Add(new Vector3(CentrePointe.x + Mathf.Cos(a) * (RPointe + ep / 2), 0, CentrePointe.z + Mathf.Sin(a) * (RPointe + ep / 2))); }
            Rambarde(arc);
            Rambarde(new List<Vector3> { new Vector3(XT1 + ep / 2, 0, ZT0), new Vector3(XT1 + ep / 2, 0, CentrePointe.z - RPointe) });
            ram.VersObjet("Rambarde", t, "panorama_rambarde", new[] { M.Get("M_SB_FerBleu") });

            // ---- maison du nord (fond de la terrasse), bancs, chaises, treille de bougainvillier, lanternes sur piliers
            var fn = FacadeLibre("Panorama_MaisonNord", new Vector3((XQ1 + XT1) / 2, y, ZT1), Vector3.forward, XT1 - XQ1);
            float LN(float x) => x - (XQ1 + XT1) / 2;
            Batir(fn, "panorama_n", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Volets, LN(30.4f), 1.0f), A.OuvertureFenetre(A.TypeFenetre.Petite, LN(34.6f), 2.3f), A.OuvertureFenetre(A.TypeFenetre.Grille, LN(36.6f), 1.0f) },
                new OptionsMur { H = 3.6f, chaux = "M_SB_Chaux", y0 = YFond2 - y, angleD = true, gargouilles = new[] { LN(33.2f) } });
            Fen(fn, A.TypeFenetre.Volets, LN(30.4f), 1.0f, "panorama_n_v");
            Fen(fn, A.TypeFenetre.Petite, LN(34.6f), 2.3f, "panorama_n_p");
            Fen(fn, A.TypeFenetre.Grille, LN(36.6f), 1.0f, "panorama_n_g");
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_7"), fn.t, new Vector3(LN(28.3f), 0, -0.02f), null, 1.45f, "Bougainvillier_Panorama"), 0.9f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_35"), fn.t, new Vector3(LN(29.4f), 3.55f, -0.1f), null, 1f), 1.4f, 0.6f);
            P.Poser(ObjetsSB.Banquette(1.6f), fn.t, new Vector3(LN(32.4f), 0, 0), null, 1f, "Banquette_Panorama");
            P.Poser(ObjetsSB.LanterneMurale(), fn.t, new Vector3(LN(33.2f), 2.35f, 0), null, 1f, "Lanterne_Panorama");
            foreach (var (pos, nom) in new[] { (new Vector3(34.9f, y, 54.0f), "Banc_Mer_1"), (new Vector3(34.9f, y, 57.7f), "Banc_Mer_2") })
                P.Poser(AtelierSB.BancBois(1.7f), t, pos, new Vector3(0, -90, 0), 1f, nom);
            P.Poser(CafeSB.TableRonde(), t, new Vector3(31.0f, y, 58.3f), null, 1f, "Gueridon_Panorama");
            P.Poser(CafeSB.Chaise(true), t, new Vector3(30.3f, y, 58.3f), new Vector3(0, 90, 0), 1f);
            P.Poser(CafeSB.Chaise(false), t, new Vector3(31.65f, y, 58.0f), new Vector3(0, -110, 0), 1f);
            P.Poser(CafeSB.VerreThe(true, true), t, new Vector3(31.05f, y + 0.7f, 58.25f), null, 1f);
            // treille d'angle (sud-ouest) : quatre poteaux, bougainvilliers qui grimpent et couvrent
            var tr = new GeoSB(2);
            float tx0 = XR1 + 0.35f, tx1 = 30.6f, tz0 = ZT0 + 0.45f, tz1 = 49.2f;
            foreach (var px in new[] { tx0, tx1 }) foreach (var pz in new[] { tz0, tz1 })
            {
                tr.Bloc(0, new Vector3(px, y + 1.3f, pz), new Vector3(0.12f, 2.6f, 0.12f), 0.015f, Quaternion.identity);
                tr.Bloc(1, new Vector3(px, y + 0.12f, pz), new Vector3(0.26f, 0.24f, 0.26f), 0.03f, Quaternion.identity);
            }
            foreach (var pz in new[] { tz0, tz1 }) tr.Bloc(0, new Vector3((tx0 + tx1) / 2, y + 2.66f, pz), new Vector3(tx1 - tx0 + 0.3f, 0.12f, 0.1f), 0.012f, Quaternion.identity);
            for (float px = tx0; px <= tx1 + 0.01f; px += 0.5f) tr.Barre(0, new Vector3(px, y + 2.76f, tz0 - 0.2f), new Vector3(px, y + 2.76f, tz1 + 0.2f), 0.035f, 6);
            var gtr = tr.VersObjet("Treille", t, "panorama_treille", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_ChauxChaude") });
            foreach (var px in new[] { tx0, tx1 }) foreach (var pz in new[] { tz0, tz1 }) { var bc = gtr.AddComponent<BoxCollider>(); bc.center = new Vector3(px, y + 1.2f, pz); bc.size = new Vector3(0.28f, 2.4f, 0.28f); }
            Vent(P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_-93"), t, new Vector3(tx1, y, tz0 + 0.1f), new Vector3(0, 90, 0), 1.0f, "Bougainvillier_Treille_1"), 1f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_3.0_99"), t, new Vector3((tx0 + tx1) / 2, y + 2.8f, tz0), new Vector3(0, 180, 0), 1.1f, "Bougainvillier_Treille_2"), 1.6f, 0.6f);
            Vent(P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_8"), t, new Vector3(tx1, y + 2.8f, (tz0 + tz1) / 2), new Vector3(0, -90, 0), 0.9f, "Bougainvillier_Treille_3"), 1.6f, 0.6f);
            P.Poser(AtelierSB.BancBois(1.6f), t, new Vector3(29.0f, y, tz0 + 0.42f), null, 1f, "Banc_Treille");
            // lanternes sur piliers chaulés
            foreach (var pos in new[] { new Vector3(XT1 - 0.45f, y, ZT1 - 0.45f), new Vector3(XR1 + 0.35f, y, ZR0 - 0.3f) })
            {
                var pil = new GeoSB(1);
                pil.Bloc(0, pos + Vector3.up * 0.6f, new Vector3(0.34f, 1.2f, 0.34f), 0.04f, Quaternion.identity);
                pil.Bloc(0, pos + Vector3.up * 1.23f, new Vector3(0.42f, 0.06f, 0.42f), 0.015f, Quaternion.identity);
                var gp = pil.VersObjet("Pilier", t, $"panorama_pilier_{(int)pos.x}", new[] { M.Get("M_SB_Chaux") }, true);
                var l = P.Poser(ObjetsSB.LanterneMurale(), t, pos + new Vector3(0, 1.5f, 0.17f), new Vector3(0, 180, 0), 0.9f, "Lanterne_Pilier");
            }
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta"), t, new Vector3(XT1 - 0.5f, y, 51.0f), new Vector3(0, 30, 0), 0.95f, "Jarre_Panorama");
            foreach (var (pos, pref) in new[] { (new Vector3(XT1 - 0.4f, y, 55.8f), "Plants/P_Pot_Bougainvillea_1.0_Terracotta"), (new Vector3(33.2f, y, ZT0 + 0.4f), "Plants/P_Pot_Jasmine_1.1_Terracotta"), (new Vector3(XT1 - 0.4f, y, 59.6f), "Plants/P_Pot_Jasmine_0.9_Terracotta") })
                Vent(P.Poser(P.Projet(pref), t, pos, null, 0.9f), 1.2f, 0.8f);

            // ---- au milieu de la terrasse : un vieux pin dans un grand bac chaulé, une banquette ronde autour
            var bacP = new GeoSB(3);
            Vector3 cp0 = new Vector3(31.4f, y, 51.0f);
            bacP.Tour(0, new[] { new Vector2(1.15f, 0), new Vector2(1.18f, 0.42f), new Vector2(1.26f, 0.46f), new Vector2(1.26f, 0.5f), new Vector2(0.95f, 0.5f), new Vector2(0.95f, 0.46f) }, Matrix4x4.Translate(cp0), 28, false, false);
            bacP.Tour(1, new[] { new Vector2(0.95f, 0.46f), new Vector2(0, 0.46f) }, Matrix4x4.Translate(cp0), 28, false, false);
            bacP.Tour(2, new[] { new Vector2(1.27f, 0.5f), new Vector2(1.27f, 0.53f), new Vector2(0.94f, 0.53f) }, Matrix4x4.Translate(cp0), 28, false, false);
            var gbp = bacP.VersObjet("Bac_Pin", t, "panorama_bac_pin", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_Soil"), M.Get("M_SB_Tomettes") });
            var cbp = gbp.AddComponent<CapsuleCollider>(); cbp.center = cp0 + Vector3.up * 0.5f; cbp.radius = 1.28f; cbp.height = 1f;
            Vent(P.Poser(CafeSB.Arbre(0), t, cp0 + Vector3.up * 0.46f, new Vector3(0, 70, 0), 0.62f, "Pin_Terrasse"), 0.5f, 0.4f);
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Mergoum_Red"), t, cp0 + new Vector3(0.9f, 0.53f, -0.7f), new Vector3(0, 40, 0), 0.85f);
            // ---- le vieux pêcheur, sur la pointe, qui regarde la mer
            var pecheur = Habitant(t, "PNJ_LeVieuxPecheur", "M_SB_Robe_Pecheur");
            pecheur.transform.position = new Vector3(CentrePointe.x + 0.75f, y, CentrePointe.z - 0.1f); pecheur.transform.rotation = Quaternion.Euler(0, 105, 0);
            Personnage(pecheur, PersonnageVivant.Activite.Contemplation);
            var cp = pecheur.AddComponent<CapsuleCollider>(); cp.radius = 0.28f; cp.height = 1.76f; cp.center = new Vector3(0, 0.88f, 0);
            Reperes["Pecheur"] = pecheur.transform;
            // ---- goélands, ressac et vent du large
            for (int i = 0; i < 3; i++)
            {
                var gl = P.Poser(CafeSB.Goeland(), t, new Vector3(55f, y - 6f, 45f), null, 1f, $"Goeland_{i}");
                NonStatique(gl);
                var v = gl.AddComponent<VolGoeland>(); v.centre = new Vector3(52f + i * 9f, y - 4f - i * 3f, 44f + i * 6f); v.rayon = 15f + i * 6f; v.vitesse = 5.5f + i;
                v.aileGauche = gl.transform.Find("AileGauche"); v.aileDroite = gl.transform.Find("AileDroite");
                var s = gl.AddComponent<AudioSource>(); s.spatialBlend = 1f; s.minDistance = 6f; s.maxDistance = 70f; s.playOnAwake = false;
                v.cris = Clips("SB_Goeland", 3);
            }
            foreach (var (nom, clip, vol, pos, blend) in new[] { ("Ambiance_Ressac", "SB_Ambiance_Vagues", 0.4f, new Vector3(40f, y - 4f, 50f), 0.5f), ("Ambiance_Vent_Panorama", "SB_Ambiance_Vent", 0.4f, new Vector3(34f, y + 2f, 52f), 0.6f) })
            {
                var go = new GameObject(nom); go.transform.SetParent(t, false); go.transform.position = pos;
                var s = go.AddComponent<AudioSource>(); s.clip = AudioSB.Charger(clip); s.loop = true; s.playOnAwake = true; s.volume = vol; s.spatialBlend = blend; s.minDistance = 8f; s.maxDistance = 45f;
            }
            Reperes["TerrassePanoramique"] = t;
        }

        // ==================================================================== le panorama : village en gradins, coteau, crique, golfe
        static void Panorama()
        {
            var t = Groupe("Panorama_DuGolfe", _env);
            var rng = new System.Random(2027);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // ---- le village qui descend vers la mer : maisons blanches en gradins, portes et fenêtres tournées vers nous
            var mais = new GeoSB(5); // chaux, bleu, sombre, chaux bleutée, vert (jardins)
            var places = new List<Vector2>();
            for (float x = 41f; x < 112f; x += 6.2f)
                for (float z = 8f; z < 92f; z += 6.5f)
                {
                    float px = x + R(-1.6f, 1.6f), pz = z + R(-1.8f, 1.8f);
                    if (rng.NextDouble() < 0.18 + (px - 41f) / 140f) continue;   // plus clairsemé vers le bas
                    float sol = Coteau(px), lx = R(4f, 6.5f), lz = R(4f, 6.5f), h = R(3.2f, 6.2f);
                    float cap = R(-6f, 6f);
                    int m = rng.NextDouble() < 0.25 ? 3 : 0;
                    var q = Quaternion.Euler(0, cap, 0);
                    mais.Bloc(m, new Vector3(px, sol - 2f + (h + 2f) / 2, pz), new Vector3(lx, h + 2f, lz), 0.12f, q);
                    // acrotère : quatre rebords autour du toit-terrasse
                    mais.Bloc(m, new Vector3(px, sol + h + 0.18f, pz) + q * new Vector3(0, 0, lz / 2 - 0.1f), new Vector3(lx, 0.36f, 0.2f), 0.06f, q);
                    mais.Bloc(m, new Vector3(px, sol + h + 0.18f, pz) + q * new Vector3(0, 0, -lz / 2 + 0.1f), new Vector3(lx, 0.36f, 0.2f), 0.06f, q);
                    mais.Bloc(m, new Vector3(px, sol + h + 0.18f, pz) + q * new Vector3(lx / 2 - 0.1f, 0, 0), new Vector3(0.2f, 0.36f, lz), 0.06f, q);
                    mais.Bloc(m, new Vector3(px, sol + h + 0.18f, pz) + q * new Vector3(-lx / 2 + 0.1f, 0, 0), new Vector3(0.2f, 0.36f, lz), 0.06f, q);
                    // façade ouest (face au village haut) : porte et fenêtres
                    Vector3 o = new Vector3(px, sol, pz) + q * new Vector3(-lx / 2 - 0.02f, 0, 0);
                    mais.Bloc(1, o + q * new Vector3(0, 1.0f, R(-1f, 1f)), new Vector3(0.05f, 2.0f, 0.95f), 0.01f, q);
                    for (int w = 0; w < 2; w++) mais.Bloc(rng.NextDouble() < 0.5 ? 1 : 2, o + q * new Vector3(0, h * 0.62f, -lz / 4 + w * lz / 2), new Vector3(0.05f, 0.75f, 0.6f), 0.01f, q);
                    if (rng.NextDouble() < 0.16)
                    {
                        Vector3 cc = new Vector3(px + R(-1f, 1f), sol + h + 0.25f, pz + R(-1f, 1f));
                        mais.Tour(m, new[] { new Vector2(1.2f, 0), new Vector2(1.2f, 0.5f), new Vector2(1.28f, 0.58f), new Vector2(1.1f, 0.62f) }, Matrix4x4.Translate(cc), 8, false, true);
                        mais.Sphere(m, cc + Vector3.up * 0.62f, new Vector3(1.1f, 0.95f, 1.1f), 12);
                    }
                    if (rng.NextDouble() < 0.3) mais.Sphere(4, new Vector3(px + lx / 2 + 1f, sol + 1.2f, pz + R(-2f, 2f)), new Vector3(R(1.3f, 2f), R(1.1f, 1.8f), R(1.3f, 2f)), 8);
                    places.Add(new Vector2(px, pz));
                }
            // un minaret carré et la coupole d'une petite zaouïa, plus bas sur le coteau
            Vector3 mn = new Vector3(66f, Coteau(66f), 30f);
            mais.Bloc(0, mn + Vector3.up * 6f, new Vector3(2.4f, 12f, 2.4f), 0.08f, Quaternion.identity);
            mais.Bloc(0, mn + Vector3.up * 12.3f, new Vector3(3f, 0.4f, 3f), 0.05f, Quaternion.identity);
            mais.Bloc(0, mn + Vector3.up * 13.4f, new Vector3(1.5f, 2f, 1.5f), 0.05f, Quaternion.identity);
            mais.Sphere(0, mn + Vector3.up * 14.4f, new Vector3(0.75f, 0.7f, 0.75f), 10);
            mais.Bloc(2, mn + new Vector3(-1.21f, 10.6f, 0), new Vector3(0.05f, 1.0f, 0.5f), 0.01f, Quaternion.identity);
            Vector3 zw = new Vector3(70f, Coteau(70f), 34f);
            mais.Bloc(0, zw + Vector3.up * 2.5f, new Vector3(6f, 5f, 6f), 0.1f, Quaternion.identity);
            mais.Sphere(0, zw + Vector3.up * 5f, new Vector3(2.6f, 2.3f, 2.6f), 14);
            var gm = mais.VersObjet("VillageEnGradins", t, "panorama_village", new[] { M.Get("M_SB_ToitsLointains"), M.Get("M_SB_BleuVolet"), M.Get("M_SB_Fond"), M.Get("M_SB_ChauxBleutee"), M.Get("M_SB_VerdureLointaine") }, false, true);
            // ---- pins parasols, cyprès, palmiers, oliviers sur le coteau
            int arbres = 0;
            for (int i = 0; i < 400 && arbres < 70; i++)
            {
                float x = R(39f, 132f), z = R(-30f, 110f);
                if (x < 46f && z > 40f && z < 66f) continue;
                if (places.Any(p => Mathf.Abs(p.x - x) < 3.8f && Mathf.Abs(p.y - z) < 3.8f)) continue;
                int sorte = x > 110f ? (rng.NextDouble() < 0.6 ? 0 : 3) : rng.Next(4);
                var a = P.Poser(CafeSB.Arbre(sorte), t, new Vector3(x, Coteau(x) - 0.3f, z), new Vector3(0, R(0, 360), 0), R(0.8f, 1.3f), "Arbre");
                arbres++;
            }
            // ---- la côte : rochers, écume, eaux turquoise ; une crique où les barques sont tirées au sec, une petite jetée de pierre
            float yMer = -80f;
            float Rivage(float z) => 136.6f + Mathf.Sin(z * 0.021f) * 4.5f + Mathf.Sin(z * 0.067f + 1.3f) * 2.2f - (z > -70f && z < -35f ? Mathf.Sin((z + 70f) / 35f * Mathf.PI) * 9f : 0f);
            var cote = new GeoSB(5); // rochers, écume, haut-fond, sable, haut-fond clair
            for (float z = -160f; z < 175f; z += 3.2f)
            {
                float xs = Rivage(z);
                for (int k = 0; k < 2; k++)
                    cote.SphereOrientee(0, new Vector3(xs + R(-2.5f, 1.5f), yMer + R(-0.6f, 0.9f), z + R(-1.2f, 1.2f)), new Vector3(R(1.2f, 3.2f), R(0.8f, 2.2f), R(1.2f, 3f)), Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10)), 6);
            }
            for (float z = -160f; z < 175f; z += 4f)
            {
                float a = Rivage(z), b = Rivage(z + 4f);
                cote.Poly(1, new[] { new Vector3(a + 0.5f, yMer + 0.06f, z), new Vector3(b + 0.5f, yMer + 0.06f, z + 4f), new Vector3(b + 3.2f, yMer + 0.06f, z + 4f), new Vector3(a + 3.2f, yMer + 0.06f, z) }, Vector3.up);
                cote.Poly(4, new[] { new Vector3(a + 2.5f, yMer + 0.045f, z), new Vector3(b + 2.5f, yMer + 0.045f, z + 4f), new Vector3(b + 9f, yMer + 0.045f, z + 4f), new Vector3(a + 9f, yMer + 0.045f, z) }, Vector3.up);
                cote.Poly(2, new[] { new Vector3(a + 2.5f, yMer + 0.04f, z), new Vector3(b + 2.5f, yMer + 0.04f, z + 4f), new Vector3(b + 18f + Mathf.Sin(z * 0.1f) * 3f, yMer + 0.04f, z + 4f), new Vector3(a + 18f + Mathf.Sin((z - 4f) * 0.1f) * 3f, yMer + 0.04f, z) }, Vector3.up);
            }
            // la crique : plage de sable au fond, jetée de blocs, barques tirées au sec
            float zc = -52f, xc = Rivage(zc);
            cote.Poly(3, new[] { new Vector3(xc - 8f, yMer + 0.25f, zc - 10f), new Vector3(xc + 1.5f, yMer + 0.08f, zc - 10f), new Vector3(xc + 1.5f, yMer + 0.08f, zc + 10f), new Vector3(xc - 8f, yMer + 0.25f, zc + 10f) }, Vector3.up);
            for (int i = 0; i < 9; i++) cote.Bloc(0, new Vector3(xc + 2f + i * 1.9f, yMer + 0.4f, zc + 9f + i * 0.4f), new Vector3(2.2f, 1.6f, 2.6f), 0.4f, Quaternion.Euler(0, R(-15, 15), R(-6, 6)));
            var gco = cote.VersObjet("Cote", t, "panorama_cote", new[] { M.Get("M_SB_Rocher"), M.Get("M_SB_Ecume"), M.Get("M_SB_HautFond"), M.Get("M_SB_Sable"), M.Get("M_SB_HautFondClair") }, false, false);
            var barques = new GeoSB(3);
            foreach (var (bx, bz, cap, ech) in new[] { (xc - 4f, zc - 4f, 80f, 1.0f), (xc - 3.2f, zc + 0.5f, 95f, 0.9f), (xc - 4.5f, zc + 4.5f, 70f, 1.05f), (xc + 6f, zc - 2f, 20f, 1.0f) })
            {
                var m = Matrix4x4.TRS(new Vector3(bx, yMer + 0.3f, bz), Quaternion.Euler(0, cap, bx < xc ? 6f : 0f), Vector3.one * ech * 1.6f);
                barques.Prisme(0, new List<Vector2> { new(-2.6f, 0.5f), new(2.9f, 0.6f), new(2.2f, 0f), new(-2.2f, -0.1f) }, -0.75f, 0.75f, m, true, true, true);
                barques.Bloc(1, m.MultiplyPoint3x4(new Vector3(0, 0.52f, 0)), new Vector3(5.6f * ech * 1.6f * 0.8f, 0.1f, 1.3f * ech * 1.6f), 0.02f, Quaternion.Euler(0, cap, 0));
                barques.Barre(2, m.MultiplyPoint3x4(new Vector3(0.3f, 0.5f, 0)), m.MultiplyPoint3x4(new Vector3(0.3f, 3.6f, 0)), 0.1f, 4);
            }
            barques.VersObjet("Barques_Crique", t, "panorama_barques", new[] { M.Get("M_SB_BleuVolet"), M.Get("M_SB_BoisNaturel"), M.Get("M_SB_BoisSombre") }, false, false);
        }

        // ==================================================================== gameplay du café et du panorama
        static void CafeGameplay(Transform cams)
        {
            var journal = Object.FindAnyObjectByType<DiscoveryJournal>();
            var dCafe = Decouverte("DISC_SB_Cafe", "sidibou.cafe", "Le café du village", "Tradition",
                "", false,
                "Am Hamadi essuie un verre sans le quitter des yeux : « Ici, on ne vient pas seulement boire, ya sidi. On vient savoir. Qui s'est marié, quelle barque est rentrée, qui est monté de Tunis. Le café, c'est la gazette du village. »",
                "Le café (qahwa), venu du monde ottoman, se boit déjà au XVIIIe siècle dans les cafés de Tunis et des villages : on s'y retrouve entre hommes pour converser, jouer et écouter la musique. Ce café est une reconstitution inspirée de l'atmosphère du café des Nattes de Sidi Bou Saïd ; ses colonnes rayées de vert et de rouge et ses banquettes couvertes de nattes reprennent le décor que l'on y voit aujourd'hui, dont l'état au XVIIIe siècle n'est pas documenté ici.");
            var dThe = Decouverte("DISC_SB_The", "sidibou.the", "Le thé aux pignons", "Tradition",
                "", false,
                "Le client pousse son verre vers toi : « Goûte. Le thé de Am Hamadi, il le verse de si haut que la mousse monte jusqu'au bord. Et les pignons, c'est pour les invités. »",
                "Attention à l'anachronisme : le thé vert à la menthe, servi avec des pignons de pin d'Alep, est devenu une tradition tunisienne à la fin du XIXe et surtout au XXe siècle. Au XVIIIe siècle, on aurait surtout servi du café, préparé dans une petite cafetière de cuivre (la zezoua visible sur le comptoir). Le service du thé de cette scène est un clin d'œil assumé aux cafés de Sidi Bou Saïd d'aujourd'hui.");
            var dPecheur = Decouverte("DISC_SB_Pecheur", "sidibou.pecheur", "La porte qui regarde la mer", "Indice",
                "« Ce qui s'ouvre sur la ville se ferme sur la mer. »", true,
                "Le vieux pêcheur ne se retourne pas : « Tu cherches les portes, toi aussi ? Mon grand-père disait qu'il y en a une, en bas, au pied de la falaise, là où l'on tire les barques. Une porte que l'on ne voit que depuis l'eau. Descends à la crique, et regarde la falaise quand les barques rentrent. »",
                "Indice de fiction pour la suite de l'aventure. Le dicton est inventé pour le jeu.");
            var dCote = Decouverte("DISC_SB_Cote", "sidibou.cote", "La crique des pêcheurs", "Paysage",
                "", false,
                "Tout en bas, au pied de la falaise, quelques barques bleues sont tirées sur le sable d'une petite crique. Des hommes réparent leurs filets sur les rochers.",
                "Le village est perché sur la falaise du cap Carthage, à une centaine de mètres au-dessus de la mer. Le port de plaisance actuel date du XXe siècle ; au XVIIIe siècle, les barques des pêcheurs sont tirées au sec dans les criques, au pied de la falaise (reconstitution). Les eaux claires et peu profondes près du rivage prennent ces teintes turquoise sous le soleil.");
            if (journal != null) { journal.catalogue.AddRange(new[] { dCafe, dThe, dPecheur, dCote }); EditorUtility.SetDirty(journal); }

            var gcams = cams.Find("Decouvertes");
            var rt = _jeu.Find("Decouvertes");
            void Interaction(string nom, DiscoveryData d, string invite, Vector3 point, Vector3 ancre, Vector3 cam, Vector3 vise, float fov, float portee, float angle = 80f)
            {
                var c = CamFixe(gcams, "CM_Gros_" + nom, cam, vise, fov, 0);
                var go = Groupe("Decouverte_" + nom, rt, point);
                var a = Groupe("Invite", go); a.position = ancre;
                var di = go.gameObject.AddComponent<DiscoveryInteractable>();
                di.discovery = d; di.promptText = invite; di.promptAnchor = a; di.closeUpCamera = c; di.range = portee; di.maxFacingAngle = angle;
            }
            Interaction("Cafetier", dCafe, "Parler au cafetier", new Vector3(18.75f, YE, 58.9f), new Vector3(20.45f, YE + 2.05f, 58.95f),
                new Vector3(18.05f, YE + 1.6f, 57.95f), new Vector3(20.3f, YE + 1.3f, 59.1f), 46f, 2.0f);
            Interaction("The", dThe, "Observer le service du thé", new Vector3(16.3f, YE, 61.35f), new Vector3(16.3f, YE + 0.95f, 62.4f),
                new Vector3(17.0f, YE + 1.05f, 61.45f), new Vector3(16.3f, YE + 0.33f, 62.35f), 40f, 1.8f);
            Vector3 pe = Reperes["Pecheur"].position;
            Interaction("Pecheur", dPecheur, "Parler au vieux pêcheur", pe + new Vector3(-1.25f, 0, 0.5f), pe + Vector3.up * 2.05f,
                pe + new Vector3(-2.0f, 1.65f, 1.4f), pe + new Vector3(0.4f, 1.35f, -0.2f), 46f, 2.0f);
            Interaction("Cote", dCote, "Observer la crique", new Vector3(32.6f, YE, ZT0 + 0.9f), new Vector3(32.6f, YE + 1.2f, ZT0 - 0.1f),
                new Vector3(32.0f, YE + 1.8f, ZT0 + 1.6f), new Vector3(125f, -72f, -48f), 50f, 2.0f, 110f);

            VendeursGameplay(cams, journal);

            // ---- zones de caméra
            var zones = cams.Find("Zones");
            Zone(zones, "Placette", new Vector3((XQ0 + XQ1) / 2, YD + 2f, (44.6f + ZQ1) / 2), new Vector3(XQ1 - XQ0, 5f, ZQ1 - 44.6f), 2, new Vector3(20.9f, YD + 3.3f, 51.0f), new Vector3(15.6f, YD + 1.4f, 50.5f), 58f);
            Zone(zones, "TerrasseCafe", new Vector3((XQ0 + XQ1) / 2, YE + 2f, (ZQ1 + ZTC1) / 2), new Vector3(XQ1 - XQ0, 5f, ZTC1 - ZQ1), 2, new Vector3(21.15f, YE + 2.5f, 52.0f), new Vector3(14.6f, YE + 1.0f, 56.5f), 56f);
            Zone(zones, "Cafe", new Vector3((XI0 + XI1) / 2, YE + 1.7f, (ZTC1 + ZI1) / 2 + 0.2f), new Vector3(XI1 - XI0, 3.4f, ZI1 - ZTC1 - 0.4f), 3, new Vector3(20.7f, YE + 2.8f, 57.7f), new Vector3(14.8f, YE + 0.8f, 62.4f), 62f);
            Zone(zones, "RuellePanoramique", new Vector3((XQ1 + XR1) / 2, YE + 2f, (ZR0 + ZR1) / 2), new Vector3(XR1 - XQ1, 5f, ZR1 - ZR0 + 0.2f), 3, new Vector3(21.05f, YE + 1.95f, 55.55f), new Vector3(33f, YE - 1.0f, 54.4f), 56f);
            Zone(zones, "TerrassePanoramique", new Vector3((XR1 + XT1) / 2, YE + 2f, (ZT0 + ZT1) / 2), new Vector3(XT1 - XR1, 5f, ZT1 - ZT0), 3, new Vector3(27.7f, YE + 3.1f, 59.95f), new Vector3(48f, YE - 7f, 47f), 62f);
            Zone(zones, "LaPointe", new Vector3(36.6f, YE + 2f, 48.2f), new Vector3(4.4f, 5f, 4.4f), 4, new Vector3(33.4f, YE + 3.3f, 52.0f), new Vector3(74f, YE - 19f, 36f), 64f);

            // ---- plans de contrôle qualité
            var qc = cams.Find("_QC");
            CamFixe(qc, "QC_30_Cafe_Exterieur", new Vector3(18.6f, YD + 1.7f, 48.0f), new Vector3(16.6f, YE + 1.8f, 57f), 60f, -10);
            CamFixe(qc, "QC_31_Cafe_Interieur", new Vector3(19.0f, YE + 1.75f, 57.75f), new Vector3(14.6f, YE + 0.8f, 62.6f), 64f, -10);
            CamFixe(qc, "QC_32_The_Detail", new Vector3(16.75f, YE + 0.75f, 61.75f), new Vector3(16.28f, YE + 0.33f, 62.38f), 42f, -10);
            CamFixe(qc, "QC_33_Causeurs", new Vector3(16.2f, YE + 1.45f, 59.4f), new Vector3(13.7f, YE + 0.9f, 60.4f), 54f, -10);
            CamFixe(qc, "QC_34_Cafetier", new Vector3(18.0f, YE + 1.6f, 57.9f), new Vector3(20.3f, YE + 1.2f, 59.2f), 50f, -10);
            CamFixe(qc, "QC_35_TerrasseCafe", new Vector3(20.9f, YE + 1.7f, 52.1f), new Vector3(14.3f, YE + 1.0f, 56f), 60f, -10);
            CamFixe(qc, "QC_36_Ruelle", new Vector3(21.3f, YE + 1.7f, 55.1f), new Vector3(32f, YE - 0.5f, 54.6f), 58f, -10);
            CamFixe(qc, "QC_37_Panorama", new Vector3(30.0f, YE + 1.7f, 56.5f), new Vector3(70f, YE - 12f, 42f), 64f, -10);
            CamFixe(qc, "QC_38_LaPointe_VueSurLaMer", new Vector3(36.4f, YE + 1.7f, 50.4f), new Vector3(90f, YE - 15f, 30f), 66f, -10);
            CamFixe(qc, "QC_39_LaCrique", new Vector3(32.2f, YE + 1.7f, ZT0 + 0.7f), new Vector3(125f, -72f, -48f), 50f, -10);

            // ---- étapes du parcours de test
            var route = _jeu.Find("ParcoursDeTest");
            var etapes = new (string, Vector3)[]
            {
                ("Etape_20_SousLaMaisonDuManar", new Vector3(15.0f, YD, 46.0f)),
                ("Etape_21_LaPlacette", new Vector3(16.9f, YD, 49.8f)),
                ("Etape_21b_Interaction_Mechmoum", Reperes["Achat_Mechmoum"].position),
                ("Etape_22_HautDesMarchesDuCafe", new Vector3(17.0f, YE, 53.9f)),
                ("Etape_23_DansLeCafe", new Vector3(17.0f, YE, 59.6f)),
                ("Etape_24_Interaction_Cafetier", new Vector3(18.75f, YE, 58.9f)),
                ("Etape_25_Interaction_The", new Vector3(16.3f, YE, 61.35f)),
                ("Etape_26_TerrasseDuCafe", new Vector3(18.4f, YE, 55.3f)),
                ("Etape_27_LaRuellePanoramique", new Vector3(24.3f, YE, 55.1f)),
                ("Etape_27b_Interaction_Bambalouni", Reperes["Achat_Bambalouni"].position),
                ("Etape_28_LaTerrassePanoramique", new Vector3(31.2f, YE, 53.0f)),
                ("Etape_29_Interaction_Pecheur", pe + new Vector3(-1.25f, 0, 0.5f)),
                ("Etape_30_Interaction_Cote", new Vector3(32.6f, YE, ZT0 + 0.9f)),
            };
            foreach (var (n, p) in etapes) Groupe(n, route, p);
            var vieux = _jeu.Find("NextDoorSpot"); if (vieux) Object.DestroyImmediate(vieux.gameObject);
            Groupe("NextDoorSpot", _jeu, new Vector3(XT1 - 1.2f, YE, ZT0 + 0.8f));   // la suite : la descente vers la crique
        }
    }
}

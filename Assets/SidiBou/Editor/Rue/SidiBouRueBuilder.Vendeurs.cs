using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;
using P = PortesDeTunisie.SidiBou.EditorTools.PrefabSB;
using A = PortesDeTunisie.SidiBou.EditorTools.ArchiSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// LES MARCHANDS DE RUE — identité de Sidi Bou Saïd (cahier « authenticité », plan validé le 2026-12-03).
    ///   Le marchand de bambalouni : sa petite boutique ouvre sur la ruelle qui part de la place du café vers la falaise
    ///   (dans le jeu, l'équivalent de la rue Hédi Zarrouk). Comptoir maçonné sur la rue : la grande poêle sur son foyer,
    ///   le plateau de cuivre chargé d'anneaux dorés, le plat de sucre ; derrière, la gasaa où lève la pâte, les sacs, les jarres
    ///   d'huile, les pains de sucre. Un client attend son beignet devant le comptoir.
    ///   Les marchands de mechmoum : l'un au pied des marches du café (placette), l'autre qui va et vient sur la terrasse panoramique.
    /// Reconstitution XVIIIe : pas d'enseigne, pas d'objet moderne ; l'âge du mot « bambalouni » est signalé comme incertain.
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        static FriturierBambalouni _friturier;
        static PersonnageVivant _jasmin1, _jasmin2;

        // ==================================================================== la boutique du marchand de bambalouni
        static void BoutiqueBambalouni(Facade f, A.Ouverture baie)
        {
            var cadre = new GeoSB(1);
            A.EncadrementChaux(cadre, 0, baie, 0.13f, 0.035f, false);
            cadre.VersObjet("Encadrement_Beignets", f.t, "beignets_cadre", new[] { M.Get("M_SB_Chaux") });
            var t = Interieur(f, "beignets", baie, 2.3f, "M_SB_Tomettes");
            t.name = "Boutique_Bambalouni";
            float zf = 0.3f + 2.3f;   // nu du mur du fond

            // ---- le comptoir maçonné, à cheval sur l'épaisseur du mur : foyer sous la poêle (à droite du marchand), plateau et sucre
            var c = new GeoSB(5); // chaux, bois, pierre, fond du foyer, braises
            c.Bloc(0, new Vector3(0, 0.42f, 0.13f), new Vector3(1.5f, 0.84f, 0.52f), 0.03f, Quaternion.identity);
            c.Bloc(1, new Vector3(0.3f, 0.862f, 0.13f), new Vector3(0.9f, 0.045f, 0.58f), 0.01f, Quaternion.identity);
            c.Bloc(2, new Vector3(-0.45f, 0.86f, 0.13f), new Vector3(0.62f, 0.04f, 0.58f), 0.012f, Quaternion.identity);
            // la bouche du foyer, sur la rue : un petit arc sombre où rougeoient les braises
            var bouche = GeoSB.ContourArc(0.34f, 0.2f, 0f, 16);
            c.Prisme(3, bouche, -0.005f, 0.01f, Matrix4x4.TRS(new Vector3(-0.45f, 0.08f, -0.132f), Quaternion.identity, Vector3.one), true, true, false);
            for (int i = 0; i < 7; i++) c.Sphere(4, new Vector3(-0.56f + i * 0.035f, 0.1f + (i % 2) * 0.015f, -0.1f), new Vector3(0.022f, 0.014f, 0.02f), 6);
            c.Bloc(2, new Vector3(-0.45f, 0.06f, -0.13f), new Vector3(0.42f, 0.04f, 0.03f), 0.006f, Quaternion.identity);   // seuil du foyer
            // banc maçonné derrière, à droite du marchand : la jatte de pâte
            c.Bloc(0, new Vector3(-0.62f, 0.3f, 0.82f), new Vector3(0.5f, 0.6f, 0.5f), 0.03f, Quaternion.identity);
            var gc = c.VersObjet("Comptoir", t, "beignets_comptoir", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_PierreTaille"), M.Get("M_SB_Fond"), M.Get("M_SB_Braise") }, true);
            var lueur = Groupe("Lueur_Foyer", t, new Vector3(-0.45f, 0.18f, -0.05f)).gameObject.AddComponent<Light>();
            lueur.type = LightType.Point; lueur.color = new Color(1f, 0.48f, 0.18f); lueur.intensity = 0.7f; lueur.range = 1.4f; lueur.shadows = LightShadows.None;

            // ---- la poêle, son huile qui frémit, la vapeur, le grésillement
            var poele = P.Poser(VendeursSB.Poele(), t, new Vector3(-0.42f, 0.88f, 0.12f), new Vector3(0, 20, 0), 1f, "Poele");
            NonStatique(poele);
            var centre = Groupe("CentrePoele", poele.transform, new Vector3(0, 0.066f, 0));
            var huile = Groupe("Fremissement", poele.transform, new Vector3(0, 0.0665f, 0));
            var gb = new GeoSB(1); gb.Sphere(0, Vector3.zero, Vector3.one, 6);
            var mBulle = gb.VersMaillage("beignets_bulle");
            for (int i = 0; i < 22; i++)
            {
                var b = new GameObject($"Bulle_{i}"); b.transform.SetParent(huile, false); b.transform.localScale = Vector3.one * 0.004f;
                b.transform.localPosition = new Vector3(Mathf.Cos(i * 2.4f), 0, Mathf.Sin(i * 2.4f)) * (0.04f + (i % 5) * 0.035f);
                b.AddComponent<MeshFilter>().sharedMesh = mBulle;
                var mr = b.AddComponent<MeshRenderer>(); mr.sharedMaterial = M.Get("M_SB_Ecume"); mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            var fr = huile.gameObject.AddComponent<FremissementHuile>(); fr.rayon = 0.2f; fr.tailleBulle = 0.007f;
            var sf = huile.gameObject.AddComponent<AudioSource>();
            sf.clip = AudioSB.Charger("SB_Friture"); sf.loop = true; sf.playOnAwake = true; sf.spatialBlend = 1f; sf.minDistance = 1.2f; sf.maxDistance = 13f; sf.volume = 0.55f;
            sf.rolloffMode = AudioRolloffMode.Linear;
            fr.gresillement = sf;
            Vapeur(t, new Vector3(-0.42f, 1.0f, 0.12f));

            // ---- le plateau de cuivre (huit places) et le plat de sucre
            var pl = new GeoSB(1);
            pl.Tour(0, new[] { new Vector2(0f, 0.002f), new Vector2(0.17f, 0f), new Vector2(0.19f, 0.018f), new Vector2(0.196f, 0.024f), new Vector2(0.188f, 0.026f), new Vector2(0.17f, 0.008f), new Vector2(0f, 0.008f) }, Matrix4x4.identity, 40, false, false);
            var gpl = pl.VersObjet("Plateau_Cuivre", t, "beignets_plateau", new[] { M.Get("M_Copper") });
            gpl.transform.localPosition = new Vector3(0.45f, 0.885f, 0.07f);
            var places = new List<Transform>();
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + 0.3f; places.Add(Groupe($"Place_{i}", gpl.transform, new Vector3(Mathf.Cos(a) * 0.105f, 0.008f, Mathf.Sin(a) * 0.105f))); }
            places.Add(Groupe("Place_6", gpl.transform, new Vector3(0.03f, 0.036f, 0.02f)));
            places.Add(Groupe("Place_7", gpl.transform, new Vector3(-0.05f, 0.05f, -0.03f)));
            foreach (var p in places) p.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f));
            var sucre = P.Poser(VendeursSB.PlatDeSucre(), t, new Vector3(0.06f, 0.885f, 0.25f), null, 1f, "Plat_De_Sucre");

            // ---- derrière le marchand : la jatte, les sacs, les jarres d'huile, l'étagère, les pains de sucre
            var jatte = P.Poser(VendeursSB.JatteDePate(), t, new Vector3(-0.62f, 0.6f, 0.82f), new Vector3(0, 40, 0), 1f, "Jatte_De_Pate");
            P.Poser(VendeursSB.Sac(0.55f), t, new Vector3(0.75f, 0, 2.15f), new Vector3(0, 20, 0), 1f, "Sac_Semoule");
            P.Poser(VendeursSB.Sac(0.45f), t, new Vector3(0.35f, 0, 2.3f), new Vector3(0, 80, 0), 1f, "Sac_Farine");
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta"), t, new Vector3(-0.75f, 0, 2.15f), new Vector3(0, 15, 0), 1f, "Jarre_Huile");
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta_Pale"), t, new Vector3(-0.3f, 0, 2.3f), new Vector3(0, 70, 0), 0.8f, "Jarre_Huile_2");
            Etagere(t, 1.6f, 1.4f, 2.3f, new[] { "Pottery/P_Earth_pitcher_Terracotta_Dark", "Pottery/P_Earth_pot_Terracotta", "Pottery/P_Earth_pitcher_Terracotta" }, 0.75f);
            P.Poser(VendeursSB.PainDeSucre(), t, new Vector3(0.62f, 1.4f, zf - 0.14f), null, 1f, "Pain_De_Sucre");
            P.Poser(VendeursSB.PainDeSucre(), t, new Vector3(0.48f, 1.4f, zf - 0.13f), new Vector3(0, 60, 0), 0.9f, "Pain_De_Sucre_2");
            P.Poser(P.Projet("Props/P_Basket_0.9"), t, new Vector3(0.75f, 0, 1.2f), new Vector3(0, 10, 0), 0.8f, "Panier");

            // ---- le modèle de beignet (inactif) et la baguette, pour le marchand
            var modele = P.Poser(VendeursSB.Bambalouni(0), t, new Vector3(0, -2f, 0), null, 1f, "Bambalouni_Modele");
            NonStatique(modele); modele.SetActive(false);
            var baguette = P.Poser(VendeursSB.Baguette(), t, new Vector3(-0.2f, 1f, 0.6f), null, 1f, "Baguette");
            NonStatique(baguette);

            // ---- le marchand : chemise de coton écru, tablier blanc, debout derrière son comptoir, face à la ruelle
            var go = Habitant(t, "PNJ_LeMarchandDeBambalouni", "M_SB_Robe_Friturier", "M_SB_Tablier_Blanc");
            go.transform.localPosition = new Vector3(-0.05f, 0, 0.72f); go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var corps = go.transform.Find("Visual/Body");
            var src = go.AddComponent<AudioSource>(); src.spatialBlend = 1f; src.minDistance = 1f; src.maxDistance = 10f; src.volume = 0.7f; src.playOnAwake = false;
            var f2 = go.AddComponent<FriturierBambalouni>();
            f2.corps = corps; f2.tete = corps?.Find("Head"); f2.brasGauche = corps?.Find("ArmLeft"); f2.brasDroit = corps?.Find("ArmRight");
            f2.jatte = jatte.transform; f2.centrePoele = centre; f2.sucrier = sucre.transform; f2.rayonPoele = 0.24f;
            f2.placesPlateau = places.ToArray(); f2.modele = modele; f2.baguette = baguette.transform;
            f2.sonGestes = src; f2.plouf = Clips("SB_Plouf", 3); f2.sucre = Clips("SB_Sucre", 2);
            _friturier = f2;

            // ---- le client qui attend son beignet, devant le comptoir, contre le mur
            var cl = Habitant(t, "PNJ_LeClientDuBeignet", "M_SB_Robe_Client");
            cl.transform.localPosition = new Vector3(1.08f, 0, -0.42f); cl.transform.localRotation = Quaternion.Euler(0, -50f, 0);
            var cap = cl.AddComponent<CapsuleCollider>(); cap.radius = 0.24f; cap.height = 1.76f; cap.center = new Vector3(0, 0.88f, 0);
            cl.layer = 2;   // hors du NavMesh (rayon d'agent 0,5 m : il fermerait la ruelle), la collision avec le voyageur reste
            Personnage(cl, PersonnageVivant.Activite.Degustation);
            var cv = cl.GetComponent<PersonnageVivant>();
            f2.client = cl.transform; f2.clientVivant = cv;
            Reperes["Bambalouni"] = t;
        }

        /// <summary>Vapeur d'huile chaude au-dessus de la poêle : quelques volutes pâles qui montent et se dissipent.</summary>
        static void Vapeur(Transform parent, Vector3 pos)
        {
            var go = Groupe("Vapeur", parent, pos).gameObject;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.25f); main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.97f, 0.92f, 0.07f), new Color(1f, 0.95f, 0.88f, 0.04f));
            main.maxParticles = 40; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var em = ps.emission; em.rateOverTime = 9f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.18f; sh.rotation = new Vector3(-90, 0, 0);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.12f; noise.frequency = 0.6f; noise.scrollSpeed = 0.3f;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M.Get("M_Dust"); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        // ==================================================================== les marchands de mechmoum
        static void VendeursDeJasmin()
        {
            var t = Groupe("Marchands_De_Jasmin", _env);
            var plateau = VendeursSB.PlateauMechmoum();
            var bouquet = VendeursSB.Mechmoum();

            PersonnageVivant Vendeur(string nom, string robe, Vector3 pos, float lacet, bool ambulant)
            {
                var go = Habitant(t, nom, robe);
                go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, lacet, 0);
                var corps = go.transform.Find("Visual/Body");
                var v = go.AddComponent<PersonnageVivant>(); v.activite = PersonnageVivant.Activite.VenteDeJasmin; v.decalage = ambulant ? 3f : 0f;
                v.corps = ambulant ? null : corps; v.tete = corps?.Find("Head"); v.brasGauche = corps?.Find("ArmLeft"); v.brasDroit = corps?.Find("ArmRight");
                var pl = P.Poser(plateau, go.transform, new Vector3(0.1f, 1.0f, 0.4f), null, 1f, "Plateau_Mechmoums"); NonStatique(pl);
                var bq = P.Poser(bouquet, go.transform, new Vector3(-0.2f, 1.1f, 0.4f), null, 1.05f, "Mechmoum_Presente"); NonStatique(bq);
                v.plateau = pl.transform; v.bouquetPresente = bq.transform;
                if (!ambulant) { var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.26f; cap.height = 1.76f; cap.center = new Vector3(0, 0.88f, 0); go.layer = 2; }
                return v;
            }
            // au pied des marches du café, côté ouest : il tourne le dos au mur de soutènement et regarde ceux qui arrivent du passage
            _jasmin1 = Vendeur("PNJ_LeMarchandDeJasmin", "M_SB_Robe_Jasmin", new Vector3(14.35f, YD, 50.75f), 150f, false);
            var petales = P.Poser(P.Projet("Props/P_JasminePetals"), t, new Vector3(14.6f, YD + 0.005f, 50.35f), new Vector3(0, 40, 0), 0.5f, "Fleurs_Tombees");
            // le second va et vient sur la terrasse panoramique, entre la treille et la rambarde
            _jasmin2 = Vendeur("PNJ_LeMarchandDeJasmin_Ambulant", "M_SB_Robe_Jasmin2", new Vector3(29.0f, YE, 54.0f), 60f, true);
            var go2 = _jasmin2.gameObject; var c2 = go2.transform.Find("Visual/Body");
            var pr = go2.AddComponent<Promeneur>();
            pr.points = new[] { new Vector3(29.0f, YE, 54.0f), new Vector3(33.2f, YE, 56.0f), new Vector3(36.7f, YE, 56.0f) };
            pr.vitesse = 0.7f; pr.pause = 6f;
            pr.corps = c2; pr.piedGauche = c2?.Find("FootLeft"); pr.piedDroit = c2?.Find("FootRight");   // bras et tête : tenus par la vente
            var sp = go2.AddComponent<AudioSource>(); sp.spatialBlend = 1f; sp.minDistance = 1f; sp.maxDistance = 8f; sp.playOnAwake = false;
            pr.pas = Clips("SB_Pas", 3);
            Reperes["MarchandJasmin"] = _jasmin1.transform;
        }

        // ==================================================================== gameplay : acheter, goûter, porter le jasmin
        static void VendeursGameplay(Transform cams, DiscoveryJournal journal)
        {
            var dBeignet = Decouverte("DISC_SB_Bambalouni", "sidibou.bambalouni", "Le bambalouni", "Tradition",
                "", false,
                "Am Béchir sort l'anneau de l'huile au bout de sa baguette, le roule dans le sucre et te le tend dans un bout de papier : « Sokhn, sokhn ! Fais attention, ya wlidi, il sort de la poêle. Ça se mange comme ça, en marchant, les doigts pleins de sucre. Bsahtek ! Celui qui repart de Sidi Bou Saïd sans sucre sur les doigts, c'est qu'il n'est jamais venu. »",
                "Le bambalouni est un beignet en anneau : une pâte levée, souple, que l'on étire à la main, que l'on frit dans l'huile puis que l'on roule dans le sucre, et qui se mange chaud, dans la rue. Ses marchands font aujourd'hui partie du paysage de Sidi Bou Saïd, qui en a fait l'une de ses spécialités. Les beignets frits sont anciens dans tout le Maghreb, mais l'origine et l'âge exacts du nom « bambalouni » ne sont pas établis ici (on le rapproche souvent de l'italien bombolone) : cette boutique du XVIIIe siècle est une reconstitution plausible, non un fait documenté. Le sucre s'achetait alors en pains coniques enveloppés de papier bleu, comme ceux de l'étagère.");
            var dJasmin = Decouverte("DISC_SB_Mechmoum", "sidibou.mechmoum", "Le mechmoum", "Tradition",
                "", false,
                "Am Hédi choisit un bouquet sur son plateau et le fait tourner sous ton nez : « Mechmoum, ya sidi ! Cueilli ce matin, avant le soleil. Le jasmin, on le cueille en boutons : il s'ouvrira ce soir et sentira toute la nuit. Mets-le derrière l'oreille, comme les hommes d'ici. Comme ça, tout le village saura que tu es passé par Sidi Bou Saïd. »",
                "Le mechmoum est un petit bouquet de jasmin : les boutons, cueillis au petit matin, sont piqués un à un sur de fines tiges, puis serrés en un dôme lié d'un fil. Ils s'ouvrent le soir et parfument la nuit. Les hommes le portent derrière l'oreille ; on l'offre, on le respire en marchant. D'après les historiens cités par la presse tunisienne, le jasmin aurait été apporté du Proche-Orient au XVIe siècle, et la tradition des marchands ambulants se transmet depuis des générations ; sa forme exacte au XVIIIe siècle n'est pas documentée ici : ces vendeurs sont une reconstitution.");
            if (journal != null) { journal.catalogue.AddRange(new[] { dBeignet, dJasmin }); EditorUtility.SetDirty(journal); }

            var gcams = cams.Find("Decouvertes");
            var rt = _jeu.Find("Decouvertes");
            var piecettes = Clips("SB_Piecettes", 2);
            var modeleJasmin = P.Poser(VendeursSB.Mechmoum(), _jeu, new Vector3(0, -5f, 0), null, 1f, "Mechmoum_Modele");
            NonStatique(modeleJasmin); modeleJasmin.SetActive(false);
            Groupe("MechmoumPorte", _jeu).gameObject.AddComponent<MechmoumPorte>().modele = modeleJasmin;

            AchatAuVendeur Achat(string nom, AchatAuVendeur.Sorte sorte, DiscoveryData d, string invite, Transform parent, Vector3 point, Vector3 ancre, Transform vendeur, Vector3? cam, Vector3 vise, float fov)
            {
                var go = Groupe("Achat_" + nom, parent ?? rt); go.position = point;
                var a = Groupe("Invite", go); a.position = ancre;
                var ach = go.gameObject.AddComponent<AchatAuVendeur>();
                ach.sorte = sorte; ach.discovery = d; ach.promptText = invite; ach.promptAnchor = a; ach.range = 1.9f; ach.maxFacingAngle = 85f;
                ach.vendeur = vendeur; ach.modeleMechmoum = modeleJasmin; ach.piecettes = piecettes;
                var s = go.gameObject.AddComponent<AudioSource>(); s.spatialBlend = 0.6f; s.playOnAwake = false; ach.son = s;
                if (cam.HasValue) ach.closeUpCamera = CamFixe(gcams, "CM_Gros_" + nom, cam.Value, vise, fov, 0);
                Reperes["Achat_" + nom] = go;
                return ach;
            }
            // ---- le bambalouni : le voyageur se tient dans la ruelle, face au comptoir
            var bt = Reperes["Bambalouni"];
            var aB = Achat("Bambalouni", AchatAuVendeur.Sorte.Bambalouni, dBeignet, "Acheter un bambalouni", null,
                bt.TransformPoint(new Vector3(0.4f, 0, -0.95f)), bt.TransformPoint(new Vector3(0.35f, 1.95f, -0.1f)), _friturier.transform,
                // gros plan par-dessus l'épaule du marchand, depuis le fond de la boutique : le visage du voyageur, sa main droite,
                // les pièces, le beignet qui passe de main à main
                bt.TransformPoint(new Vector3(0.58f, 1.9f, 1.2f)), bt.TransformPoint(new Vector3(0.12f, 1.28f, -0.4f)), 46f);
            aB.friturier = _friturier;
            // il s'avance contre le comptoir, devant le plateau (le marchand vient l'y servir), face à la boutique
            var poste = Groupe("Poste", aB.transform); poste.position = bt.TransformPoint(new Vector3(0.22f, 0, -0.47f)); poste.rotation = bt.rotation;
            aB.poste = poste;
            var pc = P.Poser(VendeursSB.Piecettes(), aB.transform, Vector3.zero, null, 1f, "Piecettes_Modele");
            NonStatique(pc); pc.SetActive(false);
            aB.modelePiecettes = pc;
            aB.croque = Clips("SB_Croque", 2);
            // regarder la boutique : accoudé au comptoir côté poêle, le regard promené librement dans la boutique
            {
                var gr = Groupe("Regarder_Bambalouni", rt); gr.position = bt.TransformPoint(new Vector3(-0.6f, 0, -0.85f));
                var an = Groupe("Invite", gr); an.position = bt.TransformPoint(new Vector3(-0.45f, 1.75f, -0.15f));
                var ra = gr.gameObject.AddComponent<RegarderAutour>();
                ra.promptText = "Regarder la boutique"; ra.promptAnchor = an; ra.range = 1.9f; ra.maxFacingAngle = 85f;
                ra.regard = CamFixe(gcams, "CM_Regard_Bambalouni", bt.TransformPoint(new Vector3(-0.05f, 1.64f, -0.5f)), bt.TransformPoint(new Vector3(0f, 1.15f, 1.6f)), 62f, 0);
                ra.lacetMax = 38f; ra.tangageBas = 40f; ra.tangageHaut = 18f; ra.champ = 60f;
                Reperes["Regarder_Bambalouni"] = gr;
            }
            // zone de caméra devant la boutique : depuis l'autre côté de la ruelle, la boutique entière, sa poêle, son plateau
            Zone(cams.Find("Zones"), "Bambalouni", bt.TransformPoint(new Vector3(0, 2f, -0.95f)), new Vector3(2.8f, 5f, 1.9f), 4,
                bt.TransformPoint(new Vector3(-1.55f, 1.8f, -1.62f)), bt.TransformPoint(new Vector3(0.15f, 1.1f, 0.7f)), 62f);
            // ---- le mechmoum, au pied des marches du café
            var v1 = _jasmin1.transform;
            var aJ = Achat("Mechmoum", AchatAuVendeur.Sorte.Mechmoum, dJasmin, "Acheter un mechmoum", null,
                v1.position + v1.forward * 1.0f, v1.position + Vector3.up * 2.05f, v1,
                v1.position + v1.forward * 2.1f + v1.right * 0.9f + Vector3.up * 1.6f, v1.position + v1.forward * 0.5f + Vector3.up * 1.25f, 48f);
            aJ.vendeurJasmin = _jasmin1;
            // ---- le second marchand, ambulant : l'achat le suit (pas de gros plan, la caméra de la terrasse le cadre)
            var v2 = _jasmin2.transform;
            var aJ2 = Achat("Mechmoum_Ambulant", AchatAuVendeur.Sorte.Mechmoum, dJasmin, "Acheter un mechmoum", v2,
                v2.position + v2.forward * 0.9f, v2.position + Vector3.up * 2.05f, v2, null, Vector3.zero, 0f);
            aJ2.vendeurJasmin = _jasmin2;
            aJ2.interactionPoint = v2;
            Reperes.Remove("Achat_Mechmoum_Ambulant");

            // ---- plans de contrôle qualité
            var qc = cams.Find("_QC");
            CamFixe(qc, "QC_46_Bambalouni_Comptoir", bt.TransformPoint(new Vector3(0.25f, 1.5f, -1.45f)), bt.TransformPoint(new Vector3(-0.1f, 1.0f, 0.4f)), 56f, -10);
            CamFixe(qc, "QC_47_Bambalouni_Poele", bt.TransformPoint(new Vector3(-0.1f, 1.35f, -0.55f)), bt.TransformPoint(new Vector3(-0.42f, 0.9f, 0.12f)), 40f, -10);
            CamFixe(qc, "QC_48_Bambalouni_Ruelle", new Vector3(21.6f, YE + 1.65f, 54.6f), bt.TransformPoint(new Vector3(0.2f, 1.1f, 0.2f)), 55f, -10);
            CamFixe(qc, "QC_49_Mechmoum_Placette", new Vector3(17.4f, YD + 1.6f, 48.2f), v1.position + Vector3.up * 1.2f, 50f, -10);
            CamFixe(qc, "QC_50_Mechmoum_Plateau", v1.position + v1.forward * 0.85f + Vector3.up * 1.45f, v1.TransformPoint(new Vector3(0.15f, 1.0f, 0.45f)), 34f, -10);
            CamFixe(qc, "QC_51_Mechmoum_Ambulant", new Vector3(28.2f, YE + 1.7f, 58.6f), new Vector3(32.5f, YE + 1.1f, 55.2f), 54f, -10);
        }
    }
}

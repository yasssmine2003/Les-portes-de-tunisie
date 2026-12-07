using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// L'arrivée à Sidi Bou Saïd (jalon « Médina → Sidi Bou ») : la baie cintrée du mur sud, en bas de la rue des artisans,
    /// reçoit une porte à deux vantaux bleus cloutés de noir, sur gonds, sous un tympan fixe à rayons de fer. Derrière, un court
    /// passage où brille la même lumière chaude que derrière Bab el Bhar : c'est par là que le voyageur arrive de la médina.
    /// Le point d'arrivée (ArrivalPoint) pose le voyageur sur le seuil, joue la sortie, la porte qui se referme, un plan sur la
    /// rue, puis ouvre le chapitre (titre, carnet, objectif).
    /// Repère de la porte : celui du mur sud (FacadeLibre « Mur_Sud ») : origine au nu du mur, -Z local vers la rue (+Z monde).
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        const float LargeurBaieSud = 2.2f, NaissanceBaieSud = 2.3f, OutreBaieSud = 0.1f, TableauBaieSud = 0.6f;
        const float ProfPassageSud = 2.5f, ZVantauxSud = 0.3f;

        /// <summary>Porte d'arrivée dans la baie du mur sud, et passage lumineux derrière.</summary>
        static void PorteDArrivee(Transform mur)
        {
            var t = Groupe("Porte_Arrivee", mur);
            var d = new PorteSB { Id = "Arrivee", Largeur = LargeurBaieSud / 2f, Naissance = NaissanceBaieSud, Cintree = false, Vantail = "M_SB_BleuPorte",
                                  Motif = MotifClous.Panneaux, DeuxAnneaux = false, RayonClou = 0.015f, Tableau = ZVantauxSud };
            const float ep = 0.085f, seuil = 0.1f;
            // ---- seuil de pierre
            var gs = new GeoSB(1);
            gs.Bloc(0, new Vector3(0, seuil / 2f, ZVantauxSud - 0.05f), new Vector3(LargeurBaieSud + 0.1f, seuil, TableauBaieSud + 0.1f), 0.02f, Quaternion.identity);
            var seuilGo = gs.VersObjet("Seuil", t, "arrivee_seuil", new[] { M.Get("M_SB_PierreMarche") });
            // le sol continu sous la baie : sans lui, une bande de 60 cm entre le pavé de la rue et le passage n'a pas de collision
            var sc = seuilGo.AddComponent<BoxCollider>();
            sc.center = new Vector3(0, -0.05f, (TableauBaieSud - 0.5f) / 2f + 0.05f); sc.size = new Vector3(LargeurBaieSud + 0.3f, 0.3f, TableauBaieSud + 0.6f);

            // ---- les deux vantaux sur leurs gonds
            for (int s = -1; s <= 1; s += 2)
            {
                bool gauche = s < 0;
                var gond = Groupe(gauche ? "Gond_Gauche" : "Gond_Droit", t, new Vector3(s * LargeurBaieSud / 2f, seuil, ZVantauxSud));
                var v = PortesSB.Vantail(d, $"arrivee_vantail_{(gauche ? "g" : "d")}");
                v.transform.SetParent(gond, false);
                float lw = d.Largeur - 0.01f, lh = d.Naissance - 0.12f;
                v.transform.localPosition = new Vector3(-s * lw / 2f, 0, 0);
                var bc = v.AddComponent<BoxCollider>(); bc.center = new Vector3(0, lh / 2f, -ep / 2f); bc.size = new Vector3(lw, lh, ep + 0.04f);
                // ferrures : un anneau heurtoir au bord de rencontre, une poignée sur le vantail droit
                var g = new GeoSB(1);
                float zf = -ep - 0.026f, xm = gauche ? lw / 2f - 0.2f : -(lw / 2f - 0.2f);
                Anneau(g, new Vector3(xm, 1.46f, zf), 0.07f);
                if (!gauche) g.Tore(0, 0.035f, 0.005f, Matrix4x4.TRS(new Vector3(xm, 1.12f, zf - 0.02f), Quaternion.Euler(5, 0, 0), Vector3.one), 16, 5);
                g.VersObjet("Ferrures", v.transform, $"arrivee_ferrures_{(gauche ? "g" : "d")}", new[] { M.Get("M_SB_FerNoir") });
                // crapaudine et collier
                g = new GeoSB(1);
                g.Tour(0, new[] { new Vector2(0.04f, 0), new Vector2(0.04f, 0.05f), new Vector2(0, 0.05f) }, Matrix4x4.Translate(new Vector3(0, -0.03f, -ep / 2f)), 10, false, true);
                g.Tour(0, new[] { new Vector2(0.032f, 0), new Vector2(0.032f, 0.07f), new Vector2(0, 0.07f) }, Matrix4x4.Translate(new Vector3(0, lh - 0.1f, -ep / 2f)), 10, false, true);
                g.VersObjet("Pivot", gond, $"arrivee_pivot", new[] { M.Get("M_SB_FerNoir") });
                foreach (var tr in gond.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, 0);
            }

            // ---- tympan fixe : planche peinte, traverse, rayons de fer (claire-voie)
            var c = GeoSB.ContourArc(LargeurBaieSud - 0.01f, NaissanceBaieSud, OutreBaieSud, 32);
            var tymp = new List<Vector2>(); for (int i = 2; i < c.Count; i++) tymp.Add(c[i]);
            var gt = new GeoSB(2);
            gt.Prisme(0, tymp, -ep, 0, Matrix4x4.Translate(new Vector3(0, 0, ZVantauxSud)), true, true, true, new Vector2(0, NaissanceBaieSud + 0.05f));
            gt.Bloc(0, new Vector3(0, NaissanceBaieSud - 0.02f, ZVantauxSud - ep - 0.02f), new Vector3(LargeurBaieSud, 0.13f, 0.05f), 0.01f, Quaternion.identity);
            var ga = ArchiSB.GeoArc.De(LargeurBaieSud, NaissanceBaieSud, OutreBaieSud);
            var cen = new Vector3(0, NaissanceBaieSud + 0.06f, ZVantauxSud - ep - 0.01f);
            for (int k = 1; k < 8; k++)
            {
                float a = Mathf.PI * k / 8f; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                gt.Barre(1, cen + dir * 0.12f, cen + dir * (ga.R - 0.08f), 0.011f, 5);
            }
            gt.Sphere(1, cen, new Vector3(0.05f, 0.05f, 0.03f), 8);
            gt.VersObjet("Tympan", t, "arrivee_tympan", new[] { M.Get("M_SB_BleuPorte"), M.Get("M_SB_FerNoir") });

            // ---- le passage : la lumière de la médina (même matériau que derrière Bab el Bhar)
            var p = Groupe("Passage_DeLaMedina", t);
            float z0 = TableauBaieSud, z1 = TableauBaieSud + ProfPassageSud, hw = LargeurBaieSud / 2f + 0.05f, H = 3.6f;
            var gp = new GeoSB(1);
            gp.Bloc(0, new Vector3(0, -0.1f, (z0 + z1) / 2f), new Vector3(hw * 2 + 0.3f, 0.2f, z1 - z0 + 0.4f), 0.01f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f }) gp.Bloc(0, new Vector3(sx * (hw + 0.12f), H / 2f, (z0 + z1) / 2f), new Vector3(0.24f, H, z1 - z0), 0.01f, Quaternion.identity);
            gp.Bloc(0, new Vector3(0, H + 0.1f, (z0 + z1) / 2f), new Vector3(hw * 2 + 0.5f, 0.2f, z1 - z0), 0.01f, Quaternion.identity);
            gp.VersObjet("Passage", p, "arrivee_passage", new[] { M.Get("M_SB_Chaux") }, true);
            var lum = new GeoSB(1);
            lum.Bloc(0, new Vector3(0, H / 2f, z1 - 0.03f), new Vector3(hw * 2 + 0.1f, H, 0.04f), 0, Quaternion.identity);
            var glow = lum.VersObjet("LumiereDeLaMedina", p, "arrivee_lumiere", new[] { MedinaDoors.BabSeaLight() }, false, false);
            GameObjectUtility.SetStaticEditorFlags(glow, 0);
            var lgo = Groupe("Lumiere_Passage", p, new Vector3(0, 1.9f, z1 - 0.8f));
            var l = lgo.gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.93f, 0.8f); l.range = 7f; l.intensity = 0f; l.shadows = LightShadows.None; l.enabled = false;
            // le fond du passage arrête le voyageur (les vantaux, eux, ont leurs propres collisions)
            Bloqueur("Fond_Passage_Collision", p, new Vector3(0, 1.5f, z1 + 0.1f), new Vector3(hw * 2, 3f, 0.3f));
            // ---- le signe de Tunis : un panneau de carreaux de Qallaline (la faïence des ateliers de la médina) dans un cadre de pierre,
            //      scellé à côté de la porte : la porte des gens qui montent de Tunis
            var pq = new GeoSB(2);
            // une bande verticale de deux carreaux (30 × 60 cm) : la place entre la baie et le mur de la ruelle est étroite
            const float xq = LargeurBaieSud / 2f + 0.45f, yq = 1.75f, lq = 0.3f, hq = 0.6f;
            pq.Bloc(0, new Vector3(xq, yq, -0.012f), new Vector3(lq, hq, 0.024f), 0f, Quaternion.identity);
            foreach (var (cx, cy, lx, ly) in new[] { (0f, hq / 2 + 0.035f, lq + 0.14f, 0.07f), (0f, -hq / 2 - 0.035f, lq + 0.14f, 0.07f), (lq / 2 + 0.035f, 0f, 0.07f, hq), (-lq / 2 - 0.035f, 0f, 0.07f, hq) })
                pq.Bloc(1, new Vector3(xq + cx, yq + cy, -0.025f), new Vector3(lx, ly, 0.05f), 0.01f, Quaternion.identity);
            var panneau = pq.VersObjet("Panneau_Qallaline_VersTunis", t, "arrivee_qallaline", new[] { M.Get("M_Tile_Qallaline"), M.Get("M_SB_PierreTaille") });
            Reperes["PanneauTunis"] = panneau.transform;
            Reperes["PorteArrivee"] = t;
        }

        /// <summary>Drapeau posé au premier retour vers la médina par la porte de Tunis.</summary>
        public const string RetourMedinaFranchi = "porte.sidibou.retour.franchie";

        /// <summary>
        /// La porte par laquelle on est arrivé ramène à la médina : toujours ouverte au voyageur (pas de clé), même après la fin du
        /// chapitre. Même cinématique que Bab el Bhar (il s'avance, pousse les vantaux, la lumière de la médina entre, il passe le seuil),
        /// puis la médina est chargée sur le point d'arrivée « medina.retour », derrière Bab el Bhar.
        /// </summary>
        static void PorteDeRetourVersLaMedina(Transform porte, Transform cams, ArrivalPoint ap)
        {
            var journal = Object.FindAnyObjectByType<DiscoveryJournal>();
            var dRetour = Decouverte("DISC_SB_PorteDeTunis", "sidibou.portedetunis", "La porte de Tunis", "Passage",
                "", false,
                "La petite porte bleue du bas de la rue, celle par laquelle tu es arrivé, reste entrouverte sur la lumière de la médina. À côté, quatre carreaux de Qallaline, la faïence des ateliers de Tunis, la désignent : c'est la porte des gens qui montent de la ville. Par elle, tu peux rentrer à Bab el Bhar quand tu le veux.",
                "Les carreaux de Qallaline doivent leur nom au quartier des potiers de Tunis, près de Bab Souika, où on les fabriquait du XVIIe au XIXe siècle. Ils ornaient les maisons, les mosquées et les palais de toute la Régence.\n\nFiction de jeu : le passage direct entre cette porte et Bab el Bhar est imaginé pour l'aventure ; au XVIIIe siècle, on rejoignait Sidi Bou Saïd par la route de La Marsa ou par la mer.");
            if (journal != null && !journal.catalogue.Contains(dRetour)) { journal.catalogue.Add(dRetour); EditorUtility.SetDirty(journal); }

            Vector3 W(float x, float y, float z) => porte.TransformPoint(new Vector3(x, y, z));
            var go = Groupe("PorteDeRetour_VersLaMedina", _jeu); go.position = W(0, 0, -0.9f);
            var door = go.gameObject.AddComponent<TravelDoor>();
            door.doorName = "la porte de Tunis";
            door.alwaysOpen = true;
            door.promptOpen = "Rentrer à la médina de Tunis";
            door.destinationScene = "Medina_01_MainStreet";
            door.arrivalId = "medina.retour";
            door.crossedFlag = RetourMedinaFranchi;
            door.phraseFr = "Retour à la médina de Tunis";
            door.phraseAr = "العودة إلى مدينة تونس";
            door.discovery = dRetour;
            door.range = 2.0f; door.maxFacingAngle = 75f;
            var anchor = Groupe("Invite", go); anchor.position = W(0, 2.05f, -0.3f);
            door.promptAnchor = anchor;
            door.leafLeft = ap.leafLeft; door.leafRight = ap.leafRight; door.openAngle = ap.openAngle;
            door.medallions = new List<TravelDoor.Medallion>(); door.medallionRenderers = new Renderer[0];
            var fwd = Quaternion.LookRotation(porte.forward); // vers le passage
            door.standPoint = Groupe("PointDePoussee", go); door.standPoint.SetPositionAndRotation(W(0, 0, -0.35f), fwd);
            door.crossPoint = Groupe("AuDelaDuSeuil", go); door.crossPoint.SetPositionAndRotation(W(0, 0, 2.3f), fwd);
            door.camWide = CamFixe(cams, "CM_Retour_TroisQuarts", W(1.35f, 1.55f, -2.9f), W(-0.2f, 1.45f, 0.4f), 50f, 0);
            door.camThreshold = CamFixe(cams, "CM_Retour_Seuil", W(-0.5f, 1.75f, -2.4f), W(0.1f, 1.3f, 3.0f), 46f, 0);
            door.seaLight = ap.doorLight; door.seaLightIntensity = ap.doorLightIntensity;
            door.seaGlow = ap.doorGlow; door.seaGlowColor = ap.doorGlowColor;
            var src = go.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.8f; src.minDistance = 2.5f; src.maxDistance = 25f; src.rolloffMode = AudioRolloffMode.Linear;
            door.source = src;
            door.latch = AudioPortes.Load("DOOR_Loquet"); door.creak = AudioPortes.Load("DOOR_Grincement"); door.thud = AudioPortes.Load("DOOR_Choc");
            door.swell = AudioPortes.Load("DOOR_Souffle");
            Reperes["PorteDeRetour"] = go;
        }

        static void Anneau(GeoSB g, Vector3 p, float r)
        {
            g.Tour(0, new[] { new Vector2(r * 0.55f, 0), new Vector2(r * 0.5f, 0.008f), new Vector2(r * 0.35f, 0.012f), new Vector2(r * 0.28f, 0.022f), new Vector2(r * 0.12f, 0.03f), new Vector2(0, 0.032f) }, Matrix4x4.TRS(p, Quaternion.Euler(-90, 0, 0), Vector3.one), 16, false, false);
            g.Tore(0, r * 0.12f, r * 0.04f, Matrix4x4.TRS(p + new Vector3(0, -r * 0.08f, -0.032f), Quaternion.Euler(0, 90, 0), Vector3.one), 10, 5);
            g.Tore(0, r, r * 0.11f, Matrix4x4.TRS(p + new Vector3(0, -r - r * 0.1f, -0.036f), Quaternion.Euler(8, 0, 0), Vector3.one), 28, 6);
            g.Sphere(0, p + new Vector3(0, -r * 2.1f, -0.006f), new Vector3(r * 0.22f, r * 0.22f, r * 0.12f), 8);
        }

        // ==================================================================== gameplay de l'arrivée
        static void ArriveeGameplay(Transform cams)
        {
            var porte = Reperes.TryGetValue("PorteArrivee", out var tp) ? tp : null;
            if (porte == null) { Rapport.AppendLine("Porte d'arrivée absente : pas de point d'arrivée."); return; }
            var journal = Object.FindAnyObjectByType<DiscoveryJournal>();
            var entree = Decouverte("DISC_SB_Arrivee", "sidibou.arrivee", "Le village bleu", "Chapitre",
                "", false,
                "Derrière la porte, plus de souk ni de voûtes : une rue blanche qui monte vers le ciel, des portes bleues, l'odeur du jasmin et, quelque part plus haut, la mer. Un vieil homme t'a dit un jour qu'ici aussi, chaque porte garde la mémoire du lieu.",
                "Sidi Bou Saïd est un village perché sur le cap Carthage, au-dessus du golfe de Tunis, à une vingtaine de kilomètres au nord-est de la médina. Il porte le nom du saint soufi Abou Saïd el-Béji (XIIIe siècle), dont le mausolée attira pèlerins et habitants.\n\nReconstitution : le jeu se déroule au XVIIIe siècle. Le blanc et bleu uniforme qui fait aujourd'hui la réputation du village a été généralisé au XXe siècle ; les portes de cette rue mêlent déjà le bleu, le vert et le bois nu.");
            if (journal != null && !journal.catalogue.Contains(entree)) { journal.catalogue.Insert(0, entree); EditorUtility.SetDirty(journal); }

            var go = Groupe("PointDArrivee_DepuisLaMedina", _jeu, new Vector3(0, YA, ZDebut));
            var ap = go.gameObject.AddComponent<ArrivalPoint>();
            ap.arrivalId = "sidibou.arrivee";
            ap.leafLeft = porte.Find("Gond_Gauche"); ap.leafRight = porte.Find("Gond_Droit");
            ap.openAngle = 86f;
            Vector3 W(float x, float y, float z) => porte.TransformPoint(new Vector3(x, y, z));
            var rue = Quaternion.LookRotation(-porte.forward); // vers le haut de la rue
            ap.threshold = Groupe("SurLeSeuil", go); ap.threshold.SetPositionAndRotation(W(0, 0, 0.95f), rue);
            ap.firstSteps = Groupe("PremiersPas", go); ap.firstSteps.SetPositionAndRotation(new Vector3(0.2f, YA, -3.6f), rue);
            ap.doorLight = porte.GetComponentInChildren<Light>(true); ap.doorLightIntensity = 5f;
            ap.doorGlow = new Renderer[] { porte.Find("Passage_DeLaMedina/LumiereDeLaMedina").GetComponent<MeshRenderer>() };

            var g = Groupe("Arrivee", cams);
            // plan 1 : depuis la rue, la porte ouverte sur la lumière, le voyageur en sort
            ap.camDoor = CamFixe(g, "CM_Arrivee_Porte", new Vector3(-0.75f, 1.6f, -1.2f), new Vector3(0.05f, 1.35f, -5.9f), 50f, 0);
            // plan 2 : au-dessus de son épaule, la rue qui monte, les portes bleues, les marches et le ciel ; la caméra s'élève doucement
            ap.camVillage = CamFixe(g, "CM_Arrivee_Village", new Vector3(0.45f, 1.75f, -4.35f), new Vector3(-0.2f, 2.3f, 10f), 52f, 0);
            var fin = Groupe("CM_Arrivee_Village_Fin", g);
            fin.SetPositionAndRotation(new Vector3(0.3f, 2.75f, -2.7f), Quaternion.LookRotation(new Vector3(-0.3f, 2.6f, 14f) - new Vector3(0.3f, 2.75f, -2.7f)));
            ap.villageEnd = fin;
            ap.titleFr = "SIDI BOU SAÏD — LE VILLAGE BLEU"; ap.titleAr = "سيدي بو سعيد"; ap.subtitle = "Chapitre II";
            ap.chapterEntry = entree;
            ap.objectiveTitle = "NOUVEL OBJECTIF  ·  [J] CARNET";
            ap.objectiveText = "Explorer le village : ses portes, ses ateliers, son café";

            var src = go.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.6f; src.minDistance = 3f; src.maxDistance = 25f;
            ap.source = src;
            AudioPortes.Ensure();
            ap.creak = AudioPortes.Load("DOOR_Grincement_Court"); ap.thud = AudioPortes.Load("DOOR_Choc"); ap.ambienceSting = AudioSB.Charger("SB_Goeland_1");

            PorteDeRetourVersLaMedina(porte, g, ap);

            // plans de contrôle qualité
            var qc = cams.Find("_QC");
            CamFixe(qc, "QC_40_PorteDArrivee", new Vector3(0.6f, 1.6f, -2.4f), W(0, 1.6f, 0.2f), 50f, -10);
            CamFixe(qc, "QC_41_PorteDArrivee_Detail", W(-0.45f, 1.5f, -1.3f), W(0.15f, 1.4f, 0.2f), 40f, -10);
        }
    }
}

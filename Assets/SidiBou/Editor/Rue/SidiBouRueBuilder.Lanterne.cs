using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Séquence 1 du gameplay de Sidi Bou Saïd : « La lanterne inachevée » (Docs/SidiBou_Puzzle1_Atelier.md), dans l'atelier
    /// d'Am Salah. Construit sur l'établi existant : le rebord fixe gravé des quatre vents, le plateau tournant et la lanterne
    /// (armature, quatre fenêtres, mèche, flamme, projecteurs à motif), le râtelier suspendu aux quatre plaques de laiton ajouré,
    /// la note du père. La cage en cours de montage, qui occupait cette place, est posée sur le tabouret.
    /// Gameplay : ChallengeManager de la région, ChallengeData « sidibou.atelier », ChallengeStation, LanternChallenge,
    /// objet précieux « item.fanous.manar » (Resources/Items) et entrée de carnet.
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        const string DossierDefis = "Assets/SidiBou/Data/Defis";
        const string CheminObjetLanterne = "Assets/SidiBou/Resources/Items/ITEM_FanousManar.asset";
        const string DossierUI = "Assets/SidiBou/Art/UI";
        const float PlaqueL = 0.17f, PlaqueH = 0.225f, DemiCadre = 0.092f, YPlaque = 0.15f, DistPlaque = 0.088f;
        // bords des plaques, vus de l'extérieur (0 Vague, 1 Étoile, 2 Croissant, 3 Feuille) : gauche, droite.
        // Les figures d'angle sont les « quatre lumières » de Bab Essahraa ; le motif central de la 2e plaque est un cyprès
        // (ex-croissant, pour ne pas avoir deux croissants sur la lanterne).
        static readonly string[] NomsPlaques = { "Poisson", "Cypres", "Soleil", "Goutte" };
        static readonly string[] NomsPlaquesFr = { "Poisson", "Cyprès", "Soleil", "Goutte" };
        static readonly int[,] BordsPlaques = { { 0, 3 }, { 1, 0 }, { 2, 1 }, { 3, 2 } };
        static readonly string[] VentsAr = { "بحري", "شرقي", "قبلي", "غربي" };

        /// <summary>Normale extérieure de la fenêtre j dans le repère du plateau (0 = -Z, puis sens horaire vu de dessus).</summary>
        static Vector3 NormaleFenetre(int j) => Quaternion.Euler(0, 180f + 90f * j, 0) * Vector3.forward;

        static void LanterneDuGuetteur(Transform cams, Transform systemes)
        {
            if (!Reperes.TryGetValue("Atelier", out var inter) || inter == null) { Rapport.AppendLine("Lanterne : atelier introuvable."); return; }
            var artisan = Reperes.TryGetValue("Artisan", out var a0) ? a0 : inter.Find("PNJ_AmSalah_LeCagier");
            Vector3 L(float x, float y, float z) => inter.TransformPoint(new Vector3(x, y, z));

            // ---- la place libérée : la cage en cours va sur le tabouret
            var cage = inter.Find("Cage_EnCours_Stade2");
            var tabouret = inter.Find("P_Stool");
            float yEtabli = cage != null ? cage.localPosition.y : 0.82f;
            Vector3 posLanterne = cage != null ? cage.localPosition : new Vector3(0.33f, 0.82f, 1.73f);
            if (cage != null && tabouret != null)
            {
                float haut = 0f; foreach (var r in tabouret.GetComponentsInChildren<Renderer>()) haut = Mathf.Max(haut, inter.InverseTransformPoint(r.bounds.max).y);
                cage.localPosition = new Vector3(tabouret.localPosition.x, haut, tabouret.localPosition.z);
            }

            TexturesPlaques();
            var mBois = M.Get("M_SB_BoisOlivier"); var mBoisF = M.Get("M_SB_BoisOlivierFonce"); var mSombre = M.Get("M_SB_BoisSombre");
            var mFer = M.Get("M_SB_FerNoir"); var mLaiton = M.Get("M_SB_Laiton"); var mEtain = M.Get("M_SB_Etain"); var mFil = M.Get("M_SB_Fil");
            var mPapier = M.Opaque("M_SB_PapierNote", null, new Color(0.9f, 0.84f, 0.68f), 0.15f);
            var mFlamme = M.Emissif("M_SB_FlammeLanterne", new Color(1f, 0.72f, 0.35f), new Color(1f, 0.55f, 0.18f), 7f);
            var mSel = M.Emissif("M_SB_SelecteurLaiton", new Color(0.95f, 0.75f, 0.35f), new Color(1f, 0.7f, 0.25f), 1.6f);

            var racine = new GameObject("Lanterne_DuGuetteur").transform; racine.SetParent(inter, false);
            racine.localPosition = posLanterne; racine.localRotation = Quaternion.identity;

            // ---- rebord fixe et vents gravés
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0.15f, 0f), new Vector2(0.215f, 0f), new Vector2(0.215f, 0.045f), new Vector2(0.15f, 0.045f), new Vector2(0.15f, 0f) }, Matrix4x4.identity, 48, false, false);
            g.VersObjet("Rebord_DesVents", racine, "lanterne_rebord", new[] { mBois });
            var amiri = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/Amiri-Regular.ttf");
            var cormorant = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/CormorantGaramond-Italic.ttf");
            var marques = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                var d = NormaleFenetre(k);
                // incrustation claire (os, laiton) sur le dessus du rebord, lisible depuis l'extérieur ; le nom latin sur la tranche
                var tm = Texte($"Vent_{LanternChallenge.WindFr[k]}", racine, ArabicText.Fix(VentsAr[k]), amiri, 90, 0.0042f, new Color(0.97f, 0.86f, 0.58f));
                tm.transform.localPosition = d * 0.183f + Vector3.up * 0.0462f;
                tm.transform.localRotation = Quaternion.LookRotation(Vector3.down, -d);
                var lat = Texte($"Vent_{LanternChallenge.WindFr[k]}_Latin", racine, LanternChallenge.WindFr[k].ToUpperInvariant(), cormorant, 70, 0.0024f, new Color(0.97f, 0.88f, 0.64f));
                lat.transform.localPosition = d * 0.2165f + Vector3.up * 0.022f;
                lat.transform.localRotation = Quaternion.LookRotation(-d);
                marques[k] = tm.transform;
            }

            // ---- plateau tournant et lanterne
            var plateau = new GameObject("Plateau_Tournant").transform; plateau.SetParent(racine, false); plateau.localPosition = Vector3.zero;
            g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0.006f, 0.004f), new Vector2(0.145f, 0.004f), new Vector2(0.145f, 0.03f), new Vector2(0.006f, 0.03f) }, Matrix4x4.identity, 40, true, true);
            g.VersObjet("Disque", plateau, "lanterne_plateau", new[] { mBois });
            var lanterne = new GameObject("Lanterne").transform; lanterne.SetParent(plateau, false); lanterne.localPosition = new Vector3(0, 0.03f, 0);
            g = new GeoSB(3);
            g.Bloc(0, new Vector3(0, 0.01f, 0), new Vector3(0.2f, 0.02f, 0.2f), 0.003f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                g.Bloc(0, new Vector3(sx * DemiCadre, 0.145f, sz * DemiCadre), new Vector3(0.012f, 0.27f, 0.012f), 0.002f, Quaternion.identity);
            for (int j = 0; j < 4; j++)
            {
                var n = NormaleFenetre(j); var rot = Quaternion.LookRotation(n);
                foreach (var y in new[] { 0.03f, 0.27f }) g.Bloc(0, n * DemiCadre + Vector3.up * y, new Vector3(0.196f, 0.014f, 0.012f), 0.002f, rot);
            }
            g.Tour(2, new[] { new Vector2(0.145f, 0.277f), new Vector2(0.0f, 0.37f) }, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 45, 0), Vector3.one), 4, true, false);
            g.Tore(2, 0.024f, 0.0045f, Matrix4x4.TRS(new Vector3(0, 0.39f, 0), Quaternion.identity, Vector3.one), 18, 6);
            g.Tour(1, new[] { new Vector2(0.0f, 0.02f), new Vector2(0.026f, 0.02f), new Vector2(0.032f, 0.045f), new Vector2(0.026f, 0.047f) }, Matrix4x4.identity, 16, true, false);
            g.Barre(1, new Vector3(0, 0.04f, 0), new Vector3(0, 0.062f, 0), 0.0028f, 6);
            g.VersObjet("Armature", lanterne, "lanterne_armature", new[] { mSombre, mEtain, mLaiton });

            var meche = new GameObject("Meche").transform; meche.SetParent(lanterne, false); meche.localPosition = new Vector3(0, 0.062f, 0);
            g = new GeoSB(1);
            g.Sphere(0, new Vector3(0, 0.02f, 0), new Vector3(0.008f, 0.022f, 0.008f), 10);
            var flamme = g.VersObjet("Flamme", meche, "lanterne_flamme", new[] { mFlamme }, false, false);
            var lf = new GameObject("Lumiere_Flamme").AddComponent<Light>(); lf.transform.SetParent(flamme.transform, false); lf.transform.localPosition = new Vector3(0, 0.03f, 0);
            lf.type = LightType.Point; lf.range = 1.1f; lf.intensity = 0.9f; lf.color = new Color(1f, 0.72f, 0.42f); lf.shadows = LightShadows.None; lf.enabled = false;
            flamme.SetActive(false);

            var fenetres = new Transform[4]; var projecteurs = new Light[4]; var eclats = new Light[4];
            for (int j = 0; j < 4; j++)
            {
                var n = NormaleFenetre(j);
                var f = new GameObject($"Fenetre_{j}").transform; f.SetParent(lanterne, false);
                f.localPosition = n * DistPlaque + Vector3.up * YPlaque; f.localRotation = Quaternion.LookRotation(-n);
                fenetres[j] = f;
                var p = new GameObject($"Projecteur_{j}").AddComponent<Light>(); p.transform.SetParent(lanterne, false);
                p.transform.localPosition = Vector3.up * YPlaque; p.transform.localRotation = Quaternion.LookRotation(n);
                p.type = LightType.Spot; p.spotAngle = 84f; p.innerSpotAngle = 70f; p.range = 4.5f; p.intensity = 9f;
                p.color = new Color(1f, 0.78f, 0.48f); p.shadows = LightShadows.None; p.enabled = false;
                projecteurs[j] = p;
                var e = new GameObject($"Eclat_Angle_{j}").AddComponent<Light>(); e.transform.SetParent(lanterne, false);
                e.transform.localPosition = (n + NormaleFenetre((j + 1) % 4)) * 0.1f + Vector3.up * YPlaque;
                e.type = LightType.Point; e.range = 0.55f; e.intensity = 2f; e.color = new Color(1f, 0.42f, 0.15f); e.shadows = LightShadows.None; e.enabled = false;
                eclats[j] = e;
            }

            // ---- le râtelier suspendu, les plaques, la note
            float yBarre = 1.62f, zBarre = 2.03f;
            g = new GeoSB(2);
            g.Bloc(0, new Vector3(-0.52f, yBarre, zBarre), new Vector3(1.0f, 0.032f, 0.032f), 0.004f, Quaternion.identity);
            foreach (var x in new[] { -0.96f, -0.1f }) g.Barre(1, new Vector3(x, yBarre + 0.016f, zBarre), new Vector3(x, 2.3f, zBarre), 0.0035f, 5);
            g.VersObjet("Ratelier_DesPlaques", inter, "lanterne_ratelier", new[] { mBoisF, mFil });
            int[] ordreRatelier = { 2, 0, 3, 1 }; // Soleil, Poisson, Goutte, Cyprès : pas l'ordre de la solution
            var plaques = new List<LanternChallenge.Plate>();
            var crochets = new GeoSB(1);
            for (int i = 0; i < 4; i++)
            {
                int pos = System.Array.IndexOf(ordreRatelier, i);
                float x = -0.86f + pos * 0.2f;
                var slot = new GameObject($"Crochet_{NomsPlaques[i]}").transform; slot.SetParent(inter, false);
                slot.localPosition = new Vector3(x, yBarre - 0.028f - PlaqueH / 2f - 0.012f, zBarre - 0.004f); slot.localRotation = Quaternion.identity;
                crochets.Barre(0, new Vector3(x, yBarre - 0.016f, zBarre - 0.01f), new Vector3(x, yBarre - 0.03f, zBarre - 0.022f), 0.002f, 5);
                var plaque = PlaqueObjet(i, slot);
                plaques.Add(new LanternChallenge.Plate
                {
                    name = NomsPlaquesFr[i], t = plaque.transform, rackSlot = slot,
                    left = (LanternChallenge.Figure)BordsPlaques[i, 0], right = (LanternChallenge.Figure)BordsPlaques[i, 1],
                    cookie = TexturesSB.Charger($"T_SB_Cookie_{NomsPlaques[i]}")
                });
            }
            crochets.VersObjet("Crochets", inter, "lanterne_crochets", new[] { mFer });

            var note = new GameObject("Note_DuPere").transform; note.SetParent(inter, false);
            note.localPosition = new Vector3(-0.12f, yBarre - 0.075f, zBarre - 0.012f); note.localRotation = Quaternion.Euler(0, 0, -4f);
            g = new GeoSB(2);
            g.Bloc(0, Vector3.zero, new Vector3(0.13f, 0.1f, 0.002f), 0.0005f, Quaternion.identity);
            g.Sphere(1, new Vector3(0, 0.04f, -0.003f), new Vector3(0.004f, 0.004f, 0.003f), 6);
            g.VersObjet("Papier", note, "lanterne_note", new[] { mPapier, mFer }, false, false);
            var txt = Texte("Ecriture", note, "Que le poisson regarde\ntoujours la mer, et le\nguetteur ne se perdra\njamais.", cormorant, 60, 0.00105f, new Color(0.18f, 0.12f, 0.08f));
            txt.transform.localPosition = new Vector3(0, -0.002f, -0.0015f);
            txt.lineSpacing = 0.95f;

            var sel = new GameObject("Selecteur").transform; sel.SetParent(racine, false);
            g = new GeoSB(1);
            g.Bloc(0, Vector3.zero, new Vector3(0.016f, 0.016f, 0.016f), 0.001f, Quaternion.Euler(45, 0, 45));
            g.VersObjet("Losange", sel, "lanterne_selecteur", new[] { mSel }, false, false);

            // ---- son
            if (AudioSB.Charger("SB_Lanterne_Laiton") == null) { AudioSB.GenererLanterne(); AssetDatabase.Refresh(); }
            var src = racine.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.6f; src.minDistance = 1.5f; src.maxDistance = 14f; src.rolloffMode = AudioRolloffMode.Linear;
            AudioPortes.Ensure();

            // ---- données : défi, objet, carnet, gestionnaire de la région
            var journal = Object.FindAnyObjectByType<DiscoveryJournal>();
            var dLanterne = Decouverte("DISC_SB_Lanterne", "sidibou.lanterne", "La lanterne du guetteur", "Objet",
                "« Que le poisson regarde toujours la mer, et le guetteur ne se perdra jamais. »", true,
                "Les quatre plaques de laiton sont montées : le poisson regarde la mer. Quand la mèche brûle, leurs motifs dansent sur les murs chaulés de l'atelier, et à chaque angle deux moitiés de laiton forment une figure entière : les quatre lumières. Am Salah la garde sur son établi en attendant ses verres.",
                "Le fanous est la lanterne traditionnelle du Maghreb et du Machrek : armature de métal ou de bois, parois de verre ou de laiton ajouré qui projettent leur décor en lumière. Sidi Bou Saïd occupe le cap que l'on appelait Jebel el-Manar, « la montagne du phare » : des feux y ont guidé les marins.\n\nReconstitution : le guetteur du Manar, la lanterne du père d'Am Salah et le dicton sont des inventions du jeu. Les noms des vents (bahri, chergui, guebli, gharbi) sont ceux qu'on emploie en Tunisie.");
            if (journal != null && !journal.catalogue.Contains(dLanterne)) { journal.catalogue.Add(dLanterne); EditorUtility.SetDirty(journal); }
            var dLumieres = Decouverte("DISC_SB_QuatreLumieres", "sidibou.lumieres", "Les quatre lumières", "Énigme",
                "Une vague · une étoile · un croissant · une feuille", true,
                "Aux angles de la lanterne du guetteur, deux moitiés de laiton se rejoignent en quatre figures entières : une vague, une étoile, un croissant, une feuille. Am Salah les appelle les quatre lumières.\n\nSon père, le maâlem Brahim, les a gravées sur la serrure de Bab Essahraa, la grande porte au bout de la terrasse panoramique : elle ne s'ouvre pas avec une clé, mais avec ce qu'on a compris du village. Le tour de la lanterne ne dit pas leur ordre. Le maâlem ne l'a confié à personne : il l'a « cloué » sur les portes des passages.",
                "Fiction du jeu : le maâlem Brahim, Bab Essahraa et son mécanisme sont inventés, inspirés de l'artisanat tunisien (laiton ajouré des lanternes, clous des portes). Ce ne sont pas des faits historiques.");
            if (journal != null && !journal.catalogue.Contains(dLumieres)) { journal.catalogue.Add(dLumieres); EditorUtility.SetDirty(journal); }

            var objet = ObjetLanterne(racine, plateau, plaques, fenetres);
            var data = DefiLanterne();

            var cm = systemes.GetComponent<ChallengeManager>();
            if (cm == null) cm = systemes.gameObject.AddComponent<ChallengeManager>();
            cm.regionName = "Sidi Bou Saïd"; cm.gaugeLabel = "MÉMOIRE DE SIDI BOU SAÏD";
            if (!cm.challenges.Contains(data)) cm.challenges.Add(data);
            cm.secretsTotal = 0; cm.weightChallenges = 0.6f; cm.weightDiscoveries = 0.4f; cm.weightSecrets = 0f;

            // ---- caméra rapprochée : de face et un peu à gauche (Bahri et Chergui visibles), en léger surplomb
            var gcams = cams.Find("Defis");
            if (gcams == null) gcams = Groupe("Defis", cams);
            var cam = CamFixe(gcams, "CM_Defi_Lanterne", L(-0.52f, 1.6f, 0.6f), L(-0.22f, 1.17f, 1.9f), 58f, 0);
            var lens = cam.Lens; lens.NearClipPlane = 0.03f; cam.Lens = lens;
            // caméra des quatre lumières : tout près de la lanterne, du côté du gros plan, un peu au-dessus des plaques
            // visée : la hauteur des figures d'angle (bas des plaques), la lanterne entière dans le cadre
            Vector3 centreL = racine.TransformPoint(new Vector3(0, 0.03f + YPlaque - 0.04f, 0));
            Vector3 versCam = cam.transform.position - centreL; versCam.y = 0f; versCam.Normalize();
            var camAngles = CamFixe(gcams, "CM_Defi_Lanterne_Angles", centreL + versCam * 0.62f + Vector3.up * 0.16f, centreL + Vector3.up * 0.03f, 34f, 0);
            var lensA = camAngles.Lens; lensA.NearClipPlane = 0.02f; camAngles.Lens = lensA;

            var runner = racine.gameObject.AddComponent<LanternChallenge>();
            runner.data = data; runner.closeUp = cam; runner.symbolsCam = camAngles;
            runner.burstPoint = racine; runner.hintTargets = null;
            runner.hintSpeaker = "Am Salah";
            runner.helpOfferLine = "Am Salah se gratte la barbe : « Tu veux un coup de main, ya weldi ? »  [H]";
            runner.noMoreHintLine = "Là, je t'ai tout montré. Le reste, c'est tes yeux.";
            runner.hudHintOffer = "Am Salah a une idée   ·   appuyez sur [H]";
            runner.plates = plaques; runner.turntable = plateau; runner.windows = fenetres; runner.projectors = projecteurs; runner.cornerSparks = eclats;
            runner.note = note; runner.wick = meche; runner.selector = sel; runner.flame = flamme; runner.flameLight = lf;
            runner.windMarks = marques;
            var lum = inter.Find("Lumiere"); runner.roomLight = lum != null ? lum.GetComponentInChildren<Light>() : null;
            OiseauEnCage oiseau = null; float best = 6f;
            foreach (var o in Object.FindObjectsByType<OiseauEnCage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { float dd = Vector3.Distance(o.transform.position, racine.position); if (dd < best) { best = dd; oiseau = o; } }
            runner.bird = oiseau;
            runner.source = src;
            runner.clipPick = AudioSB.Charger("SB_Lanterne_Laiton"); runner.clipSlide = AudioSB.Charger("SB_Lanterne_Glisse");
            runner.clipMatch = AudioSB.Charger("SB_Lanterne_Allumette"); runner.clipFlame = AudioSB.Charger("SB_Lanterne_Flamme");
            runner.clipFail = AudioSB.Charger("SB_Lanterne_Gresille"); runner.clipRotate = AudioPortes.Load("DOOR_Grincement_Court");
            runner.clipSuccess = AudioPortes.Load("DOOR_Tintement");
            runner.reward = objet; runner.lanternDiscovery = dLanterne; runner.symbolsDiscovery = dLumieres;
            runner.objectiveFlag = "sidibou.objectif.clous"; runner.symbolsFlag = "sidibou.symboles";

            var station = racine.gameObject.AddComponent<ChallengeStation>();
            station.runner = runner; station.host = artisan;
            station.promptText = "Examiner la lanterne inachevée";
            var seuil = new GameObject("Seuil_Lanterne").transform; seuil.SetParent(racine.parent, false); seuil.localPosition = new Vector3(posLanterne.x - 0.05f, 0f, -0.35f); // sur le seuil, atteignable (le voyageur bute à z ≈ 31,2)
            station.interactionPoint = seuil; station.range = 1.5f; station.maxFacingAngle = 70f;
            var invite = new GameObject("Invite").transform; invite.SetParent(racine, false); invite.localPosition = new Vector3(0, 0.5f, 0);
            station.promptAnchor = invite;
            station.standPoint = seuil;
            station.replayable = false;
            station.replayLine = "Elle brille, hein ? Mon père serait content.";
            station.abortLine = "Pas de souci. Les plaques ne s'envolent pas : reviens quand tu veux.";
            runner.station = station;

            var qc = cams.Find("_QC");
            if (qc != null)
            {
                CamFixe(qc, "QC_44_Lanterne_GrosPlan", L(-0.52f, 1.6f, 0.6f), L(-0.22f, 1.17f, 1.9f), 58f, -10);
                CamFixe(qc, "QC_45_Lanterne_Atelier", L(0.3f, 1.65f, -1.4f), L(0.3f, 1.15f, 1.9f), 55f, -10);
            }
            Reperes["Lanterne"] = racine;
            Rapport.AppendLine($"Lanterne du guetteur : établi y={yEtabli:0.00}, défi {data.id}, objet {objet.id}, oiseau {(oiseau != null ? oiseau.name : "aucun")}, lumière d'atelier {(runner.roomLight != null ? "oui" : "non")}.");
        }

        static TextMesh Texte(string nom, Transform parent, string s, Font police, int taille, float car, Color c)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.text = s; tm.font = police; tm.fontSize = taille; tm.characterSize = car; tm.color = c;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            var mr = go.GetComponent<MeshRenderer>();
            if (police != null) mr.sharedMaterial = police.material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return tm;
        }

        // ================================================================ plaques : maillage, textures, matériaux
        static GameObject PlaqueObjet(int i, Transform parent)
        {
            var g = new GeoSB(2);
            float w = PlaqueL / 2f, h = PlaqueH / 2f, e = 0.0015f;
            var uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            g.Poly(0, new[] { new Vector3(-w, -h, -e), new Vector3(w, -h, -e), new Vector3(w, h, -e), new Vector3(-w, h, -e) }, Vector3.back, uv);
            g.Poly(0, new[] { new Vector3(-w, -h, e), new Vector3(w, -h, e), new Vector3(w, h, e), new Vector3(-w, h, e) }, Vector3.forward, uv);
            g.Bloc(1, new Vector3(0, h + 0.003f, 0), new Vector3(PlaqueL, 0.006f, 0.004f), 0.001f, Quaternion.identity);
            g.Tore(1, 0.009f, 0.0018f, Matrix4x4.TRS(new Vector3(0, h + 0.014f, 0), Quaternion.identity, Vector3.one), 14, 5);
            var go = g.VersObjet($"Plaque_{NomsPlaques[i]}", parent, $"lanterne_plaque_{i}", new[] { MateriauPlaque(i), M.Get("M_SB_Laiton") }, false, true);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)0);
            return go;
        }

        static Material MateriauPlaque(int i)
        {
            var m = M.Opaque($"M_SB_Plaque_{NomsPlaques[i]}", $"T_SB_Plaque_{NomsPlaques[i]}", new Color(1.25f, 1.15f, 1f), 0.5f, 0.4f, 1f, 1f, null);
            m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.5f);
            m.SetFloat("_Cull", 0f); m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.SetTextureScale("_BaseMap", Vector2.one);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Points ajourés d'une plaque (repère : x 0 à 1 de gauche à droite vu de l'extérieur, y 0 à 1,33).</summary>
        static List<(Vector2 p, float r)> TrousPlaque(int i)
        {
            var pts = new List<(Vector2, float)>();
            const float rm = 0.03f, rb = 0.022f;
            var c = new Vector2(0.5f, 0.93f);
            void Ligne(Vector2 a, Vector2 b, int n, float r) { for (int k = 0; k <= n; k++) pts.Add((Vector2.Lerp(a, b, k / (float)n), r)); }
            void ArcPts(Vector2 o, float R, float a0, float a1, int n, float r, float sy = 1f)
            { for (int k = 0; k <= n; k++) { float a = Mathf.Lerp(a0, a1, k / (float)n) * Mathf.Deg2Rad; pts.Add((o + new Vector2(Mathf.Cos(a) * R, Mathf.Sin(a) * R * sy), r)); } }
            switch (i)
            {
                case 0: // poisson tourné vers la gauche
                    ArcPts(c + new Vector2(-0.02f, 0), 0.2f, 20f, 340f, 16, rm, 0.55f);
                    Ligne(c + new Vector2(0.17f, 0.04f), c + new Vector2(0.3f, 0.14f), 2, rm);
                    Ligne(c + new Vector2(0.17f, -0.04f), c + new Vector2(0.3f, -0.14f), 2, rm);
                    Ligne(c + new Vector2(0.3f, 0.14f), c + new Vector2(0.3f, -0.14f), 3, rm);
                    pts.Add((c + new Vector2(-0.12f, 0.03f), rm * 0.9f));
                    break;
                case 1: // cyprès : fuseau élancé sur un court tronc (distinct de la goutte, ronde en bas)
                    for (int k = 0; k <= 10; k++)
                    {
                        float t = k / 10f, y = Mathf.Lerp(-0.2f, 0.3f, t), half = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) * 0.1f;
                        pts.Add((c + new Vector2(-half, y), rm)); if (half > 0.02f) pts.Add((c + new Vector2(half, y), rm));
                    }
                    Ligne(c + new Vector2(0, -0.22f), c + new Vector2(0, -0.32f), 2, rm * 0.85f);
                    break;
                case 2: // soleil
                    ArcPts(c, 0.1f, 0f, 315f, 7, rm);
                    for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); pts.Add((c + d * 0.18f, rm)); pts.Add((c + d * 0.25f, rm * 0.8f)); }
                    break;
                case 3: // goutte, pointe en haut
                    ArcPts(c + new Vector2(0, -0.06f), 0.14f, -35f, 215f, 12, rm);
                    Ligne(c + new Vector2(-0.115f, 0.02f), c + new Vector2(0, 0.27f), 4, rm);
                    Ligne(c + new Vector2(0.115f, 0.02f), c + new Vector2(0, 0.27f), 4, rm);
                    break;
            }
            // les demi-figures des bords (centrées sur le bord : la moitié visible est du côté de la plaque)
            for (int cote = 0; cote < 2; cote++)
            {
                float ex = cote == 0 ? 0f : 1f; float s = cote == 0 ? 1f : -1f; // vers l'intérieur de la plaque
                int fig = BordsPlaques[i, cote];
                var o = new Vector2(ex, 0.4f);
                var demi = new List<Vector2>();
                switch (fig)
                {
                    case 0: // vague : deux ondes horizontales
                        for (int row = 0; row < 2; row++) for (int k = 1; k <= 5; k++) { float dx = k * 0.04f; demi.Add(new Vector2(dx, (row == 0 ? 0.1f : -0.06f) + Mathf.Cos(dx * 30f) * 0.045f)); }
                        break;
                    case 1: // étoile à huit branches : la moitié du contour (pointes à 0,2, creux à 0,115), centre sur le bord
                        for (int k = 0; k < 8; k++)
                        {
                            float a0 = Mathf.Lerp(-90f, 90f, k / 8f), a1 = Mathf.Lerp(-90f, 90f, (k + 1) / 8f);
                            float r0 = k % 2 == 0 ? 0.2f : 0.115f, r1 = k % 2 == 0 ? 0.115f : 0.2f;
                            var p0 = new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad) * r0, Mathf.Sin(a0 * Mathf.Deg2Rad) * r0);
                            var p1 = new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad) * r1, Mathf.Sin(a1 * Mathf.Deg2Rad) * r1);
                            for (int m = 0; m < 2; m++) demi.Add(Vector2.Lerp(p0, p1, m / 2f));
                        }
                        demi.Add(new Vector2(0.02f, 0.2f)); demi.Add(new Vector2(0.02f, -0.2f)); // pointes haute et basse, sur la couture
                        break;
                    case 2: // croissant ouvert vers le haut : arc extérieur et arc intérieur, fermés sur la couture et aux cornes
                        for (int k = 0; k <= 9; k++) { float a = Mathf.Lerp(-86f, 45f, k / 9f) * Mathf.Deg2Rad; demi.Add(new Vector2(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f)); }
                        for (int k = 0; k <= 6; k++) { float a = Mathf.Lerp(-84f, 14f, k / 6f) * Mathf.Deg2Rad; demi.Add(new Vector2(Mathf.Cos(a) * 0.16f, 0.12f + Mathf.Sin(a) * 0.16f)); }
                        break;
                    case 3: // feuille : un côté de la feuille et ses nervures
                        for (int k = 0; k <= 8; k++) { float t = k / 8f; float y = Mathf.Lerp(-0.26f, 0.26f, t); demi.Add(new Vector2(Mathf.Sin(t * Mathf.PI) * 0.13f, y)); }
                        demi.Add(new Vector2(0.05f, -0.04f)); demi.Add(new Vector2(0.08f, 0.02f)); demi.Add(new Vector2(0.05f, 0.08f));
                        break;
                }
                foreach (var d in demi) if (d.x > 0.015f) pts.Add((o + new Vector2(d.x * s, d.y), rb));
            }
            return pts;
        }

        static void TexturesPlaques()
        {
            const int W = 192, H = 256; const float Hu = 1.3333f;
            for (int i = 0; i < 4; i++)
            {
                var trous = TrousPlaque(i);
                var px = new Color[W * H];
                var brut = new Color(0.86f, 0.66f, 0.34f);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        var p = new Vector2((x + 0.5f) / W, (y + 0.5f) / H * Hu);
                        float dmin = 9f;
                        foreach (var (c, r) in trous) dmin = Mathf.Min(dmin, (p - c).magnitude - r);
                        float brosse = 0.92f + 0.08f * Mathf.PerlinNoise(x * 0.9f, y * 0.04f + i * 7f);
                        float bord = Mathf.Min(Mathf.Min(p.x, 1 - p.x), Mathf.Min(p.y, Hu - p.y));
                        float grave = bord < 0.06f && bord > 0.045f ? 0.6f : 1f;
                        float ombre = dmin < 0.012f ? Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(dmin / 0.012f)) : 1f;
                        var col = brut * brosse * grave * ombre; col.a = dmin < 0f ? 0f : 1f;
                        px[y * W + x] = col;
                    }
                MedinaAssetUtil.SaveTexture(TexturesSB.Dossier, $"T_SB_Plaque_{NomsPlaques[i]}", W, H, px, MedinaAssetUtil.TexKind.AlbedoAlpha, true);

                // le motif projeté, vu depuis la mèche (gauche et droite inversées), centré dans le cône du projecteur
                const int C = 256;
                var ck = new Color[C * C];
                for (int y = 0; y < C; y++)
                    for (int x = 0; x < C; x++)
                    {
                        float u = (x + 0.5f) / C, v = (y + 0.5f) / C;
                        var p = new Vector2(0.5f - (u - 0.5f) * 1.08f, Hu / 2f + (v - 0.5f) * 1.08f * 1.3f);
                        float val = 0f;
                        if (p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= Hu)
                        {
                            float dmin = 9f; foreach (var (c, r) in trous) dmin = Mathf.Min(dmin, (p - c).magnitude - r * 1.25f);
                            val = Mathf.Clamp01(-dmin / 0.006f + 0.5f);
                        }
                        float fall = Mathf.Clamp01(1.2f - new Vector2(u - 0.5f, v - 0.5f).magnitude * 1.6f);
                        val *= fall;
                        ck[y * C + x] = new Color(val, val, val, val);
                    }
                MedinaAssetUtil.SaveTexture(TexturesSB.Dossier, $"T_SB_Cookie_{NomsPlaques[i]}", C, C, ck, MedinaAssetUtil.TexKind.Linear, true);
                var imp = (TextureImporter)AssetImporter.GetAtPath($"{TexturesSB.Dossier}/T_SB_Cookie_{NomsPlaques[i]}.png");
                if (imp != null && imp.mipmapEnabled) { imp.mipmapEnabled = false; imp.SaveAndReimport(); }
            }
            AssetDatabase.Refresh();
        }

        // ================================================================ données
        static ChallengeData DefiLanterne()
        {
            MedinaAssetUtil.EnsureFolder(DossierDefis);
            string chemin = $"{DossierDefis}/CH_SB_Atelier_Lanterne.asset";
            var d = AssetDatabase.LoadAssetAtPath<ChallengeData>(chemin);
            if (d == null) { d = ScriptableObject.CreateInstance<ChallengeData>(); AssetDatabase.CreateAsset(d, chemin); }
            d.id = "sidibou.atelier"; d.titleFr = "La lanterne inachevée"; d.titleAr = "الفانوس الناقص";
            d.location = "Atelier d'Am Salah, le cagier"; d.region = "sidibou"; d.order = 1;
            d.description = "Monter les quatre plaques de laiton de la lanterne du guetteur : à chaque angle, deux moitiés de figure doivent se rejoindre, et le poisson doit regarder la mer.";
            d.hostName = "Am Salah";
            d.intro = new List<DialogueLine>
            {
                new("Am Salah", "Tu vois cette lanterne ? Mon père l'a commencée pour le guetteur du Manar, l'homme qui veillait la nuit en haut du cap."),
                new("Am Salah", "L'armature est faite. Il reste les quatre plaques de laiton… et j'ai oublié leur ordre. Mon père disait qu'une lanterne mal montée égare le guetteur au lieu de le guider."),
                new("Am Salah", "Moi, je fais des cages. Toi, tu as l'œil d'un voyageur. Les plaques sont pendues au râtelier, le plateau tourne. Quand tu seras sûr de toi, on allume la mèche."),
            };
            d.outro = new List<DialogueLine>
            {
                new("Am Salah", "Le guetteur l'aurait vue depuis la mer, celle-là. Elle est à toi, ya weldi : c'est toi qui l'as finie."),
                new("Am Salah", "Une vague, une étoile, un croissant, une feuille… Les quatre lumières. Mon père, le maâlem Brahim, les a gravées sur la serrure de Bab Essahraa, la grande porte au bout de la terrasse.",
                    "موجة، نجمة، هلال، ورقة… الأنوار الأربعة. بابا، المعلّم إبراهيم، نقشها على قفل باب الصحراء."),
                new("Am Salah", "Il disait que cette porte ne s'ouvre pas avec une clé, mais avec ce qu'on a compris du village. Leur ordre, il ne l'a dit à personne… il l'a cloué sur les portes des passages.",
                    "كان يقول إنّ الباب هذا ما يتحلّش بمفتاح. الترتيب ما قالو لحدّ… سمّرو على أبواب الزناقي."),
                new("Am Salah", "Et sans verres, le vent du large l'éteindra au premier souffle. Je te la garde ici en attendant."),
                new("", "Nouvel objectif : trouver l'ordre des quatre lumières sur les portes du village.", "هدف جديد: لقى ترتيب الأنوار الأربعة على أبواب البلاد."),
            };
            d.beyCongrats = "";
            d.fragment = null; d.heritageCard = null;
            d.requiredFlag = ""; d.requiredChallenges = new List<ChallengeData>();
            d.referenceTime = 240f; d.showTimer = false; d.autoHintAfterFailures = 3;
            d.hints = new List<ChallengeHint>
            {
                new() { stage = 0, level = 1, text = "Regarde les bords des plaques : à chaque angle, deux moitiés doivent faire un dessin entier." },
                new() { stage = 0, level = 2, text = "Tiens, la vague, sur le bord gauche du poisson… Quelle autre plaque porte l'autre moitié de cette vague ?" },
                new() { stage = 0, level = 3, text = "Pars du poisson : la plaque qui porte l'autre moitié de sa vague va juste à côté, et ainsi de suite. Celle qui brille, c'est sa fenêtre." },
                new() { stage = 1, level = 1, text = "Les angles sont justes. Mais une lanterne de guetteur a un côté qui compte plus que les autres. Mon père l'a écrit quelque part." },
                new() { stage = 1, level = 2, text = "Lis la note de mon père, épinglée au râtelier. Et regarde le mot gravé devant toi, sur le rebord : Bahri, le vent de la mer." },
                new() { stage = 1, level = 3, text = "Le poisson doit regarder Bahri. Tourne le plateau jusqu'à ce qu'il soit devant toi, puis allume." },
            };
            EditorUtility.SetDirty(d);
            return d;
        }

        static KeyItemData ObjetLanterne(Transform racine, Transform plateau, List<LanternChallenge.Plate> plaques, Transform[] fenetres)
        {
            MedinaAssetUtil.EnsureFolder("Assets/SidiBou/Resources/Items");
            var item = AssetDatabase.LoadAssetAtPath<KeyItemData>(CheminObjetLanterne);
            if (item == null) { item = ScriptableObject.CreateInstance<KeyItemData>(); AssetDatabase.CreateAsset(item, CheminObjetLanterne); }
            item.id = "item.fanous.manar";
            item.nameFr = "La lanterne du guetteur"; item.nameAr = "فانوس المنار";
            item.category = "Objet précieux";
            item.description = "Le fanous que le père d'Am Salah avait commencé pour le guetteur du Manar. Ses quatre plaques de laiton sont montées : le poisson regarde la mer, et ses angles dessinent les quatre lumières (vague, étoile, croissant, feuille). Il lui manque encore ses verres ; Am Salah la garde sur son établi en attendant.";
            item.historyNote = "Le fanous, lanterne d'armature et de parois ajourées, est commun à tout le monde arabe. Le cap de Sidi Bou Saïd s'appelait Jebel el-Manar, « la montagne du phare ». La lanterne du guetteur et son histoire sont des inventions du jeu.";
            item.obtainedMessage = "La lanterne du guetteur est à vous.";
            item.prefab = null;
            item.illustration = IllustrationLanterne(plateau, plaques, fenetres);
            EditorUtility.SetDirty(item);
            return item;
        }

        /// <summary>Illustration du carnet : la lanterne montée (plaques dans l'ordre de la solution), fond transparent.</summary>
        static Sprite IllustrationLanterne(Transform plateau, List<LanternChallenge.Plate> plaques, Transform[] fenetres)
        {
            MedinaAssetUtil.EnsureFolder(DossierUI);
            string path = $"{DossierUI}/UI_Lanterne_Guetteur.png";
            const int W = 768, H = 768;
            var stage = new GameObject("_LanterneStage") { hideFlags = HideFlags.HideAndDontSave };
            stage.transform.position = new Vector3(0, -500f, 0);
            try
            {
                var copie = Object.Instantiate(plateau.gameObject, stage.transform, false);
                copie.transform.localPosition = Vector3.zero; copie.transform.localRotation = Quaternion.Euler(0, 30f, 0);
                foreach (var t in copie.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                var fen = new Transform[4];
                for (int j = 0; j < 4; j++) fen[j] = copie.transform.Find($"Lanterne/Fenetre_{j}");
                for (int k = 0; k < 4; k++)
                {
                    var p = Object.Instantiate(plaques[LanternChallenge.Solution[k]].t.gameObject, fen[k], false);
                    p.transform.localPosition = Vector3.zero; p.transform.localRotation = Quaternion.identity; p.hideFlags = HideFlags.HideAndDontSave;
                }
                void Lum(Vector3 dir, Color col, float i)
                {
                    var l = new GameObject("L").AddComponent<Light>(); l.transform.SetParent(stage.transform, false);
                    l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(dir); l.color = col; l.intensity = i;
                }
                Lum(new Vector3(-0.4f, -0.6f, 1f), new Color(1f, 0.93f, 0.8f), 1.5f);
                Lum(new Vector3(0.8f, 0.2f, 0.6f), new Color(0.75f, 0.82f, 1f), 0.6f);
                Lum(new Vector3(0f, 0.3f, -1f), new Color(1f, 0.8f, 0.5f), 0.5f);
                var camGo = new GameObject("Cam"); camGo.transform.SetParent(stage.transform, false);
                camGo.transform.localPosition = new Vector3(0, 0.42f, -1.2f);
                camGo.transform.LookAt(stage.transform.TransformPoint(new Vector3(0, 0.22f, 0)));
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 0.25f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 4f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
                var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None;
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
                File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally { Object.DestroyImmediate(stage); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

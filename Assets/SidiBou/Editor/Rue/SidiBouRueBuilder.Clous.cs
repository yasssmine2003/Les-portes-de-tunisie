using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Séquence 2 du grand puzzle « Le Secret des Quatre Lumières » : « Les marques du cloutier ».
    /// - Quatre portes des passages reçoivent une planchette cloutée : une figure et 1 à 4 rosaces (« marques »).
    ///   Porte verte (rue) : vague, 3 ; porte du palier : étoile, 4 ; porte de la placette : feuille, 1 ; porte de la ruelle : croissant, 2.
    ///   L'ordre de rencontre sur le chemin (vague, étoile, feuille, croissant) n'est pas la solution.
    /// - Une page du carnet du maâlem Brahim, dans le passage sous la maison du Manar.
    /// - La planche du cloutier (NailBoardChallenge), dans le même passage : quatre cases, quatre poinçons, un maillet.
    /// Solution unique : feuille, croissant, vague, étoile. Tout est fiction du jeu.
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        // symboles : 0 Feuille, 1 Croissant, 2 Vague, 3 Étoile (= case attendue)
        static readonly string[] SymNoms = { "Feuille", "Croissant", "Vague", "Etoile" };
        static readonly string[] SymFr = { "une feuille", "un croissant", "une vague", "une étoile" };
        static readonly string[] MarquesFr = { "une seule rosace", "deux rosaces", "trois rosaces", "quatre rosaces" };

        /// <summary>Points d'une figure entière (repère normalisé, environ ±0,22).</summary>
        static List<Vector2> FigureClous(int sym)
        {
            var demi = new List<Vector2>(); var axe = new List<Vector2>(); var plein = new List<Vector2>();
            switch (sym)
            {
                case 0: // feuille : contour, nervure centrale, nervures latérales
                    for (int k = 0; k <= 8; k++) { float t = k / 8f; demi.Add(new Vector2(Mathf.Sin(t * Mathf.PI) * 0.13f, Mathf.Lerp(-0.26f, 0.26f, t))); }
                    for (int k = 0; k <= 6; k++) axe.Add(new Vector2(0, Mathf.Lerp(-0.32f, 0.2f, k / 6f)));
                    demi.Add(new Vector2(0.05f, -0.04f)); demi.Add(new Vector2(0.08f, 0.02f)); demi.Add(new Vector2(0.05f, 0.08f));
                    break;
                case 1: // croissant ouvert vers le haut
                    for (int k = 0; k <= 9; k++) { float a = Mathf.Lerp(-86f, 45f, k / 9f) * Mathf.Deg2Rad; demi.Add(new Vector2(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f)); }
                    for (int k = 0; k <= 6; k++) { float a = Mathf.Lerp(-84f, 14f, k / 6f) * Mathf.Deg2Rad; demi.Add(new Vector2(Mathf.Cos(a) * 0.16f, 0.12f + Mathf.Sin(a) * 0.16f)); }
                    axe.Add(new Vector2(0, -0.22f)); axe.Add(new Vector2(0, -0.04f));
                    break;
                case 2: // vague : deux ondes
                    for (int row = 0; row < 2; row++)
                        for (int k = -5; k <= 5; k++) { float x = k * 0.04f; plein.Add(new Vector2(x, (row == 0 ? 0.09f : -0.07f) + Mathf.Cos(x * 30f) * 0.045f)); }
                    break;
                case 3: // étoile à huit branches (contour)
                    for (int k = 0; k < 16; k++)
                    {
                        float a0 = -90f + 22.5f * k, a1 = a0 + 22.5f;
                        float r0 = k % 2 == 0 ? 0.2f : 0.115f, r1 = k % 2 == 0 ? 0.115f : 0.2f;
                        var p0 = new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad) * r0, Mathf.Sin(a0 * Mathf.Deg2Rad) * r0);
                        var p1 = new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad) * r1, Mathf.Sin(a1 * Mathf.Deg2Rad) * r1);
                        plein.Add(p0); plein.Add(Vector2.Lerp(p0, p1, 0.5f));
                    }
                    break;
            }
            foreach (var p in demi) { plein.Add(p); if (p.x > 0.01f) plein.Add(new Vector2(-p.x, p.y)); }
            plein.AddRange(axe);
            return plein;
        }

        /// <summary>Clous d'une figure : têtes bombées posées sur un plan (repère : x droite, y haut, -z vers l'avant).</summary>
        static void ClouerFigure(GeoSB g, int sub, int sym, Vector3 centre, float echelle, float rayon)
        {
            foreach (var p in FigureClous(sym))
                g.Sphere(sub, centre + new Vector3(p.x * echelle, p.y * echelle, 0), new Vector3(rayon, rayon, rayon * 0.6f), 8);
        }

        /// <summary>Une rosace de gros clous (une « marque »).</summary>
        static void Rosace(GeoSB g, int sub, Vector3 c)
        {
            g.Sphere(sub, c, new Vector3(0.012f, 0.012f, 0.008f), 10);
            for (int k = 0; k < 6; k++) { float a = k * 60f * Mathf.Deg2Rad; g.Sphere(sub, c + new Vector3(Mathf.Cos(a) * 0.024f, Mathf.Sin(a) * 0.024f, 0), new Vector3(0.0075f, 0.0075f, 0.005f), 8); }
        }

        static Transform ChercherSous(Transform t, string nom)
        {
            if (t == null) return null;
            if (t.name == nom) return t;
            foreach (Transform c in t) { var r = ChercherSous(c, nom); if (r != null) return r; }
            return null;
        }

        static void MarquesDuCloutier(Transform cams, Transform systemes)
        {
            var journal = Object.FindAnyObjectByType<DiscoveryJournal>();
            void Catalogue(DiscoveryData d) { if (journal != null && !journal.catalogue.Contains(d)) { journal.catalogue.Add(d); EditorUtility.SetDirty(journal); } }
            var gcams = cams.Find("Defis"); if (gcams == null) gcams = Groupe("Defis", cams);
            var gdec = cams.Find("Decouvertes"); if (gdec == null) gdec = Groupe("Decouvertes", cams);
            var rt = Groupe("MarquesDuCloutier", _jeu);
            var mBois = M.Get("M_SB_BoisOlivierFonce"); var mFer = M.Get("M_SB_FerNoir"); var mLaiton = M.Get("M_SB_Laiton");
            var mFond = M.Get("M_SB_Fond"); var mBoisC = M.Get("M_SB_BoisOlivier");
            const string fiction = "Fiction du jeu : le maâlem Brahim, ses planchettes et Bab Essahraa sont inventés. Les rosaces de gros clous et les figures cloutées, elles, ornent réellement beaucoup de portes tunisiennes.";

            // ---- les quatre portes
            var portes = new (string repere, string nomPorte, string titre, int sym)[]
            {
                ("PorteVerte", "", "la porte verte de la rue", 2),
                ("PortePalier", "", "la porte du palier de l'escalier fleuri", 3),
                ("", "Porte_Placette", "la porte bleue de la placette", 0),
                ("", "Porte_Ruelle", "la petite porte de la ruelle", 1),
            };
            var tableaux = new Dictionary<string, float> { { "PorteVerte", 0.3f }, { "PortePalier", 0.28f }, { "Porte_Placette", 0.3f }, { "Porte_Ruelle", 0.28f } };
            foreach (var (repere, nomPorte, titre, sym) in portes)
            {
                Transform porte = !string.IsNullOrEmpty(repere) ? (Reperes.TryGetValue(repere, out var tr) ? tr : null) : ChercherSous(_env, nomPorte);
                if (porte == null) { Rapport.AppendLine($"Marques du cloutier : porte introuvable ({repere}{nomPorte})."); continue; }
                float tab = tableaux[!string.IsNullOrEmpty(repere) ? repere : nomPorte];
                float zDos = tab - 0.085f - 0.026f - 0.004f; // devant les moulures du vantail
                const float ep = 0.022f, yC = 1.6f;
                float zAvant = zDos - ep;
                var g = new GeoSB(2);
                g.Bloc(0, new Vector3(0, yC, zDos - ep / 2f), new Vector3(0.36f, 0.5f, ep), 0.006f, Quaternion.identity);
                // quatre clous d'angle qui « tiennent » la planchette
                foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
                    g.Sphere(1, new Vector3(sx * 0.155f, yC + sy * 0.225f, zAvant), new Vector3(0.008f, 0.008f, 0.005f), 8);
                ClouerFigure(g, 1, sym, new Vector3(0, yC + 0.08f, zAvant), 0.42f, 0.0085f);
                int n = sym + 1; float pas = 0.075f;
                for (int i = 0; i < n; i++) Rosace(g, 1, new Vector3((i - (n - 1) / 2f) * pas, yC - 0.15f, zAvant));
                g.VersObjet($"Planchette_{SymNoms[sym]}", porte, $"clous_planchette_{SymNoms[sym]}", new[] { mBois, mFer });

                var d = Decouverte($"DISC_SB_Clous_{SymNoms[sym]}", $"sidibou.clous.{SymNoms[sym].ToLowerInvariant()}",
                    $"Les marques de {titre}", "Indice",
                    $"{char.ToUpper(SymFr[sym][0])}{SymFr[sym].Substring(1)} · {(n == 1 ? "une marque" : $"{n} marques")}", true,
                    $"Sur {titre}, au milieu du vantail, une planchette de bois sombre que personne n'a jamais peinte. Ses clous de fer dessinent {SymFr[sym]} ; dessous, {MarquesFr[sym]} de gros clous, bien alignée{(n > 1 ? "s" : "")}. C'est la même main que sur la lanterne du guetteur.",
                    fiction);
                Catalogue(d);
                Vector3 W(float x, float y, float z) => porte.TransformPoint(new Vector3(x, y, z));
                var c = CamFixe(gdec, $"CM_Gros_Clous_{SymNoms[sym]}", W(0.28f, yC + 0.05f, zAvant - 0.95f), W(0, yC - 0.02f, zAvant), 34f, 0);
                var go = Groupe($"Decouverte_Clous_{SymNoms[sym]}", rt, W(0, 0, -1.1f));
                var a = Groupe("Invite", go); a.position = W(0, yC + 0.45f, zAvant - 0.1f);
                var di = go.gameObject.AddComponent<DiscoveryInteractable>();
                di.discovery = d; di.promptText = "Examiner les clous de la porte"; di.promptTextRead = "Revoir les clous de la porte";
                di.promptAnchor = a; di.closeUpCamera = c; di.range = 2.1f; di.maxFacingAngle = 80f;
            }

            // ---- le passage sous la maison du Manar : la page du carnet et la planche du cloutier, sur le mur ouest
            const float xMur = 14.25f;
            float zPlanche = ZM1 + 1.95f, zNote = ZM1 + 0.7f;
            var dNote = Decouverte("DISC_SB_CarnetBrahim", "sidibou.carnet.brahim", "Une page du carnet du maâlem", "Indice",
                "« Le premier est celui qui ne possède qu'une seule marque. Le croissant vient avant la vague. L'étoile ferme la marche. »", true,
                "Une page arrachée, pliée en quatre, coincée derrière un clou du passage. L'écriture penchée est celle du maâlem Brahim. Sous les trois phrases, il a dessiné une planche à quatre cases, numérotées de un à quatre.",
                fiction);
            Catalogue(dNote);
            var note = Groupe("Note_DuMaalem", rt, new Vector3(xMur + 0.004f, YD + 1.45f, zNote), Quaternion.LookRotation(Vector3.left));
            var gn = new GeoSB(2);
            gn.Bloc(0, new Vector3(0, 0, -0.002f), new Vector3(0.16f, 0.21f, 0.002f), 0.0005f, Quaternion.Euler(0, 0, 3f));
            gn.Sphere(1, new Vector3(0, 0.09f, -0.005f), new Vector3(0.006f, 0.006f, 0.004f), 8);
            gn.VersObjet("Page", note, "clous_note", new[] { M.Opaque("M_SB_PapierNote", null, new Color(0.9f, 0.84f, 0.68f), 0.15f), mFer }, false, false);
            var cormorant = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/CormorantGaramond-Italic.ttf");
            var ecr = Texte("Ecriture", note, "Le premier est celui qui\nne possède qu'une seule\nmarque. Le croissant vient\navant la vague. L'étoile\nferme la marche.", cormorant, 60, 0.0012f, new Color(0.18f, 0.12f, 0.08f));
            ecr.transform.localPosition = new Vector3(0, 0.005f, -0.0045f); ecr.transform.localRotation = Quaternion.Euler(0, 0, 3f);
            {
                var c = CamFixe(gdec, "CM_Gros_CarnetMaalem", new Vector3(15.35f, YD + 1.5f, zNote - 0.05f), new Vector3(xMur, YD + 1.45f, zNote), 28f, 0);
                var go = Groupe("Decouverte_CarnetMaalem", rt, new Vector3(15.05f, YD, zNote));
                var a = Groupe("Invite", go); a.position = new Vector3(xMur + 0.1f, YD + 1.75f, zNote);
                var di = go.gameObject.AddComponent<DiscoveryInteractable>();
                di.discovery = dNote; di.promptText = "Lire la page coincée dans le mur"; di.promptTextRead = "Relire la page du maâlem";
                di.promptAnchor = a; di.closeUpCamera = c; di.range = 1.6f; di.maxFacingAngle = 80f;
            }

            // ---- la planche (repère : -Z vers le passage, +Z dans le mur)
            var planche = Groupe("Planche_DuCloutier", rt, new Vector3(xMur, YD, zPlanche), Quaternion.LookRotation(Vector3.left));
            var gp = new GeoSB(4); // 0 bois, 1 fer, 2 fond des cases, 3 laiton
            gp.Bloc(0, new Vector3(0, 1.22f, -0.018f), new Vector3(0.95f, 0.4f, 0.034f), 0.008f, Quaternion.identity);
            gp.Bloc(0, new Vector3(0, 1.62f, -0.008f), new Vector3(0.95f, 0.36f, 0.014f), 0.004f, Quaternion.identity); // fond du volet
            gp.Bloc(3, new Vector3(0, 1.62f, -0.017f), new Vector3(0.86f, 0.26f, 0.004f), 0.002f, Quaternion.identity);  // la plaque gravée
            for (int s = 0; s < 4; s++)
            {
                float x = -0.3f + 0.2f * s;
                gp.Bloc(2, new Vector3(x, 1.2f, -0.0355f), new Vector3(0.05f, 0.05f, 0.002f), 0.001f, Quaternion.identity);
                ClouerFigure(gp, 1, s, new Vector3(x, 1.62f, -0.02f), 0.28f, 0.006f); // l'ordre gravé, caché par le volet
            }
            gp.Bloc(0, new Vector3(0, 0.86f, -0.1f), new Vector3(0.95f, 0.025f, 0.2f), 0.005f, Quaternion.identity); // tablette
            foreach (var sx in new[] { -0.42f, 0.42f }) gp.Bloc(0, new Vector3(sx, 0.78f, -0.03f), new Vector3(0.03f, 0.14f, 0.06f), 0.004f, Quaternion.Euler(-30, 0, 0));
            gp.VersObjet("Planche", planche, "clous_planche", new[] { mBois, mFer, mFond, mLaiton }, true);
            var amiri = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/Amiri-Regular.ttf");
            string[] ar = { "١", "٢", "٣", "٤" };
            for (int s = 0; s < 4; s++)
            {
                float x = -0.3f + 0.2f * s;
                var tl = Texte($"Numero_{s + 1}", planche, $"{s + 1}", cormorant, 90, 0.0055f, new Color(0.93f, 0.82f, 0.6f));
                tl.transform.localPosition = new Vector3(x - 0.03f, 1.34f, -0.0362f); tl.transform.localRotation = Quaternion.identity;
                var ta = Texte($"Numero_{s + 1}_Ar", planche, ar[s], amiri, 90, 0.0055f, new Color(0.93f, 0.82f, 0.6f));
                ta.transform.localPosition = new Vector3(x + 0.035f, 1.34f, -0.0362f); ta.transform.localRotation = Quaternion.identity;
            }
            // le volet, à charnière sur le bord gauche (vu du passage)
            var pivot = Groupe("Volet_Pivot", planche); pivot.localPosition = new Vector3(-0.465f, 1.62f, -0.024f); pivot.localRotation = Quaternion.identity;
            var gv = new GeoSB(2);
            gv.Bloc(0, new Vector3(0.465f, 0, -0.008f), new Vector3(0.93f, 0.34f, 0.016f), 0.004f, Quaternion.identity);
            foreach (var y in new[] { -0.12f, 0.12f }) gv.Bloc(1, new Vector3(0.12f, y, -0.018f), new Vector3(0.22f, 0.025f, 0.004f), 0.001f, Quaternion.identity);
            gv.Sphere(1, new Vector3(0.88f, 0, -0.02f), new Vector3(0.012f, 0.012f, 0.01f), 8);
            gv.VersObjet("Volet", pivot, "clous_volet", new[] { mBoisC, mFer });

            // les poinçons : tige de fer, tête ronde en bois portant la figure cloutée ; sur la tablette, pas dans l'ordre
            var cases = new Transform[4]; var places = new Transform[4]; var poincons = new Transform[4];
            int[] ordreTablette = { 1, 3, 0, 2 }; // position sur la tablette de chaque symbole : Étoile, Feuille, Vague, Croissant
            for (int s = 0; s < 4; s++)
            {
                cases[s] = Groupe($"Case_{s + 1}", planche); cases[s].localPosition = new Vector3(-0.3f + 0.2f * s, 1.2f, -0.035f); cases[s].localRotation = Quaternion.identity;
            }
            for (int sym = 0; sym < 4; sym++)
            {
                places[sym] = Groupe($"Tablette_{SymNoms[sym]}", planche);
                places[sym].localPosition = new Vector3(-0.3f + 0.2f * ordreTablette[sym], 0.915f, -0.16f); places[sym].localRotation = Quaternion.identity;
                var gpc = new GeoSB(3);
                gpc.Barre(0, new Vector3(0, 0, 0.1f), new Vector3(0, 0, 0f), 0.009f, 8);
                gpc.Tour(1, new[] { new Vector2(0.0f, 0f), new Vector2(0.04f, 0f), new Vector2(0.042f, 0.01f), new Vector2(0.04f, 0.02f), new Vector2(0.0f, 0.02f) },
                         Matrix4x4.TRS(new Vector3(0, 0, 0.002f), Quaternion.Euler(-90, 0, 0), Vector3.one), 24, true, true);
                ClouerFigure(gpc, 2, sym, new Vector3(0, 0, -0.019f), 0.16f, 0.0042f);
                var pc = gpc.VersObjet($"Poincon_{SymNoms[sym]}", rt, $"clous_poincon_{SymNoms[sym]}", new[] { mFer, mBoisC, mFer }, false, true);
                pc.transform.SetPositionAndRotation(places[sym].position, places[sym].rotation);
                GameObjectUtility.SetStaticEditorFlags(pc, (StaticEditorFlags)0);
                poincons[sym] = pc.transform;
            }
            // le maillet du cloutier, pendu à droite
            var maillet = Groupe("Maillet", planche); maillet.localPosition = new Vector3(0.6f, 1.15f, -0.07f); maillet.localRotation = Quaternion.identity;
            var gm = new GeoSB(1);
            gm.Bloc(0, Vector3.zero, new Vector3(0.07f, 0.07f, 0.13f), 0.01f, Quaternion.identity);
            gm.Barre(0, new Vector3(0, -0.03f, 0), new Vector3(0, -0.3f, 0), 0.012f, 8);
            gm.VersObjet("Maillet_Bois", maillet, "clous_maillet", new[] { mBoisC });
            GameObjectUtility.SetStaticEditorFlags(maillet.GetChild(0).gameObject, (StaticEditorFlags)0);
            var sel = Groupe("Selecteur_Planche", rt);
            var gs = new GeoSB(1);
            gs.Bloc(0, Vector3.zero, new Vector3(0.016f, 0.016f, 0.016f), 0.001f, Quaternion.Euler(45, 0, 45));
            gs.VersObjet("Losange", sel, "clous_selecteur", new[] { M.Emissif("M_SB_SelecteurLaiton", new Color(0.95f, 0.75f, 0.35f), new Color(1f, 0.7f, 0.25f), 1.6f) }, false, false);

            // ---- données
            var dOrdre = Decouverte("DISC_SB_OrdreLumieres", "sidibou.lumieres.ordre", "L'ordre des quatre lumières", "Énigme",
                "Feuille · Croissant · Vague · Étoile", true,
                "La planche du cloutier a gardé les poinçons : la feuille, le croissant, la vague, l'étoile. Derrière le volet, le maâlem Brahim avait gravé le même ordre. Il manque encore les couleurs des quatre lumières : Am Salah disait que son père achetait ses pigments au café.",
                fiction);
            Catalogue(dOrdre);
            var data = DefiClous();
            var cm = systemes.GetComponent<ChallengeManager>();
            if (cm != null && !cm.challenges.Contains(data)) cm.challenges.Add(data);

            var cam = CamFixe(gcams, "CM_Defi_Planche", new Vector3(15.68f, YD + 1.42f, zPlanche - 0.12f), new Vector3(xMur, YD + 1.2f, zPlanche), 52f, 0);
            var lens = cam.Lens; lens.NearClipPlane = 0.05f; cam.Lens = lens;
            var runner = planche.gameObject.AddComponent<NailBoardChallenge>();
            runner.data = data; runner.closeUp = cam; runner.burstPoint = cases[1];
            runner.hintSpeaker = "";
            runner.helpOfferLine = "Le maillet est lourd, et le doute aussi… Un coup de pouce ?  [H]";
            runner.noMoreHintLine = "Tout est là : les portes, la page du maâlem, ton carnet.";
            runner.hudHintOffer = "Un indice ?   ·   appuyez sur [H]";
            runner.punches = poincons; runner.slots = cases; runner.rackSpots = places;
            runner.shutter = pivot; runner.shutterOpenAngle = 105f; runner.mallet = maillet; runner.selector = sel;
            var src = planche.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.6f; src.minDistance = 1.5f; src.maxDistance = 14f; src.rolloffMode = AudioRolloffMode.Linear;
            AudioPortes.Ensure();
            runner.source = src;
            runner.clipPick = AudioSB.Charger("SB_Lanterne_Laiton"); runner.clipStrike = AudioPortes.Load("DOOR_Choc");
            runner.clipSpring = AudioPortes.Load("DOOR_Cliquetis"); runner.clipOpen = AudioPortes.Load("DOOR_Grincement_Court");
            runner.clipLatch = AudioPortes.Load("DOOR_Loquet");
            runner.orderDiscovery = dOrdre;

            var station = planche.gameObject.AddComponent<ChallengeStation>();
            station.runner = runner; station.host = null;
            station.promptText = "Examiner la planche du cloutier";
            var pt = Groupe("Point_Planche", rt, new Vector3(15.1f, YD, zPlanche));
            station.interactionPoint = pt; station.standPoint = pt; station.range = 1.6f; station.maxFacingAngle = 75f;
            var inv = Groupe("Invite", planche); inv.localPosition = new Vector3(0, 1.95f, -0.1f);
            station.promptAnchor = inv;
            station.replayable = false;
            station.lockedLine = "Quatre cases vides, quatre poinçons de fer… Tu ne sais pas encore ce que cette planche attend. Le cagier de la cour en sait peut-être plus.";
            station.replayLine = "Les poinçons sont enfoncés jusqu'à la tête.";
            station.abortLine = "Les poinçons attendront sur leur tablette.";
            Rapport.AppendLine($"Marques du cloutier : 4 portes, page du maâlem, planche ({data.id}).");
        }

        static ChallengeData DefiClous()
        {
            MedinaAssetUtil.EnsureFolder(DossierDefis);
            string chemin = $"{DossierDefis}/CH_SB_Passages_Cloutier.asset";
            var d = AssetDatabase.LoadAssetAtPath<ChallengeData>(chemin);
            if (d == null) { d = ScriptableObject.CreateInstance<ChallengeData>(); AssetDatabase.CreateAsset(d, chemin); }
            d.id = "sidibou.clous"; d.titleFr = "Les marques du cloutier"; d.titleAr = "علامات المسمّار";
            d.location = "Passage sous la maison du Manar"; d.region = "sidibou"; d.order = 2;
            d.description = "Retrouver l'ordre des quatre lumières grâce aux portes cloutées des passages et à la page du carnet du maâlem, puis l'enfoncer dans la planche du cloutier.";
            d.hostName = "";
            d.intro = new List<DialogueLine>
            {
                new("", "Une planche de bois sombre, scellée dans le mur du passage : quatre cases carrées, numérotées de un à quatre. Sur la tablette, quatre poinçons de fer à tête ronde.",
                    "لوحة خشب غامقة في حيط الزنقة: أربعة خانات مرقّمة من واحد لأربعة، وتحتها أربعة مسامير حديد."),
                new("", "Sur chaque tête, une figure cloutée : une feuille, un croissant, une vague, une étoile. Le maillet du cloutier pend à côté."),
            };
            d.outro = new List<DialogueLine>
            {
                new("", "Derrière le volet, le maâlem a gravé les quatre lumières dans l'ordre : la feuille, le croissant, la vague, l'étoile.",
                    "ورا الشبّاك، المعلّم نقش الأنوار الأربعة بالترتيب: الورقة، الهلال، الموجة، النجمة."),
                new("", "Il reste leurs couleurs. Am Salah disait que son père achetait ses pigments au café."),
                new("", "Nouvel objectif : trouver les couleurs des quatre lumières au café.", "هدف جديد: لقى ألوان الأنوار الأربعة في القهوة."),
            };
            d.beyCongrats = ""; d.fragment = null; d.heritageCard = null;
            d.requiredFlag = "sidibou.symboles"; d.requiredChallenges = new List<ChallengeData>();
            d.referenceTime = 180f; d.showTimer = false; d.autoHintAfterFailures = 3;
            d.hints = new List<ChallengeHint>
            {
                new() { stage = 0, level = 1, text = "Quatre portes des passages portent une planchette cloutée : la rue, le palier, la placette, la ruelle. Ton carnet garde ce que tu y as vu." },
                new() { stage = 0, level = 2, text = "Sous chaque figure, des rosaces de gros clous : une, deux, trois ou quatre. La page du maâlem appelle ça des « marques »." },
                new() { stage = 0, level = 3, text = "Celle qui n'a qu'une marque ouvre la marche, l'étoile la ferme ; entre les deux, le croissant passe avant la vague. Case 1 à case 4." },
            };
            EditorUtility.SetDirty(d);
            return d;
        }
    }
}

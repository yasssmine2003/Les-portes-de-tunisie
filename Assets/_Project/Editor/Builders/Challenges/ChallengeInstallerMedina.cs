using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Phase 1, défis 2 à 4 et secrets de la médina (appelé par ChallengeInstaller) :
    /// • défi 2 « Le parfum de la mariée » (parfumerie de la rue, souk el Attarine) ;
    /// • défi 3 « Le carreau manquant » (échoppe des céramiques du souk de la Zitouna, hors de la mosquée) ;
    /// • défi 4 « Le messager du Bey » (de la rue jusqu'à l'impasse de la nouvelle ruelle de l'est), débloqué par les trois autres ;
    /// • les cinq khamsas cachées.
    /// Les assets existants sont conservés (textes éditables), comme pour le défi 1.
    /// </summary>
    public static class ChallengeInstallerMedina
    {
        public class Data
        {
            public ChallengeData perfume, tile, messenger;
            public HeritageCardData cardAttarine, cardQallaline, cardRuelles;
        }

        static Material M(string n) => MedinaMaterials.Get(n);
        static T Asset<T>(string folder, string file, System.Action<T> fill) where T : ScriptableObject => ChallengeInstaller.Asset(folder, file, fill);

        // =================================================================== données
        public static Data CreateData(DoorPatternData cypres, DoorPatternData etoile, DoorPatternData poisson, ChallengeData chechia)
        {
            var d = new Data();
            d.cardAttarine = Asset<HeritageCardData>(ChallengeInstaller.CardFolder, "HC_Medina_Attarine", c =>
            {
                c.id = "medina.card.attarine"; c.titleFr = "Le souk el Attarine"; c.titleAr = "سوق العطارين"; c.region = "Médina de Tunis";
                c.illustration = ProceduralTextures.HeritageAttarine();
                c.history = "Le souk des parfumeurs a été fondé en 1240 par le souverain hafside Abou Zakariya Yahya, près de la Grande Mosquée Zitouna. On y vend depuis des siècles le jasmin, l'eau de rose, l'ambre et le henné. " +
                            "Dans les souks de Tunis, les métiers jugés les plus nobles, comme celui des parfumeurs, s'installaient au plus près de la mosquée.";
                c.sources = "en.wikipedia.org/wiki/Souk_El_Attarine (fondation 1240, Abou Zakariya Yahya ; jasmin, eau de rose, ambre, henné) ; en.wikipedia.org/wiki/Souks_of_Tunis (métiers nobles près de la mosquée).";
            });
            d.cardQallaline = Asset<HeritageCardData>(ChallengeInstaller.CardFolder, "HC_Medina_Qallaline", c =>
            {
                c.id = "medina.card.qallaline"; c.titleFr = "Les carreaux de Qallaline"; c.titleAr = "خزف القلالين"; c.region = "Médina de Tunis";
                c.illustration = ProceduralTextures.HeritageQallaline();
                c.history = "Les carreaux peints de Tunis portent le nom du quartier de Qallaline, où la plupart étaient fabriqués. Leur âge d'or se situe aux XVIIe et XVIIIe siècles, avec une palette dominée par le bleu, le vert et le jaune ocre. " +
                            "Ils ornaient palais et demeures aristocratiques et furent exportés en Algérie, en Libye, en Égypte, parfois jusqu'en Espagne, avant de décliner au XIXe siècle.";
                c.secret = "Sur un panneau, le motif ne se révèle qu'à l'assemblage : quatre carreaux identiques, tournés d'un quart de tour, composent une rosace.";
                c.sources = "en.wikipedia.org/wiki/Qallalin_tiles (nom du quartier, XVIIe-XVIIIe s., bleu-vert-jaune ocre, palais et maisons aristocratiques, exportations, déclin au XIXe s.).";
            });
            d.cardRuelles = Asset<HeritageCardData>(ChallengeInstaller.CardFolder, "HC_Medina_Ruelles", c =>
            {
                c.id = "medina.card.ruelles"; c.titleFr = "Ruelles, impasses et sabats"; c.titleAr = "أزقة المدينة"; c.region = "Médina de Tunis";
                c.illustration = ProceduralTextures.HeritageSabat();
                c.history = "La médina de Tunis, inscrite au patrimoine mondial de l'UNESCO en 1979, a gardé son réseau de ruelles étroites et sinueuses. Beaucoup se terminent en impasse et ne desservent que quelques maisons. " +
                            "Par endroits, une pièce bâtie au-dessus de la ruelle, le sabat, relie deux maisons et forme un passage couvert.";
                c.sources = "whc.unesco.org/fr/list/36 (Médina de Tunis, inscription 1979) ; descriptions générales du tissu urbain des médinas (impasses, sabats).";
            });

            d.perfume = Asset<ChallengeData>(ChallengeInstaller.ChallengeFolder, "CH_Medina_02_Parfum", c =>
            {
                const string host = "Si Tahar";
                c.id = "medina.perfume"; c.order = 2; c.region = "medina";
                c.titleFr = "Le parfum de la mariée"; c.titleAr = "عطر العروسة";
                c.location = "Souk el Attarine";
                c.description = "Si Tahar, parfumeur, doit livrer ce soir le parfum d'une mariée. Retrouvez la recette cachée dans sa devinette et versez les bonnes mesures d'essences.";
                c.hostName = host;
                c.intro = new List<DialogueLine>
                {
                    new(host, "Aslema, ya wlidi ! Chez les attarines, on vend le jasmin, l'eau de rose, l'ambre et le henné depuis des siècles.", "عسلامة يا وليدي"),
                    new(host, "Ce soir, une mariée attend son parfum… et moi, j'ai mal au dos. C'est toi qui vas le composer."),
                    new(host, "Ma devinette est écrite devant toi. Verse les bonnes mesures dans la fiole, puis présente-la-moi. Et si tu te trompes, on vide et on recommence : le jasmin ne coûte rien, ici !"),
                };
                c.outro = new List<DialogueLine>
                {
                    new(host, "Yaatik saha ! La mariée sentira bon jusqu'au matin.", "يعطيك الصحة"),
                    new(host, "Prends ce motif de clous, un cyprès. Je l'avais recopié sur une vieille porte, il y a bien longtemps. Le Bey saura où le mettre."),
                };
                c.beyCongrats = "Le parfum de la mariée embaume jusqu'ici ! Yaatik saha.";
                c.fragment = cypres; c.heritageCard = d.cardAttarine;
                c.requiredFlag = QuestGiver.IntroFlag;
                c.referenceTime = 150f; c.autoHintAfterFailures = 3;
                c.hints = new List<ChallengeHint>
                {
                    new() { stage = 0, level = 1, target = "Jasmin", text = "Qattous éternue devant le flacon de jasmin. La fleur qu'on glisse derrière l'oreille les soirs d'été, c'est le jasmin : le petit bouquet s'appelle le mechmoum." },
                    new() { stage = 0, level = 2, target = "Oranger", text = "Qattous s'écarte du flacon de rose en secouant la tête, puis tapote celui de la fleur d'oranger : l'eau des orangers du Cap Bon." },
                    new() { stage = 0, level = 3, target = "Ambre", text = "Qattous s'installe près de l'ambre, qui fait durer le souvenir. Deux de jasmin, une de fleur d'oranger, une d'ambre : la fiole est prête, il ne reste qu'à la présenter." },
                };
            });

            d.tile = Asset<ChallengeData>(ChallengeInstaller.ChallengeFolder, "CH_Medina_03_Carreau", c =>
            {
                const string host = "Am Ali";
                c.id = "medina.tile"; c.order = 3; c.region = "medina";
                c.titleFr = "Le carreau manquant"; c.titleAr = "الجليزة الناقصة";
                c.location = "Souk de la Zitouna, échoppe des céramiques";
                c.description = "Le panneau de céramique d'Am Ali a été remonté de travers et trois carreaux manquent. Rendez-lui sa symétrie : chaque rosace naît de quatre carreaux tournés d'un quart de tour.";
                c.hostName = host;
                c.intro = new List<DialogueLine>
                {
                    new(host, "Marhba bik ! Regarde ce panneau : un client l'a fait tomber, et mon apprenti l'a remonté… n'importe comment.", "مرحبا بيك"),
                    new(host, "Un panneau, c'est une danse. Quatre carreaux pareils, tournés chacun d'un quart de tour, et la rosace apparaît."),
                    new(host, "Il en manque trois. Prends-les sur mon plateau… mais méfie-toi : un de ces carreaux ne vient pas de mon atelier. Prends ton temps, rien ne presse."),
                };
                c.outro = new List<DialogueLine>
                {
                    new(host, "Yaatik saha ! Tu as l'œil d'un maître de Qallaline."),
                    new(host, "Garde ce motif : l'étoile à huit branches. Sur les carreaux comme sur les portes, c'est elle qui relie tout."),
                };
                c.beyCongrats = "Am Ali me fait dire que son panneau n'a jamais été aussi beau. Yaatik saha !";
                c.fragment = etoile; c.heritageCard = d.cardQallaline;
                c.requiredFlag = QuestGiver.IntroFlag;
                c.showTimer = false; c.referenceTime = 240f; c.autoHintAfterFailures = 3;
                c.hints = new List<ChallengeHint>
                {
                    new() { stage = 0, level = 1, target = "Panneau", text = "Qattous s'assoit bien droit, face au panneau. Chaque carreau tourne son cœur jaune vers le centre de sa rosace." },
                    new() { stage = 0, level = 2, target = "Panneau", text = "Qattous fait le tour du panneau : deux rosaces se remettent en ordre. Observez-les, et faites de même avec les deux autres." },
                    new() { stage = 0, level = 3, target = "Panneau", text = "Qattous pose la patte sur le carreau étranger : ses pétales sont verts au lieu d'être bleus. Tous les carreaux sont tournés comme il faut ; posez les trois bons." },
                };
            });

            d.messenger = Asset<ChallengeData>(ChallengeInstaller.ChallengeFolder, "CH_Medina_04_Messager", c =>
            {
                const string host = "Slah";
                c.id = "medina.messenger"; c.order = 4; c.region = "medina";
                c.titleFr = "Le messager du Bey"; c.titleAr = "رسول الباي";
                c.location = "Les ruelles de la médina";
                c.description = "Slah, le messager du Bey, porte un pli jusqu'à une maison cachée au fond d'une impasse, du côté de la mer. Suivez-le sans le perdre de vue ; s'il disparaît, retrouvez sa trace.";
                c.hostName = host;
                c.intro = new List<DialogueLine>
                {
                    new(host, "Ah, c'est toi le voyageur ! Le Bey m'a confié un pli pour le maître forgeron. C'est lui qui saura poser tes fragments sur une porte."),
                    new(host, "Sa maison se cache au fond d'une impasse, du côté de la mer. Je ne vais pas t'attendre : suis-moi, et ne me perds pas de vue !"),
                    new("", "[Maj] pour presser le pas   ·   [H] si vous perdez sa trace"),
                };
                c.outro = new List<DialogueLine>
                {
                    new(host, "Nous y voilà : Dar el Haddad, la maison du forgeron. Tu as de bons yeux… et de bonnes jambes !"),
                    new("", "Derrière la porte entrouverte, une voix grave : « Les portes ne s'ouvrent qu'à ceux qui en connaissent les clous. Prends ce poisson : il te montrera le chemin de la mer. »"),
                };
                c.beyCongrats = "Slah est revenu tout essoufflé : tu as suivi mon messager jusqu'au bout. Yaatik saha !";
                c.fragment = poisson; c.heritageCard = d.cardRuelles;
                c.requiredFlag = QuestGiver.IntroFlag;
                c.referenceTime = 75f; c.autoHintAfterFailures = 2;
                c.hints = new List<ChallengeHint>
                {
                    new() { stage = 0, level = 1, target = "Ruelle", text = "Qattous renifle le sol : des pétales de jasmin, tombés du mechmoum du messager. Ils filent vers l'est de la place de la fontaine." },
                    new() { stage = 0, level = 2, target = "Impasse", text = "Qattous s'arrête à l'entrée d'une impasse et vous attend, la queue frémissante." },
                    new() { stage = 0, level = 3, target = "Porte", text = "Qattous trotte jusqu'à une porte entrouverte, tout au fond de l'impasse." },
                };
            });
            // le messager ouvre la voie vers la mer : il attend que les artisans aient été aidés (assigné à chaque installation)
            d.messenger.requiredChallenges = new List<ChallengeData> { chechia, d.perfume, d.tile };
            EditorUtility.SetDirty(d.messenger);
            return d;
        }

        // =================================================================== installation dans la scène
        public static void Install(Transform root, Transform runtime, Transform gcams, Data d, Transform bey)
        {
            InstallPerfume(root, runtime, gcams, d.perfume);
            InstallTile(root, runtime, gcams, d.tile);
            InstallMessenger(root, runtime, gcams, d.messenger);
            InstallKhamsas(root, runtime);
        }

        static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        static Transform Spot(Transform parent, string n, Vector3 worldPos, Quaternion rot)
        {
            var t = new GameObject(n).transform; t.SetParent(parent, false);
            t.SetPositionAndRotation(worldPos, rot);
            return t;
        }

        // ------------------------------------------------------------------ défi 2 : la parfumerie
        static void InstallPerfume(Transform root, Transform runtime, Transform gcams, ChallengeData data)
        {
            var shop = Find(root, "L_8_Shop_Perfume");
            if (shop == null) { Debug.LogError("[Challenges] Perfume shop L_8_Shop_Perfume not found."); return; }
            Vector3 P(float x, float y, float z) => shop.TransformPoint(new Vector3(x, y, z));
            var g = new GameObject("Challenge_Parfum").transform; g.SetParent(runtime, false);
            g.SetPositionAndRotation(P(0, 0, 0), shop.rotation);

            var host = ChallengeInstaller.Artisan(g, "NPC_SiTahar_PLACEHOLDER", P(-0.35f, 0.42f, 1.25f), shop.rotation * Quaternion.Euler(0, 180, 0), "M_Merchant_Robe_Attar", "#6d5a7a");
            var table = ChallengeInstaller.Etal(g, -0.34f);

            // flacons d'essence (verre teinté) et fiole de mélange
            string[] names = { "Jasmin", "Fleur d'oranger", "Rose", "Ambre" };
            Color[] cols = { MedinaMaterials.Hex("#f4efd2"), MedinaMaterials.Hex("#f2cf6e"), MedinaMaterials.Hex("#e0798e"), MedinaMaterials.Hex("#a85a22") };
            int[] targets = { 2, 1, 0, 1 };
            string[] much = { "Trop de jasmin ! On dirait un mechmoum entier écrasé dans la fiole.", "Trop de fleur d'oranger : on se croirait dans un gâteau de fête !", "De la rose ? Je t'ai dit de la garder pour la mère de la mariée !", "Trop d'ambre ! Ça sent la vieille malle du grenier." };
            string[] little = { "Il manque de cette fleur qu'on glisse derrière l'oreille les soirs d'été.", "Où sont les orangers du Cap Bon ? Il en faut une mesure.", "", "Sans ambre, le parfum s'envolera avant la fin de la fête." };
            float[] xs = { -0.47f, -0.25f, 0.25f, 0.47f };
            var bottleMesh = MedinaMeshes.Lathe("perfume_vial", new[] { new Vector2(0.032f, 0), new Vector2(0.036f, 0.02f), new Vector2(0.036f, 0.12f), new Vector2(0.03f, 0.15f), new Vector2(0.011f, 0.17f), new Vector2(0.011f, 0.2f), new Vector2(0.016f, 0.205f), new Vector2(0f, 0.215f) }, 18, true, false);
            var essences = new List<PerfumeChallenge.Essence>();
            for (int i = 0; i < 4; i++)
            {
                var mat = MedinaMaterials.Transparent($"M_Vial_{i}", new Color(cols[i].r, cols[i].g, cols[i].b, 0.72f), 0.92f);
                var v = new GameObject("Vial_" + names[i]).transform; v.SetParent(table, false); v.localPosition = new Vector3(xs[i], 0.792f, -0.02f);
                var mesh = MedinaKit.Mesh("Glass", v, bottleMesh, mat, Vector3.zero, null, null, false, true);
                GameObjectUtility.SetStaticEditorFlags(mesh, 0);
                var stopper = MedinaKit.Sphere("Stopper", v, 0.016f, M("M_Brass_Aged"), new Vector3(0, 0.215f, 0));
                GameObjectUtility.SetStaticEditorFlags(stopper, 0);
                essences.Add(new PerfumeChallenge.Essence { name = names[i], color = cols[i], target = targets[i], vial = v, tooMuch = much[i], tooLittle = little[i] });
            }
            var flaskMat = MedinaMaterials.Transparent("M_Flask_Glass", new Color(0.92f, 0.96f, 0.95f, 0.28f), 0.95f);
            var flask = new GameObject("Flask").transform; flask.SetParent(table, false); flask.localPosition = new Vector3(0, 0.792f, -0.02f);
            var fm = MedinaKit.Mesh("Glass", flask, MedinaMeshes.Lathe("perfume_flask", new[] { new Vector2(0.03f, 0), new Vector2(0.07f, 0.03f), new Vector2(0.085f, 0.08f), new Vector2(0.07f, 0.14f), new Vector2(0.025f, 0.18f), new Vector2(0.022f, 0.25f), new Vector2(0.03f, 0.26f) }, 24, true, false), flaskMat, Vector3.zero, null, null, false, false);
            GameObjectUtility.SetStaticEditorFlags(fm, 0);
            var liquidMat = MedinaMaterials.Emissive("M_Perfume_Liquid", new Color(0.95f, 0.85f, 0.6f), new Color(0.4f, 0.3f, 0.15f), 0.4f);
            var liquid = new GameObject("Liquid").transform; liquid.SetParent(flask, false); liquid.localPosition = new Vector3(0, 0.004f, 0);
            var lm = MedinaKit.Mesh("Liquid", liquid, MedinaMeshes.Lathe("perfume_liquid", new[] { new Vector2(0.026f, 0), new Vector2(0.064f, 0.028f), new Vector2(0.078f, 0.08f), new Vector2(0.064f, 0.13f), new Vector2(0f, 0.132f) }, 24, true, false), liquidMat, Vector3.zero, null, null, false, false);
            GameObjectUtility.SetStaticEditorFlags(lm, 0);
            var smoke = new GameObject("SmokePoint").transform; smoke.SetParent(flask, false); smoke.localPosition = new Vector3(0, 0.27f, 0);
            var sel = ChallengeInstaller.Selector(g, essences[0].vial.position + Vector3.up * 0.3f);

            var cam = MedinaGameplayInstaller.CloseUp(gcams, "Closeup_Parfum", P(-1.05f, 1.5f, -1.75f), P(0.1f, 0.88f, -0.15f), 44f);
            var hints = new GameObject("HintTargets").transform; hints.SetParent(g, false);
            Spot(hints, "Jasmin", P(xs[0] - 0.12f, 0.792f, -0.42f), shop.rotation);
            Spot(hints, "Oranger", P(xs[1] - 0.1f, 0.792f, -0.44f), shop.rotation);
            Spot(hints, "Ambre", P(xs[3] + 0.12f, 0.792f, -0.42f), shop.rotation);
            var burst = Spot(g, "BurstPoint", P(0, 1.15f, -0.36f), Quaternion.identity);

            var runner = g.gameObject.AddComponent<PerfumeChallenge>();
            runner.data = data; runner.closeUp = cam; runner.hintTargets = hints; runner.burstPoint = burst;
            runner.essences = essences; runner.liquid = liquid; runner.liquidRenderer = lm.GetComponent<MeshRenderer>(); runner.smokePoint = smoke; runner.selector = sel;
            runner.hostName = data.hostName;
            runner.riddle = "« Pour la mariée de ce soir :\n" +
                            "deux mesures de la fleur que l'on glisse derrière l'oreille les soirs d'été,\n" +
                            "une mesure de l'eau des orangers du Cap Bon,\n" +
                            "et une seule de ce qui fait durer le souvenir.\n" +
                            "La rose ? Garde-la pour la mère de la mariée. »";
            Station(g, runner, host, "Parler à Si Tahar", new Vector3(-0.3f, 0, -0.95f), new Vector3(-0.35f, 2.15f, 0.9f), new Vector3(0.95f, 0, -1.0f), new Vector3(-0.9f, 0, -0.9f));
        }

        // ------------------------------------------------------------------ défi 3 : l'échoppe des céramiques
        static void InstallTile(Transform root, Transform runtime, Transform gcams, ChallengeData data)
        {
            var host = Find(root, "Merchant_Ceramics_PLACEHOLDER");
            if (host == null) { Debug.LogError("[Challenges] Merchant_Ceramics_PLACEHOLDER not found."); return; }
            Vector3 W(float x, float y, float z) => ZitounaLayout.W(x, y, z);
            var g = new GameObject("Challenge_Carreau").transform; g.SetParent(runtime, false);
            g.SetPositionAndRotation(W(-0.6f, 0, 7.0f), ZitounaLayout.Rotation);

            var cam = MedinaGameplayInstaller.CloseUp(gcams, "Closeup_Carreau", W(1.4f, 1.7f, 3.0f), W(-2.0f, 1.3f, 5.8f), 48f);
            var hints = new GameObject("HintTargets").transform; hints.SetParent(g, false);
            Spot(hints, "Panneau", W(-1.45f, 0, 4.3f), ZitounaLayout.Rotation * Quaternion.Euler(0, -90, 0));
            var burst = Spot(g, "BurstPoint", W(-1.6f, 1.6f, 5.0f), Quaternion.identity);

            var runner = g.gameObject.AddComponent<TileChallenge>();
            runner.data = data; runner.closeUp = cam; runner.hintTargets = hints; runner.burstPoint = burst;
            runner.tileSprite = ProceduralTextures.QallalineTile(false);
            runner.intruderSprite = ProceduralTextures.QallalineTile(true);
            runner.hostName = data.hostName;
            var station = g.gameObject.AddComponent<ChallengeStation>();
            station.runner = runner; station.promptText = "Parler à Am Ali"; station.host = host;
            station.range = 1.8f; station.maxFacingAngle = 85f;
            station.interactionPoint = Spot(g, "InteractionPoint", W(-0.55f, 0, 7.1f), Quaternion.identity);
            station.promptAnchor = Spot(g, "PromptAnchor", host.position + Vector3.up * 2.1f, Quaternion.identity);
            station.standPoint = Spot(g, "StandPoint", W(0.3f, 0, 6.4f), Quaternion.identity);
            station.catSpot = Spot(g, "CatSpot", W(0.5f, 0, 5.4f), Quaternion.identity);
            station.lockedLine = "Marhba ! Tu cherches du travail ? Va d'abord saluer le Bey, au début de la grande rue : c'est lui qui t'envoie, non ?";
            station.abortLine = "Pas de souci. Le panneau t'attendra : il a déjà attendu deux siècles.";
        }

        // ------------------------------------------------------------------ défi 4 : le messager
        static void InstallMessenger(Transform root, Transform runtime, Transform gcams, ChallengeData data)
        {
            var g = new GameObject("Challenge_Messager").transform; g.SetParent(runtime, false);
            var home = new Vector3(-1.3f, 0f, -1.3f);
            var face = Quaternion.LookRotation(new Vector3(0f, 0f, -6f) - home);
            g.SetPositionAndRotation(home, face);
            var messenger = ChallengeInstaller.Artisan(g, "NPC_Slah_Messager_PLACEHOLDER", home, face, "M_Merchant_Robe_Messager", "#3f5873");
            // le mechmoum de jasmin dans la main droite
            var arm = messenger.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "ArmRight");
            if (arm != null)
            {
                var jas = MedinaMaterials.Emissive("M_Jasmine_Flower", MedinaMaterials.Hex("#fbfaf2"), MedinaMaterials.Hex("#fffbe8"), 0.15f);
                for (int i = 0; i < 7; i++)
                {
                    var f = MedinaKit.Sphere("Jasmine", arm, 0.017f, jas, new Vector3(Mathf.Cos(i * 0.9f) * 0.025f, -0.6f - (i % 3) * 0.012f, 0.06f + Mathf.Sin(i * 0.9f) * 0.025f));
                    GameObjectUtility.SetStaticEditorFlags(f, 0);
                }
            }
            var homeT = Spot(g, "Home", home, face);

            // le trajet : la rue, le souk, la place, la ruelle de l'est, l'impasse
            var routeRoot = new GameObject("Route").transform; routeRoot.SetParent(g, false);
            Vector3[] pts =
            {
                new(-0.4f, 0, 0.8f), new(0.3f, 0, 4.5f), new(0.9f, 0, 11f), new(1.1f, 0, 18.5f), new(0.7f, 0, 26f), new(0.1f, 0, 31.2f),
                new(-2.2f, 0, 34.1f), new(-5.2f, 0, 34.25f), new(-9.0f, 0, 34.25f), new(MessengerAlleyBuilder.ImpasseX, 0, 34.6f),
                new(MessengerAlleyBuilder.ImpasseX, 0, 37.8f), MessengerAlleyBuilder.DoorPoint + new Vector3(0.45f, 0, -0.2f),
            };
            var route = new List<Transform>();
            for (int i = 0; i < pts.Length; i++) route.Add(Spot(routeRoot, "P" + i.ToString("00"), pts[i], Quaternion.identity));
            var dest = Spot(g, "Destination", MessengerAlleyBuilder.DoorPoint, Quaternion.identity);

            // pétale de jasmin (prefab)
            var petal = PrefabFactory.Get("Props", "P_JasminePetals", () =>
            {
                var r = new GameObject("P_JasminePetals");
                var mat = MedinaMaterials.Emissive("M_Jasmine_Flower", MedinaMaterials.Hex("#fbfaf2"), MedinaMaterials.Hex("#fffbe8"), 0.15f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i / 5f * Mathf.PI * 2;
                    var s = MedinaKit.Mesh("Petal", r.transform, MedinaKit.SphereMesh, mat, new Vector3(Mathf.Cos(a) * 0.012f, 0, Mathf.Sin(a) * 0.012f), new Vector3(0, -a * Mathf.Rad2Deg, 0), new Vector3(0.022f, 0.004f, 0.011f), false, false);
                    GameObjectUtility.SetStaticEditorFlags(s, 0);
                }
                return r;
            });

            var cam = MedinaGameplayInstaller.CloseUp(gcams, "Closeup_Messager", new Vector3(1.0f, 1.6f, -4.7f), new Vector3(-1.2f, 1.35f, -1.0f), 44f);
            var hints = new GameObject("HintTargets").transform; hints.SetParent(g, false);
            Spot(hints, "Ruelle", new Vector3(-4.0f, 0, 34.25f), Quaternion.LookRotation(Vector3.left));
            Spot(hints, "Impasse", new Vector3(MessengerAlleyBuilder.ImpasseX, 0, 36.0f), Quaternion.LookRotation(Vector3.forward));
            Spot(hints, "Porte", MessengerAlleyBuilder.DoorPoint + new Vector3(-0.6f, 0, 0), Quaternion.LookRotation(Vector3.forward));

            var runner = g.gameObject.AddComponent<MessengerChallenge>();
            runner.data = data; runner.closeUp = cam; runner.hintTargets = hints; runner.burstPoint = Spot(g, "BurstPoint", MessengerAlleyBuilder.DoorPoint + Vector3.up * 1.4f, Quaternion.identity);
            runner.messenger = messenger; runner.messengerAnimator = messenger.GetComponent<PlayerProceduralAnimator>();
            runner.home = homeT; runner.route = route; runner.destination = dest; runner.petalPrefab = petal;
            runner.messengerName = data.hostName;
            var station = Station(g, runner, messenger, "Parler à Slah", Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, false);
            station.interactionPoint = Spot(g, "InteractionPoint", home + new Vector3(0.45f, 0, -1.0f), Quaternion.identity);
            station.promptAnchor = Spot(g, "PromptAnchor", home + Vector3.up * 2.1f, Quaternion.identity);
            station.catSpot = Spot(g, "CatSpot", home + new Vector3(0.8f, 0, -0.4f), Quaternion.identity);
            station.lockedLine = "Le Bey m'a dit d'attendre que tu aies aidé les artisans du souk : Am Hédi, Si Tahar et Am Ali. Reviens quand ce sera fait !";
            station.abortLine = "Tu abandonnes ? Bon… Le pli attendra. Reviens me voir quand tu seras prêt.";
            station.replayLine = "Encore une course ? Yalla, et cette fois, essaie de me suivre de plus près !";

            // plans fixes de la ruelle (priorité au-dessus de la place)
            float z = MessengerAlleyBuilder.AlleyZ;
            MedinaGameplayInstaller.Zone(gcams, "P_Ruelle_Entree", new Vector3(-9.25f, 2, z), new Vector3(9.6f, 4, 2.6f), 1, new Vector3(-3.0f, 2.7f, z + 1.05f), new Vector3(-11.5f, 1.2f, z - 0.15f), 50f);
            MedinaGameplayInstaller.Zone(gcams, "Q_Ruelle_Placette", new Vector3(-16.25f, 2, z), new Vector3(4.6f, 4, 4.9f), 1, new Vector3(-10.4f, 3.0f, z - 0.85f), new Vector3(-17.5f, 1.3f, z + 0.35f), 52f);
            MedinaGameplayInstaller.Zone(gcams, "R_Impasse", new Vector3(MessengerAlleyBuilder.ImpasseX, 2, 38.3f), new Vector3(2.0f, 4, 5.5f), 2, new Vector3(MessengerAlleyBuilder.ImpasseX - 0.05f, 2.75f, z - 0.15f), new Vector3(MessengerAlleyBuilder.ImpasseX + 0.05f, 1.15f, 41.2f), 48f);
        }

        /// <summary>Station d'un défi ; positions locales au repère du groupe (sauf si <paramref name="localSpots"/> est faux).</summary>
        static ChallengeStation Station(Transform g, ChallengeRunner runner, Transform host, string prompt, Vector3 ip, Vector3 anchor, Vector3 stand, Vector3 catSpot, bool localSpots = true)
        {
            var station = g.gameObject.AddComponent<ChallengeStation>();
            station.runner = runner; station.promptText = prompt; station.host = host;
            station.range = 2.0f; station.maxFacingAngle = 85f;
            if (!localSpots) return station;
            Transform L(string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(g, false); t.localPosition = p; return t; }
            station.interactionPoint = L("InteractionPoint", ip);
            station.promptAnchor = L("PromptAnchor", anchor);
            station.standPoint = L("StandPoint", stand);
            station.catSpot = L("CatSpot", catSpot);
            return station;
        }

        // ------------------------------------------------------------------ les cinq khamsas cachées
        static void InstallKhamsas(Transform root, Transform runtime)
        {
            var g = new GameObject("Secrets_Khamsas").transform; g.SetParent(runtime, false);
            var prefab = KhamsaPrefab();
            var fountain = Find(root, "Sabil_Fountain");
            var spots = new List<(Vector3 pos, Vector3 inward, string flavour)>
            {
                (new Vector3(1.97f, 2.3f, -8.2f), Vector3.right, "Au-dessus d'une fenêtre grillagée, une petite main de laiton veille sur la rue."),
                (new Vector3(-1.72f, 2.5f, 2.6f), Vector3.left, "Dans la pénombre du passage voûté, une khamsa usée par les années."),
                (fountain != null ? fountain.TransformPoint(new Vector3(1.15f, 2.15f, -0.06f)) : new Vector3(-4.4f, 2.1f, 40.4f), fountain != null ? fountain.forward : Vector3.left, "Près de la fontaine, une main protège l'eau offerte aux passants."),
                (new Vector3(-11.6f, 2.3f, MessengerAlleyBuilder.AlleyZ - MessengerAlleyBuilder.AlleyHalf + 0.02f), Vector3.back, "Une khamsa peinte en bleu, à hauteur d'épaule, dans la ruelle de l'est."),
                (new Vector3(MessengerAlleyBuilder.ImpasseX - MessengerAlleyBuilder.ImpasseHalf + 0.02f, 1.7f, 37.0f), Vector3.left, "Cachée derrière le bougainvillier de l'impasse, la cinquième main."),
            };
            for (int i = 0; i < spots.Count; i++)
            {
                var (pos, inward, flavour) = spots[i];
                var k = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
                k.name = $"Khamsa_{i + 1}";
                k.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(inward));
                var secret = k.AddComponent<KhamsaSecret>();
                secret.id = $"medina.khamsa.{i + 1}"; secret.flavour = flavour;
                secret.glint = k.transform.Find("Glint");
                secret.range = 1.9f; secret.maxFacingAngle = 80f;
                var ip = new GameObject("InteractionPoint").transform; ip.SetParent(k.transform, false);
                ip.position = new Vector3(pos.x, 0f, pos.z) - inward * 0.9f;
                secret.interactionPoint = ip;
            }
        }

        static GameObject KhamsaPrefab() => PrefabFactory.Get("Props", "P_Khamsa", () =>
        {
            var r = new GameObject("P_Khamsa");
            var mb = new MeshBuilder(1);
            // paume (face vers -Z local, plaquée au mur), cinq doigts arrondis, pouce et auriculaire symétriques
            mb.BevelBox(0, new Vector3(0, 0, -0.008f), new Vector3(0.07f, 0.075f, 0.012f), 0.004f, Quaternion.identity);
            float[] fx = { -0.03f, -0.0115f, 0.0065f, 0.024f }; float[] fh = { 0.055f, 0.068f, 0.066f, 0.05f };
            for (int i = 0; i < 4; i++) mb.BevelBox(0, new Vector3(fx[i] + 0.003f, 0.0375f + fh[i] / 2, -0.008f), new Vector3(0.014f, fh[i], 0.01f), 0.005f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(0.047f, 0.01f, -0.008f), new Vector3(0.014f, 0.045f, 0.01f), 0.005f, Quaternion.Euler(0, 0, -28));
            mb.AddMesh(0, MedinaKit.SphereMesh, Matrix4x4.TRS(new Vector3(0, 0, -0.016f), Quaternion.identity, new Vector3(0.022f, 0.022f, 0.006f)));
            var hand = mb.ToObject("Hand", r.transform, "khamsa_hand", new[] { M("M_Brass_Aged") });
            GameObjectUtility.SetStaticEditorFlags(hand, 0);
            hand.transform.localScale = Vector3.one * 1.6f;
            var glintMat = MedinaMaterials.Emissive("M_Khamsa_Glint", MedinaMaterials.Hex("#ffe2a0"), MedinaMaterials.Hex("#ffd27a"), 3f);
            var glint = MedinaKit.Mesh("Glint", r.transform, MedinaKit.SphereMesh, glintMat, new Vector3(0.03f, 0.08f, -0.03f), null, Vector3.one * 0.02f, false, false);
            GameObjectUtility.SetStaticEditorFlags(glint, 0);
            return r;
        });
    }
}

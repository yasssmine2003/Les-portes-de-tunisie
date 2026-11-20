using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Phase 1 : installe le système de défis dans la scène de la médina (appelé par MedinaGameplayInstaller,
    /// donc refait à chaque reconstruction, comme le reste du gameplay) :
    /// • les données (défis, cartes patrimoine, motifs de clous), conservées si elles existent déjà (textes éditables) ;
    /// • le ChallengeManager et le catalogue des découvertes (sauvegarde, jauge Mémoire) ;
    /// • le Bey, donneur de quêtes, au début de la rue (son prefab n'est pas modifié : on lui retire seulement le contrôle joueur) ;
    /// • Qattous, le chat guide ;
    /// • le défi 1 « L'apprenti chaouachi » dans la boutique de chéchias existante.
    /// Tout ce qui est posé dans la scène vit sous Gameplay/Runtime : rien n'est ajouté à l'architecture.
    /// </summary>
    public static class ChallengeInstaller
    {
        public const string ChallengeFolder = "Assets/_Project/ScriptableObjects/Challenges";
        public const string CardFolder = "Assets/_Project/ScriptableObjects/HeritageCards";
        const string DiscoveryFolder = "Assets/_Project/ScriptableObjects/Discoveries";

        static Material M(string n) => MedinaMaterials.Get(n);

        public static void Install(Transform root, Transform runtime, Transform gcams, GameObject systems, UITheme theme)
        {
            ThemeExtras(theme);

            // ---- données
            var croissant = DoorPatternLibrary.Get(DoorMotif.Croissant);
            var etoile = DoorPatternLibrary.Get(DoorMotif.Etoile);
            var cypres = DoorPatternLibrary.Get(DoorMotif.Cypres);
            var poisson = DoorPatternLibrary.Get(DoorMotif.Poisson);
            var stepIcons = ProceduralTextures.ChechiaStepIcons();
            var cardChechia = CardChechia();
            var chechia = ChallengeChechia(croissant, cardChechia);
            var more = ChallengeInstallerMedina.CreateData(cypres, etoile, poisson, chechia);
            AssetDatabase.SaveAssets();

            // ---- systèmes
            var cm = systems.AddComponent<ChallengeManager>();
            cm.regionName = "Médina";
            cm.challenges = new List<ChallengeData> { chechia, more.perfume, more.tile, more.messenger };
            cm.fragmentCatalogue = new List<DoorPatternData> { croissant, etoile, cypres, poisson };
            cm.cardCatalogue = new List<HeritageCardData> { cardChechia, more.cardAttarine, more.cardQallaline, more.cardRuelles };
            var journal = systems.GetComponent<DiscoveryJournal>();
            if (journal != null)
                journal.catalogue = AssetDatabase.FindAssets("t:DiscoveryData", new[] { DiscoveryFolder })
                    .Select(g => AssetDatabase.LoadAssetAtPath<DiscoveryData>(AssetDatabase.GUIDToAssetPath(g))).Where(d => d != null).OrderBy(d => d.name).ToList();

            // ---- le Bey, le chat, le défi 1
            var bey = PlaceBey(runtime);
            var cat = PlaceCat(runtime, bey);
            InstallChechia(root, runtime, gcams, chechia, stepIcons);
            ChallengeInstallerMedina.Install(root, runtime, gcams, more, bey);
            Debug.Log($"[Challenges] Installed: {cm.challenges.Count} challenge(s), Bey at {bey.position}, cat at {cat.position}.");
        }

        // =================================================================== thème
        static void ThemeExtras(UITheme theme)
        {
            if (theme == null) return;
            theme.arabic = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/Amiri-Regular.ttf");
            theme.dot = ProceduralTextures.UIDot();
            theme.medallion = ProceduralTextures.UIMedallion();
            if (MedinaAssetUtil.Load(ProceduralTextures.Folder, "T_SoftDot") == null) ProceduralTextures.SoftDot();
            theme.sparkMaterial = MedinaMaterials.Additive("M_FX_GoldSpark", "T_SoftDot", new Color(1f, 0.78f, 0.4f, 1f));
            EditorUtility.SetDirty(theme);
        }

        // =================================================================== données
        internal static T Asset<T>(string folder, string file, System.Action<T> fill) where T : ScriptableObject
        {
            MedinaAssetUtil.EnsureFolder(folder);
            string path = $"{folder}/{file}.asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); fill(a); AssetDatabase.CreateAsset(a, path); }
            return a; // les assets existants sont conservés : les auteurs peuvent les modifier
        }

        static HeritageCardData CardChechia() => Asset<HeritageCardData>(CardFolder, "HC_Medina_Chechia", c =>
        {
            c.id = "medina.card.chechia";
            c.titleFr = "La chéchia de Tunis";
            c.titleAr = "الشاشية التونسية";
            c.region = "Médina de Tunis";
            c.illustration = ProceduralTextures.HeritageChechia();
            c.history = "Bonnet de laine feutrée, la chéchia voyage avant d'être portée : tricotée à l'Ariana, foulée à El Battan dans les eaux de la Medjerda, cardée au chardon, teinte à Zaghouan, puis mise en forme à Tunis. " +
                        "Son savoir-faire a été implanté à Tunis par les Andalous chassés d'Espagne. L'artisanat a tant prospéré qu'il a occupé plusieurs souks de la médina, dont celui des Chaouachine, du nom de ses artisans.";
            c.sources = "fr.wikipedia.org/wiki/Chéchia (étapes, lieux, origine andalouse, souks construits en 1691) ; en.wikipedia.org/wiki/Chechia (étapes et lieux : Ariana, El Battan, El Alia, Zaghouan, Tunis). Dates de l'arrivée andalouse divergentes selon les sources : non affichées.";
        });

        static ChallengeData ChallengeChechia(DoorPatternData fragment, HeritageCardData card) => Asset<ChallengeData>(ChallengeFolder, "CH_Medina_01_Chechia", c =>
        {
            const string host = "Am Hédi";
            c.id = "medina.chechia"; c.order = 1; c.region = "medina";
            c.titleFr = "L'apprenti chaouachi";
            c.titleAr = "صانع الشواشي";
            c.location = "Souk des Chaouachine";
            c.description = "Am Hédi, maître chaouachi, cherche un apprenti. Remettez dans l'ordre les étapes de fabrication de la chéchia, puis retrouvez le rouge de la maison.";
            c.hostName = host;
            c.intro = new List<DialogueLine>
            {
                new(host, "Aslema ! C'est le Bey qui t'envoie ? Marhba bik. Moi, c'est Am Hédi : dans ma famille, on fait des chéchias depuis toujours.", "عسلامة! مرحبا بيك"),
                new(host, "Une chéchia ne naît ni en un jour, ni en un seul endroit. Elle voyage beaucoup avant d'arriver sur une tête !"),
                new(host, "Mon apprenti a mélangé toutes mes images… Remets les étapes dans l'ordre, de la laine jusqu'au bonnet."),
            };
            c.outro = new List<DialogueLine>
            {
                new(host, "Yaatik saha ! Tu as les mains et l'œil d'un vrai chaouachi.", "يعطيك الصحة"),
                new(host, "Tiens, prends ça. C'est un motif de clous que mon grand-père avait relevé sur une vieille porte : le croissant. Le Bey saura quoi en faire."),
            };
            c.beyCongrats = "Yaatik saha ! Am Hédi parle déjà de toi dans tout le souk.";
            c.fragment = fragment; c.heritageCard = card;
            c.requiredFlag = QuestGiver.IntroFlag;
            c.referenceTime = 120f;
            c.autoHintAfterFailures = 3;
            c.hints = new List<ChallengeHint>
            {
                new() { stage = 0, level = 1, target = "Laine", text = "Qattous se frotte contre le panier de laine. Tout commence par le fil : avant d'être un bonnet, la chéchia est tricotée à la main." },
                new() { stage = 0, level = 2, target = "Seuil", text = "Qattous trempe une patte dans une flaque et la secoue, vexé. Après le tricot, le bonnet est foulé dans l'eau chaude et le savon, et devient feutre. Les deux premières étapes se mettent en place." },
                new() { stage = 0, level = 3, target = "Seuil", text = "Qattous s'assoit, très sûr de lui : tricot, foulage, cardage, teinture, mise en forme. Il ne reste qu'à vérifier." },
                new() { stage = 1, level = 1, target = "Vitrine", text = "Qattous saute sur l'étal et fixe les chéchias de la vitrine, derrière Am Hédi. Le vrai rouge de la maison, c'est le leur." },
                new() { stage = 1, level = 2, target = "Vitrine", text = "Qattous pousse du nez deux chéchias sur le côté : celles-là ne sont pas les bonnes." },
                new() { stage = 1, level = 3, target = "Bonne", text = "Qattous se colle contre une chéchia et ronronne. C'est elle." },
            };
        });

        // =================================================================== le Bey
        static Transform PlaceBey(Transform runtime)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PlayerCharacterBuilder.Prefab(), runtime);
            go.name = "NPC_Bey";
            var pos = new Vector3(1.35f, 0f, -2.5f);
            var toSpawn = new Vector3(0f, 0f, -6f) - pos; toSpawn.y = 0;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(toSpawn));
            // personnage non joueur : on retire le contrôle (le prefab lui-même n'est pas modifié)
            var interactor = go.GetComponent<PlayerInteractor>(); if (interactor) Object.DestroyImmediate(interactor);
            var motor = go.GetComponent<PlayerMotor>(); if (motor) Object.DestroyImmediate(motor);
            var cc = go.GetComponent<CharacterController>(); if (cc) Object.DestroyImmediate(cc);
            var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.3f; cap.height = 1.76f; cap.center = new Vector3(0, 0.88f, 0);
            var camTarget = go.transform.Find("CameraTarget"); if (camTarget) camTarget.name = "LookTarget";

            var q = go.AddComponent<QuestGiver>();
            q.promptText = "Saluer le Bey";
            q.range = 2.4f; q.maxFacingAngle = 85f;
            var anchor = new GameObject("PromptAnchor").transform; anchor.SetParent(go.transform, false); anchor.localPosition = new Vector3(0, 2.05f, 0);
            q.promptAnchor = anchor;
            const string B = "Le Bey";
            q.introLines = new List<DialogueLine>
            {
                new(B, "Marhba bik, ya wlidi ! Bienvenue dans la médina de Tunis.", "مرحبا بيك يا وليدي"),
                new(B, "Une vieille carte, une clé ancienne… Alors c'est toi, le voyageur des Portes. On m'avait annoncé ta venue."),
                new(B, "Chaque porte de Tunisie garde la mémoire d'un lieu. Celle qui mène à la mer, vers Sidi Bou Saïd, ne s'ouvrira qu'à celui qui aura rassemblé la mémoire de la médina."),
                new(B, "Les artisans du souk ont besoin d'une main habile. Aide-les : chacun te confiera un fragment de porte, un motif de clous."),
                new(B, "Commence par Am Hédi, le chaouachi, sous les voûtes du souk, sur ta gauche. Ses chéchias sont les plus belles de Tunis… c'est lui qui le dit !"),
                new("", "Un chat roux se faufile entre vos jambes, la queue dressée en point d'interrogation."),
                new(B, "Ah, Qattous ! Ce chat connaît chaque pierre de la médina. Si tu hésites, appuie sur [H] : il te montrera le chemin."),
                new(B, "Yalla, bon courage !", "يلّا"),
            };
            q.allDoneLines = new List<DialogueLine>
            {
                new(B, "Tu as rassemblé la mémoire de la médina. Yaatik saha, ya wlidi."),
                new(B, "Écoute… On dirait que la mer t'appelle, du côté de Bab el Bhar."),
            };
            var spot = new GameObject("CatSpot").transform; spot.SetParent(go.transform, false); spot.localPosition = new Vector3(-0.7f, 0, 0.55f);
            return go.transform;
        }

        // =================================================================== le chat
        static Transform PlaceCat(Transform runtime, Transform bey)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(MedinaCatBuilder.Prefab(), runtime);
            go.name = "NPC_Qattous";
            go.transform.SetPositionAndRotation(new Vector3(0.9f, 0f, -4.1f), Quaternion.Euler(0, 210f, 0));
            var cat = go.GetComponent<HintGuideCat>();
            cat.beySpot = bey.Find("CatSpot");
            return go.transform;
        }

        // =================================================================== défi 1 : la boutique de chéchias
        static void InstallChechia(Transform root, Transform runtime, Transform gcams, ChallengeData data, Sprite[] icons)
        {
            var shop = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "L_11_Shop_Chechia");
            if (shop == null) { Debug.LogError("[Challenges] Chechia shop module L_11_Shop_Chechia not found."); return; }
            Vector3 P(float x, float y, float z) => shop.TransformPoint(new Vector3(x, y, z));
            Quaternion Facing(float yaw) => shop.rotation * Quaternion.Euler(0, yaw, 0);

            var g = new GameObject("Challenge_Chechia").transform;
            g.SetParent(runtime, false);
            g.SetPositionAndRotation(P(0, 0, 0), shop.rotation);

            // ---- l'artisan (personnage temporaire, construit comme les marchands de la Zitouna)
            var host = Artisan(g, "NPC_AmHedi_PLACEHOLDER", P(0.45f, 0.42f, 1.25f), Facing(180f), "M_Merchant_Robe_Chaouachi", "#5b4636");

            // ---- l'étal devant la boutique, avec les cinq chéchias candidates
            var table = new GameObject("Etal").transform; table.SetParent(g, false);
            table.localPosition = new Vector3(0, 0, -0.34f);
            MedinaKit.Box("Top", table, new Vector3(1.24f, 0.05f, 0.4f), M("M_WoodAged"), new Vector3(0, 0.76f, 0), null, true);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                MedinaKit.Box("Leg", table, new Vector3(0.05f, 0.74f, 0.05f), M("M_WoodAged"), new Vector3(sx * 0.56f, 0.37f, sz * 0.16f));
            var cloth = MedinaKit.Box("Cloth", table, new Vector3(1.0f, 0.006f, 0.34f), M("M_Kilim_Red"), new Vector3(0, 0.788f, 0));
            foreach (var r in table.GetComponentsInChildren<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);

            // nuances de rouge : une seule est celle des chéchias de la vitrine (M_Felt_Red)
            string[] reds = { "M_Felt_Red_Orange", "M_Felt_Red_Wine", "M_Felt_Red_Pink", "M_Felt_Red", "M_Felt_Red_Brown" };
            MedinaMaterials.Opaque("M_Felt_Red_Orange", "T_Grain", MedinaMaterials.Hex("#b9461f"), 0.1f, 0, 2f, 0.5f);
            MedinaMaterials.Opaque("M_Felt_Red_Wine", "T_Grain", MedinaMaterials.Hex("#741528"), 0.1f, 0, 2f, 0.5f);
            MedinaMaterials.Opaque("M_Felt_Red_Pink", "T_Grain", MedinaMaterials.Hex("#c43846"), 0.1f, 0, 2f, 0.5f);
            MedinaMaterials.Opaque("M_Felt_Red_Brown", "T_Grain", MedinaMaterials.Hex("#7c2c19"), 0.1f, 0, 2f, 0.5f);
            var felt = M("M_Felt_Red");
            var candidates = new List<Transform>();
            for (int i = 0; i < reds.Length; i++)
            {
                var c = PrefabFactory.Place(MedinaProps.Chechia(), table, new Vector3(-0.44f + i * 0.22f, 0.792f, -0.02f), new Vector3(0, i * 47f, 0));
                c.name = "Candidate_" + i;
                var mat = M(reds[i]);
                foreach (var r in c.GetComponentsInChildren<MeshRenderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++) if (mats[k] == felt) mats[k] = mat;
                    r.sharedMaterials = mats;
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                }
                candidates.Add(c.transform);
            }

            // ---- marqueur doré de sélection (losange de laiton)
            var sel = Selector(g, candidates[0].position + Vector3.up * 0.24f);

            // ---- caméra rapprochée : depuis la rue, sur l'étal et la vitrine
            // le joueur se place à droite de l'étal (standPoint) ; la caméra filme depuis la gauche, en léger surplomb
            var cam = MedinaGameplayInstaller.CloseUp(gcams, "Closeup_Chechia", P(-1.15f, 1.62f, -1.85f), P(0.12f, 0.98f, 0.1f), 47f);

            // ---- points d'indice du chat (orientés vers ce qu'il « montre »)
            var hints = new GameObject("HintTargets").transform; hints.SetParent(g, false);
            Transform Spot(string n, Vector3 local, float yaw)
            {
                var t = new GameObject(n).transform; t.SetParent(hints, false);
                t.localPosition = local; t.localRotation = Quaternion.Euler(0, yaw, 0);
                return t;
            }
            Spot("Laine", new Vector3(0.95f, 0.0f, -0.55f), 20f);
            Spot("Seuil", new Vector3(-0.55f, 0.0f, -0.75f), 150f);
            Spot("Vitrine", new Vector3(0.58f, 0.792f, -0.42f), 0f);
            const int correct = 3;
            Spot("Bonne", new Vector3(-0.44f + correct * 0.22f + 0.11f, 0.792f, -0.44f), -90f);
            var burst = new GameObject("BurstPoint").transform; burst.SetParent(g, false); burst.localPosition = new Vector3(0, 1.05f, -0.34f);

            // ---- la mécanique et la station
            var runner = g.gameObject.AddComponent<ChechiaChallenge>();
            runner.data = data; runner.closeUp = cam; runner.hintTargets = hints; runner.burstPoint = burst;
            runner.candidates = candidates; runner.correctCandidate = correct; runner.selector = sel;
            runner.hostName = data.hostName;
            string[] names = { "Tricot", "Foulage", "Cardage", "Teinture", "Mise en forme" };
            string[] places = { "à l'Ariana", "à El Battan", "à El Alia, au chardon", "à Zaghouan", "à Tunis" };
            runner.steps = new List<ChechiaChallenge.Step>();
            for (int i = 0; i < names.Length; i++) runner.steps.Add(new ChechiaChallenge.Step { name = names[i], place = places[i], icon = i < icons.Length ? icons[i] : null });

            var station = g.gameObject.AddComponent<ChallengeStation>();
            station.runner = runner;
            station.promptText = "Parler à Am Hédi";
            station.host = host;
            station.range = 2.0f; station.maxFacingAngle = 85f;
            var ip = new GameObject("InteractionPoint").transform; ip.SetParent(g, false); ip.localPosition = new Vector3(0.1f, 0, -0.95f);
            station.interactionPoint = ip;
            var pa = new GameObject("PromptAnchor").transform; pa.SetParent(g, false); pa.localPosition = new Vector3(0.45f, 2.15f, 0.9f);
            station.promptAnchor = pa;
            var stand = new GameObject("StandPoint").transform; stand.SetParent(g, false); stand.localPosition = new Vector3(0.95f, 0, -1.0f);
            station.standPoint = stand;
            var cs = new GameObject("CatSpot").transform; cs.SetParent(g, false); cs.localPosition = new Vector3(-0.8f, 0, -0.9f);
            station.catSpot = cs;
        }

        /// <summary>Losange de laiton doré qui flotte au-dessus de l'objet désigné (caché hors défi).</summary>
        internal static Transform Selector(Transform parent, Vector3 position)
        {
            var selMat = MedinaMaterials.Emissive("M_Selector_Gold", MedinaMaterials.Hex("#c99a44"), MedinaMaterials.Hex("#ffbf55"), 1.6f);
            var sel = new GameObject("Selector").transform; sel.SetParent(parent, false);
            var diamond = MedinaMeshes.Lathe("selector_diamond", new[] { new Vector2(0f, -0.04f), new Vector2(0.03f, 0f), new Vector2(0f, 0.04f) }, 4, false, false);
            var dm = MedinaKit.Mesh("Diamond", sel, diamond, selMat, Vector3.zero, null, null, false, false);
            GameObjectUtility.SetStaticEditorFlags(dm, 0);
            sel.position = position;
            sel.gameObject.SetActive(false);
            return sel;
        }

        /// <summary>Petit étal de bois devant une boutique (plateau à 0,79 m), non statique, avec collision.</summary>
        internal static Transform Etal(Transform parent, float localZ, float width = 1.24f)
        {
            var table = new GameObject("Etal").transform; table.SetParent(parent, false);
            table.localPosition = new Vector3(0, 0, localZ);
            MedinaKit.Box("Top", table, new Vector3(width, 0.05f, 0.4f), M("M_WoodAged"), new Vector3(0, 0.76f, 0), null, true);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                MedinaKit.Box("Leg", table, new Vector3(0.05f, 0.74f, 0.05f), M("M_WoodAged"), new Vector3(sx * (width / 2 - 0.06f), 0.37f, sz * 0.16f));
            MedinaKit.Box("Cloth", table, new Vector3(width - 0.24f, 0.006f, 0.34f), M("M_Kilim_Red"), new Vector3(0, 0.788f, 0));
            foreach (var r in table.GetComponentsInChildren<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            return table;
        }

        /// <summary>Personnage temporaire d'artisan : silhouette du Bey dépaquetée, sans contrôle, robe recolorée.</summary>
        internal static Transform Artisan(Transform parent, string name, Vector3 pos, Quaternion rot, string robeMat, string hex)
        {
            var robe = MedinaMaterials.Opaque(robeMat, "T_Grain", MedinaMaterials.Hex(hex), 0.12f, 0, 3f, 0.4f);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PlayerCharacterBuilder.Prefab(), parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, rot);
            foreach (var c in go.GetComponents<MonoBehaviour>()) if (!(c is PlayerProceduralAnimator)) Object.DestroyImmediate(c);
            var cc = go.GetComponent<CharacterController>(); if (cc) Object.DestroyImmediate(cc);
            var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.28f; cap.height = 1.76f; cap.center = new Vector3(0, 0.88f, 0);
            foreach (var t in go.GetComponentsInChildren<Transform>(true).Where(t => t.name == "MapAndKey" || t.name == "CameraTarget").ToList()) Object.DestroyImmediate(t.gameObject);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && (mats[i].name == "M_Char_Jebba" || mats[i].name == "M_Kilim_Red")) mats[i] = robe;
                r.sharedMaterials = mats;
            }
            return go.transform;
        }
    }
}

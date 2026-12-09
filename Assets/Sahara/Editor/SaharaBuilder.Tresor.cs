using System.Collections.Generic;
using System.Linq;
using PortesDeTunisie.EditorTools;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Chapitre III — la chasse au trésor. Installe, sur la scène existante (sans toucher au relief ni aux lieux) :
    /// les quatre signes gravés (stèle de la maison creusée, tablette du ksar, coffret de l'oasis, éclat du sommet), le carnet
    /// et l'interface (comme à Sidi Bou), la révélation progressive des lieux sur la carte, et le site du trésor au creux des
    /// deux grandes dunes au nord-nord-est du sommet : coffre, drapeau, hampe, lumières, plans de la cinématique, musique.
    /// Tout est rangé sous « Gameplay/ChasseAuTresor » (et « _Cameras/Tresor ») : relancer l'installation remplace sans doubler.
    /// Commande « tresor ».
    /// </summary>
    public static partial class SaharaBuilder
    {
        const string DossierTresor = "Assets/Sahara/Art/Tresor";
        const string DossierDonnees = "Assets/Sahara/Data/Tresor";
        public static readonly Vector3 SiteTresor = new(538f, 0f, 580f);   // le creux où se rejoignent la dune nord et la dune est
        static readonly Vector3 SommetChasse = new(440f, 48.63f, 300f);

        public const string Indice1 = "« Là où les anciens protégeaient leurs réserves derrière des centaines de petites portes, tu trouveras le prochain signe. Cherche le grand grenier de pierre et de terre. »";
        public const string Indice2 = "« Les greniers ont gardé le secret, mais la vie ne peut survivre sans eau. Suis les palmiers jusqu'à la source où le désert offre son eau aux voyageurs. »";
        public const string Indice3 = "« Tu as trouvé l'eau qui nourrit le désert. Mais pour voir ce que le sable cache, il faut prendre de la hauteur. Monte jusqu'au sommet qui domine les dunes. Là-haut, le dernier secret t'attend. »";
        public const string Indice4 = "« Regarde les dunes qui s'étendent devant toi. Là où deux grandes dunes se rejoignent, à l'abri du vent, repose ce que tu cherches. Descends vers leur rencontre. Le sable garde le dernier héritage. »";
        public const string TexteFinal =
            "Certains trésors ne se mesurent pas à leur richesse.\n" +
            "Ils traversent le temps, les générations et les frontières.\n" +
            "Ils portent les souvenirs de ceux qui nous ont précédés et l'espoir de ceux qui viendront après nous.\n" +
            "Le véritable trésor de cette terre n'a jamais été caché dans le sable.\n" +
            "Il était dans ce qu'elle représente pour nous.";
        public const string TitreFinal = "LA TUNISIE, NOTRE TRÉSOR.";
        public const string TitreFinalAr = "تونس، كنزنا الأبدي";
        const string LieuMat = "Sommet du Grand Erg";
        public static readonly string[] Objectifs =
        {
            "Explorer l'intérieur de la maison troglodyte",
            "Trouver le grand grenier de pierre et de terre : le ksar, et chercher à l'intérieur",
            "Suivre les palmiers jusqu'à la source de l'oasis",
            "Monter au sommet qui domine les dunes",
            "Descendre là où deux grandes dunes se rejoignent, à l'abri du vent",
            "Le dernier hommage reste à accomplir. Porte le drapeau tunisien jusqu'au sommet du Grand Erg.",
            "Le drapeau flotte au sommet du Grand Erg : le dernier hommage est accompli"
        };

        // ================================================================ point d'entrée
        public static string InstallerTresor()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            var jeu = racine != null ? racine.Find("Gameplay") : null;
            if (jeu == null) return "ÉCHEC : Gameplay introuvable dans le Sahara";
            var cams = Object.FindAnyObjectByType<CameraDirector>()?.transform.parent ?? racine.Find("_Cameras");
            var rapport = new System.Text.StringBuilder();

            rapport.AppendLine(AmeliorerAccesMatmata());
            ImporterTresor();
            var mats = MateriauxTresor();

            // ---- nettoyage (sans doublons)
            foreach (var n in new[] { "ChasseAuTresor" }) { var o = jeu.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
            { var o = cams.Find("Tresor"); if (o) Object.DestroyImmediate(o.gameObject); }
            Physics.SyncTransforms();
            var groupe = new GameObject("ChasseAuTresor").transform; groupe.SetParent(jeu, false);
            var gcams = new GameObject("Tresor").transform; gcams.SetParent(cams, false);

            // ---- carnet et interface (journal + GameUI, comme à Sidi Bou)
            var donnees = DonneesTresor();
            var systemes = jeu.Find("Systemes") ?? new GameObject("Systemes").transform;
            systemes.SetParent(jeu, false);
            var journal = systemes.GetComponent<DiscoveryJournal>() ?? systemes.gameObject.AddComponent<DiscoveryJournal>();
            journal.catalogue = donnees.ToList();
            journal.catalogue.AddRange(InstallerSouvenirs(systemes.gameObject));   // la mémoire du Sahara
            var ui = systemes.GetComponent<GameUI>() ?? systemes.gameObject.AddComponent<GameUI>();
            ui.theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/UITheme_Medina.asset");
            ui.maps = null; ui.showControlsHint = false;
            EditorUtility.SetDirty(journal); EditorUtility.SetDirty(ui);
            if (systemes.GetComponent<SaharaAllure>() == null) systemes.gameObject.AddComponent<SaharaAllure>();   // [V] allure du désert

            // ---- les quatre signes
            var postes = new DiscoveryInteractable[4];
            postes[0] = PoserRocheMatmata(groupe, gcams, donnees[1], mats);
            postes[1] = PoserPierreKsar(groupe, gcams, donnees[2], mats);
            postes[2] = PoserCoffret(groupe, gcams, donnees[3], mats);
            postes[3] = PoserFragment(groupe, gcams, donnees[4], mats);
            foreach (var p in postes) rapport.AppendLine($"signe « {p.discovery.title} » en ({p.transform.position.x:0.0}, {p.transform.position.y:0.0}, {p.transform.position.z:0.0})");

            // ---- le site du trésor
            var ciné = PoserTresor(groupe, gcams, mats, out var c);
            ObjetDrapeau();
            rapport.AppendLine(ciné.hymne != null ? $"hymne : {AssetDatabase.GetAssetPath(ciné.hymne)} ({ciné.hymne.length:0.0} s)" : "hymne : HumatAlHima introuvable (à assigner sur CinematiqueTresor)");
            rapport.AppendLine($"mât du Grand Erg en ({ciné.hampe.transform.position.x:0.0}, {ciné.hampe.transform.position.y:0.0}, {ciné.hampe.transform.position.z:0.0})");
            rapport.AppendLine(ciné.extrait != null ? $"extrait : {AssetDatabase.GetAssetPath(ciné.extrait)} ({ciné.extrait.length:0.0} s)" : "extrait : SequenceAudio introuvable (à assigner sur CinematiqueTresor)");
            rapport.AppendLine($"trésor au creux des dunes en ({c.x:0.0}, {c.y:0.0}, {c.z:0.0}), à {Vector2.Distance(new Vector2(c.x, c.z), new Vector2(SommetChasse.x, SommetChasse.z)):0} m du sommet");

            // ---- la chasse
            var chasse = groupe.gameObject.AddComponent<ChasseAuTresor>();
            chasse.recit = donnees[0]; chasse.indices = new[] { donnees[1], donnees[2], donnees[3], donnees[4] }; chasse.final = donnees[5];
            chasse.recitIntro = RecitIntro;
            chasse.postes = postes;
            chasse.objectifs = Objectifs.ToArray();
            chasse.lieuSuivant = new[] { "Ksar des greniers", "Oasis de la source", "Sommet de la grande dune", "" };
            chasse.lieux = new List<ChasseAuTresor.Lieu>
            {
                new() { id = "maison", nom = "la maison troglodyte", position = new Vector3(MatmataSA.Centre.x, MatmataSA.Sol, MatmataSA.Centre.y), rayon = 22f },
                new() { id = "ksar", nom = "le ksar des greniers", position = KsarSA.Centre, rayon = 45f },
                new() { id = "oasis", nom = "l'oasis de la source", position = new Vector3(OasisSA.Centre.x, OasisSA.Sol, OasisSA.Centre.y), rayon = 45f },
                new() { id = "sommet", nom = "le sommet de la grande dune", position = SommetChasse, rayon = 14f },
            };
            chasse.cinematique = ciné; chasse.lieuMat = LieuMat;
            EditorUtility.SetDirty(chasse);

            // ---- la carte : les lieux se révèlent au fil des signes
            var carte = Object.FindAnyObjectByType<SaharaCarte>();
            if (carte != null)
            {
                foreach (var l in carte.lieux)
                    l.drapeau = l.nom.StartsWith("Ksar") ? "sahara.indice.1" : l.nom.StartsWith("Oasis") ? "sahara.indice.2" : l.nom.StartsWith("Sommet de la") ? "sahara.indice.3" : "";
                carte.lieux.RemoveAll(l => l.nom == LieuMat);
                carte.lieux.Add(new SaharaCarte.Lieu { nom = LieuMat, court = "Grand Erg", drapeau = ChasseAuTresor.DrapeauTresor, rayonArrivee = 8f, position = ciné.hampe.transform.position,
                    detail = "Le plus haut sommet de l'erg. Un mât de bois attend là-haut le drapeau tunisien : le dernier hommage du voyage." });
                EditorUtility.SetDirty(carte);
            }
            // ---- l'arrivée : premier objectif, entrée du chapitre au carnet
            var ap = Object.FindObjectsByType<ArrivalPoint>(FindObjectsInactive.Include).FirstOrDefault(a => a.arrivalId == ArriveeDepuisSidiBou);
            if (ap != null) { ap.objectiveText = Objectifs[0]; ap.chapterEntry = donnees[0]; EditorUtility.SetDirty(ap); }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return rapport.ToString();
        }

        const string RecitIntro =
            "Au bout de l'escalier de la crique, la porte du désert t'a mené jusqu'au Grand Erg. On raconte qu'une personne d'une " +
            "génération ancienne a caché ici un trésor, et qu'elle a semé quatre signes gravés pour que seul le trouve celui qui " +
            "prendra le temps d'explorer le désert, de l'observer et de le comprendre. Le premier signe attendrait quelque part dans la maison " +
            "creusée dans la terre.";

        // ================================================================ données (carnet)
        static DiscoveryData Donnee(string fichier, string id, string titre, string cat, string inscription, string recit, string histoire)
        {
            MedinaAssetUtil.EnsureFolder(DossierDonnees);
            var chemin = $"{DossierDonnees}/{fichier}.asset";
            var d = AssetDatabase.LoadAssetAtPath<DiscoveryData>(chemin);
            if (d == null) { d = ScriptableObject.CreateInstance<DiscoveryData>(); AssetDatabase.CreateAsset(d, chemin); }
            d.id = id; d.title = titre; d.category = cat; d.region = "Le Sahara";
            d.inscription = inscription; d.inscriptionIsFictional = true; d.narrative = recit; d.historicalNote = histoire;
            EditorUtility.SetDirty(d);
            return d;
        }

        static DiscoveryData[] DonneesTresor() => new[]
        {
            Donnee("DISC_SA_Recit", "sahara.tresor.recit", "Chapitre III — Le trésor perdu de la Tunisie", "Chapitre III",
                "« Ce que je laisse au désert, je le confie à qui saura le lire. »", RecitIntro,
                "Le Grand Erg oriental est une vaste mer de dunes qui s'étend du sud de la Tunisie jusqu'en Algérie ; ses plus hautes dunes peuvent dépasser cent mètres.\n\nFiction de jeu : le trésor, ses signes et la personne qui les a laissés sont inventés pour l'aventure."),
            Donnee("DISC_SA_Indice_1", "sahara.indice.1", "La pierre polie de la maison creusée", "Signe I", Indice1,
                "Au fond de la pièce est de la maison troglodyte, une pierre ronde affleure de la paroi de terre, plus lisse et plus lustrée que toutes les autres, comme usée par des générations de mains. De près, on y devine une gravure minuscule : deux rangées de petites portes voûtées. Le texte parle d'un grand grenier de pierre et de terre aux centaines de petites portes : le ksar.",
                "Dans la région de Matmata, des familles berbères ont creusé leurs maisons dans le sol : une cour circulaire à ciel ouvert, au fond d'un large puits, sur laquelle s'ouvrent des chambres taillées dans la terre. La fraîcheur s'y garde l'été, la chaleur l'hiver.\n\nReconstitution : la pierre gravée et son message sont inventés pour le jeu."),
            Donnee("DISC_SA_Indice_2", "sahara.indice.2", "La pierre taillée du grenier", "Signe II", Indice2,
                "Dans la cour du ksar, au pied du mur des ghorfas, à côté d'une petite porte de grenier, un moellon de grès est plus finement taillé que ses voisins. Sous la patine, un palmier est gravé au-dessus de trois ondes : l'eau. Le signe t'envoie plus loin, là où poussent les palmiers, à la source.",
                "Les ksour du sud tunisien, comme Ksar Ouled Soltane près de Tataouine, sont des greniers fortifiés : des ghorfas, cellules voûtées superposées sur plusieurs niveaux, où chaque famille gardait ses réserves de grain et d'huile derrière de petites portes de bois.\n\nReconstitution : la pierre gravée et son message sont inventés pour le jeu."),
            Donnee("DISC_SA_Indice_3", "sahara.indice.3", "Le coffret de l'oasis", "Signe III", Indice3,
                "Près de l'abri des voyageurs, un petit coffret de bois usé attend sur une pierre plate. Sur son couvercle, l'étoile et trois points : le troisième signe. Il faut maintenant prendre de la hauteur : le sommet de la grande dune domine tout l'erg.",
                "Ksar Ghilane est une oasis aux portes du Grand Erg oriental, née d'une source qui jaillit au milieu des dunes. Caravanes et voyageurs s'y arrêtent depuis longtemps pour l'eau et l'ombre des palmiers.\n\nReconstitution : le coffret et son message sont inventés pour le jeu."),
            Donnee("DISC_SA_Indice_4", "sahara.indice.4", "L'éclat de tablette du sommet", "Signe IV", Indice4,
                "Au sommet, un éclat de tablette repose sur un petit cairn, tourné vers le nord-nord-est. Quatre points : le dernier signe. Devant toi, deux grandes dunes se rejoignent ; leurs versants abrupts dessinent un creux à l'abri du vent.",
                "Une dune a un versant doux, face au vent, et un versant abrupt sous le vent, où le sable glisse et se dépose : la face d'avalanche. Là où deux dunes se rencontrent, leurs faces abritées forment des creux protégés du vent.\n\nReconstitution : le cairn et l'éclat gravé sont inventés pour le jeu."),
            Donnee("DISC_SA_Tresor", "sahara.tresor.drapeau", "Le dernier héritage", "Trésor", TexteFinal.Replace("\n", " ") + "\n\n" + TitreFinal,
                "Au creux des deux dunes, le coffre ancien gardait un drapeau soigneusement plié : rouge, frappé d'un disque blanc portant un croissant et une étoile rouges. Le voyageur l'a vu se déplier au vent du désert, puis l'a planté là où le sable l'avait gardé.",
                "Le drapeau tunisien est rouge ; au centre, un disque blanc porte un croissant et une étoile à cinq branches, rouges. Son dessin remonte au XIXe siècle ; ses proportions ont été précisées par la loi organique du 30 juin 1999 (largeur des deux tiers de la longueur, disque d'un diamètre égal au tiers de la longueur).\n\nFiction de jeu : le coffre, les signes et leur auteur sont inventés pour l'aventure."),
        };

        // ================================================================ import et matériaux
        static void ImporterTresor()
        {
            foreach (var f in new[] { "RocheLisse", "PierreGrenier", "Coffret", "Fragment", "Coffre", "Site" })
            {
                var chemin = $"{DossierTresor}/SM_TR_{f}.fbx";
                var imp = AssetImporter.GetAtPath(chemin) as ModelImporter; if (imp == null) continue;
                bool change = imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.animationType != ModelImporterAnimationType.None;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.animationType = ModelImporterAnimationType.None;
                imp.importNormals = ModelImporterNormals.Import; imp.isReadable = false;
                imp.addCollider = false;
                if (change) imp.SaveAndReimport();
            }
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { $"{DossierTresor}/Textures" }))
            {
                var chemin = AssetDatabase.GUIDToAssetPath(g);
                var ti = (TextureImporter)AssetImporter.GetAtPath(chemin);
                bool normale = chemin.EndsWith("_N.png");
                bool ok = ti.textureType == (normale ? TextureImporterType.NormalMap : TextureImporterType.Default) && ti.anisoLevel == 4;
                if (ok) continue;
                ti.textureType = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; ti.anisoLevel = 4;
                ti.maxTextureSize = chemin.Contains("Drapeau") ? 2048 : 1024;
                ti.wrapMode = chemin.Contains("Drapeau") || chemin.Contains("Sceau") || chemin.Contains("RocheLisse") || chemin.Contains("PierreGrenier") || chemin.Contains("Medaillon") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.SaveAndReimport();
            }
            var mus = "Assets/Sahara/Audio/MUS_Sahara_Tresor.wav";
            if (AssetImporter.GetAtPath(mus) is AudioImporter ai)
            {
                var s = ai.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.Streaming) { s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f; ai.defaultSampleSettings = s; ai.SaveAndReimport(); }
            }
        }

        static Texture2D TexT(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierTresor}/Textures/{n}.png");

        static Material MatT(string nom, string alb, string nrm, Color teinte, float lisse, float metal = 0f, float nrmForce = 1f)
        {
            MedinaAssetUtil.EnsureFolder($"{DossierTresor}/Materials");
            var chemin = $"{DossierTresor}/Materials/{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
            m.SetColor("_BaseColor", teinte);
            if (alb != null) m.SetTexture("_BaseMap", TexT(alb));
            if (nrm != null) { m.SetTexture("_BumpMap", TexT(nrm)); m.SetFloat("_BumpScale", nrmForce); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Dictionary<string, Material> MateriauxTresor()
        {
            var d = new Dictionary<string, Material>
            {
                ["M_TR_Pierre"] = MatT("M_TR_Pierre", "T_TR_Pierre_A", "T_TR_Pierre_N", new Color(0.93f, 0.80f, 0.63f), 0.12f),
                ["M_TR_Argile"] = MatT("M_TR_Argile", "T_TR_Pierre_A", "T_TR_Pierre_N", new Color(0.86f, 0.60f, 0.42f), 0.1f, 0, 0.6f),
                ["M_TR_RocheLisse"] = MatT("M_TR_RocheLisse", "T_TR_RocheLisse_A", "T_TR_RocheLisse_N", Color.white, 0.62f, 0, 0.8f),
                ["M_TR_PierreGrenier"] = MatT("M_TR_PierreGrenier", "T_TR_PierreGrenier_A", "T_TR_PierreGrenier_N", new Color(0.86f, 0.76f, 0.68f), 0.16f, 0, 1.2f),
                ["M_TR_Sceau_3"] = MatT("M_TR_Sceau_3", "T_TR_Sceau_3_A", "T_TR_Sceau_3_N", new Color(0.55f, 0.40f, 0.27f), 0.2f),
                ["M_TR_Sceau_4"] = MatT("M_TR_Sceau_4", "T_TR_Sceau_4_A", "T_TR_Sceau_4_N", new Color(0.93f, 0.80f, 0.63f), 0.12f),
                ["M_TR_Bois"] = MatT("M_TR_Bois", "T_TR_Bois_A", "T_TR_Bois_N", Color.white, 0.32f),
                ["M_TR_BoisClair"] = MatT("M_TR_BoisClair", "T_TR_Bois_A", "T_TR_Bois_N", new Color(1f, 0.93f, 0.82f), 0.18f, 0, 0.8f),
                ["M_TR_Laiton"] = MatT("M_TR_Laiton", "T_TR_Laiton_A", "T_TR_Laiton_N", new Color(0.8f, 0.72f, 0.6f), 0.5f, 1f, 0.6f),
                ["M_TR_Medaillon"] = MatT("M_TR_Medaillon", "T_TR_Medaillon_A", "T_TR_Medaillon_N", Color.white, 0.55f, 1f, 0.8f),
                ["M_TR_Fer"] = MatT("M_TR_Fer", null, null, new Color(0.07f, 0.06f, 0.05f), 0.35f, 0.6f),
                ["M_TR_Velours"] = MatT("M_TR_Velours", "T_TR_Velours_A", null, Color.white, 0.06f),
                ["M_TR_Drapeau"] = MatT("M_TR_Drapeau", "T_TR_Drapeau_A", "T_TR_Tissu_N", Color.white, 0.3f, 0, 0.35f),
            };
            // le tissu : la trame (normale) se répète, le dessin non
            var fl = d["M_TR_Drapeau"];
            fl.SetTexture("_BumpMap", null); fl.DisableKeyword("_NORMALMAP");
            fl.SetTexture("_DetailNormalMap", TexT("T_TR_Tissu_N")); fl.SetFloat("_DetailNormalMapScale", 0.45f);
            fl.SetTextureScale("_DetailAlbedoMap", new Vector2(60f, 40f));
            fl.SetTexture("_DetailMask", null);
            fl.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(fl);
            return d;
        }

        static void Habiller(GameObject go, Dictionary<string, Material> mats, string[] ordre = null)
        {
            // l'import ne crée pas de matériaux : on les rend dans l'ordre des emplacements du FBX (noms Blender)
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var noms = NomsEmplacements(r);
                r.sharedMaterials = noms.Select(n => mats.TryGetValue(n, out var m) ? m : mats["M_TR_Pierre"]).ToArray();
            }
        }

        /// <summary>Noms des matériaux Blender d'un rendu (lus dans le FBX importé, sans les créer).</summary>
        static string[] NomsEmplacements(MeshRenderer r)
        {
            var mf = r.GetComponent<MeshFilter>();
            var chemin = AssetDatabase.GetAssetPath(mf.sharedMesh);
            if (!_noms.TryGetValue(chemin, out var table)) { table = LireNomsFbx(chemin); _noms[chemin] = table; }
            return table.TryGetValue(mf.sharedMesh.name, out var n) ? n : Enumerable.Repeat("M_TR_Pierre", mf.sharedMesh.subMeshCount).ToArray();
        }
        static readonly Dictionary<string, Dictionary<string, string[]>> _noms = new();

        static Dictionary<string, string[]> LireNomsFbx(string chemin)
        {
            // l'importeur sait encore les noms des matériaux sources ; on les relit en important temporairement les descriptions
            var res = new Dictionary<string, string[]>();
            var imp = AssetImporter.GetAtPath(chemin) as ModelImporter;
            var avant = imp.materialImportMode;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            imp.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                res[mf.sharedMesh.name] = r.sharedMaterials.Select(m => m != null ? m.name : "M_TR_Pierre").ToArray();
            }
            imp.materialImportMode = avant;
            imp.SaveAndReimport();
            return res;
        }

        // ================================================================ outils de pose
        static float SolTerrain(Vector3 p)
        {
            float best = float.NaN;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, 400f, p.z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider is TerrainCollider && (float.IsNaN(best) || h.point.y > best)) best = h.point.y;
            return float.IsNaN(best) ? p.y : best;
        }
        static Vector3 SurSol(Vector3 p) { p.y = SolSurface(p); return p; }
        /// <summary>Le sol réel (terrain ou objet), sans le voyageur.</summary>
        static float SolSurface(Vector3 p)
        {
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 40f, p.z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.GetComponentInParent<PlayerMotor>() == null) return h.point.y;
            return SolTerrain(p);
        }
        static Vector3 NormaleSol(Vector3 p)
        {
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 40f, p.z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.GetComponentInParent<PlayerMotor>() == null) return h.normal;
            return Vector3.up;
        }
        /// <summary>Place libre (rien d'autre que le sol dans la boîte), cherchée en spirale autour du point voulu.</summary>
        static Vector3 PlaceLibre(Vector3 voulu, Vector3 demi, Quaternion rot, float pas = 0.6f, int essais = 30)
        {
            for (int k = 0; k < essais; k++)
            {
                var q = voulu + Quaternion.Euler(0, k * 61f, 0) * Vector3.forward * (k == 0 ? 0f : pas * (1 + k / 6));
                q = SurSol(q);
                bool libre = true;
                foreach (var c in Physics.OverlapBox(q + Vector3.up * (demi.y + 0.15f), demi, rot, ~0, QueryTriggerInteraction.Ignore))
                    if (!(c is TerrainCollider) && c.GetComponentInParent<PlayerMotor>() == null) { libre = false; break; }
                if (libre) return q;
            }
            return SurSol(voulu);
        }

        static Vector3 _avantModele = Vector3.forward;   // l'avant des modèles Blender (−Y) une fois importés

        static GameObject Poser(string fbx, Transform parent, string nom, Vector3 pos, Vector3 face, Dictionary<string, Material> mats)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierTresor}/SM_TR_{fbx}.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nom;
            // l'avant du modèle : le côté du sceau gravé (ou de la serrure)
            var marque = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("_Sceau") || t.name == "Serrure");
            Vector3 avantLocal = _avantModele;
            if (marque != null && !marque.name.StartsWith("Coffret"))   // le sceau du coffret est sur le dessus : même axe que les autres modèles
            {
                var r = marque.GetComponent<MeshRenderer>();
                var c = r != null ? r.bounds.center : marque.position;
                var v = go.transform.InverseTransformPoint(c); v.y = 0;
                if (v.sqrMagnitude > 1e-4f) { avantLocal = v.normalized; _avantModele = avantLocal; }
            }
            face.y = 0; face.Normalize();
            go.transform.rotation = Quaternion.FromToRotation(avantLocal, face);
            go.transform.rotation = Quaternion.Euler(0, go.transform.eulerAngles.y, 0);
            go.transform.position = pos;
            Habiller(go, mats);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        static DiscoveryInteractable Signe(Transform parent, Transform gcams, GameObject objet, DiscoveryData d, string invite, Vector3 camPos, Vector3 camVise, float fov, Vector3 face, Vector3? interaction = null, float portee = 2.3f, float angle = 85f)
        {
            var go = new GameObject("Interaction"); go.transform.SetParent(objet.transform, false);
            var b = Bornes(objet);
            go.transform.position = interaction ?? SurSol(b.center + face * (b.extents.magnitude * 0.6f + 0.6f));
            var a = new GameObject("Invite").transform; a.SetParent(go.transform, false); a.position = new Vector3(b.center.x, b.max.y + 0.35f, b.center.z);
            var cam = CamFixe(gcams, "CM_" + objet.name, camPos, camVise, fov, 0);
            var lens = cam.Lens; lens.NearClipPlane = 0.05f; cam.Lens = lens;
            var di = go.AddComponent<DiscoveryInteractable>();
            di.discovery = d; di.promptText = invite; di.promptTextRead = "Relire le signe"; di.promptAnchor = a;
            di.closeUpCamera = cam; di.range = portee; di.maxFacingAngle = angle; di.revealDelay = 1.2f;
            // collision simple pour ne pas traverser l'objet
            var col = objet.AddComponent<BoxCollider>();
            col.center = objet.transform.InverseTransformPoint(b.center);
            var s = objet.transform.InverseTransformVector(b.size); col.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) * 0.9f;
            return di;
        }

        static Bounds Bornes(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static AudioClip TrouverClip(string nom) => AssetDatabase.FindAssets(nom + " t:AudioClip", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(pth => System.IO.Path.GetFileNameWithoutExtension(pth) == nom)
            .OrderBy(pth => pth.StartsWith("Assets/Sahara/") ? 0 : 1)
            .Select(pth =>
            {
                if (AssetImporter.GetAtPath(pth) is AudioImporter ai)
                {
                    var st = ai.defaultSampleSettings;
                    if (st.loadType != AudioClipLoadType.CompressedInMemory || !ai.loadInBackground)
                    { st.loadType = AudioClipLoadType.CompressedInMemory; st.preloadAudioData = true; ai.defaultSampleSettings = st; ai.loadInBackground = true; ai.SaveAndReimport(); }
                }
                return AssetDatabase.LoadAssetAtPath<AudioClip>(pth);
            })
            .FirstOrDefault(c => c != null);

        /// <summary>Le drapeau recueilli : un objet précieux du carnet (sauvegardé avec les objets).</summary>
        static void ObjetDrapeau()
        {
            const string dossier = "Assets/Sahara/Resources/Items", chemin = dossier + "/ITEM_DrapeauTunisien.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Sahara/Resources")) AssetDatabase.CreateFolder("Assets/Sahara", "Resources");
            if (!AssetDatabase.IsValidFolder(dossier)) AssetDatabase.CreateFolder("Assets/Sahara/Resources", "Items");
            var it = AssetDatabase.LoadAssetAtPath<KeyItemData>(chemin);
            if (it == null) { it = ScriptableObject.CreateInstance<KeyItemData>(); AssetDatabase.CreateAsset(it, chemin); }
            it.id = ChasseAuTresor.ObjetDrapeau;
            it.nameFr = "Le drapeau tunisien";
            it.nameAr = "العلم التونسي";
            it.category = "Objet précieux";
            it.description = "Le drapeau rouge au disque blanc, le croissant et l'étoile, plié avec soin au fond du coffre ensablé. Le dernier héritage du voyage : il attend d'être hissé au sommet du Grand Erg.";
            it.historyNote = "Le drapeau tunisien, adopté en 1831 sous Hussein Bey II, a été confirmé comme drapeau national par la Constitution de 1959. Le rouge, le disque blanc, le croissant et l'étoile à cinq branches.";
            it.obtainedMessage = "Le drapeau tunisien rejoint vos objets précieux.";
            EditorUtility.SetDirty(it);
        }

        /// <summary>
        /// Le mât au plus haut sommet accessible de l'erg (relevé sur le terrain existant, sans le modifier) :
        /// socle de pierres sèches, mât de bois, poulie et taquet de laiton, drisse, lumière, plans du lever.
        /// </summary>
        static void PoserMat(CinematiqueTresor ci, Transform groupe, Transform gc, Dictionary<string, Material> mats, DrapeauTunisien drapeau)
        {
            // le point culminant : relevé sur le terrain, à l'intérieur des limites
            Vector3 S = new(399f, 0f, 322f); float best = -1e9f;
            for (float x = S.x - 12; x <= S.x + 12; x += 1f)
                for (float z = S.z - 12; z <= S.z + 12; z += 1f) { float y = SolTerrain(new Vector3(x, 0, z)); if (y > best + 0.01f) { best = y; S = new Vector3(x, y, z); } }
            // le panorama : vers le cœur de l'erg (le drapeau se détache sur l'immensité des dunes)
            var v = Plat(new Vector3(0f, 0f, 0f) - S);
            var X = Vector3.Cross(Vector3.up, v).normalized;                // le drapeau flotte le long de X, sa face tournée vers -v
            var mat = new GameObject("Mat_GrandErg").transform; mat.SetParent(groupe, false);
            mat.position = S - Vector3.up * 0.05f;
            GameObject Prim(PrimitiveType t, string n, Vector3 lp, Vector3 ls, string m, bool col = false)
            {
                var g = GameObject.CreatePrimitive(t); g.name = n; if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(mat, false); g.transform.localPosition = lp; g.transform.localScale = ls;
                g.GetComponent<MeshRenderer>().sharedMaterial = mats[m]; return g;
            }
            // socle : trois pierres plates superposées, à demi enfouies dans le sable
            var rnd = new System.Random(31);
            for (int k = 0; k < 3; k++)
            {
                var g = Prim(PrimitiveType.Cylinder, "Socle_" + k, new Vector3(0, 0.02f + k * 0.13f, 0), new Vector3(1.05f - k * 0.28f, 0.08f, 0.95f - k * 0.26f), "M_TR_Pierre");
                g.transform.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 4f - 2f, k * 37f, (float)rnd.NextDouble() * 4f - 2f);
            }
            Prim(PrimitiveType.Cylinder, "Fut", new Vector3(0, 2.85f, 0), new Vector3(0.1f, 2.8f, 0.1f), "M_TR_Bois");
            Prim(PrimitiveType.Sphere, "Pommeau", new Vector3(0, 5.72f, 0), Vector3.one * 0.15f, "M_TR_Laiton");
            Prim(PrimitiveType.Cylinder, "Bague", new Vector3(0, 5.6f, 0), new Vector3(0.13f, 0.035f, 0.13f), "M_TR_Laiton");
            var poulie = Prim(PrimitiveType.Cylinder, "Poulie", new Vector3(0, 5.5f, 0) - v * 0.07f, new Vector3(0.09f, 0.02f, 0.09f), "M_TR_Fer").transform;
            poulie.localRotation = Quaternion.LookRotation(Vector3.up, v) * Quaternion.Euler(90, 0, 0);
            var taquet = Prim(PrimitiveType.Cube, "Taquet", new Vector3(0, 1.1f, 0) - v * 0.06f, new Vector3(0.16f, 0.035f, 0.04f), "M_TR_Laiton").transform;
            taquet.localRotation = Quaternion.LookRotation(v);
            var cc = mat.gameObject.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 1.5f, 0); cc.height = 3f; cc.radius = 0.12f;
            var sc = mat.gameObject.AddComponent<BoxCollider>(); sc.center = new Vector3(0, 0.18f, 0); sc.size = new Vector3(0.9f, 0.36f, 0.8f);

            // le chariot : le drapeau y est attaché et monte le long du mât
            var chariot = new GameObject("Chariot_Drapeau").transform; chariot.SetParent(mat, false);
            chariot.localPosition = new Vector3(0, ci.chariotBas, 0) + X * 0.06f;
            chariot.rotation = Quaternion.LookRotation(v, Vector3.up);       // +X local = X : le drapeau s'étend sous le vent
            chariot.localScale = Vector3.one * 1.35f;                         // un drapeau à la mesure du mât
            ci.chariotBas = 1.3f; ci.chariotHaut = 5.45f - drapeau.longueur / 3f * 1.35f;
            chariot.localPosition = new Vector3(0, ci.chariotBas, 0) + X * 0.06f;
            ci.hampe = mat.gameObject; ci.drapeauHampe = chariot; ci.poulie = poulie;

            var dl = new GameObject("Drisse").AddComponent<LineRenderer>(); dl.transform.SetParent(mat, false);
            dl.useWorldSpace = true; dl.widthMultiplier = 0.014f; dl.numCapVertices = 2; dl.positionCount = 0;
            dl.sharedMaterial = mats["M_TR_Bois"]; dl.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ci.drisse = dl;

            // le voyageur, au pied du mât, côté panorama
            var ph = S - v * 0.78f - X * 0.22f; ph.y = SolSurface(ph);
            ci.poseHisser = new GameObject("Pose_Hisser").transform; ci.poseHisser.SetParent(mat, false);
            ci.poseHisser.SetPositionAndRotation(ph, Quaternion.LookRotation(Plat(S - ph)));
            var hi = mat.gameObject.AddComponent<HisserDrapeau>();
            hi.cinematique = ci; hi.promptText = "Hisser le drapeau"; hi.interactionPoint = ci.poseHisser; hi.range = 2.4f; hi.maxFacingAngle = 100f;
            var pa = new GameObject("Invite").transform; pa.SetParent(mat, false); pa.localPosition = new Vector3(0, 1.7f, 0); hi.promptAnchor = pa;
            ci.interactionMat = hi;

            // lumière : un soleil bas et doré qui caresse le tissu
            var lm = new GameObject("Lumiere_Mat").AddComponent<Light>(); lm.transform.SetParent(mat, false);
            var pl = S - v * 6f + X * 2.5f + Vector3.up * 3.5f;
            lm.transform.SetPositionAndRotation(pl, Quaternion.LookRotation(S + Vector3.up * 4.6f + X * 0.9f - pl));
            lm.type = LightType.Spot; lm.spotAngle = 40f; lm.innerSpotAngle = 18f; lm.range = 16f; lm.color = new Color(1f, 0.82f, 0.6f); lm.shadows = LightShadows.Soft;
            lm.enabled = false; ci.lumiereMat = lm; ci.intensiteMat = 6f;

            // les plans : le voyageur au pied du mât ; le drapeau qui monte ; le long recul au-dessus des dunes
            Vector3 Haut(Vector3 p, float h) { float s = SolTerrain(p); if (p.y < s + h) p.y = s + h; return p; }
            CinemachineCamera Cam(string nom, Vector3 p, Vector3 vise, float fov) { p = Haut(p, 0.6f); var c = CamFixe(gc, nom, p, vise, fov, 0); var l = c.Lens; l.NearClipPlane = 0.05f; c.Lens = l; return c; }
            ci.camHisseVoyageur = Cam("CM_Mat_Voyageur", S - v * 4.2f - X * 2.6f + Vector3.up * 1.5f, S + Vector3.up * 1.5f, 42f);
            ci.camHisseDrapeau = Cam("CM_Mat_Drapeau", S - v * 2.6f - X * 1.4f + Vector3.up * 0.5f, S + Vector3.up * 3.2f + X * 0.8f, 48f);
            ci.camRecul = Cam("CM_Mat_Recul", S - v * 5.5f + X * 1.2f + Vector3.up * 3.2f, S + Vector3.up * 4.6f + X * 0.9f, 44f);
            var fr = Haut(S - v * 30f + X * 8f + Vector3.up * 7.5f, 5f);     // en recul et au-dessus : le drapeau dans le tiers haut, l'horizon des dunes derrière
            ci.finRecul = new GameObject("CM_Mat_Recul_Fin").transform; ci.finRecul.SetParent(mat, false);
            ci.finRecul.SetPositionAndRotation(fr, Quaternion.LookRotation(S + Vector3.up * 0.6f - fr));
        }

        static Vector3 Plat(Vector3 v) { v.y = 0; return v.normalized; }

        // ================================================================ les signes
        /// <summary>Sol sous un point d'un intérieur (sans passer par le toit ni le terrain au-dessus).</summary>
        static float SolInterieur(Vector3 p)
        {
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.8f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.GetComponentInParent<PlayerMotor>() == null) return h.point.y;
            return p.y;
        }

        /// <summary>Scelle un modèle dans une paroi : sa face avant (+Z importé) suit la normale du mur, l'arrière s'enfonce.</summary>
        static GameObject Encastrer(string fbx, Transform parent, string nom, Vector3 surface, Vector3 normale, float retrait, float roulis, Dictionary<string, Material> mats)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierTresor}/SM_TR_{fbx}.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = nom;
            go.transform.SetPositionAndRotation(surface - normale * retrait, Quaternion.LookRotation(normale, Vector3.up) * Quaternion.Euler(0, 0, roulis));
            Habiller(go, mats);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI); }
            return go;
        }

        static DiscoveryInteractable PoserRocheMatmata(Transform g, Transform gc, DiscoveryData d, Dictionary<string, Material> m)
        {
            // dans la pièce est de la maison creusée (ouverte, la plus profonde) : une pierre polie affleure de la paroi nord,
            // près du fond, à hauteur de genou ; on ne la voit qu'en entrant et en regardant autour de soi
            const float az = 80f;
            var dir = new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0, Mathf.Cos(az * Mathf.Deg2Rad));
            var cour = new Vector3(MatmataSA.Centre.x, 0, MatmataSA.Centre.y);
            cour.y = SolInterieur(cour + Vector3.up * 2f);
            var o = cour + Vector3.up * 0.9f;
            float fondPiece = 9.5f;
            foreach (var h in Physics.RaycastAll(o, dir, 15f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (!h.collider.name.StartsWith("Portes")) { fondPiece = h.distance; break; }
            var dedans = cour + dir * (fondPiece - 1.05f);
            float sol = SolInterieur(dedans + Vector3.up * 0.5f);
            var gauche = Vector3.Cross(dir, Vector3.up);                         // vers le nord pour une pièce orientée à l'est
            var depart = new Vector3(dedans.x, sol + 0.62f, dedans.z);
            if (!Physics.Raycast(depart, gauche, out var mur, 2f, ~0, QueryTriggerInteraction.Ignore))
                Physics.Raycast(depart, -gauche, out mur, 2f, ~0, QueryTriggerInteraction.Ignore);
            var n = mur.normal; n.y = 0; n.Normalize();
            var go = Encastrer("RocheLisse", g, "Signe_I_PierrePolie", mur.point + Vector3.up * -0.04f, n, 0.07f, -8f, m);
            var b = Bornes(go);
            var verssortie = -dir;
            var pi = b.center + n * 0.85f + verssortie * 0.25f; pi.y = sol;
            var cam = b.center + n * 0.85f + verssortie * 0.3f + Vector3.up * 0.3f;
            return Signe(g, gc, go, d, "Examiner la pierre polie", cam, b.center + n * 0.02f, 40f, n, pi, 1.7f, 70f);
        }

        static DiscoveryInteractable PoserPierreKsar(Transform g, Transform gc, DiscoveryData d, Dictionary<string, Material> m)
        {
            // dans la cour du ksar, au pied du mur des ghorfas du corps nord, près de l'angle est (loin de la porte) :
            // un moellon mieux taillé, scellé à côté d'une petite porte de grenier ; invisible depuis l'extérieur
            var rot = Quaternion.Euler(0, KsarSA.Orientation, 0);
            Vector3 K(float x, float z) => KsarSA.Centre + rot * new Vector3(x - KsarSA.L / 2, 0, z - KsarSA.W / 2);
            var versMur = rot * Vector3.forward;
            var corps = GameObject.Find("Corps_Nord");
            var tmp = new List<MeshCollider>();
            foreach (var mf in corps.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; tmp.Add(mc); }
            Physics.SyncTransforms();
            float zMur = KsarSA.W - KsarSA.D;
            float Prof(float x, float h)
            {
                var p = K(x, zMur - 3f); p.y = SolTerrain(p) + h;
                foreach (var hit in Physics.RaycastAll(p, versMur, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(q => q.distance))
                    if (tmp.Contains(hit.collider as MeshCollider)) return hit.distance;
                return 99f;
            }
            // cherche, depuis l'angle est, le bord d'une porte basse (renfoncement) et pose la pierre sur le mur juste à côté
            float base_ = Prof(41.6f, 0.45f), xPierre = 40.2f;
            for (float x = 41.6f; x > 30f; x -= 0.1f)
            {
                float pr = Prof(x, 0.9f);
                if (pr > base_ + 0.25f && pr < 90f) { xPierre = x + 0.55f; break; }
            }
            var depart = K(xPierre, zMur - 3f); depart.y = SolTerrain(depart) + 0.42f;
            RaycastHit mur = default; bool ok = false;
            foreach (var hit in Physics.RaycastAll(depart, versMur, 6f, ~0, QueryTriggerInteraction.Ignore).OrderBy(q => q.distance))
                if (tmp.Contains(hit.collider as MeshCollider)) { mur = hit; ok = true; break; }
            foreach (var mc in tmp) Object.DestroyImmediate(mc);
            Physics.SyncTransforms();
            if (!ok) { mur.point = K(xPierre, zMur); mur.point = new Vector3(mur.point.x, depart.y, mur.point.z); mur.normal = -versMur; }
            var n = mur.normal; n.y = 0; n.Normalize();
            var go = Encastrer("PierreGrenier", g, "Signe_II_PierreTaillee", mur.point, n, 0.004f, 1.5f, m);
            var b = Bornes(go);
            var lat = Vector3.Cross(Vector3.up, n);
            var pi = b.center + n * 0.9f; pi.y = SolTerrain(pi);
            var cam = b.center + n * 1.0f - lat * 0.15f + Vector3.up * 0.38f;
            return Signe(g, gc, go, d, "Examiner la pierre taillée", cam, b.center, 38f, n, pi, 1.8f, 70f);
        }

        static DiscoveryInteractable PoserCoffret(Transform g, Transform gc, DiscoveryData d, Dictionary<string, Material> m)
        {
            // à l'ouest de l'abri de la halte : loin de l'eau, des stipes et des dromadaires, tourné vers le sud-est
            var halte = GameObject.Find("Halte_Abri");
            var hb = halte != null ? Bornes(halte) : new Bounds(new Vector3(-24.8f, 8.3f, 447.9f), new Vector3(8, 3, 7.6f));
            var face = Plat(new Vector3(0.75f, 0, -0.65f));
            var voulu = new Vector3(hb.min.x - 1.6f, hb.center.y, hb.center.z - hb.extents.z * 0.6f);
            var p = PlaceLibre(voulu, new Vector3(0.5f, 0.3f, 0.4f), Quaternion.LookRotation(face));
            p.y -= 0.05f;
            var go = Poser("Coffret", g, "Signe_III_Coffret", p, face, m);
            var b = Bornes(go);
            var droite = Vector3.Cross(face, Vector3.up);
            return Signe(g, gc, go, d, "Ouvrir le coffret de bois", b.center + face * 0.95f + droite * 0.25f + Vector3.up * 0.85f, b.center + Vector3.up * 0.08f, 40f, face);
        }

        static DiscoveryInteractable PoserFragment(Transform g, Transform gc, DiscoveryData d, Dictionary<string, Material> m)
        {
            // au sommet, posé vers le trésor : en le lisant, le voyageur regarde les deux dunes qui se rejoignent
            var versTresor = Plat(SiteTresor - SommetChasse);
            var voulu = SommetChasse + versTresor * 2.2f;
            var p = PlaceLibre(voulu, new Vector3(0.4f, 0.3f, 0.35f), Quaternion.LookRotation(-versTresor));
            p.y -= 0.04f;
            var go = Poser("Fragment", g, "Signe_IV_Fragment", p, -versTresor, m);
            var b = Bornes(go);
            // gros plan : par-dessus l'éclat, vers les dunes
            var cam = b.center - versTresor * 1.25f + Vector3.up * 0.75f;
            return Signe(g, gc, go, d, "Examiner l'éclat de tablette", cam, b.center + versTresor * 0.9f + Vector3.up * 0.05f, 46f, -versTresor);
        }

        // ================================================================ le trésor
        static CinematiqueTresor PoserTresor(Transform g, Transform gc, Dictionary<string, Material> mats, out Vector3 C)
        {
            C = SiteTresor; C.y = SolTerrain(C);
            var f = Plat(SommetChasse - C);                       // l'avant du coffre : le côté d'où l'on vient
            var r = Vector3.Cross(f, Vector3.up);                 // la droite de qui fait face au coffre
            var site = new GameObject("SiteDuTresor").transform; site.SetParent(g, false); site.position = C;

            // pierres anciennes à demi ensevelies (la congère du modèle n'est pas utilisée : le sable du terrain suffit)
            var pierres = Poser("Site", site, "Site_PierresAnciennes", C + Vector3.down * 0.12f, f, mats);
            var sab = pierres.transform.Find("Site_Sable"); if (sab) Object.DestroyImmediate(sab.gameObject);

            // le coffre, un peu enfoncé, posé selon la pente
            var coffre = Poser("Coffre", site, "Coffre_DuTresor", C + Vector3.down * 0.05f, f, mats);
            {   // les sous-objets des pivots Blender arrivent avec un quart de tour en trop : on les recale sur le repère du coffre
                var ct = coffre.transform;
                Transform T(string nom) => coffre.GetComponentsInChildren<Transform>(true).First(t => t.name == nom);
                T("Couvercle").SetPositionAndRotation(ct.position, ct.rotation);
                T("Coffre_Moraillon").SetPositionAndRotation(ct.TransformPoint(new Vector3(0, 0.695f, 0.34f)), ct.rotation);
                T("Moraillon").SetPositionAndRotation(ct.position, ct.rotation);
            }
            var n = NormaleSol(C);
            coffre.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, 0.6f)) * coffre.transform.rotation;
            foreach (var t in coffre.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            var corps = coffre.transform.Find("Coffre_Corps");
            var bm = corps.GetComponent<MeshFilter>().sharedMesh.bounds;
            var col = coffre.AddComponent<BoxCollider>();
            col.center = coffre.transform.InverseTransformPoint(corps.TransformPoint(bm.center)) + Vector3.up * 0.08f;
            var sz = coffre.transform.InverseTransformVector(corps.TransformVector(bm.size));
            col.size = new Vector3(Mathf.Abs(sz.x), Mathf.Abs(sz.y) + 0.16f, Mathf.Abs(sz.z));
            var couvercle = coffre.GetComponentsInChildren<Transform>(true).First(t => t.name == "Coffre_Couvercle");
            var moraillon = coffre.GetComponentsInChildren<Transform>(true).First(t => t.name == "Coffre_Moraillon");
            var serrure = coffre.GetComponentsInChildren<Transform>(true).First(t => t.name == "Serrure");

            var ci = coffre.AddComponent<CinematiqueTresor>();
            ci.couvercle = couvercle; ci.moraillon = moraillon; ci.serrure = serrure;
            ci.axeCharniere = -r;   // r = Cross(f, up) est la gauche (repère main gauche) : le couvercle bascule vers l'arrière autour de la droite
            Transform Point(string nom, Vector3 p, Quaternion q) { var t = new GameObject(nom).transform; t.SetParent(site, false); t.SetPositionAndRotation(p, q); return t; }

            // lumières : la lueur du coffre, la lumière dorée du soir sur la scène
            var li = new GameObject("Lumiere_Coffre").AddComponent<Light>(); li.transform.SetParent(site, false);
            li.transform.position = C + Vector3.up * 0.5f; li.type = LightType.Point; li.range = 2.2f; li.color = new Color(1f, 0.74f, 0.42f); li.shadows = LightShadows.None;
            var ld = new GameObject("Lumiere_Doree").AddComponent<Light>(); ld.transform.SetParent(site, false);
            var pd = C + f * 4.2f + r * 1.6f + Vector3.up * 3.6f;
            ld.transform.SetPositionAndRotation(pd, Quaternion.LookRotation(C + Vector3.up * 1.4f - pd)); ld.type = LightType.Spot; ld.spotAngle = 55f; ld.innerSpotAngle = 25f;
            ld.range = 14f; ld.color = new Color(1f, 0.8f, 0.55f); ld.shadows = LightShadows.Soft;
            ci.lumiereInterieure = li; ci.lumiereDoree = ld;

            // le drapeau
            var dr = new GameObject("Drapeau_Tunisien", typeof(MeshFilter), typeof(MeshRenderer));
            dr.transform.SetParent(site, false);
            var mr = dr.GetComponent<MeshRenderer>(); mr.sharedMaterial = mats["M_TR_Drapeau"]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var drapeau = dr.AddComponent<DrapeauTunisien>(); drapeau.longueur = 1.5f; drapeau.deplie = 0f; drapeau.vent = 0f;
            ci.drapeau = drapeau;
            ci.drapeauRepos = Point("Drapeau_Repos", C + Vector3.up * 0.23f, Quaternion.LookRotation(Vector3.up, r));
            drapeau.Forcer();
            {   // plié au fond du coffre dès l'éditeur
                var c0 = dr.GetComponent<MeshFilter>().sharedMesh.bounds.center;
                dr.transform.SetPositionAndRotation(ci.drapeauRepos.position - ci.drapeauRepos.rotation * c0, ci.drapeauRepos.rotation);
            }
            ci.drapeauVol = Point("Drapeau_Envol", C + Vector3.up * 2.05f + f * 0.15f, Quaternion.LookRotation(-f, Vector3.up));
            // le mât du sommet du Grand Erg : le voyageur y hissera le drapeau recueilli dans le coffre
            PoserMat(ci, g, gc, mats, drapeau);

            // le voyageur
            var pj = SurSol(C + f * 1.0f);
            ci.poseJoueur = Point("Pose_Voyageur", pj, Quaternion.LookRotation(-f));
            var pf = SurSol(C + f * 1.75f + r * 0.55f);
            ci.poseFin = Point("Pose_Fin", pf, Quaternion.LookRotation(Plat(C + r * 0.2f - pf)));

            // les plans
            Vector3 Haut(Vector3 p, float h) { float s = SolTerrain(p); if (p.y < s + h) p.y = s + h; return p; }
            CinemachineCamera Cam(string nom, Vector3 p, Vector3 v, float fov, float h = 0.25f) { p = Haut(p, h); var c = CamFixe(gc, nom, p, v, fov, 0); var l = c.Lens; l.NearClipPlane = 0.05f; c.Lens = l; return c; }
            var centreVol = ci.drapeauVol.position;
            ci.camApproche = Cam("CM_Tresor_Approche", C + f * 12.5f + r * 4.5f + Vector3.up * 2.4f, C + Vector3.up * 0.7f, 40f, 1.2f);
            var fa = Haut(C + f * 6.5f + r * 2.4f + Vector3.up * 1.5f, 1.0f);
            ci.finApproche = Point("CM_Tresor_Approche_Fin", fa, Quaternion.LookRotation(C + Vector3.up * 0.6f - fa));
            ci.camVoyageur = Cam("CM_Tresor_Voyageur", C + r * 1.8f + f * 0.25f + Vector3.up * 1.0f, C + f * 1.0f + Vector3.up * 1.15f, 44f);
            ci.camSerrure = Cam("CM_Tresor_Serrure", serrure.position + f * 0.42f + r * 0.16f + Vector3.up * 0.07f, serrure.position + Vector3.up * 0.04f, 32f, 0.1f);
            ci.camCouvercle = Cam("CM_Tresor_Couvercle", C + f * 2.0f - r * 1.5f + Vector3.up * 0.55f, C + Vector3.up * 0.85f, 40f);
            ci.camInterieur = Cam("CM_Tresor_Interieur", C + f * 0.42f + r * 0.1f + Vector3.up * 1.85f, C + Vector3.up * 0.25f, 46f);
            ci.camEnvol = Cam("CM_Tresor_Envol", C + f * 2.7f + r * 0.5f + Vector3.up * 0.8f, C + Vector3.up * 0.9f, 46f);
            ci.camMajeste = Cam("CM_Tresor_Majeste", C + f * 3.0f - r * 1.8f + Vector3.up * 0.3f, centreVol, 42f, 0.2f);
            var fm = Haut(C + f * 3.2f + r * 1.6f + Vector3.up * 0.45f, 0.25f);
            ci.finMajeste = Point("CM_Tresor_Majeste_Fin", fm, Quaternion.LookRotation(centreVol + Vector3.up * 0.1f - fm));
            ci.camFinale = Cam("CM_Tresor_Finale", C + f * 7.0f + r * 3.2f + Vector3.up * 2.0f, C + Vector3.up * 1.3f - r * 0.3f, 45f, 1.2f);

            // les sons et la musique
            var sm = new GameObject("Musique_Tresor").AddComponent<AudioSource>(); sm.transform.SetParent(site, false);
            sm.playOnAwake = false; sm.loop = false; sm.spatialBlend = 0f; sm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sahara/Audio/MUS_Sahara_Tresor.wav");
            var ss = coffre.AddComponent<AudioSource>(); ss.playOnAwake = false; ss.spatialBlend = 0.4f; ss.minDistance = 3f; ss.maxDistance = 30f;
            ci.musique = sm; ci.sons = ss;
            // l'extrait « كيف نشفى من حب تونس » : le fichier SequenceAudio ajouté au projet (quelle que soit son extension)
            var sv = new GameObject("Extrait_SequenceAudio").AddComponent<AudioSource>(); sv.transform.SetParent(site, false);
            sv.playOnAwake = false; sv.loop = false; sv.spatialBlend = 0f; sv.priority = 0;
            ci.voix = sv;
            ci.extrait = TrouverClip("SequenceAudio");
            // l'hymne national « حماة الحمى » : le fichier HumatAlHima ajouté au projet
            var sh = new GameObject("Hymne_HumatAlHima").AddComponent<AudioSource>(); sh.transform.SetParent(ci.hampe.transform, false);
            sh.playOnAwake = false; sh.loop = false; sh.spatialBlend = 0f; sh.priority = 0;
            ci.voixHymne = sh; ci.hymne = TrouverClip("HumatAlHima");
            AudioPortes.Ensure();
            ci.cle = AudioPortes.Load("CLE_Serrure"); ci.loquet = AudioPortes.Load("DOOR_Loquet"); ci.grincement = AudioPortes.Load("DOOR_Grincement");
            ci.choc = AudioPortes.Load("DOOR_Choc"); ci.souffle = AudioPortes.Load("DOOR_Souffle"); ci.tintement = AudioPortes.Load("DOOR_Tintement");
            ci.texte = TexteFinal; ci.titre = TitreFinal; ci.titreAr = TitreFinalAr;
            EditorUtility.SetDirty(ci);
            return ci;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Gameplay de Bab el Bhar (installé avec le reste du gameplay de la médina) : la porte de voyage, ses médaillons reliés aux
    /// fragments des défis, ses deux plans de cinématique, ses sons, et l'entrée du carnet écrite au franchissement.
    /// La géométrie est construite par MessengerAlleyBuilder (MedinaDoors.BuildBabElBhar) ; ici on ne fait que la relier.
    /// </summary>
    public static class BabElBharInstaller
    {
        const string DataFolder = "Assets/_Project/ScriptableObjects/Discoveries";
        public const string DestinationScene = "SidiBou_RueDesArtisans";

        public static void Install(Transform root, Transform runtime, Transform gcams, GameObject systems)
        {
            var bab = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "BabElBhar");
            if (bab == null) { Debug.LogError("[BabElBhar] Porte introuvable : reconstruire la médina (MessengerAlleyBuilder)."); return; }
            AudioPortes.Ensure();

            Vector3 W(float x, float y, float z) => bab.TransformPoint(new Vector3(x, y, z)); // repère de la porte
            var face = Quaternion.LookRotation(-bab.forward); // vers la placette

            var go = new GameObject("Porte_BabElBhar");
            go.transform.SetParent(runtime, false);
            go.transform.position = W(0f, 0f, -1.0f);
            var door = go.AddComponent<TravelDoor>();
            door.range = 2.3f; door.maxFacingAngle = 75f;
            var anchor = new GameObject("PromptAnchor").transform; anchor.SetParent(go.transform, false); anchor.position = W(0f, 2.15f, -0.35f);
            door.promptAnchor = anchor;
            door.destinationScene = DestinationScene;
            door.arrivalId = "sidibou.arrivee";
            door.discovery = Discovery(systems);

            door.leafLeft = bab.Find("Gond_Gauche"); door.leafRight = bab.Find("Gond_Droit");
            door.openAngle = 96f;
            door.medallions = new List<TravelDoor.Medallion>();
            var rends = new List<Renderer>();
            foreach (var m in bab.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Medaillon_")))
            {
                var studs = m.Find("Clous"); var empty = m.Find("Empreintes");
                door.medallions.Add(new TravelDoor.Medallion { fragmentId = m.name.Substring("Medaillon_".Length), studs = studs ? studs.gameObject : null, empty = empty ? empty.gameObject : null });
                if (studs && studs.TryGetComponent(out MeshRenderer r)) rends.Add(r);
            }
            door.medallionRenderers = rends.ToArray();
            // les médaillons doivent correspondre aux fragments des défis de la médina
            var cm = systems.GetComponent<ChallengeManager>();
            if (cm != null)
                foreach (var c in cm.challenges.Where(c => c != null && c.fragment != null))
                    if (door.medallions.All(m => m.fragmentId != c.fragment.id)) Debug.LogWarning($"[BabElBhar] Aucun médaillon pour le fragment {c.fragment.id} ({c.titleFr}).");

            var stand = new GameObject("PointDePoussee").transform; stand.SetParent(go.transform, false);
            // un peu à gauche du milieu : la main droite du voyageur arrive à la serrure du vantail gauche
            stand.SetPositionAndRotation(W(-0.3f, 0f, -0.1f), Quaternion.LookRotation(bab.forward));
            var cross = new GameObject("AuDelaDuSeuil").transform; cross.SetParent(go.transform, false);
            cross.SetPositionAndRotation(W(0f, 0f, MedinaDoors.BabWallDepth + 1.9f), Quaternion.LookRotation(bab.forward));
            door.standPoint = stand; door.crossPoint = cross;

            door.camWide = MedinaGameplayInstaller.CloseUp(gcams, "BabElBhar_TroisQuarts", W(-1.85f, 1.5f, -3.2f), W(0.25f, 1.95f, 0.4f), 50f);
            door.camThreshold = MedinaGameplayInstaller.CloseUp(gcams, "BabElBhar_Seuil", W(0.45f, 1.8f, -2.6f), W(-0.1f, 1.35f, 3.2f), 46f);

            var sea = bab.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == "Lumiere_Mer");
            door.seaLight = sea; door.seaLightIntensity = 7f;
            door.seaGlow = bab.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "LumiereDeLaMer").Cast<Renderer>().ToArray();
            door.underDoorGlow = bab.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "FiletDeLumiere");

            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.8f; src.minDistance = 2.5f; src.maxDistance = 25f; src.rolloffMode = AudioRolloffMode.Linear;
            var srcGo = src.gameObject; srcGo.transform.position = go.transform.position;
            door.source = src;
            door.latch = AudioPortes.Load("DOOR_Loquet"); door.creak = AudioPortes.Load("DOOR_Grincement"); door.thud = AudioPortes.Load("DOOR_Choc");
            door.rattle = AudioPortes.Load("DOOR_Cliquetis"); door.swell = AudioPortes.Load("DOOR_Souffle"); door.chime = AudioPortes.Load("DOOR_Tintement");
            door.keyTurn = AudioPortes.Load("CLE_Serrure");

            // ---- la clé de Sidi Bou Saïd : récompense de fin de chapitre, et seule clé de Bab el Bhar
            var key = AssetDatabase.LoadAssetAtPath<KeyItemData>(CleSidiBouBuilder.ItemPath);
            if (key == null || key.prefab == null) key = CleSidiBouBuilder.Build();
            door.requiredKey = key;
            door.keyhole = bab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TrouDeSerrure");
            if (door.keyhole == null) Debug.LogError("[BabElBhar] Entrée de serrure introuvable : reconstruire la médina.");
            else
            {
                // gros plan sur la serrure, depuis la droite du voyageur (sa main droite tient la clé)
                Vector3 kh = door.keyhole.position, right = Vector3.Cross(Vector3.up, bab.forward).normalized;
                door.camKey = MedinaGameplayInstaller.CloseUp(gcams, "BabElBhar_Serrure", kh + right * 0.45f - bab.forward * 0.14f + Vector3.up * 0.26f, kh - bab.forward * 0.04f, 40f); // rasant le long du vantail : la clé dépasse, la main reste derrière
            }
            var reward = new GameObject("Recompense_CleDeSidiBou").AddComponent<KeyRewardSequence>();
            reward.transform.SetParent(runtime, false);
            reward.key = key;
            reward.appearClip = AudioPortes.Load("CLE_Apparition"); reward.chimeClip = AudioPortes.Load("DOOR_Tintement");
            InstallReturnArrival(bab, runtime, gcams, door);
            Debug.Log($"[BabElBhar] Porte installée : {door.medallions.Count} médaillons, vers {DestinationScene}.");
        }

        // ---------------------------------------------------------------- captures de contrôle (vue Scène, sans mode Play)
        /// <summary>Identifiant du point d'arrivée de la médina pour le voyageur qui revient de Sidi Bou Saïd.</summary>
        public const string ReturnArrivalId = "medina.retour";

        /// <summary>
        /// Le retour de Sidi Bou Saïd : le voyageur ressort de Bab el Bhar, côté placette, tourné vers la médina ; les vantaux
        /// se referment derrière lui. Pas de titre de chapitre (lieu déjà connu) : il garde la main aussitôt.
        /// </summary>
        static void InstallReturnArrival(Transform bab, Transform runtime, Transform gcams, TravelDoor door)
        {
            Vector3 W(float x, float y, float z) => bab.TransformPoint(new Vector3(x, y, z));
            var face = Quaternion.LookRotation(-bab.forward); // vers la placette
            var go = new GameObject("PointDArrivee_RetourDeSidiBou");
            go.transform.SetParent(runtime, false);
            go.transform.SetPositionAndRotation(W(0f, 0f, -0.5f), face);
            var ap = go.AddComponent<ArrivalPoint>();
            ap.arrivalId = ReturnArrivalId;
            ap.chapterFlag = ""; ap.chapterEntry = null; ap.objectiveText = ""; ap.titleFr = "";
            ap.leafLeft = door.leafLeft; ap.leafRight = door.leafRight; ap.openAngle = door.openAngle;
            ap.threshold = new GameObject("SurLeSeuil").transform; ap.threshold.SetParent(go.transform, false);
            ap.threshold.SetPositionAndRotation(W(0f, 0f, MedinaDoors.BabWallDepth + 0.6f), face);
            ap.firstSteps = new GameObject("PremiersPas").transform; ap.firstSteps.SetParent(go.transform, false);
            ap.firstSteps.SetPositionAndRotation(W(0.15f, 0f, -2.0f), face);
            ap.doorLight = door.seaLight; ap.doorLightIntensity = door.seaLightIntensity;
            ap.doorGlow = door.seaGlow; ap.doorGlowColor = door.seaGlowColor;
            // un seul plan : depuis la placette (étroite : seul point dégagé, vérifié par OverlapSphere), la porte ouverte sur la
            // lumière, le voyageur en sort et s'avance vers nous
            ap.camDoor = MedinaGameplayInstaller.CloseUp(gcams, "BabElBhar_Retour", W(0.6f, 1.75f, -3.8f), W(-0.1f, 1.4f, 0.6f), 56f);
            ap.camVillage = null;
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.8f; src.minDistance = 2.5f; src.maxDistance = 25f; src.rolloffMode = AudioRolloffMode.Linear;
            ap.source = src;
            ap.creak = AudioPortes.Load("DOOR_Grincement_Court"); ap.thud = AudioPortes.Load("DOOR_Choc");
        }

        /// <summary>Rend la porte sous plusieurs angles, close puis ouverte (vantaux tournés provisoirement), dans Temp/BabElBharQC.</summary>
        public static string CaptureQC()
        {
            var bab = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "BabElBhar");
            if (bab == null) return "Porte introuvable dans la scène ouverte.";
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Screenshots", "BabElBhar"));
            System.IO.Directory.CreateDirectory(dir);
            Vector3 W(float x, float y, float z) => bab.TransformPoint(new Vector3(x, y, z));
            var shots = new (string, Vector3, Vector3, float)[]
            {
                ("01_DepuisLaRuelle", new Vector3(-10.5f, 1.7f, 34.0f), W(0, 2.6f, 0), 50f),
                ("02_Face", W(0, 1.7f, -3.6f), W(0, 2.6f, 0), 58f),
                ("03_TroisQuarts", W(-1.85f, 1.5f, -3.2f), W(0.25f, 1.95f, 0.4f), 50f),
                ("04_Medaillons", W(0.2f, 1.9f, -1.6f), W(0, 1.8f, 0.5f), 48f),
                ("05_DetailKhoukha", W(-0.9f, 1.3f, -1.1f), W(-0.6f, 1.1f, 0.5f), 40f),
                ("06_Tympan_Arc", W(0.4f, 1.7f, -2.6f), W(0, 4.0f, 0.3f), 52f),
            };
            var gl = bab.Find("Gond_Gauche"); var gr = bab.Find("Gond_Droit");
            var meds = bab.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Medaillon_")).ToList();
            var sb = new System.Text.StringBuilder().AppendLine($"Captures dans {dir}");
            void Set(bool studs) { foreach (var m in meds) { m.Find("Clous").gameObject.SetActive(studs); m.Find("Empreintes").gameObject.SetActive(!studs); } }
            Set(false);
            foreach (var (n, p, l, f) in shots) { Render(dir, n + "_Close", p, l, f); sb.AppendLine("   " + n + "_Close"); }
            Set(true);
            foreach (var (n, p, l, f) in shots.Take(4)) { Render(dir, n + "_Medaillons", p, l, f); sb.AppendLine("   " + n + "_Medaillons"); }
            var rl = gl.localRotation; var rr = gr.localRotation;
            var lm = bab.GetComponentsInChildren<Light>(true).FirstOrDefault(x => x.name == "Lumiere_Mer");
            bool le = lm != null && lm.enabled; float li = lm != null ? lm.intensity : 0;
            if (lm) { lm.enabled = true; lm.intensity = 7f; }
            var glow = bab.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "LumiereDeLaMer");
            var glowMat = glow ? glow.sharedMaterial : null;
            if (glow) { var tmp = new Material(glowMat); tmp.EnableKeyword("_EMISSION"); tmp.SetColor("_EmissionColor", new Color(2.4f, 2.3f, 2.1f)); glow.sharedMaterial = tmp; }
            gl.localRotation = rl * Quaternion.Euler(0, -96, 0); gr.localRotation = rr * Quaternion.Euler(0, 96, 0);
            foreach (var (n, p, l, f) in shots.Take(3)) { Render(dir, n + "_Ouverte", p, l, f); sb.AppendLine("   " + n + "_Ouverte"); }
            sb.AppendLine("   07_Seuil_Ouverte");
            Render(dir, "07_Seuil_Ouverte", W(0.45f, 1.8f, -2.6f), W(-0.1f, 1.35f, 3.2f), 46f);
            gl.localRotation = rl; gr.localRotation = rr;
            if (lm) { lm.enabled = le; lm.intensity = li; }
            if (glow) { Object.DestroyImmediate(glow.sharedMaterial); glow.sharedMaterial = glowMat; }
            Set(false);
            return sb.ToString();
        }

        [MenuItem("Tools/Portes de Tunisie/Construire la clé de Sidi Bou Saïd", priority = 28)]
        public static void BuildKeyMenu() => CleSidiBouBuilder.Build();

        /// <summary>Captures de la clé (vues de près sous trois angles) dans Screenshots/Cle.</summary>
        public static string CaptureKey()
        {
            var item = CleSidiBouBuilder.Build();
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Screenshots", "Cle"));
            System.IO.Directory.CreateDirectory(dir);
            var stage = new GameObject("_CleQC") { hideFlags = HideFlags.HideAndDontSave };
            stage.transform.position = new Vector3(0, -300f, 0);
            try
            {
                var k = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab); k.hideFlags = HideFlags.HideAndDontSave;
                k.transform.SetParent(stage.transform, false);
                k.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                var l = new GameObject("L").AddComponent<Light>(); l.transform.SetParent(stage.transform, false); l.type = LightType.Point;
                l.transform.localPosition = new Vector3(0.15f, 0.2f, -0.3f); l.range = 2f; l.intensity = 3f; l.color = new Color(1f, 0.85f, 0.6f);
                var l2 = new GameObject("L2").AddComponent<Light>(); l2.transform.SetParent(stage.transform, false); l2.type = LightType.Point;
                l2.transform.localPosition = new Vector3(-0.25f, -0.05f, -0.15f); l2.range = 2f; l2.intensity = 1.2f; l2.color = new Color(0.7f, 0.8f, 1f);
                Vector3 c = stage.transform.position + new Vector3(0, 0.02f, 0);
                Render(dir, "01_Cle_Face", c + new Vector3(0, 0, -0.42f), c, 34f);
                Render(dir, "02_Cle_TroisQuarts", c + new Vector3(0.25f, 0.06f, -0.32f), c, 34f);
                Render(dir, "03_Cle_Anneau", stage.transform.position + new Vector3(0.03f, 0.1f, -0.16f), stage.transform.position + new Vector3(0, 0.05f, 0), 32f);
                Render(dir, "04_Cle_Panneton", stage.transform.position + new Vector3(0.1f, -0.1f, -0.12f), stage.transform.position + new Vector3(0, -0.11f, 0), 32f);
            }
            finally { Object.DestroyImmediate(stage); }
            return "Clé capturée dans " + dir;
        }

        static void Render(string dir, string name, Vector3 pos, Vector3 look, float fov, int w = 1600, int h = 900)
        {
            var go = new GameObject("_QCCam") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = go.AddComponent<Camera>();
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 2000f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            }
            finally { Object.DestroyImmediate(go); }
        }

        static DiscoveryData Discovery(GameObject systems)
        {
            MedinaAssetUtil.EnsureFolder(DataFolder);
            string path = $"{DataFolder}/DISC_Medina_BabElBhar.asset";
            var d = AssetDatabase.LoadAssetAtPath<DiscoveryData>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<DiscoveryData>(); AssetDatabase.CreateAsset(d, path); }
            d.id = "medina.babelbhar"; d.category = "Architecture"; d.region = "Médina de Tunis";
            d.title = "Bab el Bhar, la Porte de la Mer";
            d.inscription = "« Ce que la médina a gardé, la mer le portera plus loin. »";
            d.inscriptionIsFictional = true;
            d.narrative = "Les quatre médaillons s'allument l'un après l'autre : le croissant du chaouachi, le cyprès du parfumeur, l'étoile du céramiste, le poisson du messager. Les lourds vantaux cèdent, et l'air salé entre dans la ruelle.";
            d.historicalNote = "Bab el Bhar (« la porte de la mer ») est la porte orientale de la médina de Tunis : elle ouvrait vers le lac de Tunis et, au-delà, vers La Goulette et la mer. L'arc que l'on voit aujourd'hui, isolé depuis la démolition des remparts, date du XIXe siècle ; sous le protectorat français, on l'appelait la Porte de France.\n\nReconstitution : la porte du jeu, ses vantaux cloutés et ses médaillons sont imaginés. Le passage direct vers Sidi Bou Saïd est une liberté du récit : au XVIIIe siècle, on rejoignait le village, à une vingtaine de kilomètres, par la route qui longe le lac.";
            EditorUtility.SetDirty(d);
            var journal = systems.GetComponent<DiscoveryJournal>();
            if (journal != null && !journal.catalogue.Contains(d)) { journal.catalogue.Add(d); EditorUtility.SetDirty(journal); }
            return d;
        }
    }
}

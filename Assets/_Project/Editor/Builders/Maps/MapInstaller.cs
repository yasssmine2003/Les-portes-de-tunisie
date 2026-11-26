using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Phase 2 : installe la carte des Portes et le plan de la médina (appelé par MedinaGameplayInstaller) :
    /// lieux réels (assets éditables, conservés), configuration et images des cartes, matériaux (encre, empreintes),
    /// MinimapSystem et GoldenPath sur les systèmes, repères (MinimapIcon) posés sur la vraie géométrie de la scène.
    /// </summary>
    public static class MapInstaller
    {
        public const string LocationFolder = "Assets/_Project/ScriptableObjects/Locations";
        const string ConfigPath = "Assets/_Project/ScriptableObjects/Locations/MapConfig.asset";
        const string MatFolder = "Assets/_Project/Art/Materials/Maps";

        public static void Install(Transform root, Transform runtime, GameObject systems)
        {
            var config = Config();
            var ui = systems.GetComponent<GameUI>();
            if (ui != null) ui.maps = config;

            // ---- plan du lieu : emprise carrée calculée sur la géométrie de la scène
            var mini = systems.AddComponent<MinimapSystem>();
            mini.sceneKey = MedinaStreetBuilder.ScenePath.Split('/').Last().Replace(".unity", "");
            var env = root.Find("Environment");
            var b = new Bounds(); bool any = false;
            foreach (var r in (env != null ? env : root).GetComponentsInChildren<MeshRenderer>())
            {
                if (r.bounds.size.x > 80 || r.bounds.size.z > 80) continue; // ciel, sols géants
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            float side = Mathf.Max(b.size.x, b.size.z) + 6f;
            mini.worldSize = Mathf.Ceil(side);
            mini.worldMin = new Vector2(b.center.x - mini.worldSize / 2f, b.center.z - mini.worldSize / 2f);
            mini.inkMaterial = InkMaterial();

            var path = systems.AddComponent<GoldenPath>();
            path.footprintMaterial = FootprintMaterial();

            PlaceIcons(root, runtime);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Maps] Installed: {config.locations.Count} locations, plan {mini.worldSize} m from {mini.worldMin}.");
        }

        // =================================================================== données
        static MapConfig Config()
        {
            MedinaAssetUtil.EnsureFolder(LocationFolder);
            var c = AssetDatabase.LoadAssetAtPath<MapConfig>(ConfigPath);
            if (c == null) { c = ScriptableObject.CreateInstance<MapConfig>(); AssetDatabase.CreateAsset(c, ConfigPath); }
            c.countryBounds = ProceduralTextures.CountryBounds;
            c.gulfBounds = ProceduralTextures.GulfBounds;
            // les grandes cartes ne sont dessinées qu'une fois (quelques secondes) ; supprimer le PNG pour les régénérer
            c.countryMap = Load("MAP_Tunisie") ?? ProceduralTextures.MapTunisia();
            c.gulfMap = Load("MAP_GolfeDeTunis") ?? ProceduralTextures.MapGulf();
            c.seal = ProceduralTextures.WaxSeal();
            c.arch = ProceduralTextures.GlyphArch();
            c.minaret = ProceduralTextures.GlyphMinaret();
            c.fez = ProceduralTextures.GlyphFez();
            c.pin = ProceduralTextures.GlyphPin();
            c.arrow = ProceduralTextures.GlyphArrow();
            c.dot = AssetDatabase.LoadAssetAtPath<Sprite>($"{ProceduralTextures.UIFolder}/UI_Dot.png");

            var medina = Loc("LOC_01_Medina", l =>
            {
                l.id = "location.medina"; l.nameFr = "Médina de Tunis"; l.nameAr = "مدينة تونس";
                l.tagline = "Le cœur ancien de la capitale : ses souks, ses ruelles et la Grande Mosquée Zitouna.";
                l.latitude = 36.798f; l.longitude = 10.171f; l.inGulfInset = true;
                l.sceneName = "Medina_01_MainStreet"; l.startUnlocked = true;
                l.challengeIds = new List<string> { "medina.chechia", "medina.perfume", "medina.tile", "medina.messenger" };
                l.illustration = ProceduralTextures.LocationMedina();
            });
            var sidi = Loc("LOC_02_SidiBouSaid", l =>
            {
                l.id = "location.sidibousaid"; l.nameFr = "Sidi Bou Saïd"; l.nameAr = "سيدي بو سعيد";
                l.tagline = "Le village blanc et bleu, perché sur son cap au-dessus du golfe de Tunis.";
                l.latitude = 36.871f; l.longitude = 10.345f; l.inGulfInset = true;
                l.sceneName = "SidiBouSaid"; l.unlockFlag = c.revealFlag;
                l.illustration = ProceduralTextures.LocationSidiBou();
            });
            // la scène jouable de Sidi Bou Saïd est la rue des artisans (le blockout « SidiBouSaid » a été abandonné)
            sidi.sceneName = "SidiBou_RueDesArtisans"; EditorUtility.SetDirty(sidi);
            var future = new[]
            {
                ("LOC_03_Carthage", "location.carthage", "Carthage", "قرطاج", "Une cité fondée par les Phéniciens, face à la mer.", 36.853f, 10.323f, true),
                ("LOC_04_Kairouan", "location.kairouan", "Kairouan", "القيروان", "La ville de la Grande Mosquée de Kairouan.", 35.678f, 10.096f, false),
                ("LOC_05_ElJem", "location.eljem", "El Jem", "الجم", "Un immense amphithéâtre romain au cœur du Sahel.", 35.296f, 10.707f, false),
                ("LOC_06_Dougga", "location.dougga", "Dougga", "دقة", "Une cité antique perchée sur sa colline.", 36.423f, 9.220f, false),
                ("LOC_07_Djerba", "location.djerba", "Djerba", "جربة", "L'île du Sud, entre la mer et les palmiers.", 33.80f, 10.88f, false),
                ("LOC_08_Tozeur", "location.tozeur", "Tozeur", "توزر", "L'oasis aux portes du désert.", 33.919f, 8.134f, false),
            };
            c.locations = new List<LocationData> { medina, sidi };
            foreach (var (file, id, fr, ar, tag, lat, lon, inset) in future)
                c.locations.Add(Loc(file, l => { l.id = id; l.nameFr = fr; l.nameAr = ar; l.tagline = tag; l.latitude = lat; l.longitude = lon; l.inGulfInset = inset; l.comingLater = true; }));
            c.fromLocation = medina; c.revealedLocation = sidi;
            return c;
        }

        static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ProceduralTextures.MapFolder}/{name}.png");

        static LocationData Loc(string file, System.Action<LocationData> fill)
        {
            string p = $"{LocationFolder}/{file}.asset";
            var l = AssetDatabase.LoadAssetAtPath<LocationData>(p);
            if (l == null) { l = ScriptableObject.CreateInstance<LocationData>(); fill(l); AssetDatabase.CreateAsset(l, p); }
            return l;
        }

        static Material InkMaterial()
        {
            MedinaAssetUtil.EnsureFolder(MatFolder);
            string p = $"{MatFolder}/M_MinimapInk.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            var shader = Shader.Find("Hidden/PortesDeTunisie/MinimapInk");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            else m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material FootprintMaterial()
        {
            var tex = MedinaAssetUtil.Load(ProceduralTextures.MapFolder, "T_Footprint") ?? ProceduralTextures.FootprintTexture();
            string p = $"{MatFolder}/M_GoldenFootprint.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            m.shader = shader;
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); // mélange alpha : un doré lisible même sur des pavés au soleil
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.SetFloat("_Cull", 0);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", new Color(1f, 0.78f, 0.38f, 0.8f));
            EditorUtility.SetDirty(m);
            return m;
        }

        // =================================================================== repères sur le plan
        static void PlaceIcons(Transform root, Transform runtime)
        {
            var g = new GameObject("MapIcons").transform; g.SetParent(runtime, false);
            MinimapIcon Icon(string name, MapIconKind kind, string label, Vector3 pos, Vector3? travel = null, float travelYaw = 0f)
            {
                var go = new GameObject("Icon_" + name); go.transform.SetParent(g, false); go.transform.position = pos;
                var icon = go.AddComponent<MinimapIcon>(); icon.kind = kind; icon.label = label;
                if (travel.HasValue)
                {
                    var t = new GameObject("TravelPoint").transform; t.SetParent(go.transform, false);
                    t.SetPositionAndRotation(travel.Value, Quaternion.Euler(0, travelYaw, 0));
                    icon.travelPoint = t;
                }
                return icon;
            }
            Vector3 Z(float x, float y, float z) => ZitounaLayout.W(x, y, z);
            float zitYaw = ZitounaLayout.Rotation.eulerAngles.y; // marcher vers la mosquée

            // le Bey et l'entrée de la médina (voyage rapide « retour à l'entrée »)
            var bey = runtime.GetComponentsInChildren<QuestGiver>(true).FirstOrDefault();
            if (bey != null) Icon("Bey", MapIconKind.QuestGiver, "Le Bey, à l'entrée de la médina", bey.transform.position, new Vector3(0f, 0f, -4.6f), 0f);
            Icon("Souk", MapIconKind.Souk, "Le souk couvert", new Vector3(0.8f, 0, 18f), new Vector3(0.6f, 0, 7.5f), 0f);
            Icon("Fountain", MapIconKind.Landmark, "La place de la fontaine", new Vector3(-0.5f, 0, 38.5f), new Vector3(0f, 0, 35.5f), 0f);
            Icon("FirstDoor", MapIconKind.Door, "La Première Porte", new Vector3(0f, 0, 46.3f), new Vector3(0f, 0, 43.5f), 0f);
            Icon("ZitounaSouk", MapIconKind.Souk, "Le souk de la Zitouna", Z(0f, 0, 12f), Z(0f, 0, 4.5f), zitYaw);
            Icon("Zitouna", MapIconKind.Mosque, "La Grande Mosquée Zitouna", Z(0f, 0, 53f), Z(0f, 0, 27.5f), zitYaw); // on arrive sur le parvis, jamais dans la mosquée
            Icon("EastAlley", MapIconKind.Landmark, "La ruelle de l'est", new Vector3(-9.5f, 0, MessengerAlleyBuilder.AlleyZ), new Vector3(-6.2f, 0, MessengerAlleyBuilder.AlleyZ), -90f);
            var sea = Icon("SeaPlaza", MapIconKind.Door, "La placette de la mer", new Vector3(-16.6f, 0, MessengerAlleyBuilder.AlleyZ), new Vector3(-14.8f, 0, MessengerAlleyBuilder.AlleyZ), -90f);
            sea.finalObjective = true;

            // les défis (couleur selon l'état ; voyage rapide jusqu'à l'artisan)
            foreach (var st in runtime.GetComponentsInChildren<ChallengeStation>(true))
            {
                if (st.runner is MessengerChallenge mc)
                {
                    var m = Icon("Messenger_Run", MapIconKind.Messenger, "Slah, le messager", mc.messenger.position);
                    m.transform.SetParent(mc.messenger, true); // suit le messager
                    m.messengerRun = mc;
                }
                var ic = Icon("Challenge_" + st.name, MapIconKind.Challenge, st.Data != null ? st.Data.titleFr : st.name, st.InteractionPosition,
                              st.InteractionPosition, Quaternion.LookRotation(Flat((st.host != null ? st.host.position : st.PromptPosition) - st.InteractionPosition)).eulerAngles.y);
                ic.station = st;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-4f ? Vector3.forward : v; }
    }
}

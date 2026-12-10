using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Construit la scène d'ouverture (Assets/_Project/Scenes/Ouverture.unity) : le bureau du manuscrit à la bougie et le cadre
    /// du portrait, la porte finale dans son mur de chaux, la caméra, le volume, et le composant <see cref="OuvertureCinematique"/>
    /// relié aux plans filmés, aux sons et aux réglages. Place la scène en tête des Build Settings. Reconstructible sans doublon.
    /// </summary>
    public static class OuvertureBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Ouverture.unity";
        public const string Dossier = "Assets/_Project/Ouverture";
        const string DTex = Dossier + "/Textures", DMat = Dossier + "/Materiaux";

        [MenuItem("Tools/Portes de Tunisie/Construire l'ouverture")]
        public static void Menu() => Debug.Log(Construire());

        public static string Construire()
        {
            foreach (var d in new[] { "Materiaux", "Plans", "Portrait", "Audio", "Audio/Narration", "Audio/Musique", "Audio/Bruitages", "Textures" })
                MedinaAssetUtil.EnsureFolder(Dossier + "/" + d);
            AssetDatabase.Refresh();
            ImporterTexture(DTex + "/T_OUV_Parchemin.png", TextureWrapMode.Clamp);
            ImporterTexture(DTex + "/T_OUV_Bois.png", TextureWrapMode.Repeat);
            ImporterTexture(DTex + "/T_OUV_Enduit.png", TextureWrapMode.Repeat);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rapport = new System.Text.StringBuilder();

            // ---- lumière d'ensemble : la nuit, presque rien ; ce sont la bougie et la porte qui éclairent
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.045f, 0.04f, 0.045f);
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            var racine = new GameObject("OUVERTURE").transform;
            var mats = Materiaux();

            // ================================================================ le bureau du manuscrit
            var bureau = new GameObject("Manuscrit").transform; bureau.SetParent(racine, false);
            Cube("Bureau", bureau, new Vector3(0, 0.75f, 0.05f), new Vector3(1.7f, 0.06f, 0.95f), mats["Bois"]);
            Cube("Mur_Fond", bureau, new Vector3(0, 1.4f, 0.9f), new Vector3(3.2f, 2.8f, 0.1f), mats["EnduitSombre"]);
            float y0 = 0.781f;
            var feuille2 = Quad("Feuille_Dessous", bureau, new Vector3(-0.04f, y0 - 0.0006f, 0.03f), Quaternion.Euler(90, 9f, 0), new Vector3(0.42f, 0.297f, 1), mats["Parchemin"]);
            var feuille = Quad("Feuille_Manuscrit", bureau, new Vector3(0, y0, 0), Quaternion.Euler(90, -5f, 0), new Vector3(0.42f, 0.297f, 1), mats["Parchemin"]);
            Calligraphie(feuille.transform);
            // l'écritoire : encrier et calame
            var encrier = Cylindre("Encrier", bureau, new Vector3(0.27f, y0 + 0.025f, -0.12f), new Vector3(0.055f, 0.025f, 0.055f), mats["Verre"]);
            var calame = Cylindre("Calame", bureau, new Vector3(0.24f, y0 + 0.09f, -0.1f), new Vector3(0.006f, 0.11f, 0.006f), mats["Roseau"]);
            calame.transform.localRotation = Quaternion.Euler(0, 0, 28f);
            // la bougie
            var bougie = Cylindre("Bougie", bureau, new Vector3(-0.3f, y0 + 0.08f, -0.06f), new Vector3(0.05f, 0.08f, 0.05f), mats["Cire"]);
            Cylindre("Bougeoir", bureau, new Vector3(-0.3f, y0 + 0.006f, -0.06f), new Vector3(0.11f, 0.006f, 0.11f), mats["Laiton"]);
            var flamme = Sphere("Flamme", bureau, new Vector3(-0.3f, y0 + 0.19f, -0.06f), new Vector3(0.014f, 0.03f, 0.014f), mats["Flamme"]);
            flamme.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lb = new GameObject("Lumiere_Bougie").AddComponent<Light>(); lb.transform.SetParent(bureau, false);
            lb.transform.localPosition = new Vector3(-0.3f, y0 + 0.24f, -0.06f);
            lb.type = LightType.Point; lb.range = 2.4f; lb.intensity = 1.2f; lb.color = new Color(1f, 0.7f, 0.42f); lb.shadows = LightShadows.Soft; lb.shadowNearPlane = 0.02f;
            var fill = new GameObject("Lumiere_Lune").AddComponent<Light>(); fill.transform.SetParent(bureau, false);
            fill.transform.SetLocalPositionAndRotation(new Vector3(0.9f, 2.2f, -1.2f), Quaternion.LookRotation(new Vector3(-0.9f, -1.4f, 1.2f)));
            fill.type = LightType.Spot; fill.spotAngle = 50; fill.range = 5f; fill.intensity = 0.35f; fill.color = new Color(0.55f, 0.62f, 0.85f); fill.shadows = LightShadows.None;

            // le portrait d'Abou el Kacem Chebbi, dans un cadre de bois posé contre le mur
            var cadre = new GameObject("Cadre_Portrait").transform; cadre.SetParent(bureau, false);
            cadre.localPosition = new Vector3(0.36f, y0 + 0.17f, 0.3f); cadre.localRotation = Quaternion.Euler(-12f, -14f, 0);
            Cube("Cadre", cadre, Vector3.zero, new Vector3(0.27f, 0.35f, 0.018f), mats["BoisCadre"]);
            Quad("PasseP", cadre, new Vector3(0, 0, -0.0095f), Quaternion.identity, new Vector3(0.235f, 0.315f, 1), mats["Papier"]);
            var portraitQ = Quad("Portrait", cadre, new Vector3(0, 0.005f, -0.0105f), Quaternion.identity, new Vector3(0.19f, 0.26f, 1), mats["Portrait"]);
            Cube("Chevalet", cadre, new Vector3(0, -0.04f, 0.07f), new Vector3(0.02f, 0.3f, 0.012f), mats["BoisCadre"]).transform.localRotation = Quaternion.Euler(28f, 0, 0);
            var portrait = TrouverPortrait();
            if (portrait != null) mats["Portrait"].SetTexture("_BaseMap", portrait);

            // ================================================================ la porte finale
            var porte = new GameObject("PorteFinale").transform; porte.SetParent(racine, false);
            porte.position = new Vector3(0, 0, 40f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Doors/P_Door_01_Monumental.prefab");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, porte);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);   // décor seulement : pas d'interaction
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var leaf = inst.transform.Find("Leaf");
            var bEnt = Bornes(inst);
            var bLeaf = leaf != null ? Bornes(leaf.gameObject) : bEnt;
            rapport.AppendLine($"porte : ensemble {bEnt.size.ToString("F2")}, vantail {bLeaf.size.ToString("F2")} centré {bLeaf.center.ToString("F2")}");
            // le gond du vantail, sur son bord gauche (vu de face, côté -Z)
            var gond = new GameObject("Gond_Vantail").transform; gond.SetParent(inst.transform, false);
            gond.position = new Vector3(bLeaf.min.x, bLeaf.min.y, bLeaf.center.z);
            if (leaf != null) leaf.SetParent(gond, true);
            // le mur de chaux autour de l'encadrement
            float largeur = bEnt.size.x, haut = bEnt.max.y, zMur = bEnt.center.z, ep = Mathf.Max(0.3f, bEnt.size.z);
            float cx = bEnt.center.x;
            Cube("Mur_Gauche", porte, new Vector3(cx - largeur / 2 - 2.5f, 2.5f, zMur - 40f), new Vector3(5f, 5f, ep), mats["Chaux"]);
            Cube("Mur_Droite", porte, new Vector3(cx + largeur / 2 + 2.5f, 2.5f, zMur - 40f), new Vector3(5f, 5f, ep), mats["Chaux"]);
            Cube("Mur_Haut", porte, new Vector3(cx, (haut + 5.2f) / 2, zMur - 40f), new Vector3(largeur + 0.02f, 5.2f - haut, ep), mats["Chaux"]);
            Cube("Sol", porte, new Vector3(cx, -0.05f, -4f), new Vector3(14f, 0.1f, 12f), mats["Paves"]);
            Cube("Sol_Cour", porte, new Vector3(cx, -0.05f, 4f), new Vector3(8f, 0.1f, 6f), mats["Chaux"]);
            // derrière la porte : la lumière (une cour au soleil, que l'on ne voit pas)
            var voile = Quad("Voile_Lumiere", porte, new Vector3(cx, 2.2f, bEnt.max.z - 40f + 3.2f), Quaternion.Euler(0, 180, 0), new Vector3(7f, 5f, 1), mats["Lumiere"]);
            voile.transform.rotation = Quaternion.identity;
            var lp = new GameObject("Lumiere_Porte").AddComponent<Light>(); lp.transform.SetParent(porte, false);
            lp.transform.localPosition = new Vector3(cx, 1.6f, bEnt.max.z - 40f + 2.2f);
            lp.transform.localRotation = Quaternion.LookRotation(Vector3.back);
            lp.type = LightType.Spot; lp.spotAngle = 95f; lp.innerSpotAngle = 40f; lp.range = 16f; lp.intensity = 0f; lp.color = new Color(1f, 0.85f, 0.62f); lp.shadows = LightShadows.Soft;
            // la façade au crépuscule : une lumière rasante qui fait vivre le bois sculpté
            var lr = new GameObject("Lumiere_Rasante").AddComponent<Light>(); lr.transform.SetParent(porte, false);
            var pr = new Vector3(cx - 3.2f, 3.6f, bEnt.min.z - 40f - 2.4f);
            lr.transform.localPosition = pr; lr.transform.localRotation = Quaternion.LookRotation(new Vector3(cx, 1.8f, bEnt.center.z - 40f) - pr);
            lr.type = LightType.Spot; lr.spotAngle = 60f; lr.innerSpotAngle = 25f; lr.range = 14f; lr.intensity = 38f; lr.color = new Color(1f, 0.74f, 0.5f); lr.shadows = LightShadows.Soft;
            var ld = new GameObject("Lumiere_Ciel").AddComponent<Light>(); ld.transform.SetParent(porte, false);
            ld.transform.localPosition = new Vector3(cx + 2f, 4.5f, bEnt.min.z - 40f - 5f); ld.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.3f, -0.6f, 1f));
            ld.type = LightType.Spot; ld.spotAngle = 80f; ld.range = 16f; ld.intensity = 9f; ld.color = new Color(0.55f, 0.6f, 0.82f); ld.shadows = LightShadows.None;

            // ================================================================ caméra et volume
            var camGo = new GameObject("Camera_Ouverture", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200f; cam.fieldOfView = 38f;
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var vol = new GameObject("Volume_Ouverture").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = Profil();

            // ================================================================ chemins de caméra
            Transform Pose(string n, Vector3 p, Vector3 vise) { var t = new GameObject(n).transform; t.SetParent(racine, false); t.SetPositionAndRotation(p, Quaternion.LookRotation(vise - p)); return t; }
            Vector3 F(Vector3 local) => feuille.transform.position + local;
            var pc = portraitQ.transform.position; var nc = -portraitQ.transform.forward;   // la face visible du quad regarde -Z local
            var ci = racine.gameObject.AddComponent<OuvertureCinematique>();
            ci.cheminManuscrit = new[]
            {
                new OuvertureCinematique.Cle { pose = Pose("CAM_Manuscrit_1", F(new Vector3(0.16f, 0.2f, -0.1f)), F(new Vector3(0.1f, 0f, 0.02f))), temps = 2.5f },
                new OuvertureCinematique.Cle { pose = Pose("CAM_Manuscrit_2", F(new Vector3(-0.1f, 0.18f, -0.12f)), F(new Vector3(-0.08f, 0f, -0.01f))), temps = 11f },
                new OuvertureCinematique.Cle { pose = Pose("CAM_Manuscrit_3", F(new Vector3(-0.05f, 0.42f, -0.62f)), (pc + F(Vector3.zero)) * 0.5f + Vector3.up * 0.03f), temps = 15f },
                new OuvertureCinematique.Cle { pose = Pose("CAM_Portrait", pc + nc * 0.42f, pc), temps = 21f },
            };
            var centrePorte = new Vector3(cx, Mathf.Min(1.9f, bEnt.size.y * 0.55f), bEnt.center.z);
            ci.cheminPorte = new[]
            {
                new OuvertureCinematique.Cle { pose = Pose("CAM_Porte_1", centrePorte + new Vector3(0.6f, -0.2f, -10f), centrePorte + Vector3.up * 0.2f), temps = 89f },
                new OuvertureCinematique.Cle { pose = Pose("CAM_Porte_2", centrePorte + new Vector3(0.25f, -0.25f, -6.2f), centrePorte + Vector3.up * 0.15f), temps = 104f },
                new OuvertureCinematique.Cle { pose = Pose("CAM_Porte_3", centrePorte + new Vector3(0f, -0.3f, -3.4f), centrePorte), temps = 117f },
            };
            ci.cam = cam; ci.bougie = lb; ci.flamme = flamme.GetComponent<Renderer>();
            ci.portrait = portrait; ci.portraitRendu = portraitQ.GetComponent<Renderer>(); ci.cadrePortrait = cadre.gameObject;
            ci.parchemin = AssetDatabase.LoadAssetAtPath<Texture2D>(DTex + "/T_OUV_Parchemin.png");
            ci.vantaux = leaf != null ? new[] { gond } : new Transform[0];
            ci.axesVantaux = new[] { Vector3.down };   // le vantail s'ouvre vers la cour, loin de la caméra
            ci.angleVantaux = 82f;
            ci.lumierePorte = lp; ci.voileLumiere = voile.GetComponent<Renderer>();
            ci.theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/UITheme_Medina.asset");

            // ================================================================ plans filmés
            var plans = new List<OuvertureCinematique.Plan>();
            void P(string id, float debut, float duree, bool page = false)
            {
                var clip = AssetDatabase.LoadAssetAtPath<VideoClip>($"{Dossier}/Plans/{id}.mp4");
                plans.Add(new OuvertureCinematique.Plan { nom = id, clip = clip, debut = debut, duree = duree, page = page });
                if (clip == null) rapport.AppendLine($"plan manquant : {id}");
            }
            P("OUV_Medina_Toits", 19.0f, 4.6f, true); P("OUV_Medina_Souk", 23.6f, 4.6f); P("OUV_Medina_Porte", 28.2f, 4.6f); P("OUV_Medina_Arcades", 32.8f, 4.6f);
            P("OUV_Patrimoine_Heurtoirs", 37.4f, 4.3f, true); P("OUV_Patrimoine_Ceramique", 41.7f, 4.3f); P("OUV_Patrimoine_Cour", 46.0f, 4.3f);
            P("OUV_Patrimoine_Tissus", 50.3f, 4.3f); P("OUV_Patrimoine_Artisans", 54.6f, 4.4f);
            P("OUV_SidiBou_Rue", 59.0f, 4.6f, true); P("OUV_SidiBou_Moucharabieh", 63.6f, 4.6f); P("OUV_SidiBou_Mer", 68.2f, 4.6f);
            P("OUV_Sahara_Erg", 72.8f, 6f, true); P("OUV_Sahara_Soleil", 78.8f, 6f); P("OUV_Sahara_Voyageur", 84.8f, 6.2f);
            ci.plans = plans.ToArray();

            // ================================================================ narration (texte exact du cahier), musique, ambiance
            ci.lignes = new[]
            {
                V("Il existe des terres que l'on traverse…", 4.0f, 0.00f, 2.25f),
                V("Et d'autres que l'on porte en soi.", 9.5f, 2.98f, 4.73f),
                V("Des terres dont chaque pierre raconte une histoire, dont chaque porte garde un souvenir, dont chaque paysage témoigne du passage des générations.", 20.0f, 5.54f, 13.95f),
                V("Ici, les civilisations ont laissé leurs traces. Les artisans ont transmis leurs secrets. Les hommes ont bâti, rêvé et résisté au temps.", 37.5f, 14.55f, 23.48f),
                V("Mais le temps passe… et les histoires risquent de se perdre dans l'oubli.", 51.5f, 24.10f, 28.24f),
                V("Aujourd'hui, une aventure commence.", 60.0f, 28.87f, 31.16f),
                V("À travers les ruelles, les villages et les immensités du désert, tu suivras les traces de ceux qui nous ont précédés.", 65.0f, 31.57f, 37.61f),
                V("Observe. Écoute. Cherche.", 93.0f, 38.14f, 41.13f),
                V("Car les secrets de cette terre ne se révèlent pas à ceux qui passent… mais à ceux qui prennent le temps de la découvrir.", 100.0f, 41.72f, 47.44f),
                V("Voyageur… les portes de cette terre t'attendent.", 110.5f, 48.40f, 51.64f),
            };
            AudioSource Source(string n, bool boucle) { var s = new GameObject(n).AddComponent<AudioSource>(); s.transform.SetParent(racine, false); s.playOnAwake = false; s.loop = boucle; s.spatialBlend = 0f; return s; }
            ci.sourceNarration = Source("Audio_Narration", false); ci.sourceNarration.priority = 0;
            ci.sourceMusique = Source("Audio_Musique", false);
            ci.sourceAmbianceA = Source("Audio_Ambiance_A", true); ci.sourceAmbianceB = Source("Audio_Ambiance_B", true);
            ci.sourceBruitages = Source("Audio_Bruitages", false);
            ci.narration = PremierClip(Dossier + "/Audio/Narration");
            ci.musique = PremierClip(Dossier + "/Audio/Musique");
            AudioClip C(string p) => AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            ci.plume = C(Dossier + "/Audio/Bruitages/OUV_Plume.wav");
            ci.souffle = C("Assets/_Project/Art/Audio/Portes/DOOR_Souffle.wav");
            ci.grincement = C("Assets/_Project/Art/Audio/Portes/DOOR_Grincement.wav");
            // avec la vraie narration et la musique, plus de fonds sonores (vent, oiseaux, café…) : ils brouillaient la voix
            ci.ambiances = ci.narration != null && ci.musique != null ? new OuvertureCinematique.Ambiance[0] : new[]
            {
                new OuvertureCinematique.Ambiance { clip = C("Assets/Sahara/Audio/SA_Vent.wav"), debut = 0f, volume = 0.35f },
                new OuvertureCinematique.Ambiance { clip = C("Assets/SidiBou/Audio/SB_Ambiance_Cafe.wav"), debut = 19f, volume = 0.22f },
                new OuvertureCinematique.Ambiance { clip = C("Assets/SidiBou/Audio/SB_Ambiance_OiseauxLointains.wav"), debut = 37.4f, volume = 0.3f },
                new OuvertureCinematique.Ambiance { clip = C("Assets/SidiBou/Audio/SB_Ambiance_Vagues.wav"), debut = 59f, volume = 0.4f },
                new OuvertureCinematique.Ambiance { clip = C("Assets/Sahara/Audio/SA_Vent.wav"), debut = 72.8f, volume = 0.5f },
                new OuvertureCinematique.Ambiance { clip = C("Assets/SidiBou/Audio/SB_Ambiance_Vent.wav"), debut = 91f, volume = 0.3f },
                new OuvertureCinematique.Ambiance { clip = C("Assets/SidiBou/Audio/SB_Ambiance_Cafe.wav"), debut = 118f, volume = 0.25f },
            };
            EditorUtility.SetDirty(ci);

            EditorSceneManager.SaveScene(scene, ScenePath);
            // ---- en tête des Build Settings
            var liste = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            liste.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = liste.ToArray();
            AssetDatabase.SaveAssets();

            rapport.AppendLine($"plans : {plans.Count(p => p.clip != null)}/{plans.Count}");
            rapport.AppendLine("portrait : " + (portrait != null ? AssetDatabase.GetAssetPath(portrait) : "à placer dans " + Dossier + "/Portrait"));
            rapport.AppendLine("narration : " + (ci.narration != null ? AssetDatabase.GetAssetPath(ci.narration) : "à placer dans " + Dossier + "/Audio/Narration"));
            rapport.AppendLine("musique : " + (ci.musique != null ? AssetDatabase.GetAssetPath(ci.musique) : "à placer dans " + Dossier + "/Audio/Musique"));
            return rapport.ToString();
        }

        static OuvertureCinematique.Ligne L(string t, float d, float duree) => new() { texte = t, debut = d, duree = duree };
        // phrase calée sur un passage de l'enregistrement (secondes dans le fichier de narration)
        static OuvertureCinematique.Ligne V(string t, float d, float a, float b) => new() { texte = t, debut = d, duree = b - a + 0.5f, voixDebut = a, voixFin = b };

        static AudioClip PremierClip(string dossier) =>
            AssetDatabase.FindAssets("t:AudioClip", new[] { dossier }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault(c => c != null);

        static Texture2D TrouverPortrait() =>
            AssetDatabase.FindAssets("t:Texture2D", new[] { Dossier + "/Portrait" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).FirstOrDefault(t => t != null);

        // ---------------------------------------------------------------- calligraphie : le texte arabe du manuscrit (fiction du jeu)
        static void Calligraphie(Transform feuille)
        {
            var go = new GameObject("Calligraphie", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(feuille, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(2048, 1448);
            rt.localPosition = new Vector3(0, 0, -0.002f); rt.localRotation = Quaternion.identity; rt.localScale = new Vector3(1f / 2048f, 1f / 1448f, 1f);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var amiri = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/Amiri-Regular.ttf");
            var encre = new Color(0.2f, 0.11f, 0.05f, 0.94f);
            void Ligne(string ar, float y, int taille)
            {
                var t = new GameObject("Ligne", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                t.transform.SetParent(rt, false);
                var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(1700, taille * 1.6f); r.anchoredPosition = new Vector2(0, y);
                t.font = amiri; t.fontSize = taille; t.color = encre; t.alignment = TextAnchor.MiddleCenter;
                t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
                t.text = ArabicText.Fix(ar);
            }
            Ligne("أبواب تونس", 400, 170);
            Ligne("لكل حجر حكاية ، ولكل باب ذكرى", 150, 100);
            Ligne("ولكل أرض أثر من مروا بها", -60, 100);
            Ligne("انظر ، واسمع ، وابحث", -270, 100);
        }

        // ---------------------------------------------------------------- matériaux, primitives, profil
        static Dictionary<string, Material> Materiaux()
        {
            MedinaAssetUtil.EnsureFolder(DMat);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material M(string n, Color c, float lisse = 0.2f, float metal = 0f, Texture tex = null, Vector2? tuile = null)
            {
                string p = $"{DMat}/M_OUV_{n}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
                m.shader = lit;
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
                m.SetTexture("_BaseMap", tex); if (tuile.HasValue) m.SetTextureScale("_BaseMap", tuile.Value);
                EditorUtility.SetDirty(m);
                return m;
            }
            var d = new Dictionary<string, Material>
            {
                ["Bois"] = M("Bois", Color.white, 0.32f, 0, AssetDatabase.LoadAssetAtPath<Texture>(DTex + "/T_OUV_Bois.png"), new Vector2(2, 1)),
                ["BoisCadre"] = M("BoisCadre", new Color(0.5f, 0.4f, 0.32f), 0.38f, 0, AssetDatabase.LoadAssetAtPath<Texture>(DTex + "/T_OUV_Bois.png")),
                ["EnduitSombre"] = M("EnduitSombre", new Color(0.42f, 0.36f, 0.3f), 0.08f, 0, AssetDatabase.LoadAssetAtPath<Texture>(DTex + "/T_OUV_Enduit.png"), new Vector2(3, 3)),
                ["Chaux"] = M("Chaux", new Color(0.93f, 0.9f, 0.84f), 0.06f, 0, AssetDatabase.LoadAssetAtPath<Texture>(DTex + "/T_OUV_Enduit.png"), new Vector2(4, 4)),
                ["Paves"] = M("Paves", new Color(0.55f, 0.5f, 0.45f), 0.15f, 0, AssetDatabase.LoadAssetAtPath<Texture>(DTex + "/T_OUV_Enduit.png"), new Vector2(8, 8)),
                ["Parchemin"] = M("Parchemin", Color.white, 0.12f, 0, AssetDatabase.LoadAssetAtPath<Texture>(DTex + "/T_OUV_Parchemin.png")),
                ["Papier"] = M("Papier", new Color(0.86f, 0.8f, 0.68f), 0.1f),
                ["Portrait"] = M("Portrait", Color.white, 0.18f),
                ["Verre"] = M("Verre", new Color(0.05f, 0.05f, 0.07f), 0.85f),
                ["Roseau"] = M("Roseau", new Color(0.62f, 0.5f, 0.3f), 0.3f),
                ["Cire"] = M("Cire", new Color(0.93f, 0.88f, 0.76f), 0.35f),
                ["Laiton"] = M("Laiton", new Color(0.72f, 0.55f, 0.3f), 0.55f, 1f),
                ["Flamme"] = M("Flamme", new Color(1f, 0.8f, 0.45f), 0f),
                ["Lumiere"] = M("Lumiere", new Color(1f, 0.92f, 0.78f), 0f),
            };
            foreach (var k in new[] { "Flamme", "Lumiere" })
            {
                var m = d[k]; m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", k == "Flamme" ? new Color(1f, 0.72f, 0.35f) * 8f : new Color(1f, 0.86f, 0.62f) * 0.2f);
            }
            return d;
        }

        static VolumeProfile Profil()
        {
            string p = DMat + "/VP_Ouverture.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, p); }
            T Comp<T>() where T : VolumeComponent { if (!prof.TryGet<T>(out var c)) { c = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(c, prof); } return c; }
            var tm = Comp<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
            var bl = Comp<Bloom>(); bl.intensity.Override(0.55f); bl.threshold.Override(1.1f); bl.scatter.Override(0.65f);
            var vg = Comp<Vignette>(); vg.intensity.Override(0.38f); vg.smoothness.Override(0.5f);
            var ca = Comp<ColorAdjustments>(); ca.postExposure.Override(0.05f); ca.contrast.Override(8f); ca.saturation.Override(-6f);
            var fg = Comp<FilmGrain>(); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.18f);
            EditorUtility.SetDirty(prof);
            return prof;
        }

        static void ImporterTexture(string chemin, TextureWrapMode wrap)
        {
            if (AssetImporter.GetAtPath(chemin) is not TextureImporter ti) return;
            if (ti.wrapMode == wrap && ti.maxTextureSize >= 2048) return;
            ti.wrapMode = wrap; ti.maxTextureSize = 2048; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.anisoLevel = 4;
            ti.SaveAndReimport();
        }

        static Bounds Bornes(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject Prim(PrimitiveType t, string n, Transform parent, Vector3 lp, Vector3 ls, Material m)
        {
            var g = GameObject.CreatePrimitive(t); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = ls;
            g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }
        static GameObject Cube(string n, Transform p, Vector3 lp, Vector3 ls, Material m) => Prim(PrimitiveType.Cube, n, p, lp, ls, m);
        static GameObject Cylindre(string n, Transform p, Vector3 lp, Vector3 ls, Material m) => Prim(PrimitiveType.Cylinder, n, p, lp, ls, m);
        static GameObject Sphere(string n, Transform p, Vector3 lp, Vector3 ls, Material m) => Prim(PrimitiveType.Sphere, n, p, lp, ls, m);
        static GameObject Quad(string n, Transform p, Vector3 lp, Quaternion lr, Vector3 ls, Material m)
        {
            var g = Prim(PrimitiveType.Quad, n, p, lp, ls, m); g.transform.localRotation = lr; return g;
        }
    }
}

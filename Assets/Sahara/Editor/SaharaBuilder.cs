using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Chapitre III, « Le Souffle du Sahara » : l'erg au sud de Douz, en fin d'après-midi. Scène entièrement générée
    /// par le code (Tools > Portes de Tunisie > Sahara, ou « sahara » dans Temp/sahara_trigger.txt).
    /// Environnement seul : aucune chasse au trésor, aucun puzzle, aucun personnage non joueur.
    /// </summary>
    public static partial class SaharaBuilder
    {
        public const string ScenePath = "Assets/Sahara/Scenes/Sahara_GrandErg_Douz.unity";
        const string DossierScene = "Assets/Sahara/Scenes/Sahara_GrandErg_Douz";
        const string DossierReglages = "Assets/Sahara/Settings";
        public static string DernierRapport => Rapport.ToString();
        static readonly StringBuilder Rapport = new();

        /// <summary>Soleil de fin d'après-midi : ouest, 12° au-dessus de l'horizon.</summary>
        public const float SoleilAzimut = 262f, SoleilHauteur = 9f;
        static Quaternion RotationSoleil => Quaternion.Euler(SoleilHauteur, SoleilAzimut + 180f, 0f);

        static Transform _jeu, _env;

        [MenuItem("Tools/Portes de Tunisie/Sahara/Construire l'erg (Douz)", priority = 50)]
        public static void ConstruireMenu() => Construire(false);

        public static void Construire(bool regenerer)
        {
            Rapport.Clear();
            SaharaLieux.Preparer();
            try
            {
                EditorUtility.DisplayProgressBar("Sahara", "Végétation et pierres…", 0.05f);
                var kit = VegetationSA.Construire();
                if (regenerer || AudioSA.Charger("SA_Vent") == null) AudioSA.ToutGenerer();

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var racine = new GameObject("SAHARA_GrandErg_Douz").transform;
                var eclairage = Groupe("_Eclairage", racine);
                var cams = Groupe("_Cameras", racine);
                _env = Groupe("Environnement", racine);
                _jeu = Groupe("Gameplay", racine);

                EditorUtility.DisplayProgressBar("Sahara", "Dunes (25 tuiles)…", 0.15f);
                var tuiles = TerrainSA.Construire(Groupe("Erg", _env), DossierScene, kit, Rapport);
                EditorUtility.DisplayProgressBar("Sahara", "Croûte gypseuse…", 0.6f);
                Rapport.AppendLine(MatmataSA.RetoucherTerrain(tuiles.centre));
                Rapport.AppendLine(KsarSA.RetoucherTerrain(tuiles.centre));
                Rapport.AppendLine(OasisSA.RetoucherTerrain(tuiles.centre));
                EditorUtility.DisplayProgressBar("Sahara", "Drinn, rtem, arta, cailloux…", 0.65f);
                TerrainSA.Vegetation(tuiles.centre, kit, Groupe("Vegetation", _env), Rapport);
                EditorUtility.DisplayProgressBar("Sahara", "Lumière, ciel, brume…", 0.7f);
                Lumiere(eclairage);
                EditorUtility.DisplayProgressBar("Sahara", "Caméras et voyageur…", 0.8f);
                var joueur = Gameplay(tuiles.centre);
                Cameras(cams, tuiles.centre, joueur);
                Ambiance(joueur, tuiles.centre);
                EditorUtility.DisplayProgressBar("Sahara", "Maison troglodyte…", 0.9f);
                Rapport.AppendLine(ConstruireMatmata(racine));
                EditorUtility.DisplayProgressBar("Sahara", "Ksar…", 0.95f);
                Rapport.AppendLine(ConstruireKsar(tuiles.centre));
                Rapport.AppendLine(ConstruireOasis(tuiles.centre));

                MedinaAssetUtil.EnsureFolder("Assets/Sahara/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
                AjouterAuxBuildSettings();
                AssetDatabase.SaveAssets();
                Rapport.AppendLine(Statistiques());
                Debug.Log("[Sahara] Erg construit.\n" + Rapport);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static Transform Groupe(string nom, Transform parent, Vector3? pos = null, Quaternion? rot = null)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            if (pos.HasValue) go.transform.localPosition = pos.Value;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            return go.transform;
        }

        /// <summary>Un point du sol (x, z) posé sur le relief, plus une hauteur.</summary>
        public static Vector3 Sol(float x, float z, float dessus = 0f) => new Vector3(x, DunesSA.Hauteur(x, z) + dessus, z);

        // ==================================================================== lumière, ciel, brume, post-traitement
        public static readonly Color Brume = new Color(0.80f, 0.70f, 0.58f);

        static void Lumiere(Transform parent)
        {
            var sg = Groupe("Soleil", parent, Vector3.up * 200f, RotationSoleil);
            var soleil = sg.gameObject.AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.color = new Color(1f, 0.78f, 0.55f); soleil.intensity = 3.0f;
            soleil.shadows = LightShadows.Soft; soleil.shadowStrength = 0.92f; soleil.shadowBias = 0.05f; soleil.shadowNormalBias = 0.4f;
            var ld = sg.gameObject.AddComponent<UniversalAdditionalLightData>();
            ld.usePipelineSettings = true;
            parent.gameObject.AddComponent<SaharaReglagesRendu>();

            var ciel = new Material(Shader.Find("Skybox/Procedural")) { name = "SKY_Sahara_FinApresMidi" };
            ciel.SetFloat("_SunDisk", 2f);
            ciel.SetFloat("_SunSize", 0.022f); ciel.SetFloat("_SunSizeConvergence", 12f);
            ciel.SetFloat("_AtmosphereThickness", 1.25f);
            ciel.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
            ciel.SetColor("_GroundColor", Brume);
            ciel.SetFloat("_Exposure", 1.3f);
            MedinaAssetUtil.EnsureFolder(DossierReglages);
            string cheminCiel = $"{DossierReglages}/SKY_Sahara_FinApresMidi.mat";
            AssetDatabase.DeleteAsset(cheminCiel); AssetDatabase.CreateAsset(ciel, cheminCiel);
            RenderSettings.skybox = ciel; RenderSettings.sun = soleil;
            // lumière ambiante : ciel bleu en haut, horizon voilé, sol de sable chaud qui renvoie la lumière
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.70f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.64f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.45f, 0.30f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = 0.6f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00017f; RenderSettings.fogColor = Brume;

            var vol = Groupe("Volume_Global", parent).gameObject.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1;
            string chemin = $"{DossierReglages}/VP_Sahara.asset";
            AssetDatabase.DeleteAsset(chemin);
            var pr = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(pr, chemin);
            T Ajout<T>() where T : VolumeComponent { var c = pr.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, pr); return c; }
            Ajout<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var ca = Ajout<ColorAdjustments>(); ca.postExposure.Override(0.05f); ca.contrast.Override(12f); ca.saturation.Override(-10f);
            var wb = Ajout<WhiteBalance>(); wb.temperature.Override(4f); wb.tint.Override(1f);
            var smh = Ajout<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.93f, 0.97f, 1.08f, 0f));     // ombres bleutées par le ciel
            smh.highlights.Override(new Vector4(1.03f, 1.0f, 0.96f, 0f));
            var bl = Ajout<Bloom>(); bl.threshold.Override(1.2f); bl.intensity.Override(0.14f); bl.scatter.Override(0.6f);
            var vig = Ajout<Vignette>(); vig.intensity.Override(0.16f); vig.smoothness.Override(0.5f);
            var gr = Ajout<FilmGrain>(); gr.type.Override(FilmGrainLookup.Thin1); gr.intensity.Override(0.06f);
            EditorUtility.SetDirty(pr);
            vol.sharedProfile = pr;
        }

        // ==================================================================== croûte gypseuse (affleurements discrets)
        static void Affleurements(Terrain t, VegetationSA.Kit kit)
        {
            var g = Groupe("Affleurements", _env);
            var r = new System.Random(77);
            int places = 0;
            foreach (var centre in SaharaLieux.Affleurements)
            {
                for (int k = 0; k < 7; k++)
                {
                    float x = centre.x + (float)(r.NextDouble() - 0.5) * 22f, z = centre.y + (float)(r.NextDouble() - 0.5) * 16f;
                    var taille = new Vector3(Mathf.Lerp(0.8f, 3.2f, (float)r.NextDouble()), Mathf.Lerp(0.12f, 0.3f, (float)r.NextDouble()), Mathf.Lerp(0.6f, 2.2f, (float)r.NextDouble()));
                    var mesh = VegetationSA.Dalle($"SA_Dalle_{places:00}", 500 + places, taille);
                    var go = new GameObject($"Dalle_{places:00}");
                    go.transform.SetParent(g, false);
                    float y = t.SampleHeight(new Vector3(x, 0, z));
                    go.transform.SetPositionAndRotation(new Vector3(x, y - taille.y * 0.35f, z), Quaternion.Euler((float)r.NextDouble() * 8f - 4f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 8f - 4f));
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = kit.croute;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    go.isStatic = true;
                    places++;
                }
            }
        }

        // ==================================================================== voyageur, systèmes, limites
        static GameObject Gameplay(Terrain t)
        {
            var systemes = Groupe("Systemes", _jeu);
            systemes.gameObject.AddComponent<InputReader>();
            var directeur = systemes.gameObject.AddComponent<CameraDirector>();
            var (posDepart, rotDepart) = DepartPresDeLaMaison();          // départ au bord de la maison troglodyte
            var spawn = Groupe("PlayerSpawn", _jeu, new Vector3(posDepart.x, t.SampleHeight(posDepart) + 0.05f, posDepart.z));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Player_Voyageur.prefab");
            var joueur = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _jeu);
            joueur.name = "Player_Voyageur";
            joueur.transform.SetPositionAndRotation(spawn.position, rotDepart);
            directeur.player = joueur.transform;
            directeur.lookTarget = joueur.transform.Find("CameraTarget");

            // limites invisibles de la zone jouable (le désert continue à perte de vue au-delà)
            var lim = Groupe("Limites", _jeu);
            float L = SaharaLieux.DemiJouable;
            foreach (var (n, c, s) in new[] { ("N", new Vector3(0, 60, L), new Vector3(2 * L, 260, 2)), ("S", new Vector3(0, 60, -L), new Vector3(2 * L, 260, 2)), ("E", new Vector3(L, 60, 0), new Vector3(2, 260, 2 * L)), ("O", new Vector3(-L, 60, 0), new Vector3(2, 260, 2 * L)) })
            {
                var go = new GameObject("Limite_" + n, typeof(BoxCollider)); go.transform.SetParent(lim, false); go.transform.position = c;
                go.GetComponent<BoxCollider>().size = s;
            }

            // parcours de test (le test en mode Play y fait marcher le voyageur)
            var route = Groupe("ParcoursDeTest", _jeu);
            int i = 1;
            foreach (var (n, p) in SaharaLieux.Parcours)
                Groupe($"Etape_{i++:00}_{n}", route, new Vector3(p.x, t.SampleHeight(new Vector3(p.x, 0, p.y)), p.y));
            return joueur;
        }

        static void AjouterAuxBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }

        public static string Statistiques()
        {
            var rs = Object.FindObjectsByType<MeshRenderer>();
            var ts = Object.FindObjectsByType<Terrain>();
            long tris = 0;
            foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.LongLength / 3; }
            return $"Objets maillés : {rs.Length} ({tris:N0} triangles au total, avant disparition au loin), tuiles de terrain : {ts.Length}, lumières : {Object.FindObjectsByType<Light>().Length}";
        }
    }
}

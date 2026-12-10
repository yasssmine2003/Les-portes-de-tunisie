using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Tenues régionales du voyageur (commande trigger « tenues », ou menu Tools/Portes de Tunisie).
    ///
    /// Entrée : les FBX produits par Tools/CharacterPipeline à partir des fiches voyageur_medina.json et
    /// voyageur_sahara.json — le même voyageur (même phénotype MPFB, même squelette « mixamo_unity ») habillé autrement :
    /// Assets/_Project/Art/Characters/Voyageur_Medina et Voyageur_Sahara (FBX, manifeste, textures des tissus seules).
    ///
    /// 1. Textures et matériaux des tissus (comme RealisticCharacterImporter) ; la peau, les yeux, sourcils, cils et dents
    ///    reprennent les matériaux du voyageur d'origine (aucune copie de la peau).
    /// 2. Bibliothèque TravellerOutfits.asset : pour chaque tenue, ses maillages, matériaux et noms d'os.
    /// 3. Le joueur P_Player_Voyageur reçoit le composant TravellerOutfit sur « Modele » (rien d'autre n'est touché).
    /// </summary>
    public static class TravellerOutfitImporter
    {
        public const string LibraryPath = RealisticCharacterImporter.Root + "/TravellerOutfits.asset";
        const string PlayerPrefab = "Assets/_Project/Prefabs/Characters/P_Player_Voyageur.prefab";
        const string BaseName = "Voyageur";

        static readonly (TravellerOutfitId id, string name)[] Sets =
        {
            (TravellerOutfitId.Medina, "Voyageur_Medina"),
            (TravellerOutfitId.Sahara, "Voyageur_Sahara"),
        };

        // pièces du visage communes à toutes les tenues : on garde celles du modèle d'origine
        static readonly string[] SharedParts = { "high-poly", "low-poly", "eyebrow", "eyelash", "teeth", "tongue" };
        static bool IsShared(string n) { n = n.ToLowerInvariant(); return SharedParts.Any(n.Contains); }
        static bool IsBody(string n) => n.ToLowerInvariant().Contains(".body") || n.ToLowerInvariant().EndsWith("_body");

        [MenuItem("Tools/Portes de Tunisie/Personnages/Installer les tenues régionales du voyageur")]
        public static void Menu() => Debug.Log(Install());

        public static string Install()
        {
            var log = new StringBuilder();
            AssetDatabase.Refresh();
            var lib = AssetDatabase.LoadAssetAtPath<TravellerOutfitLibrary>(LibraryPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<TravellerOutfitLibrary>(); AssetDatabase.CreateAsset(lib, LibraryPath); }
            var outfits = new List<TravellerOutfitLibrary.Outfit>();
            string baseMats = $"{RealisticCharacterImporter.Root}/{BaseName}/Materials";

            foreach (var (id, name) in Sets)
            {
                string dir = $"{RealisticCharacterImporter.Root}/{name}";
                string fbx = $"{dir}/{name}.fbx";
                if (!File.Exists(fbx)) { log.AppendLine($"{id} : FBX absent ({fbx}) — tenue ignorée"); continue; }

                // ---- matériaux des tissus seulement
                var mats = RealisticCharacterImporter.BuildMaterials(dir, name, m => !IsBody(m) && !IsShared(m));
                // ---- peau, yeux… : matériaux du voyageur d'origine (« Voyageur_Medina.body » → Voyageur_body.mat)
                var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
                foreach (var src in ManifestNames(dir, name))
                {
                    if (mats.ContainsKey(src)) continue;
                    string suffix = src.Substring(name.Length);              // « .body », « .high-poly »…
                    var m = AssetDatabase.LoadAssetAtPath<Material>($"{baseMats}/{BaseName}{suffix.Replace('.', '_')}.mat");
                    if (m != null) mats[src] = m; else log.AppendLine($"{id} : matériau d'origine introuvable pour {src}");
                }
                // ---- modèle : maillages skinnés seulement (le squelette et l'avatar restent ceux du voyageur)
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                mi.importAnimation = false;
                mi.importBlendShapes = false;
                mi.optimizeGameObjects = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                mi.SaveAndReimport();

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var parts = new List<TravellerOutfitLibrary.Part>();
                int tris = 0;
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (IsShared(smr.name) || smr.sharedMesh == null) continue;
                    parts.Add(new TravellerOutfitLibrary.Part
                    {
                        name = smr.name,
                        mesh = smr.sharedMesh,
                        materials = smr.sharedMaterials,
                        rootBone = smr.rootBone ? smr.rootBone.name : "",
                        bones = smr.bones.Select(b => b ? b.name : "").ToArray(),
                        localBounds = smr.localBounds,
                    });
                    tris += smr.sharedMesh.triangles.Length / 3;
                    foreach (var m in smr.sharedMaterials) if (m == null) log.AppendLine($"{id} : matériau manquant sur {smr.name}");
                }
                outfits.Add(new TravellerOutfitLibrary.Outfit { id = id, parts = parts.ToArray() });
                log.AppendLine($"{id} : {parts.Count} pièces ({string.Join(", ", parts.Select(p => p.name))}), {tris} triangles");
            }

            lib.outfits = outfits.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            log.AppendLine(EquipPlayer(lib));
            return log.ToString();
        }

        static IEnumerable<string> ManifestNames(string dir, string name)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText($"{dir}/{name}_materials.json"));
            return root.Keys;
        }

        /// <summary>Ajoute TravellerOutfit au modèle du joueur, sans rien reconstruire (cf. écrasement du 2026-12-07).</summary>
        static string EquipPlayer(TravellerOutfitLibrary lib)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                var modele = root.transform.Find("Modele");
                if (modele == null || root.transform.Find("Visual") != null)
                    return "P_Player_Voyageur n'est pas le voyageur réaliste (« Modele » absent) : rien n'est modifié — relancer animinstall.";
                var outfit = modele.GetComponent<TravellerOutfit>() ?? modele.gameObject.AddComponent<TravellerOutfit>();
                outfit.library = lib;
                // aucune tenue précalculée dans le préfab : elles sont créées à l'exécution
                foreach (Transform c in modele.Cast<Transform>().ToArray())
                    if (c.name.StartsWith("Tenue_")) Object.DestroyImmediate(c.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
                return "P_Player_Voyageur : TravellerOutfit installé sur « Modele » (tenue choisie selon la scène).";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ====================================================================== photos de contrôle
        /// <summary>Photographie le voyageur dans chaque tenue, dans la scène de son chapitre (Screenshots/Personnages/Tenues).</summary>
        public static string Capture()
        {
            var sb = new StringBuilder();
            var lib = AssetDatabase.LoadAssetAtPath<TravellerOutfitLibrary>(LibraryPath);
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            if (lib == null || player == null) return "bibliothèque ou joueur introuvable";
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "Personnages", "Tenues"));
            Directory.CreateDirectory(outDir);
            var route = "Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity";
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(route, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var hidden = new List<GameObject>();
            foreach (var m in Object.FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None)) { hidden.Add(m.gameObject); m.gameObject.SetActive(false); }
            var at = new Vector3(11.6f, 1.7f, 24.6f);
            var camGo = new GameObject("_CameraTenues") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = camGo.AddComponent<Camera>();
                var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                cam.nearClipPlane = 0.03f;
                foreach (TravellerOutfitId id in System.Enum.GetValues(typeof(TravellerOutfitId)))
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(player);
                    go.hideFlags = HideFlags.DontSave;
                    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 215f, 0));
                    var outfit = go.GetComponentInChildren<TravellerOutfit>(true);
                    if (outfit == null) { Object.DestroyImmediate(go); return "TravellerOutfit absent du joueur"; }
                    outfit.Apply(id);
                    Vector3 fwd = go.transform.forward, right = go.transform.right, mid = at + Vector3.up * 0.95f;
                    foreach (var (tag, pos) in new[] { ("face", mid + fwd * 2.6f + Vector3.up * 0.15f), ("trois_quarts", mid + (fwd - right * 0.8f).normalized * 2.5f + Vector3.up * 0.3f), ("dos", mid - fwd * 2.6f + Vector3.up * 0.15f) })
                    {
                        cam.transform.position = pos; cam.transform.LookAt(mid); cam.fieldOfView = 40;
                        var rt = new RenderTexture(900, 1200, 24) { antiAliasing = 4 };
                        cam.targetTexture = rt; cam.Render();
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        var tex = new Texture2D(900, 1200, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, 900, 1200), 0, 0); tex.Apply();
                        RenderTexture.active = prev; cam.targetTexture = null;
                        string f = Path.Combine(outDir, $"{id}_{tag}.png");
                        File.WriteAllBytes(f, tex.EncodeToPNG());
                        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
                        sb.AppendLine(f);
                    }
                    Object.DestroyImmediate(go);
                }
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                foreach (var h in hidden) if (h) h.SetActive(true);
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene.path);
            }
            return sb.ToString();
        }
    }
}

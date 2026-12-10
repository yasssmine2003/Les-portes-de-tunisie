using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Importe un personnage produit par Tools/CharacterPipeline (MPFB2 + vêtements générés) :
    /// textures (normales, metallic-smoothness), matériaux URP Lit d'après &lt;nom&gt;_materials.json, squelette Humanoid
    /// (noms d'os Mixamo), préfab visuel P_&lt;nom&gt;_Realiste. Puis photographie le personnage dans la lumière de Sidi Bou
    /// (face, profil, dos, trois-quarts, visage) : Screenshots/Personnages/&lt;nom&gt;_Unity.
    /// </summary>
    public static class RealisticCharacterImporter
    {
        public const string Root = "Assets/_Project/Art/Characters";
        public const string PrefabDir = "Assets/_Project/Prefabs/Characters";

        [System.Serializable] class Entry { public string name, obj; public Dictionary<string, string> tex = new(); public Dictionary<string, float[]> vals = new(); }

        public static string Import(string name)
        {
            var log = new StringBuilder();
            string dir = $"{Root}/{name}";
            string fbx = $"{dir}/{name}.fbx";
            AssetDatabase.Refresh();
            if (!File.Exists(fbx)) return $"FBX introuvable : {fbx}";
            var mats = BuildMaterials(dir, name, _ => true);

            // ---- modèle : Humanoid, matériaux remappés
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            mi.importBlendShapes = false;
            mi.optimizeGameObjects = false;
            mi.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            log.AppendLine($"Avatar : {(avatar == null ? "AUCUN" : $"humanoïde={avatar.isHuman}, valide={avatar.isValid}")}");
            if (avatar != null && avatar.isHuman)
            {
                var map = mi.humanDescription.human;
                log.AppendLine($"Os humanoïdes reconnus : {map.Length} ({string.Join(", ", map.Take(8).Select(h => h.humanName + "=" + h.boneName))}…)");
            }

            // ---- préfab visuel
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = $"P_{name}_Realiste";
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.updateWhenOffscreen = false;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                smr.skinnedMotionVectors = true;
                foreach (var m in smr.sharedMaterials) if (m == null) log.AppendLine($"Matériau manquant sur {smr.name}");
            }
            string prefabPath = $"{PrefabDir}/P_{name}_Realiste.prefab";
            PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            Object.DestroyImmediate(inst);
            int tris = model.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(r => r.sharedMesh ? r.sharedMesh.triangles.Length / 3 : 0);
            log.AppendLine($"Préfab : {prefabPath} — {model.GetComponentsInChildren<SkinnedMeshRenderer>().Length} maillages, {tris} triangles, {mats.Count} matériaux");
            return log.ToString();
        }

        /// <summary>Textures (normales, metallic-smoothness) et matériaux URP Lit d'après &lt;nom&gt;_materials.json.
        /// <paramref name="include"/> choisit les entrées du manifeste à créer (par nom de matériau Blender).</summary>
        public static Dictionary<string, Material> BuildMaterials(string dir, string name, System.Func<string, bool> include)
        {

            // ---- textures
            foreach (var path in Directory.GetFiles($"{dir}/{name}_textures", "*.png").Select(p => p.Replace('\\', '/')))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;
                string f = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                bool normal = f.EndsWith("_normal"), ms = f.EndsWith("_ms");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !(normal || ms);
                ti.alphaSource = ms ? TextureImporterAlphaSource.FromInput : ti.alphaSource;
                ti.mipmapEnabled = true;
                ti.wrapMode = f.Contains("skin") || f.Contains("eye") || f.Contains("teeth") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.maxTextureSize = f.Contains("skin_diffuse") ? 2048 : 1024;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }

            // ---- matériaux (URP Lit)
            var entries = ReadManifest($"{dir}/{name}_materials.json");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var mats = new Dictionary<string, Material>();
            string matDir = $"{dir}/Materials";
            if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(dir, "Materials");
            foreach (var e in entries)
            {
                if (!include(e.name)) continue;
                string mpath = $"{matDir}/{e.name.Replace('.', '_')}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(mpath);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, mpath); }
                m.shader = lit;
                Texture2D T(string role) => e.tex.TryGetValue(role, out var f) ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{name}_textures/{f}") : null;
                var col = e.vals.TryGetValue("Base Color", out var bc) ? new Color(bc[0], bc[1], bc[2], 1) : Color.white;
                var alb = T("albedo");
                m.SetTexture("_BaseMap", alb);
                // MakeSkin multiplie la texture par la couleur ; nos tissus ont leur couleur dans la texture
                m.SetColor("_BaseColor", alb != null ? (e.tex.ContainsKey("ms") ? Color.white : col.maxColorComponent > 0.01f ? col : Color.white) : col);
                var nrm = T("normal");
                m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f);
                if (nrm) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
                var msT = T("ms");
                m.SetTexture("_MetallicGlossMap", msT);
                if (msT) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f); }
                else { m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 0f); }
                string lower = e.name.ToLowerInvariant();
                if (lower.EndsWith(".body"))
                {
                    m.SetFloat("_Smoothness", 0.42f);
                    var det = T("detail_normal");
                    if (det)
                    {
                        float tiling = e.vals.TryGetValue("detail_tiling", out var dt) ? dt[0] : 40f;
                        m.SetTexture("_DetailNormalMap", det); m.SetFloat("_DetailNormalMapScale", 0.55f);
                        m.SetTextureScale("_DetailAlbedoMap", new Vector2(tiling, tiling));
                        m.EnableKeyword("_DETAIL_MULX2");
                    }
                }
                else if (lower.Contains("high-poly") || lower.Contains("low-poly"))
                {
                    // la cornée est une coque transparente (alpha 0 dans la texture) : découpe alpha
                    m.SetFloat("_Smoothness", 0.88f);
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                else if (lower.Contains("eyebrow") || lower.Contains("eyelash")) { m.SetColor("_BaseColor", new Color(0.035f, 0.028f, 0.024f)); m.SetFloat("_Smoothness", 0.25f); }
                else if (lower.Contains("teeth")) m.SetFloat("_Smoothness", 0.6f);
                EditorUtility.SetDirty(m);
                mats[e.name] = m;
            }
            AssetDatabase.SaveAssets();
            return mats;
        }

        static List<Entry> ReadManifest(string path)
        {
            // JSON simple (objets imbriqués) lu à la main : pas de dépendance
            var list = new List<Entry>();
            var root = MiniJson.Parse(File.ReadAllText(path)) as Dictionary<string, object>;
            foreach (var kv in root)
            {
                var o = (Dictionary<string, object>)kv.Value;
                var e = new Entry { name = kv.Key, obj = o["object"] as string };
                foreach (var t in (Dictionary<string, object>)o["textures"]) e.tex[t.Key] = (string)t.Value;
                foreach (var v in (Dictionary<string, object>)o["values"])
                {
                    if (v.Value is List<object> l) e.vals[v.Key] = l.Select(x => System.Convert.ToSingle(x)).ToArray();
                    else if (v.Value is double || v.Value is long) e.vals[v.Key] = new[] { System.Convert.ToSingle(v.Value) };
                }
                list.Add(e);
            }
            return list;
        }

        // ====================================================================== photos dans la lumière du jeu
        public static string Capture(string name, string scenePath, Vector3 at, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/P_{name}_Realiste.prefab");
            if (prefab == null) return "préfab introuvable";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            // le joueur actuel (personnage provisoire) est masqué pour la photo
            var hidden = new List<GameObject>();
            foreach (var m in Object.FindObjectsByType<PlayerMotor>()) { hidden.Add(m.gameObject); m.gameObject.SetActive(false); }
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "Personnages", name + "_Unity"));
            Directory.CreateDirectory(outDir);
            var anim = go.GetComponent<Animator>();
            Transform head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : go.transform;
            Vector3 fwd = go.transform.forward, right = go.transform.right;
            Vector3 mid = at + Vector3.up * 0.95f, face = head.position + Vector3.up * 0.06f;
            var shots = new (string tag, Vector3 pos, Vector3 look, float fov, int w, int h)[]
            {
                ("1_face", mid + fwd * 2.7f + Vector3.up * 0.15f, mid, 40, 1080, 1440),
                ("2_profil", mid - right * 2.7f + Vector3.up * 0.15f, mid, 40, 1080, 1440),
                ("3_dos", mid - fwd * 2.7f + Vector3.up * 0.15f, mid, 40, 1080, 1440),
                ("4_trois_quarts", mid + (fwd - right * 0.8f).normalized * 2.6f + Vector3.up * 0.3f, mid, 42, 1080, 1440),
                ("5_visage", face + (fwd * 0.62f + right * 0.18f), face, 30, 1200, 1200),
                ("6_visage_profil", face + (right * 0.6f + fwd * 0.2f), face, 30, 1200, 1200),
                ("7_bassin", at + Vector3.up * 0.75f + fwd * 1.3f, at + Vector3.up * 0.75f, 36, 1200, 1200),
            };
            var sb = new StringBuilder();
            var camGo = new GameObject("_CameraPortrait") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = camGo.AddComponent<Camera>();
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                cam.nearClipPlane = 0.03f;
                foreach (var s in shots)
                {
                    cam.transform.position = s.pos; cam.transform.LookAt(s.look); cam.fieldOfView = s.fov;
                    var rt = new RenderTexture(s.w, s.h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    cam.targetTexture = rt; cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(s.w, s.h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, s.w, s.h), 0, 0); tex.Apply();
                    RenderTexture.active = prev; cam.targetTexture = null;
                    string f = Path.Combine(outDir, $"{name}_{s.tag}.png");
                    File.WriteAllBytes(f, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
                    sb.AppendLine(f);
                }
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(go);
                foreach (var h in hidden) if (h) h.SetActive(true);
            }
            EditorSceneManager.OpenScene(scene.path); // recharge sans sauvegarder
            return sb.ToString();
        }
    }

    /// <summary>Lecteur JSON minimal (objets, tableaux, nombres, chaînes, booléens).</summary>
    static class MiniJson
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                while (true) { Ws(s, ref i); if (s[i] == '}') { i++; return d; } var k = (string)Val(s, ref i); Ws(s, ref i); i++; d[k] = Val(s, ref i); Ws(s, ref i); if (s[i] == ',') i++; }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                while (true) { Ws(s, ref i); if (s[i] == ']') { i++; return l; } l.Add(Val(s, ref i)); Ws(s, ref i); if (s[i] == ',') i++; }
            }
            if (c == '"')
            {
                var sb = new StringBuilder(); i++;
                while (s[i] != '"') { if (s[i] == '\\') { i++; char e = s[i]; if (e == 'u') { sb.Append((char)System.Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; } else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e); } else sb.Append(s[i]); i++; }
                i++; return sb.ToString();
            }
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            int j = i; while (j < s.Length && "+-0123456789.eE".IndexOf(s[j]) >= 0) j++;
            var num = double.Parse(s.Substring(i, j - i), System.Globalization.CultureInfo.InvariantCulture); i = j; return num;
        }
    }
}

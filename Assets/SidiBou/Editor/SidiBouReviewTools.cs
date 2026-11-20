using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Outils de revue de Sidi Bou Saïd, pilotables sans focaliser l'éditeur :
    /// écrire « build », « capture », « nav », « stats » ou « open » (séparés par ;) dans Temp/sidibou_trigger.txt.
    /// Le résultat est écrit dans Temp/sidibou_result.txt, les captures dans Screenshots/SidiBou/&lt;phase&gt;/.
    /// Indépendant du déclencheur de la Médina (Temp/medina_trigger.txt).
    /// </summary>
    [InitializeOnLoad]
    public static class SidiBouReviewTools
    {
        static readonly string Racine = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string Declencheur => Path.Combine(Racine, "Temp", "sidibou_trigger.txt");
        static string Resultat => Path.Combine(Racine, "Temp", "sidibou_result.txt");
        public static string Phase = "Phase1_Blockout";
        public static string DossierCaptures => Path.Combine(Racine, "Screenshots", "SidiBou", Phase);
        static double _prochain;

        static SidiBouReviewTools() => EditorApplication.update += Sonder;

        static void Sonder()
        {
            if (EditorApplication.timeSinceStartup < _prochain) return;
            _prochain = EditorApplication.timeSinceStartup + 1.5;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(Declencheur)) return;
            string cmd = File.ReadAllText(Declencheur).Trim();
            File.Delete(Declencheur);
            Executer(cmd);
        }

        static void Executer(string cmd)
        {
            var log = new StringBuilder();
            void SurLog(string msg, string pile, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) log.AppendLine($"[{type}] {msg}\n{pile}");
                else if (type == LogType.Warning) log.AppendLine($"[Warning] {msg}");
            }
            Application.logMessageReceived += SurLog;
            var t0 = DateTime.Now;
            try
            {
                foreach (var part in cmd.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()))
                {
                    if (part == "refresh") AssetDatabase.Refresh();
                    else if (part == "build") { SidiBouBlockoutBuilder.Construire(); log.AppendLine(SidiBouBlockoutBuilder.DernierRapport); }
                    else if (part == "open") EditorSceneManager.OpenScene(SidiBouBlockoutBuilder.ScenePath);
                    else if (part == "capture") log.AppendLine(Capturer());
                    else if (part == "nav") log.AppendLine(SidiBouBlockoutBuilder.VerifierNavMesh());
                    else if (part == "stats") log.AppendLine(Statistiques());
                    else if (part.StartsWith("phase ")) Phase = part.Substring(6).Trim();
                    else log.AppendLine($"Commande inconnue '{part}'");
                }
                log.Insert(0, $"OK '{cmd}' en {(DateTime.Now - t0).TotalSeconds:0.0}s\n");
            }
            catch (Exception e) { log.Insert(0, $"ÉCHEC '{cmd}' : {e}\n"); EditorUtility.ClearProgressBar(); }
            finally { Application.logMessageReceived -= SurLog; File.WriteAllText(Resultat, log.ToString()); }
        }

        /// <summary>Capture les 3 RefCam et deux vues d'ensemble (plan vu du ciel, village vu de la mer).</summary>
        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Capturer les RefCam", priority = 41)]
        public static string Capturer()
        {
            Directory.CreateDirectory(DossierCaptures);
            var sb = new StringBuilder($"Captures dans {DossierCaptures}\n");
            foreach (var c in UnityEngine.Object.FindObjectsByType<CinemachineCamera>().Where(c => c.name.StartsWith("RefCam_")).OrderBy(c => c.name))
            {
                Rendre(c.name, c.transform.position, c.transform.rotation, c.Lens.FieldOfView);
                sb.AppendLine("   " + c.name);
            }
            Rendre("Vue_Plan_DuCiel", new Vector3(-4f, 230f, -6f), Quaternion.Euler(90f, 0f, 0f), 38f);
            Rendre("Vue_VillageDepuisLaMer", new Vector3(230f, 10f, -170f), Quaternion.LookRotation(new Vector3(0f, -5f, 0f) - new Vector3(230f, 10f, -170f)), 34f);
            Rendre("Vue_ArriveeZoneA", new Vector3(-50.3f, 1.7f, -63.2f), Quaternion.LookRotation(new Vector3(-47.5f, 2.4f, -44f) - new Vector3(-50.3f, 1.7f, -63.2f)), 60f);
            Rendre("Vue_Place", new Vector3(3f, 10.5f, 13.5f), Quaternion.LookRotation(new Vector3(-10f, 9f, 28f) - new Vector3(3f, 10.5f, 13.5f)), 62f);
            sb.AppendLine("   + 4 vues d'ensemble");
            return sb.ToString();
        }

        static void Rendre(string nom, Vector3 pos, Quaternion rot, float fov, int w = 1600, int h = 900)
        {
            var go = new GameObject("_CameraCapture") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = go.AddComponent<Camera>();
                go.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 16000f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(DossierCaptures, nom + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        public static string Statistiques()
        {
            var rs = UnityEngine.Object.FindObjectsByType<MeshRenderer>();
            long tris = 0;
            foreach (var r in rs)
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) tris += mf.sharedMesh.GetIndexCount(i) / 3;
            }
            return $"Rendus : {rs.Length}, triangles : {tris:N0}, lumières : {UnityEngine.Object.FindObjectsByType<Light>().Length}";
        }
    }
}

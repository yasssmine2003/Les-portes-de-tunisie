using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Review helpers: renders every Cinemachine shot of the open scene to PNG (Temp/MedinaCaptures),
    /// and a file-trigger hook (Temp/medina_trigger.txt containing "build", "build-regen" or "capture")
    /// so builds and captures can be driven by external tooling without focusing the editor.
    /// </summary>
    [InitializeOnLoad]
    public static class MedinaReviewTools
    {
        static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string TriggerPath => Path.Combine(Root, "Temp", "medina_trigger.txt");
        static string ResultPath => Path.Combine(Root, "Temp", "medina_result.txt");
        public static string CaptureFolder => Path.Combine(Root, "Temp", "MedinaCaptures");
        static double _nextPoll;

        static MedinaReviewTools()
        {
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 1.5;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(TriggerPath)) return;
            string cmd = File.ReadAllText(TriggerPath).Trim();
            File.Delete(TriggerPath);
            Run(cmd);
        }

        static void Run(string cmd)
        {
            var log = new StringBuilder();
            void OnLog(string msg, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    log.AppendLine($"[{type}] {msg}\n{stack}");
                else if (type == LogType.Warning) log.AppendLine($"[Warning] {msg}");
            }
            Application.logMessageReceived += OnLog;
            var t0 = DateTime.Now;
            try
            {
                foreach (var part in cmd.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()))
                {
                    if (part == "refresh") AssetDatabase.Refresh();
                    else if (part == "build") MedinaStreetBuilder.Build(false);
                    else if (part == "build-regen") MedinaStreetBuilder.Build(true);
                    else if (part == "capture") CaptureShots();
                    else if (part == "open") EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
                    else if (part == "stats") log.AppendLine(SceneStats());
                    else if (part == "install") MedinaGameplayInstaller.InstallMenu();
                    else if (part == "playtest") StartPlaytest();
                    else if (part == "inspect") log.AppendLine(SceneInspector.Dump());
                    else if (part == "install-explore") { log.AppendLine(AutonomousExplorationInstaller.Install(EditorSceneManager.GetActiveScene())); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
                    else if (part == "autoexplore") AutonomousExplorationInstaller.StartAutonomousPlaytest();
                    else if (part == "routes") StartAccessibilityTest();
                    else if (part == "hall") StartZitounaHallTest();
                    else if (part == "zitouna") ZitounaQuarterBuilder.BuildInOpenScene(false);
                    else if (part == "challenges") ChallengeTestTools.StartChallengePlaytest();
                    else if (part == "maps") ChallengeTestTools.StartMapPlaytest();
                    else if (part == "journey") ChallengeTestTools.StartJourneyPlaytest();
                    else if (part == "allerretour" || part == "allerretourvideo") StartRoundTripPlaytest(part == "allerretourvideo");
                    else if (part == "movement" || part == "movementvideo") StartMovementPlaytest(part == "movementvideo");
                    else if (part == "movementlook") { SessionState.SetString(PortesDeTunisie.DevTools.MovementPlaytestDriver.OnlyFlag, "look"); StartMovementPlaytest(true); }
                    else if (part == "movementdoor") { SessionState.SetString(PortesDeTunisie.DevTools.MovementPlaytestDriver.OnlyFlag, "door"); StartMovementPlaytest(true); }
                    else if (part == "movementlegs") { SessionState.SetString(PortesDeTunisie.DevTools.MovementPlaytestDriver.OnlyFlag, "legs"); StartMovementPlaytest(false); }
                    else if (part.StartsWith("charimport ")) log.AppendLine(RealisticCharacterImporter.Import(part.Substring(11).Trim()));
                    else if (part.StartsWith("charcapture "))
                    {
                        // charcapture <nom> : dans la cour des artisans de Sidi Bou, face à la caméra de la cour
                        string n = part.Substring(12).Trim();
                        var route = "Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity";
                        log.AppendLine(RealisticCharacterImporter.Capture(n, route, new Vector3(11.6f, 1.7f, 24.6f), 215f));
                    }
                    else if (part == "animimport") log.AppendLine(CharacterAnimationSetup.ImportClips());
                    else if (part == "animinstall") log.AppendLine(CharacterAnimationSetup.InstallOnPlayer());
                    else if (part == "tenues") log.AppendLine(TravellerOutfitImporter.Install());
                    else if (part == "tenuescapture") log.AppendLine(TravellerOutfitImporter.Capture());
                    else if (part == "animdiag") log.AppendLine(LocomotionDiagnostics.Run());
                    else if (part.StartsWith("tpose ")) log.AppendLine(AvatarTPose.Enforce(part.Substring(6).Trim(), fromFile: true));
                    else if (part == "medinaaudio") log.AppendLine(MedinaAudioInstaller.InstallInMedinaScene());
                    else if (part == "babcapture") log.AppendLine(BabElBharInstaller.CaptureQC());
                    else if (part == "clecapture") log.AppendLine(BabElBharInstaller.CaptureKey());
                    else log.AppendLine($"Unknown command '{part}'");
                }
                log.Insert(0, $"OK '{cmd}' in {(DateTime.Now - t0).TotalSeconds:0.0}s\n");
            }
            catch (Exception e)
            {
                log.Insert(0, $"FAILED '{cmd}': {e}\n");
                EditorUtility.ClearProgressBar();
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                File.WriteAllText(ResultPath, log.ToString());
            }
        }

        /// <summary>Automated playtest (virtual keyboard walkthrough). Report: Temp/MedinaPlaytest/report.txt</summary>
        [MenuItem("Tools/Portes de Tunisie/Run Automated Playtest", priority = 21)]
        public static void StartPlaytest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            ChallengeTestTools.UseEphemeralSave(); // Phase 1: tests start from a fresh in-memory save
            SessionState.SetBool(PortesDeTunisie.DevTools.MedinaPlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Aller-retour Médina ⇄ Sidi Bou Saïd (portes, arrivées, progression). Rapport : Screenshots/AllerRetour/report.txt.</summary>
        public static void StartRoundTripPlaytest(bool video)
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            ChallengeTestTools.UseEphemeralSave();
            SessionState.SetBool(PortesDeTunisie.DevTools.RoundTripPlaytestDriver.VideoFlag, video);
            SessionState.SetBool(PortesDeTunisie.DevTools.RoundTripPlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Banc d'essai du déplacement (rue de Sidi Bou). Rapport : Screenshots/Deplacement/report.md ; avec vidéo :
        /// images dans Screenshots/Deplacement/frames_*.</summary>
        [MenuItem("Tools/Portes de Tunisie/Tester le déplacement du personnage", priority = 23)]
        public static void StartMovementPlaytestMenu() => StartMovementPlaytest(false);

        public static void StartMovementPlaytest(bool video)
        {
            const string scene = "Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity";
            if (EditorSceneManager.GetActiveScene().path != scene) EditorSceneManager.OpenScene(scene);
            ChallengeTestTools.UseEphemeralSave();
            SessionState.SetBool(PortesDeTunisie.DevTools.MovementPlaytestDriver.VideoFlag, video);
            SessionState.SetBool(PortesDeTunisie.DevTools.MovementPlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Automated test of the Zitouna prayer hall (enter, walk, discovery, exit). Report: Temp/ZitounaHallPlaytest/report.txt</summary>
        [MenuItem("Tools/Portes de Tunisie/Test Zitouna Prayer Hall", priority = 22)]
        public static void StartZitounaHallTest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            ChallengeTestTools.UseEphemeralSave(); // Phase 1: tests start from a fresh in-memory save
            SessionState.SetBool(PortesDeTunisie.DevTools.ZitounaHallPlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Milestone 6: Route A (souk) and Route B (mosque) walked by the Bey with manual-style controls. Report: Temp/AccessibilityTest/report.md</summary>
        [MenuItem("Tools/Portes de Tunisie/Test Accessibility Routes (souk, mosque)", priority = 24)]
        public static void StartAccessibilityTest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            ChallengeTestTools.UseEphemeralSave(); // Phase 1: tests start from a fresh in-memory save
            SessionState.SetBool(PortesDeTunisie.DevTools.AccessibilityRouteDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Scene budget summary: renderers, triangles, unique meshes/materials, lights.</summary>
        public static string SceneStats()
        {
            var rs = UnityEngine.Object.FindObjectsByType<MeshRenderer>();
            long tris = 0; var meshes = new System.Collections.Generic.HashSet<Mesh>(); var mats = new System.Collections.Generic.HashSet<Material>();
            int subs = 0;
            foreach (var r in rs)
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var m = mf.sharedMesh; meshes.Add(m);
                for (int i = 0; i < m.subMeshCount; i++) tris += m.GetIndexCount(i) / 3;
                subs += m.subMeshCount;
                foreach (var mt in r.sharedMaterials) if (mt != null) mats.Add(mt);
            }
            var lights = UnityEngine.Object.FindObjectsByType<Light>();
            int shadowed = lights.Count(l => l.shadows != LightShadows.None);
            return $"Renderers: {rs.Length}, sub-mesh draws (pre-batching): {subs}, triangles: {tris:N0}, unique meshes: {meshes.Count}, materials: {mats.Count}, lights: {lights.Length} ({shadowed} with shadows)";
        }

        [MenuItem("Tools/Portes de Tunisie/Capture Review Shots", priority = 20)]
        public static void CaptureShots()
        {
            Directory.CreateDirectory(CaptureFolder);
            foreach (var f in Directory.GetFiles(CaptureFolder, "*.png")) File.Delete(f);
            var shots = UnityEngine.Object.FindObjectsByType<CinemachineCamera>().OrderBy(c => c.name).ToList();
            foreach (var s in shots)
                Render(s.name, s.transform.position, s.transform.rotation, s.Lens.FieldOfView);
            // overview from above for layout checks
            Render("ZZ_Overview", new Vector3(14f, 34f, 18f), Quaternion.Euler(62f, -90f, 0f), 60f);
            Debug.Log($"[Medina] Captured {shots.Count + 1} shots to {CaptureFolder}");
        }

        static void Render(string name, Vector3 pos, Quaternion rot, float fov, int w = 1600, int h = 900)
        {
            var go = new GameObject("_CaptureCam") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = go.AddComponent<Camera>();
                go.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 250f;
                if (!go.TryGetComponent(out UniversalAdditionalCameraData data)) data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(CaptureFolder, name + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}

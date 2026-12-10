using System;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using PortesDeTunisie.EditorTools;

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
        public static string Phase = "Phase2_Blockout6Zones";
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
                    else if (part == "bambalounicapture") log.AppendLine(CapturerBambalouni());
                    else if (part == "bambalouni") { TexturesSB.Bambalouni(); MateriauxSB.Bambalouni(); AssetDatabase.SaveAssets(); log.AppendLine("Bambalouni : texture T_SB_Bambalouni et matériau M_SB_Pate régénérés"); log.Append(VendeursSB.RedresserNormalesBambalouni()); }
                    else if (part == "build") { SidiBouBlockoutBuilder.Construire(); log.AppendLine(SidiBouBlockoutBuilder.DernierRapport); }
                    else if (part == "open") EditorSceneManager.OpenScene(SidiBouBlockoutBuilder.ScenePath);
                    else if (part == "capture") log.AppendLine(Capturer());
                    else if (part == "nav") log.AppendLine(SidiBouBlockoutBuilder.VerifierNavMesh());
                    else if (part == "stats") log.AppendLine(Statistiques());
                    else if (part == "navtest") { LancerParcours(); log.AppendLine("Parcours lancé : rapport dans Temp/SidiBouParcours/report.txt"); }
                    else if (part.StartsWith("phase ")) Phase = part.Substring(6).Trim();
                    // la rue des artisans (tranche finie)
                    else if (part == "rue") { SidiBouRueBuilder.Construire(false); log.AppendLine(SidiBouRueBuilder.DernierRapport); }
                    else if (part == "ruetextures") { SidiBouRueBuilder.Construire(true); log.AppendLine(SidiBouRueBuilder.DernierRapport); }
                    else if (part == "rueopen") EditorSceneManager.OpenScene(SidiBouRueBuilder.ScenePath);
                    else if (part == "ruecapture") log.AppendLine(SidiBouRueBuilder.CapturerQC(Phase));
                    else if (part == "ruenav") log.AppendLine(SidiBouRueBuilder.VerifierNavMesh());
                    else if (part == "ruestats") log.AppendLine(SidiBouRueBuilder.Statistiques());
                    else if (part == "planchevue") { log.AppendLine(SidiBouRueBuilder.InstallerPlancheVue()); log.AppendLine(SidiBouRueBuilder.InstallerPorteDuDesert()); }
                    else if (part == "portedeserttest")
                    {
                        if (EditorSceneManager.GetActiveScene().path != SidiBouRueBuilder.ScenePath) EditorSceneManager.OpenScene(SidiBouRueBuilder.ScenePath);
                        ChallengeTestTools.UseEphemeralSave();
                        SessionState.SetBool(PortesDeTunisie.SidiBou.DevTools.PorteDesertPlaytest.Flag, true);
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Partie lancée : rapport dans Screenshots/PorteDesert/report.txt");
                    }
                    else if (part == "lanterne" || part == "lanternevideo")
                    {
                        if (EditorSceneManager.GetActiveScene().path != SidiBouRueBuilder.ScenePath) EditorSceneManager.OpenScene(SidiBouRueBuilder.ScenePath);
                        ChallengeTestTools.UseEphemeralSave();
                        SessionState.SetBool(PortesDeTunisie.SidiBou.DevTools.LanternePlaytest.VideoFlag, part == "lanternevideo");
                        SessionState.SetBool(PortesDeTunisie.SidiBou.DevTools.LanternePlaytest.Flag, true);
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Test de la lanterne lancé : rapport dans Screenshots/Lanterne/report.txt");
                    }
                    else if (part == "ruetest") { SidiBouRueBuilder.LancerTest(Phase); log.AppendLine("Test lancé : rapport dans Temp/SidiBouParcours/report.txt"); }
                    else log.AppendLine($"Commande inconnue '{part}'");
                }
                log.Insert(0, $"OK '{cmd}' en {(DateTime.Now - t0).TotalSeconds:0.0}s\n");
            }
            catch (Exception e) { log.Insert(0, $"ÉCHEC '{cmd}' : {e}\n"); EditorUtility.ClearProgressBar(); }
            finally { Application.logMessageReceived -= SurLog; File.WriteAllText(Resultat, log.ToString()); }
        }

        /// <summary>Test en mode Play : le personnage parcourt les six zones (rapport : Temp/SidiBouParcours/report.txt).</summary>
        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Tester le parcours des 6 zones (mode Play)", priority = 42)]
        public static void LancerParcours()
        {
            if (EditorSceneManager.GetActiveScene().path != SidiBouBlockoutBuilder.ScenePath) EditorSceneManager.OpenScene(SidiBouBlockoutBuilder.ScenePath);
            var rapport = Path.Combine(Racine, "Temp", "SidiBouParcours", "report.txt");
            if (File.Exists(rapport)) File.Delete(rapport);
            PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave(); // sauvegarde vierge, et le test tourne sans le focus
            SessionState.SetString(PortesDeTunisie.SidiBou.DevTools.SidiBouParcoursTest.FlagCaptures, Phase);
            SessionState.SetBool(PortesDeTunisie.SidiBou.DevTools.SidiBouParcoursTest.Flag, true);
            EditorApplication.EnterPlaymode();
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

        /// <summary>Gros plan des bambalouni de l'étal (teinte « juste frit » des beignets servis, comme en jeu) :
        /// Screenshots/SidiBou/Bambalouni.</summary>
        static string CapturerBambalouni()
        {
            var scene = EditorSceneManager.OpenScene("Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity", OpenSceneMode.Single);
            var fr = UnityEngine.Object.FindFirstObjectByType<PortesDeTunisie.SidiBou.FriturierBambalouni>();
            var boutique = GameObject.Find("Boutique_Bambalouni");
            if (boutique == null) return "Boutique_Bambalouni introuvable";
            // le modèle de l'étal est masqué dans la scène (le friturier le remplace en jeu) : on l'affiche le temps de la photo
            if (fr && fr.modele) fr.modele.SetActive(true);
            Vector3 p0 = fr && fr.modele ? fr.modele.transform.position : Vector3.zero;
            if (fr && fr.modele && fr.placesPlateau != null && fr.placesPlateau.Length > 0 && fr.placesPlateau[0])
                fr.modele.transform.position = fr.placesPlateau[0].position;
            var pates = boutique.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "Pate").ToList();
            foreach (var r in pates) for (var t = r.transform; t != null; t = t.parent) t.gameObject.SetActive(true);
            if (pates.Count == 0) return "aucun bambalouni visible dans la scène (ils sont créés en jeu)";
            var mpb = new MaterialPropertyBlock();
            Color col = fr ? Color.Lerp(fr.doree, fr.brune, (0.93f - 0.85f) / 0.3f) : Color.white;
            if (fr && fr.modele) PortesDeTunisie.SidiBou.FriturierBambalouni.EclairageMobile(fr.modele);
            foreach (var r in pates) { r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", col); r.SetPropertyBlock(mpb); }
            var b = pates[0].bounds; foreach (var r in pates) b.Encapsulate(r.bounds);
            string dossier = Path.Combine(Racine, "Screenshots", "SidiBou", "Bambalouni"); Directory.CreateDirectory(dossier);
            var sb = new StringBuilder($"{pates.Count} beignets, teinte {col}\n");
            Vector3 c = pates[0].bounds.center;
            foreach (var (nom, dir, dist) in new[] { ("gros_plan", new Vector3(0.35f, 0.7f, -0.6f), 0.32f), ("etal", new Vector3(0.4f, 0.5f, -0.75f), Mathf.Max(0.8f, b.extents.magnitude * 2.2f)) })
            {
                Vector3 cible = nom == "etal" ? b.center : c;
                Vector3 pos = cible + dir.normalized * dist;
                string f = Path.Combine(dossier, nom + ".png");
                SidiBouRueBuilder.Rendre(f, pos, Quaternion.LookRotation(cible - pos), 40f, 1400, 1000);
                sb.AppendLine(f);
            }
            foreach (var r in pates) r.SetPropertyBlock(null);
            if (fr && fr.modele) fr.modele.transform.position = p0;
            EditorSceneManager.OpenScene(scene.path);
            return sb.ToString();
        }
    }
}

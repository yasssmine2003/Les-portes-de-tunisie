using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Outils de revue du Sahara, pilotables sans focaliser l'éditeur : écrire des commandes (séparées par ;) dans
    /// Temp/sahara_trigger.txt — « sahara » (construire), « saharasons » (construire et régénérer les sons),
    /// « open », « capture », « carte », « stats », « test » (parcours en mode Play), « phase NOM ».
    /// Résultat dans Temp/sahara_result.txt, captures dans Screenshots/Sahara/&lt;phase&gt;/.
    /// </summary>
    [InitializeOnLoad]
    public static class SaharaReviewTools
    {
        static readonly string Racine = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        static string Declencheur => Path.Combine(Racine, "Temp", "sahara_trigger.txt");
        static string Resultat => Path.Combine(Racine, "Temp", "sahara_result.txt");
        public static string Phase = "Revue";
        static double _prochain;

        static SaharaReviewTools() => EditorApplication.update += Sonder;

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

        static void Ouvrir()
        {
            if (EditorSceneManager.GetActiveScene().path != SaharaBuilder.ScenePath) EditorSceneManager.OpenScene(SaharaBuilder.ScenePath);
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
                    else if (part == "sahara") { SaharaBuilder.Construire(false); log.AppendLine(SaharaBuilder.DernierRapport); }
                    else if (part == "saharasons") { SaharaBuilder.Construire(true); log.AppendLine(SaharaBuilder.DernierRapport); }
                    else if (part == "open") Ouvrir();
                    else if (part == "majcarte") log.AppendLine(SaharaBuilder.MettreAJourCarte());
                    else if (part == "dromadaires") log.AppendLine(SaharaBuilder.InstallerDromadaires());
                    else if (part == "ouverture")
                        log.AppendLine(PortesDeTunisie.EditorTools.OuvertureBuilder.Construire());
                    else if (part == "ouverturetest" || part == "ouverturepasser")
                    {
                        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(PortesDeTunisie.EditorTools.OuvertureBuilder.ScenePath);
                        PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
                        UnityEditor.SessionState.SetBool(PortesDeTunisie.DevTools.OuvertureTest.Flag, true);
                        UnityEditor.SessionState.SetBool(PortesDeTunisie.DevTools.OuvertureTest.FlagPasser, part == "ouverturepasser");
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Play Mode : test de l'ouverture lancé");
                    }
                    else if (part == "plans")
                    {
                        PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
                        UnityEditor.SessionState.SetBool(PortesDeTunisie.DevTools.OuverturePlansDriver.Flag, true);
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Play Mode : tournage des plans de l'ouverture lancé");
                    }
                    else if (part == "mat")
                    {
                        if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != SaharaBuilder.ScenePath) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SaharaBuilder.ScenePath);
                        PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
                        UnityEditor.SessionState.SetBool(PortesDeTunisie.Sahara.DevTools.SaharaMatTest.Flag, true);
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Play Mode : test du mât lancé");
                    }
                    else if (part == "souvenirs")
                    {
                        if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != SaharaBuilder.ScenePath) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SaharaBuilder.ScenePath);
                        PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
                        UnityEditor.SessionState.SetBool(PortesDeTunisie.Sahara.DevTools.SaharaSouvenirsTest.Flag, true);
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Play Mode : test de la mémoire du Sahara lancé");
                    }
                    else if (part == "video")
                    {
                        if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != SaharaBuilder.ScenePath) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SaharaBuilder.ScenePath);
                        PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
                        UnityEditor.SessionState.SetBool(PortesDeTunisie.Sahara.DevTools.SaharaVideoDriver.Flag, true);
                        EditorApplication.EnterPlaymode();
                        log.AppendLine("Play Mode : vidéo du chapitre lancée");
                    }
                    else if (part == "acces") log.AppendLine(SaharaBuilder.AmeliorerAccesMatmata());
                    else if (part == "tresor") log.AppendLine(SaharaBuilder.InstallerTresor());
                    else if (part == "sansarabe") log.AppendLine(SansArabe.Executer());
                    else if (part == "portedesert") { log.AppendLine(PortesDeTunisie.SidiBou.EditorTools.SidiBouRueBuilder.InstallerPorteDuDesert()); log.AppendLine(SaharaBuilder.InstallerArrivee()); }
                    else if (part == "oasis") log.AppendLine(SaharaBuilder.InstallerOasis());
                    else if (part == "ksar") log.AppendLine(SaharaBuilder.InstallerKsar());
                    else if (part == "suivi") log.AppendLine(SaharaBuilder.InstallerSuiviEtDepart());
                    else if (part == "suivitest") { LancerTestSuivi(); log.AppendLine("Test de la caméra lancé : Screenshots/Sahara/<phase>/suivi_report.txt"); }
                    else if (part == "cartetest") { LancerTestCarte(); log.AppendLine("Test de la carte lancé : Screenshots/Sahara/<phase>/carte_report.txt"); }
                    else if (part == "matmata") log.AppendLine(SaharaBuilder.InstallerMatmata());
                    else if (part == "capture") { Ouvrir(); log.AppendLine(SaharaBuilder.CapturerPlans(Phase)); }
                    else if (part == "carte") { Ouvrir(); log.AppendLine(SaharaBuilder.Carte(Phase)); }
                    else if (part == "stats") { Ouvrir(); log.AppendLine(SaharaBuilder.Statistiques()); }
                    else if (part == "test") { LancerTest(); log.AppendLine("Test lancé : rapport dans Screenshots/Sahara/<phase>/report.txt"); }
                    else if (part.StartsWith("phase ")) Phase = part.Substring(6).Trim();
                    else log.AppendLine($"Commande inconnue '{part}'");
                }
                log.Insert(0, $"OK '{cmd}' en {(DateTime.Now - t0).TotalSeconds:0.0}s\n");
            }
            catch (Exception e) { log.Insert(0, $"ÉCHEC '{cmd}' : {e}\n"); EditorUtility.ClearProgressBar(); }
            finally { Application.logMessageReceived -= SurLog; File.WriteAllText(Resultat, log.ToString()); }
        }

        [MenuItem("Tools/Portes de Tunisie/Sahara/Tester le parcours (mode Play)", priority = 52)]
        public static void LancerTestSuivi()
        {
            Ouvrir();
            PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
            SessionState.SetString(PortesDeTunisie.Sahara.DevTools.SaharaParcoursTest.FlagDossier, Phase);
            SessionState.SetBool(PortesDeTunisie.Sahara.DevTools.SaharaSuiviTest.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        public static void LancerTestCarte()
        {
            Ouvrir();
            PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
            SessionState.SetString(PortesDeTunisie.Sahara.DevTools.SaharaParcoursTest.FlagDossier, Phase);
            SessionState.SetBool(PortesDeTunisie.Sahara.DevTools.SaharaCarteTest.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        public static void LancerTest()
        {
            Ouvrir();
            PortesDeTunisie.EditorTools.ChallengeTestTools.UseEphemeralSave();
            SessionState.SetString(PortesDeTunisie.Sahara.DevTools.SaharaParcoursTest.FlagDossier, Phase);
            SessionState.SetBool(PortesDeTunisie.Sahara.DevTools.SaharaParcoursTest.Flag, true);
            EditorApplication.EnterPlaymode();
        }
    }
}

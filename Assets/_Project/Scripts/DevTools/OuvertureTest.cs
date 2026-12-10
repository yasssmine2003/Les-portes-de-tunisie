#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.DevTools
{
    /// <summary>Test de l'ouverture (sauvegarde vierge) : captures aux moments clés, arrivée dans la médina, contrôles rendus.
    /// Rapport et captures : Screenshots/OuvertureTest. Variante « passer » : [Échap] simulé à 30 s.</summary>
    public class OuvertureTest : MonoBehaviour
    {
        public const string Flag = "OuvertureTest", FlagPasser = "OuvertureTest.Passer";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "OuvertureTest"));
        int _ok, _ko; bool _passer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~OuvertureTest"); DontDestroyOnLoad(go);
            var t = go.AddComponent<OuvertureTest>();
            t._passer = UnityEditor.SessionState.GetBool(FlagPasser, false); UnityEditor.SessionState.SetBool(FlagPasser, false);
        }

        void Log(string s) => File.AppendAllText(Path.Combine(Dir, "rapport.txt"), s + "\n");
        void Check(bool c, string s) { if (c) _ok++; else _ko++; Log((c ? "PASS  " : "FAIL  ") + s); }
        IEnumerator Capture(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png")); yield return null; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            if (!_passer) foreach (var f in Directory.GetFiles(Dir)) File.Delete(f);
            var o = FindAnyObjectByType<OuvertureCinematique>();
            Check(o != null && SceneManager.GetActiveScene().name == "Ouverture", "La partie démarre sur l'ouverture");
            if (o == null) { UnityEditor.EditorApplication.isPlaying = false; yield break; }
            float t0 = Time.time;
            float[] temps = _passer ? new[] { 12f } : new[] { 7f, 17f, 22f, 31f, 44f, 61f, 75f, 88f, 96f, 113f, 116f, 121f };
            foreach (var t in temps)
            {
                while (Time.time - t0 < t) yield return null;
                yield return Capture((_passer ? "passer_" : "") + $"t{t:000}");
            }
            if (_passer) { Log("[Échap] simulé"); o.SendMessage("PasserTest"); }
            float tm = Time.time;
            while (SceneManager.GetActiveScene().name != "Medina_01_MainStreet" && Time.time - tm < 60f) yield return null;
            Check(SceneManager.GetActiveScene().name == "Medina_01_MainStreet", $"Arrivée dans la médina ({Time.time - t0:0} s après le début)");
            Check(SaveSystem.Data.cinematicsSeen.Contains(OuvertureCinematique.Vue), "Ouverture consignée comme vue (pas rejouée)");
            for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null;
            yield return Capture((_passer ? "passer_" : "") + "medina_1");
            Check(GameState.GameplayLocked, "Pendant l'arrivée, le voyageur attend");
            float ta = Time.time;
            while ((OuvertureArrivee.Playing || SceneLoader.Loading) && Time.time - ta < 20f) yield return null;
            for (float t = 0; t < 0.5f; t += Time.deltaTime) yield return null;
            yield return Capture((_passer ? "passer_" : "") + "medina_2");
            Check(!GameState.GameplayLocked, "Le voyageur reprend la main");
            var m = FindAnyObjectByType<PlayerMotor>();
            Check(m != null && CameraDirector.Instance != null && CameraDirector.Instance.ActiveCamera != null, "Caméra de jeu active");
            Log($"\nRÉSULTAT : {_ok} PASS, {_ko} FAIL");
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

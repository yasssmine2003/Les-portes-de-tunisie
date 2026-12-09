#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace PortesDeTunisie.Sahara.DevTools
{
    /// <summary>Test du lever du drapeau au sommet du Grand Erg (sauvegarde vierge en mémoire). Rapport et captures : Screenshots/SaharaMat.</summary>
    public class SaharaMatTest : MonoBehaviour
    {
        public const string Flag = "SaharaMatTest";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "SaharaMat"));
        int _ok, _ko;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~SaharaMatTest"); DontDestroyOnLoad(go);
            go.AddComponent<SaharaMatTest>();
        }

        void Log(string s) => File.AppendAllText(Path.Combine(Dir, "rapport.txt"), s + "\n");
        void Check(bool c, string s) { if (c) _ok++; else _ko++; Log((c ? "PASS  " : "FAIL  ") + s); }
        IEnumerator Capture(string nom) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, nom + ".png")); yield return null; }
        IEnumerator Attendre(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        void Teleporter(Transform p)
        {
            var m = FindAnyObjectByType<PlayerMotor>(); var cc = m.GetComponent<CharacterController>();
            cc.enabled = false; m.transform.SetPositionAndRotation(p.position + Vector3.up * 0.05f, p.rotation); cc.enabled = true; Physics.SyncTransforms(); m.ResetMotion();
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir)) File.Delete(f);
            yield return Attendre(3f);
            var chasse = ChasseAuTresor.Instance; var ci = chasse.cinematique; var mat = ci.interactionMat;
            Teleporter(ci.poseHisser);
            yield return Attendre(1f);
            Check(!mat.CanInteract(null), "Avant le coffre : le mât refuse l'interaction");
            for (int i = 1; i <= 4; i++) SaveSystem.AddUnique(SaveSystem.Data.flags, ChasseAuTresor.DrapeauIndice + i);
            chasse.TresorDecouvert(); ci.EtatFinal();
            Check(SaveSystem.HasItem(ChasseAuTresor.ObjetDrapeau), "Drapeau recueilli : objet précieux sauvegardé");
            Check(chasse.ObjectifActuel.StartsWith("Le dernier hommage"), "Objectif : " + chasse.ObjectifActuel);
            Check(!ci.drapeau.gameObject.activeSelf, "Le drapeau n'est plus dans le coffre (porté par le voyageur)");
            Check(mat.CanInteract(null), "Le mât propose « " + mat.PromptText + " »");
            yield return Capture("0_mat_avant");
            mat.Interact(null);
            Check(!mat.enabled, "Interaction désactivée dès le lancement");
            mat.Interact(null); ci.Hisser();   // second déclenchement : ignoré
            float t0 = Time.time; bool hymne = false; float tHymne = -1, yHymne = 0;
            float[] caps = { 2.5f, 7f, 11f, 15.5f, 20f, 30f, 45f };
            int c = 0;
            while (CinematiqueTresor.EnCours && Time.time - t0 < 90f)
            {
                if (!hymne && ci.voixHymne.isPlaying) { hymne = true; tHymne = Time.time - t0; yHymne = ci.drapeauHampe.localPosition.y; }
                if (c < caps.Length && Time.time - t0 >= caps[c]) { yield return Capture($"{c + 1}_t{caps[c]:0}"); c++; }
                yield return null;
            }
            Log($"séquence : {Time.time - t0:0.0} s ; hymne lancé à {tHymne:0.0} s (chariot y={yHymne:0.00}/{ci.chariotHaut:0.00})");
            Check(hymne && yHymne >= ci.chariotHaut - 0.01f, "Hymne lancé quand le drapeau atteint le haut du mât");
            Check(SaveSystem.Data.flags.Contains(ChasseAuTresor.DrapeauHisse), "Lever consigné (sauvegarde)");
            Check(!GameState.GameplayLocked, "Le voyageur a repris la main");
            Check(Time.time - t0 - tHymne >= ci.hymne.length - 0.5f || ci.voixHymne.isPlaying, $"Hymne non coupé : joué {Time.time - t0 - tHymne:0.0} s sur {ci.hymne.length:0.0} s");
            Check(chasse.ObjectifActuel.StartsWith("Le drapeau flotte"), "Objectif final : " + chasse.ObjectifActuel);
            yield return Capture("9_apres");
            Log($"\nRÉSULTAT : {_ok} PASS, {_ko} FAIL");
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

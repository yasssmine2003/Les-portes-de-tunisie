#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.Sahara.DevTools
{
    /// <summary>
    /// Test rapide de la mémoire du Sahara (éditeur, sauvegarde vierge en mémoire) : aucun souvenir au départ, déblocage
    /// progressif sur le terrain (erg, maison, dromadaire, ksar, oasis, sommet), puis par la chasse (signes, trésor),
    /// carnet (onglet Souvenirs) et jauge, et persistance après rechargement de la scène. Rapport et captures : Screenshots/SaharaSouvenirs.
    /// </summary>
    public class SaharaSouvenirsTest : MonoBehaviour
    {
        public const string Flag = "SaharaSouvenirsTest";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "SaharaSouvenirs"));
        int _ok, _ko;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~SaharaSouvenirsTest"); DontDestroyOnLoad(go);
            go.AddComponent<SaharaSouvenirsTest>();
        }

        void Log(string s) => File.AppendAllText(Path.Combine(Dir, "rapport.txt"), s + "\n");
        void Check(bool c, string s) { if (c) _ok++; else _ko++; Log((c ? "PASS  " : "FAIL  ") + s); }
        IEnumerator Capture(string nom) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(Dir, nom + ".png")); yield return null; }

        static int Souvenirs() => DiscoveryJournal.Instance == null ? -1 : DiscoveryJournal.Instance.Entries.Count(e => e.category == "Souvenir du Sahara");

        void Teleporter(Vector3 p)
        {
            var m = FindAnyObjectByType<PlayerMotor>(); var cc = m.GetComponent<CharacterController>();
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 80f).OrderBy(h => h.distance))
                if (h.collider.GetComponentInParent<PlayerMotor>() == null && !h.collider.isTrigger) { p.y = h.point.y + 0.05f; break; }
            cc.enabled = false; m.transform.position = p; cc.enabled = true; Physics.SyncTransforms(); m.ResetMotion();
        }

        IEnumerator Attendre(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        IEnumerator Etape(string quoi, Vector3 ou, int attendu)
        {
            Teleporter(ou);
            float t = 0; while (t < 4f && Souvenirs() < attendu) { t += Time.unscaledDeltaTime; yield return null; }
            Check(Souvenirs() == attendu, $"{quoi} : {Souvenirs()} souvenir(s)");
            yield return Attendre(0.6f);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir)) File.Delete(f);
            yield return Attendre(3f);
            var reg = JournalRegion.Instance;
            Check(reg != null && FindAnyObjectByType<SaharaSouvenirs>() != null, "Carnet du Sahara et collection de souvenirs présents");
            Check(Souvenirs() == 0, $"Aucun souvenir au départ ({Souvenirs()})");
            var g = MemoryGaugeView.Instance;
            var label = g != null ? g.GetComponentsInChildren<UnityEngine.UI.Text>(true).FirstOrDefault(x => x.name == "Label") : null;
            Check(label != null && label.text == "MÉMOIRE DU SAHARA", $"Jauge : « {(label != null ? label.text : "?")} »");
            yield return Capture("1_depart");

            var p0 = FindAnyObjectByType<PlayerMotor>().transform.position;
            yield return Etape("Erg (70 m du départ, en plein désert)", p0 + new Vector3(-70f, 0, 20f), 1);
            yield return Etape("Maison troglodyte", new Vector3(485f, 1f, 72f), 2);
            yield return Etape("Ksar", new Vector3(552f, 7f, 8f), 3);
            // à l'oasis, les dromadaires sont tout près : deux souvenirs, l'un après l'autre
            var drom = GameObject.Find("Dromadaires").transform.GetChild(0).position;
            yield return Etape("Oasis et ses dromadaires", drom + new Vector3(4f, 0, 3f), 5);
            yield return Etape("Sommet", new Vector3(440f, 49f, 300f), 6);

            var chasse = ChasseAuTresor.Instance;
            for (int i = 0; i < 4; i++) { DiscoveryJournal.Instance.Add(chasse.indices[i]); yield return Attendre(0.3f); }
            float t = 0; while (t < 4f && Souvenirs() < 8) { t += Time.unscaledDeltaTime; yield return null; }
            Check(Souvenirs() == 8, $"Après les quatre signes : {Souvenirs()} souvenirs (premier signe, quête)");
            Check(!DiscoveryJournal.Instance.Entries.Any(e => e.id == "sahara.souvenir.drapeau"), "Le souvenir du drapeau n'est pas encore là");
            chasse.TresorDecouvert();
            t = 0; while (t < 4f && Souvenirs() < 9) { t += Time.unscaledDeltaTime; yield return null; }
            Check(Souvenirs() == 9, $"Après le trésor : {Souvenirs()} souvenirs");
            yield return Attendre(2f);
            yield return Capture("2_jauge_complete");

            var jv = FindAnyObjectByType<JournalView>();
            jv.Open(); jv.SetTab(1); yield return Attendre(1.2f);
            var titres = jv.GetComponentsInChildren<UnityEngine.UI.Text>(true).Where(x => x.name.StartsWith("Tab_") && x.gameObject.activeSelf).Select(x => x.text).ToArray();
            Check(titres.SequenceEqual(new[] { "Découvertes", "Souvenirs", "Objets précieux" }), "Onglets : " + string.Join(", ", titres));
            yield return Capture("3_carnet_souvenirs");
            jv.SetTab(0); yield return Attendre(0.8f);
            yield return Capture("4_carnet_decouvertes");
            jv.Close(); yield return Attendre(0.8f);

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield return Attendre(4f);
            Check(Souvenirs() == 9, $"Après rechargement : {Souvenirs()} souvenirs (sans doublon : {DiscoveryJournal.Instance.Entries.Count(e => e.category == "Souvenir du Sahara")} entrées)");
            Log($"\n{_ok} PASS, {_ko} FAIL");
            File.WriteAllText(Path.Combine(Dir, "done.txt"), "ok");
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

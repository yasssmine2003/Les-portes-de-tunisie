#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.SidiBou.DevTools
{
    /// <summary>
    /// Partie jouée (clavier virtuel, sauvegarde vierge en mémoire) : porte de la crique sans clé, planche des poinçons résolue,
    /// clé du désert reçue, porte ouverte, voyage jusqu'au Sahara, arrivée et reprise du contrôle.
    /// Rapport et captures : Screenshots/PorteDesert.
    /// </summary>
    public class PorteDesertPlaytest : MonoBehaviour
    {
        public const string Flag = "PorteDesertPlaytest";
        const string Sahara = "Sahara_GrandErg_Douz";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "PorteDesert"));
        readonly StringBuilder _log = new();
        Keyboard _kb; int _pass, _fail;
        PlayerInteractor _pi; NailBoardChallenge _nb; TravelDoor _door; ChallengeStation _st;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~PorteDesertPlaytest"); DontDestroyOnLoad(go); go.AddComponent<PorteDesertPlaytest>();
        }

        void Line(string l) { _log.AppendLine(l); File.AppendAllText(Path.Combine(Dir, "progress.txt"), l + "\n"); }
        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; Line($"{(ok ? "PASS" : "FAIL")}  {what}"); }
        void Application_log(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error) Line("      [" + t + "] " + m); }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir)) File.Delete(f);
            _kb = InputSystem.AddDevice<Keyboard>("PorteDesertKeyboard");
            Application.logMessageReceived += Application_log;
            yield return Wait(2.5f);
            var body = Run();
            while (true)
            {
                object cur;
                try { if (!body.MoveNext()) break; cur = body.Current; }
                catch (System.Exception e) { Check(false, "Exception : " + e); break; }
                yield return cur;
            }
            Application.logMessageReceived -= Application_log;
            _log.Insert(0, $"Porte du désert (Sidi Bou → Sahara) : {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }

        IEnumerator Run()
        {
            Line("== 0. Mise en place");
            _pi = FindAnyObjectByType<PlayerInteractor>();
            _nb = FindAnyObjectByType<NailBoardChallenge>();
            _door = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => d.destinationScene == Sahara);
            _st = _nb != null ? FindObjectsByType<ChallengeStation>(FindObjectsSortMode.None).FirstOrDefault(s => s.runner == _nb) : null;
            var cm = ChallengeManager.Instance;
            Check(_st != null, "Station de la planche trouvée");
            if (_st == null) yield break;
            Check(_pi != null && _nb != null && _door != null && cm != null, $"Voyageur, planche, porte du désert, gestionnaire : {_pi != null} {_nb != null} {_door != null} {cm != null}");
            if (_pi == null || _nb == null || _door == null || cm == null) yield break;
            var cle = _door.requiredKey;
            Check(cle != null && _nb.reward == cle, $"La planche remet la clé de la porte ({cle?.id})");
            Check(!cle.Owned, "Sauvegarde vierge : pas de clé");
            if (!string.IsNullOrEmpty(_nb.data.requiredFlag)) cm.SetFlag(_nb.data.requiredFlag);   // les défis précédents (lanterne) supposés faits
            yield return Wait(0.5f);
            Line($"      défi {_nb.data.id} : {cm.State(_nb.data)}");

            Line("\n== 1. La porte sans la clé");
            yield return DevantLaPorte();
            Check(_pi.Focus == _door, $"Invite : « {(_pi.Focus != null ? _pi.Focus.PromptText : "aucune")} »");
            yield return Shot("1_porte_close_invite");
            yield return Tap(Key.E);
            yield return Wait(1.4f);
            Check(TravelDoor.LastLockedMessage != null && TravelDoor.LastLockedMessage.Contains("clé"), $"Message : {TravelDoor.LastLockedMessage}");
            Check(!SceneLoader.Loading && SceneManager.GetActiveScene().name != Sahara, "La porte reste close, pas de voyage");
            yield return Shot("2_porte_close_message");
            yield return Wait(3f);

            Line("\n== 2. La planche des poinçons");
            yield return DevantLaPlanche();
            Check(_pi.Focus == _st, $"Invite de la planche : « {(_pi.Focus != null ? _pi.Focus.PromptText : "aucune")} »");
            yield return Tap(Key.E);
            // les répliques d'introduction défilent avec E jusqu'au gros plan de la planche
            for (float t0 = Time.time; Time.time - t0 < 45f && !_nb.IsRunning;) { yield return Wait(1.1f); if (!_nb.IsRunning) yield return Tap(Key.E); }
            Check(_nb.IsRunning, "Le défi est lancé");
            yield return Wait(1f);
            yield return Shot("3_planche");
            // un mauvais ordre d'abord, puis le bon (feuille, croissant, vague, étoile)
            _nb.Set(0, 1); _nb.Set(1, 0); _nb.Set(2, 2); _nb.Set(3, 3);
            yield return Wait(0.6f); _nb.Strike(); yield return Wait(3.5f);
            Check(!cle.Owned && cm.State(_nb.data) != ChallengeState.Completed, "Mauvais ordre : pas de clé");
            for (int i = 0; i < 4; i++) _nb.Set(i, i);
            yield return Wait(0.8f);
            yield return Shot("4_planche_ordre");
            _nb.Strike();
            for (float t = 0; t < 10f && !cle.Owned; t += Time.deltaTime) yield return null;
            yield return Wait(1.2f);
            yield return Shot("5_planche_reussie");
            for (float t0 = Time.time; Time.time - t0 < 45f && (cm.Active != null || GameState.GameplayLocked || _nb.IsRunning);) { yield return Wait(1.1f); yield return Tap(Key.E); }
            Check(cle.Owned && SaveSystem.Data.items.Count(i => i == cle.id) == 1, $"Clé du désert en besace, une seule fois ({SaveSystem.Data.items.Count(i => i == cle.id)})");
            Check(cm.State(_nb.data) == ChallengeState.Completed, $"Défi réussi : {cm.State(_nb.data)}");
            Check(!GameState.GameplayLocked, "Le voyageur a repris la main");

            Line("\n== 3. La porte avec la clé");
            yield return DevantLaPorte();
            Check(_pi.Focus == _door && _door.PromptText == _door.promptWithKey, $"Invite : « {(_pi.Focus != null ? _pi.Focus.PromptText : "aucune")} »");
            yield return Shot("6_porte_invite_cle");
            yield return Tap(Key.E);
            yield return Wait(0.3f);
            Check(TravelDoor.Busy, "L'ouverture commence");
            yield return Tap(Key.E);   // un second appui ne relance rien
            yield return Wait(1.0f); yield return Shot("7_ouverture_a");
            Check(_door.removeOnOpen.All(g => g == null || !g.activeSelf), "La barre et le cadenas sont ôtés");
            yield return Wait(1.3f); yield return Shot("7_ouverture_b");
            yield return Wait(1.3f); yield return Shot("7_ouverture_c");
            Check(SaveSystem.HasFlag(_door.crossedFlag), "Passage enregistré avant le voyage");

            Line("\n== 4. Le Sahara");
            for (float t = 0; t < 40f && (SceneLoader.Loading || SceneManager.GetActiveScene().name != Sahara); t += Time.unscaledDeltaTime) yield return null;
            Check(SceneManager.GetActiveScene().name == Sahara, $"Scène : {SceneManager.GetActiveScene().name}");
            yield return Wait(0.6f);
            yield return Shot("8_arrivee");
            for (float t = 0; t < 12f && ArrivalPoint.Playing; t += Time.deltaTime) yield return null;
            yield return Wait(1.5f);
            var ap = FindObjectsByType<ArrivalPoint>(FindObjectsSortMode.None).FirstOrDefault(a => a.arrivalId == "sahara.arrivee");
            var motor = FindAnyObjectByType<PlayerMotor>();
            Check(ap != null && motor != null, "Point d'arrivée et voyageur présents");
            if (ap == null || motor == null) yield break;
            float d = Vector3.Distance(motor.transform.position, ap.firstSteps.position);
            Check(d < 2f, $"Voyageur posé à l'arrivée : {motor.transform.position} (à {d:0.0} m des premiers pas)");
            bool sol = Physics.Raycast(motor.transform.position + Vector3.up * 1f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore);
            Check(sol && Mathf.Abs(h.point.y - motor.transform.position.y) < 0.4f, $"Au sol ({(sol ? h.point.y.ToString("0.00") : "rien")} / {motor.transform.position.y:0.00})");
            Check(!GameState.GameplayLocked, "Contrôle rendu");
            Check(SaveSystem.HasFlag("chapitre.sahara.debut") && cle.Owned && SaveSystem.HasFlag(_door.crossedFlag), "Chapitre III ouvert, clé et passage conservés");
            yield return Shot("9_sahara_controle");
            var cam = Camera.main;
            var vp = cam != null ? cam.WorldToViewportPoint(motor.transform.position + Vector3.up) : Vector3.zero;
            Check(cam != null && vp.z > 0 && vp.x > 0.1f && vp.x < 0.9f && vp.y > 0.1f && vp.y < 0.9f, $"La caméra voit le voyageur ({vp})");
            var p0 = motor.transform.position;
            InputSystem.QueueStateEvent(_kb, new KeyboardState(Key.W));
            yield return Wait(1.5f);
            InputSystem.QueueStateEvent(_kb, new KeyboardState());
            yield return Wait(0.5f);
            float m = Vector3.Distance(p0, motor.transform.position);
            Check(m > 1f, $"Il marche : {m:0.0} m en 1,5 s");
            yield return Shot("10_sahara_marche");
        }

        IEnumerator DevantLaPorte()
        {
            var sp = _door.standPoint;
            yield return Poser(sp.position - sp.forward * 0.6f, sp.forward);
        }

        IEnumerator DevantLaPlanche()
        {
            var at = _st.InteractionPosition;
            var look = _nb.transform.position - at; look.y = 0;
            yield return Poser(at - look.normalized * 0.15f, look);
        }

        IEnumerator Poser(Vector3 at, Vector3 dir)
        {
            var p = _pi.transform; var cc = p.GetComponent<CharacterController>(); var motor = p.GetComponent<PlayerMotor>();
            at.y = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y + 0.05f : at.y;
            dir.y = 0;
            if (cc) cc.enabled = false;
            p.SetPositionAndRotation(at, Quaternion.LookRotation(dir.normalized));
            if (cc) cc.enabled = true;
            if (motor) motor.FaceTowards(at + dir.normalized * 3f);
            yield return Wait(1.2f);
        }

        IEnumerator Dialogues(float max)
        {
            float t0 = Time.time;
            while (Time.time - t0 < max)
            {
                bool open = DialogueView.Instance != null && DialogueView.Instance.IsOpen;
                if (!open) { yield return Wait(0.3f); if (!(DialogueView.Instance != null && DialogueView.Instance.IsOpen)) yield break; continue; }
                yield return Wait(1.1f); yield return Tap(Key.E);
            }
        }

        IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(key));
            yield return null; yield return null; yield return Wait(0.05f);
            InputSystem.QueueStateEvent(_kb, new KeyboardState());
            yield return Wait(0.35f);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Dir, name + ".jpg"), tex.EncodeToJPG(80));
            Destroy(tex);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
    }
}
#endif

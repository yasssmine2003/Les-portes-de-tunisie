#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Editor-only automated playtest: drives the real input pipeline through a virtual keyboard,
    /// walks the Medina, tests collisions, camera zones, the first door interaction and the journal,
    /// then writes a report and screenshots to Temp/MedinaPlaytest. Started from the editor tools.
    /// </summary>
    public class MedinaPlaytestDriver : MonoBehaviour
    {
        public const string Flag = "MedinaPlaytest";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "MedinaPlaytest"));

        readonly StringBuilder _log = new();
        Keyboard _kb;
        int _pass, _fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~PlaytestDriver").AddComponent<MedinaPlaytestDriver>();
        }

        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; _log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {what}"); }
        void Note(string s) => _log.AppendLine("      " + s);

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f);
            _kb = InputSystem.AddDevice<Keyboard>("PlaytestKeyboard");
            yield return new WaitForSeconds(1.5f);

            var player = FindAnyObjectByType<PlayerMotor>();
            var cc = player ? player.GetComponent<CharacterController>() : null;
            var interactor = player ? player.GetComponent<PlayerInteractor>() : null;
            Check(player != null && cc != null && interactor != null, "Player with CharacterController, PlayerMotor and PlayerInteractor present");
            Check(CameraDirector.Instance != null && CameraDirector.Instance.CurrentZone != null, $"Camera director active, start zone = {Zone()}");
            Check(InputReader.Instance != null && DiscoveryJournal.Instance != null && InscriptionView.Instance != null, "Input, journal and UI systems present");
            if (player == null) { Finish(); yield break; }
            yield return Shot("01_start");

            // ---- movement
            Vector3 p0 = player.transform.position;
            yield return Hold(Key.W, 2.5f);
            float moved = Vector3.Distance(p0, player.transform.position);
            Check(moved > 3f && moved < 6.5f, $"Walking forward 2.5 s moves the character ({moved:0.00} m, walk speed {player.walkSpeed} m/s)");
            yield return Shot("02_walking");
            yield return new WaitForSeconds(0.8f);
            Check(player.CurrentSpeed < 0.1f, $"Character decelerates and stops when the key is released (speed {player.CurrentSpeed:0.00})");

            // ---- collision with a facade
            Teleport(player, new Vector3(0f, 0.05f, -6.5f), 90f);
            yield return new WaitForSeconds(0.3f);
            yield return Hold(Key.D, 3f);
            float x = player.transform.position.x;
            Check(x < 1.9f, $"Collision: pushing into the right-hand facade for 3 s stops at x = {x:0.00} (wall face at x = 2.0)");
            Teleport(player, new Vector3(0f, 0.05f, -6.5f), 0f);
            yield return new WaitForSeconds(0.3f);

            // ---- camera zones along the street
            var stops = new (Vector3 pos, string expect, string shot)[]
            {
                (new Vector3(0.1f, 0.05f, -3f), "A_Arrival", "03_zone_arrival"),
                (new Vector3(0.6f, 0.05f, 5.5f), "B_PassageExit", "04_zone_passage"),
                (new Vector3(1.0f, 0.05f, 12.5f), "C_SoukFromPassage", "05_zone_souk"),
                (new Vector3(0.9f, 0.05f, 24.5f), "D_SoukFromSabat", "06_zone_souk2"),
                (new Vector3(0.5f, 0.05f, 35.5f), "E_SquareWide", "07_zone_square"),
                (new Vector3(0.2f, 0.05f, 43.2f), "F_TheFirstDoor", "08_zone_door"),
            };
            foreach (var s in stops)
            {
                Teleport(player, s.pos, 0f);
                yield return new WaitForSeconds(2.2f);
                Check(Zone().Contains(s.expect), $"Camera zone at z={s.pos.z:0.0}: {Zone()} (expected {s.expect})");
                Check(Visible(player.transform), "Player visible in the active shot");
                yield return Shot(s.shot);
            }

            // ---- continuous walk across a zone boundary keeps the direction
            Teleport(player, new Vector3(0.9f, 0.05f, 6.2f), 0f);
            yield return new WaitForSeconds(1.5f);
            float zStart = player.transform.position.z;
            // zone B films the player from the souk side, so "up the street" is towards the camera (S)
            yield return Hold(Key.S, 2.6f);
            Check(player.transform.position.z > zStart + 3f, $"Holding S across the B->C camera cut (camera flips 180 deg) keeps walking up the street (z {zStart:0.0} -> {player.transform.position.z:0.0}, zone {Zone()})");

            // ---- the first door
            Teleport(player, new Vector3(0f, 0.05f, 45.2f), 0f);
            yield return new WaitForSeconds(1.6f);
            Check(interactor.Focus != null && interactor.Focus.name == "Discovery_FirstDoor", $"Interaction prompt focus near the door: {(interactor.Focus ? interactor.Focus.name : "none")}");
            yield return Shot("09_prompt");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(2.4f);
            Check(InscriptionView.Instance.IsOpen, "Pressing E opens the inscription card");
            Check(GameState.GameplayLocked, "Gameplay is locked while reading");
            Check(DiscoveryJournal.Instance.Entries.Count == 1, $"Journal contains the discovery ({DiscoveryJournal.Instance.Entries.Count} entry)");
            yield return Shot("10_inscription");
            Vector3 pRead = player.transform.position;
            yield return Hold(Key.W, 0.6f);
            Check(Vector3.Distance(pRead, player.transform.position) < 0.05f, "Character does not move while the card is open");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.8f);
            Check(!InscriptionView.Instance.IsOpen && !GameState.GameplayLocked, "E closes the card and returns to exploration");
            Check(Zone().Contains("F_TheFirstDoor"), $"Camera returned to the exploration shot ({Zone()})");
            yield return Shot("11_after_reading");

            // ---- journal
            yield return Tap(Key.J);
            yield return new WaitForSeconds(0.9f);
            var journal = FindAnyObjectByType<JournalView>();
            Check(journal != null && journal.IsOpen, "J opens the discovery journal");
            yield return Shot("12_journal");
            yield return Tap(Key.J);
            yield return new WaitForSeconds(0.8f);
            Check(journal != null && !journal.IsOpen && !GameState.GameplayLocked, "J closes the journal");

            // ---- second discovery: re-reading does not duplicate
            yield return Tap(Key.E);
            yield return new WaitForSeconds(2.2f);
            Check(DiscoveryJournal.Instance.Entries.Count == 1, "Re-reading an inscription does not duplicate the journal entry");
            yield return Tap(Key.Escape);
            yield return new WaitForSeconds(1.5f);

            // ---- Milestone 5: the Zitouna quarter (world = (4.5 + z, y, 34.25 - x) of the quarter's local plan)
            if (GameObject.Find("ZITOUNA_Quarter") != null)
            {
                var zst = new (Vector3 pos, string expect, string shot)[]
                {
                    (new Vector3(10.5f, 0.05f, 34.25f), "H_Zitouna_Gateway", "20_zitouna_gateway"),
                    (new Vector3(22.5f, 0.05f, 34.25f), "I_Zitouna_Lane", "21_zitouna_lane"),
                    (new Vector3(32.5f, 0.05f, 34.25f), "J_Zitouna_Forecourt", "22_zitouna_forecourt"),
                    (new Vector3(39.8f, 1.25f, 34.25f), "K_Zitouna_Loggia", "23_zitouna_loggia"),
                    (new Vector3(51.5f, 1.25f, 34.25f), "L_Zitouna_Courtyard_East", "24_zitouna_courtyard"),
                    (new Vector3(66.5f, 1.25f, 37.25f), "M_Zitouna_Courtyard_West", "25_zitouna_courtyard_west"),
                };
                foreach (var s in zst)
                {
                    Teleport(player, s.pos, 90f);
                    yield return new WaitForSeconds(2.2f);
                    Check(Zone().Contains(s.expect), $"Zitouna camera zone at x={s.pos.x:0.0}: {Zone()} (expected {s.expect})");
                    Check(Visible(player.transform), "Player visible in the active shot");
                    yield return Shot(s.shot);
                }
                // climbing the steps to the loggia
                Teleport(player, new Vector3(34.5f, 0.05f, 34.25f), 90f);
                yield return new WaitForSeconds(2.2f);
                yield return Hold(Key.W, 3.5f);
                Check(player.transform.position.y > 1.0f, $"Walking up the steps reaches the loggia platform (y = {player.transform.position.y:0.00}, zone {Zone()})");
                // two discoveries
                int before = DiscoveryJournal.Instance.Entries.Count;
                foreach (var (pos, yaw, expect) in new[] { (new Vector3(9.5f, 0.05f, 35.2f), 0f, "Discovery_Zitouna_Ceramics"), (new Vector3(58.1f, 1.25f, 40.65f), 0f, "Discovery_Zitouna_Mosque") })
                {
                    Teleport(player, pos, yaw);
                    yield return new WaitForSeconds(1.6f);
                    Check(interactor.Focus != null && interactor.Focus.name == expect, $"Prompt focus: {(interactor.Focus ? interactor.Focus.name : "none")} (expected {expect})");
                    yield return Tap(Key.E);
                    yield return new WaitForSeconds(2.4f);
                    Check(InscriptionView.Instance.IsOpen, $"E opens the card of {expect}");
                    yield return Shot("26_" + expect);
                    yield return Tap(Key.E);
                    yield return new WaitForSeconds(1.8f);
                }
                Check(DiscoveryJournal.Instance.Entries.Count == before + 2, $"Journal now holds {DiscoveryJournal.Instance.Entries.Count} entries (expected {before + 2})");
            }
            Finish();
        }

        string Zone() => CameraDirector.Instance && CameraDirector.Instance.CurrentZone ? CameraDirector.Instance.CurrentZone.name : "none";

        static bool Visible(Transform t)
        {
            var cam = Camera.main; if (!cam) return false;
            var vp = cam.WorldToViewportPoint(t.position + Vector3.up * 1.2f);
            if (vp.z <= 0 || vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.02f || vp.y > 0.98f) return false;
            var from = cam.transform.position; var to = t.position + Vector3.up * 1.2f;
            foreach (var h in Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to) - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(t)) return false;
            return true;
        }

        static void Teleport(PlayerMotor p, Vector3 pos, float yaw)
        {
            var cc = p.GetComponent<CharacterController>();
            cc.enabled = false; p.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); cc.enabled = true;
        }

        IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(_kb, new KeyboardState());
            yield return null;
        }

        IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_kb, new KeyboardState());
            yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        void Finish()
        {
            _log.Insert(0, $"Medina playtest: {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

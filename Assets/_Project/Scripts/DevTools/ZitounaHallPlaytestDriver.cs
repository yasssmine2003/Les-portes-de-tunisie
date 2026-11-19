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
    /// Editor-only automated test of the Zitouna prayer hall: the player walks from the courtyard through the central
    /// door into the hall, crosses the aisles under the arches, reaches the qibla wall without passing through it,
    /// opens the hall discovery, then walks back out to the courtyard.
    /// Started from Tools ▸ Portes de Tunisie ▸ Test Zitouna Prayer Hall. Report: Temp/ZitounaHallPlaytest/report.txt
    /// </summary>
    public class ZitounaHallPlaytestDriver : MonoBehaviour
    {
        public const string Flag = "ZitounaHallPlaytest";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "ZitounaHallPlaytest"));

        // Plan of the quarter (see ZitounaLayout, editor-only): world = (4.5 + z, y, 34.25 - x)
        const float PY = 1.19f, SY = PY + 0.12f;
        const float PrayerWallX = -13.5f, HallInnerX = -14.3f, QiblaX = -26.5f, DomeZ = 53.6f;
        static Vector3 W(float x, float y, float z) => new(4.5f + z, y, 34.25f - x);
        static Vector3 Local(Vector3 w) => new(34.25f - w.z, w.y, w.x - 4.5f);
        static readonly Vector3 TowardsQibla = Vector3.forward;   // local -X
        static readonly Vector3 TowardsCourt = Vector3.back;      // local +X
        static readonly Vector3 AcrossAisles = Vector3.right;     // local +Z

        readonly StringBuilder _log = new();
        Keyboard _kb;
        Gamepad _pad;
        int _pass, _fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~ZitounaHallPlaytest").AddComponent<ZitounaHallPlaytestDriver>();
        }

        void Check(bool ok, string what)
        {
            if (ok) _pass++; else _fail++;
            _log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {what}");
            File.WriteAllText(Path.Combine(Dir, "progress.txt"), _log.ToString()); // survives an interrupted run
        }

        IEnumerator Start()
        {
            Application.runInBackground = true; // keep the clock running when the editor is not focused
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir)) File.Delete(f);
            _kb = InputSystem.AddDevice<Keyboard>("ZitounaHallKeyboard");
            _pad = InputSystem.AddDevice<Gamepad>("ZitounaHallGamepad");
            yield return new WaitForSeconds(1.5f);

            var player = FindAnyObjectByType<PlayerMotor>();
            var interactor = player ? player.GetComponent<PlayerInteractor>() : null;
            Check(player != null && interactor != null, "Player present");
            Check(GameObject.Find("ZITOUNA_Quarter") != null, "Zitouna quarter built in the scene");
            var hall = GameObject.Find("Zitouna_Mosque/PrayerHall");
            Check(hall != null, "Prayer hall present");
            if (player == null || hall == null) { Finish(); yield break; }

            // ---- static check: nothing solid in the central doorway, the walls between the doors stay solid
            var a = W(-11.8f, PY + 1.0f, DomeZ); var b = W(-16.2f, PY + 1.0f, DomeZ);
            bool doorBlocked = Physics.Linecast(a, b, out var hit, ~0, QueryTriggerInteraction.Ignore);
            Check(!doorBlocked, $"Central doorway is open to physics{(doorBlocked ? $" (blocked by {PathOf(hit.transform)})" : "")}");
            var wa = W(-11.8f, PY + 1.0f, DomeZ + 2.4f); var wb = W(-16.2f, PY + 1.0f, DomeZ + 2.4f); // pier between the central and the next door
            Check(Physics.Linecast(wa, wb, ~0, QueryTriggerInteraction.Ignore), "Wall between two doors still blocks");

            // ---- 1. walk from the south gallery (under the dome) through the central door
            Teleport(player, W(-11.5f, SY + 0.1f, DomeZ), 0f);
            yield return new WaitForSeconds(2.0f);
            yield return Shot("01_before_door");
            yield return Walk(player, TowardsQibla, 4.5f);
            var l = Local(player.transform.position);
            Check(l.x < HallInnerX - 0.5f, $"Player walked into the prayer hall (local x = {l.x:0.00}, inner face of the wall at {HallInnerX})");
            Check(Mathf.Abs(player.transform.position.y - PY) < 0.25f, $"Player stands on the hall floor (y = {player.transform.position.y:0.00}, floor {PY})");
            yield return new WaitForSeconds(1.5f);
            Check(Zone().Contains("PrayerHall"), $"Camera switched to a prayer hall shot ({Zone()})");
            Check(Visible(player.transform), "Player visible in the hall shot");
            yield return Shot("02_inside_hall");

            // ---- 2. keep walking down the central aisle: the qibla wall must stop the player
            yield return Walk(player, TowardsQibla, 9f);
            l = Local(player.transform.position);
            Check(l.x < QiblaX + 2.5f, $"Player reached the far end of the central aisle (local x = {l.x:0.00})");
            Check(l.x > QiblaX, $"Qibla wall is solid (local x = {l.x:0.00}, wall face at {QiblaX})");
            yield return Shot("03_qibla_end");

            // ---- 3. cross the aisles under the arches, between the column lines
            Teleport(player, W(-18.9f, PY + 0.1f, 46.4f), 90f);
            yield return new WaitForSeconds(2.0f);
            Check(Zone().Contains("PrayerHall_East"), $"East half of the hall filmed by its own shot ({Zone()})");
            Check(Visible(player.transform), "Player visible in the east hall shot");
            yield return Shot("04_hall_east");
            float z0 = Local(player.transform.position).z;
            yield return Walk(player, AcrossAisles, 7f);
            float z1 = Local(player.transform.position).z;
            Check(z1 - z0 > 6f, $"Walking across the aisles passes under the arches ({z0:0.0} -> {z1:0.0}, {z1 - z0:0.0} m)");
            yield return new WaitForSeconds(1.5f);
            Check(Zone().Contains("PrayerHall_West"), $"West half of the hall filmed by its own shot ({Zone()})");
            Check(Visible(player.transform), "Player visible in the west hall shot");
            yield return Shot("05_hall_west");

            // ---- 4. columns are solid
            Teleport(player, W(-20.4f, PY + 0.1f, 46.4f), 90f);
            yield return new WaitForSeconds(1.0f);
            yield return Walk(player, AcrossAisles, 3f);
            l = Local(player.transform.position);
            Check(l.z < 48.0f - 0.25f, $"A column stops the player (local z = {l.z:0.00}, column at 48.0)");

            // ---- 5. the discovery of the hall
            int before = DiscoveryJournal.Instance.Entries.Count;
            Teleport(player, W(-17.2f, PY + 0.1f, DomeZ), 0f);
            yield return new WaitForSeconds(1.6f);
            Check(interactor.Focus != null && interactor.Focus.name == "Discovery_Zitouna_PrayerHall", $"Prompt focus: {(interactor.Focus ? interactor.Focus.name : "none")} (expected Discovery_Zitouna_PrayerHall)");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(2.4f);
            Check(InscriptionView.Instance.IsOpen, "E opens the prayer hall card");
            yield return Shot("06_discovery_card");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.8f);
            Check(!InscriptionView.Instance.IsOpen && !GameState.GameplayLocked, "E closes the card");
            Check(DiscoveryJournal.Instance.Entries.Count == before + 1, $"Journal gained the prayer hall entry ({before} -> {DiscoveryJournal.Instance.Entries.Count})");

            // ---- 6. walk back out to the courtyard
            Teleport(player, W(-16.5f, PY + 0.1f, DomeZ), 180f);
            yield return new WaitForSeconds(1.5f);
            yield return Walk(player, TowardsCourt, 5f);
            l = Local(player.transform.position);
            Check(l.x > PrayerWallX + 0.5f, $"Player walked back out of the hall (local x = {l.x:0.00})");
            yield return new WaitForSeconds(1.5f);
            Check(Zone().Contains("Courtyard"), $"Camera back on a courtyard shot ({Zone()})");
            yield return Shot("07_back_in_courtyard");

            Finish();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// Movement is camera-relative (PlayerMotor) and the zone cameras turn to follow the player, so the stick is
        /// re-aimed every frame from the active camera to keep the walk straight along the wanted world direction.
        /// </summary>
        IEnumerator Walk(PlayerMotor p, Vector3 worldDir, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                var cam = Camera.main;
                Vector3 f = cam ? cam.transform.forward : Vector3.forward; f.y = 0; f.Normalize();
                Vector3 r = new(f.z, 0, -f.x);
                var stick = new Vector2(Vector3.Dot(worldDir, r), Vector3.Dot(worldDir, f)).normalized;
                InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = stick });
                yield return null;
            }
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return new WaitForSeconds(0.8f);
        }

        string Zone() => CameraDirector.Instance && CameraDirector.Instance.CurrentZone ? CameraDirector.Instance.CurrentZone.name : "none";

        static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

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
            _log.Insert(0, $"Zitouna prayer hall test: {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            Debug.Log($"[ZitounaHallTest] {_pass} passed, {_fail} failed. Report: {Dir}/report.txt\n{_log}");
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

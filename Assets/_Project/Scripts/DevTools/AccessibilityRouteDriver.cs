#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PortesDeTunisie.AI;
using PortesDeTunisie.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Milestone 6 accessibility test (editor only). Walks the real Bey through Route A (Medina entrance → square → souk → carpet
    /// displays → merchandise) and Route B (Medina entrance → square → souk → forecourt → steps → main door → courtyard →
    /// prayer hall → minaret) like a player: a virtual gamepad stick is pushed in the direction of the next NavMesh corner,
    /// expressed relative to the active fixed camera, through the normal input → PlayerMotor → CharacterController pipeline.
    /// A stop only counts when the character's own position reaches it. Records collisions (collider names), stuck time,
    /// camera zones, whether the Bey is hidden by textiles, the state and aim of the directional arrows, interactions and console
    /// errors. Report and screenshots: Temp/AccessibilityTest.
    /// </summary>
    public class AccessibilityRouteDriver : MonoBehaviour
    {
        public const string Flag = "AccessibilityRoutes";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "AccessibilityTest"));

        readonly StringBuilder _log = new();
        readonly List<string> _console = new();
        int _pass, _fail;
        Gamepad _pad;
        PlayerMotor _motor;
        PlayerInteractor _interactor;
        MedinaNavigationManager _nav;
        HitRecorder _hits;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~AccessibilityRouteDriver").AddComponent<AccessibilityRouteDriver>();
        }

        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; _log.AppendLine($"| {(ok ? "PASS" : "**FAIL**")} | {what} |"); }
        void Note(string s) => _log.AppendLine($"| note | {s} |");
        void Section(string s) { _log.AppendLine(); _log.AppendLine("### " + s); _log.AppendLine(); _log.AppendLine("| Result | Check |"); _log.AppendLine("|---|---|"); }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
                _console.Add($"[{type}] {msg.Split('\n')[0]}");
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += OnLog;
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f);
            _pad = InputSystem.AddDevice<Gamepad>("AccessibilityTestPad");
            yield return new WaitForSeconds(1.5f);

            _motor = FindAnyObjectByType<PlayerMotor>();
            _interactor = _motor ? _motor.GetComponent<PlayerInteractor>() : null;
            _nav = MedinaNavigationManager.Instance ?? FindAnyObjectByType<MedinaNavigationManager>();
            Section("Setup");
            Check(_motor != null && _interactor != null, "Player Bey with PlayerMotor and PlayerInteractor present");
            Check(_nav != null, "Navigation manager (runtime NavMesh, shared with the autonomous exploration) present");
            Check(DirectionalIndicator.All.Count >= 2, $"Directional indicators in the scene: {DirectionalIndicator.All.Count}");
            if (_motor == null || _nav == null) { Finish(); yield break; }
            _hits = _motor.gameObject.AddComponent<HitRecorder>();
            _nav.EnsureBuilt();
            while (!_nav.IsReady) yield return null;
            Note(_nav.BuildInfo);

            Section("Entrance clearance (capsule sweeps through each threshold)");
            foreach (var e in NavigationCheckpoint.All.OfType<EntranceMarker>())
                Check(e.ClearanceReport(out var rep), $"{e.id}: {rep}");

            yield return RouteA();
            yield return RouteB();
            Finish();
        }

        // ================================================================== routes
        IEnumerator RouteA()
        {
            Section("Route A — Medina entrance → square → souk → carpets → merchandise (manual controls, virtual stick)");
            ResetProgress();
            Teleport(new Vector3(0f, 0.05f, -6f), 0f);
            yield return new WaitForSeconds(1.0f);
            yield return Walk("Passage voûté de l'entrée", new Vector3(0.2f, 0, 2f), 0.8f);
            yield return Walk("Souk de la rue, devant le marchand de kilims", new Vector3(0.6f, 0, 21f), 0.8f);
            yield return Walk("Arrivée sur la place de la fontaine", new Vector3(0.3f, 0, 33.0f), 0.8f);
            yield return new WaitForSeconds(1.2f);
            CheckIndicator("Indicator_Souk", true, "at the square");
            CheckIndicator("Indicator_Mosque", false, "at the square (not relevant yet)");
            yield return Shot("01_square_arrow_to_souk");
            yield return Walk("Vers l'entrée du souk (suivre la flèche)", new Vector3(3.4f, 0, 34.25f), 0.6f);
            yield return new WaitForSeconds(0.6f);
            Check(Zone().Contains("E2_Square_SoukGateway"), $"Camera shows the souk gateway while approaching it: {Zone()}");
            yield return Shot("02_souk_grand_entrance");
            yield return Walk("Sous la voûte d'entrée", new Vector3(6.2f, 0, 34.25f), 0.6f);
            yield return new WaitForSeconds(2.2f); // let the camera blend finish
            Check(Zone().Contains("H_Zitouna_Gateway"), $"Camera zone in the gateway: {Zone()}");
            Check(!CarpetBetweenCameraAndBey(out var c1), $"No carpet between the camera and the Bey in the gateway{(c1 != null ? $" (hidden by {c1})" : "")}");
            yield return Shot("03_bey_entering_souk");
            yield return Walk("Dans le souk", new Vector3(9.8f, 0, 34.0f), 0.6f);
            var souk = NavigationCheckpoint.Find("souk") as DestinationMarker;
            Check(souk != null && souk.HasBeenReached, "Destination 'souk' physically reached (the Bey stands inside its volume)");
            yield return new WaitForSeconds(1.0f);
            CheckIndicator("Indicator_Souk", false, "once inside the souk (retired)");
            Check(Indicator("Indicator_Souk") != null && Indicator("Indicator_Souk").Current == DirectionalIndicator.State.Retired, "Souk arrow retired after the destination was reached");
            yield return Interact("Discovery_Zitouna_Ceramics");
            yield return Walk("Étals de tapis et d'étoffes (Zerbiya)", new Vector3(16.3f, 0, 34.55f), 0.6f, carpetsWatch: true);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("04_zerbiya_clear_passage");
            yield return Walk("Cuivre et laiton", new Vector3(20.1f, 0, 33.9f), 0.6f, carpetsWatch: true);
            yield return Walk("Bois et vannerie", new Vector3(23.4f, 0, 33.9f), 0.6f, carpetsWatch: true);
            yield return Walk("Le marchand de tapis du parvis", new Vector3(30.4f, 0, 27.6f), 0.6f, carpetsWatch: true);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("04b_forecourt_carpet_merchant");
        }

        IEnumerator RouteB()
        {
            Section("Route B — Medina entrance → souk → forecourt → steps → main door → courtyard → prayer hall → minaret (manual controls)");
            ResetProgress();
            Teleport(new Vector3(0f, 0.05f, -6f), 0f);
            yield return new WaitForSeconds(1.0f);
            yield return Walk("Arrivée sur la place", new Vector3(0.3f, 0, 33.0f), 0.8f);
            yield return Walk("Entrée du souk", new Vector3(6.2f, 0, 34.25f), 0.7f);
            yield return Walk("Sortie du souk, carrefour du parvis", new Vector3(26.6f, 0, 34.25f), 0.6f);
            yield return new WaitForSeconds(1.2f);
            CheckIndicator("Indicator_Mosque", true, "at the lane mouth");
            yield return Shot("07_arrow_to_mosque");
            yield return Walk("Parvis, au pied des marches", new Vector3(33.2f, 0, 34.25f), 0.6f);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("05_mosque_entrance");
            yield return Walk("Haut des marches, loggia de 1637", new Vector3(39.3f, 1.19f, 34.25f), 0.6f);
            yield return new WaitForSeconds(1.4f);
            Check(_motor.transform.position.y > 1.0f, $"The Bey climbed the steps (y = {_motor.transform.position.y:0.00})");
            Check(Zone().Contains("K_Zitouna_Loggia"), $"Camera zone on the steps and loggia: {Zone()}");
            CheckIndicator("Indicator_Mosque", false, "close to the main door (faded)");
            yield return Shot("06a_bey_at_mosque_portal");
            yield return Walk("Franchir la grande porte", new Vector3(43.0f, 1.3f, 34.25f), 0.6f);
            yield return Walk("Galerie orientale (dans la mosquée)", new Vector3(44.8f, 1.3f, 34.25f), 0.6f);
            yield return new WaitForSeconds(1.6f);
            var mos = NavigationCheckpoint.Find("mosque") as DestinationMarker;
            Check(mos != null && mos.HasBeenReached, "Destination 'mosque' physically reached (inside the east gallery)");
            yield return new WaitForSeconds(0.8f);
            yield return Shot("06_bey_entering_mosque");
            Check(Indicator("Indicator_Mosque") != null && Indicator("Indicator_Mosque").Current == DirectionalIndicator.State.Retired, "Mosque arrow retired after the destination was reached");
            yield return Walk("La cour de marbre (sahn)", new Vector3(50.0f, 1.19f, 34.25f), 0.7f);
            Check(NavigationCheckpoint.Find("mosque.courtyard")?.HasBeenReached == true, "Courtyard checkpoint reached");
            yield return Interact("Discovery_Zitouna_Mosque");
            yield return Interact("Discovery_Zitouna_PrayerHall");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("06b_prayer_hall");
            yield return Interact("Discovery_Zitouna_Minaret");
        }

        // ================================================================== walking like a player
        IEnumerator Walk(string label, Vector3 target, float radius, float timeout = 60f, bool carpetsWatch = false)
        {
            var corners = new List<Vector3>();
            Vector3 start = _motor.transform.position;
            _hits.Clear();
            float t = 0, stuck = 0, replan = 0, walked = 0, sides = 0, hiddenByCarpet = 0;
            string carpetName = null;
            var zones = new List<string>();
            int idx = 1; bool reached = false, planned = false;
            Vector3 last = start;
            while (t < timeout)
            {
                var p = _motor.transform.position;
                Vector3 flat = target - p; flat.y = 0;
                if (flat.magnitude < radius) { reached = true; break; }
                if (!planned || replan <= 0f)
                {
                    planned = _nav.PathTo(p, target, corners, out _, out _);
                    idx = 1; replan = 1.5f;
                    if (!planned) { Check(false, $"{label}: no NavMesh path from {P(p)} to {P(target)}"); break; }
                }
                while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.35f) idx++;
                var aim = idx < corners.Count ? corners[idx] : target;
                Vector3 dir = Flat(aim - p).normalized;
                Push(dir);
                if (!zones.Contains(Zone())) zones.Add(Zone());
                if ((_motor.LastCollisionFlags & CollisionFlags.Sides) != 0) sides += Time.deltaTime;
                if (t > 0.6f && _motor.CurrentSpeed < 0.15f) stuck += Time.deltaTime; else stuck = Mathf.Max(0, stuck - Time.deltaTime * 0.5f);
                if (stuck > 2.0f) replan = 0; // a player would correct his direction
                if (stuck > 8f) break;
                if (carpetsWatch && CarpetBetweenCameraAndBey(out var cn)) { hiddenByCarpet += Time.deltaTime; carpetName = cn; }
                walked += Flat(p - last).magnitude; last = p;
                t += Time.deltaTime; replan -= Time.deltaTime;
                yield return null;
            }
            Push(Vector3.zero);
            yield return new WaitForSeconds(0.35f);
            var touched = _hits.Names();
            string touchTxt = touched.Count == 0 ? "no contact" : "contacts: " + string.Join(", ", touched.Select(k => $"{k.Key} ({k.Value:0.0} s)"));
            Check(reached, $"{label} — {(reached ? "reached" : "NOT reached")} in {t:0.0} s, {walked:0.0} m walked, stuck {stuck:0.0} s, side contact {sides:0.0} s, {touchTxt}; cameras {string.Join(" → ", zones)}");
            if (carpetsWatch) Check(hiddenByCarpet < 0.3f, $"{label} — Bey never hidden by a carpet ({hiddenByCarpet:0.0} s{(carpetName != null ? ", " + carpetName : "")})");
        }

        void Push(Vector3 worldDir)
        {
            Vector2 stick = Vector2.zero;
            if (worldDir.sqrMagnitude > 0.01f)
            {
                var cam = Camera.main;
                Vector3 f = cam ? cam.transform.forward : Vector3.forward; f.y = 0;
                if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
                var local = Quaternion.Inverse(Quaternion.LookRotation(f.normalized)) * worldDir;
                stick = new Vector2(local.x, local.z).normalized;
            }
            InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = stick });
        }

        IEnumerator Interact(string name)
        {
            var it = Interactable.All.FirstOrDefault(i => i != null && i.name == name);
            if (it == null) { Check(false, $"Interactable {name} found"); yield break; }
            yield return Walk($"Point d'intérêt {name}", it.InteractionPosition, 0.45f);
            _motor.FaceTowards(it.PromptPosition);
            yield return new WaitForSeconds(1.0f);
            Check(_interactor.Focus == it, $"Prompt focus at {name}: {(_interactor.Focus ? _interactor.Focus.name : "none")}");
            int before = DiscoveryJournal.Instance.Entries.Count;
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            yield return new WaitForSeconds(2.4f);
            Check(InscriptionView.Instance != null && InscriptionView.Instance.IsOpen, $"Interaction opens the card of {name}");
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            yield return new WaitForSeconds(1.8f);
            Check(DiscoveryJournal.Instance.Entries.Count >= before, $"Journal holds {DiscoveryJournal.Instance.Entries.Count} entries after {name}");
        }

        // ================================================================== checks
        static DirectionalIndicator Indicator(string n) => DirectionalIndicator.All.FirstOrDefault(i => i != null && i.name == n);

        void CheckIndicator(string name, bool expectShown, string where)
        {
            var ind = Indicator(name);
            if (ind == null) { Check(false, $"{name} exists"); return; }
            Check(ind.IsShown == expectShown, $"{name} {(expectShown ? "shown" : "hidden")} {where} (visibility {ind.Visibility:0.00}, state {ind.Current})");
            if (!expectShown) return;
            var cam = Camera.main;
            var pos = ind.arrow.position;
            var vp = cam.WorldToViewportPoint(pos);
            bool inFrame = vp.z > 0 && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.03f && vp.y < 0.97f;
            bool clear = !Physics.Linecast(cam.transform.position, pos, out var h, ~(1 << 2), QueryTriggerInteraction.Ignore);
            Check(inFrame && clear, $"{name} visible in the active shot {Zone()} (viewport {vp.x:0.00},{vp.y:0.00}{(clear ? "" : $", hidden by {h.collider.name}")})");
            var aim = ind.destination.AimPoint;
            Vector3 toAim = Flat(aim - pos).normalized;
            float dot = Vector3.Dot(ind.Direction, toAim);
            Check(dot > 0.95f, $"{name} points at the entrance of '{ind.destination.id}' (cos {dot:0.000})");
            bool open = !Physics.Linecast(pos, aim, out var w, ~(1 << 2), QueryTriggerInteraction.Ignore);
            Check(open, $"{name}: open line of sight from the arrow to the entrance (never through a wall){(open ? "" : $" — blocked by {w.collider.name}")}");
            var corners = new List<Vector3>();
            if (_nav.PathTo(new Vector3(pos.x, 0, pos.z), ind.destination.Centre, corners, out bool complete, out float len) && corners.Count > 1)
            {
                Vector3 first = Flat(corners[1] - corners[0]).normalized;
                float d2 = Vector3.Dot(first, ind.Direction);
                Check(complete && d2 > 0.7f, $"{name}: walkable route to '{ind.destination.id}' ({len:0.0} m, complete {complete}) starts in the arrow's direction (cos {d2:0.00})");
            }
            else Check(false, $"{name}: walkable route to '{ind.destination.id}' exists");
        }

        bool CarpetBetweenCameraAndBey(out string name)
        {
            name = null;
            var cam = Camera.main; if (cam == null) return false;
            Vector3 a = cam.transform.position, b = _motor.transform.position + Vector3.up * 1.2f;
            var ray = new Ray(a, (b - a).normalized); float dist = Vector3.Distance(a, b) - 0.3f;
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || r.sharedMaterial == null) continue;
                string m = r.sharedMaterial.name;
                if (!(m.Contains("Mergoum") || m.Contains("Kilim") || m.Contains("Fouta") || m.Contains("Awning"))) continue;
                if (r.bounds.IntersectRay(ray, out float d) && d < dist) { name = r.transform.parent ? r.transform.parent.name : r.name; return true; }
            }
            return false;
        }

        void ResetProgress()
        {
            foreach (var c in NavigationCheckpoint.All) c.ResetProgress();
            foreach (var i in DirectionalIndicator.All) i.ResetProgress();
        }

        string Zone() => CameraDirector.Instance && CameraDirector.Instance.CurrentZone ? CameraDirector.Instance.CurrentZone.name.Replace("Zone_", "") : "none";
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static string P(Vector3 v) => $"({v.x:0.0}, {v.y:0.0}, {v.z:0.0})";

        void Teleport(Vector3 pos, float yaw)
        {
            var cc = _motor.GetComponent<CharacterController>();
            cc.enabled = false; _motor.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); cc.enabled = true;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture(2);
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Note($"screenshot {name}.png (camera {Zone()})");
        }

        void Finish()
        {
            Application.logMessageReceived -= OnLog;
            Section("Console during the test");
            var errs = _console.Where(c => !c.StartsWith("[Warning]")).ToList();
            var warns = _console.Where(c => c.StartsWith("[Warning]")).Distinct().ToList();
            Check(errs.Count == 0, $"No console error or exception ({errs.Count}){(errs.Count > 0 ? ": " + string.Join(" / ", errs.Distinct().Take(5)) : "")}");
            Check(warns.Count == 0, $"No console warning ({warns.Count}){(warns.Count > 0 ? ": " + string.Join(" / ", warns.Take(5)) : "")}");
            _log.Insert(0, $"# Accessibility routes — {_pass} passed, {_fail} failed\n\nDate: {System.DateTime.Now:yyyy-MM-dd HH:mm}\n");
            File.WriteAllText(Path.Combine(Dir, "report.md"), _log.ToString());
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            UnityEditor.EditorApplication.ExitPlaymode();
        }

        /// <summary>Collects what the CharacterController touches (ground excluded).</summary>
        class HitRecorder : MonoBehaviour
        {
            readonly Dictionary<string, float> _t = new();
            float _lastFrame = -1; readonly HashSet<string> _frame = new();
            public void Clear() => _t.Clear();
            public Dictionary<string, float> Names() => new(_t);
            void OnControllerColliderHit(ControllerColliderHit hit)
            {
                if (hit.normal.y > 0.7f) return;
                var n = hit.collider.name;
                var par = hit.collider.transform.parent;
                if (par != null) n = par.name + "/" + n;
                if (_lastFrame != Time.frameCount) { _frame.Clear(); _lastFrame = Time.frameCount; }
                if (!_frame.Add(n)) return;
                _t[n] = (_t.TryGetValue(n, out var v) ? v : 0f) + Time.deltaTime;
            }
        }
    }
}
#endif

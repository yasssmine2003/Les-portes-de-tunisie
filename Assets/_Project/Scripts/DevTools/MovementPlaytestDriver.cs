#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Banc d'essai du déplacement (éditeur uniquement), joué dans la vraie scène de Sidi Bou avec le vrai personnage :
    /// un clavier virtuel (ZQSD/WASD, Maj) et une manette virtuelle passent par la chaîne normale
    /// InputReader → PlayerMotor → CharacterController. Chaque situation du cahier (démarrage, arrêt, demi-tour, cercle,
    /// diagonale, course, portes, mobilier, escaliers, changements de caméra, interaction, se tourner vers un PNJ) est
    /// mesurée image par image. Rapport : Screenshots/Deplacement/report.md ; vidéos : frames_* (assemblées par ffmpeg).
    /// </summary>
    public class MovementPlaytestDriver : MonoBehaviour
    {
        public const string Flag = "PDT.MovementPlaytest";
        public const string VideoFlag = "PDT.MovementPlaytest.Video";
        public const string OnlyFlag = "PDT.MovementPlaytest.Only";
        string _only;
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "Deplacement"));

        readonly StringBuilder _log = new();
        readonly List<string> _console = new();
        int _pass, _fail;
        Keyboard _kb;
        Gamepad _pad;
        PlayerMotor _motor;
        PlayerInteractor _interactor;
        CharacterController _cc;
        Contacts _contacts;
        bool _video;
        string _frameDir;
        int _frame;

        struct Sample { public float t, speed, yaw, yawRate, y; public Vector3 vel, fwd, pos; public bool grounded, wall; public string ground; public float basisOff, basisYaw, camYaw; public bool hold, ext, locked; public Vector3 lf, rf; public int relatch; public string zone; public Vector2 stick; }
        readonly List<Sample> _rec = new();
        bool _recording;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var d = new GameObject("~MovementPlaytestDriver").AddComponent<MovementPlaytestDriver>();
            d._video = UnityEditor.SessionState.GetBool(VideoFlag, false);
            UnityEditor.SessionState.SetBool(VideoFlag, false);
            d._only = UnityEditor.SessionState.GetString(OnlyFlag, ""); UnityEditor.SessionState.EraseString(OnlyFlag);
        }

        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; _log.AppendLine($"| {(ok ? "PASS" : "**FAIL**")} | {what} |"); Progress(); }
        void Note(string s) { _log.AppendLine($"| note | {s} |"); Progress(); }
        void Section(string s) { _log.AppendLine(); _log.AppendLine("### " + s); _log.AppendLine(); _log.AppendLine("| Résultat | Mesure |"); _log.AppendLine("|---|---|"); }
        void Progress() { try { File.WriteAllText(Path.Combine(Dir, "progress.md"), _log.ToString()); } catch { } }

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _console.Add($"[{type}] {msg.Split('\n')[0]}");
        }

        void Update()
        {
            if (_recording && _motor != null)
            {
                var tr = _motor.transform;
                _rec.Add(new Sample
                {
                    t = Time.time, speed = _motor.CurrentSpeed, yaw = tr.eulerAngles.y, yawRate = _motor.YawRate, y = tr.position.y,
                    vel = _motor.PlanarVelocity, fwd = tr.forward, grounded = _motor.IsGrounded,
                    wall = (_motor.LastCollisionFlags & CollisionFlags.Sides) != 0, pos = tr.position, basisOff = _motor.BasisOffsetFromCamera, basisYaw = _motor.BasisYaw, camYaw = _motor.CameraYawDegrees, hold = _motor.IsHoldingBasis, ext = _motor.IsExternal, locked = GameState.GameplayLocked, lf = Foot(HumanBodyBones.LeftFoot), rf = Foot(HumanBodyBones.RightFoot), relatch = _motor.RelatchCount, stick = _lastStick,
                    zone = CameraDirector.Instance && CameraDirector.Instance.CurrentZone ? CameraDirector.Instance.CurrentZone.name : "-",
                    ground = Physics.Raycast(tr.position + Vector3.up * 0.5f, Vector3.down, out var g, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        ? (g.collider.transform.parent ? g.collider.transform.parent.name + "/" : "") + g.collider.name : "(vide)"
                });
            }
        }

        Animator _rig;
        Vector3 Foot(HumanBodyBones b)
        {
            if (_rig == null && _motor != null) _rig = _motor.GetComponentInChildren<Animator>();
            var t = _rig != null && _rig.isHuman ? _rig.GetBoneTransform(b) : null;
            return t != null ? t.position : Vector3.zero;
        }

        /// <summary>Glissement des pieds : vitesse horizontale moyenne d'un pied pendant qu'il est en appui (près du sol).</summary>
        void FootSlideCheck(List<Sample> s, string what)
        {
            if (_rig == null || !_rig.isHuman || s.Count < 10) { Note($"glissement des pieds ({what}) : pas de squelette humanoïde"); return; }
            var csv = new StringBuilder("t;rx;ry;rz;lx;ly;lz;fx;fy;fz;speed");
            csv.AppendLine();
            foreach (var x in s) csv.AppendLine($"{x.t:0.000};{x.pos.x:0.000};{x.pos.y:0.000};{x.pos.z:0.000};{x.lf.x:0.000};{x.lf.y:0.000};{x.lf.z:0.000};{x.rf.x:0.000};{x.rf.y:0.000};{x.rf.z:0.000};{x.speed:0.00}");
            File.WriteAllText(Path.Combine(Dir, "pieds_" + what + ".csv"), csv.ToString().Replace(',', '.'));
            // pied d'appui = le plus bas, et seulement quand il touche le sol (la course a une phase de vol)
            float floorL = s.Min(x => x.lf.y - x.y), floorR = s.Min(x => x.rf.y - x.y);
            float signedSum = 0, absSum = 0, stance = 0, bodySum = 0;
            for (int i = 1; i < s.Count; i++)
            {
                float dt = s[i].t - s[i - 1].t; if (dt <= 0 || s[i].speed < 0.3f) continue;
                // pied d'appui = le plus lent des deux (la cheville remonte au décollement du talon : la hauteur ne suffit pas)
                Vector3 vl = Flat(s[i].lf - s[i - 1].lf) / dt, vr = Flat(s[i].rf - s[i - 1].rf) / dt;
                bool left = vl.sqrMagnitude < vr.sqrMagnitude;
                Vector3 v = left ? vl : vr;
                float h = left ? s[i].lf.y - s[i].y - floorL : s[i].rf.y - s[i].y - floorR;
                // phase de vol (course) : même le pied le plus lent file ; pied haut : pas d'appui
                if (v.magnitude > 0.6f * s[i].speed || h > 0.06f) continue;
                Vector3 move = Flat(s[i].pos - s[i - 1].pos); Vector3 u = move.sqrMagnitude > 1e-8f ? move.normalized : Flat(s[i].fwd).normalized;
                signedSum += Vector3.Dot(v, u) * dt; absSum += v.magnitude * dt; stance += dt; bodySum += s[i].speed * dt;
            }
            if (stance <= 0) { Note($"glissement des pieds ({what}) : aucun appui détecté"); return; }
            float sv = signedSum / stance, av = absSum / stance, body = bodySum / stance;
            Check(Mathf.Abs(sv) < 0.12f * body, $"Pieds accordés à la vitesse ({what}) : glissement moyen du pied d'appui {sv * 100:+0;-0} cm/s ({100 * sv / body:+0;-0} % de {body:0.00} m/s ; + = le pied avance, cadence trop lente)");
            Note($"{what} : vitesse moyenne du pied d'appui {av * 100:0} cm/s (inclut le déroulé talon-pointe et l'échantillonnage à {s.Count / Mathf.Max(0.01f, s[s.Count - 1].t - s[0].t):0} i/s)");
        }

        void LateUpdate()
        {
            if (_video && _frameDir != null) ScreenCapture.CaptureScreenshot(Path.Combine(_frameDir, $"f_{_frame++:00000}.png"), _superSize);
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += OnLog;
            Directory.CreateDirectory(Dir);
            _kb = InputSystem.AddDevice<Keyboard>("MovementTestKeyboard");
            _pad = InputSystem.AddDevice<Gamepad>("MovementTestPad");
            yield return new WaitForSeconds(1.5f);
            _motor = FindAnyObjectByType<PlayerMotor>();
            _interactor = _motor ? _motor.GetComponent<PlayerInteractor>() : null;
            _cc = _motor ? _motor.GetComponent<CharacterController>() : null;
            _log.AppendLine($"# Banc d'essai du déplacement — {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            _log.AppendLine();
            _log.AppendLine($"Scène : {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}{(_video ? " — passe VIDÉO (30 i/s imposées)" : "")}");
            Section("Préparation");
            Check(_motor != null && _interactor != null, $"Personnage joué présent : {(_motor ? _motor.name : "aucun")}");
            if (_motor == null) { Finish(); yield break; }
            Note($"Capsule : rayon {_cc.radius:0.00} m, hauteur {_cc.height:0.00} m, marche {_cc.stepOffset:0.00} m, pente {_cc.slopeLimit:0}° ; vitesses marche {_motor.walkSpeed} / course {_motor.hurrySpeed} m/s");
            _contacts = _motor.gameObject.AddComponent<Contacts>();

            if (_video && _only == "look") { yield return LookPass(); Finish(); yield break; }
            if (_video && _only == "door") { Time.captureFramerate = 30; yield return Clip0("15_jeu_porte_bleue", ApproachAndUse(FindObjectsByType<DiscoveryInteractable>().FirstOrDefault(x => x.name.Contains("PorteBleue")), true)); Time.captureFramerate = 0; Finish(); yield break; }
            if (_video) { yield return VideoPass(); Finish(); yield break; }
            if (_only == "legs") { yield return RouteTests(); Finish(); yield break; }

            // pas de temps fixe (30 i/s) : les mesures ne dépendent plus de la charge de la machine (à 17 i/s, la détection
            // du pied d'appui et les temps d'arrêt dérivaient de plusieurs dizaines de %)
            Time.captureFramerate = 30;
            yield return OpenGroundTests();
            yield return CameraCutTest();
            yield return RouteTests();
            yield return InteractionTests();
            Finish();
        }

        // =================================================================================== terrain dégagé
        Vector3 Step(string name)
        {
            var route = GameObject.Find("ParcoursDeTest");
            var t = route != null ? route.transform.Cast<Transform>().FirstOrDefault(c => c.name.StartsWith(name)) : null;
            return t != null ? t.position : Vector3.zero;
        }

        IEnumerator OpenGroundTests()
        {
            Vector3 spot = Step("Etape_28");
            Teleport(spot, 0f);
            yield return Settle();

            // --- 1. démarrer, 2. s'arrêter
            Section("1-2. Démarrer et s'arrêter (touche avant, marche)");
            Key k = BestKey(out float free);
            Note($"Direction testée : touche {k} (espace libre {free:0.0} m)");
            Begin();
            float t0 = Time.time;
            Press(k);
            int firstMoveFrame = -1, frame0 = Time.frameCount;
            float t90 = -1;
            while (Time.time - t0 < 1.6f)
            {
                if (firstMoveFrame < 0 && _motor.CurrentSpeed > 0.05f) firstMoveFrame = Time.frameCount;
                if (t90 < 0 && _motor.CurrentSpeed >= 0.9f * _motor.walkSpeed) t90 = Time.time - t0;
                yield return null;
            }
            float steadyWalk = _motor.CurrentSpeed;
            Vector3 relPos = _motor.transform.position;
            float tr = Time.time;
            Press();
            float tStop = -1;
            while (Time.time - tr < 1.0f) { if (tStop < 0 && _motor.CurrentSpeed < 0.05f) tStop = Time.time - tr; yield return null; }
            float stopDist = Flat(_motor.transform.position - relPos).magnitude;
            var walk = End();
            Check(firstMoveFrame >= 0 && firstMoveFrame - frame0 <= 2, $"Réaction à la touche : {(firstMoveFrame < 0 ? "aucune" : $"{firstMoveFrame - frame0} image(s)")} (≤ 2 attendu)");
            Check(t90 > 0 && t90 <= 0.3f, $"Mise en marche : 90 % de la vitesse en {t90:0.00} s (0,1–0,3 s : vif mais pas instantané)");
            Check(t90 > 0.06f, "Pas de démarrage instantané (accélération visible)");
            Check(Mathf.Abs(steadyWalk - _motor.walkSpeed) < 0.12f, $"Vitesse de marche stable : {steadyWalk:0.00} m/s (consigne {_motor.walkSpeed})");
            Check(tStop > 0 && tStop <= 0.3f && stopDist < 0.35f, $"Arrêt : {tStop:0.00} s, glissade {stopDist * 100:0} cm (≤ 0,3 s et ≤ 35 cm)");
            SlideCheck(walk, "marche droite");
            FootSlideCheck(walk.Where(x => x.t - walk[0].t > 0.4f && x.t - walk[0].t < 1.6f).ToList(), "marche");
            JitterCheck(walk, "marche droite");

            // --- 3. changement de direction rapide (90°) puis demi-tour (180°)
            Section("3. Changer de direction rapidement");
            Teleport(spot, 0f); yield return Settle();
            k = BestKey(out _);
            Key side = BestPerpendicular(k);
            Begin();
            Press(k); yield return new WaitForSeconds(0.9f);
            float yawBefore = _motor.transform.eulerAngles.y;
            float tt = Time.time; Press(side);
            float tTurn = -1, minSpeed = 99f;
            while (Time.time - tt < 1.0f)
            {
                minSpeed = Mathf.Min(minSpeed, _motor.CurrentSpeed);
                float err = Mathf.Abs(Mathf.DeltaAngle(_motor.transform.eulerAngles.y, Yaw(KeyDir(side))));
                if (tTurn < 0 && err < 8f) tTurn = Time.time - tt;
                yield return null;
            }
            var turn90 = End();
            Press(); yield return new WaitForSeconds(0.5f);
            Check(tTurn > 0.08f && tTurn < 0.4f, $"Virage à 90° : orienté en {tTurn:0.00} s (0,08–0,4 s : ni pivot instantané, ni lourdeur)");
            Check(minSpeed > 0.45f * _motor.walkSpeed, $"Le virage à 90° ne casse pas l'élan : vitesse mini {minSpeed:0.00} m/s");
            JitterCheck(turn90, "virage 90°");
            SlideCheck(turn90, "virage 90°");

            Teleport(spot, 0f); yield return Settle();
            k = BestKey(out _);
            Key back = Opposite(k);
            Begin();
            Press(k); yield return new WaitForSeconds(0.9f);
            Vector3 p180 = _motor.transform.position;
            tt = Time.time; Press(back);
            tTurn = -1; float maxBackDrift = 0;
            while (Time.time - tt < 1.2f)
            {
                float err = Mathf.Abs(Mathf.DeltaAngle(_motor.transform.eulerAngles.y, Yaw(KeyDir(back))));
                if (tTurn < 0 && err < 8f) tTurn = Time.time - tt;
                if (tTurn < 0) maxBackDrift = Mathf.Max(maxBackDrift, Vector3.Dot(_motor.transform.position - p180, KeyDir(k)));
                yield return null;
            }
            var turn180 = End();
            Press(); yield return new WaitForSeconds(0.5f);
            Check(tTurn > 0.12f && tTurn < 0.55f, $"Demi-tour : orienté en {tTurn:0.00} s (pivot visible, sans volte-face d'une image)");
            Check(maxBackDrift < 0.45f, $"Demi-tour sans glissade : le corps continue de {maxBackDrift * 100:0} cm avant de repartir (≤ 45 cm)");
            Check(MaxYawStep(turn180) < 40f, $"Pas de saut d'orientation pendant le demi-tour (pas maxi {MaxYawStep(turn180):0} °/image)");
            SlideCheck(turn180, "demi-tour");

            // --- 3b. pivot sur place (à l'arrêt, le joueur pousse vers l'arrière) : les pieds font le tour, ils ne patinent pas
            Section("3b. Pivoter sur place (depuis l'arrêt)");
            _loco = _motor.GetComponentInChildren<HumanoidLocomotion>();
            foreach (var (label, turnKey) in new[] { ("demi-tour", Opposite(BestKey(out _))), ("quart de tour", BestPerpendicular(BestKey(out _))) })
            {
                Teleport(spot, Yaw(KeyDir(BestKey(out _)))); yield return Settle();
                Begin();
                tt = Time.time; Press(turnKey);
                tTurn = -1;
                while (Time.time - tt < 1.0f)
                {
                    float err = Mathf.Abs(Mathf.DeltaAngle(_motor.transform.eulerAngles.y, Yaw(KeyDir(turnKey))));
                    if (tTurn < 0 && err < 8f) tTurn = Time.time - tt;
                    yield return null;
                }
                Press(); yield return new WaitForSeconds(0.8f);
                var piv = End();
                // patinage : déplacement horizontal d'un pied tant qu'il est au ras du sol, pendant que le corps tourne
                var rot = piv.Where(x => x.t - piv[0].t <= (tTurn > 0 ? tTurn : 1f) + 0.1f).ToList();
                float floorL = rot.Min(x => x.lf.y), floorR = rot.Min(x => x.rf.y), skateL = 0, skateR = 0;
                for (int i = 1; i < rot.Count; i++)
                {
                    if (rot[i].lf.y < floorL + 0.015f && rot[i - 1].lf.y < floorL + 0.015f) skateL += Flat(rot[i].lf - rot[i - 1].lf).magnitude;
                    if (rot[i].rf.y < floorR + 0.015f && rot[i - 1].rf.y < floorR + 0.015f) skateR += Flat(rot[i].rf - rot[i - 1].rf).magnitude;
                }
                Check(tTurn > 0.15f && tTurn < 0.75f, $"Pivot {label} : orienté en {tTurn:0.00} s (ni toupie, ni lenteur)");
                Check(Mathf.Max(skateL, skateR) < 0.08f, $"Pivot {label} : pied au sol qui patine — gauche {skateL * 100:0} cm, droit {skateR * 100:0} cm (< 8 cm)");
            }

            // --- 4. cercle (manette, stick qui tourne à 90°/s)
            Section("4. Marcher en cercle (stick qui tourne)");
            Teleport(OpenSpot(spot, 1.6f), 0f); yield return Settle();
            Begin();
            float a0 = Time.time;
            while (Time.time - a0 < 4.5f)
            {
                float a = (Time.time - a0) * 90f * Mathf.Deg2Rad;
                Stick(new Vector2(Mathf.Sin(a), Mathf.Cos(a)));
                yield return null;
            }
            Stick(Vector2.zero);
            var circle = End();
            yield return new WaitForSeconds(0.5f);
            var cs = circle.Where(s => s.t - circle[0].t > 0.5f).ToList();
            float meanS = cs.Average(s => s.speed), sdS = Mathf.Sqrt(cs.Average(s => (s.speed - meanS) * (s.speed - meanS)));
            float meanRate = cs.Average(s => s.yawRate);
            Check(sdS < 0.15f * meanS || cs.Any(s => s.wall), $"Vitesse régulière en cercle : {meanS:0.00} ± {sdS:0.00} m/s{(cs.Any(s => s.wall) ? " (contact mur pendant le cercle)" : "")}");
            Check(Mathf.Abs(Mathf.Abs(meanRate) - 90f) < 15f, $"Le corps suit le cercle : {Mathf.Abs(meanRate):0} °/s pour 90 °/s demandés");
            JitterCheck(cs, "cercle");
            SlideCheck(cs, "cercle");

            // --- 5. diagonale (deux touches)
            Section("5. Marcher en diagonale (deux touches)");
            Teleport(spot, 0f); yield return Settle();
            k = BestKey(out _); side = BestPerpendicular(k);
            Press(k); yield return new WaitForSeconds(1.0f);
            float straight = _motor.CurrentSpeed;
            Teleport(spot, 0f); yield return Settle();
            Begin();
            Press(k, side); yield return new WaitForSeconds(1.0f);
            float diag = _motor.CurrentSpeed;
            Vector3 diagWorld = (KeyDir(k) + KeyDir(side)).normalized;
            float diagErr = Vector3.Angle(Flat(_motor.PlanarVelocity), diagWorld);
            var dg = End();
            Press(); yield return new WaitForSeconds(0.5f);
            Check(Mathf.Abs(diag / Mathf.Max(straight, 0.01f) - 1f) < 0.04f, $"La diagonale n'est pas plus rapide : {diag:0.00} m/s contre {straight:0.00} m/s en ligne droite");
            Check(diagErr < 6f, $"La diagonale part bien à 45° des deux touches (écart {diagErr:0.0}°)");

            // --- 6. courir et s'arrêter
            Section("6. Courir (Maj) et s'arrêter");
            Teleport(spot, 0f); yield return Settle();
            k = BestKey(out free);
            Begin();
            Press(k); yield return new WaitForSeconds(0.6f);
            float tw = Time.time; Press(k, Key.LeftShift);
            float tRun = -1;
            while (Time.time - tw < 2.6f) { if (tRun < 0 && _motor.CurrentSpeed > 0.9f * _motor.hurrySpeed) tRun = Time.time - tw; yield return null; }
            float runSpeed = _rec.Count > 0 ? _rec.Max(x => x.speed) : _motor.CurrentSpeed;
            relPos = _motor.transform.position; tr = Time.time;
            Press(); tStop = -1;
            while (Time.time - tr < 1.0f) { if (tStop < 0 && _motor.CurrentSpeed < 0.05f) tStop = Time.time - tr; yield return null; }
            stopDist = Flat(_motor.transform.position - relPos).magnitude;
            var run = End();
            Check(runSpeed / _motor.walkSpeed > 1.7f, $"La course se distingue de la marche : {runSpeed:0.00} m/s contre {_motor.walkSpeed:0.00} (×{runSpeed / _motor.walkSpeed:0.0}){(free < 6 ? $" — espace {free:0.0} m" : "")}");
            Check(tRun > 0.15f && tRun < 0.6f, $"Passage marche → course progressif : {tRun:0.00} s");
            Check(tStop > 0 && tStop < 0.45f && stopDist < 0.7f, $"Arrêt depuis la course : {tStop:0.00} s, {stopDist * 100:0} cm");
            JitterCheck(run, "course");
            FootSlideCheck(run.Where(x => x.t - run[0].t > 1.2f && x.speed > 0.92f * _motor.hurrySpeed && !x.wall).ToList(), "course");
        }

        // =================================================================================== caméras
        IEnumerator CameraCutTest()
        {
            Section("10. Changer de zone de caméra en marchant (la touche reste enfoncée)");
            // on parcourt la rue en manette ; à chaque coupe, le « joueur » garde le stick figé 0,8 s
            var legs = new[] { "Etape_01", "Etape_03", "Etape_07", "Etape_08", "Etape_11", "Etape_16", "Etape_18", "Etape_21", "Etape_23", "Etape_27", "Etape_28" };
            Teleport(Step("Etape_01") - new Vector3(0, 0, 2.5f), 0f); yield return Settle();
            int cuts = 0, good = 0; float worst = 0; var details = new List<string>();
            bool cut = false; System.Action onCut = () => cut = true;
            CameraDirector.CameraChanged += onCut;
            foreach (var leg in legs.Skip(1))
            {
                Vector3 target = Step(leg);
                var corners = Plan(target);
                if (corners == null) { Note($"pas de chemin vers {leg}"); continue; }
                int idx = 1; float t = 0;
                while (t < 30f && Flat(target - _motor.transform.position).magnitude > 0.7f)
                {
                    var p = _motor.transform.position;
                    while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.5f) idx++;
                    Vector3 dir = Flat(corners[Mathf.Min(idx, corners.Count - 1)] - p).normalized;
                    Vector2 stick = ScreenStick(dir);
                    Stick(stick);
                    if (cut)
                    {
                        cut = false;
                        string zone = CameraDirector.Instance?.CurrentZone ? CameraDirector.Instance.CurrentZone.name : "?";
                        Vector3 before = dir; // là où le joueur allait au moment de la coupe
                        float maxDev = 0; float hold = 0;
                        while (hold < 0.8f) // le joueur garde la même touche
                        {
                            Stick(stick);
                            Vector3 v = Flat(_motor.PlanarVelocity);
                            if (hold > 0.35f && v.magnitude > 0.3f) maxDev = Mathf.Max(maxDev, Vector3.Angle(before, v));
                            if ((_motor.LastCollisionFlags & CollisionFlags.Sides) != 0) break;
                            hold += Time.deltaTime; t += Time.deltaTime;
                            yield return null;
                        }
                        if (maxDev >= 25f)
                            Note($"coupe {zone} @({_motor.transform.position.x:0.0},{_motor.transform.position.y:0.0},{_motor.transform.position.z:0.0}) : voulu {Yaw(before):0}°, vitesse {Yaw(Flat(_motor.PlanarVelocity)):0}° ({_motor.CurrentSpeed:0.0} m/s), cap {_motor.transform.eulerAngles.y:0}°, repère {_motor.BasisYaw:0}° gardé={_motor.IsHoldingBasis}, caméra moteur {_motor.CameraYawDegrees:0}°, image {Yaw(Flat(Camera.main.transform.forward)):0}°, stick ({stick.x:0.00},{stick.y:0.00}), contact mur {(_motor.LastCollisionFlags & CollisionFlags.Sides) != 0}, coins restants {corners.Count - idx}");
                        cuts++; worst = Mathf.Max(worst, maxDev);
                        if (maxDev < 25f) good++;
                        details.Add($"{zone} : {maxDev:0}°");
                        corners = Plan(target) ?? corners; idx = 1;
                    }
                    t += Time.deltaTime;
                    yield return null;
                }
            }
            Stick(Vector2.zero);
            CameraDirector.CameraChanged -= onCut;
            Check(cuts >= 3, $"Coupes de caméra rencontrées en marchant : {cuts}");
            Check(cuts > 0 && worst < 45f, $"Aucune inversion de direction à la coupe (touche gardée 0,8 s) : pire écart {worst:0}° (< 45°), {good}/{cuts} sous 25° — {string.Join(", ", details)}");
            Note("Coupes de moins de 25° : le repère suit la nouvelle caméra tout de suite (virage doux du corps) ; au-delà, l'ancien repère est gardé tant que le joueur pousse dans le même sens.");

            Section("10b. Stabilité à la frontière de deux zones de caméra (sabat / palier)");
            yield return BoundaryDither(record: true);

            // après la coupe, une nouvelle poussée « vers le haut » s'éloigne de la NOUVELLE caméra
            yield return new WaitForSeconds(0.5f);
            var cam = CameraDirector.Instance?.ActiveCamera;
            if (cam != null)
            {
                Teleport(OpenSpot(Step("Etape_28"), 1.6f), 0f); yield return new WaitForSeconds(2.0f);
                Key fk = BestKey(out _);
                Vector3 away = KeyDir(fk); // la direction de l'image que cette touche désigne
                float yawMain = Yaw(away), yawMotorCam = _motor.CameraYawDegrees;
                Press(fk); yield return new WaitForSeconds(0.7f);
                Note($"diag : zone {CameraDirector.Instance?.CurrentZone?.name}, image {yawMain:0}°, caméra vue par le moteur {yawMotorCam:0}°, repère {_motor.BasisYaw:0}°, déplacement {Yaw(Flat(_motor.PlanarVelocity)):0}°, contact mur {(_motor.LastCollisionFlags & CollisionFlags.Sides) != 0}");
                float ang = Vector3.Angle(Flat(_motor.PlanarVelocity), away);
                Press(); yield return new WaitForSeconds(0.4f);
                Check(ang < 15f, $"Après relâchement, la touche {fk} déplace le personnage dans la direction qu'elle désigne à l'image ({ang:0}° d'écart)");
            }
        }

        // =================================================================================== parcours réels
        IEnumerator RouteTests()
        {
            Section("7-9. Ruelles, portes, mobilier, escaliers (parcours réel en manette)");
            yield return Leg("Rue étroite : grande porte → haut des marches", "Etape_01", "Etape_03", stairs: true);
            yield return Leg("Sous le sabat (passage couvert) → palier", "Etape_06", "Etape_08", stairs: true);
            yield return Leg("Palier → impasse (passage étroit)", "Etape_08", "Etape_09");
            yield return Leg("Le passage → la cour des artisans", "Etape_10", "Etape_11");
            yield return Leg("Escalier fleuri : montée pied → palier", "Etape_16", "Etape_17", stairs: true);
            yield return Leg("Escalier fleuri : montée palier → haut", "Etape_17", "Etape_18", stairs: true);
            yield return Leg("Escalier fleuri : descente haut → pied", "Etape_18", "Etape_16", stairs: true);
            yield return Leg("Marches du café (montée)", "Etape_21", "Etape_22", stairs: true);
            yield return Leg("Entre les banquettes et les tables du café", "Etape_22", "Etape_23");
            yield return Leg("Café : vers le cafetier", "Etape_23", "Etape_24");
            yield return Leg("Café : vers la table du thé", "Etape_24", "Etape_25");
            yield return Leg("Café → terrasse", "Etape_25", "Etape_26");
            yield return Leg("Marches du café (descente)", "Etape_22", "Etape_21", stairs: true);
            Check(_reversals == 0, $"Aucun demi-tour involontaire sur l'ensemble des parcours ({_reversals})");
            Note($"Repère gardé après une coupe (décalage > 30° avec l'image, voulu tant que le joueur pousse dans le même sens) : {_mismatch:0.0} s sur {_moving:0.0} s de marche ({100 * _mismatch / Mathf.Max(_moving, 0.01f):0} %)");
        }

        IEnumerator Leg(string label, string from, string to, bool stairs = false)
        {
            Vector3 a = Step(from), b = Step(to);
            Teleport(a, Yaw(Flat(b - a))); yield return Settle();
            var corners = Plan(b);
            if (corners == null) { Check(false, $"{label} : pas de chemin NavMesh"); yield break; }
            _contacts.Clear();
            Begin();
            int idx = 1; float t = 0, stuck = 0, maxStuck = 0, reverse = 0; bool reached = false, counted = false;
            while (t < 25f)
            {
                var p = _motor.transform.position;
                if (Flat(b - p).magnitude < 0.6f && Mathf.Abs(b.y - p.y) < 1.0f) { reached = true; break; }
                while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.45f) idx++;
                Vector3 dir = Flat(corners[Mathf.Min(idx, corners.Count - 1)] - p).normalized;
                Stick(ScreenStick(dir));
                // demi-tour involontaire : le personnage part à l'opposé de là où le joueur veut aller
                var vv = Flat(_motor.PlanarVelocity);
                reverse = vv.magnitude > 0.5f && Vector3.Angle(vv, dir) > 120f ? reverse + Time.deltaTime : 0f;
                if (reverse > 0.2f && !counted) { _reversals++; counted = true; Note($"{label} — DEMI-TOUR involontaire @({_motor.transform.position.x:0.0},{_motor.transform.position.z:0.0})"); }
                if (reverse == 0f) counted = false;
                stuck = (t > 0.5f && _motor.CurrentSpeed < 0.2f) ? stuck + Time.deltaTime : 0f;
                maxStuck = Mathf.Max(maxStuck, stuck);
                if (stuck > 1.5f) { corners = Plan(b) ?? corners; idx = 1; }
                if (stuck > 6f) break;
                t += Time.deltaTime;
                yield return null;
            }
            Stick(Vector2.zero);
            var s = End();
            yield return new WaitForSeconds(0.3f);
            float dist = 0; for (int i = 1; i < s.Count; i++) dist += Flat(s[i].vel).magnitude * (s[i].t - s[i - 1].t);
            var touched = _contacts.Names();
            string touchTxt = touched.Count == 0 ? "aucun contact" : "contacts : " + string.Join(", ", touched.OrderByDescending(k => k.Value).Take(4).Select(k => $"{k.Key} {k.Value:0.0} s"));
            float straight = Flat(b - a).magnitude;
            Check(reached && maxStuck < 0.8f, $"{label} — {(reached ? "atteint" : "NON atteint")} en {t:0.0} s ({dist:0.0} m parcourus pour {straight:0.0} m à vol d'oiseau), blocage maxi {maxStuck:0.0} s ; {touchTxt}");
            {
                float mov = 0, off = 0;
                for (int i = 1; i < s.Count; i++) { if (s[i].speed < 0.4f) continue; float dt = s[i].t - s[i - 1].t; mov += dt; if (s[i].basisOff > 30f) off += dt; }
                if (off > 0.05f) Note($"{label} — commandes décalées de plus de 30° par rapport à l'image pendant {off:0.0} s sur {mov:0.0} s (juste après une coupe)");
                _mismatch += off; _moving += mov;
            }
            if (stairs)
            {
                var moving = s.Where(x => x.speed > 0.3f).ToList();
                float air = 0; for (int i = 1; i < moving.Count; i++) if (!moving[i].grounded) air += moving[i].t - moving[i - 1].t;
                // rebond : la hauteur doit évoluer dans un seul sens sur un escalier (on tolère 2 cm)
                int bounces = 0; float dir = Mathf.Sign(b.y - a.y);
                float extreme = s.Count > 0 ? s[0].y : 0;
                var where = new List<string>();
                foreach (var x in s)
                {
                    if (dir >= 0 ? x.y > extreme : x.y < extreme) extreme = x.y;
                    else if (Mathf.Abs(x.y - extreme) > 0.04f) { bounces++; if (where.Count < 3) where.Add($"{x.y - extreme:+0.00;-0.00} m sur {x.ground} @({x.pos.x:0.0},{x.pos.z:0.0})"); extreme = x.y; }
                }
                if (where.Count > 0) Note($"{label} — rebonds : {string.Join(" ; ", where)}");
                Check(air < 0.15f, $"{label} — reste au sol ({air:0.00} s en l'air), dénivelé {b.y - a.y:+0.00;-0.00} m");
                Check(bounces == 0, $"{label} — pas de rebond vertical ({bounces} retour(s) de plus de 4 cm)");
            }
            SlideCheck(s, label, quiet: true);
            // trace image par image (diagnostic)
            var csv = new StringBuilder("t;x;y;z;yaw;speed;grounded;wall;zone;hold;basisYaw;camYaw;stickX;stickY;ground;ext;relatch;locked");
            csv.AppendLine();
            foreach (var x in s) csv.AppendLine($"{x.t:0.000};{x.pos.x:0.00};{x.pos.y:0.00};{x.pos.z:0.00};{x.yaw:0};{x.speed:0.00};{x.grounded};{x.wall};{x.zone};{x.hold};{x.basisYaw:0};{x.camYaw:0};{x.stick.x:0.00};{x.stick.y:0.00};{x.ground};{x.ext};{x.relatch};{x.locked}");
            File.WriteAllText(Path.Combine(Dir, "trace_" + from + "_" + to + ".csv"), csv.ToString());
        }

        // =================================================================================== 11-12
        IEnumerator InteractionTests()
        {
            Section("11. S'approcher d'un objet interactif");
            var it = FindObjectsByType<DiscoveryInteractable>().OrderBy(x => Vector3.Distance(x.InteractionPosition, Step("Etape_13"))).FirstOrDefault();
            if (it != null)
            {
                Vector3 start = it.InteractionPosition + (Flat(it.InteractionPosition - it.PromptPosition).normalized * 2.5f);
                if (NavMesh.SamplePosition(start, out var hit, 1.5f, NavMesh.AllAreas)) start = hit.position;
                Teleport(start, 0f); yield return Settle();
                var corners = Plan(it.InteractionPosition);
                float t = 0; int idx = 1; float focusAt = -1;
                while (corners != null && t < 10f)
                {
                    var p = _motor.transform.position;
                    if (focusAt < 0 && _interactor.Focus == it) focusAt = t;
                    if (Flat(it.InteractionPosition - p).magnitude < 0.4f) break;
                    while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.4f) idx++;
                    Vector3 d = Flat(corners[Mathf.Min(idx, corners.Count - 1)] - p);
                    // le « joueur » ralentit à l'approche (stick à moitié) pour se placer
                    Stick(ScreenStick(d.normalized) * Mathf.Clamp(d.magnitude, 0.45f, 1f));
                    t += Time.deltaTime; yield return null;
                }
                Stick(Vector2.zero); yield return new WaitForSeconds(0.6f);
                if (focusAt < 0 && _interactor.Focus == it) focusAt = t;
                Check(focusAt >= 0, $"Invite d'interaction proposée en approchant « {it.name} » ({(focusAt >= 0 ? $"à {focusAt:0.0} s" : "jamais")})");
                Check(_motor.CurrentSpeed < 0.05f, "Le personnage s'immobilise sans glisser devant l'objet");
            }
            else Note("aucune découverte trouvée");

            Section("12. Se tourner vers un PNJ");
            var npc = FindObjectsByType<Transform>().Where(x => x.name.StartsWith("PNJ_")).OrderBy(x => Vector3.Distance(x.position, Step("Etape_13"))).FirstOrDefault();
            if (npc != null)
            {
                Vector3 pos = Step("Etape_13");
                Teleport(pos, Yaw(Flat(pos - npc.position))); // dos au PNJ
                yield return Settle();
                Begin();
                float t0 = Time.time;
                _motor.FaceTowards(npc.position);
                while (_motor.IsTurning && Time.time - t0 < 3f) yield return null;
                float dur = Time.time - t0;
                var s = End();
                float err = Vector3.Angle(_motor.transform.forward, Flat(npc.position - _motor.transform.position));
                Check(err < 3f, $"Face à {npc.name} (écart {err:0.0}°)");
                Check(dur > 0.3f && dur < 1.0f, $"Demi-tour vers le PNJ en {dur:0.00} s, sans à-coup (pas maxi {MaxYawStep(s):0.0}°/image)");
            }
            else Note("aucun PNJ trouvé");
        }

        // =================================================================================== vidéo
        IEnumerator VideoPass()
        {
            Time.captureFramerate = 30;
            foreach (var d in Directory.GetDirectories(Dir, "frames_*")) Directory.Delete(d, true);
            IEnumerator Clip(string name, IEnumerator body)
            {
                _frameDir = Path.Combine(Dir, "frames_" + name); Directory.CreateDirectory(_frameDir); _frame = 0;
                yield return body;
                _frameDir = null;
                Note($"clip {name} : {_frame} images");
            }
            Section("Vidéos");
            _rig = _motor.GetComponentInChildren<Animator>();
            _loco = _motor.GetComponentInChildren<HumanoidLocomotion>();
            Vector3 open = OpenSpot(Step("Etape_28"), 2.5f);
            Teleport(open, 0f); yield return new WaitForSeconds(4f); // titre du chapitre et caméra posés
            yield return SideCloseup();   // même plan de profil que la version précédente : comparaison avant / après

            // --- gros plan (caméra qui suit de trois quarts) : la qualité de l'animation
            yield return Closeup("01_attente_depart_ligne_arret", open, () => Scripted(new[] { (Key.None, 2.0f), (Key.W, 2.4f), (Key.None, 1.6f) }));
            // pivots depuis l'arrêt : le joueur pousse à gauche, à droite, puis vers l'arrière, et relâche après le premier pas
            yield return Closeup("02_pivots_sur_place", open, () => Scripted(new[] { (Key.None, 0.8f), (Key.A, 0.45f), (Key.None, 1.2f), (Key.D, 0.45f), (Key.None, 1.2f), (Key.W, 0.5f), (Key.None, 1.2f), (Key.S, 0.6f), (Key.None, 1.6f) }));
            yield return Closeup("03_virages_en_marchant", open, () => Scripted(new[] { (Key.W, 1.1f), (Key.D, 1.1f), (Key.W, 1.0f), (Key.A, 1.1f), (Key.None, 1.2f) }));
            yield return Closeup("04_cercle", open, () => Circle(6f, 70f));
            yield return Closeup("05_demi_tour_en_marchant", open, () => Scripted(new[] { (Key.W, 1.3f), (Key.S, 1.6f), (Key.None, 1.2f) }));
            Vector3 longRun = FarthestPair(out Vector3 runEnd);
            yield return Closeup("06_marche_course_marche_arret", longRun, () => WalkRunTo(runEnd));
            yield return Closeup("07_course_virages_arret", longRun, () => Keys((new[] { Key.None }, 0.6f), (new[] { RunKey(runEnd) }, 0.6f), (new[] { RunKey(runEnd), Key.LeftShift }, 1.0f),
                (new[] { RunKey(runEnd), SideKey(runEnd), Key.LeftShift }, 0.7f), (new[] { RunKey(runEnd), Key.LeftShift }, 0.6f), (new[] { Key.None }, 1.6f)));

            // --- caméras du jeu : ce que voit le joueur
            yield return LegVideoStart("Etape_16", "Etape_18");
            yield return Clip("08_jeu_escalier_montee", LegVideo(Step("Etape_18")));
            yield return LegVideoStart("Etape_18", "Etape_16");
            yield return Clip("09_jeu_escalier_descente", LegVideo(Step("Etape_16")));
            yield return LegVideoStart("Etape_01", "Etape_08");
            yield return Clip("10_jeu_rue_etroite_sabat", LegVideo(Step("Etape_08")));
            yield return LegVideoStart("Etape_22", "Etape_25");
            yield return Clip("11_jeu_cafe_mobilier", LegVideo(Step("Etape_25")));
            yield return Clip("12_jeu_frontiere_sabat_palier", BoundaryDither(record: false));
            // --- caméra du jeu, terrain dégagé : les huit directions, une boucle, puis marche → course → marche
            Teleport(open, Yaw(KeyDir(Key.W))); yield return Settle();
            yield return Clip("13_jeu_directions_diagonales_cercle", Directions());
            // --- interactions : une découverte (E, lecture, E pour fermer), puis un passage (porte / escalier avec fondu)
            yield return Clip("14_jeu_interaction_decouverte", ApproachAndUse(FindObjectsByType<DiscoveryInteractable>().OrderBy(x => Vector3.Distance(x.InteractionPosition, Step("Etape_13"))).FirstOrDefault(), true));
            // la porte bleue de la rue (seule porte interactive de la scène) : s'approcher, E, lire, refermer, repartir
            var porte = FindObjectsByType<DiscoveryInteractable>().FirstOrDefault(x => x.name.Contains("PorteBleue"));
            yield return Clip("15_jeu_porte_bleue", ApproachAndUse(porte, true));
            Time.captureFramerate = 0;
        }

        IEnumerator Directions()
        {
            yield return Keys((new[] { Key.None }, 1.0f), (new[] { Key.W }, 1.3f), (new[] { Key.None }, 0.7f), (new[] { Key.S }, 1.3f), (new[] { Key.None }, 0.7f),
                (new[] { Key.A }, 1.3f), (new[] { Key.None }, 0.7f), (new[] { Key.D }, 1.3f), (new[] { Key.None }, 0.7f),
                (new[] { Key.W, Key.D }, 1.2f), (new[] { Key.None }, 0.6f), (new[] { Key.S, Key.A }, 1.2f), (new[] { Key.None }, 0.6f),
                (new[] { Key.UpArrow }, 0.9f), (new[] { Key.LeftArrow }, 0.9f), (new[] { Key.None }, 0.8f));
            yield return Circle(5f, 80f);
            yield return Keys((new[] { Key.W }, 0.8f), (new[] { Key.W, Key.LeftShift }, 1.4f), (new[] { Key.W }, 0.8f), (new[] { Key.None }, 1.2f));
        }

        /// <summary>Le joueur marche jusqu'à l'objet (au stick, selon l'image), appuie sur E, attend, referme si besoin.</summary>
        IEnumerator ApproachAndUse(Interactable it, bool closeAfter)
        {
            if (it == null) { Note("aucun objet interactif trouvé pour la vidéo"); yield break; }
            Vector3 start = it.InteractionPosition + Flat(it.InteractionPosition - it.PromptPosition).normalized * 3f;
            if (NavMesh.SamplePosition(start, out var hit, 2f, NavMesh.AllAreas)) start = hit.position;
            Teleport(start, Yaw(Flat(it.InteractionPosition - start))); yield return Settle();
            var corners = Plan(it.InteractionPosition); int idx = 1; float t = 0;
            while (corners != null && t < 12f && _interactor.Focus != it)
            {
                var p = _motor.transform.position;
                while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.4f) idx++;
                Vector3 d = Flat(corners[Mathf.Min(idx, corners.Count - 1)] - p);
                Stick(ScreenStick(d.normalized) * Mathf.Clamp(d.magnitude, 0.6f, 1f));
                t += Time.deltaTime; yield return null;
            }
            Stick(Vector2.zero); yield return new WaitForSeconds(0.6f);
            bool focused = _interactor.Focus == it;
            int passages0 = PortesDeTunisie.SidiBou.PassageFondu.Compteur;
            Press(Key.E); yield return null; yield return null; Press();
            yield return new WaitForSeconds(3.5f);
            if (closeAfter) { Press(Key.E); yield return null; yield return null; Press(); yield return new WaitForSeconds(2.5f); }
            Check(focused, $"Vidéo : invite proposée en approchant « {it.name} »");
            if (!closeAfter) Check(PortesDeTunisie.SidiBou.PassageFondu.Compteur > passages0, $"Vidéo : passage « {it.name} » franchi");
            Check(!GameState.GameplayLocked, "Vidéo : le contrôle revient au joueur après l'interaction");
            // le joueur repart après l'interaction
            yield return Keys((new[] { Key.W }, 1.2f), (new[] { Key.None }, 1.0f));
        }

        int _superSize = 1;

        /// <summary>
        /// Passe « regard » : le personnage filmé de près, en 2× (pantalon, jambes, bras, pieds). Caméra posée à un angle
        /// fixe dans le monde par rapport au cap de départ (les virages se voient), elle suit la position en douceur.
        /// </summary>
        IEnumerator LookPass()
        {
            Time.captureFramerate = 30; _superSize = 2;
            foreach (var d in Directory.GetDirectories(Dir, "frames_look_*")) Directory.Delete(d, true);
            _rig = _motor.GetComponentInChildren<Animator>();
            _loco = _motor.GetComponentInChildren<HumanoidLocomotion>();
            Vector3 open = OpenSpot(Step("Etape_28"), 2.5f);
            Teleport(open, 0f); yield return new WaitForSeconds(4f);
            Key k = BestKey(out _);
            float yaw0 = Yaw(KeyDir(k));
            // 1-3. immobile : face, profil, dos (3 s chacun, après 2 s d'attente pour que le fondu soit fini)
            foreach (var (name, ang) in new[] { ("look_01_immobile_face", 0f), ("look_02_immobile_profil", 90f), ("look_03_immobile_dos", 180f) })
                yield return Look(name, open, yaw0, ang, 3.6f, 0.95f, () => Wait(3f));
            // 4. marche vue de profil, puis de face (caméra devant qui recule)
            yield return Look("look_04_marche_profil", open, yaw0, 90f, 3.8f, 0.95f, () => Scripted(new[] { (Key.None, 0.6f), (k, 3.0f), (Key.None, 2.0f) }));
            yield return Look("look_05_marche_face", open, yaw0, 0f, 3.8f, 0.95f, () => Scripted(new[] { (Key.None, 0.6f), (k, 3.0f), (Key.None, 2.0f) }));
            // 6. course de profil
            Vector3 longRun = FarthestPair(out Vector3 runEnd);
            Key rk = RunKey(runEnd);
            yield return Look("look_06_course_profil", longRun, Yaw(KeyDir(rk)), 90f, 3.8f, 0.95f, () => Scripted(new[] { (Key.None, 0.6f), (rk, 0.8f), (Key.LeftShift, 2.2f), (Key.None, 2.2f) }));
            // 7. virages : quart de tour à droite, à gauche, demi-tour, depuis l'arrêt et en marchant
            Key side = BestPerpendicular(k);
            yield return Look("look_07_virages", open, yaw0, 135f, 3.8f, 0.95f, () => Scripted(new[] { (Key.None, 0.8f), (side, 0.9f), (Key.None, 1.2f), (Opposite(side), 0.9f), (Key.None, 1.2f), (k, 1.0f), (Opposite(k), 1.2f), (Key.None, 2.0f) }));
            // 8. retour à l'attente après la marche et après la course (profil, plan serré, 3 s d'immobilité)
            yield return Look("look_08_retour_attente", open, yaw0, 60f, 3.8f, 0.95f, () => Scripted(new[] { (k, 1.6f), (Key.None, 3.0f), (Opposite(k), 0.8f), (Key.LeftShift, 0.8f), (Key.None, 3.0f) }));
            Time.captureFramerate = 0; _superSize = 1;
        }

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Look(string name, Vector3 spot, float yaw0, float angle, float dist, float height, System.Func<IEnumerator> body)
        {
            Teleport(spot, yaw0); yield return new WaitForSeconds(2.0f);
            var camGo = new GameObject("~CameraRegard");
            var cam = camGo.AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 35; cam.nearClipPlane = 0.05f;
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            Vector3 dir = Quaternion.Euler(0, yaw0 + angle, 0) * Vector3.forward;
            Vector3 focus = _motor.transform.position + Vector3.up * height;
            bool run = true;
            IEnumerator Follow()
            {
                while (run)
                {
                    focus = Vector3.Lerp(focus, _motor.transform.position + Vector3.up * height, 1f - Mathf.Exp(-6f * Time.deltaTime));
                    // la caméra passe devant un mur ou un muret qui la masquerait
                    Vector3 off = dir * dist + Vector3.up * 0.15f;
                    bool hidden = Physics.SphereCast(focus, 0.15f, off.normalized, out var hit, off.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !hit.collider.transform.IsChildOf(_motor.transform);
                    cam.transform.position = hidden ? focus + off.normalized * Mathf.Max(1.2f, hit.distance - 0.1f) : focus + off;
                    cam.transform.LookAt(focus);
                    yield return null;
                }
            }
            StartCoroutine(Follow());
            yield return null;
            yield return Clip0(name, body());
            run = false;
            Destroy(camGo);
        }

        IEnumerator Scripted((Key key, float dur)[] steps)
        {
            Key held = Key.None;
            foreach (var (key, dur) in steps)
            {
                if (key == Key.LeftShift) Press(held, Key.LeftShift);
                else { held = key; if (key == Key.None) Press(); else Press(key); }
                yield return new WaitForSeconds(dur);
            }
            Press();
        }

        /// <summary>Gros plan de profil : caméra qui suit le personnage à 2,6 m sur le côté (marche, course, arrêt).</summary>
        IEnumerator SideCloseup()
        {
            Vector3 spot = OpenSpot(Step("Etape_28"), 2.5f);
            Teleport(spot, 0f); yield return Settle();
            var camGo = new GameObject("~CameraProfil");
            var cam = camGo.AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 38; cam.nearClipPlane = 0.05f;
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            Key k = BestKey(out _);
            Vector3 dir = KeyDir(k);
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            System.Func<IEnumerator> follow = null;
            bool run = true;
            IEnumerator Follow()
            {
                while (run)
                {
                    var p = _motor.transform.position + Vector3.up * 0.95f;
                    cam.transform.position = p + side * 2.6f + Vector3.up * 0.15f;
                    cam.transform.LookAt(p);
                    yield return null;
                }
            }
            StartCoroutine(Follow());
            _rig = _motor.GetComponentInChildren<Animator>();
            yield return Clip0("0_profil_marche_course", Scripted(new[] { (k, 1.8f), (Key.LeftShift, 1.4f), (Key.None, 1.2f) }));
            if (_rig != null)
            {
                var st = _rig.GetCurrentAnimatorStateInfo(0);
                Note($"Animator : contrôleur {(_rig.runtimeAnimatorController ? _rig.runtimeAnimatorController.name : "AUCUN")}, humanoïde {_rig.isHuman}, avatar {(_rig.avatar ? _rig.avatar.name : "aucun")}, état {st.shortNameHash}, temps {st.normalizedTime:0.00}, vitesse param {_rig.GetFloat("Speed"):0.00}");
            }
            run = false;
            Destroy(camGo);
        }

        HumanoidLocomotion _loco;

        /// <summary>Gros plan : caméra de trois quarts arrière qui suit le personnage en douceur (2,4 m derrière, 2 m de côté),
        /// orientation fixe dans le monde pour que les virages se voient.</summary>
        IEnumerator Closeup(string name, Vector3 spot, System.Func<IEnumerator> body)
        {
            Teleport(spot, Yaw(KeyDir(Key.W))); yield return Settle();
            var camGo = new GameObject("~CameraGrosPlan");
            var cam = camGo.AddComponent<Camera>(); cam.depth = 50; cam.fieldOfView = 40; cam.nearClipPlane = 0.05f;
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            Vector3 f = KeyDir(Key.W), r = Vector3.Cross(Vector3.up, f);
            Vector3 offset = -f * 2.6f + r * 2.2f + Vector3.up * 0.55f;
            Vector3 focus = _motor.transform.position + Vector3.up * 1.0f;
            bool run = true;
            IEnumerator Follow()
            {
                while (run)
                {
                    focus = Vector3.Lerp(focus, _motor.transform.position + Vector3.up * 1.0f, 1f - Mathf.Exp(-5f * Time.deltaTime));
                    // la caméra d'essai ne traverse pas les murs : elle se rapproche si quelque chose est entre elle et le personnage
                    Vector3 want = focus + offset;
                    cam.transform.position = Physics.SphereCast(focus, 0.2f, offset.normalized, out var hit, offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !hit.collider.transform.IsChildOf(_motor.transform) ? focus + offset.normalized * Mathf.Max(0.8f, hit.distance - 0.1f) : want;
                    cam.transform.LookAt(focus);
                    yield return null;
                }
            }
            StartCoroutine(Follow());
            yield return Clip0(name, body());
            if (_loco) Note($"{name} : cadence finale ×{_loco.Cadence:0.00}");
            run = false;
            Destroy(camGo);
        }

        IEnumerator Circle(float duration, float degPerSec)
        {
            float a0 = Time.time;
            while (Time.time - a0 < duration)
            {
                float a = (Time.time - a0) * degPerSec * Mathf.Deg2Rad;
                Stick(new Vector2(Mathf.Sin(a), Mathf.Cos(a)));
                yield return null;
            }
            Stick(Vector2.zero);
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator Keys(params (Key[] keys, float dur)[] steps)
        {
            foreach (var (keys, dur) in steps) { Press(keys); yield return new WaitForSeconds(dur); }
            Press();
        }

        Key RunKey(Vector3 end)
        {
            Vector3 d = Flat(end - _motor.transform.position).normalized;
            return new[] { Key.W, Key.D, Key.S, Key.A }.OrderByDescending(k => Vector3.Dot(KeyDir(k), d)).First();
        }
        Key SideKey(Vector3 end) => BestPerpendicular(RunKey(end));

        /// <summary>La plus longue ligne droite dégagée autour du belvédère (pour courir sans buter dans un mur).</summary>
        Vector3 FarthestPair(out Vector3 end)
        {
            Vector3 c = OpenSpot(Step("Etape_28"), 2.5f);
            Teleport(c, 0f);
            float best = -1; Vector3 bd = Vector3.forward; float back = 0;
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                float fw = FreeDistance(d), bw = FreeDistance(-d);
                if (fw + bw > best) { best = fw + bw; bd = d; back = bw; }
            }
            Vector3 start = c - bd * Mathf.Max(0f, back - 0.9f);
            end = start + bd * Mathf.Max(2f, best - 1.8f);
            Note($"Ligne droite pour la course : {best - 1.8f:0.0} m");
            return start;
        }

        void StickRun(Vector2 v, bool run) { _lastStick = Vector2.ClampMagnitude(v, 1f); InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = _lastStick, rightTrigger = run ? 1f : 0f }); }

        /// <summary>Attente, marche, course, retour à la marche avant le bout de la ligne, arrêt.</summary>
        IEnumerator WalkRunTo(Vector3 end)
        {
            yield return new WaitForSeconds(0.8f);
            float t = 0;
            while (Flat(end - _motor.transform.position).magnitude > 0.5f && t < 12f)
            {
                float left = Flat(end - _motor.transform.position).magnitude;
                bool run = t > 1.6f && left > 3.2f;
                StickRun(ScreenStick(Flat(end - _motor.transform.position).normalized), run);
                if (left < 1.4f && t > 1.6f) break;   // on lâche : arrêt naturel juste avant le bout
                t += Time.deltaTime; yield return null;
            }
            StickRun(Vector2.zero, false);
            yield return new WaitForSeconds(1.6f);
        }

        /// <summary>
        /// Frontière de deux zones de caméra (sabat → palier) : on repère l'endroit exact de la coupe, puis le joueur
        /// piétine autour (avant / arrière toutes les 0,45 s) et longe la frontière lentement. Chaque coupe est comptée :
        /// une hystérésis correcte n'en laisse passer qu'aux franchissements francs.
        /// </summary>
        IEnumerator BoundaryDither(bool record)
        {
            Vector3 a = Step("Etape_06"), b = Step("Etape_08");
            Teleport(a, Yaw(Flat(b - a))); yield return Settle();
            var cuts = new List<float>();
            System.Action onCut = () => cuts.Add(Time.time);
            CameraDirector.CameraChanged += onCut;
            var start = CameraDirector.Instance ? CameraDirector.Instance.CurrentZone : null;
            var corners = Plan(b); int idx = 1; float t = 0;
            Vector3 at = Vector3.zero, dir = Vector3.forward;
            while (corners != null && t < 15f)
            {
                var p = _motor.transform.position;
                while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.45f) idx++;
                dir = Flat(corners[Mathf.Min(idx, corners.Count - 1)] - p).normalized;
                Stick(ScreenStick(dir));
                var cz = CameraDirector.Instance ? CameraDirector.Instance.CurrentZone : null;
                if (cz != start && cz != null && !cz.name.Contains("Palier")) start = cz;   // frontière visée : → palier
                else if (cz != start && cz != null) { at = p; break; }
                t += Time.deltaTime; yield return null;
            }
            Stick(Vector2.zero);
            if (at == Vector3.zero) { CameraDirector.CameraChanged -= onCut; Note("frontière de caméra introuvable sur sabat → palier"); yield break; }
            string zA = start ? start.name : "?", zB = CameraDirector.Instance.CurrentZone.name;
            yield return new WaitForSeconds(0.6f);
            cuts.Clear();
            // piétinement : départ 0,3 m avant la frontière, avant / arrière (± 0,5 m)
            Teleport(at - dir * 0.3f, Yaw(dir)); yield return new WaitForSeconds(2.0f);
            cuts.Clear();
            float t0 = Time.time; int flips = 0;
            Vector3 world = dir;
            Vector2 fixedStick = RawStick(world);   // la touche reste la même : le joueur ne réajuste pas à chaque coupe
            while (Time.time - t0 < 6f)
            {
                bool fwd = ((int)((Time.time - t0) / 0.45f)) % 2 == 0;
                Stick(fwd ? fixedStick * 0.6f : -fixedStick * 0.6f);
                if (fwd != (((int)((Time.time - t0 - Time.deltaTime) / 0.45f)) % 2 == 0)) flips++;
                yield return null;
            }
            Stick(Vector2.zero); yield return new WaitForSeconds(0.8f);
            var ditherCuts = new List<float>(cuts); cuts.Clear();
            // longer la frontière : à 15 cm du côté de départ, lentement, dans les deux sens
            Teleport(at - dir * 0.15f, Yaw(Vector3.Cross(Vector3.up, dir))); yield return new WaitForSeconds(2.0f);
            cuts.Clear();
            Vector3 along = Vector3.Cross(Vector3.up, dir);
            Vector2 alongStick = RawStick(along);
            t0 = Time.time;
            while (Time.time - t0 < 4f) { Stick((Time.time - t0 < 2f ? alongStick : -alongStick) * 0.5f); yield return null; }
            Stick(Vector2.zero); yield return new WaitForSeconds(0.8f);
            var alongCuts = new List<float>(cuts);
            CameraDirector.CameraChanged -= onCut;
            float minGap(List<float> c) { float m = 99f; for (int i = 1; i < c.Count; i++) m = Mathf.Min(m, c[i] - c[i - 1]); return m; }
            string txt = $"{zA} → {zB} @({at.x:0.0},{at.y:0.0},{at.z:0.0}) : piétinement 6 s ({flips} allers-retours de ±0,5 m) → {ditherCuts.Count} coupe(s), écart mini {(ditherCuts.Count > 1 ? $"{minGap(ditherCuts):0.0} s" : "—")} ; longer la frontière 4 s → {alongCuts.Count} coupe(s)";
            if (record)
            {
                Check(ditherCuts.Count <= 4 && (ditherCuts.Count < 2 || minGap(ditherCuts) >= 0.8f), $"Piétiner sur la frontière ne fait pas clignoter la caméra — {txt}");
                Check(alongCuts.Count <= 1, $"Longer la frontière sans la franchir ne coupe pas — {alongCuts.Count} coupe(s)");
            }
            else Note(txt);
        }

        IEnumerator Clip0(string name, IEnumerator body)
        {
            _frameDir = Path.Combine(Dir, "frames_" + name); Directory.CreateDirectory(_frameDir); _frame = 0;
            yield return body;
            _frameDir = null;
            Note($"clip {name} : {_frame} images");
        }

        IEnumerator LegVideoStart(string from, string to)
        {
            Vector3 a = Step(from), b = Step(to);
            Teleport(a, Yaw(Flat(b - a))); yield return Settle();
        }

        IEnumerator LegVideo(Vector3 b)
        {
            var corners = Plan(b); int idx = 1; float t = 0;
            while (corners != null && t < 25f && Flat(b - _motor.transform.position).magnitude > 0.6f)
            {
                var p = _motor.transform.position;
                while (idx < corners.Count - 1 && Flat(corners[idx] - p).magnitude < 0.45f) idx++;
                Stick(ScreenStick(Flat(corners[Mathf.Min(idx, corners.Count - 1)] - p).normalized));
                t += Time.deltaTime; yield return null;
            }
            Stick(Vector2.zero); yield return new WaitForSeconds(0.8f);
        }

        // =================================================================================== mesures
        void Begin() { _rec.Clear(); _recording = true; }
        List<Sample> End() { _recording = false; return new List<Sample>(_rec); }

        static float MaxYawStep(List<Sample> s)
        {
            float m = 0; for (int i = 1; i < s.Count; i++) m = Mathf.Max(m, Mathf.Abs(Mathf.DeltaAngle(s[i - 1].yaw, s[i].yaw)));
            return m;
        }

        void JitterCheck(List<Sample> s, string what)
        {
            // tremblement = le sens de rotation s'inverse alors que le corps tourne vraiment (> 15 °/s)
            int flips = 0; float last = 0;
            foreach (var x in s)
            {
                if (Mathf.Abs(x.yawRate) < 15f) continue;
                if (last != 0 && Mathf.Sign(x.yawRate) != Mathf.Sign(last)) flips++;
                last = x.yawRate;
            }
            Check(flips <= 1, $"Pas de tremblement de rotation ({what}) : {flips} inversion(s) du sens de rotation");
        }

        void SlideCheck(List<Sample> s, string what, bool quiet = false)
        {
            // glissade = le corps avance de travers (> 25° entre le regard et le déplacement) sans mur pour l'expliquer
            float moving = 0, side = 0;
            for (int i = 1; i < s.Count; i++)
            {
                if (s[i].speed < 0.4f) continue;
                float dt = s[i].t - s[i - 1].t; moving += dt;
                if (!s[i].wall && Vector3.Angle(Flat(s[i].vel), Flat(s[i].fwd)) > 25f) side += dt;
            }
            float pct = moving > 0 ? side / moving : 0;
            if (quiet && pct < 0.05f) return;
            Check(pct < 0.05f, $"Pas de glissade de côté ({what}) : {pct * 100:0} % du temps en mouvement");
        }

        // =================================================================================== entrées
        void Press(params Key[] keys)
        {
            var ks = keys.Where(k => k != Key.None).ToArray();
            InputSystem.QueueStateEvent(_kb, ks.Length == 0 ? new KeyboardState() : new KeyboardState(ks));
        }

        Vector2 _lastStick;
        void Stick(Vector2 v) { _lastStick = Vector2.ClampMagnitude(v, 1f); InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = _lastStick }); }

        float _mismatch, _moving; int _reversals;
        float _steer; // correction d'un joueur qui voit son personnage dévier et ajuste le stick
        /// <summary>Ce qu'un joueur pousserait pour aller dans une direction du monde, d'après l'image affichée, en corrigeant
        /// peu à peu l'écart observé entre où il veut aller et où le personnage va réellement (réflexe humain, ~0,3 s).</summary>
        Vector2 ScreenStick(Vector3 worldDir)
        {
            var v = Flat(_motor.PlanarVelocity);
            if (v.magnitude > 0.5f && worldDir.sqrMagnitude > 0.01f)
                _steer = Mathf.Clamp(_steer + Vector3.SignedAngle(v, worldDir, Vector3.up) * 3f * Time.deltaTime, -90f, 90f);
            else _steer = Mathf.MoveTowards(_steer, 0f, 180f * Time.deltaTime);
            return RawStick(Quaternion.Euler(0, _steer, 0) * worldDir);
        }

        static Vector2 RawStick(Vector3 worldDir)
        {
            var cam = Camera.main;
            Vector3 f = cam ? cam.transform.forward : Vector3.forward; f.y = 0;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            var local = Quaternion.Inverse(Quaternion.LookRotation(f.normalized)) * worldDir;
            return new Vector2(local.x, local.z).normalized;
        }

        static Vector3 KeyDir(Key k)
        {
            var cam = Camera.main;
            Vector3 f = cam ? cam.transform.forward : Vector3.forward; f.y = 0; f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);
            return k switch { Key.W => f, Key.S => -f, Key.D => r, Key.A => -r, _ => Vector3.zero };
        }

        float FreeDistance(Vector3 dir)
        {
            var p = _motor.transform.position;
            Vector3 p1 = p + Vector3.up * (_cc.radius + 0.35f), p2 = p + Vector3.up * (_cc.height - _cc.radius);
            return Physics.CapsuleCast(p1, p2, _cc.radius * 0.9f, dir, out var h, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.distance : 12f;
        }

        Key BestKey(out float free)
        {
            var keys = new[] { Key.W, Key.D, Key.S, Key.A };
            var best = keys.OrderByDescending(k => FreeDistance(KeyDir(k)) + FreeDistance(KeyDir(BestPerpendicularRaw(k))) * 0.3f).First();
            free = FreeDistance(KeyDir(best));
            return best;
        }

        Key BestPerpendicularRaw(Key k) => (k == Key.W || k == Key.S) ? (FreeDistance(KeyDir(Key.D)) >= FreeDistance(KeyDir(Key.A)) ? Key.D : Key.A)
                                                                      : (FreeDistance(KeyDir(Key.W)) >= FreeDistance(KeyDir(Key.S)) ? Key.W : Key.S);
        Key BestPerpendicular(Key k) => BestPerpendicularRaw(k);
        static Key Opposite(Key k) => k switch { Key.W => Key.S, Key.S => Key.W, Key.A => Key.D, _ => Key.A };

        // =================================================================================== outils
        void Teleport(Vector3 pos, float yaw)
        {
            Press(); Stick(Vector2.zero); _steer = 0f;
            if (NavMesh.SamplePosition(pos, out var h, 1.5f, NavMesh.AllAreas)) pos = h.position;
            _cc.enabled = false; _motor.transform.SetPositionAndRotation(pos + Vector3.up * 0.05f, Quaternion.Euler(0, yaw, 0)); _cc.enabled = true;
            _motor.ResetMotion();
        }

        /// <summary>Le point le plus dégagé autour de <paramref name="c"/> (cercle libre de rayon <paramref name="need"/> si possible).</summary>
        Vector3 OpenSpot(Vector3 c, float need)
        {
            Vector3 best = c; float bestFree = -1;
            for (int ring = 0; ring <= 4; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 12); k++)
                {
                    float a = k * 30f * Mathf.Deg2Rad;
                    Vector3 p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * ring * 0.75f;
                    if (!NavMesh.SamplePosition(p, out var h, 0.5f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - c.y) > 0.3f) continue;
                    if (!NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas)) continue;
                    if (e.distance > bestFree) { bestFree = e.distance; best = h.position; }
                    if (bestFree >= need) return best;
                }
            return best;
        }

        IEnumerator Settle() { yield return new WaitForSeconds(2.0f); } // la caméra se pose (fondu de 1,5 s)

        List<Vector3> Plan(Vector3 target)
        {
            if (!NavMesh.SamplePosition(_motor.transform.position, out var a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(target, out var b, 2f, NavMesh.AllAreas)) return null;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return null;
            var l = path.corners.ToList(); l.Add(target); return l;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        void Finish()
        {
            Time.captureFramerate = 0;
            Press(); Stick(Vector2.zero); _steer = 0f;
            Section("Console");
            Check(_console.Count == 0, $"Aucune erreur console ({_console.Count})");
            foreach (var c in _console.Distinct().Take(15)) Note(c.Replace("|", "/"));
            _log.Insert(0, $"RÉSULTAT : {_pass} PASS / {_fail} FAIL\n\n");
            File.WriteAllText(Path.Combine(Dir, _video ? "report_video.md" : "report.md"), _log.ToString());
            Application.logMessageReceived -= OnLog;
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            UnityEditor.EditorApplication.ExitPlaymode();
        }

        class Contacts : MonoBehaviour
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

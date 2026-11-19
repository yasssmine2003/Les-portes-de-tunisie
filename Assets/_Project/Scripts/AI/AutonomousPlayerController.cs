using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie.AI
{
    /// <summary>
    /// Autonomous exploration: an AI takes the controls of the existing Bey and visits the Medina along an
    /// <see cref="ExplorationRoute"/>. It plans paths on the runtime NavMesh, but moves the character only through
    /// <see cref="PlayerMotor.SetExternalVelocity"/> (same acceleration, rotation, CharacterController collisions as the player),
    /// triggers camera zones by walking through them, and uses discoveries through the PlayerInteractor and the Interact action.
    ///
    /// F6 start (or resume) · F7 pause / resume (manual controls work while paused) · F8 stop and give the controls back.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class AutonomousPlayerController : MonoBehaviour
    {
        public enum State { Idle, Preparing, Running, Paused, Finished }

        [Header("References (found automatically when empty)")]
        public ExplorationRoute route;
        public PlayerMotor motor;
        public PlayerInteractor interactor;

        [Header("Pace")]
        [Tooltip("Calm exploration pace between landmarks (m/s). The manual walk is 1.9, hurry 3.4.")]
        public float cruiseSpeed = 2.1f;
        [Tooltip("Distance ahead on the path the Bey steers towards: higher = rounder, more natural corners.")]
        public float lookAhead = 1.25f;
        [Tooltip("Slows down in sharp turns (fraction of the speed kept at 90 degrees).")]
        [Range(0.2f, 1f)] public float turnSlowdown = 0.5f;
        [Tooltip("Turn rate when facing a landmark (degrees per second).")]
        public float observeTurnRate = 140f;

        [Header("Recovery")]
        [Tooltip("Less than this displacement (m) over the window while walking = stuck.")]
        public float stuckDistance = 0.18f;
        public float stuckWindow = 1.2f;
        public int maxRecoveries = 4;
        [Tooltip("Re-plan when this far from the planned path (m).")]
        public float offPathDistance = 1.4f;

        public State Current { get; private set; } = State.Idle;
        public ExplorationWaypoint Destination { get; private set; }
        public string Activity { get; private set; } = "";
        public string LastReportPath { get; private set; }

        MedinaNavigationManager _nav;
        AutonomousInteractionHandler _interaction;
        ExplorationReport _report;
        AutonomousExplorationHUD _hud;
        Coroutine _run;
        bool _pauseRequested;
        bool _quitWhenDone;

        // steering state
        readonly List<Vector3> _path = new();
        int _seg;
        bool _wantMove;
        float _visTimer;
        bool _visible = true;
        float _wallTimer, _stopTimer;
        Vector3 _nudge;

        void Awake()
        {
            _nav = Get<MedinaNavigationManager>();
            _interaction = Get<AutonomousInteractionHandler>();
            _report = Get<ExplorationReport>();
            _hud = Get<AutonomousExplorationHUD>();
        }

        T Get<T>() where T : Component => TryGetComponent(out T c) ? c : gameObject.AddComponent<T>();

        void Start()
        {
            if (motor == null) motor = FindAnyObjectByType<PlayerMotor>();
            if (interactor == null && motor != null) interactor = motor.GetComponent<PlayerInteractor>();
            if (route == null) route = GetComponentInChildren<ExplorationRoute>();
            if (route == null) route = FindAnyObjectByType<ExplorationRoute>();
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(AutoStartFlag, false))
            {
                UnityEditor.SessionState.SetBool(AutoStartFlag, false);
                _quitWhenDone = true;
                Application.runInBackground = true;
                StartExploration();
            }
#endif
        }

        public const string AutoStartFlag = "PortesDeTunisie.AutonomousExploration.AutoStart";

        // ------------------------------------------------------------------ controls
        void Update()
        {
            var input = InputReader.Instance;
            if (input != null)
            {
                if (input.AutoStartPressed) { if (Current == State.Paused) Resume(); else if (Current == State.Idle || Current == State.Finished) StartExploration(); }
                if (input.AutoPausePressed) { if (Current == State.Running) Pause(); else if (Current == State.Paused) Resume(); }
                if (input.AutoStopPressed && Current != State.Idle && Current != State.Finished) StopExploration("arrêtée par le joueur (F8)");
            }
            if (Current == State.Running || Current == State.Paused)
                _hud.Set(Destination != null ? Destination.displayName : "", Current == State.Paused ? "En pause" : (_interaction.Status != "" ? _interaction.Status : Activity), Current == State.Paused);
        }

        public void StartExploration()
        {
            if (motor == null || route == null)
            {
                Debug.LogWarning("[Exploration] No player or no ExplorationRoute in the scene: run Tools ▸ Portes de Tunisie ▸ Install Autonomous Exploration.");
                return;
            }
            _run = StartCoroutine(RunRoute());
        }

        public void Pause()
        {
            if (Current != State.Running) return;
            _pauseRequested = true;
            Current = State.Paused;
            motor.SetExternalControl(false);   // the human can walk around meanwhile
            Activity = "En pause";
        }

        public void Resume()
        {
            if (Current != State.Paused) return;
            _pauseRequested = false;
            Current = State.Running;
            motor.SetExternalControl(true);
        }

        public void StopExploration(string reason)
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            StopAllCoroutines();
            Finish(reason);
        }

        void Finish(string reason)
        {
            if (motor != null) motor.SetExternalControl(false);
            _wantMove = false;
            Current = State.Finished;
            Destination = null;
            var ids = Interactable.All.OfType<DiscoveryInteractable>().Where(d => d.discovery != null).Select(d => d.discovery.id).Distinct().ToList();
            LastReportPath = _report.Write(reason, ids);
            _hud.Set("", "Exploration terminée — rapport enregistré", false);
            StartCoroutine(HideHudLater());
#if UNITY_EDITOR
            if (_quitWhenDone) UnityEditor.EditorApplication.ExitPlaymode();
#endif
        }

        IEnumerator HideHudLater() { yield return new WaitForSeconds(4f); if (Current == State.Finished) _hud.Show(false); }

        // ------------------------------------------------------------------ route
        IEnumerator RunRoute()
        {
            Current = State.Preparing;
            _hud.Show(true);
            _hud.Set("", "Préparation de la navigation…", false);
            _nav.EnsureBuilt();
            while (!_nav.IsReady) yield return null;
            while (GameState.GameplayLocked) yield return null; // a card or the journal is open: let the player close it

            var stops = route.Waypoints();
            _report.Begin(_nav.BuildInfo + $"; route of {stops.Count} stops");
            Current = State.Running;
            motor.SetExternalControl(true);
            yield return _report.Screenshot("depart", null);

            for (int i = 0; i < stops.Count; i++)
            {
                var w = stops[i];
                Destination = NextNamed(stops, i);
                var result = _report.BeginStop(w);
                yield return Travel(w, result, i + 1 < stops.Count ? stops[i + 1] : null);
                if (!result.reached) continue;
                result.arriveTime = _report.Elapsed;
                result.zoneOnArrival = ExplorationReport.Zone();
                if (w.kind == ExplorationWaypoint.Kind.Observe) yield return Observe(w, result);
                else if (w.kind == ExplorationWaypoint.Kind.Interact) yield return InteractAt(w, result);
            }
            Activity = "Fin de l'itinéraire";
            yield return Settle();
            yield return _report.Screenshot("fin", null);
            Finish($"itinéraire terminé ({stops.Count} étapes)");
        }

        /// <summary>HUD destination: pass-through stops show the next landmark instead.</summary>
        static ExplorationWaypoint NextNamed(List<ExplorationWaypoint> stops, int i)
        {
            for (int k = i; k < stops.Count; k++) if (stops[k].kind != ExplorationWaypoint.Kind.Pass) return stops[k];
            return stops[i];
        }

        // ------------------------------------------------------------------ travel
        IEnumerator Travel(ExplorationWaypoint w, ExplorationReport.StopResult result, ExplorationWaypoint next)
        {
            float t0 = Time.time;
            Vector3 target = w.transform.position;
            // a stop placed against a facade or a display may lie inside the clearance band: aim for the closest walkable point
            if (_nav.Snap(target, out var snapped, 1.5f) && HDist(snapped, target) > 0.05f)
            {
                if (HDist(snapped, target) > 0.5f) _report.AddIssue(ExplorationReport.Category.Navigation, $"Stop '{w.displayName}' is {HDist(snapped, target):0.00} m inside an obstacle's clearance, standing at the closest walkable point", target);
                target = snapped;
            }
            bool pass = w.kind == ExplorationWaypoint.Kind.Pass;
            Activity = pass ? "En chemin" : (w.approachPace < 0.95f ? "S'approche lentement" : "Marche");

            if (!Plan(target, out bool complete, out float length))
            {
                result.note = "aucun chemin sur le NavMesh";
                _report.AddIssue(ExplorationReport.Category.Navigation, $"No path to '{w.displayName}' from ({Pos.x:0.0}, {Pos.z:0.0})", target);
                yield break;
            }
            result.pathLength = length;
            if (!complete) _report.AddIssue(ExplorationReport.Category.Navigation, $"Only a partial path to '{w.displayName}' (ends {HDist(_path[^1], target):0.0} m short)", target);

            float timeout = length / (cruiseSpeed * 0.45f) + 15f;
            int recoveries = 0;
            Vector3 windowStart = Pos; float windowTime = 0;
            float sinceReplan = 0;

            while (true)
            {
                if (_pauseRequested)
                {
                    _wantMove = false;
                    while (_pauseRequested) yield return null;
                    Plan(target, out _, out _);
                    windowStart = Pos; windowTime = 0;
                }
                if (GameState.GameplayLocked) { motor.SetExternalVelocity(Vector3.zero); _wantMove = false; yield return null; continue; }

                Vector3 pos = Pos;
                float remaining = Remaining(pos);
                bool atHeight = Mathf.Abs(pos.y - target.y) < 1.0f;
                if (HDist(pos, target) <= (pass ? Mathf.Max(w.arrivalRadius, 1.1f) : w.arrivalRadius) && atHeight) { result.reached = true; break; }
                if (Time.time - t0 > timeout)
                {
                    result.note = $"abandonné après {timeout:0} s (reste {remaining:0.0} m)";
                    _report.AddIssue(ExplorationReport.Category.Navigation, $"Timeout on the way to '{w.displayName}', {remaining:0.0} m left", pos);
                    break;
                }

                // ---- steering: pure pursuit on the path polyline
                Vector3 aim = AimPoint(pos, lookAhead);
                Vector3 dir = aim - pos; dir.y = 0;
                if (dir.sqrMagnitude < 1e-4f) dir = target - pos; dir.y = 0;
                dir.Normalize();
                float speed = cruiseSpeed;
                float distToStop = remaining;
                if (!pass && distToStop < w.slowDownDistance) speed = Mathf.Lerp(cruiseSpeed * w.approachPace, cruiseSpeed, distToStop / w.slowDownDistance);
                if (pass && next != null && next.kind != ExplorationWaypoint.Kind.Pass) speed = cruiseSpeed;
                if (!pass) speed *= Mathf.Clamp(distToStop / 1.3f, 0.3f, 1f); // arrive softly, never in a skid
                float turn = Vector3.Angle(motor.transform.forward, dir);
                speed *= Mathf.Lerp(1f, turnSlowdown, Mathf.InverseLerp(25f, 100f, turn));
                Vector3 vel = dir * speed + _nudge;
                motor.SetExternalVelocity(vel);
                _wantMove = true;

                // ---- progress monitoring and recovery
                windowTime += Time.deltaTime; sinceReplan += Time.deltaTime;
                if (windowTime >= stuckWindow)
                {
                    float moved = HDist(Pos, windowStart);
                    if (moved < stuckDistance)
                    {
                        recoveries++;
                        _report.AddIssue(ExplorationReport.Category.Navigation, $"Stuck on the way to '{w.displayName}' (moved {moved:0.00} m in {stuckWindow} s, wall contact {((motor.LastCollisionFlags & CollisionFlags.Sides) != 0 ? "yes" : "no")}) — recovery {recoveries}", Pos);
                        if (recoveries > maxRecoveries) { result.note = $"bloqué ({recoveries - 1} tentatives de dégagement)"; break; }
                        yield return Recover(recoveries);
                        Plan(target, out _, out _); sinceReplan = 0;
                    }
                    windowStart = Pos; windowTime = 0;
                }
                if (DistanceToPath(pos) > offPathDistance && sinceReplan > 1f)
                {
                    _report.AddIssue(ExplorationReport.Category.Navigation, $"Pushed {DistanceToPath(pos):0.0} m off the planned path, re-planning");
                    Plan(target, out _, out _); sinceReplan = 0;
                }
                yield return null;
            }
            result.travelSeconds = Time.time - t0;
            if (!pass || !result.reached) { motor.SetExternalVelocity(Vector3.zero); _wantMove = false; }
        }

        /// <summary>Escalating recovery: re-plan, back off, side-step left, side-step right.</summary>
        IEnumerator Recover(int attempt)
        {
            Activity = "Se dégage";
            Vector3 back = -motor.transform.forward; back.y = 0; back.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, back);
            Vector3 d = attempt switch { 1 => Vector3.zero, 2 => back, 3 => (back + side).normalized, _ => (back - side).normalized };
            if (d == Vector3.zero) { yield return null; yield break; }
            float t = 0;
            while (t < 0.7f) { motor.SetExternalVelocity(d * 1.1f); t += Time.deltaTime; yield return null; }
            motor.SetExternalVelocity(Vector3.zero);
            yield return new WaitForSeconds(0.2f);
            Activity = "Marche";
        }

        bool Plan(Vector3 target, out bool complete, out float length)
        {
            bool ok = _nav.PathTo(Pos, target, _path, out complete, out length);
            _seg = 0;
            if (!ok) { _path.Clear(); _path.Add(Pos); _path.Add(target); }
            return ok;
        }

        Vector3 AimPoint(Vector3 pos, float ahead)
        {
            if (_path.Count < 2) return _path.Count == 1 ? _path[0] : pos;
            // advance the segment index when past the end of the current segment
            while (_seg < _path.Count - 2)
            {
                Vector3 a = Flat(_path[_seg]), b = Flat(_path[_seg + 1]);
                float tt = Project(Flat(pos), a, b);
                if (tt >= 1f || HDist(pos, b) < 0.35f) _seg++; else break;
            }
            Vector3 p0 = Flat(_path[_seg]), p1 = Flat(_path[_seg + 1]);
            float t = Mathf.Clamp01(Project(Flat(pos), p0, p1));
            Vector3 cur = Vector3.Lerp(p0, p1, t);
            float left = ahead;
            int i = _seg;
            Vector3 from = cur;
            while (i < _path.Count - 1)
            {
                Vector3 to = Flat(_path[i + 1]);
                float d = Vector3.Distance(from, to);
                if (d >= left) return from + (to - from).normalized * left;
                left -= d; from = to; i++;
            }
            return Flat(_path[^1]);
        }

        float Remaining(Vector3 pos)
        {
            if (_path.Count < 2) return HDist(pos, _path.Count > 0 ? _path[0] : pos);
            Vector3 p0 = Flat(_path[_seg]), p1 = Flat(_path[Mathf.Min(_seg + 1, _path.Count - 1)]);
            Vector3 cur = Vector3.Lerp(p0, p1, Mathf.Clamp01(Project(Flat(pos), p0, p1)));
            float r = HDist(pos, cur) + Vector3.Distance(cur, p1);
            for (int i = _seg + 1; i < _path.Count - 1; i++) r += Vector3.Distance(Flat(_path[i]), Flat(_path[i + 1]));
            return r;
        }

        float DistanceToPath(Vector3 pos)
        {
            if (_path.Count < 2) return 0;
            float best = float.MaxValue;
            for (int i = Mathf.Max(0, _seg - 1); i < Mathf.Min(_path.Count - 1, _seg + 3); i++)
            {
                Vector3 a = Flat(_path[i]), b = Flat(_path[i + 1]);
                Vector3 c = Vector3.Lerp(a, b, Mathf.Clamp01(Project(Flat(pos), a, b)));
                best = Mathf.Min(best, Vector3.Distance(c, Flat(pos)));
            }
            return best;
        }

        // ------------------------------------------------------------------ behaviours at a stop
        IEnumerator Settle()
        {
            motor.SetExternalVelocity(Vector3.zero);
            _wantMove = false;
            float t = 0;
            while (motor.CurrentSpeed > 0.05f && t < 2f) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Observe(ExplorationWaypoint w, ExplorationReport.StopResult result)
        {
            Activity = $"Observe : {w.displayName}";
            yield return Settle();
            motor.FaceTowards(w.LookPoint, observeTurnRate);
            while (motor.IsTurning) yield return null;
            // let the fixed camera finish its pan (rotation composer damping) before the screenshot
            float shotAt = Mathf.Min(1.4f, w.observeSeconds * 0.5f);
            yield return WaitUnpaused(shotAt);
            if (w.screenshot) yield return _report.Screenshot(w.displayName, result);
            yield return WaitUnpaused(Mathf.Max(0.5f, w.observeSeconds - shotAt));
        }

        IEnumerator InteractAt(ExplorationWaypoint w, ExplorationReport.StopResult result)
        {
            var it = w.ResolveInteractable();
            if (it == null)
            {
                result.note = $"interactable '{w.interactableName}' introuvable dans la scène";
                _report.AddIssue(ExplorationReport.Category.Interaction, $"'{w.displayName}': interactable '{w.interactableName}' not found");
                yield break;
            }
            Activity = $"Examine : {w.displayName}";
            yield return Settle();
            motor.FaceTowards(w.LookPoint, observeTurnRate);
            while (motor.IsTurning) yield return null;
            yield return WaitUnpaused(Mathf.Max(0.6f, w.observeSeconds));
            if (w.screenshot) yield return _report.Screenshot(w.displayName + "_approche", result);

            Coroutine cardShot = w.screenshot ? StartCoroutine(ShotWhenCardOpens(w.displayName + "_decouverte")) : null;
            AutonomousInteractionHandler.Result r = default;
            yield return _interaction.Run(interactor, it, (dir, speed) => _nudge = dir * speed, x => r = x);
            _nudge = Vector3.zero;
            if (cardShot != null) StopCoroutine(cardShot);
            result.interactionConfirmed = r.opened;
            result.newEntry = r.isNew;
            if (!string.IsNullOrEmpty(r.note)) result.note = r.note;
            if (!r.opened) _report.AddIssue(ExplorationReport.Category.Interaction, $"'{w.displayName}' ({it.name}): {r.note}");
            else if (!string.IsNullOrEmpty(r.note)) _report.AddIssue(ExplorationReport.Category.Interaction, $"'{w.displayName}': {r.note}");
            Activity = "Reprend l'exploration";
        }

        IEnumerator ShotWhenCardOpens(string name)
        {
            while (InscriptionView.Instance == null || !InscriptionView.Instance.IsOpen) yield return null;
            yield return new WaitForSecondsRealtime(1.0f); // card fade-in
            yield return _report.Screenshot(name, null, false);
        }

        IEnumerator WaitUnpaused(float seconds)
        {
            float t = 0;
            while (t < seconds) { if (!_pauseRequested) t += Time.deltaTime; yield return null; }
        }

        // ------------------------------------------------------------------ telemetry
        void LateUpdate()
        {
            if (Current != State.Running || motor == null) return;
            float dt = Time.deltaTime;
            bool wall = (motor.LastCollisionFlags & CollisionFlags.Sides) != 0;
            _visTimer -= dt;
            if (_visTimer <= 0) { _visTimer = 0.25f; _visible = GameState.GameplayLocked || PlayerVisible(motor.transform); }
            _report.Sample(Pos, _wantMove, wall, _visible, motor.CurrentSpeed, dt);

            _wallTimer = _wantMove && wall ? _wallTimer + dt : 0;
            if (_wallTimer > 1.0f) { _report.AddIssue(ExplorationReport.Category.Collision, $"Scraping a wall/prop for 1 s while walking to '{Destination?.displayName}'", Pos); _wallTimer = -4f; }
            _stopTimer = _wantMove && motor.CurrentSpeed < 0.08f && !GameState.GameplayLocked ? _stopTimer + dt : 0;
            if (_stopTimer > 0.8f) { _report.AddIssue(ExplorationReport.Category.Stop, $"Stopped for 0.8 s while trying to walk to '{Destination?.displayName}'", Pos); _stopTimer = -4f; }
            if (!_visible) { _invis += dt; if (_invis > 1.5f) { _report.AddIssue(ExplorationReport.Category.Camera, "Bey not visible in the active shot for 1.5 s (out of frame or hidden by geometry)", Pos); _invis = -6f; } }
            else if (_invis > 0) _invis = 0;
        }
        float _invis;

        public static bool PlayerVisible(Transform t)
        {
            var cam = Camera.main; if (!cam) return false;
            Vector3 head = t.position + Vector3.up * 1.2f;
            var vp = cam.WorldToViewportPoint(head);
            if (vp.z <= 0 || vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.02f || vp.y > 0.98f) return false;
            var from = cam.transform.position;
            foreach (var h in Physics.RaycastAll(from, (head - from).normalized, Vector3.Distance(from, head) - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(t)) return false;
            return true;
        }

        Vector3 Pos => motor.transform.position;
        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        static float HDist(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }
        static float Project(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float l = ab.sqrMagnitude;
            return l < 1e-6f ? 1f : Vector3.Dot(p - a, ab) / l;
        }

        void OnDisable() { if (motor != null && motor.ExternalControl) motor.SetExternalControl(false); }
    }
}

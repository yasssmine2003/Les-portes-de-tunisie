using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PortesDeTunisie.AI
{
    /// <summary>
    /// Playtest report of an autonomous exploration. Only records facts confirmed by the game systems:
    /// a stop is "reached" when the character stood within its arrival radius, an interaction is "confirmed" when the
    /// discovery card opened, a journal entry is listed when DiscoveryJournal raised its Discovered event.
    /// Writes report.md and screenshots to Screenshots/AutonomousExploration/&lt;date&gt;/ (project folder in the editor,
    /// persistent data path in a build).
    /// </summary>
    public class ExplorationReport : MonoBehaviour
    {
        public enum Category { Navigation, Camera, Collision, Stop, Interaction, Log }

        public class StopResult
        {
            public string name, area, kind, interactable;
            public bool reached, interactionConfirmed, newEntry;
            public float arriveTime = -1, pathLength, travelSeconds;
            public string zoneOnArrival = "", note = "", screenshot = "";
        }

        struct Issue { public float t; public Category cat; public string text; public Vector3 pos; public string zone; }

        public string Folder { get; private set; }
        public string ReportPath { get; private set; }
        public IReadOnlyList<StopResult> Stops => _stops;

        readonly List<StopResult> _stops = new();
        readonly List<Issue> _issues = new();
        readonly List<string> _journal = new();
        readonly List<(float t, string from, string to)> _cuts = new();
        readonly Dictionary<string, float> _zoneTime = new();
        readonly List<string> _logs = new();
        float _startTime, _distance, _wallContactSeconds, _invisibleSeconds, _stoppedSeconds;
        int _shots;
        bool _running;
        Vector3 _lastPos;
        string _summaryExtra = "";

        public float Elapsed => _running ? Time.time - _startTime : 0f;

        public void Begin(string navInfo)
        {
            _stops.Clear(); _issues.Clear(); _journal.Clear(); _cuts.Clear(); _zoneTime.Clear(); _logs.Clear();
            _distance = _wallContactSeconds = _invisibleSeconds = _stoppedSeconds = 0; _shots = 0;
            _startTime = Time.time; _running = true; _summaryExtra = navInfo;
            string root = Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "AutonomousExploration"))
                                               : Path.Combine(Application.persistentDataPath, "AutonomousExploration");
            Folder = Path.Combine(root, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            Directory.CreateDirectory(Folder);
            DiscoveryJournal.Discovered += OnDiscovered;
            CameraDirector.CameraChanged += OnCameraChanged;
            Application.logMessageReceived += OnLog;
            _lastZone = Zone();
        }

        void OnDisable() => Unhook();

        void Unhook()
        {
            DiscoveryJournal.Discovered -= OnDiscovered;
            CameraDirector.CameraChanged -= OnCameraChanged;
            Application.logMessageReceived -= OnLog;
        }

        string _lastZone;
        void OnCameraChanged()
        {
            string z = Zone();
            if (z == _lastZone) return; // overrides (close-ups) are reported by the interaction itself
            _cuts.Add((Elapsed, _lastZone, z));
            // flicker: back to the previous shot within 2 s
            if (_cuts.Count >= 2)
            {
                var prev = _cuts[^2];
                if (prev.from == z && Elapsed - prev.t < 2f) AddIssue(Category.Camera, $"Camera flicker: {prev.from} -> {prev.to} -> {z} within {Elapsed - prev.t:0.0} s");
            }
            _lastZone = z;
        }

        void OnDiscovered(DiscoveryData d) => _journal.Add($"{d.title}  (`{d.id}`, {d.category}) at {Elapsed:0}s");

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Log) return;
            if (_logs.Count < 60) _logs.Add($"[{type}] {msg}");
        }

        public static string Zone() =>
            CameraDirector.Instance != null && CameraDirector.Instance.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name.Replace("Zone_", "") : "none";

        public StopResult BeginStop(ExplorationWaypoint w)
        {
            var it = w.ResolveInteractable();
            var r = new StopResult { name = w.displayName, area = w.area, kind = w.kind.ToString(), interactable = it ? it.name : (w.kind == ExplorationWaypoint.Kind.Interact ? "(missing)" : "") };
            _stops.Add(r);
            return r;
        }

        public void AddIssue(Category cat, string text, Vector3? pos = null)
        {
            var p = pos ?? (_lastPos);
            _issues.Add(new Issue { t = Elapsed, cat = cat, text = text, pos = p, zone = Zone() });
            Debug.Log($"[Exploration] {cat}: {text}");
        }

        /// <summary>Per-frame telemetry from the controller.</summary>
        public void Sample(Vector3 pos, bool movingWanted, bool touchingWall, bool playerVisible, float speed, float dt)
        {
            if (!_running) return;
            if (_lastPos != Vector3.zero) _distance += Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(_lastPos.x, 0, _lastPos.z));
            _lastPos = pos;
            string z = Zone();
            _zoneTime[z] = (_zoneTime.TryGetValue(z, out var v) ? v : 0) + dt;
            if (movingWanted && touchingWall) _wallContactSeconds += dt;
            if (!playerVisible) _invisibleSeconds += dt;
            if (movingWanted && speed < 0.08f) _stoppedSeconds += dt;
        }

        public IEnumerator Screenshot(string name, StopResult stop, bool hideHud = true)
        {
            string file = $"{++_shots:00}_{Sanitize(name)}.png";
            var hud = hideHud ? FindAnyObjectByType<AutonomousExplorationHUD>() : null;
            if (hud != null) hud.SetHiddenForCapture(true);
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(Folder, file), tex.EncodeToPNG()); if (stop != null) stop.screenshot = file; }
            catch (Exception e) { AddIssue(Category.Log, $"Screenshot {file} failed: {e.Message}"); }
            Destroy(tex);
            if (hud != null) hud.SetHiddenForCapture(false);
        }

        static string Sanitize(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
            {
                if (char.IsLetterOrDigit(c) && c < 128) sb.Append(c);
                else if (c == ' ' || c == '-' || c == '_') sb.Append('_');
            }
            return sb.ToString().Trim('_');
        }

        public void SetExtra(string s) => _summaryExtra += "\n" + s;

        /// <summary>Writes report.md. <paramref name="ended"/> says why the run ended.</summary>
        public string Write(string ended, IEnumerable<string> allDiscoveryIds)
        {
            _running = false;
            Unhook();
            var sb = new StringBuilder();
            float total = Time.time - _startTime;
            int reached = _stops.Count(s => s.reached);
            int interactWanted = _stops.Count(s => s.kind == "Interact");
            int interactOk = _stops.Count(s => s.interactionConfirmed);
            sb.AppendLine("# Exploration automatique — rapport de playtest");
            sb.AppendLine();
            sb.AppendLine($"- Date : {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"- Fin de la session : {ended}");
            sb.AppendLine($"- Durée : {total / 60f:0}:{total % 60f:00} (min:s), distance parcourue {_distance:0} m, vitesse moyenne {(_distance / Mathf.Max(1, total)):0.00} m/s");
            sb.AppendLine($"- Étapes atteintes : **{reached} / {_stops.Count}**, interactions confirmées : **{interactOk} / {interactWanted}**, entrées du carnet : **{_journal.Count}**");
            sb.AppendLine($"- Contact avec un mur ou un objet en marchant : {_wallContactSeconds:0.0} s ; personnage hors champ : {_invisibleSeconds:0.0} s ; immobile alors qu'il voulait avancer : {_stoppedSeconds:0.0} s");
            sb.AppendLine($"- Navigation : {_summaryExtra.Trim()}");
            sb.AppendLine();

            sb.AppendLine("## Étapes de l'itinéraire");
            sb.AppendLine();
            sb.AppendLine("| # | Lieu | Zone | Type | Atteint | Interaction | Trajet | Plan caméra à l'arrivée | Capture | Note |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
            for (int i = 0; i < _stops.Count; i++)
            {
                var s = _stops[i];
                string inter = s.kind != "Interact" ? "—" : s.interactionConfirmed ? (s.newEntry ? "confirmée (nouvelle entrée)" : "confirmée (déjà lue)") : "**non**";
                string shot = string.IsNullOrEmpty(s.screenshot) ? "" : $"[{s.screenshot}]({s.screenshot})";
                sb.AppendLine($"| {i + 1} | {s.name} | {s.area} | {s.kind} | {(s.reached ? $"oui ({s.arriveTime:0}s)" : "**non**")} | {inter} | {s.pathLength:0} m / {s.travelSeconds:0} s | {s.zoneOnArrival} | {shot} | {s.note} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Carnet de découvertes (événements du journal)");
            sb.AppendLine();
            if (_journal.Count == 0) sb.AppendLine("Aucune entrée.");
            foreach (var j in _journal) sb.AppendLine($"- {j}");
            var missing = allDiscoveryIds.Where(id => DiscoveryJournal.Instance == null || !DiscoveryJournal.Instance.Entries.Any(e => e.id == id)).ToList();
            sb.AppendLine();
            sb.AppendLine(missing.Count == 0 ? "Toutes les découvertes de la scène sont dans le carnet." : $"Découvertes de la scène absentes du carnet : {string.Join(", ", missing)}");
            sb.AppendLine();

            sb.AppendLine("## Lieux non atteints");
            sb.AppendLine();
            var notReached = _stops.Where(s => !s.reached).ToList();
            if (notReached.Count == 0) sb.AppendLine("Aucun.");
            foreach (var s in notReached) sb.AppendLine($"- {s.name} ({s.area}) : {s.note}");
            sb.AppendLine();

            foreach (var (cat, title) in new[] { (Category.Navigation, "Problèmes de navigation"), (Category.Collision, "Problèmes de collision"), (Category.Camera, "Problèmes de caméra"), (Category.Stop, "Arrêts inattendus"), (Category.Interaction, "Problèmes d'interaction") })
            {
                sb.AppendLine($"## {title}");
                sb.AppendLine();
                var list = _issues.Where(x => x.cat == cat).ToList();
                if (list.Count == 0) sb.AppendLine("Aucun.");
                foreach (var x in list) sb.AppendLine($"- {x.t:0}s · {x.zone} · ({x.pos.x:0.0}, {x.pos.y:0.0}, {x.pos.z:0.0}) — {x.text}");
                sb.AppendLine();
            }

            sb.AppendLine("## Plans de caméra");
            sb.AppendLine();
            sb.AppendLine($"{_cuts.Count} changements de plan de zone.");
            sb.AppendLine();
            sb.AppendLine("| Plan | Temps passé |");
            sb.AppendLine("|---|---|");
            foreach (var kv in _zoneTime.OrderByDescending(k => k.Value)) sb.AppendLine($"| {kv.Key} | {kv.Value:0} s |");
            sb.AppendLine();
            sb.AppendLine("Séquence : " + string.Join(" → ", _cuts.Select(c => $"{c.to} ({c.t:0}s)")));
            sb.AppendLine();

            sb.AppendLine("## Erreurs et avertissements de la console");
            sb.AppendLine();
            if (_logs.Count == 0) sb.AppendLine("Aucun.");
            foreach (var l in _logs) sb.AppendLine($"- {l.Replace("\n", " ")}");

            ReportPath = Path.Combine(Folder, "report.md");
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log($"[Exploration] Report written: {ReportPath}");
            return ReportPath;
        }
    }
}

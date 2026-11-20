#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Test automatisé de la Phase 2 (éditeur uniquement, sauvegarde vierge en mémoire) : génération du plan à partir de la scène,
    /// brouillard d'exploration et sa sauvegarde, vue agrandie, marqueur, chemin doré, voyage rapide, carte des Portes (états des lieux,
    /// révélation Tunis → Sidi Bou Saïd et bris du sceau), menu Échap. Rapport et captures : Temp/MapPlaytest.
    /// </summary>
    public class MapPlaytestDriver : MonoBehaviour
    {
        public const string Flag = "MapPlaytest";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "MapPlaytest"));
        readonly StringBuilder _log = new();
        Keyboard _kb;
        int _pass, _fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~MapPlaytestDriver").AddComponent<MapPlaytestDriver>();
        }

        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; _log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {what}"); }
        void Note(string s) => _log.AppendLine("      " + s);

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f);
            _kb = InputSystem.AddDevice<Keyboard>("MapKeyboard");
            yield return new WaitForSeconds(1.5f);
            var map = MinimapSystem.Instance;
            var player = FindAnyObjectByType<PlayerMotor>();
            Check(map != null && MinimapView.Instance != null && WorldMapView.Instance != null && PauseMenu.Instance != null, "Plan du lieu, carte des Portes et menu présents");
            if (map == null || player == null) { Finish(); yield break; }
            for (float t = 0; t < 25f && !map.Ready; t += Time.unscaledDeltaTime) yield return null;
            Check(map.Ready && map.MapTexture != null, $"Plan généré depuis la scène (emprise {map.worldSize} m, {map.MapTexture?.width} px)");
            Check(MinimapIcon.All.Count >= 10, $"Repères sur le plan : {MinimapIcon.All.Count}");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("01_minimap_corner");

            // ---- brouillard : il se lève là où l'on passe
            float r0 = map.ExploredRatio;
            foreach (var p in new[] { new Vector3(0.3f, 0, 4f), new Vector3(0.8f, 0, 14f), new Vector3(0.6f, 0, 24f), new Vector3(0f, 0, 36f), new Vector3(-8f, 0, 34.25f), new Vector3(-11.5f, 0, 38.5f) })
            {
                yield return GoTo(player, p, p + Vector3.forward);
                yield return new WaitForSeconds(0.35f);
            }
            float r1 = map.ExploredRatio;
            Check(r1 > r0 + 0.1f, $"Le brouillard se lève en parcourant les ruelles ({r0:P0} → {r1:P0})");
            map.SaveFog();
            var rec = SaveSystem.Data.fog.FirstOrDefault(f => f.scene == map.sceneKey);
            bool decoded = rec != null && System.Convert.FromBase64String(rec.mask).Length == map.fogResolution * map.fogResolution;
            Check(decoded, "Brouillard enregistré dans la sauvegarde (masque base64)");
            yield return Shot("02_minimap_alley");

            // ---- vue agrandie, marqueur, chemin doré
            yield return GoTo(player, new Vector3(0f, 0, 31f), new Vector3(0, 0, 40));
            yield return Tap(Key.N);
            yield return new WaitForSeconds(0.6f);
            Check(MinimapView.Instance.IsOpen && GameState.GameplayLocked, "[N] ouvre le plan agrandi");
            Check(MinimapView.Instance.VisibleBigIcons >= 6, $"Repères explorés visibles sur le plan ({MinimapView.Instance.VisibleBigIcons})");
            var target = new Vector3(-11.5f, 0, 39.5f);
            map.SetMarker(target);
            yield return new WaitForSeconds(0.7f);
            Check(map.Marker.HasValue && map.Objective.HasValue && Vector3.Distance(map.Objective.Value, target) < 0.1f, "Le marqueur devient l'objectif actif");
            yield return Shot("03_local_map_big");
            yield return Tap(Key.N);
            yield return new WaitForSeconds(1.8f);
            Check(!MinimapView.Instance.IsOpen && !GameState.GameplayLocked, "[N] referme le plan");
            var path = FindAnyObjectByType<GoldenPath>();
            Check(path != null && path.VisibleSteps >= 6, $"Chemin de pas dorés vers le marqueur ({(path != null ? path.VisibleSteps : 0)} empreintes)");
            yield return Shot("04_golden_path");
            yield return Tap(Key.G);
            yield return new WaitForSeconds(0.5f);
            Check(path.VisibleSteps == 0 && !GoldenPath.Enabled, "[G] masque le chemin doré");
            yield return Tap(Key.G);
            map.ClearMarker();
            yield return new WaitForSeconds(0.6f);
            Check(!map.Marker.HasValue, "Le marqueur s'efface");

            // ---- voyage rapide vers un lieu exploré
            var zit = MinimapIcon.All.First(i => i.kind == MapIconKind.Mosque);
            map.TestRevealAll();
            yield return MinimapView.Instance.Travel(zit);
            yield return new WaitForSeconds(0.8f);
            float dz = Vector3.Distance(player.transform.position, zit.TravelPosition);
            Check(dz < 1.0f && !GameState.GameplayLocked, $"Voyage rapide : « {zit.label} » ({dz:0.00} m du point d'arrivée, devant la mosquée)");
            Note($"Plan : {(CameraDirector.Instance.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "aucun")}");
            yield return Shot("05_fast_travel_zitouna");

            // ---- carte des Portes
            yield return Tap(Key.M);
            yield return new WaitForSeconds(1.3f);
            var world = WorldMapView.Instance;
            Check(world.IsOpen, "[M] déroule la carte des Portes");
            Check(world.StateOf("location.medina") == LocationState.Available, "Médina de Tunis : disponible");
            Check(world.StateOf("location.sidibousaid") == LocationState.Locked, "Sidi Bou Saïd : scellé");
            Check(world.StateOf("location.kairouan") == LocationState.Locked && world.StateOf("location.djerba") == LocationState.Locked, "Portes futures : silhouettes scellées");
            yield return Shot("06_world_map");
            world.TestSelect("location.sidibousaid");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("07_world_map_sidibou_locked");
            yield return Tap(Key.M);
            yield return new WaitForSeconds(0.9f);
            Check(!world.IsOpen && !GameState.GameplayLocked, "[M] referme la carte");

            // ---- tous les fragments réunis : la ligne d'encre et le sceau qui se brise
            var cm = ChallengeManager.Instance;
            foreach (var c in cm.challenges)
            {
                var r = SaveSystem.Challenge(c.id); r.state = ChallengeState.Completed; r.stars = 2; r.bestTime = 100;
                SaveSystem.AddUnique(SaveSystem.Data.fragments, c.fragment.id);
            }
            Check(cm.AllFragmentsCollected, "Fragments de la médina réunis (simulés)");
            world.Open();
            yield return new WaitForSeconds(2.6f);
            Check(world.Revealing, "La révélation commence à l'ouverture de la carte");
            yield return Shot("08_reveal_ink_line");
            for (float t = 0; t < 12f && world.Revealing; t += Time.unscaledDeltaTime) yield return null;
            Check(SaveSystem.HasFlag("map.sidibou.revealed") && world.StateOf("location.sidibousaid") == LocationState.Available, "Le sceau se brise : Sidi Bou Saïd devient disponible (et c'est sauvegardé)");
            Check(world.StateOf("location.medina") == LocationState.Completed, "Médina de Tunis : terminée");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("09_reveal_done");
            world.Close();
            yield return new WaitForSeconds(1.0f);

            // ---- menu Échap
            yield return Tap(Key.Escape);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(PauseMenu.Instance.IsOpen && Mathf.Approximately(Time.timeScale, 0f), "Échap ouvre le menu (jeu en pause)");
            yield return Shot("10_pause_menu");
            yield return Tap(Key.Escape);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(!PauseMenu.Instance.IsOpen && Mathf.Approximately(Time.timeScale, 1f) && !GameState.GameplayLocked, "Échap referme le menu");
            Finish();
        }

        IEnumerator GoTo(PlayerMotor p, Vector3 pos, Vector3 look)
        {
            var cc = p.GetComponent<CharacterController>();
            cc.enabled = false;
            pos.y = Mathf.Max(0.05f, pos.y);
            p.transform.position = pos;
            Vector3 d = look - pos; d.y = 0;
            if (d.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(d);
            cc.enabled = true;
            yield return new WaitForSeconds(0.3f);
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
            _log.Insert(0, $"Map playtest: {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Test de l'aller-retour Médina ⇄ Sidi Bou Saïd (éditeur uniquement, sauvegarde vierge en mémoire), avec de vraies entrées
    /// (touche E du clavier virtuel) : chapitre de la médina terminé (clé en besace), Bab el Bhar → Sidi Bou, exploration,
    /// un indice découvert, la porte de la crique (close), la porte de Tunis → médina (position, orientation, collisions),
    /// sauvegarde écrite puis relue, Bab el Bhar → Sidi Bou à nouveau, progression intacte, puis un second retour.
    /// Rapport : Screenshots/AllerRetour/report.txt ; vidéo (option) : images dans Screenshots/AllerRetour/frames_*.
    /// La préparation de la sauvegarde (défis réussis, clé obtenue) passe par les données : la remise de la clé a son propre
    /// test (commande journey).
    /// </summary>
    public class RoundTripPlaytestDriver : MonoBehaviour
    {
        public const string Flag = "RoundTripPlaytest", VideoFlag = "RoundTripPlaytest.Video";
        const string Medina = "Medina_01_MainStreet", SidiBou = "SidiBou_RueDesArtisans";
        const string ClueId = "sidibou.pecheur", ReturnDiscId = "sidibou.portedetunis", SealedDiscId = "sidibou.portecrique";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "AllerRetour"));
        readonly StringBuilder _log = new();
        Keyboard _kb;
        int _pass, _fail;
        bool _video;
        string _frameDir; int _frame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~RoundTripPlaytestDriver");
            DontDestroyOnLoad(go);
            var d = go.AddComponent<RoundTripPlaytestDriver>();
            d._video = UnityEditor.SessionState.GetBool(VideoFlag, false);
            UnityEditor.SessionState.SetBool(VideoFlag, false);
        }

        static string Progress => Path.Combine(Dir, "progress.txt");
        void Line(string l) { _log.AppendLine(l); File.AppendAllText(Progress, l + "\n"); }
        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; Line($"{(ok ? "PASS" : "FAIL")}  {what}"); }
        void Note(string s) => Line("      " + s);
        void Section(string s) => Line($"\n== {s}");

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f);
            foreach (var d in Directory.GetDirectories(Dir, "frames_*")) Directory.Delete(d, true);
            File.WriteAllText(Progress, "");
            _kb = InputSystem.AddDevice<Keyboard>("RoundTripKeyboard");
            Application.logMessageReceived += OnLog;
            yield return Wait(2f);
            IEnumerator body = null;
            try { body = Run(); } catch (System.Exception e) { Check(false, "Exception : " + e); }
            if (body != null)
                while (true)
                {
                    object cur;
                    try { if (!body.MoveNext()) break; cur = body.Current; }
                    catch (System.Exception e) { Check(false, "Exception : " + e); break; }
                    yield return cur;
                }
            Finish();
        }

        readonly List<string> _errors = new();
        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || msg.Contains("Chute rattrapée")) _errors.Add($"[{type}] {msg}");
        }

        void LateUpdate()
        {
            if (_video && _frameDir != null) ScreenCapture.CaptureScreenshot(Path.Combine(_frameDir, $"f_{_frame++:00000}.png"));
        }

        void Rec(string name)
        {
            if (!_video) return;
            Time.captureFramerate = 30;
            _frameDir = Path.Combine(Dir, "frames_" + name); Directory.CreateDirectory(_frameDir); _frame = 0;
        }

        void StopRec()
        {
            if (!_video || _frameDir == null) return;
            Note($"vidéo {Path.GetFileName(_frameDir)} : {_frame} images");
            _frameDir = null; Time.captureFramerate = 0;
        }

        // ================================================================================================ le parcours
        IEnumerator Run()
        {
            Section("0. Préparation : chapitre de la médina terminé, clé en besace");
            Check(SceneManager.GetActiveScene().name == Medina, $"Scène de départ : {SceneManager.GetActiveScene().name}");
            var cm = FindAnyObjectByType<ChallengeManager>();
            var bab = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => !d.alwaysOpen);
            if (cm == null || bab == null || bab.requiredKey == null) { Check(false, "ChallengeManager, Bab el Bhar et sa clé présents"); yield break; }
            foreach (var c in cm.challenges.Where(c => c != null))
            {
                var r = SaveSystem.Challenge(c.id); r.state = ChallengeState.Completed; r.stars = 3; r.bestTime = 60f;
                if (c.fragment != null) SaveSystem.AddUnique(SaveSystem.Data.fragments, c.fragment.id);
            }
            SaveSystem.AddUnique(SaveSystem.Data.flags, QuestGiver.IntroFlag);
            SaveSystem.AddUnique(SaveSystem.Data.flags, "map.sidibou.revealed");
            SaveSystem.AddItem(bab.requiredKey.id);
            string keyId = bab.requiredKey.id;
            SceneLoader.Load(Medina, "préparation", "", null, null, null);
            yield return WaitScene(Medina);
            yield return Wait(2f);

            Section("1. Départ dans la médina");
            CheckUnique("au départ");
            bab = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => !d.alwaysOpen);
            Check(bab != null && bab.IsUnlocked && SaveSystem.HasItem(keyId), "La clé de Sidi Bou Saïd est en besace : Bab el Bhar peut s'ouvrir");
            Check(!KeyRewardSequence.Playing, "Pas de nouvelle remise de clé (déjà obtenue)");

            Section("2. Bab el Bhar → Sidi Bou Saïd (avec la clé)");
            yield return EnterSidiBouByBab("1_medina_vers_sidibou", firstTime: true);
            int journalCount = DiscoveryJournal.Instance != null ? DiscoveryJournal.Instance.Entries.Count : -1;

            Section("3. Explorer Sidi Bou Saïd");
            var player = FindAnyObjectByType<PlayerMotor>();
            Vector3 p0 = player.transform.position;
            yield return Hold(Key.W, 1.4f);
            Check(Vector3.Distance(Flat(player.transform.position), Flat(p0)) > 1.0f, "[W] : le voyageur remonte la rue");

            Section("4. Découvrir un indice : le vieux pêcheur");
            var clue = FindObjectsByType<DiscoveryInteractable>(FindObjectsSortMode.None).FirstOrDefault(d => d.discovery != null && d.discovery.id == ClueId);
            Check(clue != null, "Indice du pêcheur présent");
            if (clue != null)
            {
                yield return Place(player, clue.transform.position, clue.PromptPosition);
                yield return WaitFocus(clue);
                Check(Interactor.Focus == clue, $"Invite : « {clue.PromptText} »");
                yield return Press(Key.E);
                yield return Wait(1.8f);
                Check(InscriptionView.Instance != null && InscriptionView.Instance.IsOpen, "La carte de découverte s'ouvre");
                yield return Shot("04_indice");
                yield return Press(Key.E);
                yield return Wait(1.5f);
                Check(SaveSystem.Data.discoveries.Contains(ClueId) && DiscoveryJournal.Instance.Entries.Any(e => e.id == ClueId), "L'indice est inscrit au carnet et dans la sauvegarde");
            }

            Section("4b. La porte du chapitre suivant (porte de la crique) : visible, close");
            var sealedDoor = FindAnyObjectByType<SealedDoor>();
            Check(sealedDoor != null && sealedDoor.doorId == "porte.sidibou.suivante", "Porte de la crique présente, identifiant distinct");
            if (sealedDoor != null)
            {
                yield return Place(player, sealedDoor.transform.position, sealedDoor.PromptPosition);
                yield return WaitFocus(sealedDoor);
                Check(Interactor.Focus == sealedDoor, $"Invite : « {sealedDoor.PromptText} »");
                Rec("2_porte_crique_close");
                yield return Press(Key.E);
                yield return Wait(2.5f);
                yield return Shot("04b_porte_crique");
                StopRec();
                Check(!string.IsNullOrEmpty(SealedDoor.LastMessage), $"Message : « {SealedDoor.LastMessage} »");
                Check(!SceneLoader.Loading && SceneManager.GetActiveScene().name == SidiBou, "Aucun voyage : la porte reste close");
                Check(SaveSystem.HasFlag("porte.sidibou.suivante.vue") && SaveSystem.Data.discoveries.Contains(SealedDiscId), "Examen noté (drapeau + carnet)");
                Check(!GameState.GameplayLocked, "Le joueur garde la main");
                yield return Press(Key.E); // second examen : pas de doublon
                yield return Wait(1.5f);
                Check(SaveSystem.Data.discoveries.Count(d => d == SealedDiscId) == 1 && SaveSystem.Data.flags.Count(f => f == "porte.sidibou.suivante.vue") == 1, "Second examen : pas de doublon");
            }

            Section("5. La porte de Tunis → médina");
            yield return ReturnToMedina("3_sidibou_vers_medina", firstTime: true);

            Section("6-7. Dans la médina : position, orientation, indice conservé");
            Check(SaveSystem.Data.discoveries.Contains(ClueId), "L'indice du pêcheur est toujours enregistré");
            Note($"Carnet de la médina : {(DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Entries.Any(e => e.id == ClueId) ? "l'indice y figure" : "l'indice n'y figure pas (chaque scène n'affiche que son propre catalogue ; il réapparaît à Sidi Bou)")}");
            Check(SaveSystem.HasItem(keyId) && SaveSystem.Data.fragments.Count == 4 && SaveSystem.Data.challenges.Count(c => c.state == ChallengeState.Completed) == 4,
                  "Clé, 4 fragments et 4 défis conservés");
            Check(SaveSystem.HasFlag(TravelDoor.BabElBharCrossed) && SaveSystem.HasFlag("chapitre.sidibou.debut"), "Drapeaux de progression conservés (Bab el Bhar franchie, chapitre II ouvert)");
            player = FindAnyObjectByType<PlayerMotor>();
            p0 = player.transform.position;
            yield return Hold(Key.W, 1.2f);
            Check(Vector3.Distance(Flat(player.transform.position), Flat(p0)) > 0.8f, "[W] : le voyageur marche dans la placette");

            Section("7b. Sauvegarde écrite puis relue (comme après avoir quitté le jeu)");
            string json = JsonUtility.ToJson(SaveSystem.Data);
            var before = Snapshot();
            var reset = new SaveData();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(reset), SaveSystem.Data);
            Check(SaveSystem.Data.discoveries.Count == 0, "Progression effacée en mémoire");
            JsonUtility.FromJsonOverwrite(json, SaveSystem.Data);
            Check(Snapshot() == before, "Progression relue identique (drapeaux, objets, découvertes, fragments, défis)");
            SceneLoader.Load(Medina, "rechargement", "", null, null, null);
            yield return WaitScene(Medina);
            yield return Wait(2f);
            CheckUnique("après rechargement de la médina");
            bab = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => !d.alwaysOpen);
            Check(bab != null && bab.IsUnlocked, "Après rechargement : Bab el Bhar s'ouvre toujours avec la clé");

            Section("8-9. Bab el Bhar → Sidi Bou Saïd, à nouveau");
            yield return EnterSidiBouByBab("4_medina_vers_sidibou_encore", firstTime: false);

            Section("10. Progression intacte à Sidi Bou");
            foreach (var id in new[] { ClueId, ReturnDiscId, SealedDiscId, "sidibou.arrivee" })
                Check(SaveSystem.Data.discoveries.Count(d => d == id) == 1, $"Découverte « {id} » : présente une seule fois");
            int nowCount = DiscoveryJournal.Instance != null ? DiscoveryJournal.Instance.Entries.Count : -1;
            Check(nowCount == journalCount + 3, $"Carnet de Sidi Bou : {journalCount} → {nowCount} entrées (+ pêcheur, porte de la crique, porte de Tunis)");
            Check(SaveSystem.HasFlag("porte.sidibou.suivante.vue") && SaveSystem.HasFlag("porte.sidibou.retour.franchie"), "Drapeaux des deux portes conservés");
            sealedDoor = FindAnyObjectByType<SealedDoor>();
            Check(sealedDoor != null && FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).Count(d => d.alwaysOpen) == 1, "Les deux portes sont là, distinctes (une porte de Tunis, une porte close)");

            Section("11. La porte de Tunis reste disponible : second retour");
            yield return ReturnToMedina("5_second_retour", firstTime: false);

            Check(_errors.Count == 0, $"Aucune erreur ni exception dans la console ({_errors.Count})");
            foreach (var e in _errors.Take(12)) Note(e);
        }

        // ------------------------------------------------------------------------------------------------ étapes
        IEnumerator EnterSidiBouByBab(string clip, bool firstTime)
        {
            var bab = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => !d.alwaysOpen);
            var player = FindAnyObjectByType<PlayerMotor>();
            if (bab == null || player == null) { Check(false, "Bab el Bhar et voyageur présents"); yield break; }
            yield return Place(player, bab.transform.position, bab.standPoint.position + bab.standPoint.forward * 2f);
            yield return WaitFocus(bab);
            Check(Interactor.Focus == bab && bab.PromptText.Contains("clé"), $"Invite : « {bab.PromptText} »");
            Rec(clip);
            yield return Press(Key.E);
            yield return Wait(1f);
            Check(TravelDoor.Busy, "[E] : la clé tourne, la porte s'ouvre");
            yield return WaitScene(SidiBou);
            Check(SceneManager.GetActiveScene().name == SidiBou, $"Scène chargée : {SceneManager.GetActiveScene().name}");
            var ap = FindObjectsByType<ArrivalPoint>(FindObjectsSortMode.None).FirstOrDefault(a => a.arrivalId == "sidibou.arrivee");
            for (float t = 0; t < 25f && (ArrivalPoint.Playing || SceneLoader.Loading); t += Time.deltaTime) yield return null;
            yield return Wait(firstTime ? 2.5f : 1.2f);
            StopRec();
            player = FindAnyObjectByType<PlayerMotor>();
            CheckUnique("à l'arrivée à Sidi Bou");
            if (ap == null || player == null) { Check(false, "Point d'arrivée de Sidi Bou"); yield break; }
            Check(Vector3.Distance(Flat(player.transform.position), Flat(ap.firstSteps.position)) < 0.4f, $"Arrivée en bas de la rue, devant la porte de Tunis ({player.transform.position:F2})");
            Check(Vector3.Angle(Flat3(player.transform.forward), Flat3(ap.firstSteps.forward)) < 25f, "Tourné vers le haut de la rue");
            Check(InsideAnything(player) == null, $"Aucune collision avec le décor ({InsideAnything(player)})");
            Check(ap.LeavesClosed, "La porte d'arrivée s'est refermée derrière lui");
            Check(!GameState.GameplayLocked, "La main revient au joueur");
            if (!firstTime) Check(FindAnyObjectByType<ChapterTitle>() == null, "Retour : pas de nouveau titre de chapitre");
            yield return Shot(clip + "_arrivee");
        }

        IEnumerator ReturnToMedina(string clip, bool firstTime)
        {
            var door = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => d.alwaysOpen);
            var player = FindAnyObjectByType<PlayerMotor>();
            if (door == null || player == null) { Check(false, "Porte de Tunis et voyageur présents à Sidi Bou"); yield break; }
            Check(door.destinationScene == Medina && door.arrivalId == "medina.retour" && door.crossedFlag != TravelDoor.BabElBharCrossed, "Porte de Tunis : vers la médina, identifiant propre");
            yield return Place(player, door.transform.position + Vector3.forward * 0.6f, door.standPoint.position);
            yield return WaitFocus(door);
            Check(Interactor.Focus == door && door.PromptText == "Rentrer à la médina de Tunis", $"Invite : « {door.PromptText} »");
            Rec(clip);
            if (firstTime) yield return Shot(clip + "_invite");
            yield return Press(Key.E);
            float maxAngle = 0f; bool lightOn = false;
            Quaternion rest = door.leafLeft.localRotation;
            for (float t = 0; t < 12f && !SceneLoader.Loading; t += Time.deltaTime)
            {
                maxAngle = Mathf.Max(maxAngle, Quaternion.Angle(door.leafLeft.localRotation, rest));
                lightOn |= door.seaLight != null && door.seaLight.enabled && door.seaLight.intensity > 1f;
                yield return null;
            }
            Check(maxAngle > 75f, $"Les vantaux s'ouvrent sur leurs gonds ({maxAngle:0}°)");
            Check(lightOn, "La lumière de la médina entre par la porte");
            Check(SaveSystem.HasFlag("porte.sidibou.retour.franchie") && SaveSystem.Data.discoveries.Count(d => d == ReturnDiscId) == 1, "Passage et carnet enregistrés avant le voyage, sans doublon");
            yield return WaitScene(Medina);
            Check(SceneManager.GetActiveScene().name == Medina, $"Scène chargée : {SceneManager.GetActiveScene().name}");
            var ap = FindObjectsByType<ArrivalPoint>(FindObjectsSortMode.None).FirstOrDefault(a => a.arrivalId == "medina.retour");
            for (float t = 0, next = 0; t < 20f && (ArrivalPoint.Playing || SceneLoader.Loading); t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next += 0.4f;
                    var cam = Camera.main; var brain = cam != null ? cam.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
                    var pl = FindAnyObjectByType<PlayerMotor>();
                    Note($"t={t:0.0} caméra {(cam != null ? cam.transform.position.ToString("F1") : "-")} vcam {(brain != null && brain.ActiveVirtualCamera != null ? brain.ActiveVirtualCamera.Name : "-")} voyageur {(pl != null ? pl.transform.position.ToString("F1") : "-")} chargement {SceneLoader.Loading} visée {(cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out var hh, 50f) ? hh.collider.name + " à " + hh.distance.ToString("0.0") : "rien")} rendus {(cam != null ? string.Join(",", Physics.OverlapSphere(cam.transform.position, 0.6f).Select(c => c.name).Take(4)) : "")}");
                    if (firstTime && t > 1.1f && t < 1.5f) StartCoroutine(Shot(clip + "_sortie"));
                }
                yield return null;
            }
            yield return Wait(1.2f);
            StopRec();
            player = FindAnyObjectByType<PlayerMotor>();
            CheckUnique("de retour dans la médina");
            if (ap == null || player == null) { Check(false, "Point d'arrivée « medina.retour » présent"); yield break; }
            Check(Vector3.Distance(Flat(player.transform.position), Flat(ap.firstSteps.position)) < 0.4f, $"Le voyageur ressort de Bab el Bhar, dans la placette ({player.transform.position:F2})");
            Check(Vector3.Angle(Flat3(player.transform.forward), Flat3(ap.firstSteps.forward)) < 25f, "Il tourne le dos à la porte, face à la médina");
            Check(InsideAnything(player) == null, $"Aucune collision avec le décor ({InsideAnything(player)})");
            Check(ap.LeavesClosed, "Bab el Bhar s'est refermée derrière lui");
            Check(FindAnyObjectByType<ChapterTitle>() == null, "Pas de titre de chapitre au retour");
            Check(!GameState.GameplayLocked, "La main revient au joueur");
            var bab = FindObjectsByType<TravelDoor>(FindObjectsSortMode.None).FirstOrDefault(d => !d.alwaysOpen);
            Check(bab != null && bab.IsUnlocked && bab.medallions.All(m => m.studs != null && m.studs.activeSelf), "Bab el Bhar garde ses quatre motifs et s'ouvre encore");
            yield return Shot(clip + "_arrivee");
        }

        // ------------------------------------------------------------------------------------------------ outils
        static PlayerInteractor Interactor => FindAnyObjectByType<PlayerInteractor>();

        static string Snapshot()
        {
            var d = SaveSystem.Data;
            string J(IEnumerable<string> l) => string.Join(",", l.OrderBy(x => x));
            return $"{J(d.flags)}|{J(d.items)}|{J(d.discoveries)}|{J(d.fragments)}|{J(d.challenges.Select(c => c.id + ":" + c.state + ":" + c.stars))}";
        }

        static IEnumerator WaitScene(string name)
        {
            for (float t = 0; t < 4f && !SceneLoader.Loading && SceneManager.GetActiveScene().name != name; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0; t < 90f && (SceneLoader.Loading || SceneManager.GetActiveScene().name != name); t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerator WaitFocus(Interactable target)
        {
            for (float t = 0; t < 2f; t += Time.deltaTime) { var i = Interactor; if (i != null && i.Focus == target) yield break; yield return null; }
        }

        void CheckUnique(string when)
        {
            int players = FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None).Length;
            int listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled);
            int directors = FindObjectsByType<CameraDirector>(FindObjectsSortMode.None).Length;
            int inputs = FindObjectsByType<InputReader>(FindObjectsSortMode.None).Length;
            int journals = FindObjectsByType<DiscoveryJournal>(FindObjectsSortMode.None).Length;
            int uis = FindObjectsByType<GameUI>(FindObjectsSortMode.None).Length;
            int es = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length;
            int managers = FindObjectsByType<ChallengeManager>(FindObjectsSortMode.None).Length;
            int loaders = FindObjectsByType<SceneLoader>(FindObjectsSortMode.None).Length;
            Check(players == 1 && listeners == 1 && directors == 1 && inputs == 1 && journals == 1 && uis == 1 && es == 1 && managers <= 1 && loaders <= 1 && SceneManager.sceneCount == 1,
                  $"Aucun doublon {when} : joueur {players}, AudioListener {listeners}, CameraDirector {directors}, InputReader {inputs}, carnet {journals}, GameUI {uis}, EventSystem {es}, ChallengeManager {managers}, SceneLoader {loaders}, scènes {SceneManager.sceneCount}");
        }

        static string InsideAnything(PlayerMotor p)
        {
            var cc = p.GetComponent<CharacterController>();
            Vector3 a = p.transform.position + Vector3.up * (cc.radius + 0.08f), b = p.transform.position + Vector3.up * (cc.height - cc.radius);
            var hits = Physics.OverlapCapsule(a, b, cc.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.transform.root != p.transform.root && h != cc).ToList();
            return hits.Count == 0 ? null : string.Join(", ", hits.Select(h => h.name));
        }

        static Vector2 Flat(Vector3 v) => new(v.x, v.z);
        static Vector3 Flat3(Vector3 v) => new(v.x, 0, v.z);
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        static IEnumerator Place(PlayerMotor p, Vector3 pos, Vector3 look)
        {
            var cc = p.GetComponent<CharacterController>();
            cc.enabled = false;
            p.transform.position = pos + Vector3.up * 0.05f;
            Vector3 d = look - pos; d.y = 0;
            if (d.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(d);
            cc.enabled = true;
            yield return Wait(0.5f);
        }

        IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(key));
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
            InputSystem.QueueStateEvent(_kb, new KeyboardState());
            yield return null;
        }

        IEnumerator Press(Key key)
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
            StopRec();
            Application.logMessageReceived -= OnLog;
            _log.Insert(0, $"Aller-retour Médina ⇄ Sidi Bou Saïd : {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

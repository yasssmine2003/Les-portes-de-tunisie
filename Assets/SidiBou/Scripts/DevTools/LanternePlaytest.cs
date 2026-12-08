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

namespace PortesDeTunisie.SidiBou.DevTools
{
    /// <summary>
    /// Banc d'essai de la séquence 1 (« La lanterne inachevée ») en mode Jeu, au clavier virtuel uniquement (E, Z/S, Q/D, H, Échap),
    /// sauvegarde vierge en mémoire. Reprend les 12 tests de Docs/SidiBou_Puzzle1_Atelier.md (§ 9) : invite, prendre / poser /
    /// retirer / échanger / reposer, rotation, 0 angle, 1 angle, anneau mal orienté, indices 1 à 3 des deux étapes, aide proposée
    /// après 3 échecs, Échap sans pénalité, réussite et récompenses, rechargement, aller-retour par la médina sans doublon.
    /// Rapport : Screenshots/Lanterne/report.txt ; vidéo (option) : images dans Screenshots/Lanterne/frames_*.
    /// </summary>
    public class LanternePlaytest : MonoBehaviour
    {
        public const string Flag = "LanternePlaytest", VideoFlag = "LanternePlaytest.Video";
        const string SidiBou = "SidiBou_RueDesArtisans", Medina = "Medina_01_MainStreet";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "Lanterne"));
        readonly StringBuilder _log = new();
        readonly List<string> _errors = new();
        Keyboard _kb;
        int _pass, _fail;
        bool _video;
        string _frameDir; int _frame;

        LanternChallenge _lc;
        ChallengeStation _st;
        PlayerInteractor _pi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~LanternePlaytest");
            DontDestroyOnLoad(go);
            var d = go.AddComponent<LanternePlaytest>();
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
            foreach (var d in Directory.GetDirectories(Dir, "frames_*")) Directory.Delete(d, true);
            foreach (var f in Directory.GetFiles(Dir, "jeu_*.png")) File.Delete(f);
            File.WriteAllText(Progress, "");
            _kb = InputSystem.AddDevice<Keyboard>("LanterneKeyboard");
            Application.logMessageReceived += OnLog;
            yield return Wait(2.5f);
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

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) _errors.Add($"[{type}] {msg}");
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
            Section("0. Mise en place");
            Check(SceneManager.GetActiveScene().name == SidiBou, $"Scène : {SceneManager.GetActiveScene().name}");
            Find();
            var cm = ChallengeManager.Instance;
            Check(_lc != null && _st != null && cm != null && _pi != null, "Lanterne, station, gestionnaire de défis et joueur présents");
            if (_lc == null || _st == null || cm == null || _pi == null) yield break;
            Check(cm.regionName == "Sidi Bou Saïd", $"Région du gestionnaire : {cm.regionName}");
            Check(Object.FindObjectsByType<ChallengeManager>(FindObjectsSortMode.None).Length == 1, "Un seul ChallengeManager");
            var data = _lc.data;
            Check(cm.State(data) == ChallengeState.Available, $"Défi {data.id} disponible : {cm.State(data)}");
            Check(_lc.Placed == 0 && Enumerable.Range(0, 4).All(i => _lc.WhereIs(i) == -1), "Les 4 plaques sont au râtelier, la lanterne est vide");

            Rec("lanterne");
            // ---------------------------------------------------------------- 1. invite et entrée
            Section("1. L'invite apparaît dans l'atelier ; E lance l'intro, puis le gros plan");
            yield return Approach();
            Check(_pi.Focus == _st, $"Invite de la lanterne au seuil de l'atelier ({(_pi.Focus != null ? _pi.Focus.PromptText : "aucune")})");
            Check(_st.PromptText == "Examiner la lanterne inachevée", $"Texte de l'invite : {_st.PromptText}");
            CheckView("Avant le défi");
            yield return Shot("jeu_01_invite");
            yield return EnterChallenge();
            Check(_lc.IsRunning, "Le défi tourne après l'introduction");
            var brainCam = CameraDirector.Instance != null ? CameraDirector.Instance.ActiveCamera : null;
            Check(brainCam == _lc.closeUp, $"Caméra active : gros plan de l'établi ({(brainCam != null ? brainCam.name : "aucune")})");
            Check(GameState.GameplayLocked, "Le voyageur ne se déplace pas pendant le défi");
            yield return Wait(1.2f);
            yield return Shot("jeu_02_gros_plan");

            // ---------------------------------------------------------------- 2. prendre, poser, retirer, échanger, reposer
            Section("2. Prendre, poser, retirer, échanger, reposer : chaque plaque à une seule place");
            yield return Select(0); yield return Tap(Key.E);
            Check(_lc.Held == 0, "E sur le Poisson : il vient en main");
            Check(Invariant(), "Invariant après prise");
            yield return Wait(0.6f); yield return Shot("jeu_03_en_main");
            yield return Tap(Key.E);
            int front = _lc.WindowOfWind(0);
            Check(_lc.Held == -1 && _lc.PlateInWindow(front) == 0, "E : le Poisson est posé dans la fenêtre de face");
            Check(Invariant(), "Invariant après pose");
            yield return Select(1); yield return Tap(Key.E); yield return Tap(Key.E);
            Check(_lc.PlateInWindow(front) == 1 && _lc.Held == 0, "Échange : le Croissant prend la fenêtre, le Poisson revient en main");
            Check(Invariant(), "Invariant après échange");
            yield return Select(LanternChallenge.CurRack); yield return Tap(Key.E);
            Check(_lc.Held == -1 && _lc.WhereIs(0) == -1, "Reposer : le Poisson retourne au râtelier");
            yield return Select(LanternChallenge.CurFront); yield return Tap(Key.E);
            Check(_lc.Held == 1 && _lc.PlateInWindow(front) == -1, "Retirer : le Croissant revient en main, la fenêtre est vide");
            yield return Select(2); yield return Tap(Key.E);
            Check(_lc.Held == 2 && _lc.WhereIs(1) == -1, "Échange au râtelier : on prend le Soleil, le Croissant retourne au râtelier");
            yield return Select(LanternChallenge.CurRack); yield return Tap(Key.E);
            Check(_lc.Held == -1 && _lc.Placed == 0 && Invariant(), "Tout est revenu au râtelier, aucune plaque perdue");

            // ---------------------------------------------------------------- 3. rotation
            Section("3. Rotation du plateau : 4 quarts de tour ramènent à l'état initial");
            int r0 = _lc.Rotation;
            yield return Select(0); yield return Tap(Key.E); yield return Tap(Key.E); // le Poisson dans la fenêtre de face, pour voir le plateau tourner
            int wFish = _lc.WhereIs(0);
            for (int i = 0; i < 4; i++)
            {
                yield return Tap(Key.D, 0.05f, 0.55f);
                if (i == 0) { Check(_lc.Rotation == (r0 + 3) % 4 && _lc.WindOfWindow(wFish) == 3, $"D : quart de tour, le Poisson part vers Gharbi (vent {_lc.WindOfWindow(wFish)})"); yield return Shot("jeu_04_quart_de_tour"); }
            }
            yield return Wait(0.6f);
            float yaw = _lc.turntable.localEulerAngles.y;
            Check(_lc.Rotation == r0 && (Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) < 2f), $"Après 4 quarts de tour : même orientation (rotation {_lc.Rotation}, angle {yaw:0.0}°)");
            yield return Tap(Key.A, 0.05f, 0.55f);
            Check(_lc.Rotation == (r0 + 1) % 4, "Q : quart de tour dans l'autre sens");
            yield return Tap(Key.D, 0.05f, 0.55f);
            Check(_lc.Rotation == r0 && _lc.WhereIs(0) == wFish, "Rotation sans effet sur les plaques posées");
            yield return Clear();
            Check(_lc.Placed == 0 && _lc.Held == -1, "Lanterne vidée au clavier");

            // ---------------------------------------------------------------- 4. zéro angle juste
            Section("4. Un ordre avec 0 angle juste, allumé : échec « angles », état conservé");
            yield return Arrange(new[] { 0, 3, 2, 1 }, 0);
            Check(_lc.CornersOk == 0 && _lc.Placed == 4, $"Ordre posé : {Describe()} — angles justes : {_lc.CornersOk}");
            Check(_lc.CursorEntry == LanternChallenge.CurWick, "Les 4 fenêtres pleines : le choix passe sur la mèche");
            yield return Shot("jeu_05_quatre_plaques");
            var before = Snapshot();
            yield return LightAndWait("jeu_06_echec_angles");
            Check(LanternChallenge.LastOutcome == "angles", $"Résultat : {LanternChallenge.LastOutcome}");
            Check(LanternChallenge.LastLine == _lc.lineCorners, $"Am Salah : « {LanternChallenge.LastLine} »");
            Check(Snapshot() == before && !_lc.Lit, "La mèche s'éteint, les plaques restent en place");
            Check(cm.Record(data).failures == 1, $"Échecs comptés : {cm.Record(data).failures}");

            // ---------------------------------------------------------------- 8a. indices de l'étape « ordre »
            Section("8a. Indices 1 à 3 de l'étape « ordre » (touche H, voix d'Am Salah)");
            for (int lvl = 1; lvl <= 3; lvl++)
            {
                yield return Tap(Key.H); yield return Wait(0.4f);
                var hint = data.Hint(0, lvl);
                Check(DialogueView.LastSaid == hint.text, $"Indice {lvl} : « {DialogueView.LastSaid} »");
                if (lvl >= 2) Check(GameObject.Find("~IndiceLueur") != null, $"Indice {lvl} : un élément s'éclaire");
                if (lvl == 2) yield return Shot("jeu_07_indice_ordre_2");
                yield return Wait(1.6f);
            }
            Check(cm.Record(data).hintsUsed == 3, $"Indices comptés : {cm.Record(data).hintsUsed}");

            // ---------------------------------------------------------------- 9. Échap
            Section("9. Échap en cours de puzzle : retour au jeu sans pénalité");
            yield return Wait(2f);
            yield return Tap(Key.Escape);
            for (float t = 0; t < 4f && !(DialogueView.Instance != null && DialogueView.Instance.IsOpen); t += Time.deltaTime) yield return null;
            yield return WaitDialogues(10f, true);
            yield return Wait(1f);
            Check(!_lc.IsRunning && cm.Active == null, "Le défi est quitté");
            Check(cm.State(data) == ChallengeState.Available, $"Défi toujours disponible : {cm.State(data)}");
            Check(!GameState.GameplayLocked, "Le voyageur reprend la main");
            Check(Snapshot() == before, "Les plaques posées restent en place");
            CheckView("Après Échap");
            yield return Shot("jeu_08_apres_echap");
            yield return EnterChallenge();
            Check(_lc.IsRunning, "On peut reprendre le défi");

            // ---------------------------------------------------------------- 5. un angle juste
            Section("5. Un ordre avec 1 angle juste : échec, l'angle juste reste net");
            yield return Clear();
            yield return Arrange(new[] { 0, 2, 1, 3 }, 0);
            Check(_lc.CornersOk == 1 && _lc.CornerOk(3), $"Ordre posé : {Describe()} — angles justes : {_lc.CornersOk} (angle Gharbi-Bahri)");
            yield return LightAndWait("jeu_09_echec_un_angle", 2.0f, () =>
            {
                Check(_lc.cornerSparks[3] != null && !_lc.cornerSparks[3].enabled, "Pas d'éclat brisé à l'angle juste");
                Check(Enumerable.Range(0, 3).All(j => _lc.cornerSparks[j] != null && _lc.cornerSparks[j].enabled), "Éclats brisés aux trois angles faux");
            });
            Check(LanternChallenge.LastOutcome == "angles", $"Résultat : {LanternChallenge.LastOutcome}");

            // ---------------------------------------------------------------- 6. anneau juste, mal orienté
            Section("6. Le bon anneau mal orienté : échec « orientation »");
            yield return Clear();
            yield return Arrange(new[] { 0, 1, 2, 3 }, 2);
            Check(_lc.RingOk && !_lc.Solved && _lc.PlateFacingWind(0) == 2, $"Anneau juste, le Soleil regarde Bahri ({Describe()})");

            Section("8b. Indices 1 à 3 de l'étape « orientation »");
            for (int lvl = 1; lvl <= 3; lvl++)
            {
                yield return Tap(Key.H); yield return Wait(0.4f);
                var hint = data.Hint(1, lvl);
                Check(DialogueView.LastSaid == hint.text, $"Indice {lvl} : « {DialogueView.LastSaid} »");
                if (lvl == 3) yield return Shot("jeu_10_indice_orientation_3");
                yield return Wait(1.6f);
            }
            yield return Wait(2f);
            yield return LightAndWait("jeu_11_echec_orientation");
            Check(LanternChallenge.LastOutcome == "orientation", $"Résultat : {LanternChallenge.LastOutcome}");
            Check(LanternChallenge.LastLine == _lc.lineOrientation, $"Am Salah : « {LanternChallenge.LastLine} »");
            Check(cm.Record(data).failures == 2, $"Échecs de cette tentative : {cm.Record(data).failures} (le compteur repart à chaque reprise)");

            Section("8c. Aide proposée d'elle-même après 3 échecs");
            yield return Clear();
            yield return Arrange(new[] { 0, 3, 2, 1 }, 0);
            yield return LightAndWait("jeu_12_troisieme_echec");
            Check(cm.Record(data).failures == 3, $"Échecs : {cm.Record(data).failures}");
            Check(DialogueView.LastSaid == _lc.helpOfferLine, $"Am Salah propose son aide : « {DialogueView.LastSaid} »");

            // ---------------------------------------------------------------- 7. la solution
            Section("7. La solution : réussite, projections, défi réussi, lanterne en besace, carnet");
            yield return Wait(2f);
            yield return Clear();
            yield return Arrange(new[] { 0, 1, 2, 3 }, 0);
            Check(_lc.Solved, $"Solution posée : {Describe()}");
            yield return Shot("jeu_13_solution_posee");
            yield return Select(LanternChallenge.CurWick); yield return Tap(Key.E);
            yield return Wait(2.4f);
            Check(_lc.projectors.All(p => p != null && p.enabled && p.cookie != null), "Les 4 motifs sont projetés");
            yield return Shot("jeu_14_reussite_projection");
            yield return Wait(3.4f);
            yield return Shot("jeu_15_reussite_tour");
            for (float t = 0; t < 12f && LanternChallenge.LastLine != _lc.lineSymbols; t += Time.deltaTime) yield return null;
            Check(LanternChallenge.LastLine == _lc.lineSymbols, "Am Salah nomme les quatre figures des angles");
            yield return Wait(1.4f);
            var camA = CameraDirector.Instance != null ? CameraDirector.Instance.ActiveCamera : null;
            Check(_lc.symbolsCam != null && camA == _lc.symbolsCam, $"Gros plan des angles ({(camA != null ? camA.name : "aucune")})");
            yield return Shot("jeu_15a_angle_vague");
            yield return Wait(2.0f); yield return Shot("jeu_15b_angle_etoile");
            yield return Wait(2.0f); yield return Shot("jeu_15c_angle_croissant");
            yield return Wait(2.0f); yield return Shot("jeu_15d_angle_feuille");
            Check(LanternChallenge.CornersRevealed == 4 && LanternChallenge.CornerShown == LanternChallenge.Figure.Feuille, $"Les quatre angles présentés un à un, la feuille en dernier ({LanternChallenge.CornersRevealed})");
            for (float t = 0; t < 6f && !LanternChallenge.SymbolsShown; t += Time.deltaTime) yield return null;
            yield return Wait(0.3f);
            Check(Mathf.Abs(Mathf.DeltaAngle(_lc.turntable.localEulerAngles.y, _lc.Rotation * 90f)) < 1f, $"Le plateau revient à sa position ({_lc.turntable.localEulerAngles.y:0.0}°)");
            for (float t = 0; t < 15f && _lc.IsRunning; t += Time.deltaTime) yield return null;
            for (float t = 0; t < 10f && !(DialogueView.Instance != null && DialogueView.Instance.IsOpen); t += Time.deltaTime) yield return null;
            yield return Wait(1.5f);
            yield return Shot("jeu_15e_fin_dialogue");
            yield return WaitDialogues(30f, true);
            yield return Wait(1.5f);
            Check(LanternChallenge.LastOutcome == "reussite", $"Résultat : {LanternChallenge.LastOutcome}");
            Check(cm.State(data) == ChallengeState.Completed, $"Défi {data.id} : {cm.State(data)}, {cm.Stars(data)} étoile(s)");
            Check(_lc.reward != null && SaveSystem.HasItem(_lc.reward.id), "La lanterne du guetteur est en besace");
            Check(KeyItemData.All.Any(i => i.id == "item.fanous.manar"), "Le carnet trouve l'objet (Resources/Items)");
            Check(DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Entries.Any(e => e.id == "sidibou.lanterne"), "Entrée de carnet « La lanterne du guetteur »");
            Check(SaveSystem.HasFlag(_lc.objectiveFlag), $"Nouvel objectif : drapeau {_lc.objectiveFlag}");
            Check(LanternChallenge.SymbolsShown, "La séquence des quatre lumières a été jouée");
            Check(SaveSystem.HasFlag("sidibou.symboles"), "Drapeau sidibou.symboles (les quatre symboles sont connus)");
            Check(DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Entries.Any(e => e.id == "sidibou.lumieres"), "Entrée de carnet « Les quatre lumières »");
            var figs = Enumerable.Range(0, 4).Select(j => _lc.plates[_lc.PlateInWindow(j)].left).ToList();
            Check(figs.Distinct().Count() == 4 && figs.Contains(LanternChallenge.Figure.Feuille) && figs.Contains(LanternChallenge.Figure.Croissant)
                  && figs.Contains(LanternChallenge.Figure.Vague) && figs.Contains(LanternChallenge.Figure.Etoile), $"Les angles portent Feuille, Croissant, Vague, Étoile ({string.Join(", ", figs)})");
            int iv = figs.IndexOf(LanternChallenge.Figure.Vague);
            var tour = Enumerable.Range(0, 4).Select(k => figs[(iv + k) % 4]).ToArray();
            var reponse = new[] { LanternChallenge.Figure.Feuille, LanternChallenge.Figure.Croissant, LanternChallenge.Figure.Vague, LanternChallenge.Figure.Etoile };
            bool devoile = Enumerable.Range(0, 4).Any(r => Enumerable.Range(0, 4).All(k => tour[(r + k) % 4] == reponse[k]) || Enumerable.Range(0, 4).All(k => tour[(r + 4 - k) % 4] == reponse[k]));
            Check(!devoile, $"Le tour de la lanterne ne donne pas l'ordre final ({string.Join(" → ", tour)})");
            Check(_lc.lineSymbols.IndexOf("vague") < _lc.lineSymbols.IndexOf("étoile") && _lc.lineSymbols.IndexOf("étoile") < _lc.lineSymbols.IndexOf("croissant"), "Am Salah les nomme dans l'ordre du tour, pas dans celui de la solution");
            Check(_lc.Lit && _lc.Solved, "La lanterne finie reste allumée sur l'établi");
            Check(!GameState.GameplayLocked && !_lc.IsRunning, "Le voyageur reprend la main");
            CheckView("Après la réussite");
            yield return Shot("jeu_16_apres_reussite");

            // ---------------------------------------------------------------- 10. pas de relance, persistance, aller-retour
            Section("10. Après la réussite : pas de relance ; rechargement et aller-retour sans doublon");
            yield return Approach();
            Check(_pi.Focus != _st && !_st.CanInteract(_pi), "Revenir à l'atelier ne relance pas le puzzle");
            StopRec();
            var json = JsonUtility.ToJson(SaveSystem.Data);
            Check(json.Contains("sidibou.atelier") && json.Contains("item.fanous.manar") && json.Contains("sidibou.lanterne"), "La sauvegarde (JSON) contient le défi, l'objet et l'entrée");

            SceneLoader.Load(Medina, "Retour à la médina de Tunis", "", "medina.retour", null, null);
            yield return WaitLoad(Medina);
            Check(SceneManager.GetActiveScene().name == Medina, "Arrivée à la médina");
            Check(SaveSystem.HasItem("item.fanous.manar"), "La lanterne est toujours en besace à la médina");
            // ancienne sauvegarde (défi réussi avant les « quatre lumières ») : les symboles seront notés au retour, une seule fois
            SaveSystem.Data.flags.Remove("sidibou.symboles"); SaveSystem.Data.discoveries.Remove("sidibou.lumieres");
            yield return Wait(1f);
            SceneLoader.Load(SidiBou, "Sidi Bou Saïd", "", null, null, null);
            yield return WaitLoad(SidiBou);
            yield return Wait(1.5f);
            Find();
            Check(_lc != null && _lc.Solved && _lc.Lit, "De retour à Sidi Bou : la lanterne est montée et allumée");
            Check(_lc != null && Enumerable.Range(0, 4).All(k => _lc.PlateFacingWind(k) == LanternChallenge.Solution[k]), "Chaque plaque face à son vent");
            Check(ChallengeManager.Instance != null && ChallengeManager.Instance.State(_lc.data) == ChallengeState.Completed, "Le défi est toujours réussi");
            Check(_st != null && !_st.CanInteract(_pi), "La station ne relance pas le puzzle");
            Check(SaveSystem.Data.items.Count(i => i == "item.fanous.manar") == 1, "Objet présent une seule fois");
            Check(SaveSystem.Data.discoveries.Count(i => i == "sidibou.lanterne") == 1, "Entrée de carnet présente une seule fois");
            Check(SaveSystem.Data.challenges.Count(c => c.id == "sidibou.atelier") == 1, "Un seul enregistrement du défi");
            Check(SaveSystem.Data.flags.Count(f => f == "sidibou.symboles") == 1 && SaveSystem.Data.discoveries.Count(i => i == "sidibou.lumieres") == 1,
                  "Ancienne sauvegarde : symboles et entrée « Les quatre lumières » ajoutés au retour, une seule fois");
            Check(Object.FindObjectsByType<ChallengeManager>(FindObjectsSortMode.None).Length == 1, "Un seul ChallengeManager après l'aller-retour");
            yield return Approach();
            yield return Shot("jeu_17_retour_atelier");

            Section("Console");
            var errs = _errors.Where(e => !e.Contains("Failed to capture screen shot")).ToList();
            Check(errs.Count == 0, $"Aucune erreur ni exception dans la console ({errs.Count})");
            foreach (var e in _errors.Take(12)) Note(e);
        }

        // ================================================================================================ outils
        void Find()
        {
            _lc = Object.FindAnyObjectByType<LanternChallenge>();
            _st = _lc != null ? _lc.station : null;
            _pi = Object.FindAnyObjectByType<PlayerInteractor>();
        }

        /// <summary>Place le voyageur au seuil de l'atelier, tourné vers la lanterne.</summary>
        IEnumerator Approach()
        {
            var p = _pi.transform;
            var cc = p.GetComponent<CharacterController>();
            var motor = p.GetComponent<PlayerMotor>();
            if (cc) cc.enabled = false;
            var at = _st.InteractionPosition;
            // poser le voyageur sur le sol réel (l'atelier est plus haut que le bas de la rue : garder l'ancienne hauteur le faisait passer sous le sol)
            at.y = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out var hit, 10f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y + 0.05f : at.y;
            var look = _lc.transform.position - at; look.y = 0;
            p.SetPositionAndRotation(at - look.normalized * 0.15f, Quaternion.LookRotation(look));
            if (cc) cc.enabled = true;
            if (motor) motor.FaceTowards(_lc.transform.position);
            yield return Wait(1.2f);
        }

        IEnumerator EnterChallenge()
        {
            yield return Tap(Key.E);
            for (float t = 0; t < 4f && !(DialogueView.Instance != null && DialogueView.Instance.IsOpen); t += Time.deltaTime) yield return null;
            yield return Wait(1.0f);
            yield return Shot("jeu_intro_" + (_shotIntro++));
            yield return WaitDialogues(30f, true);
            for (float t = 0; t < 3f && !_lc.IsRunning; t += Time.deltaTime) yield return null;
            yield return Wait(0.5f);
        }
        int _shotIntro;

        /// <summary>Attend la fin des dialogues ; advance : appuie sur E pour passer les répliques.</summary>
        IEnumerator WaitDialogues(float max, bool advance = false)
        {
            float t0 = Time.time;
            while (Time.time - t0 < max)
            {
                bool open = DialogueView.Instance != null && DialogueView.Instance.IsOpen;
                if (!open) { yield return Wait(0.3f); if (!(DialogueView.Instance != null && DialogueView.Instance.IsOpen)) yield break; continue; }
                if (advance) { yield return Wait(1.1f); yield return Tap(Key.E); }
                else yield return null;
            }
        }

        IEnumerator Select(int entry)
        {
            for (int i = 0; i < 10 && _lc.CursorEntry != entry; i++) yield return Tap(Key.S, 0.05f, 0.3f);
            if (_lc.CursorEntry != entry) Note($"choix introuvable : {entry} (choix actuel {_lc.CursorEntry})");
        }

        /// <summary>Vide la lanterne au clavier : à chaque quart de tour, retirer la plaque de face et la reposer au râtelier.</summary>
        IEnumerator Clear()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_lc.PlateInWindow(_lc.WindowOfWind(0)) >= 0)
                {
                    yield return Select(LanternChallenge.CurFront); yield return Tap(Key.E);
                    yield return Select(LanternChallenge.CurRack); yield return Tap(Key.E);
                }
                yield return Tap(Key.D, 0.05f, 0.55f);
            }
        }

        /// <summary>Monte la plaque ring[j] dans la fenêtre j (au clavier), puis tourne jusqu'à ce que la fenêtre bahriWindow regarde Bahri.</summary>
        IEnumerator Arrange(int[] ring, int bahriWindow)
        {
            for (int n = 0; n < 4; n++)
            {
                int j = _lc.WindowOfWind(0);
                yield return Select(ring[j]); yield return Tap(Key.E);
                yield return Select(LanternChallenge.CurFront); yield return Tap(Key.E);
                if (n < 3) yield return Tap(Key.D, 0.05f, 0.55f);
            }
            for (int i = 0; i < 4 && _lc.WindowOfWind(0) != bahriWindow; i++) yield return Tap(Key.D, 0.05f, 0.55f);
            yield return Wait(0.5f);
        }

        IEnumerator LightAndWait(string shot, float shotAt = 1.8f, System.Action during = null)
        {
            yield return Select(LanternChallenge.CurWick);
            yield return Tap(Key.E);
            yield return Wait(shotAt);
            during?.Invoke();
            yield return Shot(shot);
            for (float t = 0; t < 15f && _lc.Busy; t += Time.deltaTime) yield return null;
            yield return Wait(0.8f);
        }

        string Snapshot() => string.Join(",", Enumerable.Range(0, 4).Select(j => _lc.PlateInWindow(j))) + "|" + _lc.Rotation;

        string Describe() => string.Join(", ", Enumerable.Range(0, 4).Select(k =>
        {
            int p = _lc.PlateFacingWind(k);
            return $"{LanternChallenge.WindFr[k]} {(p >= 0 ? _lc.plates[p].name : "vide")}";
        }));

        bool Invariant()
        {
            var seen = new HashSet<int>();
            for (int j = 0; j < 4; j++) { int p = _lc.PlateInWindow(j); if (p >= 0 && !seen.Add(p)) return false; }
            if (_lc.Held >= 0 && !seen.Add(_lc.Held)) return false;
            for (int i = 0; i < 4; i++)
            {
                var t = _lc.plates[i].t; int w = _lc.WhereIs(i);
                if (w >= 0 && t.parent != _lc.windows[w]) return false;
                if (w == -1 && t.parent != _lc.plates[i].rackSlot) return false;
                if (w == -2 && t.parent != null) return false;
            }
            return true;
        }

        IEnumerator WaitLoad(string scene)
        {
            for (float t = 0; t < 40f && (SceneLoader.Loading || SceneManager.GetActiveScene().name != scene); t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(1f);
        }

        IEnumerator Tap(Key key, float hold = 0.05f, float after = 0.35f)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(key));
            yield return null; yield return null;
            for (float t = 0; t < hold; t += Time.deltaTime) yield return null;
            InputSystem.QueueStateEvent(_kb, new KeyboardState());
            yield return Wait(after);
        }

        /// <summary>La caméra de jeu est revenue : une caméra de zone, pas plongeante, qui voit le voyageur.</summary>
        void CheckView(string when)
        {
            var cam = Camera.main;
            var active = CameraDirector.Instance != null ? CameraDirector.Instance.ActiveCamera : null;
            if (cam == null || _pi == null) { Check(false, $"{when} : caméra ou voyageur introuvable"); return; }
            float pitch = Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x);
            var vp = cam.WorldToViewportPoint(_pi.transform.position + Vector3.up * 1f);
            bool seen = vp.z > 0 && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
            // rien entre l'objectif et le voyageur (sol, mur) : sinon il est « à l'écran » mais caché
            if (seen && Physics.Linecast(cam.transform.position, _pi.transform.position + Vector3.up * 1f, out var block, ~0, QueryTriggerInteraction.Ignore)
                && !block.transform.IsChildOf(_pi.transform)) seen = false;
            Check(active != null && active != _lc.closeUp && pitch < 45f && seen,
                $"{when} : caméra {(active != null ? active.name : "aucune")}, inclinaison {pitch:0}°, voyageur à l'écran {seen} (cam {cam.transform.position}, voyageur {_pi.transform.position})");
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        void Finish()
        {
            StopRec();
            Application.logMessageReceived -= OnLog;
            _log.Insert(0, $"La lanterne inachevée (séquence 1, Sidi Bou Saïd) : {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

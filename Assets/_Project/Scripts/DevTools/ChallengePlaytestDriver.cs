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
    /// Test automatisé de la Phase 1 (éditeur uniquement), joué avec un clavier virtuel sur une sauvegarde vierge en mémoire :
    /// Bey (quête), chat (guidage [H]), défi « L'apprenti chaouachi » complet (erreurs, indice proposé, indice, réussite),
    /// récompenses (fragment, carte, étoiles, jauge), carnet à onglets. Rapport et captures : Temp/ChallengePlaytest.
    /// </summary>
    public class ChallengePlaytestDriver : MonoBehaviour
    {
        public const string Flag = "ChallengePlaytest";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "ChallengePlaytest"));

        readonly StringBuilder _log = new();
        Keyboard _kb;
        int _pass, _fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~ChallengePlaytestDriver").AddComponent<ChallengePlaytestDriver>();
        }

        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; _log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {what}"); }
        void Note(string s) => _log.AppendLine("      " + s);

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f);
            // (l'indépendance vis-à-vis du focus de l'éditeur est assurée par TestFocusGuard)
            _kb = InputSystem.AddDevice<Keyboard>("ChallengeKeyboard");
            yield return new WaitForSeconds(2f);

            var player = FindAnyObjectByType<PlayerMotor>();
            var cm = ChallengeManager.Instance;
            var bey = FindAnyObjectByType<QuestGiver>();
            var cat = HintGuideCat.Instance;
            var station = ChallengeStation.Stations.FirstOrDefault();
            var runner = station != null ? station.runner as ChechiaChallenge : null;
            Check(SaveSystem.IsEphemeral, "Test sur une sauvegarde vierge en mémoire (le fichier du joueur n'est pas touché)");
            Check(player != null && player.name.Contains("Voyageur"), $"Le joueur incarne le voyageur ({(player ? player.name : "absent")})");
            Check(FindObjectsByType<PlayerMotor>().Length == 1, "Un seul PlayerMotor dans la scène (le Bey n'est plus contrôlable)");
            Check(cm != null && cm.challenges.Count > 0, $"ChallengeManager présent ({(cm ? cm.challenges.Count : 0)} défi(s))");
            Check(bey != null && cat != null && station != null && runner != null, "Bey (QuestGiver), Qattous (HintGuideCat) et station Chéchia présents");
            Check(DialogueView.Instance != null && MemoryGaugeView.Instance != null && RewardFX.Instance != null, "Dialogue, jauge Mémoire et effets de récompense présents");
            if (player == null || cm == null || bey == null || station == null || runner == null) { Finish(); yield break; }
            var data = runner.data;
            Check(cm.State(data) == ChallengeState.Locked, $"Défi verrouillé avant la rencontre du Bey ({cm.State(data)})");
            Check(Mathf.Approximately(cm.Memory, 0f), $"Jauge Mémoire à 0 au départ ({cm.Memory:P0})");
            yield return Shot("01_start_bey_waiting");

            // ---- défi verrouillé : l'artisan renvoie vers le Bey
            yield return GoTo(player, station.InteractionPosition, station.host.position);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.6f);
            Check(DialogueView.Instance.IsOpen, "Défi verrouillé : l'artisan parle (renvoi vers le Bey)");
            yield return Shot("02_locked_artisan");
            yield return AdvanceDialogue();
            Check(cm.State(data) == ChallengeState.Locked && cm.Active == null, "Le défi reste verrouillé, aucun défi en cours");
            yield return new WaitForSeconds(0.8f);

            // ---- le Bey confie les défis
            yield return GoTo(player, bey.transform.position + (player.transform.position - bey.transform.position).normalized * 1.3f, bey.transform.position);
            yield return GoTo(player, bey.transform.position + bey.transform.forward * 1.4f, bey.transform.position);
            yield return new WaitForSeconds(0.6f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.2f);
            Check(DialogueView.Instance.IsOpen, "[E] devant le Bey ouvre le dialogue");
            yield return Shot("03_bey_dialogue");
            yield return AdvanceDialogue();
            Check(SaveSystem.HasFlag(QuestGiver.IntroFlag), "Le Bey a confié les défis (drapeau bey.intro)");
            Check(cm.State(data) == ChallengeState.Available, $"Défi Chéchia disponible ({cm.State(data)})");
            yield return new WaitForSeconds(1f);

            // ---- [H] : Qattous conduit au défi
            float before = Vector3.Distance(cat.transform.position, station.catSpot.position);
            yield return Tap(Key.H);
            yield return new WaitForSeconds(4f);
            float ahead = Vector3.Distance(cat.transform.position, player.transform.position);
            Check(ahead > 2f && ahead < cat.waitForPlayer + 1.5f, $"[H] : Qattous part devant et attend le voyageur ({ahead:0.0} m d'avance)");
            // le voyageur le suit (par bonds, comme un joueur qui marche derrière lui)
            for (int k = 0; k < 12 && Vector3.Distance(cat.transform.position, station.catSpot.position) > 1.2f; k++)
            {
                Vector3 behind = cat.transform.position - cat.transform.forward * 1.6f;
                yield return GoTo(player, behind, cat.transform.position);
                yield return new WaitForSeconds(1.2f);
            }
            float after = Vector3.Distance(cat.transform.position, station.catSpot.position);
            Check(after < 1.5f, $"[H] : Qattous conduit jusqu'au défi ({before:0.0} m → {after:0.0} m du défi)");
            yield return Shot("04_cat_leading");

            // ---- démarrage du défi
            yield return GoTo(player, station.InteractionPosition, station.host.position);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.6f);
            Check(DialogueView.Instance.IsOpen, "Introduction d'Am Hédi");
            yield return AdvanceDialogue();
            yield return new WaitForSeconds(0.6f);
            Check(runner.IsRunning && cm.Active == data, "Le défi est en cours (étape 1 : ordre des étapes)");
            yield return Shot("05_stage1_cards");

            // ---- étape 1 : trois vérifications ratées → l'indice est proposé
            for (int i = 0; i < 6; i++) yield return Tap(Key.D);  // curseur sur « Vérifier »
            for (int i = 0; i < 3; i++) { yield return Tap(Key.E); yield return new WaitForSeconds(0.6f); }
            Check(cm.Record(data).failures >= 3, $"Erreurs comptées sans punition ({cm.Record(data).failures})");
            yield return Shot("06_stage1_hint_offered");
            yield return Tap(Key.H);
            yield return new WaitForSeconds(1.2f);
            Check(cm.HintsUsed == 1, $"[H] donne un indice ({cm.HintsUsed})");
            yield return Tap(Key.H);
            yield return new WaitForSeconds(0.8f);
            yield return Tap(Key.H);
            yield return new WaitForSeconds(0.8f);
            Check(cm.HintsUsed == 3, $"Trois niveaux d'indice ({cm.HintsUsed})");
            yield return Shot("07_stage1_solved_by_hints");
            yield return Tap(Key.E); // « Vérifier »
            yield return new WaitForSeconds(3.2f);
            Check(runner.Stage == 1, $"Étape 1 réussie → étape 2 (observation du rouge) [stage {runner.Stage}]");
            yield return Shot("08_stage2_reds");

            // ---- étape 2 : une erreur, puis la bonne chéchia
            int wrong = runner.correctCandidate == 0 ? 1 : 0;
            yield return Tap(Key.E); // le curseur est sur la première chéchia
            yield return new WaitForSeconds(0.8f);
            Note($"Chéchia désignée : {wrong}, bonne : {runner.correctCandidate}");
            for (int k = 0; k < 6 && runner.IsRunning; k++)
            {
                yield return Tap(Key.D);
                yield return new WaitForSeconds(0.25f);
                yield return Tap(Key.E);
                yield return new WaitForSeconds(0.9f);
            }
            for (float t = 0; t < 3f && RewardFX.Instance.Busy == false && cm.Active != null; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(2.2f);
            yield return Shot("09_reward");
            for (float t = 0; t < 12f && RewardFX.Instance.Busy; t += Time.deltaTime) yield return null;
            Check(cm.State(data) == ChallengeState.Completed, $"Défi réussi ({cm.State(data)}, {cm.Stars(data)} étoile(s), {cm.Record(data).bestTime:0} s)");
            Check(cm.Stars(data) >= 1 && cm.Stars(data) <= 3, "Étoiles entre 1 et 3");
            Check(cm.HasFragment(data.fragment), $"Fragment gagné : {data.fragment?.nameFr} ({data.fragment?.studs.Count} clous)");
            Check(cm.HasCard(data.heritageCard), $"Carte patrimoine gagnée : {data.heritageCard?.titleFr}");
            Check(cm.Memory > 0.5f, $"Jauge Mémoire en hausse ({cm.Memory:P0})");
            Check(SaveSystem.Data.fragments.Contains(data.fragment.id) && SaveSystem.Data.challenges.Any(c => c.id == data.id && c.stars > 0), "Progression enregistrée dans la sauvegarde");
            yield return new WaitForSeconds(0.5f);
            if (DialogueView.Instance.IsOpen) { yield return Shot("10_outro"); yield return AdvanceDialogue(); }
            yield return new WaitForSeconds(1.2f);
            Check(!GameState.GameplayLocked, "Retour à l'exploration après le défi");

            // ---- carnet : quatre onglets
            yield return new WaitForSeconds(1f);
            Note($"Avant [J] : verrou={GameState.GameplayLocked}, dialogue={DialogueView.Instance.IsOpen}, inscription={InscriptionView.Instance.IsOpen}, défi actif={(cm.Active != null)}");
            yield return Tap(Key.J);
            yield return new WaitForSeconds(0.9f);
            var journal = FindAnyObjectByType<JournalView>();
            Check(journal != null && journal.IsOpen, "[J] ouvre le carnet de voyage");
            if (!journal.IsOpen) { Note($"Après [J] : verrou={GameState.GameplayLocked}, dialogue={DialogueView.Instance.IsOpen}"); journal.Open(); }
            for (int tab = 0; tab < 4; tab++)
            {
                journal.SetTab(tab);
                yield return new WaitForSeconds(0.5f);
                yield return Shot($"11_journal_tab{tab}");
            }
            yield return Tap(Key.D);
            yield return new WaitForSeconds(0.4f);
            Check(journal.Tab == 0, $"[→] change d'onglet (boucle) [{journal.Tab}]");
            yield return Tap(Key.J);
            yield return new WaitForSeconds(0.8f);
            Check(!journal.IsOpen && !GameState.GameplayLocked, "[J] referme le carnet");

            // ---- rejouer
            yield return GoTo(player, station.InteractionPosition, station.host.position);
            yield return new WaitForSeconds(0.4f);
            Check(station.PromptText.StartsWith("Rejouer"), $"Défi rejouable (« {station.PromptText} »)");
            yield return Shot("12_replay_prompt");
            Finish();
        }

        // ---------------------------------------------------------------- utilitaires
        IEnumerator AdvanceDialogue()
        {
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForSeconds(0.35f);
                if (!DialogueView.Instance.IsOpen) yield break;
                yield return Tap(Key.E); // complète le texte
                yield return new WaitForSeconds(0.1f);
                if (!DialogueView.Instance.IsOpen) yield break;
                yield return Tap(Key.E); // réplique suivante
            }
        }

        /// <summary>Téléporte le joueur (test de logique, pas de déplacement) puis l'oriente.</summary>
        IEnumerator GoTo(PlayerMotor p, Vector3 pos, Vector3 look)
        {
            var cc = p.GetComponent<CharacterController>();
            cc.enabled = false;
            pos.y = Mathf.Max(0.05f, pos.y);
            p.transform.position = pos;
            Vector3 d = look - pos; d.y = 0;
            if (d.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(d);
            cc.enabled = true;
            yield return new WaitForSeconds(0.6f);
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
            _log.Insert(0, $"Challenge playtest: {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

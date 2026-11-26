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
            var station = ChallengeStation.Stations.FirstOrDefault(s => s.runner is ChechiaChallenge);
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
            Check(cm.Memory > 0.15f, $"Jauge Mémoire en hausse ({cm.Memory:P0})");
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

            yield return PerfumeTest(player, cm);
            yield return TileTest(player, cm);
            yield return MessengerTest(player, cm);
            yield return KhamsaTest(player, cm);
            Check(cm.AllFragmentsCollected, $"Tous les fragments de la médina réunis ({string.Join(", ", cm.OwnedFragments.Select(f => f.nameFr))})");
            Check(cm.Memory >= 0.8f, $"Jauge Mémoire presque pleine ({cm.Memory:0.00})");
            yield return GoTo(player, bey.transform.position + bey.transform.forward * 1.4f, bey.transform.position);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("40_bey_all_done");
            yield return AdvanceDialogue();
            journal.Open(); journal.SetTab(3);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("41_journal_fragments");
            journal.SetTab(2);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("42_journal_cards");
            journal.Close();
            Finish();
        }

        ChallengeStation StationOf<T>() where T : ChallengeRunner => ChallengeStation.Stations.FirstOrDefault(s => s.runner is T);

        IEnumerator StartStation(PlayerMotor player, ChallengeStation st, string label)
        {
            yield return GoTo(player, st.InteractionPosition, st.host != null ? st.host.position : st.PromptPosition);
            yield return new WaitForSeconds(0.3f);
            yield return Tap(Key.E);
            yield return new WaitForSeconds(2.2f);
            Check(DialogueView.Instance.IsOpen, $"{label} : dialogue d'introduction");
            yield return AdvanceDialogue();
            yield return new WaitForSeconds(0.8f);
            Check(st.runner.IsRunning, $"{label} : le défi est en cours");
        }

        IEnumerator WaitReward(ChallengeManager cm, ChallengeData data, string label)
        {
            for (float t = 0; t < 4f && !RewardFX.Instance.Busy && cm.State(data) != ChallengeState.Completed; t += Time.deltaTime) yield return null;
            for (float t = 0; t < 14f && RewardFX.Instance.Busy; t += Time.deltaTime) yield return null;
            Check(cm.State(data) == ChallengeState.Completed && cm.HasFragment(data.fragment) && cm.HasCard(data.heritageCard),
                  $"{label} réussi : {cm.Stars(data)} étoile(s), fragment « {(data.fragment != null ? data.fragment.nameFr : "?")} », carte « {(data.heritageCard != null ? data.heritageCard.titleFr : "?")} »");
            yield return new WaitForSeconds(0.5f);
            if (DialogueView.Instance.IsOpen) yield return AdvanceDialogue();
            yield return new WaitForSeconds(1.5f);
            // fin du chapitre : la clé de Sidi Bou Saïd est d'abord présentée ([E] pour continuer), puis la carte s'ouvre
            for (float t = 0; t < 6f && KeyRewardSequence.Blocking && !KeyRewardSequence.Playing; t += Time.unscaledDeltaTime) yield return null;
            if (KeyRewardSequence.Playing)
            {
                for (float t = 0; t < 4.5f; t += Time.unscaledDeltaTime) yield return null;
                yield return Shot("37_cle_de_sidi_bou");
                InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
                for (float t = 0; t < 6f && KeyRewardSequence.Playing; t += Time.unscaledDeltaTime) yield return null;
                Check(SaveSystem.HasItem("item.cle.sidibou"), $"{label} : la clé de Sidi Bou Saïd est remise");
                for (float t = 0; t < 8f && (WorldMapView.Instance == null || !WorldMapView.Instance.IsOpen); t += Time.unscaledDeltaTime) yield return null;
            }
            // Phase 2 : après le dernier fragment, la carte des Portes s'ouvre d'elle-même (ligne d'encre vers Sidi Bou Saïd)
            var world = WorldMapView.Instance;
            if (world != null && world.IsOpen)
            {
                for (float t = 0; t < 2f && !world.Revealing; t += Time.unscaledDeltaTime) yield return null;
                yield return Shot("38_world_map_auto_reveal");
                for (float t = 0; t < 15f && world.Revealing; t += Time.unscaledDeltaTime) yield return null;
                Check(SaveSystem.HasFlag("map.sidibou.revealed"), $"{label} : la carte des Portes s'ouvre seule et révèle Sidi Bou Saïd");
                yield return Shot("39_world_map_revealed");
                world.Close();
                yield return new WaitForSeconds(1.0f);
            }
            Check(!GameState.GameplayLocked, $"{label} : retour à l'exploration");
        }

        IEnumerator PerfumeTest(PlayerMotor player, ChallengeManager cm)
        {
            var st = StationOf<PerfumeChallenge>();
            Check(st != null, "Défi 2 (parfum) installé");
            if (st == null) yield break;
            var r = (PerfumeChallenge)st.runner;
            Check(cm.State(r.data) == ChallengeState.Available, $"Parfum disponible ({cm.State(r.data)})");
            yield return StartStation(player, st, "Parfum");
            yield return Shot("20_perfume_start");
            yield return Tap(Key.E); // une mesure de jasmin, au clavier
            yield return new WaitForSeconds(0.9f);
            r.TestPour(2); // de la rose : erreur
            r.TestPour(0); r.TestPour(1);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("21_perfume_mix");
            int f0 = cm.Record(r.data).failures;
            r.TestPresent();
            yield return new WaitForSeconds(1.0f);
            Check(cm.Record(r.data).failures == f0 + 1, "Parfum : une mauvaise recette compte une erreur, sans punition");
            r.TestEmpty();
            r.TestPour(0); r.TestPour(0); r.TestPour(1); r.TestPour(3);
            yield return new WaitForSeconds(0.8f);
            r.TestPresent();
            yield return new WaitForSeconds(1.2f);
            yield return Shot("22_perfume_success");
            yield return WaitReward(cm, r.data, "Parfum");
        }

        IEnumerator TileTest(PlayerMotor player, ChallengeManager cm)
        {
            var st = StationOf<TileChallenge>();
            Check(st != null, "Défi 3 (carreau) installé");
            if (st == null) yield break;
            var r = (TileChallenge)st.runner;
            yield return StartStation(player, st, "Carreau");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("25_tile_start");
            yield return Tap(Key.E); // tourne le premier carreau, au clavier
            yield return new WaitForSeconds(0.4f);
            r.TestFillWithIntruder();
            yield return new WaitForSeconds(0.4f);
            yield return Tap(Key.H);
            yield return new WaitForSeconds(1.0f);
            Check(cm.HintsUsed >= 1, "Carreau : [H] donne un indice");
            yield return Shot("26_tile_hint");
            r.TestSolve();
            yield return new WaitForSeconds(1.6f);
            yield return Shot("27_tile_solved");
            yield return WaitReward(cm, r.data, "Carreau");
        }

        IEnumerator MessengerTest(PlayerMotor player, ChallengeManager cm)
        {
            var st = StationOf<MessengerChallenge>();
            Check(st != null, "Défi 4 (messager) installé");
            if (st == null) yield break;
            var r = (MessengerChallenge)st.runner;
            Check(cm.State(r.data) == ChallengeState.Available, $"Messager débloqué après les trois artisans ({cm.State(r.data)})");
            yield return StartStation(player, st, "Messager");
            Check(!GameState.GameplayLocked, "Messager : le joueur reprend la main pendant la poursuite");
            // 1) on suit le messager par bonds jusqu'à la place
            for (int k = 0; k < 60 && r.IsRunning && r.messenger.position.z < 33.5f; k++)
            {
                Vector3 behind = r.messenger.position - r.messenger.forward * 2.2f;
                yield return GoTo(player, behind, r.messenger.position);
                yield return new WaitForSeconds(0.35f);
            }
            Check(!r.Lost, $"Messager suivi jusqu'à la place (perdu : {r.Lost})");
            yield return new WaitForSeconds(1.0f);
            yield return Shot("30_messenger_alley");
            Note($"Plan de la ruelle : {(CameraDirector.Instance.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "aucun")}");
            // 2) on traîne : il disparaît, la trace reste
            for (float t = 0; t < 14f && !r.Lost; t += Time.deltaTime) yield return null;
            Check(r.Lost && cm.Record(r.data).failures >= 1, "Messager perdu de vue : signalé et compté comme erreur");
            Check(FindObjectsByType<Transform>().Count(t => t.name.StartsWith("P_JasminePetals")) > 3, "Des pétales de jasmin marquent sa trace");
            yield return Tap(Key.H);
            yield return new WaitForSeconds(1.5f);
            Check(cm.HintsUsed >= 1, "Messager : [H] lance Qattous sur la trace");
            // 3) on suit la trace jusqu'à la porte entrouverte
            yield return GoTo(player, new Vector3(-9.5f, 0.05f, 34.25f), new Vector3(-12f, 1, 34.25f));
            yield return new WaitForSeconds(1.0f);
            yield return Shot("31_messenger_petals");
            Note($"Plan : {(CameraDirector.Instance.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "aucun")}");
            yield return GoTo(player, new Vector3(-11.5f, 0.05f, 37.2f), new Vector3(-11.5f, 1, 41f));
            yield return new WaitForSeconds(1.0f);
            yield return Shot("32_messenger_impasse");
            Note($"Plan : {(CameraDirector.Instance.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "aucun")}");
            for (float t = 0; t < 30f && r.IsRunning; t += 0.6f)
                yield return GoTo(player, r.destination.position + new Vector3(0.2f, 0.05f, -0.6f), r.destination.position + Vector3.forward);
            yield return WaitReward(cm, r.data, "Messager");
        }

        IEnumerator KhamsaTest(PlayerMotor player, ChallengeManager cm)
        {
            var ks = FindObjectsByType<KhamsaSecret>().OrderBy(k => k.name).ToList();
            Check(ks.Count == 5, $"Cinq khamsas cachées dans la médina ({ks.Count})");
            int found = 0;
            foreach (var k in ks)
            {
                yield return GoTo(player, k.InteractionPosition, k.transform.position);
                yield return new WaitForSeconds(0.5f);
                var focus = player.GetComponent<PlayerInteractor>().Focus;
                if (focus == k) { yield return Tap(Key.E); yield return new WaitForSeconds(0.5f); }
                else Note($"{k.name} : focus = {(focus != null ? focus.name : "aucun")}");
                if (SaveSystem.Data.secrets.Contains(k.id)) found++;
                if (k.name == "Khamsa_3") yield return Shot("35_khamsa_fountain");
            }
            Check(found == 5, $"Les cinq khamsas trouvées ({found} / 5, succès débloqué)");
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

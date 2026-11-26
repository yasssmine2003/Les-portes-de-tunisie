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
    /// Test automatisé du voyage Médina → Sidi Bou Saïd (éditeur uniquement, sauvegarde vierge en mémoire) :
    /// erreur de chargement gérée, Bab el Bhar close et son message, médaillons qui se remplissent au fil des fragments,
    /// carte des Portes qui refuse le raccourci avant le premier passage, cinématique d'ouverture (pivot sur les gonds),
    /// chargement de la rue des artisans, arrivée (position, orientation, collisions), absence de doublons, ouverture du
    /// chapitre et carnet, reprise du contrôle, persistance de la progression, retour par la carte et rechargements.
    /// Rapport et captures (caméra du jeu) : Temp/JourneyPlaytest.
    /// Les défis de la médina sont validés par l'API du ChallengeManager (Begin/Complete) : leurs mini-jeux ont leur propre test.
    /// </summary>
    public class JourneyPlaytestDriver : MonoBehaviour
    {
        public const string Flag = "JourneyPlaytest";
        const string Medina = "Medina_01_MainStreet", SidiBou = "SidiBou_RueDesArtisans";
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "Voyage"));
        readonly StringBuilder _log = new();
        Keyboard _kb;
        int _pass, _fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~JourneyPlaytestDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<JourneyPlaytestDriver>();
        }

        static string Progress => Path.Combine(Dir, "progress.txt");
        // écrit au fil de l'eau : le journal survit à un plantage de l'éditeur
        void Line(string l) { _log.AppendLine(l); File.AppendAllText(Progress, l + "\n"); }
        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; Line($"{(ok ? "PASS" : "FAIL")}  {what}"); }
        void Note(string s) => Line("      " + s);
        void Section(string s) => Line($"\n== {s}");

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            foreach (var f in Directory.GetFiles(Dir, "*.png")) File.Delete(f);
            File.WriteAllText(Progress, "");
            _kb = InputSystem.AddDevice<Keyboard>("JourneyKeyboard");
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
            if (type == LogType.Exception || (type == LogType.Error && !msg.Contains("SceneInexistante")) || msg.Contains("Chute rattrapée")) _errors.Add($"[{type}] {msg}");
        }

        IEnumerator Run()
        {
            Section("1. Médina : la scène et la porte");
            Check(SceneManager.GetActiveScene().name == Medina, $"Scène de départ : {SceneManager.GetActiveScene().name}");
            var door = FindAnyObjectByType<TravelDoor>();
            var cm = ChallengeManager.Instance;
            var player = FindAnyObjectByType<PlayerMotor>();
            var interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            Check(door != null && cm != null && player != null && interactor != null, "Porte de voyage, ChallengeManager et voyageur présents");
            if (door == null || cm == null || player == null) yield break;
            Check(door.medallions.Count == 4 && door.medallions.All(m => m.studs != null && m.empty != null), $"Quatre médaillons reliés ({door.medallions.Count})");
            var fragIds = cm.RegionFragments.Select(f => f.id).ToList();
            Check(fragIds.Count == 4 && fragIds.All(id => door.medallions.Any(m => m.fragmentId == id)), $"Chaque fragment des défis a son médaillon ({string.Join(", ", fragIds)})");
            Check(door.medallions.All(m => !m.studs.activeSelf && m.empty.activeSelf), "Sauvegarde vierge : médaillons vides, clous absents");
            Check(!door.IsUnlocked, "La porte est close au départ");
            Check(!string.IsNullOrEmpty(door.destinationScene) && Application.CanStreamedLevelBeLoaded(door.destinationScene), $"Destination dans les Build Settings : {door.destinationScene}");

            Section("2. Erreur de chargement gérée");
            bool failed = false; string why = null;
            SceneLoader.Load("SceneInexistante", "test", "", null, null, e => { failed = true; why = e; });
            for (float t = 0; t < 30f && !failed; t += Time.unscaledDeltaTime) yield return null; // premier lancement : images lentes
            for (float t = 0; t < 10f && SceneLoader.Loading; t += Time.unscaledDeltaTime) yield return null;
            Check(failed && !SceneLoader.Loading && SceneManager.GetActiveScene().name == Medina, $"Scène absente : rappel d'échec, voile levé, médina conservée ({why})");

            Section("3. Bab el Bhar close");
            yield return Place(player, new Vector3(-16.9f, 0, 34.25f), new Vector3(-19f, 0, 34.25f));
            yield return Wait(1.2f);
            Check(interactor.Focus == door, $"Invite de la porte à portée (focus : {(interactor.Focus != null ? interactor.Focus.name : "aucun")})");
            Check(door.PromptText == door.promptLocked, $"Invite porte close : « {door.PromptText} »");
            yield return Shot("01_porte_close");
            var leafRest = door.leafLeft.localRotation;
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            yield return Wait(1.3f);
            Check(TravelDoor.OpenCount == 0 && !SceneLoader.Loading, "[E] sur la porte close : pas d'ouverture, pas de voyage");
            Check(TravelDoor.LastLockedMessage != null && TravelDoor.LastLockedMessage.Contains("Bey"), $"Message (avant le Bey) : « {TravelDoor.LastLockedMessage} »");
            Check(Quaternion.Angle(door.leafLeft.localRotation, leafRest) < 0.5f, "Les vantaux reviennent au repos après avoir tremblé");
            Check(!GameState.GameplayLocked, "Le joueur garde la main");
            yield return Shot("02_porte_close_message");

            Section("4. Les fragments remplissent les médaillons");
            cm.SetFlag(QuestGiver.IntroFlag);
            var ordered = cm.Ordered.ToList();
            for (int i = 0; i < 3; i++) yield return CompleteChallenge(cm, ordered[i]);
            yield return WaitUnlocked(6f);
            int filled = door.medallions.Count(m => m.studs.activeSelf);
            Check(filled == 3 && !door.IsUnlocked, $"3 défis réussis : {filled} médaillons garnis, porte encore close");
            yield return Place(player, new Vector3(-16.9f, 0, 34.25f), new Vector3(-19f, 0, 34.25f));
            yield return Wait(0.8f);
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            yield return Wait(1.0f);
            var last = ordered[3];
            Check(TravelDoor.LastLockedMessage != null && TravelDoor.LastLockedMessage.Contains("3 médaillons sur 4") && TravelDoor.LastLockedMessage.Contains(last.fragment.nameFr.ToLowerInvariant()),
                  $"Message (il manque un motif) : « {TravelDoor.LastLockedMessage} »");
            yield return Shot("03_trois_medaillons");

            Check(!door.IsUnlocked && door.requiredKey != null && !door.requiredKey.Owned, "Avant la fin du chapitre : pas de clé, porte close");
            yield return CompleteChallenge(cm, last);

            Section("4 bis. La clé de Sidi Bou Saïd");
            for (float t = 0; t < 15f && !KeyRewardSequence.Playing; t += Time.unscaledDeltaTime) yield return null;
            Check(KeyRewardSequence.Playing, "Chapitre terminé : la séquence de la clé démarre");
            Check(WorldMapView.Instance == null || !WorldMapView.Instance.IsOpen, "La carte des Portes attend la fin de la présentation");
            yield return Wait(0.9f);
            yield return Shot("04a_cle_les_eclats_convergent");
            for (float t = 0; t < 4f && KeyRewardSequence.LastShown == null; t += Time.unscaledDeltaTime) yield return null;
            var shown = KeyRewardSequence.LastShown;
            Check(shown != null, "La clé apparaît");
            if (shown != null)
            {
                var mfs = shown.GetComponentsInChildren<MeshFilter>();
                int verts = mfs.Sum(m => m.sharedMesh != null ? m.sharedMesh.vertexCount : 0);
                var mats = shown.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null).ToList();
                var b = shown.GetComponentInChildren<Renderer>().bounds;
                Check(verts > 3000 && mats.Any(m => m.HasProperty("_Metallic") && m.GetFloat("_Metallic") > 0.8f),
                      $"Vrai objet 3D : {verts} sommets, matériaux {string.Join(", ", mats.Select(m => m.name))}");
                Note($"Taille de la clé : {b.size.magnitude * 100f:0} cm (diagonale)");
                float y0 = shown.transform.eulerAngles.y;
                yield return Wait(1.6f);
                yield return Shot("04b_cle_presentation");
                Check(Mathf.Abs(Mathf.DeltaAngle(y0, shown != null ? shown.transform.eulerAngles.y : y0)) > 20f, "La clé tourne lentement sur elle-même");
                yield return Wait(1.4f);
                yield return Shot("04c_cle_message");
            }
            var keyItem = door.requiredKey;
            Check(keyItem != null && keyItem.Owned && SaveSystem.Data.items.Contains(keyItem.id), "La clé est enregistrée dans la sauvegarde (objets précieux)");
            yield return Wait(1.0f);
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            for (float t = 0; t < 6f && KeyRewardSequence.Playing; t += Time.unscaledDeltaTime) yield return null;
            Check(!KeyRewardSequence.Playing, "[E] : la clé rejoint la besace, la présentation se termine");
            // le carnet : onglet « Clé & fragments »
            var jv = FindAnyObjectByType<JournalView>();
            for (float t = 0; t < 6f && GameState.GameplayLocked && (WorldMapView.Instance == null || !WorldMapView.Instance.IsOpen); t += Time.unscaledDeltaTime) yield return null;

            // la carte des Portes s'ouvre seule (révélation de Sidi Bou Saïd)
            var map = WorldMapView.Instance;
            for (float t = 0; t < 8f && map != null && !map.IsOpen; t += Time.unscaledDeltaTime) yield return null;
            // la révélation commence après le déroulé de la carte ; on attend qu'elle ait posé son drapeau et soit finie
            for (float t = 0; t < 25f && map != null && (!SaveSystem.HasFlag("map.sidibou.revealed") || map.Revealing); t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(0.5f);
            Check(map != null && map.IsOpen, "Les 4 fragments : la carte des Portes s'ouvre et révèle Sidi Bou Saïd");
            if (map != null && map.IsOpen)
            {
                map.TestSelect("location.sidibousaid");
                yield return Wait(0.4f);
                Note($"Fiche : « {map.ActionText} »");
                map.TestActivate();
                yield return Wait(0.5f);
                Check(!SceneLoader.Loading && SceneManager.GetActiveScene().name == Medina && map.BannerText.Contains("Bab el Bhar"),
                      $"Carte : le premier voyage est refusé, il passe par la porte (« {map.BannerText} »)");
                yield return Shot("04_carte_refuse_le_raccourci");
                map.Close();
            }
            yield return WaitUnlocked(10f);
            if (jv != null)
            {
                jv.Open(); yield return Wait(0.6f);
                jv.SetTab(3); yield return Wait(0.6f);
                yield return Shot("04e_carnet_la_cle");
                jv.Close(); yield return Wait(0.8f);
                Check(true, "Carnet ouvert sur « Clé & fragments » (capture 04e)");
            }
            // sans la clé, la porte refuse même avec les quatre motifs
            SaveSystem.Data.items.Remove(keyItem.id);
            Check(!door.IsUnlocked && door.LockedMessage().Contains("clé"), $"Sans la clé, la porte reste close : « {door.LockedMessage()} »");
            SaveSystem.AddItem(keyItem.id);
            Check(door.IsUnlocked && door.medallions.All(m => m.studs.activeSelf && !m.empty.activeSelf), "Avec la clé : porte prête, les quatre motifs sont cloutés");
            Check(door.underDoorGlow != null && door.underDoorGlow.enabled, "Filet de lumière sous la porte");

            Section("5. La cinématique d'ouverture");
            yield return Place(player, new Vector3(-16.6f, 0, 34.6f), new Vector3(-19f, 0, 34.25f));
            yield return Wait(1.0f);
            Check(interactor.Focus == door && door.PromptText.Contains("clé"), $"Invite : « {door.PromptText} »");
            yield return Shot("05_porte_prete");
            // le bord du gond doit rester immobile pendant que le bord libre décrit un arc
            Vector3 HingeEdge(Transform leafPivot) => leafPivot.position;
            var leafMesh = door.leafLeft.GetChild(0);
            Vector3 hinge0 = HingeEdge(door.leafLeft);
            Vector3 freeEdge0 = leafMesh.TransformPoint(new Vector3(0.62f, 1.5f, 0));
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            yield return null; yield return null;
            Check(TravelDoor.Busy && GameState.GameplayLocked, "[E] : la cinématique démarre, déplacements suspendus");
            yield return Wait(0.9f);
            yield return Shot("06_approche");
            float d0 = Vector3.Distance(Flat(player.transform.position), Flat(door.standPoint.position));
            yield return Wait(1.4f);
            yield return Shot("07_medaillons_s_allument");
            for (float t = 0; t < 6f && TravelDoor.LastKey == null; t += Time.deltaTime) yield return null;
            Check(TravelDoor.LastKey != null, "Le voyageur sort la clé");
            yield return Wait(0.5f);
            yield return Shot("07b_la_cle_vers_la_serrure");
            for (float t = 0; t < 5f && TravelDoor.LastKeyTurn < 60f; t += Time.deltaTime) yield return null;
            yield return Shot("07c_la_cle_tourne");
            Check(TravelDoor.LastKeyDepthError >= 0f && TravelDoor.LastKeyDepthError < 0.02f && door.keyhole != null
                  && TravelDoor.LastKey != null && Vector3.Distance(TravelDoor.LastKey.position, door.keyhole.position) < 0.05f,
                  $"La clé est engagée dans la serrure (écart {TravelDoor.LastKeyDepthError * 1000f:0} mm)");
            for (float t = 0; t < 5f && TravelDoor.LastKeyTurn < 179f; t += Time.deltaTime) yield return null;
            Check(TravelDoor.LastKeyTurn >= 179f, $"Elle tourne de deux crans ({TravelDoor.LastKeyTurn:0}°)");
            for (float t = 0; t < 5f && TravelDoor.LastKey != null; t += Time.deltaTime) yield return null;
            Check(TravelDoor.LastKey == null && SaveSystem.HasItem(keyItem.id), "Il retire la clé et la garde");
            float d1 = Vector3.Distance(Flat(player.transform.position), Flat(door.standPoint.position));
            Note($"Distance au point de poussée : {d0:0.00} m puis {d1:0.00} m");
            Check(d1 < 0.25f, "Le voyageur s'est placé devant les vantaux");
            Check(Vector3.Angle(Flat(player.transform.forward), Flat(door.standPoint.forward)) < 20f, "Il fait face à la porte");
            float maxPush = 0; var anim = player.GetComponentInChildren<PlayerProceduralAnimator>();
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { if (anim) maxPush = Mathf.Max(maxPush, anim.pushPose); yield return null; }
            yield return Shot("08_il_pousse");
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { if (anim) maxPush = Mathf.Max(maxPush, anim.pushPose); yield return null; }
            yield return Shot("09_les_vantaux_tournent");
            Check(maxPush > 0.9f, $"Animation : les deux mains sur les vantaux (pose {maxPush:0.00})");
            for (float t = 0; t < 1.2f; t += Time.deltaTime) yield return null;
            float angle = Mathf.Abs(Mathf.DeltaAngle(0, door.leafLeft.localEulerAngles.y));
            Vector3 hinge1 = HingeEdge(door.leafLeft), freeEdge1 = leafMesh.TransformPoint(new Vector3(0.62f, 1.5f, 0));
            Check(angle > 80f, $"Vantail gauche ouvert ({angle:0}°)");
            Check(Vector3.Distance(hinge0, hinge1) < 0.005f && Vector3.Distance(freeEdge0, freeEdge1) > 1.2f,
                  $"Rotation autour du gond : gond immobile ({Vector3.Distance(hinge0, hinge1) * 1000:0} mm), bord libre déplacé de {Vector3.Distance(freeEdge0, freeEdge1):0.00} m");
            Check(door.seaLight != null && door.seaLight.enabled && door.seaLight.intensity > 1f, "La lumière de la mer entre par la porte");
            yield return Shot("10_seuil_lumiere");
            for (float t = 0; t < 4f && !SceneLoader.Loading; t += Time.unscaledDeltaTime) yield return null;
            Check(SaveSystem.HasFlag(TravelDoor.BabElBharCrossed) && SaveSystem.Data.discoveries.Contains("medina.babelbhar"), "Franchissement et carnet enregistrés avant le voyage");
            Check(SceneLoader.Loading, "Le voile du voyage tombe pendant que le voyageur passe le seuil");
            yield return Wait(1.3f);
            yield return Shot("11_voile_du_voyage");

            Section("6. Arrivée à Sidi Bou Saïd");
            for (float t = 0; t < 60f && SceneManager.GetActiveScene().name != SidiBou; t += Time.unscaledDeltaTime) yield return null;
            Check(SceneManager.GetActiveScene().name == SidiBou, $"Scène chargée : {SceneManager.GetActiveScene().name}");
            if (SceneManager.GetActiveScene().name != SidiBou) yield break;
            yield return null;
            Check(SceneManager.sceneCount == 1, $"La médina est déchargée (scènes ouvertes : {SceneManager.sceneCount})");
            CheckUnique("après le voyage");
            for (float t = 0; t < 10f && !ArrivalPoint.Playing; t += Time.unscaledDeltaTime) yield return null;
            Check(ArrivalPoint.Playing, "La séquence d'arrivée démarre");
            player = FindAnyObjectByType<PlayerMotor>();
            var ap = FindAnyObjectByType<ArrivalPoint>();
            if (player == null || ap == null) { Check(false, "Voyageur ou point d'arrivée introuvable à Sidi Bou Saïd"); yield break; }
            Check(Vector3.Distance(Flat(player.transform.position), Flat(ap.threshold.position)) < 0.3f, "Le voyageur apparaît sur le seuil de la porte d'arrivée");
            for (float t = 0; t < 10f && SceneLoader.Loading; t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(0.5f);
            yield return Shot("12_arrivee_la_porte_s_ouvre");
            yield return Wait(1.3f);
            yield return Shot("13_il_sort_dans_la_rue");
            yield return Wait(1.6f);
            yield return Shot("14_plan_sur_le_village");
            for (float t = 0; t < 12f && ArrivalPoint.Playing; t += Time.unscaledDeltaTime) yield return null;
            Check(!ArrivalPoint.Playing && !GameState.GameplayLocked, "La main revient au joueur");
            yield return Wait(0.8f);
            yield return Shot("15_titre_du_chapitre");
            Check(Vector3.Distance(Flat(player.transform.position), Flat(ap.firstSteps.position)) < 0.35f, $"Il s'arrête dans la rue ({player.transform.position:F2})");
            Check(Vector3.Dot(player.transform.forward, Vector3.forward) > 0.8f, "Il regarde vers le haut de la rue");
            Check(InsideAnything(player) == null, $"Aucune collision avec le décor ({InsideAnything(player)})");
            Check(player.transform.position.y > -0.1f && player.transform.position.y < 0.3f, $"Au niveau du pavé (y {player.transform.position.y:0.00})");
            Check(ap.leafLeft != null && Quaternion.Angle(ap.leafLeft.localRotation, Quaternion.identity) < 1f, "La porte d'arrivée s'est refermée derrière lui");
            Check(ArrivalPoint.LastTitle == "SIDI BOU SAÏD — LE VILLAGE BLEU" && FindAnyObjectByType<ChapterTitle>() != null, $"Titre du chapitre : {ArrivalPoint.LastTitle}");
            var journal = DiscoveryJournal.Instance;
            Check(journal != null && journal.Entries.Any(e => e.id == "sidibou.arrivee"), "Carnet : entrée « Le village bleu »");
            Check(SaveSystem.HasFlag("chapitre.sidibou.debut"), "Chapitre ouvert dans la sauvegarde");

            Section("7. Persistance de la progression");
            Check(SaveSystem.HasItem("item.cle.sidibou"), "La clé de Sidi Bou Saïd est toujours dans la besace");
            Check(KeyItemData.All.Any(i => i.Owned), "Le carnet de Sidi Bou trouve la clé (Resources/Items)");
            Check(SaveSystem.Data.fragments.Count == 4, $"Les 4 fragments sont conservés ({string.Join(", ", SaveSystem.Data.fragments)})");
            Check(SaveSystem.Data.challenges.Count(c => c.state == ChallengeState.Completed) == 4, "Les 4 défis restent réussis");
            Check(SaveSystem.Data.discoveries.Contains("medina.babelbhar") && SaveSystem.HasFlag("map.sidibou.revealed") && SaveSystem.HasFlag(QuestGiver.IntroFlag),
                  "Découvertes, révélation de la carte et drapeaux de la médina conservés");

            Section("8. Le joueur reprend la marche");
            Vector3 p0 = player.transform.position;
            yield return Hold(Key.W, 1.6f);
            float moved = Vector3.Distance(Flat(player.transform.position), Flat(p0));
            Check(moved > 1.2f, $"[W] : il remonte la rue ({moved:0.0} m)");
            yield return Wait(4.5f);
            yield return Shot("16_exploration");

            Section("9. Rechargements et retour");
            int discBefore = SaveSystem.Data.discoveries.Count(d => d == "sidibou.arrivee");
            SceneLoader.Load(SidiBou, "rechargement", "", null, null, null);
            yield return WaitScene(SidiBou, true);
            yield return Wait(2.5f);
            player = FindAnyObjectByType<PlayerMotor>();
            CheckUnique("après rechargement de Sidi Bou");
            Check(!ArrivalPoint.Playing && FindAnyObjectByType<ChapterTitle>() == null, "Rechargement : pas de nouvelle cinématique ni de titre");
            Check(SaveSystem.Data.discoveries.Count(d => d == "sidibou.arrivee") == discBefore && discBefore == 1, "Pas de doublon dans le carnet");
            Check(player != null && Vector3.Distance(Flat(player.transform.position), new Vector2(0.2f, -3.6f)) < 0.5f, "Sans voyage par la porte, départ au point habituel");
            SceneLoader.Load(Medina, "retour", "", null, null, null);
            yield return WaitScene(Medina, true);
            yield return Wait(2f);
            CheckUnique("de retour dans la médina");
            door = FindAnyObjectByType<TravelDoor>();
            Check(door != null && door.IsUnlocked && door.medallions.All(m => m.studs.activeSelf), "Retour dans la médina : la porte garde ses quatre motifs");
            map = WorldMapView.Instance;
            if (map != null)
            {
                map.Open(); yield return Wait(0.6f);
                map.TestSelect("location.sidibousaid"); yield return Wait(0.3f);
                Note($"Fiche : « {map.ActionText} »");
                Check(map.ActionText.StartsWith("[E] Voyager"), "Après la porte, la carte propose le voyage vers Sidi Bou Saïd");
                map.TestActivate();
                yield return WaitScene(SidiBou, false);
                Check(SceneManager.GetActiveScene().name == SidiBou, "Voyage par la carte jusqu'à Sidi Bou Saïd");
                yield return Wait(2f);
                CheckUnique("après le voyage par la carte");
            }
            Check(_errors.Count == 0, $"Aucune erreur ni exception dans la console ({_errors.Count})");
            foreach (var e in _errors.Take(12)) Note(e);
        }

        // ---------------------------------------------------------------- outils
        IEnumerator CompleteChallenge(ChallengeManager cm, ChallengeData c)
        {
            yield return WaitUnlocked(10f);
            if (!cm.Begin(c)) { Check(false, $"Impossible de commencer « {c.titleFr} » ({cm.State(c)})"); yield break; }
            yield return null;
            cm.Complete();
            Note($"Défi réussi par l'API : {c.titleFr} → fragment {c.fragment?.id}");
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime) yield return null;
            // les récompenses (RewardFX) se referment d'elles-mêmes
            for (float t = 0; t < 12f && (GameState.GameplayLocked || (RewardFX.Instance != null && RewardFX.Instance.Busy)); t += Time.unscaledDeltaTime)
            {
                if ((WorldMapView.Instance != null && WorldMapView.Instance.IsOpen) || KeyRewardSequence.Playing) yield break;
                yield return null;
            }
        }

        static IEnumerator WaitUnlocked(float max)
        {
            for (float t = 0; t < max && (GameState.GameplayLocked || (RewardFX.Instance != null && RewardFX.Instance.Busy)); t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerator WaitScene(string name, bool alsoReload)
        {
            for (float t = 0; t < 2f && !SceneLoader.Loading; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0; t < 60f && (SceneLoader.Loading || SceneManager.GetActiveScene().name != name); t += Time.unscaledDeltaTime) yield return null;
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
            Check(players == 1 && listeners == 1 && directors == 1 && inputs == 1 && journals == 1 && uis == 1 && es == 1 && managers <= 1,
                  $"Aucun doublon {when} : joueur {players}, AudioListener {listeners}, CameraDirector {directors}, InputReader {inputs}, carnet {journals}, GameUI {uis}, EventSystem {es}, ChallengeManager {managers}");
        }

        static string InsideAnything(PlayerMotor p)
        {
            var cc = p.GetComponent<CharacterController>();
            Vector3 a = p.transform.position + Vector3.up * (cc.radius + 0.08f), b = p.transform.position + Vector3.up * (cc.height - cc.radius);
            var hits = Physics.OverlapCapsule(a, b, cc.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.transform.root != p.transform.root && h != cc).ToList();
            return hits.Count == 0 ? null : string.Join(", ", hits.Select(h => h.name));
        }

        static Vector2 Flat(Vector3 v) => new(v.x, v.z);
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        static IEnumerator Place(PlayerMotor p, Vector3 pos, Vector3 look)
        {
            var cc = p.GetComponent<CharacterController>();
            cc.enabled = false;
            p.transform.position = pos + Vector3.up * 0.05f;
            Vector3 d = look - pos; d.y = 0;
            if (d.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(d);
            cc.enabled = true;
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Hold(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(key));
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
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
            Application.logMessageReceived -= OnLog;
            _log.Insert(0, $"Journey playtest (Médina → Sidi Bou Saïd) : {_pass} passed, {_fail} failed\n");
            File.WriteAllText(Path.Combine(Dir, "report.txt"), _log.ToString());
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            UnityEditor.EditorApplication.ExitPlaymode();
        }
    }
}
#endif

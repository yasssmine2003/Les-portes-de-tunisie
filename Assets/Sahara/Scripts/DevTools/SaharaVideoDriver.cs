#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie.Sahara.DevTools
{
    /// <summary>
    /// Vidéo de test du chapitre III (éditeur uniquement, sauvegarde vierge en mémoire) : le voyageur lit les quatre signes
    /// dans l'ordre (les longs trajets entre les lieux sont coupés), descend vers le creux des dunes, la cinématique du trésor
    /// se joue en entier, puis il reprend la main. Chaque image est enregistrée à 30 i/s dans Screenshots/SaharaVideo/frames
    /// (temps de jeu figé sur la cadence d'enregistrement), un journal dans progress.txt ; Play Mode se ferme à la fin.
    /// </summary>
    public class SaharaVideoDriver : MonoBehaviour
    {
        public const string Flag = "SaharaVideo";
        public static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "SaharaVideo"));
        string Frames => Path.Combine(Dir, "frames");
        int _frame; bool _rec;
        PlayerMotor _motor; CharacterController _cc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~SaharaVideoDriver"); DontDestroyOnLoad(go);
            go.AddComponent<SaharaVideoDriver>();
        }

        void Log(string s) => File.AppendAllText(Path.Combine(Dir, "progress.txt"), $"[{Time.time,7:0.0}s, img {_frame}] {s}\n");

        IEnumerator Start()
        {
            Directory.CreateDirectory(Frames);
            foreach (var f in Directory.GetFiles(Frames)) File.Delete(f);
            File.WriteAllText(Path.Combine(Dir, "progress.txt"), "");
            Time.captureFramerate = 30;
            yield return null;
            _motor = FindAnyObjectByType<PlayerMotor>(); _cc = _motor.GetComponent<CharacterController>();
            StartCoroutine(Enregistrer());
            IEnumerator corps = null;
            try { corps = Scenario(); } catch (System.Exception e) { Log("EXCEPTION " + e); }
            while (corps != null)
            {
                object cur;
                try { if (!corps.MoveNext()) break; cur = corps.Current; }
                catch (System.Exception e) { Log("EXCEPTION " + e); break; }
                yield return cur;
            }
            _rec = false;
            Time.captureFramerate = 0;
            Log("FIN");
            File.WriteAllText(Path.Combine(Dir, "done.txt"), _frame.ToString());
            UnityEditor.EditorApplication.isPlaying = false;
        }

        IEnumerator Enregistrer()
        {
            _rec = true;
            var fin = new WaitForEndOfFrame();
            while (true)
            {
                yield return fin;
                if (!_rec) yield break;
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(Frames, $"{_frame:00000}.jpg"), t.EncodeToJPG(88));
                Destroy(t);
                _frame++;
            }
        }

        // ------------------------------------------------------------ déplacements
        static float Sol(Vector3 p)
        {
            foreach (var h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (h.collider.GetComponentInParent<PlayerMotor>() == null) return h.point.y;
            return p.y;
        }

        void Teleporter(Vector3 p, Vector3 regard)
        {
            p.y = Sol(p) + 0.05f;
            _cc.enabled = false;
            _motor.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Plat(regard - p)));
            _cc.enabled = true;
            Physics.SyncTransforms();
            _motor.ResetMotion();
        }

        static Vector3 Plat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        IEnumerator Marcher(Vector3 cible, float vitesse, float maxT = 40f, bool jusquauVerrou = false)
        {
            _motor.SetExternalControl(true);
            float t = 0;
            while (t < maxT)
            {
                if (jusquauVerrou && GameState.GameplayLocked) break;
                var d = cible - _motor.transform.position; d.y = 0;
                if (d.magnitude < 0.25f) break;
                _motor.SetExternalVelocity(d.normalized * Mathf.Min(vitesse, d.magnitude * 2.5f + 0.4f));
                t += Time.deltaTime; yield return null;
            }
            if (!(jusquauVerrou && GameState.GameplayLocked)) { _motor.SetExternalVelocity(Vector3.zero); _motor.SetExternalControl(false); }
        }

        IEnumerator Attendre(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        IEnumerator Lire(DiscoveryInteractable poste, string nom)
        {
            var objet = poste.transform.parent;
            var b = objet.GetComponentInChildren<Renderer>().bounds;
            _motor.FaceTowards(b.center, 240f);
            yield return Attendre(1.0f);
            Log($"{nom} : invite « {poste.promptText} », appui sur E (distance {Vector3.Distance(_motor.transform.position, poste.transform.position):0.00} m)");
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            float t = 0;
            while (t < 8f && (InscriptionView.Instance == null || !InscriptionView.Instance.IsOpen)) { t += Time.deltaTime; yield return null; }
            Log(InscriptionView.Instance != null && InscriptionView.Instance.IsOpen ? $"{nom} : parchemin ouvert" : $"{nom} : ÉCHEC, le parchemin ne s'est pas ouvert");
            yield return Attendre(9f);                                   // le temps de lire
            InputReader.Instance.PressVirtual(InputReader.VirtualButton.Interact);
            t = 0; while (t < 5f && GameState.GameplayLocked) { t += Time.deltaTime; yield return null; }
            yield return Attendre(4.5f);                                 // notifications, objectif
            Log($"{nom} : étape {ChasseAuTresor.Instance.Etape}, objectif « {ChasseAuTresor.Instance.ObjectifActuel} »");
        }

        // ------------------------------------------------------------ le scénario
        IEnumerator Scenario()
        {
            var chasse = ChasseAuTresor.Instance;
            var ci = FindAnyObjectByType<CinematiqueTresor>();
            Log($"Départ : étape {chasse.Etape}, objectif « {chasse.ObjectifActuel} »");
            yield return Attendre(5f);                                   // arrivée, titre du chapitre

            // I. la maison troglodyte : on descend dans la cour, on entre dans la pièce est
            var p0 = chasse.postes[0];
            var cour = new Vector3(485f, 0.4f, 72f);
            var dirEst = new Vector3(Mathf.Sin(80 * Mathf.Deg2Rad), 0, Mathf.Cos(80 * Mathf.Deg2Rad));
            Teleporter(cour - dirEst * 2.5f, cour + dirEst * 5f);
            yield return Attendre(1.5f);
            yield return Marcher(cour + dirEst * 5.2f, 1.35f);
            yield return Marcher(p0.transform.position, 1.2f);
            yield return Lire(p0, "Signe I (pierre polie)");

            // II. le ksar : dans la cour, vers le mur des greniers nord
            var p1 = chasse.postes[1];
            var n1 = Plat(p1.transform.parent.forward);
            var centreKsar = new Vector3(552f, 6.6f, 8f);
            Teleporter(Vector3.Lerp(centreKsar, p1.transform.position, 0.35f), p1.transform.position);
            yield return Attendre(1.5f);
            yield return Marcher(p1.transform.position + n1 * 0.2f, 2.9f);
            yield return Marcher(p1.transform.position, 1.0f);
            yield return Lire(p1, "Signe II (pierre taillée)");

            // III. l'oasis
            var p2 = chasse.postes[2];
            var n2 = Plat(p2.transform.position - p2.transform.parent.position);
            Teleporter(p2.transform.position + n2 * 9f + Vector3.Cross(Vector3.up, n2) * 3f, p2.transform.position);
            yield return Attendre(1.5f);
            yield return Marcher(p2.transform.position, 1.8f);
            yield return Lire(p2, "Signe III (coffret)");

            // IV. le sommet
            var p3 = chasse.postes[3];
            var versTresor = Plat(ci.transform.position - p3.transform.position);
            Teleporter(p3.transform.position - versTresor * 7f, p3.transform.position);
            yield return Attendre(1.5f);
            yield return Marcher(p3.transform.position, 1.5f);
            yield return Lire(p3, "Signe IV (éclat du sommet)");
            _motor.FaceTowards(ci.transform.position, 90f);              // regarder les deux dunes
            yield return Attendre(4f);

            // le creux des dunes : on descend vers le coffre, la cinématique prend la main
            var C = ci.transform.position;
            var f = Plat(ci.poseJoueur.position - C);
            Teleporter(C + f * 38f, C);
            Log($"Vers le trésor : coffre prêt = {chasse.CoffrePret}");
            yield return Attendre(1.5f);
            yield return Marcher(C + f * 1.5f, 2.9f, 30f, true);
            float t = 0; while (t < 5f && !GameState.GameplayLocked) { t += Time.deltaTime; yield return null; }
            Log(GameState.GameplayLocked ? "Cinématique du trésor lancée" : "ÉCHEC : la cinématique ne s'est pas lancée");
            t = 0; while (t < 150f && (GameState.GameplayLocked || !chasse.TresorTrouve)) { t += Time.deltaTime; yield return null; }
            Log($"Fin de la cinématique après {t:0} s : trésor trouvé = {chasse.TresorTrouve}, contrôle rendu = {!GameState.GameplayLocked}");
            yield return Attendre(3f);
            // quelques pas libres autour du drapeau planté
            yield return Marcher(_motor.transform.position + Plat(C - _motor.transform.position) * 0.5f + Vector3.Cross(Vector3.up, f) * 2.5f, 1.35f, 4f);
            _motor.FaceTowards(ci.hampe.transform.position + Vector3.up * 2f, 120f);
            yield return Attendre(5f);
        }
    }
}
#endif

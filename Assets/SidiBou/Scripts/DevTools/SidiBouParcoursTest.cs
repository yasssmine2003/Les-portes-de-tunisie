#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using Unity.Profiling;

namespace PortesDeTunisie.SidiBou.DevTools
{
    /// <summary>
    /// Test automatique en mode Play (éditeur seulement) : le personnage du joueur parcourt réellement les six zones
    /// de Sidi Bou Saïd, étape par étape (objet « ParcoursDeTest »). Il est piloté par PlayerMotor.SetExternalVelocity :
    /// mêmes accélérations, mêmes collisions (CharacterController) que le joueur ; le NavMesh sert seulement à planifier.
    /// Les passages à fondu sont utilisés par le système d'interaction. Mesures : arrivée, temps, blocages, chutes,
    /// zones de caméra traversées, visibilité du personnage à l'écran, erreurs de la console, images par seconde.
    /// Une capture est faite depuis la vraie caméra du jeu à chaque étape. Rapport : Temp/SidiBouParcours/report.txt.
    /// </summary>
    public class SidiBouParcoursTest : MonoBehaviour
    {
        public const string Flag = "PDT.SidiBou.ParcoursTest";
        public const string FlagCaptures = "PDT.SidiBou.ParcoursTest.Dossier";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarrer()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~SidiBouParcoursTest").AddComponent<SidiBouParcoursTest>();
        }

        class Resultat
        {
            public string etape; public bool ok; public float duree, distance; public int blocages; public string note = "";
            public float hauteurArrivee; public string zoneCamera = "";
        }

        PlayerMotor _motor; PlayerInteractor _interactor; Transform _joueur;
        readonly List<Resultat> _resultats = new();
        readonly List<string> _erreurs = new();
        readonly List<string> _zonesVues = new();
        readonly Dictionary<string, (int vus, int total)> _visibilite = new();
        readonly List<float> _dt = new();
        readonly List<string> _perf = new();
        string _dossier;

        ProfilerRecorder _batches, _setPass, _tris, _draw;

        void OnEnable()
        {
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        }
        void OnDisable() { _batches.Dispose(); _setPass.Dispose(); _tris.Dispose(); _draw.Dispose(); }

        void Awake()
        {
            Application.logMessageReceived += SurLog;
            string phase = UnityEditor.SessionState.GetString(FlagCaptures, "Parcours");
            _dossier = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Screenshots", "SidiBou", phase);
            Directory.CreateDirectory(_dossier);
        }
        void OnDestroy() => Application.logMessageReceived -= SurLog;
        void SurLog(string msg, string pile, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _erreurs.Add($"[{t}] {msg}");
        }
        void Update() { _dt.Add(Time.unscaledDeltaTime); SuivreZone(); }

        void SuivreZone()
        {
            var z = CameraDirector.Instance != null ? CameraDirector.Instance.CurrentZone : null;
            string nom = z != null ? z.name : "(aucune)";
            if (_zonesVues.Count == 0 || _zonesVues[^1] != nom) _zonesVues.Add(nom);
        }

        IEnumerator Start()
        {
            yield return null; yield return new WaitForSecondsRealtime(1f);
            _motor = FindAnyObjectByType<PlayerMotor>();
            if (_motor == null) { Terminer("PlayerMotor introuvable"); yield break; }
            _joueur = _motor.transform; _interactor = _motor.GetComponent<PlayerInteractor>();
            var route = GameObject.Find("ParcoursDeTest");
            if (route == null) { Terminer("ParcoursDeTest introuvable"); yield break; }
            yield return Capturer("Jeu_00_Depart_PorteBleue");
            _motor.SetExternalControl(true);
            foreach (Transform etape in route.transform)
            {
                var r = new Resultat { etape = etape.name };
                float t0 = Time.time;
                if (etape.name.Contains("Passage") && !etape.name.Contains("LePassage")) yield return Passage(etape.position, r);
                else yield return Marcher(etape.position, r);
                if (etape.name.Contains("Interaction")) yield return Interagir(etape, r);
                r.duree = Time.time - t0; r.hauteurArrivee = _joueur.position.y;
                r.zoneCamera = CameraDirector.Instance?.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "(aucune)";
                _resultats.Add(r);
                yield return new WaitForSecondsRealtime(1.6f); // la caméra se pose avant la capture
                _perf.Add($"{etape.name} : {_batches.LastValue} batches, {_setPass.LastValue} SetPass, {_tris.LastValue / 1000f:0}k triangles, {_draw.LastValue} draw calls");
                yield return Capturer("Jeu_" + etape.name.Replace("Etape_", ""));
            }
            _motor.SetExternalControl(false);
            Terminer(null);
        }

        IEnumerator Passage(Vector3 point, Resultat r)
        {
            yield return Marcher(point, r);
            var pf = FindObjectsByType<PassageFondu>().OrderBy(p => Vector3.Distance(p.transform.position, point)).FirstOrDefault();
            if (pf == null) { r.ok = false; r.note += " aucun passage"; yield break; }
            int avant = PassageFondu.Compteur;
            pf.Interact(_interactor); // le même appel que la touche d'interaction
            float t = 0;
            while (PassageFondu.Compteur == avant && t < 8f) { t += Time.unscaledDeltaTime; yield return null; }
            bool atteint = r.ok; // le personnage a-t-il réellement rejoint le point de passage à pied ?
            bool arrive = pf.destination != null && Vector3.Distance(_joueur.position, pf.destination.position) < 1.5f;
            r.ok = atteint && PassageFondu.Compteur > avant && arrive;
            r.note += r.ok ? " passage à fondu effectué" : " passage ÉCHOUÉ";
        }

        /// <summary>
        /// Interaction réelle : le personnage se tourne vers la découverte la plus proche, on vérifie que le système
        /// d'interaction la propose (invite affichée), puis on la déclenche comme la touche d'interaction, on capture
        /// la carte, on la referme et on vérifie qu'elle est inscrite au journal.
        /// </summary>
        IEnumerator Interagir(Transform etape, Resultat r)
        {
            var d = FindObjectsByType<DiscoveryInteractable>().OrderBy(x => Vector3.Distance(x.InteractionPosition, _joueur.position)).FirstOrDefault();
            var achat = FindObjectsByType<AchatAuVendeur>().OrderBy(x => Vector3.Distance(x.InteractionPosition, _joueur.position)).FirstOrDefault();
            if (achat != null && (d == null || Vector3.Distance(achat.InteractionPosition, _joueur.position) < Vector3.Distance(d.InteractionPosition, _joueur.position)))
            { yield return Acheter(etape, achat, r); yield break; }
            if (d == null) { r.ok = false; r.note += " aucune découverte"; yield break; }
            float t = 0;
            while (t < 1.2f) { _motor.FaceTowards(d.PromptPosition); t += Time.deltaTime; yield return null; }
            bool proposee = _interactor != null && _interactor.Focus == d;
            d.Interact(_interactor);
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Capturer("Jeu_" + etape.name.Replace("Etape_", "") + "_Carte");
            if (InscriptionView.Instance != null) InscriptionView.Instance.Close();
            yield return new WaitForSecondsRealtime(1.5f);
            bool notee = DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Has(d.discovery);
            r.ok = r.ok && notee;
            r.note += $" interaction « {d.discovery?.title} » : invite {(proposee ? "affichée" : "NON affichée")}, journal {(notee ? "OK" : "ÉCHEC")}";
        }

        /// <summary>
        /// Achat réel à un marchand : invite proposée, piécettes, service, geste du voyageur (goûter / oreille) capturé en cours,
        /// carte du carnet capturée puis refermée ; on vérifie le journal et, pour le mechmoum, la fleur derrière l'oreille.
        /// </summary>
        IEnumerator Acheter(Transform etape, AchatAuVendeur a, Resultat r)
        {
            float t = 0;
            while (t < 1.2f) { _motor.FaceTowards(a.PromptPosition); t += Time.deltaTime; yield return null; }
            bool proposee = _interactor != null && _interactor.Focus == a;
            if (!proposee) r.note += $" [focus={(_interactor != null && _interactor.Focus != null ? _interactor.Focus.name : "aucun")}, d={Vector3.Distance(a.InteractionPosition, _joueur.position):0.00}]";
            a.Interact(_interactor);
            string nom = "Jeu_" + etape.name.Replace("Etape_", "");
            System.Action<string> surMoment = null;
            if (a.sorte == AchatAuVendeur.Sorte.Bambalouni && a.vendeur != null)
            {
                Vector3 m0 = (a.vendeur.position + _joueur.position) * 0.5f, ax0 = a.vendeur.position - _joueur.position; ax0.y = 0;
                Vector3 cote0 = Vector3.Cross(Vector3.up, ax0.normalized);
                surMoment = k =>
                {
                    StartCoroutine(Capturer($"{nom}_{k}"));
                    Vector3 tete = _joueur.position + Vector3.up * 1.5f;
                    StartCoroutine(CapturerDepuis($"{nom}_{k}_Pres", tete - cote0 * 0.75f + ax0.normalized * 0.35f + Vector3.up * 0.05f, tete + ax0.normalized * 0.25f - Vector3.up * 0.2f));
                };
                AchatAuVendeur.Moment += surMoment;
                // les instants clés (pièces, remise, bouchées) sont capturés par AchatAuVendeur.Moment
            }
            else
            {
                yield return new WaitForSecondsRealtime(a.sorte == AchatAuVendeur.Sorte.Bambalouni ? 3.2f : 2.2f);
                yield return Capturer(nom + "_Service");
            }
            float att = 0;
            bool gesteCapture = false;
            while ((InscriptionView.Instance == null || !InscriptionView.Instance.IsOpen) && att < 16f)
            {
                if (!gesteCapture && att > (a.sorte == AchatAuVendeur.Sorte.Bambalouni ? 2.4f : 1.2f)) { gesteCapture = true; yield return Capturer(nom + "_Geste"); }
                att += Time.unscaledDeltaTime; yield return null;
            }
            if (surMoment != null) AchatAuVendeur.Moment -= surMoment;
            bool carte = InscriptionView.Instance != null && InscriptionView.Instance.IsOpen;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capturer(nom + "_Carte");
            if (InscriptionView.Instance != null) InscriptionView.Instance.Close();
            yield return new WaitForSecondsRealtime(1.5f);
            bool notee = DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Has(a.discovery);
            bool oreille = true;
            if (a.sorte == AchatAuVendeur.Sorte.Mechmoum)
            {
                var tete = AchatAuVendeur.Tete(_motor);
                oreille = tete != null && tete.Find("Mechmoum_Oreille") != null && SaveSystem.HasFlag(AchatAuVendeur.DrapeauMechmoum);
            }
            // la boutique du marchand de bambalouni : regarder dans les coins (poêle, plateau, étagères, fond)
            bool regardOk = true;
            if (a.sorte == AchatAuVendeur.Sorte.Bambalouni)
            {
                var ra = FindObjectsByType<RegarderAutour>().OrderBy(x => Vector3.Distance(x.InteractionPosition, _joueur.position)).FirstOrDefault();
                regardOk = ra != null;
                if (ra != null)
                {
                    ra.Interact(_interactor);
                    yield return new WaitForSecondsRealtime(1.6f);
                    regardOk = ra.Actif;
                    var vues = new (string n, float l, float t)[] { ("Centre", 0, -5), ("Poele", -26, -30), ("Plateau", 24, -26), ("Etageres", -30, 10), ("Fond", 32, 6) };
                    foreach (var v in vues) { ra.Viser(v.l, v.t); yield return new WaitForSecondsRealtime(1.1f); yield return Capturer($"{nom}_Regard_{v.n}"); }
                    ra.Fermer();
                    yield return new WaitForSecondsRealtime(1.2f);
                }
            }
            r.ok = r.ok && notee && carte && oreille && regardOk;
            if (a.sorte == AchatAuVendeur.Sorte.Bambalouni) r.note += $", regard dans la boutique {(regardOk ? "OK" : "ÉCHEC")}";
            r.note += $" achat « {a.discovery?.title} » : invite {(proposee ? "affichée" : "NON affichée")}, carte {(carte ? "ouverte" : "ABSENTE")}, journal {(notee ? "OK" : "ÉCHEC")}"
                    + (a.sorte == AchatAuVendeur.Sorte.Mechmoum ? $", mechmoum à l'oreille {(oreille ? "OK" : "ÉCHEC")}" : "");
        }

        IEnumerator Marcher(Vector3 cible, Resultat r)
        {
            float limite = 25f + Vector3.Distance(_joueur.position, cible) / 1.2f;
            float debut = Time.time, dernierControle = Time.time; Vector3 dernierePos = _joueur.position;
            List<Vector3> coins = Planifier(cible); int i = 1;
            if (coins == null) { r.ok = false; r.note = " pas de chemin NavMesh"; yield break; }
            float echantillon = 0;
            while (Time.time - debut < limite)
            {
                Vector3 p = _joueur.position;
                Vector2 vers = new Vector2(cible.x - p.x, cible.z - p.z);
                if (vers.magnitude < 0.7f && Mathf.Abs(cible.y - p.y) < 1.2f) { r.ok = true; break; }
                while (i < coins.Count - 1 && new Vector2(coins[i].x - p.x, coins[i].z - p.z).magnitude < 0.6f) i++;
                Vector3 c = coins[Mathf.Min(i, coins.Count - 1)];
                Vector3 dir = new Vector3(c.x - p.x, 0, c.z - p.z);
                _motor.SetExternalVelocity(dir.normalized * 2.2f);

                // visibilité du personnage depuis la caméra active
                echantillon += Time.deltaTime;
                if (echantillon > 0.25f) { echantillon = 0; MesurerVisibilite(); }

                // blocage : moins de 25 cm en 1,5 s → on replanifie
                if (Time.time - dernierControle > 1.5f)
                {
                    float bouge = Vector3.Distance(_joueur.position, dernierePos);
                    r.distance += bouge;
                    if (bouge < 0.25f) { r.blocages++; r.note += $" blocage@({p.x:0.0},{p.y:0.0},{p.z:0.0})"; coins = Planifier(cible) ?? coins; i = 1; }
                    dernierePos = _joueur.position; dernierControle = Time.time;
                    if (r.blocages > 5) break;
                }
                if (_joueur.position.y < SidiBouNiveau.Plancher(cible.y)) { r.note += " CHUTE"; break; }
                yield return null;
            }
            _motor.SetExternalVelocity(Vector3.zero);
            if (!r.ok) r.note += $" non atteint (reste {Vector3.Distance(_joueur.position, cible):0.0} m)";
        }

        List<Vector3> Planifier(Vector3 cible)
        {
            if (!NavMesh.SamplePosition(_joueur.position, out var a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(cible, out var b, 2f, NavMesh.AllAreas)) return null;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return null;
            var l = path.corners.ToList(); l.Add(cible);
            return l;
        }

        void MesurerVisibilite()
        {
            var cam = Camera.main; if (cam == null) return;
            string zone = CameraDirector.Instance?.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "(aucune)";
            Vector3 torse = _joueur.position + Vector3.up * 1.2f;
            Vector3 vp = cam.WorldToViewportPoint(torse);
            bool dansCadre = vp.z > 0 && vp.x > 0.02f && vp.x < 0.98f && vp.y > 0.02f && vp.y < 0.98f;
            bool degage = true;
            if (dansCadre && Physics.Linecast(cam.transform.position, torse, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                degage = hit.transform == _joueur || hit.transform.IsChildOf(_joueur);
            _visibilite.TryGetValue(zone, out var v);
            _visibilite[zone] = (v.vus + (dansCadre && degage ? 1 : 0), v.total + 1);
        }

        IEnumerator CapturerDepuis(string nom, Vector3 pos, Vector3 vise)
        {
            yield return new WaitForEndOfFrame();
            var go = new GameObject("TemoinCapture"); var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 50f; cam.nearClipPlane = 0.05f; cam.enabled = false;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vise - pos));
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            var act = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            RenderTexture.active = act;
            File.WriteAllBytes(Path.Combine(_dossier, nom + ".png"), tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt); Destroy(go);
        }

        IEnumerator Capturer(string nom)
        {
            yield return new WaitForEndOfFrame();
            var cam = Camera.main; if (cam == null) yield break;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var act = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            RenderTexture.active = act;
            File.WriteAllBytes(Path.Combine(_dossier, nom + ".png"), tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt);
        }

        void Terminer(string erreur)
        {
            var sb = new StringBuilder("== Test de parcours de Sidi Bou Saïd (mode Play, personnage réel)\n");
            if (erreur != null) sb.AppendLine("ERREUR : " + erreur);
            int ok = _resultats.Count(r => r.ok);
            foreach (var r in _resultats)
                sb.AppendLine($"{(r.ok ? "OK   " : "ÉCHEC")} {r.etape,-34} {r.duree,5:0.0} s, {r.distance,5:0} m, y={r.hauteurArrivee,6:0.0}, blocages {r.blocages}, caméra {r.zoneCamera}{r.note}");
            sb.AppendLine($"=> {ok}/{_resultats.Count} étapes atteintes");
            sb.AppendLine("\n== Visibilité du personnage par zone de caméra (dans le cadre et non masqué)");
            foreach (var kv in _visibilite.OrderBy(k => k.Key))
            {
                float pc = kv.Value.total > 0 ? 100f * kv.Value.vus / kv.Value.total : 0;
                sb.AppendLine($"   {(pc < 70 ? "À REVOIR " : "         ")}{kv.Key,-48} {pc,5:0} %  ({kv.Value.total} mesures)");
            }
            sb.AppendLine($"\n== Changements de caméra : {_zonesVues.Count - 1}");
            sb.AppendLine("   " + string.Join(" → ", _zonesVues.Select(z => z.Replace("Zone_", ""))));
            if (_dt.Count > 10)
            {
                var tri = _dt.Skip(5).OrderBy(x => x).ToList();
                sb.AppendLine($"\n== Performance (mode Play dans l'éditeur, indicatif) : moyenne {1f / tri.Average():0} i/s, 5 % les plus lents {1f / tri[(int)(tri.Count * 0.95f)]:0} i/s");
            }
            foreach (var p in _perf) sb.AppendLine("   " + p);
            sb.AppendLine($"\n== Console : {_erreurs.Count} erreur(s)");
            foreach (var e in _erreurs.Distinct().Take(30)) sb.AppendLine("   " + e);
            string dossier = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Temp", "SidiBouParcours");
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "report.txt"), sb.ToString());
            Debug.Log(sb.ToString());
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }

    /// <summary>Petits repères de niveau utilisés par le test (évite de dépendre du code éditeur).</summary>
    public static class SidiBouNiveau
    {
        /// <summary>En dessous de cette altitude, le personnage est considéré comme tombé.</summary>
        public static float Plancher(float yCible) => yCible < -50f ? -84f : -6f;
    }
}
#endif

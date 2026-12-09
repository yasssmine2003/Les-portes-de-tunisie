#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Unity.Profiling;

namespace PortesDeTunisie.Sahara.DevTools
{
    /// <summary>
    /// Test en mode Play (éditeur seulement) : le vrai voyageur traverse l'erg d'étape en étape (objet « ParcoursDeTest »),
    /// piloté par PlayerMotor.SetExternalVelocity (mêmes collisions que le joueur). Mesures : arrivée, blocages, chute
    /// sous le relief, écart entre les pieds et le sable (flottement / enfoncement), glissades (vitesse verticale anormale),
    /// zones de caméra traversées, images par seconde, erreurs de la console. Capture depuis la caméra du jeu à chaque étape.
    /// Rapport : Screenshots/Sahara/&lt;phase&gt;/report.txt.
    /// </summary>
    public class SaharaParcoursTest : MonoBehaviour
    {
        public const string Flag = "PDT.Sahara.ParcoursTest";
        public const string FlagDossier = "PDT.Sahara.ParcoursTest.Dossier";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarrer()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~SaharaParcoursTest").AddComponent<SaharaParcoursTest>();
        }

        class Resultat
        {
            public string etape; public bool ok; public float duree, distance; public int blocages; public string note = "";
            public float ecartMax, ecartMoyen; public int mesures; public float vyMax; public string zone = "";
        }

        PlayerMotor _motor; Transform _joueur; Terrain _terrain;
        readonly List<Resultat> _resultats = new();
        readonly List<string> _erreurs = new(), _zones = new(), _perf = new();
        readonly List<float> _dt = new();
        string _dossier;
        ProfilerRecorder _batches, _setPass, _tris;

        void OnEnable()
        {
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }
        void OnDisable() { _batches.Dispose(); _setPass.Dispose(); _tris.Dispose(); }

        void Awake()
        {
            Application.logMessageReceived += SurLog;
            string phase = UnityEditor.SessionState.GetString(FlagDossier, "Parcours");
            _dossier = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Screenshots", "Sahara", phase);
            Directory.CreateDirectory(_dossier);
        }
        void OnDestroy() => Application.logMessageReceived -= SurLog;
        void SurLog(string msg, string pile, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _erreurs.Add($"[{t}] {msg}"); }

        void Update()
        {
            _dt.Add(Time.unscaledDeltaTime);
            var z = CameraDirector.Instance != null ? CameraDirector.Instance.CurrentZone : null;
            string nom = z != null ? z.name : "(aucune)";
            if (_zones.Count == 0 || _zones[^1] != nom) _zones.Add(nom);
        }

        IEnumerator Start()
        {
            yield return null; yield return new WaitForSecondsRealtime(1.5f);
            _motor = FindAnyObjectByType<PlayerMotor>();
            if (_motor == null) { Terminer("PlayerMotor introuvable"); yield break; }
            _joueur = _motor.transform;
            _terrain = Terrain.activeTerrains.FirstOrDefault(t => t.GetComponent<TerrainCollider>() != null);
            var route = GameObject.Find("ParcoursDeTest");
            if (route == null) { Terminer("ParcoursDeTest introuvable"); yield break; }
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Capturer("Jeu_00_Depart");
            _motor.SetExternalControl(true);
            foreach (Transform etape in route.transform)
            {
                var r = new Resultat { etape = etape.name };
                float t0 = Time.time;
                yield return Marcher(etape.position, r);
                r.duree = Time.time - t0;
                r.zone = CameraDirector.Instance?.CurrentZone != null ? CameraDirector.Instance.CurrentZone.name : "(aucune)";
                _resultats.Add(r);
                _motor.SetExternalVelocity(Vector3.zero);
                yield return new WaitForSecondsRealtime(2.4f); // la caméra se pose
                _perf.Add($"{etape.name} : {_batches.LastValue} batches, {_setPass.LastValue} SetPass, {_tris.LastValue / 1000f:0}k triangles");
                yield return Capturer("Jeu_" + etape.name.Replace("Etape_", ""));
            }
            _motor.SetExternalControl(false);
            Terminer(null);
        }

        IEnumerator Marcher(Vector3 cible, Resultat r)
        {
            float limite = 30f + Vector3.Distance(_joueur.position, cible) / 1.0f;
            float debut = Time.time, controle = Time.time; Vector3 derniere = _joueur.position, prec = _joueur.position;
            float somme = 0;
            while (Time.time - debut < limite)
            {
                Vector3 p = _joueur.position;
                Vector3 dir = new Vector3(cible.x - p.x, 0, cible.z - p.z);
                if (dir.magnitude < 1.0f) { r.ok = true; break; }
                _motor.SetExternalVelocity(dir.normalized * 2.4f);
                // contact avec le sable
                if (_terrain != null)
                {
                    float sol = _terrain.SampleHeight(p) + _terrain.transform.position.y;
                    float ecart = p.y - sol;
                    r.ecartMax = Mathf.Max(r.ecartMax, Mathf.Abs(ecart)); somme += Mathf.Abs(ecart); r.mesures++;
                    if (ecart < -0.5f) { r.note += " SOUS LE SABLE"; break; }
                }
                float vy = Time.deltaTime > 0 ? (p.y - prec.y) / Time.deltaTime : 0; prec = p;
                r.vyMax = Mathf.Max(r.vyMax, Mathf.Abs(vy));
                if (Time.time - controle > 1.5f)
                {
                    float bouge = Vector3.Distance(_joueur.position, derniere);
                    r.distance += bouge;
                    if (bouge < 0.3f) { r.blocages++; r.note += $" blocage@({p.x:0},{p.y:0.0},{p.z:0})"; }
                    derniere = _joueur.position; controle = Time.time;
                    if (r.blocages > 4) break;
                }
                yield return null;
            }
            r.ecartMoyen = r.mesures > 0 ? somme / r.mesures : 0;
            if (!r.ok) r.note += $" non atteint (reste {Vector3.Distance(_joueur.position, cible):0.0} m)";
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
            var sb = new StringBuilder("== Test de parcours du Sahara (mode Play, voyageur réel)\n");
            if (erreur != null) sb.AppendLine("ERREUR : " + erreur);
            foreach (var r in _resultats)
                sb.AppendLine($"{(r.ok ? "OK   " : "ÉCHEC")} {r.etape,-30} {r.duree,5:0.0} s, {r.distance,5:0} m, blocages {r.blocages}, pieds/sable moyen {r.ecartMoyen:0.00} m max {r.ecartMax:0.00} m, |vy| max {r.vyMax:0.0} m/s, caméra {r.zone}{r.note}");
            sb.AppendLine($"=> {_resultats.Count(r => r.ok)}/{_resultats.Count} étapes atteintes");
            sb.AppendLine("Zones traversées : " + string.Join(" > ", _zones));
            var dts = _dt.Skip(30).OrderBy(x => x).ToList();
            if (dts.Count > 0)
            {
                float moy = dts.Average();
                sb.AppendLine($"Images/s (éditeur, mode Play) : moyenne {1f / moy:0.0}, 5 % les plus lentes {1f / dts[(int)(dts.Count * 0.95f)]:0.0}, pire {1f / dts[^1]:0.0}");
            }
            foreach (var p in _perf) sb.AppendLine("   " + p);
            sb.AppendLine($"Erreurs console : {_erreurs.Count}");
            foreach (var e in _erreurs.Take(20)) sb.AppendLine("   " + e);
            File.WriteAllText(Path.Combine(_dossier, "report.txt"), sb.ToString());
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

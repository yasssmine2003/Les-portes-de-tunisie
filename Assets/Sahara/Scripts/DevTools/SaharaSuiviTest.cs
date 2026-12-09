#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PortesDeTunisie.Sahara.DevTools
{
    /// <summary>
    /// Test en mode Play de la caméra de suivi (éditeur seulement) : le voyageur part du nouveau point de départ,
    /// descend l'escalier de la tranchée, traverse le tunnel et fait le tour de la cour. Mesures : distance caméra–voyageur,
    /// voyageur caché par un obstacle, caméra sous le sable, arrivée à chaque étape. Rapport : Screenshots/Sahara/&lt;phase&gt;/suivi_report.txt.
    /// </summary>
    public class SaharaSuiviTest : MonoBehaviour
    {
        public const string Flag = "PDT.Sahara.SuiviTest";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarrer()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~SaharaSuiviTest").AddComponent<SaharaSuiviTest>();
        }

        string _dossier;
        readonly StringBuilder _rapport = new("== Test de la caméra de suivi et du départ près de la maison (mode Play)\n");
        readonly List<string> _erreurs = new();
        readonly List<float> _dist = new();
        int _cache, _sousSable, _mesures;
        PlayerMotor _motor; Transform _cible; Camera _cam;
        bool _mesurer;

        void Awake()
        {
            Application.logMessageReceived += SurLog;
            string phase = UnityEditor.SessionState.GetString(SaharaParcoursTest.FlagDossier, "Suivi");
            _dossier = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Screenshots", "Sahara", phase);
            Directory.CreateDirectory(_dossier);
        }
        void OnDestroy() => Application.logMessageReceived -= SurLog;
        void SurLog(string msg, string pile, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _erreurs.Add($"[{t}] {msg}"); }

        void LateUpdate()
        {
            if (!_mesurer || _cam == null || _cible == null) return;
            _mesures++;
            var c = _cam.transform.position; var t = _cible.position;
            _dist.Add(Vector3.Distance(c, t));
            if (Physics.Linecast(c, t, out var h, 1, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<PlayerMotor>() == null) _cache++;
            var terrain = Terrain.activeTerrain;
            if (Physics.Raycast(c + Vector3.up * 200f, Vector3.down, out var s, 400f, 1, QueryTriggerInteraction.Ignore) && s.point.y > c.y + 0.05f && s.collider is TerrainCollider) _sousSable++;
        }

        IEnumerator Start()
        {
            yield return null; yield return new WaitForSecondsRealtime(2f);
            _motor = FindAnyObjectByType<PlayerMotor>(); _cam = Camera.main;
            if (_motor == null || _cam == null) { _rapport.AppendLine("ÉCHEC voyageur ou caméra introuvable"); Terminer(); yield break; }
            _cible = _motor.transform.Find("CameraTarget") ?? _motor.transform;
            var o = new Vector3(MatmataSA_Centre.x, 0, MatmataSA_Centre.y);
            float dDepart = Vector2.Distance(new Vector2(_motor.transform.position.x, _motor.transform.position.z), MatmataSA_Centre);
            _rapport.AppendLine($"{(dDepart < 40f ? "OK   " : "ÉCHEC")} départ à {dDepart:0} m du centre de la cour");
            var z = CameraDirector.Instance != null ? CameraDirector.Instance.CurrentZone : null;
            _rapport.AppendLine($"{(z != null && z.name == "Zone_Erg_Suivi" ? "OK   " : "ÉCHEC")} caméra active au départ : {(z != null ? z.name : "aucune")}");
            yield return Capturer("Suivi_0_Depart");

            float az = 309f * Mathf.Deg2Rad; var D = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az));
            var carte = FindAnyObjectByType<SaharaCarte>();
            float fin = 18.5f, debut = 9.6f;
            var etapes = new (string nom, Vector3 p)[]
            {
                ("1_HautDeLEscalier", o + D * (fin + 1.0f)),
                ("2_MilieuDeLEscalier", o + D * ((fin + debut) * 0.5f)),
                ("3_BasDeLEscalier", o + D * (debut + 0.3f)),
                ("4_Tunnel", o + D * (debut - 2.5f)),
                ("5_EntreeDansLaCour", o + D * 3.0f),
                ("6_CentreDeLaCour", o + new Vector3(0.6f, 0, -0.4f)),
                ("7_DevantLaGrandePiece", o + new Vector3(Mathf.Sin(80f * Mathf.Deg2Rad), 0, Mathf.Cos(80f * Mathf.Deg2Rad)) * 2.8f),
                ("8_DevantLaPorteNord", o + new Vector3(Mathf.Sin(22f * Mathf.Deg2Rad), 0, Mathf.Cos(22f * Mathf.Deg2Rad)) * 3.4f),
            };
            _mesurer = true;
            _motor.SetExternalControl(true);
            foreach (var (nom, p) in etapes)
            {
                float t0 = Time.time; int bloque = 0; Vector3 prev = _motor.transform.position;
                while (true)
                {
                    var d = p - _motor.transform.position; d.y = 0f;
                    if (d.magnitude < 0.6f) break;
                    if (Time.time - t0 > 40f) break;
                    _motor.SetExternalVelocity(d.normalized * 2.2f);
                    yield return new WaitForSeconds(0.25f);
                    if ((_motor.transform.position - prev).magnitude < 0.05f) bloque++; else bloque = 0;
                    prev = _motor.transform.position;
                    if (bloque > 12) break;
                }
                _motor.SetExternalVelocity(Vector3.zero);
                var r = p - _motor.transform.position; r.y = 0f;
                bool ok = r.magnitude < 0.8f;
                _rapport.AppendLine($"{(ok ? "OK   " : "ÉCHEC")} {nom,-24} {Time.time - t0,5:0.0} s, reste {r.magnitude:0.0} m, altitude relative {_motor.transform.position.y - MatmataSA_Sol:0.00} m");
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Capturer("Suivi_" + nom);
            }
            _mesurer = false;
            _motor.SetExternalControl(false);
            if (_dist.Count > 0)
            {
                var tri = _dist.OrderBy(x => x).ToList();
                _rapport.AppendLine($"Distance caméra–voyageur : médiane {tri[tri.Count / 2]:0.0} m, min {tri[0]:0.0} m, max {tri[^1]:0.0} m");
            }
            _rapport.AppendLine($"Voyageur caché par un obstacle : {_cache} images sur {_mesures} ({100f * _cache / Mathf.Max(1, _mesures):0.0} %)");
            _rapport.AppendLine($"Caméra sous le sable : {_sousSable} images");
            Terminer();
        }

        static Vector2 MatmataSA_Centre => new(485f, 72f);
        static float MatmataSA_Sol => 7.0f;

        IEnumerator Capturer(string nom)
        {
            yield return new WaitForEndOfFrame();
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prev = _cam.targetTexture; _cam.targetTexture = rt; _cam.Render(); _cam.targetTexture = prev;
            var act = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            RenderTexture.active = act;
            File.WriteAllBytes(Path.Combine(_dossier, nom + ".png"), tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt);
        }

        void Terminer()
        {
            _rapport.AppendLine($"Erreurs console : {_erreurs.Count}");
            foreach (var e in _erreurs.Take(15)) _rapport.AppendLine("   " + e);
            File.WriteAllText(Path.Combine(_dossier, "suivi_report.txt"), _rapport.ToString());
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

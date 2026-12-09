#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PortesDeTunisie.Sahara.DevTools
{
    /// <summary>
    /// Test en mode Play de la carte du désert (éditeur seulement) : captures avec l'interface (boussole, médaillon,
    /// grande carte, repère posé, arrivée à la maison) et vérifications simples. Rapport : Screenshots/Sahara/&lt;phase&gt;/carte_report.txt.
    /// </summary>
    public class SaharaCarteTest : MonoBehaviour
    {
        public const string Flag = "PDT.Sahara.CarteTest";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarrer()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            new GameObject("~SaharaCarteTest").AddComponent<SaharaCarteTest>();
        }

        string _dossier;
        readonly StringBuilder _rapport = new("== Test de la carte du désert (mode Play)\n");
        readonly List<string> _erreurs = new();
        RenderTexture _rt;
        Camera _cam;

        void Awake()
        {
            Application.logMessageReceived += SurLog;
            string phase = UnityEditor.SessionState.GetString(SaharaParcoursTest.FlagDossier, "Carte");
            _dossier = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Screenshots", "Sahara", phase);
            Directory.CreateDirectory(_dossier);
        }
        void OnDestroy() => Application.logMessageReceived -= SurLog;
        void SurLog(string msg, string pile, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) _erreurs.Add($"[{t}] {msg}"); }

        void Verifier(bool ok, string quoi) => _rapport.AppendLine($"{(ok ? "OK   " : "ÉCHEC")} {quoi}");

        IEnumerator Start()
        {
            yield return null; yield return new WaitForSecondsRealtime(1.5f);
            var carte = FindAnyObjectByType<SaharaCarte>();
            var motor = FindAnyObjectByType<PlayerMotor>();
            Verifier(carte != null, "composant SaharaCarte présent");
            Verifier(motor != null, "voyageur présent");
            if (carte == null || motor == null) { Terminer(); yield break; }
            var maison = carte.lieux.Find(l => l.objectif);
            Verifier(maison != null && carte.Objectif.HasValue && carte.Objectif.Value == maison.position, "objectif initial = maison troglodyte");

            // l'interface passe sur une caméra qui rend dans une texture : les captures la contiennent
            _cam = Camera.main;
            _rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            _cam.targetTexture = _rt;
            var canvas = carte.GetComponentInChildren<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = _cam; canvas.planeDistance = _cam.nearClipPlane + 0.05f;
            _cam.cullingMask |= 1 << 5;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capturer("Carte_1_Depart_Boussole");

            carte.Ouvrir();
            yield return new WaitForSecondsRealtime(0.8f);
            Verifier(carte.Ouverte && GameState.GameplayLocked, "grande carte ouverte, voyageur arrêté");
            yield return Capturer("Carte_2_GrandeCarte");

            var repere = new Vector3(300f, 0f, 120f);
            carte.PoserRepere(repere);
            yield return new WaitForSecondsRealtime(0.4f);
            Verifier(carte.Repere.HasValue && carte.Objectif == carte.Repere, "repère posé : il devient l'objectif");
            yield return Capturer("Carte_3_RepereSurLaCarte");
            carte.EffacerRepere();
            Verifier(carte.Objectif.HasValue && carte.Objectif.Value == maison.position, "repère effacé : retour à la maison");
            carte.Fermer();
            yield return null;
            Verifier(!carte.Ouverte && !GameState.GameplayLocked, "grande carte refermée, voyageur libre");

            // à 70 m de la maison, tourné à l'opposé : la boussole doit indiquer de se retourner
            var o = maison.position;
            Placer(motor, o + new Vector3(-50f, 0f, 50f), Quaternion.LookRotation(new Vector3(-1f, 0f, 1f)));
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Capturer("Carte_4_LoinDeLaMaison");

            // au bord de la cour, face à elle
            float az = MatmataSA_Az * Mathf.Deg2Rad;
            var d = new Vector3(Mathf.Sin(az), 0f, Mathf.Cos(az));
            Placer(motor, o + d * 22f + Vector3.Cross(Vector3.up, d) * 4f, Quaternion.LookRotation(-d));
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Capturer("Carte_5_PresDeLEntree");

            // dans la cour : l'arrivée est annoncée
            Placer(motor, o + new Vector3(0.5f, -6.4f, 0.5f), Quaternion.LookRotation(Vector3.forward));
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Capturer("Carte_6_ArriveeDansLaCour");
            float y = motor.transform.position.y - o.y;
            Verifier(y < -5.5f && y > -7.2f, $"voyageur posé au fond de la cour (y relatif {y:0.00} m)");

            Terminer();
        }

        const float MatmataSA_Az = 309f;

        static void Placer(PlayerMotor m, Vector3 p, Quaternion r)
        {
            var cc = m.GetComponent<CharacterController>();
            if (Physics.Raycast(p + Vector3.up * (p.y < -3f ? 0.5f : 300f) + (p.y < -3f ? Vector3.zero : Vector3.zero), Vector3.down, out var h, 600f, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * 0.05f;
            if (cc != null) cc.enabled = false;
            m.transform.SetPositionAndRotation(p, r);
            if (cc != null) cc.enabled = true;
        }

        IEnumerator Capturer(string nom)
        {
            yield return new WaitForEndOfFrame();
            var act = RenderTexture.active; RenderTexture.active = _rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            RenderTexture.active = act;
            File.WriteAllBytes(Path.Combine(_dossier, nom + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        void Terminer()
        {
            _rapport.AppendLine($"Erreurs console : {_erreurs.Count}");
            foreach (var e in _erreurs) _rapport.AppendLine("   " + e);
            File.WriteAllText(Path.Combine(_dossier, "carte_report.txt"), _rapport.ToString());
            if (_cam != null) _cam.targetTexture = null;
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

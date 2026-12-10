#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Outil de l'éditeur : filme les plans de l'ouverture dans les vraies scènes du jeu (médina, Sidi Bou Saïd, Sahara),
    /// à partir des plans de contrôle qualité déjà composés (QC_*), avec un lent mouvement de caméra. Interface masquée,
    /// voyageur caché (sauf la silhouette du désert), lieux de la chasse au trésor masqués. Sauvegarde vierge en mémoire.
    /// Images : Screenshots/OuverturePlans/&lt;plan&gt;/00000.jpg … ; l'encodage en vidéo est fait ensuite (ffmpeg).
    /// </summary>
    public class OuverturePlansDriver : MonoBehaviour
    {
        public const string Flag = "OuverturePlans";
        public struct Prise
        {
            public string id, scene, qc; public float duree, avance, monte, lacet; public bool voyageur;
            public Prise(string id, string scene, string qc, float avance = 0.5f, float lacet = 0f, float monte = 0f, float duree = 7.5f, bool voyageur = false)
            { this.id = id; this.scene = scene; this.qc = qc; this.avance = avance; this.lacet = lacet; this.monte = monte; this.duree = duree; this.voyageur = voyageur; }
        }

        const string Medina = "Medina_01_MainStreet", SidiBou = "SidiBou_RueDesArtisans", Sahara = "Sahara_GrandErg_Douz";

        /// <summary>Les plans de l'ouverture, dans l'ordre de tournage (une scène après l'autre).</summary>
        public static readonly Prise[] Prises =
        {
            new("OUV_Medina_Toits",       Medina, "QC_01_Wide_Square_And_Street", avance: 1.2f, lacet: -5f, monte: 0.8f),
            new("OUV_Medina_Souk",        Medina, "QC_Z11_Souk_Lane",           avance: 1.8f),
            new("OUV_Medina_Porte",       Medina, "QC_10_Door_AgedArched",      avance: 0.6f, lacet: 3f),
            new("OUV_Medina_Arcades",     Medina, "QC_Z03_Loggia_Arcade",       avance: 0.5f, lacet: -6f),
            new("OUV_Patrimoine_Heurtoirs", Medina, "QC_04_Detail_Knockers",    avance: 0.35f, lacet: 2f),
            new("OUV_Patrimoine_Cour",    Medina, "QC_Z04_Courtyard_Arcades",   avance: 0.6f, lacet: 6f),
            new("OUV_Patrimoine_Tissus",  Medina, "QC_Z13_Textiles_Carpets",    avance: 0.4f, lacet: -5f),
            new("OUV_Patrimoine_Artisans", Medina, "QC_Z10_Pottery_Brass_Wood", avance: 0.5f, lacet: 3f),
            new("OUV_Patrimoine_Ceramique", SidiBou, "QC_02_Ceramiste",         avance: 0.4f, lacet: 4f),
            new("OUV_SidiBou_Rue",        SidiBou, "QC_05_RueHaute",            avance: 1.6f),
            new("OUV_SidiBou_Moucharabieh", SidiBou, "QC_10_Moucharabieh",      avance: 0.3f, lacet: 5f),
            new("OUV_SidiBou_Mer",        SidiBou, "QC_38_LaPointe_VueSurLaMer", avance: 0.5f, lacet: 7f),
            new("OUV_Sahara_Erg",         Sahara, "QC_D_Avion_Oblique",         avance: 14f, lacet: 3f),
            new("OUV_Sahara_Soleil",      Sahara, "QC_B_Couloir_VersLeSoleil",  avance: 3f, monte: 0.6f),
            new("OUV_Sahara_Voyageur",    Sahara, "QC_F_Drinn_PiedDeDune",      avance: 0f, lacet: 2.5f, voyageur: true),
        };

        public static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots", "OuverturePlans"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            var go = new GameObject("~OuverturePlans"); DontDestroyOnLoad(go);
            go.AddComponent<OuverturePlansDriver>();
        }

        void Log(string s) => File.AppendAllText(Path.Combine(Dir, "progress.txt"), s + "\n");

        IEnumerator Start()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, "progress.txt"), "");
            Time.captureFramerate = 30;
            string scene = null;
            foreach (var p in Prises)
            {
                if (p.scene != scene)
                {
                    scene = p.scene;
                    SceneManager.LoadScene(scene);
                    for (int i = 0; i < 75; i++) yield return null;   // la scène s'installe (2,5 s de temps de jeu)
                    Preparer(scene);
                    for (int i = 0; i < 15; i++) yield return null;
                }
                yield return Filmer(p);
            }
            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(Dir, "done.txt"), "ok");
            UnityEditor.EditorApplication.isPlaying = false;
        }

        PlayerMotor _motor;
        RenderTexture _rt; Texture2D _tex;

        void Preparer(string scene)
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include)) c.enabled = false;
            if (Camera.main != null) { var b = Camera.main.GetComponent<CinemachineBrain>(); if (b) b.enabled = false; }
            _motor = FindAnyObjectByType<PlayerMotor>();
            Voyageur(false);
            // rien de la chasse au trésor (coffre, mât, signes) ne doit apparaître
            var chasse = GameObject.Find("ChasseAuTresor"); if (chasse) chasse.SetActive(false);
            Log($"scène {scene} prête");
        }

        void Voyageur(bool visible)
        {
            if (_motor == null) return;
            foreach (var r in _motor.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        void LateUpdate()
        {
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (c.enabled && c.gameObject.scene.name != "DontDestroyOnLoad") c.enabled = false;
        }

        IEnumerator Filmer(Prise p)
        {
            var qc = FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include).FirstOrDefault(c => c.name == p.qc);
            var cam = Camera.main;
            if (qc == null || cam == null) { Log($"ÉCHEC {p.id} : plan {p.qc} introuvable"); yield break; }
            var dossier = Path.Combine(Dir, p.id);
            if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
            Directory.CreateDirectory(dossier);
            Vector3 p0 = qc.transform.position; Quaternion q0 = qc.transform.rotation;
            cam.fieldOfView = qc.Lens.FieldOfView; cam.nearClipPlane = Mathf.Min(0.1f, qc.Lens.NearClipPlane);

            if (p.voyageur && _motor != null)
            {
                // une silhouette au loin qui traverse les dunes
                var fwd = q0 * Vector3.forward; fwd.y = 0; fwd.Normalize();
                var right = Vector3.Cross(Vector3.up, fwd);
                var depart = p0 + fwd * 30f - right * 7f;
                if (Physics.Raycast(depart + Vector3.up * 60f, Vector3.down, out var h, 200f, ~0, QueryTriggerInteraction.Ignore)) depart.y = h.point.y + 0.05f;
                var cc = _motor.GetComponent<CharacterController>();
                cc.enabled = false; _motor.transform.SetPositionAndRotation(depart, Quaternion.LookRotation(right)); cc.enabled = true;
                Physics.SyncTransforms(); _motor.ResetMotion();
                _motor.SetExternalControl(true, true);
                Voyageur(true);
            }
            int n = Mathf.RoundToInt(p.duree * 30f);
            for (int i = 0; i < n; i++)
            {
                float s = i / (float)(n - 1);
                var rot = Quaternion.AngleAxis(p.lacet * (s - 0.5f), Vector3.up) * q0;
                cam.transform.SetPositionAndRotation(p0 + (q0 * Vector3.forward) * (p.avance * s) + Vector3.up * (p.monte * s), rot);
                if (p.voyageur && _motor != null)
                {
                    var fwd = q0 * Vector3.forward; fwd.y = 0;
                    _motor.SetExternalVelocity(Vector3.Cross(Vector3.up, fwd.normalized) * 1.35f);
                }
                yield return new WaitForEndOfFrame();
                // rendu direct de la caméra en 1600×900, indépendant de la taille de la vue Game
                _rt ??= new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                _tex ??= new Texture2D(1600, 900, TextureFormat.RGB24, false);
                cam.targetTexture = _rt; cam.Render(); cam.targetTexture = null;
                var prev = RenderTexture.active; RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); _tex.Apply(); RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(dossier, $"{i:00000}.jpg"), _tex.EncodeToJPG(93));
            }
            if (p.voyageur && _motor != null) { _motor.SetExternalVelocity(Vector3.zero); _motor.SetExternalControl(false); Voyageur(false); }
            Log($"{p.id} : {n} images");
        }
    }
}
#endif

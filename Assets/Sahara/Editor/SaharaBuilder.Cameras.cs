using System.IO;
using System.Linq;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    public static partial class SaharaBuilder
    {
        // ==================================================================== caméras
        static CinemachineCamera CamFixe(Transform parent, string nom, Vector3 pos, Vector3 vise, float fov, int priorite)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vise - pos));
            var cam = go.AddComponent<CinemachineCamera>(); cam.Priority = priorite;
            var lens = cam.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 12000f; cam.Lens = lens;
            return cam;
        }

        /// <summary>Zone de caméra fixe : boîte verticale (le relief y tient entier), caméra qui pivote pour garder le voyageur.</summary>
        static CinemachineCamera Zone(Transform parent, string nom, Vector2 centre, Vector2 taille, float angle, int priorite, Vector3 posCam, Vector3 vise, float fov)
        {
            var z = new GameObject("Zone_" + nom, typeof(BoxCollider));
            z.transform.SetParent(parent, false);
            z.transform.SetPositionAndRotation(new Vector3(centre.x, 60f, centre.y), Quaternion.Euler(0, angle, 0)); z.layer = 2;
            var box = z.GetComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(taille.x, 220f, taille.y);
            var zone = z.AddComponent<CameraZone>(); zone.priority = priorite;
            var cam = CamFixe(z.transform, "CM_Zone_" + nom, posCam, vise, fov, 1);
            var comp = cam.gameObject.AddComponent<CinemachineRotationComposer>();
            comp.Damping = new Vector2(1.6f, 1.2f);
            var cs = comp.Composition; cs.DeadZone.Enabled = true; cs.DeadZone.Size = new Vector2(0.34f, 0.26f);
            cs.HardLimits.Enabled = true; cs.HardLimits.Size = new Vector2(0.8f, 0.75f); comp.Composition = cs;
            comp.CenterOnActivate = false;
            zone.zoneCamera = cam;
            return cam;
        }

        static void Cameras(Transform cams, Terrain t, GameObject joueur)
        {
            var main = new GameObject("Main Camera"); main.transform.SetParent(cams, false); main.tag = "MainCamera";
            main.transform.position = joueur.transform.position + new Vector3(0, 4, -10);
            var cam = main.AddComponent<Camera>(); cam.nearClipPlane = 0.1f; cam.farClipPlane = 12000f; cam.fieldOfView = 50f;
            var data = main.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            main.AddComponent<AudioListener>();
            main.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.2f);

            var zones = Groupe("Zones", cams);
            // plan de secours : partout ailleurs dans l'erg, une caméra qui accompagne le voyageur de loin, au vent
            var secours = Zone(zones, "Erg_Suivi", Vector2.zero, new Vector2(SaharaLieux.DemiJouable * 2, SaharaLieux.DemiJouable * 2), 0f, -5,
                               joueur.transform.position + new Vector3(0, 7, -16), joueur.transform.position + Vector3.up, 48f);
            var suivi = secours.gameObject.AddComponent<CinemachineFollow>();
            suivi.FollowOffset = new Vector3(-DunesSA.Vent.x, 0, -DunesSA.Vent.y) * 15f + Vector3.up * 6.5f;
            var ts = suivi.TrackerSettings; ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            ts.PositionDamping = new Vector3(1.5f, 1.2f, 1.5f); suivi.TrackerSettings = ts;
            secours.Follow = joueur.transform;
            ConfigurerSuiviProche(secours, joueur.transform);

            foreach (var p in SaharaLieux.Plans)
                Zone(zones, p.nom, p.zone, p.taille, p.angle, p.priorite, Sol(p.cam.x, p.cam.z, p.cam.y), Sol(p.vise.x, p.vise.z, p.vise.y), p.fov);

            // plans de contrôle (priorité -10 : jamais actifs en jeu) ; les plans de jeu sont aussi capturés
            var qc = Groupe("_QC", cams);
            foreach (var p in SaharaLieux.PlansControle)
                CamFixe(qc, "QC_" + p.nom, Sol(p.cam.x, p.cam.z, p.cam.y), Sol(p.vise.x, p.vise.z, p.vise.y), p.fov, -10);
        }

        // ==================================================================== sable soulevé, son du vent
        static void Ambiance(GameObject joueur, Terrain t)
        {
            var g = Groupe("Ambiance", _env);
            // voile de sable au ras du sol, qui court dans le sens du vent autour du voyageur
            var go = new GameObject("SableVole"); go.transform.SetParent(g, false); go.transform.position = joueur.transform.position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 10f; main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6f);
            main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.86f, 0.72f, 0.54f, 0.05f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 400;
            main.prewarm = true;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(46f, 0.6f, 46f); sh.position = new Vector3(0, 0.4f, 0);
            var em = ps.emission; em.rateOverTime = 18f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(DunesSA.Vent.x * 2.2f, DunesSA.Vent.x * 4.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.25f);
            vel.z = new ParticleSystem.MinMaxCurve(DunesSA.Vent.y * 2.2f, DunesSA.Vent.y * 4.2f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.25f; noise.scrollSpeed = 0.3f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = MateriauVoile(); rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.shadowCastingMode = ShadowCastingMode.Off; rend.receiveShadows = false; rend.sortingFudge = 10f;
            rend.maxParticleSize = 2f;
            var sv = go.AddComponent<SaharaSableVole>(); sv.suivre = joueur.transform; sv.ras = ps;

            // sons : le vent (2D, large) et le sable qui glisse (léger)
            var son = Groupe("Sons", g);
            foreach (var (clip, vol) in new[] { ("SA_Vent", 0.55f), ("SA_SableGlisse", 0.22f) })
            {
                var a = new GameObject(clip).AddComponent<AudioSource>(); a.transform.SetParent(son, false);
                a.clip = AudioSA.Charger(clip); a.loop = true; a.playOnAwake = true; a.volume = vol; a.spatialBlend = 0f;
            }
        }

        static Material MateriauVoile()
        {
            string dossier = "Assets/Sahara/Art/Particules"; MedinaAssetUtil.EnsureFolder(dossier);
            const int N = 128; var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float bruit = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + Mathf.PerlinNoise(x * 0.17f + 9, y * 0.17f + 3) * 0.4f;
                    float a = Mathf.Clamp01(1 - r) ; a = a * a * (0.4f + 0.9f * bruit);
                    px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
                }
            var tex = MedinaAssetUtil.SaveTexture(dossier, "T_SA_Voile", N, N, px, MedinaAssetUtil.TexKind.AlbedoAlpha, clamp: true);
            string chemin = $"{dossier}/M_SA_VoileDeSable.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SoftParticlesEnabled", 1f); m.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1.5f, 0f, 0f));
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_SOFTPARTICLES_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ==================================================================== captures de revue
        public static string DossierCaptures(string phase) => Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Screenshots", "Sahara", phase);

        /// <summary>Rend chaque plan de contrôle (QC_*) et chaque plan de jeu (CM_Zone_*) en 1600 x 900 avec le post-traitement.</summary>
        public static string CapturerPlans(string phase)
        {
            string dossier = DossierCaptures(phase); Directory.CreateDirectory(dossier);
            var sb = new StringBuilder($"Captures dans {dossier}\n");
            foreach (var c in Object.FindObjectsByType<CinemachineCamera>().Where(c => c.name.StartsWith("QC_") || (c.name.StartsWith("CM_Zone_") && !c.name.Contains("Suivi"))).OrderBy(c => c.name))
            {
                Rendre(Path.Combine(dossier, c.name + ".png"), c.transform.position, c.transform.rotation, c.Lens.FieldOfView);
                sb.AppendLine("   " + c.name);
            }
            return sb.ToString();
        }

        /// <summary>Carte du relief : la tuile jouable vue d'avion (rendu orthographique, lumière du jeu).</summary>
        public static string Carte(string phase, float demi = 768f)
        {
            string dossier = DossierCaptures(phase); Directory.CreateDirectory(dossier);
            string f = Path.Combine(dossier, "Carte_Relief.png");
            Rendre(f, new Vector3(0, 900, 0), Quaternion.Euler(90, 0, 0), 0, 2048, 2048, demi);
            return $"Carte : {f} (±{demi} m, nord en haut, est à droite)";
        }

        public static void Rendre(string fichier, Vector3 pos, Quaternion rot, float fov, int w = 1600, int h = 900, float ortho = 0f)
        {
            var go = new GameObject("_CameraCapture") { hideFlags = HideFlags.HideAndDontSave };
            bool brume = RenderSettings.fog;
            try
            {
                var cam = go.AddComponent<Camera>();
                go.transform.SetPositionAndRotation(pos, rot);
                if (ortho > 0) { cam.orthographic = true; cam.orthographicSize = ortho; RenderSettings.fog = false; }
                else cam.fieldOfView = fov;
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 12000f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(fichier, tex.EncodeToPNG());
                cam.targetTexture = null;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            }
            finally { RenderSettings.fog = brume; Object.DestroyImmediate(go); }
        }
    }
}

using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie
{
    /// <summary>
    /// Plan du lieu, généré à partir de la vraie géométrie de la scène, une seule fois au chargement :
    /// 1) une caméra orthographique filme la scène de dessus dans une RenderTexture (personnages et effets masqués) ;
    /// 2) les zones praticables viennent du NavMesh d'exécution (les rues apparaissent même sous les auvents du souk) ;
    /// 3) le shader « encre » transforme le tout en plan sur parchemin.
    /// Gère aussi le brouillard d'exploration (sauvegardé), le marqueur du joueur et l'objectif courant.
    /// Repère : u = x monde, v = z monde (nord du plan = +Z de la scène).
    /// </summary>
    public class MinimapSystem : MonoBehaviour
    {
        public static MinimapSystem Instance { get; private set; }

        [Tooltip("Clé du brouillard dans la sauvegarde.")]
        public string sceneKey = "Medina_01_MainStreet";
        [Header("Emprise (monde, carrée)")]
        public Vector2 worldMin = new(-25, -15);
        public float worldSize = 100f;
        [Header("Qualité")]
        public int mapResolution = 1024, walkResolution = 512, fogResolution = 128;
        public float revealRadius = 7f;
        [Tooltip("Hauteur max (m) des surfaces praticables retenues (exclut les toits).")]
        public float maxWalkHeight = 1.8f;
        public Material inkMaterial;
        public Color paper = new(0.93f, 0.87f, 0.74f), ink = new(0.2f, 0.13f, 0.08f);

        public RenderTexture MapTexture { get; private set; }
        public Texture2D FogTexture { get; private set; }
        public bool Ready { get; private set; }
        public event Action BecameReady;
        public Vector3? Marker { get; private set; }
        public event Action MarkerChanged;
        public Transform Player { get; private set; }

        byte[] _fog;
        bool[] _walkCells; int _walkCount;  // cases du brouillard qui contiennent une rue (pour le pourcentage exploré)
        bool _fogDirty;
        float _applyTimer, _saveTimer, _objectiveTimer;
        Vector3? _objective;

        void Awake() { Instance = this; }

        IEnumerator Start()
        {
            var m = FindAnyObjectByType<PlayerMotor>(); Player = m != null ? m.transform : null;
            LoadFog();
            FogTexture = new Texture2D(fogResolution, fogResolution, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "MinimapFog" };
            ApplyFog();

            // attendre le NavMesh (construit à l'exécution par MedinaNavigationManager)
            var nav = AI.MedinaNavigationManager.Instance;
            if (nav != null) nav.EnsureBuilt();
            for (float t = 0; t < 15f && nav != null && !nav.IsReady; t += Time.unscaledDeltaTime) yield return null;
            var walk = BuildWalkMask();
            yield return RenderTopView(walk);
            Ready = true;
            BecameReady?.Invoke();
        }

        void OnDestroy()
        {
            SaveFog();
            if (MapTexture != null) MapTexture.Release();
            if (Instance == this) Instance = null;
        }

        void OnApplicationQuit() => SaveFog();

        // ================================================================== repère
        public Vector2 WorldToUV(Vector3 p) => new((p.x - worldMin.x) / worldSize, (p.z - worldMin.y) / worldSize);
        public Vector3 UVToWorld(Vector2 uv) => new(worldMin.x + uv.x * worldSize, 0f, worldMin.y + uv.y * worldSize);

        // ================================================================== génération du plan
        Texture2D BuildWalkMask()
        {
            int R = walkResolution;
            var px = new Color32[R * R];
            var tri = NavMesh.CalculateTriangulation();
            for (int k = 0; k + 2 < tri.indices.Length; k += 3)
            {
                Vector3 a = tri.vertices[tri.indices[k]], b = tri.vertices[tri.indices[k + 1]], c = tri.vertices[tri.indices[k + 2]];
                if ((a.y + b.y + c.y) / 3f > maxWalkHeight) continue; // toits et murs : exclus
                Vector2 A = WorldToUV(a) * R, B = WorldToUV(b) * R, C = WorldToUV(c) * R;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x)))), x1 = Mathf.Min(R - 1, Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x))));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y)))), y1 = Mathf.Min(R - 1, Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))));
                float area = Cross(B - A, C - A);
                if (Mathf.Abs(area) < 1e-6f) continue;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float w0 = Cross(B - p, C - p) / area, w1 = Cross(C - p, A - p) / area, w2 = 1 - w0 - w1;
                        if (w0 >= -0.02f && w1 >= -0.02f && w2 >= -0.02f) px[y * R + x] = new Color32(255, 255, 255, 255);
                    }
            }
            // le NavMesh est en retrait de la largeur d'un agent : on dilate d'un pixel, puis on adoucit
            var o = new Color32[R * R];
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    int s = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = Mathf.Clamp(x + dx, 0, R - 1), yy = Mathf.Clamp(y + dy, 0, R - 1);
                        s = Mathf.Max(s, px[yy * R + xx].r); n++;
                    }
                    o[y * R + x] = new Color32((byte)s, (byte)s, (byte)s, 255);
                }
            // cases praticables à la résolution du brouillard
            int F = fogResolution; _walkCells = new bool[F * F]; _walkCount = 0;
            for (int y = 0; y < R; y++) for (int x = 0; x < R; x++)
                if (px[y * R + x].r > 0) { int i = (y * F / R) * F + x * F / R; if (!_walkCells[i]) { _walkCells[i] = true; _walkCount++; } }
            var tex = new Texture2D(R, R, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "MinimapWalk" };
            tex.SetPixels32(o); tex.Apply();
            return tex;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        IEnumerator RenderTopView(Texture2D walk)
        {
            var scene = new RenderTexture(mapResolution, mapResolution, 24, RenderTextureFormat.ARGB32) { name = "MinimapScene" };
            // personnages, chat, effets : masqués le temps de la prise de vue
            var hidden = FindObjectsByType<Renderer>().Where(r => r.enabled &&
                (r.GetComponentInParent<PlayerProceduralAnimator>() != null || r.GetComponentInParent<HintGuideCat>() != null ||
                 r is ParticleSystemRenderer || r.gameObject.layer == 5)).ToList();
            foreach (var r in hidden) r.enabled = false;

            var go = new GameObject("~MinimapCamera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = worldSize / 2f;
            go.transform.SetPositionAndRotation(new Vector3(worldMin.x + worldSize / 2f, 90f, worldMin.y + worldSize / 2f), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f; cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = paper * 0.8f;
            cam.cullingMask = ~((1 << 2) | (1 << 5));
            cam.targetTexture = scene;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) { data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; }
            cam.enabled = true;
            yield return null;
            yield return new WaitForEndOfFrame();
            cam.enabled = false;
            Destroy(go);
            foreach (var r in hidden) if (r != null) r.enabled = true;

            MapTexture = new RenderTexture(mapResolution, mapResolution, 0, RenderTextureFormat.ARGB32) { name = "MinimapInk", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            if (inkMaterial != null)
            {
                inkMaterial.SetTexture("_Walk", walk);
                inkMaterial.SetColor("_Paper", paper); inkMaterial.SetColor("_Ink", ink);
                Graphics.Blit(scene, MapTexture, inkMaterial);
            }
            else Graphics.Blit(scene, MapTexture);
            scene.Release();
            Destroy(walk);
        }

        // ================================================================== brouillard
        void Update()
        {
            if (Player != null && _fog != null) Reveal(Player.position);
            _applyTimer -= Time.unscaledDeltaTime;
            if (_fogDirty && _applyTimer <= 0f) { ApplyFog(); _applyTimer = 0.1f; }
            _saveTimer -= Time.unscaledDeltaTime;
            if (_saveTimer <= 0f) { _saveTimer = 8f; SaveFog(); }
            _objectiveTimer -= Time.unscaledDeltaTime;
            if (_objectiveTimer <= 0f) { _objectiveTimer = 0.5f; _objective = ComputeObjective(); }
        }

        void Reveal(Vector3 world)
        {
            int R = fogResolution;
            Vector2 c = WorldToUV(world) * R;
            float r = revealRadius / worldSize * R;
            int x0 = Mathf.Max(0, (int)(c.x - r - 1)), x1 = Mathf.Min(R - 1, (int)(c.x + r + 1));
            int y0 = Mathf.Max(0, (int)(c.y - r - 1)), y1 = Mathf.Min(R - 1, (int)(c.y + r + 1));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    if (d > r) continue;
                    byte v = (byte)(255 * Mathf.Clamp01((r - d) / (r * 0.35f)));
                    int i = y * R + x;
                    if (v > _fog[i]) { _fog[i] = v; _fogDirty = true; }
                }
        }

        public bool IsRevealed(Vector3 world, float threshold = 0.5f)
        {
            if (_fog == null) return true;
            Vector2 uv = WorldToUV(world);
            int x = Mathf.Clamp((int)(uv.x * fogResolution), 0, fogResolution - 1), y = Mathf.Clamp((int)(uv.y * fogResolution), 0, fogResolution - 1);
            return _fog[y * fogResolution + x] >= threshold * 255;
        }

        /// <summary>Part des rues déjà explorées (0..1).</summary>
        public float ExploredRatio
        {
            get
            {
                if (_fog == null || _walkCells == null || _walkCount == 0) return 0f;
                int seen = 0;
                for (int i = 0; i < _fog.Length; i++) if (_walkCells[i] && _fog[i] > 128) seen++;
                return seen / (float)_walkCount;
            }
        }

        void ApplyFog()
        {
            _fogDirty = false;
            int n = fogResolution * fogResolution;
            var px = new Color32[n];
            byte pr = (byte)(paper.r * 255 * 0.92f), pg = (byte)(paper.g * 255 * 0.9f), pb = (byte)(paper.b * 255 * 0.86f);
            for (int i = 0; i < n; i++) px[i] = new Color32(pr, pg, pb, (byte)(240 - _fog[i] * 240 / 255));
            FogTexture.SetPixels32(px);
            FogTexture.Apply(false);
        }

        void LoadFog()
        {
            _fog = new byte[fogResolution * fogResolution];
            var rec = SaveSystem.Data.fog.Find(f => f.scene == sceneKey);
            if (rec == null || rec.size != fogResolution || string.IsNullOrEmpty(rec.mask)) return;
            try { var b = Convert.FromBase64String(rec.mask); if (b.Length == _fog.Length) _fog = b; }
            catch (FormatException) { /* brouillard illisible : on repart de zéro */ }
        }

        public void SaveFog()
        {
            if (_fog == null) return;
            var rec = SaveSystem.Data.fog.Find(f => f.scene == sceneKey);
            if (rec == null) { rec = new FogRecord { scene = sceneKey }; SaveSystem.Data.fog.Add(rec); }
            rec.size = fogResolution;
            rec.mask = Convert.ToBase64String(_fog);
            SaveSystem.Save();
        }

        // ================================================================== marqueur et objectif
        public void SetMarker(Vector3 world)
        {
            Marker = world; MarkerChanged?.Invoke(); _objectiveTimer = 0f;
            UIAudio.Play(UIAudio.Cue.Tick, 0.9f);
        }

        public void ClearMarker() { if (Marker == null) return; Marker = null; MarkerChanged?.Invoke(); _objectiveTimer = 0f; }

        /// <summary>Objectif actif : le marqueur posé, sinon le Bey (au départ), sinon le prochain défi, sinon l'appel de la Porte de la Mer.</summary>
        public Vector3? Objective => _objective;

        Vector3? ComputeObjective()
        {
            if (Marker.HasValue) return Marker;
            var cm = ChallengeManager.Instance;
            if (cm != null && cm.Active != null) return null;
            if (!SaveSystem.HasFlag(QuestGiver.IntroFlag)) { var q = FindAnyObjectByType<QuestGiver>(); return q != null ? q.InteractionPosition : null; }
            var next = cm != null ? cm.NextAvailable : null;
            var st = next != null ? ChallengeStation.For(next) : null;
            if (st != null) return st.InteractionPosition;
            var final = MinimapIcon.All.FirstOrDefault(i => i != null && i.finalObjective && i.isActiveAndEnabled);
            return cm != null && cm.AllFragmentsCollected && final != null ? final.TravelPosition : null;
        }

        /// <summary>Pour les tests : révèle tout le plan.</summary>
        internal void TestRevealAll() { for (int i = 0; i < _fog.Length; i++) _fog[i] = 255; _fogDirty = true; }
    }
}

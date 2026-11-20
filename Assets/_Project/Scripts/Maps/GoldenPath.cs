using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Chemin de pas dorés vers l'objectif actif (marqueur, prochain défi…) : des empreintes lumineuses posées au sol
    /// le long du chemin du NavMesh, en alternant pied gauche et pied droit, qui s'allument en vague du joueur vers l'objectif.
    /// Désactivable ([G], options) ; masqué pendant les écrans, les défis, et près du but.
    /// </summary>
    public class GoldenPath : MonoBehaviour
    {
        public Material footprintMaterial;
        public int maxSteps = 26;
        public float stepLength = 0.75f, stepSide = 0.14f, refresh = 0.8f;

        readonly List<Transform> _steps = new();
        readonly List<Vector3> _points = new();
        Mesh _quad;
        MaterialPropertyBlock _mpb;
        float _timer;
        NavMeshPath _path;

        void Awake()
        {
            _path = new NavMeshPath();
            _mpb = new MaterialPropertyBlock();
            _quad = new Mesh { name = "Footprint" };
            _quad.vertices = new[] { new Vector3(-0.13f, 0, -0.24f), new Vector3(0.13f, 0, -0.24f), new Vector3(-0.13f, 0, 0.24f), new Vector3(0.13f, 0, 0.24f) }; // un peu plus grand qu'un vrai pied : lisible sur les plans larges
            _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            _quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            _quad.RecalculateNormals();
            for (int i = 0; i < maxSteps; i++)
            {
                var go = new GameObject("GoldenStep_" + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _quad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = footprintMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                go.SetActive(false);
                _steps.Add(go.transform);
            }
        }

        public static bool Enabled
        {
            get => SaveSystem.Data.settings.goldenPath;
            set { SaveSystem.Data.settings.goldenPath = value; SaveSystem.Save(); }
        }

        void Update()
        {
            var input = InputReader.Instance;
            if (input != null && input.TogglePathPressed && !GameState.GameplayLocked)
            {
                Enabled = !Enabled;
                DialogueView.Instance?.Say("", Enabled ? "Chemin doré : affiché  [G]" : "Chemin doré : masqué  [G]", 2f);
            }
            var map = MinimapSystem.Instance;
            bool show = Enabled && map != null && map.Player != null && map.Objective.HasValue && !GameState.GameplayLocked;
            if (show && Vector3.Distance(Flat(map.Player.position), Flat(map.Objective.Value)) < 2.5f) show = false;
            if (!show) { Hide(); return; }

            _timer -= Time.deltaTime;
            if (_timer <= 0f) { _timer = refresh; Rebuild(map.Player.position, map.Objective.Value); }
            // vague lumineuse du joueur vers l'objectif
            float t = Time.time;
            for (int i = 0; i < _steps.Count; i++)
            {
                if (!_steps[i].gameObject.activeSelf) continue;
                float wave = 0.5f + 0.5f * Mathf.Sin(t * 3.2f - i * 0.45f);
                float fade = 1f - i / (float)_steps.Count;
                var r = _steps[i].GetComponent<MeshRenderer>();
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", new Color(1f, 0.72f + 0.12f * wave, 0.2f + 0.2f * wave, (0.55f + 0.4f * wave) * Mathf.Lerp(0.45f, 1f, fade)));
                r.SetPropertyBlock(_mpb);
            }
        }

        void Rebuild(Vector3 from, Vector3 to)
        {
            _points.Clear();
            if (NavMesh.SamplePosition(from, out var a, 1.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var b, 2.5f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, _path) && _path.corners.Length > 1)
                _points.AddRange(_path.corners);
            else { Hide(); return; }

            // empreintes à pas réguliers le long du chemin, en commençant un peu devant le joueur
            int n = 0; float carry = 1.0f; bool left = true;
            for (int k = 0; k < _points.Count - 1 && n < _steps.Count; k++)
            {
                Vector3 p0 = _points[k], p1 = _points[k + 1];
                float len = Vector3.Distance(p0, p1);
                Vector3 dir = (p1 - p0).normalized;
                if (new Vector2(dir.x, dir.z).sqrMagnitude < 1e-4f) { carry = Mathf.Max(0f, carry - len); continue; }
                float d = carry;
                for (; d < len && n < _steps.Count; d += stepLength)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * (left ? -stepSide : stepSide);
                    var s = _steps[n++];
                    Vector3 pos = p0 + dir * d + side;
                    pos.y = Ground(pos);
                    s.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)));
                    s.localScale = left ? new Vector3(-1, 1, 1) : Vector3.one;
                    s.gameObject.SetActive(true);
                    left = !left;
                }
                carry = d - len; // distance restant à parcourir avant le pas suivant, reportée sur le segment suivant
            }
            for (int i = n; i < _steps.Count; i++) _steps[i].gameObject.SetActive(false);
        }

        static float Ground(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var hit, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point.y + 0.015f : p.y + 0.02f;

        void Hide() { foreach (var s in _steps) if (s.gameObject.activeSelf) s.gameObject.SetActive(false); }
        public int VisibleSteps { get { int c = 0; foreach (var s in _steps) if (s.gameObject.activeSelf) c++; return c; } }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}

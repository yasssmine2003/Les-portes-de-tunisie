using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Dumps what is actually built in the open scene (hierarchy, doors, discoveries, camera zones, props, NavMesh)
    /// to Temp/scene_inspect.txt. Used to plan exploration routes from real content. Trigger command: "inspect".
    /// </summary>
    public static class SceneInspector
    {
        public static string Dump()
        {
            var sb = new StringBuilder();
            string P(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);

            sb.AppendLine("== Hierarchy (depth <= 4 under scene roots)");
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                Walk(root.transform, 0, sb, P);

            sb.AppendLine("\n== Prefab instance roots (doors, merchandise, shops)");
            foreach (var t in all)
            {
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                var src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                if (src == null) continue;
                if (src.name.StartsWith("P_Door") || src.name.Contains("Fountain") || src.name.Contains("Shop") || src.name.Contains("Stand") || src.name.Contains("Table"))
                    sb.AppendLine($"{src.name,-32} '{t.name}' pos {P(t.position)} fwd {P(t.forward)} parent {(t.parent ? t.parent.name : "-")}");
            }

            sb.AppendLine("\n== Interactables");
            foreach (var it in Object.FindObjectsByType<Interactable>())
                sb.AppendLine($"{it.name,-34} point {P(it.InteractionPosition)} prompt-anchor {P(it.PromptPosition)} range {it.range} '{it.promptText}'");

            sb.AppendLine("\n== Camera zones");
            foreach (var z in Object.FindObjectsByType<CameraZone>())
            {
                var b = z.GetComponent<BoxCollider>();
                sb.AppendLine($"{z.name,-34} centre {P(z.transform.TransformPoint(b.center))} size {P(b.size)} prio {z.priority} cam {(z.zoneCamera ? P(z.zoneCamera.transform.position) : "-")}");
            }

            sb.AppendLine("\n== Props with colliders (jars, pots, baskets...)");
            int props = 0;
            foreach (var c in Object.FindObjectsByType<CapsuleCollider>())
            {
                if (c.isTrigger) continue;
                props++;
                if (props <= 400) sb.AppendLine($"{c.name,-34} {P(c.bounds.center)} r {c.radius:0.00}");
            }
            sb.AppendLine($"total capsule props: {props}");

            var cols = Object.FindObjectsByType<Collider>();
            sb.AppendLine($"\n== Colliders: {cols.Length} ({cols.Count(c => c.isTrigger)} triggers), mesh colliders {cols.OfType<MeshCollider>().Count()}");
            var tri = NavMesh.CalculateTriangulation();
            sb.AppendLine($"== Baked NavMesh in scene: {tri.vertices.Length} vertices");
            sb.AppendLine($"== NavMesh agent types: {NavMesh.GetSettingsCount()}, agent 0 radius {NavMesh.GetSettingsByIndex(0).agentRadius} climb {NavMesh.GetSettingsByIndex(0).agentClimb}");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "scene_inspect.txt"));
            File.WriteAllText(path, sb.ToString());
            return $"inspection written to {path}";
        }

        static void Walk(Transform t, int depth, StringBuilder sb, System.Func<Vector3, string> P)
        {
            if (depth > 4) return;
            int kids = t.childCount;
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name}  {P(t.position)}{(kids > 0 ? $"  [{kids}]" : "")}");
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) return;
            if (kids > 40 && depth >= 2) return;
            foreach (Transform c in t) Walk(c, depth + 1, sb, P);
        }
    }
}

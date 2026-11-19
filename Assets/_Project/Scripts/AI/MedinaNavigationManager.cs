using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PortesDeTunisie.AI
{
    /// <summary>
    /// Builds a NavMesh at runtime from the physics colliders of the scene (the same geometry the CharacterController
    /// collides with), so it always matches the procedurally generated Medina without a baked asset to keep in sync.
    /// Trigger volumes (camera zones) and the player are left out. The NavMesh is only used for path planning:
    /// the Bey is still moved by his PlayerMotor and CharacterController.
    /// </summary>
    public class MedinaNavigationManager : MonoBehaviour
    {
        public static MedinaNavigationManager Instance { get; private set; }

        [Header("Agent (matches the Bey's CharacterController: radius 0.28, height 1.76, step 0.32)")]
        [Tooltip("Clearance kept from walls and props. Slightly larger than the capsule so paths never graze facades.")]
        public float agentRadius = 0.34f;
        public float agentHeight = 1.8f;
        public float agentClimb = 0.3f;
        public float agentSlope = 40f;
        [Tooltip("Voxel size: fine enough for the 1.2 m wide gateways and the gaps between merchandise.")]
        public float voxelSize = 0.07f;
        [Tooltip("Layers baked (Ignore Raycast, used by camera zones, is excluded).")]
        public LayerMask layers = ~(1 << 2);
        [Tooltip("Area baked around the scene colliders (clamped).")]
        public float boundsPadding = 2f;

        public bool IsReady { get; private set; }
        public bool IsBuilding { get; private set; }
        public float BuildSeconds { get; private set; }
        public string BuildInfo { get; private set; } = "";

        NavMeshDataInstance _instance;
        NavMeshData _data;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_instance.valid) _instance.Remove();
        }

        /// <summary>Starts the asynchronous bake (no-op when already built or building).</summary>
        public void EnsureBuilt()
        {
            if (IsReady || IsBuilding) return;
            StartCoroutine(Build());
        }

        IEnumerator Build()
        {
            IsBuilding = true;
            float t0 = Time.realtimeSinceStartup;
            var player = FindAnyObjectByType<PlayerMotor>();

            // bounds: every solid collider of the scene
            var bounds = new Bounds(Vector3.zero, Vector3.zero); bool any = false;
            foreach (var c in FindObjectsByType<Collider>())
            {
                if (c.isTrigger || !c.enabled || (layers.value & (1 << c.gameObject.layer)) == 0) continue;
                if (player != null && c.transform.IsChildOf(player.transform)) continue;
                if (!any) { bounds = c.bounds; any = true; } else bounds.Encapsulate(c.bounds);
            }
            bounds.Expand(boundsPadding);
            // the walkable world is low: limit height so roofs and minaret tops do not cost voxels for nothing
            var size = bounds.size; size.y = Mathf.Min(size.y, 30f);
            var center = bounds.center; center.y = bounds.min.y + size.y * 0.5f;
            bounds = new Bounds(center, size);

            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, layers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            int removed = sources.RemoveAll(s =>
                s.component is Collider col && (col.isTrigger || (player != null && col.transform.IsChildOf(player.transform))));

            var settings = NavMesh.CreateSettings();
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentClimb = agentClimb;
            settings.agentSlope = agentSlope;
            settings.overrideVoxelSize = true;
            settings.voxelSize = voxelSize;
            settings.overrideTileSize = true;
            settings.tileSize = 128;
            settings.minRegionArea = 1f;   // drops tiny islands on top of walls and furniture

            _data = new NavMeshData(settings.agentTypeID);
            _instance = NavMesh.AddNavMeshData(_data);
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(_data, settings, sources, bounds);
            while (!op.isDone) yield return null;

            BuildSeconds = Time.realtimeSinceStartup - t0;
            var tri = NavMesh.CalculateTriangulation();
            BuildInfo = $"NavMesh built at runtime in {BuildSeconds:0.0} s from {sources.Count} colliders ({removed} triggers/player excluded), " +
                        $"{tri.indices.Length / 3} triangles, bounds {bounds.size.x:0}x{bounds.size.z:0} m, agent radius {agentRadius} m, voxel {voxelSize} m";
            Debug.Log("[Exploration] " + BuildInfo);
            IsBuilding = false;
            IsReady = true;
        }

        /// <summary>Closest point on the NavMesh (prefers points at the same height: floors, not roofs).</summary>
        public bool Snap(Vector3 p, out Vector3 result, float maxDistance = 1.5f)
        {
            if (NavMesh.SamplePosition(p, out var hit, maxDistance, NavMesh.AllAreas)) { result = hit.position; return true; }
            result = p; return false;
        }

        /// <summary>Path from a to b. Returns false when no path exists; <paramref name="complete"/> is false for partial paths.</summary>
        public bool PathTo(Vector3 from, Vector3 to, List<Vector3> corners, out bool complete, out float length)
        {
            corners.Clear(); complete = false; length = 0;
            if (!IsReady) return false;
            if (!Snap(from, out var a, 2f) || !Snap(to, out var b, 2f)) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid) return false;
            corners.AddRange(path.corners);
            complete = path.status == NavMeshPathStatus.PathComplete;
            for (int i = 1; i < corners.Count; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return corners.Count > 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;
    }
}

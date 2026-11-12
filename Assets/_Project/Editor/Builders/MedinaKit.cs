using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>Street geometry shared by all builders. Street runs along +Z.</summary>
    public static class MedinaLayout
    {
        public const float MonumentalDoorWidth = 2.8f;
        public const float MonumentalDoorSpring = 3.5f;
        public const float HouseDoorWidth = 1.3f;
        public const float HouseDoorSpring = 2.05f;

        public const float StreetStart = -10f;
        public const float SoukStart = 8f, SabatZ0 = 17.2f, SabatZ1 = 19.5f, SoukEnd = 30f;
        public const float PlacetteStart = 32f, PlacetteEnd = 47f, PlacetteHalfWidth = 4.5f;
        public const float CanopyHeight = 4.3f;

        /// <summary>Gentle S-free bend of the street centreline (0 at both ends, max 1.2 m).</summary>
        public static float CentreX(float z)
        {
            if (z <= 0 || z >= SoukEnd) return 0f;
            float s = Mathf.Sin(Mathf.PI * z / SoukEnd);
            return 1.2f * s * s;
        }

        public static float HalfWidth(float z)
        {
            if (z >= PlacetteStart) return PlacetteHalfWidth;
            if (z < 0) return 2.0f;
            if (z < 5f) return 1.75f;     // vaulted entrance passage
            return 2.1f;
        }

        public static Vector3 Centre(float z) => new Vector3(CentreX(z), 0, z);

        public static Vector3 Tangent(float z)
        {
            float dx = CentreX(z + 0.05f) - CentreX(z - 0.05f);
            return new Vector3(dx, 0, 0.1f).normalized;
        }

        public static Vector3 Right(float z) { var t = Tangent(z); return new Vector3(t.z, 0, -t.x); }

        /// <summary>Frame of a facade module: positioned on the street edge, local +Z pointing into the building,
        /// so the decorated front is the local -Z side facing the street.</summary>
        public static Pose FacadePose(int side, float z0, float z1)
        {
            float zc = (z0 + z1) * 0.5f;
            Vector3 inward = Right(zc) * side;
            Vector3 pos = Centre(zc) + inward * HalfWidth(zc);
            return new Pose(pos, Quaternion.LookRotation(inward, Vector3.up));
        }
    }

    /// <summary>Small helpers to compose objects from meshes and materials.</summary>
    public static class MedinaKit
    {
        static Mesh _cube, _cyl, _sphere;
        public static Mesh CubeMesh => _cube ??= Builtin(PrimitiveType.Cube);
        public static Mesh CylinderMesh => _cyl ??= Builtin(PrimitiveType.Cylinder);
        public static Mesh SphereMesh => _sphere ??= Builtin(PrimitiveType.Sphere);

        static Mesh Builtin(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(go);
            return m;
        }

        public static void ResetCaches() { _cube = _cyl = _sphere = null; }

        public static GameObject Group(string name, Transform parent, Vector3 localPos = default, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            return go;
        }

        public static GameObject Mesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3? euler = null, Vector3? scale = null, bool collider = false, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>Box with metre-based UVs (tiling textures keep a constant scale). Optional box collider.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 size, Material mat, Vector3 pos, Vector3? euler = null, bool collider = false)
        {
            var go = Mesh(name, parent, MedinaMeshes.TiledBox(size), mat, pos, euler);
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = size; }
            return go;
        }

        /// <summary>Unit primitive scaled (UVs stretch: for small props only).</summary>
        public static GameObject Cube(string name, Transform parent, Vector3 size, Material mat, Vector3 pos, Vector3? euler = null) =>
            Mesh(name, parent, CubeMesh, mat, pos, euler, size);

        public static GameObject Cylinder(string name, Transform parent, float radius, float height, Material mat, Vector3 pos, Vector3? euler = null) =>
            Mesh(name, parent, CylinderMesh, mat, pos, euler, new Vector3(radius * 2, height * 0.5f, radius * 2));

        public static GameObject Sphere(string name, Transform parent, float radius, Material mat, Vector3 pos, Vector3? scale = null) =>
            Mesh(name, parent, SphereMesh, mat, pos, null, (scale ?? Vector3.one) * radius * 2);

        public static Light PointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range, bool shadows = false)
        {
            var go = Group(name, parent, pos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        /// <summary>Merges all child renderers of root into one mesh per material (saved as assets).
        /// Keeps lights and other non-mesh children.</summary>
        public static void CombineByMaterial(GameObject root, string key)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>().Where(f => f.gameObject != root && f.GetComponent<Light>() == null).ToList();
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var worldToRoot = root.transform.worldToLocalMatrix;
            foreach (var f in filters)
            {
                var mr = f.GetComponent<MeshRenderer>();
                if (mr == null || f.sharedMesh == null) continue;
                if (!groups.TryGetValue(mr.sharedMaterial, out var list)) groups[mr.sharedMaterial] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = f.sharedMesh, transform = worldToRoot * f.transform.localToWorldMatrix });
            }
            foreach (var f in filters) UnityEngine.Object.DestroyImmediate(f.gameObject);
            int i = 0;
            foreach (var kv in groups)
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                var saved = MedinaMeshes.SaveMesh($"{key}_{i++}", m);
                Mesh($"{kv.Key.name}", root.transform, saved, kv.Key, Vector3.zero);
            }
        }

        /// <summary>Remove empty children left over after combining.</summary>
        public static void PruneEmpty(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i);
                PruneEmpty(c);
                if (c.childCount == 0 && c.GetComponents<Component>().Length == 1) UnityEngine.Object.DestroyImmediate(c.gameObject);
            }
        }
    }

    /// <summary>Builds reusable prefabs once per run and instantiates them.</summary>
    public static class PrefabFactory
    {
        public const string Folder = "Assets/_Project/Prefabs";
        static readonly Dictionary<string, GameObject> Cache = new();
        public static void ClearCache() => Cache.Clear();

        public static GameObject Get(string subfolder, string name, Func<GameObject> build)
        {
            string key = subfolder + "/" + name;
            if (Cache.TryGetValue(key, out var p) && p != null) return p;
            string folder = $"{Folder}/{subfolder}";
            MedinaAssetUtil.EnsureFolder(folder);
            var go = build();
            go.name = name;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{folder}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            Cache[key] = prefab;
            return prefab;
        }

        public static GameObject Place(GameObject prefab, Transform parent, Vector3 localPos, Vector3? euler = null, float scale = 1f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }
    }
}

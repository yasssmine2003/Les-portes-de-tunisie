using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Accumulates convex polygons, prisms, bevelled blocks and instanced meshes into one multi-material mesh.
    /// Orientation is derived from an "outward" hint so normals are always correct; UVs are planar in metres
    /// (dominant axis projection) so tiling materials keep a constant texel density across pieces.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> _v = new();
        readonly List<Vector3> _n = new();
        readonly List<Vector2> _uv = new();
        readonly List<List<int>> _sub = new();
        public Vector2 UvOffset;

        public MeshBuilder(int subMeshes = 1) { for (int i = 0; i < subMeshes; i++) _sub.Add(new List<int>()); }
        public int VertexCount => _v.Count;

        static Vector2 Planar(Vector3 p, Vector3 n)
        {
            Vector3 a = new(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (a.x >= a.y && a.x >= a.z) return new Vector2(n.x > 0 ? -p.z : p.z, p.y);
            if (a.y >= a.z) return new Vector2(p.x, p.z);
            return new Vector2(n.z > 0 ? -p.x : p.x, p.y);
        }

        /// <summary>Convex polygon (fan from first vertex). outward = any vector pointing to the visible side.</summary>
        public void Poly(int sub, IList<Vector3> pts, Vector3 outward, IList<Vector2> uvs = null)
        {
            if (pts.Count < 3) return;
            Vector3 n = Vector3.zero;
            for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; n += new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)); }
            // Newell normal matches cross(b-a, c-a) of the fan, which Unity treats as the front side
            bool flip = Vector3.Dot(n, outward) < 0;
            Vector3 nn = outward.normalized;
            int s = _v.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                _v.Add(pts[i]); _n.Add(nn);
                _uv.Add(uvs != null ? uvs[i] : Planar(pts[i], nn) + UvOffset);
            }
            for (int i = 1; i < pts.Count - 1; i++)
            {
                if (!flip) { _sub[sub].Add(s); _sub[sub].Add(s + i); _sub[sub].Add(s + i + 1); }
                else { _sub[sub].Add(s); _sub[sub].Add(s + i + 1); _sub[sub].Add(s + i); }
            }
        }

        /// <summary>Star-shaped polygon fanned from an explicit centre (e.g. wall spandrels around an arch).</summary>
        public void Fan(int sub, Vector3 centre, IList<Vector3> ring, Vector3 outward, bool closed = true)
        {
            int n = ring.Count;
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                var a = ring[i]; var b = ring[(i + 1) % n];
                if (Vector3.Cross(a - centre, b - centre).sqrMagnitude < 1e-10f) continue;
                Poly(sub, new[] { centre, a, b }, outward);
            }
        }

        /// <summary>Extrude a convex (or centroid-star-shaped) 2D outline in the XY plane from z0 (front, facing -Z) to z1.</summary>
        public void Prism(int sub, IList<Vector2> outline, float z0, float z1, Matrix4x4 m, bool front = true, bool back = false, bool sides = true, Vector2? centre = null)
        {
            Vector2 c = Vector2.zero; foreach (var p in outline) c += p; c /= outline.Count;
            if (centre.HasValue) c = centre.Value;
            Vector3 P(Vector2 p, float z) => m.MultiplyPoint3x4(new Vector3(p.x, p.y, z));
            Vector3 D(Vector3 d) => m.MultiplyVector(d);
            if (front)
            {
                var ring = new List<Vector3>(); foreach (var p in outline) ring.Add(P(p, z0));
                Fan(sub, P(c, z0), ring, D(Vector3.back));
            }
            if (back)
            {
                var ring = new List<Vector3>(); foreach (var p in outline) ring.Add(P(p, z1));
                Fan(sub, P(c, z1), ring, D(Vector3.forward));
            }
            if (!sides) return;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                Vector2 mid = (a + b) * 0.5f; Vector2 e = b - a;
                Vector2 nrm = new Vector2(e.y, -e.x);
                if (Vector2.Dot(nrm, mid - c) < 0) nrm = -nrm;
                Poly(sub, new[] { P(a, z0), P(b, z0), P(b, z1), P(a, z1) }, D(new Vector3(nrm.x, nrm.y, 0)));
            }
        }

        /// <summary>Box with chamfered edges (catches highlights like real cut stone / planed wood).</summary>
        public void BevelBox(int sub, Vector3 centre, Vector3 size, float bevel, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            float c = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            Vector3 W(Vector3 p) => centre + rot * p;
            Vector3 V(int axis, int sx, int sy, int sz)
            {
                var p = new Vector3(sx * (h.x - (axis == 0 ? 0 : c)), sy * (h.y - (axis == 1 ? 0 : c)), sz * (h.z - (axis == 2 ? 0 : c)));
                return W(p);
            }
            int[] sg = { -1, 1 };
            // faces
            for (int axis = 0; axis < 3; axis++)
                foreach (int s in sg)
                {
                    var pts = new List<Vector3>();
                    int[,] ring = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
                    for (int k = 0; k < 4; k++)
                    {
                        int a = ring[k, 0], b = ring[k, 1];
                        pts.Add(axis == 0 ? V(0, s, a, b) : axis == 1 ? V(1, a, s, b) : V(2, a, b, s));
                    }
                    var o = Vector3.zero; o[axis] = s;
                    Poly(sub, pts, rot * o);
                }
            if (c <= 0.0001f) return;
            // edge chamfers: edge along `axis`, between faces of the other two axes
            for (int axis = 0; axis < 3; axis++)
            {
                int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                foreach (int s1 in sg) foreach (int s2 in sg)
                {
                    Vector3 Corner(int sAxis, int faceAxis)
                    {
                        int[] sv = new int[3]; sv[axis] = sAxis; sv[a1] = s1; sv[a2] = s2;
                        return V(faceAxis, sv[0], sv[1], sv[2]);
                    }
                    var pts = new[] { Corner(-1, a1), Corner(1, a1), Corner(1, a2), Corner(-1, a2) };
                    var o = Vector3.zero; o[a1] = s1; o[a2] = s2;
                    Poly(sub, pts, rot * o);
                }
            }
            // corner triangles
            foreach (int sx in sg) foreach (int sy in sg) foreach (int sz in sg)
                Poly(sub, new[] { V(0, sx, sy, sz), V(1, sx, sy, sz), V(2, sx, sy, sz) }, rot * new Vector3(sx, sy, sz));
        }

        /// <summary>Adds an existing mesh (e.g. a lathe-turned stud) transformed by m.</summary>
        public void AddMesh(int sub, Mesh mesh, Matrix4x4 m)
        {
            var mv = mesh.vertices; var mn = mesh.normals; var muv = mesh.uv; var mt = mesh.triangles;
            int s = _v.Count;
            var nm = m.inverse.transpose;
            for (int i = 0; i < mv.Length; i++)
            {
                _v.Add(m.MultiplyPoint3x4(mv[i]));
                _n.Add(nm.MultiplyVector(mn[i]).normalized);
                _uv.Add(muv.Length > 0 ? muv[i] : Vector2.zero);
            }
            foreach (var t in mt) _sub[sub].Add(s + t);
        }

        public Mesh ToMesh(string key)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv);
            m.subMeshCount = _sub.Count;
            for (int i = 0; i < _sub.Count; i++) m.SetTriangles(_sub[i], i);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return MedinaMeshes.SaveMesh(key, m);
        }

        /// <summary>Creates a GameObject rendering this builder's mesh with one material per sub-mesh.</summary>
        public GameObject ToObject(string name, Transform parent, string key, Material[] mats, bool meshCollider = false)
        {
            var mesh = ToMesh(key);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            if (meshCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, UnityEditor.StaticEditorFlags.ContributeGI | UnityEditor.StaticEditorFlags.OccluderStatic | UnityEditor.StaticEditorFlags.OccludeeStatic | UnityEditor.StaticEditorFlags.ReflectionProbeStatic | UnityEditor.StaticEditorFlags.BatchingStatic);
            return go;
        }
    }
}

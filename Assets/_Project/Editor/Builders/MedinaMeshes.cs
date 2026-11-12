using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Procedural mesh generators used by the Medina builders (arches, lathe-turned objects,
    /// vaults, tori...). Every mesh is cached as an asset so scenes and prefabs reference it.
    /// </summary>
    public static class MedinaMeshes
    {
        public const string MeshFolder = "Assets/_Project/Art/Models/Generated";
        static readonly Dictionary<string, Mesh> Cache = new();

        public static void ClearCache() => Cache.Clear();

        static Mesh Store(string key, Mesh mesh)
        {
            MedinaAssetUtil.EnsureFolder(MeshFolder);
            string path = $"{MeshFolder}/{key}.asset";
            mesh.name = key;
            mesh.RecalculateBounds();
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(existing);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>Stores an externally built mesh (e.g. combined meshes) as a cached asset.</summary>
        public static Mesh SaveMesh(string key, Mesh mesh) { Cache.Remove(key); return Store(key, mesh); }

        static bool TryGet(string key, out Mesh m) => Cache.TryGetValue(key, out m) && m != null;

        // ------------------------------------------------------------------ 2D outlines

        /// <summary>Outline of a door/window opening: rectangle topped by an arch.
        /// horseshoe=0 gives a semicircle, >0 extends the arch below the spring line (Tunisian horseshoe arch).
        /// Points are counter-clockwise, origin at bottom centre.</summary>
        public static List<Vector2> ArchOutline(float width, float springHeight, float horseshoe = 0f, int segments = 24)
        {
            var pts = new List<Vector2>();
            float r = width * 0.5f;
            // horseshoe: circle centre above spring line, radius larger than half width
            float extra = Mathf.Clamp(horseshoe, 0f, 0.6f);
            float R = r / Mathf.Cos(Mathf.Asin(Mathf.Clamp01(extra)) );
            float cy = springHeight + Mathf.Sqrt(Mathf.Max(0f, R * R - r * r));
            if (extra <= 0.001f) { R = r; cy = springHeight; }
            float startA = Mathf.Atan2(springHeight - cy, r); // angle at right jamb top
            float endA = Mathf.PI - startA;

            pts.Add(new Vector2(-r, 0));
            pts.Add(new Vector2(r, 0));
            pts.Add(new Vector2(r, springHeight));
            for (int i = 1; i < segments; i++)
            {
                float a = Mathf.Lerp(startA, endA, i / (float)segments);
                pts.Add(new Vector2(Mathf.Cos(a) * R, cy + Mathf.Sin(a) * R));
            }
            pts.Add(new Vector2(-r, springHeight));
            return pts;
        }

        public static float ArchTop(float width, float springHeight, float horseshoe)
        {
            var o = ArchOutline(width, springHeight, horseshoe);
            float m = 0; foreach (var p in o) m = Mathf.Max(m, p.y); return m;
        }

        /// <summary>Flat extruded panel from a star-shaped outline (fan triangulated from centroid).
        /// UVs span 0..1 over the outline bounds on the front face (+Z faces -Z viewer convention: front is -Z).</summary>
        public static Mesh ExtrudedPanel(string key, List<Vector2> outline, float depth, Vector2? fanCentre = null, bool metreUVs = false)
        {
            if (TryGet(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            Vector2 min = outline[0], max = outline[0], c = Vector2.zero;
            foreach (var p in outline) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); c += p; }
            c /= outline.Count; c.y = (min.y + max.y) * 0.45f;
            if (fanCentre.HasValue) c = fanCentre.Value;
            Vector2 size = max - min;
            if (metreUVs) { min = Vector2.zero; size = Vector2.one; }
            float hz = depth * 0.5f;
            // front (-Z) and back (+Z)
            for (int face = 0; face < 2; face++)
            {
                float z = face == 0 ? -hz : hz;
                int start = verts.Count;
                verts.Add(new Vector3(c.x, c.y, z)); uvs.Add(new Vector2((c.x - min.x) / size.x, (c.y - min.y) / size.y));
                foreach (var p in outline) { verts.Add(new Vector3(p.x, p.y, z)); uvs.Add(new Vector2((p.x - min.x) / size.x, (p.y - min.y) / size.y)); }
                int n = outline.Count;
                for (int i = 0; i < n; i++)
                {
                    int a = start + 1 + i, b = start + 1 + (i + 1) % n;
                    if (face == 0) { tris.Add(start); tris.Add(b); tris.Add(a); }
                    else { tris.Add(start); tris.Add(a); tris.Add(b); }
                }
            }
            // sides
            float perim = 0;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 p0 = outline[i], p1 = outline[(i + 1) % outline.Count];
                int s = verts.Count;
                float l = Vector2.Distance(p0, p1);
                verts.Add(new Vector3(p0.x, p0.y, -hz)); verts.Add(new Vector3(p1.x, p1.y, -hz));
                verts.Add(new Vector3(p1.x, p1.y, hz)); verts.Add(new Vector3(p0.x, p0.y, hz));
                uvs.Add(new Vector2(perim, 0)); uvs.Add(new Vector2(perim + l, 0)); uvs.Add(new Vector2(perim + l, depth)); uvs.Add(new Vector2(perim, depth));
                perim += l;
                tris.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            }
            return Store(key, Build(verts, uvs, tris, true));
        }

        /// <summary>Band that follows an arch outline (the jambs + curved part): a stone frame around an opening.
        /// The band is built outward from the opening outline with given thickness, extruded in Z.</summary>
        public static Mesh ArchFrame(string key, float width, float springHeight, float horseshoe, float thickness, float depth, int segments = 24, int voussoirs = 0)
        {
            if (TryGet(key, out var cached)) return cached;
            // inner path: left bottom -> up -> arch -> down right
            var inner = ArchOutline(width, springHeight, horseshoe, segments);
            // reorder: start at left bottom going up: indices [0]=(-r,0) [1]=(r,0) [2]=(r,spring) ... [last]=(-r,spring)
            var path = new List<Vector2> { inner[0], inner[inner.Count - 1] };
            for (int i = inner.Count - 2; i >= 2; i--) path.Add(inner[i]);
            path.Add(inner[1]);
            // compute arch centre for radial offset
            float r = width * 0.5f;
            Vector2 centre = new Vector2(0, springHeight);
            if (horseshoe > 0.001f)
            {
                float R = r / Mathf.Cos(Mathf.Asin(Mathf.Clamp01(horseshoe)));
                centre.y = springHeight + Mathf.Sqrt(Mathf.Max(0f, R * R - r * r));
            }
            var outer = new List<Vector2>();
            foreach (var p in path)
            {
                Vector2 o;
                if (p.y <= springHeight + 0.0001f && Mathf.Abs(Mathf.Abs(p.x) - r) < 0.001f)
                    o = new Vector2(p.x + Mathf.Sign(p.x) * thickness, p.y);
                else
                    o = p + (p - centre).normalized * thickness;
                outer.Add(o);
            }
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>(); var cols = new List<Color>();
            float hz = depth * 0.5f;
            float len = 0;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 a0 = path[i], a1 = path[i + 1], b0 = outer[i], b1 = outer[i + 1];
                float l = Vector2.Distance(a0, a1);
                // voussoir striping via vertex color (used as tint switch in uv2-less way: we split uv.x into 0/0.5 halves)
                float stripe = 0f;
                if (voussoirs > 0 && a0.y > springHeight - 0.01f && a1.y > springHeight - 0.01f)
                    stripe = (Mathf.FloorToInt((i - 1) / Mathf.Max(1f, (segments / (float)voussoirs))) % 2 == 0) ? 0f : 0.5f;
                // front face quad
                int s = verts.Count;
                verts.Add(new Vector3(a0.x, a0.y, -hz)); verts.Add(new Vector3(a1.x, a1.y, -hz));
                verts.Add(new Vector3(b1.x, b1.y, -hz)); verts.Add(new Vector3(b0.x, b0.y, -hz));
                uvs.Add(new Vector2(stripe + 0.0f, len)); uvs.Add(new Vector2(stripe + 0.0f, len + l));
                uvs.Add(new Vector2(stripe + 0.45f, len + l)); uvs.Add(new Vector2(stripe + 0.45f, len));
                tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
                // inner soffit
                s = verts.Count;
                verts.Add(new Vector3(a0.x, a0.y, -hz)); verts.Add(new Vector3(a1.x, a1.y, -hz));
                verts.Add(new Vector3(a1.x, a1.y, hz)); verts.Add(new Vector3(a0.x, a0.y, hz));
                uvs.Add(new Vector2(stripe, len)); uvs.Add(new Vector2(stripe, len + l)); uvs.Add(new Vector2(stripe + 0.45f, len + l)); uvs.Add(new Vector2(stripe + 0.45f, len));
                tris.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
                // outer edge
                s = verts.Count;
                verts.Add(new Vector3(b0.x, b0.y, -hz)); verts.Add(new Vector3(b1.x, b1.y, -hz));
                verts.Add(new Vector3(b1.x, b1.y, hz)); verts.Add(new Vector3(b0.x, b0.y, hz));
                uvs.Add(new Vector2(stripe, len)); uvs.Add(new Vector2(stripe, len + l)); uvs.Add(new Vector2(stripe + 0.45f, len + l)); uvs.Add(new Vector2(stripe + 0.45f, len));
                tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
                len += l;
            }
            return Store(key, Build(verts, uvs, tris, true));
        }

        /// <summary>Surface of revolution around Y. profile: (radius, height) pairs bottom to top.</summary>
        public static Mesh Lathe(string key, Vector2[] profile, int sides = 24, bool capBottom = true, bool capTop = false)
        {
            if (TryGet(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float total = 0; var acc = new float[profile.Length];
            for (int i = 1; i < profile.Length; i++) { total += Vector2.Distance(profile[i], profile[i - 1]); acc[i] = total; }
            for (int i = 0; i < profile.Length; i++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[i].x, profile[i].y, Mathf.Sin(a) * profile[i].x));
                    uvs.Add(new Vector2(s / (float)sides, total > 0 ? acc[i] / total : 0));
                }
            int row = sides + 1;
            for (int i = 0; i < profile.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * row + s, b = a + 1, c = a + row, d = c + 1;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            void Cap(int idx, bool up)
            {
                if (profile[idx].x < 0.0001f) return;
                int centre = verts.Count;
                verts.Add(new Vector3(0, profile[idx].y, 0)); uvs.Add(new Vector2(0.5f, 0.5f));
                int start = verts.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[idx].x, profile[idx].y, Mathf.Sin(a) * profile[idx].x));
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                }
                for (int s = 0; s < sides; s++)
                    if (up) tris.AddRange(new[] { centre, start + s + 1, start + s });
                    else tris.AddRange(new[] { centre, start + s, start + s + 1 });
            }
            if (capBottom) Cap(0, false);
            if (capTop) Cap(profile.Length - 1, true);
            return Store(key, Build(verts, uvs, tris, false));
        }

        public static Mesh Torus(string key, float radius, float tube, int seg = 24, int tubeSeg = 10)
        {
            if (TryGet(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg * Mathf.PI * 2;
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float v = j / (float)tubeSeg * Mathf.PI * 2;
                    float cr = radius + Mathf.Cos(v) * tube;
                    verts.Add(new Vector3(Mathf.Cos(u) * cr, Mathf.Sin(u) * cr, Mathf.Sin(v) * tube));
                    uvs.Add(new Vector2(i / (float)seg, j / (float)tubeSeg));
                }
            }
            int row = tubeSeg + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < tubeSeg; j++)
                {
                    int a = i * row + j, b = a + row, c = a + 1, d = b + 1;
                    tris.AddRange(new[] { a, b, c, b, d, c });
                }
            return Store(key, Build(verts, uvs, tris, false));
        }

        /// <summary>Inside of a barrel vault (half cylinder) spanning X=width, running along Z=length. Faces inward/down.</summary>
        public static Mesh BarrelVault(string key, float width, float length, int seg = 20)
        {
            if (TryGet(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float r = width * 0.5f;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
                verts.Add(p); verts.Add(p + Vector3.forward * length);
                float u = a * r;
                uvs.Add(new Vector2(u, 0)); uvs.Add(new Vector2(u, length));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2;
                tris.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }
            return Store(key, Build(verts, uvs, tris, false));
        }

        /// <summary>Unit cube whose UVs are in world-ish units (scaled per call) so tiling textures stay consistent.</summary>
        public static Mesh TiledBox(Vector3 size, float uvScale = 1f)
        {
            string key = $"box_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}_{uvScale:0.##}".Replace(',', '.');
            if (TryGet(key, out var cached)) return cached;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            Vector3 h = size * 0.5f;
            void Face(Vector3 n, Vector3 u, Vector3 v, float su, float sv)
            {
                int s = verts.Count;
                Vector3 c = Vector3.Scale(n, h);
                Vector3 uu = u * (Vector3.Dot(u, size) * 0.5f), vv = v * (Vector3.Dot(v, size) * 0.5f);
                uu = u * Mathf.Abs(Vector3.Dot(u, h)); vv = v * Mathf.Abs(Vector3.Dot(v, h));
                verts.Add(c - uu - vv); verts.Add(c + uu - vv); verts.Add(c + uu + vv); verts.Add(c - uu + vv);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(su * uvScale, 0)); uvs.Add(new Vector2(su * uvScale, sv * uvScale)); uvs.Add(new Vector2(0, sv * uvScale));
                tris.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            Face(Vector3.forward, Vector3.left, Vector3.up, size.x, size.y);
            Face(Vector3.back, Vector3.right, Vector3.up, size.x, size.y);
            Face(Vector3.right, Vector3.forward, Vector3.up, size.z, size.y);
            Face(Vector3.left, Vector3.back, Vector3.up, size.z, size.y);
            Face(Vector3.up, Vector3.right, Vector3.forward, size.x, size.z);
            Face(Vector3.down, Vector3.right, Vector3.back, size.x, size.z);
            return Store(key, Build(verts, uvs, tris, true));
        }

        /// <summary>Ground ribbon following a path (centreline points with half widths). UVs in metres.</summary>
        public static Mesh GroundRibbon(string key, IList<Vector3> centre, IList<float> halfWidth, IList<Vector3> rightDir)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float dist = 0;
            for (int i = 0; i < centre.Count; i++)
            {
                if (i > 0) dist += Vector3.Distance(centre[i], centre[i - 1]);
                Vector3 l = centre[i] - rightDir[i] * halfWidth[i], r = centre[i] + rightDir[i] * halfWidth[i];
                verts.Add(l); verts.Add(r);
                uvs.Add(new Vector2(l.x, l.z)); uvs.Add(new Vector2(r.x, r.z));
            }
            for (int i = 0; i < centre.Count - 1; i++)
            {
                int a = i * 2;
                tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            Cache.Remove(key);
            return Store(key, Build(verts, uvs, tris, false));
        }

        public static Mesh Quad(string key, float w, float h, bool doubleSided = false)
        {
            if (TryGet(key, out var cached)) return cached;
            var verts = new List<Vector3> { new(-w / 2, 0, 0), new(w / 2, 0, 0), new(w / 2, h, 0), new(-w / 2, h, 0) };
            var uvs = new List<Vector2> { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
            var tris = new List<int> { 0, 2, 1, 0, 3, 2 };
            if (doubleSided)
            {
                for (int i = 0; i < 4; i++) { verts.Add(verts[i]); uvs.Add(uvs[i]); }
                tris.AddRange(new[] { 4, 5, 6, 4, 6, 7 });
            }
            return Store(key, Build(verts, uvs, tris, false));
        }

        static Mesh Build(List<Vector3> v, List<Vector2> uv, List<int> t, bool flatish)
        {
            var m = new Mesh();
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}

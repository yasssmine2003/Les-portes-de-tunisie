using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static PortesDeTunisie.EditorTools.MedinaKit;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>Architectural helpers for the Zitouna quarter: oriented frames, arcades on columns, voussoir arches, columns, domes.</summary>
    public static class ZitounaKit
    {
        static Material M(string n) => ZitounaMaterials.Get(n);

        /// <summary>A frame whose front (local -Z, the convention of MedinaFacade) faces `facing`, positioned in parent space.</summary>
        public static Transform Frame(Transform parent, string name, Vector3 pos, Vector3 facing)
        {
            var go = Group(name, parent, pos, Quaternion.LookRotation(-facing, Vector3.up));
            return go.transform;
        }

        /// <summary>Coordinate along a frame's local X of a point given in the frame's parent space.</summary>
        public static float Along(Transform f, Vector3 p) => (Quaternion.Inverse(f.localRotation) * (p - f.localPosition)).x;

        public enum SupportKind { Column, Pier, Ghost }
        /// <summary>An arcade support at local x. Ghost = edge of an opening carried by geometry built elsewhere (corner piers, walls).</summary>
        public struct Support { public float x, width; public SupportKind kind; public Support(float x, float width, SupportKind kind) { this.x = x; this.width = width; this.kind = kind; } }
        public static Support Col(float x) => new(x, 0.44f, SupportKind.Column);
        public static Support Pier(float x, float w) => new(x, w, SupportKind.Pier);
        public static Support Ghost(float x, float w) => new(x, w, SupportKind.Ghost);

        /// <summary>
        /// Arcade: a wall of thickness t carried by columns/piers, pierced by arches between consecutive supports.
        /// Frame convention: arcade along local X, centred on z = 0, front face towards -Z. Supports give local x positions.
        /// Returns the frame-local x of each opening centre.
        /// </summary>
        public static List<MedinaFacade.Opening> Arcade(Transform frame, string key, IList<Support> supports, float floorY, float colTop, float top, float t, float hs,
            Material wall, Material soffit, string[] columnMats, int capital, bool voussoirs, bool alternate, int seed)
        {
            var sup = supports.OrderBy(s => s.x).ToList();
            float x0 = sup[0].x - sup[0].width / 2, x1 = sup[sup.Count - 1].x + sup[sup.Count - 1].width / 2, cx0 = (x0 + x1) / 2, L = x1 - x0;
            var ops = new List<MedinaFacade.Opening>();
            for (int i = 0; i < sup.Count - 1; i++)
            {
                float a = sup[i].x + sup[i].width / 2, b = sup[i + 1].x - sup[i + 1].width / 2;
                ops.Add(new MedinaFacade.Opening { cx = (a + b) / 2 - cx0, bottom = colTop, width = b - a, spring = 0.001f, arched = true, hs = hs, reveal = t, revealSub = 1 });
            }
            var front = Group(key + "_Front", frame, new Vector3(cx0, 0, -t / 2)).transform;
            MedinaFacade.Wall(front, $"zit_{key}_f", L, colTop, top, t, 0f, ops, wall, soffit, false, false);
            var back = Group(key + "_Back", frame, new Vector3(cx0, 0, t / 2), Quaternion.Euler(0, 180, 0)).transform;
            var mops = ops.Select(o => { var m = o; m.cx = -o.cx; m.reveal = 0.002f; return m; }).ToList();
            MedinaFacade.Wall(back, $"zit_{key}_b", L, colTop, top, 0.002f, 0f, mops, wall, soffit, false, false);
            if (voussoirs)
            {
                var mb = new MeshBuilder(3);
                for (int i = 0; i < ops.Count; i++) ArchRing(mb, ops[i].cx, colTop, ops[i].width, hs, 0.17f, 0.045f, ops[i].width > 3.5f ? 15 : 11, alternate, seed + i * 7);
                mb.ToObject("Voussoirs", front, $"zit_{key}_vous", new[] { M("M_Stone_Light"), M(alternate ? "M_Stone_Dark" : "M_Stone_Light"), M("M_Mortar") });
            }
            // supports: columns with impost blocks, or square piers
            var imposts = new MeshBuilder(1);
            int ci = 0;
            foreach (var s in sup)
            {
                float h = colTop - floorY;
                if (s.kind == SupportKind.Ghost) continue;
                if (s.kind == SupportKind.Column)
                {
                    var c = PrefabFactory.Place(Column(columnMats[(ci++ + seed) % columnMats.Length], capital, h - 0.18f), frame, new Vector3(s.x, floorY, 0), new Vector3(0, ci * 47f, 0));
                    c.name = "Column";
                    imposts.BevelBox(0, new Vector3(s.x, colTop - 0.09f, 0), new Vector3(Mathf.Max(0.44f, s.width), 0.18f, t + 0.04f), 0.012f, Quaternion.identity);
                }
                else
                {
                    Box("Pier", frame, new Vector3(s.width, h, t + 0.02f), wall, new Vector3(s.x, floorY + h / 2, 0), null, true);
                    imposts.BevelBox(0, new Vector3(s.x, colTop - 0.06f, 0), new Vector3(s.width + 0.08f, 0.12f, t + 0.08f), 0.012f, Quaternion.identity);
                }
            }
            imposts.ToObject("Imposts", frame, $"zit_{key}_imposts", new[] { M("M_Stone_Light") });
            return ops.Select(o => { var m = o; m.cx += cx0; return m; }).ToList();
        }

        /// <summary>Voussoir ring around an arched opening whose bottom-centre is (cx, y) (arch springs at y), facade plane z = 0.</summary>
        public static void ArchRing(MeshBuilder mb, float cx, float y, float width, float hs, float band, float protrude, int count, bool alternate, int seed)
        {
            var g = MedinaMasonry.ArchGeo.From(width, 0.001f, hs);
            var rng = new System.Random(seed);
            float J() => ((float)rng.NextDouble() - 0.5f) * 0.02f;
            float gap = 0.006f / g.R;
            if (count % 2 == 0) count++;
            Vector2 Off(Vector2 p) => new(p.x + cx, p.y + y);
            List<Vector2> Block(float a0, float a1, float rIn, float rOut)
            {
                float am = (a0 + a1) * 0.5f;
                return new List<Vector2> { Off(g.At(a0, rIn)), Off(g.At(am, rIn)), Off(g.At(a1, rIn)), Off(g.At(a1, rOut)), Off(g.At(am, rOut)), Off(g.At(a0, rOut)) };
            }
            for (int i = 0; i < count; i++)
            {
                float a0 = Mathf.Lerp(g.endA, g.startA, i / (float)count), a1 = Mathf.Lerp(g.endA, g.startA, (i + 1) / (float)count);
                bool key = i == count / 2;
                float outR = g.R + band + (key ? 0.05f : 0f) + J();
                float pz = protrude + (key ? 0.03f : 0f) + J() * 0.5f;
                int sub = alternate && i % 2 == 1 ? 1 : 0;
                mb.Prism(sub, Block(a0 - gap, a1 + gap, g.R, outR), -pz, 0.02f, Matrix4x4.identity);
                mb.Prism(2, Block(a0, a1, g.R + 0.003f, outR - 0.01f), -0.004f, 0.02f, Matrix4x4.identity, true, false, false);
            }
        }

        // ================================================================== columns
        static readonly Vector2[] ShaftP = { new(0, 0), new(0.135f, 0), new(0.138f, 0.3f), new(0.135f, 0.6f), new(0.125f, 0.95f), new(0.118f, 1f), new(0, 1f) };

        /// <summary>
        /// Column with base, slightly tapering shaft and capital. capital 0 = re-used antique (Corinthian-like bell with two
        /// rows of leaves, as on the spolia of the Zitouna's prayer hall and Zirid gallery); 1 = plain cushion capital.
        /// height = floor to top of the abacus. Pivot = floor.
        /// </summary>
        public static GameObject Column(string shaftMat, int capital, float height) => PrefabFactory.Get("Architecture/ZitounaMosque", $"P_Column_{shaftMat.Replace("M_", "")}_{capital}_{height:0.00}".Replace(',', '.'), () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(2); // 0 shaft, 1 base & capital
            float baseH = 0.16f, capH = capital == 0 ? 0.36f : 0.26f, shaftH = height - baseH - capH;
            mb.BevelBox(1, new Vector3(0, 0.035f, 0), new Vector3(0.38f, 0.07f, 0.38f), 0.01f, Quaternion.identity);
            mb.AddMesh(1, MedinaMeshes.Lathe("zit_col_base", new[] { new Vector2(0, 0), new Vector2(0.17f, 0), new Vector2(0.175f, 0.03f), new Vector2(0.15f, 0.05f), new Vector2(0.16f, 0.07f), new Vector2(0.14f, 0.09f), new Vector2(0, 0.09f) }, 24), Matrix4x4.Translate(new Vector3(0, 0.07f, 0)));
            mb.AddMesh(0, MedinaMeshes.Lathe("zit_col_shaft", ShaftP, 20, false, false), Matrix4x4.TRS(new Vector3(0, baseH, 0), Quaternion.identity, new Vector3(1, shaftH, 1)));
            float cy = baseH + shaftH;
            mb.AddMesh(1, MedinaMeshes.Torus("zit_col_astragal", 0.125f, 0.018f, 24, 6), Matrix4x4.TRS(new Vector3(0, cy + 0.01f, 0), Quaternion.Euler(90, 0, 0), Vector3.one));
            if (capital == 0)
            {
                mb.AddMesh(1, MedinaMeshes.Lathe("zit_col_bell", new[] { new Vector2(0, 0), new Vector2(0.12f, 0), new Vector2(0.13f, 0.12f), new Vector2(0.16f, 0.24f), new Vector2(0.19f, 0.29f), new Vector2(0, 0.29f) }, 20), Matrix4x4.Translate(new Vector3(0, cy, 0)));
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 8; i++)
                    {
                        float a = (i + row * 0.5f) * 45f;
                        var rot = Quaternion.Euler(0, a, 0) * Quaternion.Euler(-14 - row * 10, 0, 0);
                        var pos = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 0.135f + row * 0.025f);
                        mb.BevelBox(1, new Vector3(pos.x, cy + 0.07f + row * 0.1f, pos.z), new Vector3(0.07f, 0.13f, 0.03f), 0.01f, rot);
                    }
                // volutes suggested at the corners
                for (int i = 0; i < 4; i++)
                {
                    var pos = Quaternion.Euler(0, 45 + i * 90, 0) * new Vector3(0, 0, 0.2f);
                    mb.BevelBox(1, new Vector3(pos.x, cy + 0.27f, pos.z), new Vector3(0.06f, 0.06f, 0.06f), 0.015f, Quaternion.Euler(0, 45 + i * 90, 0));
                }
                mb.BevelBox(1, new Vector3(0, cy + 0.325f, 0), new Vector3(0.42f, 0.07f, 0.42f), 0.012f, Quaternion.identity);
            }
            else
            {
                mb.AddMesh(1, MedinaMeshes.Lathe("zit_col_cushion", new[] { new Vector2(0, 0), new Vector2(0.125f, 0), new Vector2(0.15f, 0.08f), new Vector2(0.19f, 0.17f), new Vector2(0, 0.17f) }, 20), Matrix4x4.Translate(new Vector3(0, cy, 0)));
                mb.BevelBox(1, new Vector3(0, cy + 0.215f, 0), new Vector3(0.4f, 0.09f, 0.4f), 0.012f, Quaternion.identity);
            }
            mb.ToObject("Column", root.transform, $"zit_column_{capital}_{height:0.00}".Replace(',', '.'), new[] { M(shaftMat), M(capital == 0 ? "M_Marble" : "M_Stone_Light") });
            var cc = root.AddComponent<CapsuleCollider>(); cc.radius = 0.19f; cc.height = height; cc.center = new Vector3(0, height / 2, 0);
            return root;
        });

        // ================================================================== domes
        /// <summary>Ribbed (fluted) dome: outer and inner shells, base ring at y = 0. ribs = number of flutes.</summary>
        public static Mesh RibbedDome(string key, float radius, float height, int ribs, float thickness, float fluteDepth = 0.07f)
        {
            int nt = ribs * 6, np = 14;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            for (int shell = 0; shell < 2; shell++)
            {
                float R = shell == 0 ? radius : radius - thickness, H = shell == 0 ? height : height - thickness;
                int s0 = v.Count;
                for (int j = 0; j <= np; j++)
                {
                    float phi = j / (float)np * Mathf.PI * 0.5f;
                    for (int i = 0; i <= nt; i++)
                    {
                        float th = i / (float)nt * Mathf.PI * 2f;
                        float flute = 1f - fluteDepth * Mathf.Pow(Mathf.Abs(Mathf.Sin(ribs * th * 0.5f)), 0.6f) * Mathf.Cos(phi);
                        float r = R * Mathf.Cos(phi) * flute;
                        v.Add(new Vector3(Mathf.Cos(th) * r, Mathf.Sin(phi) * H, Mathf.Sin(th) * r));
                        uv.Add(new Vector2(th * R, phi * R));
                    }
                }
                for (int j = 0; j < np; j++)
                    for (int i = 0; i < nt; i++)
                    {
                        int a = s0 + j * (nt + 1) + i, b = a + 1, c = a + nt + 1, d = c + 1;
                        if (shell == 0) tris.AddRange(new[] { a, c, b, b, c, d }); else tris.AddRange(new[] { a, b, c, b, d, c });
                    }
            }
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return MedinaMeshes.SaveMesh(key, m);
        }

        /// <summary>Smooth dome (hemisphere-ish), outer shell only.</summary>
        public static Mesh SmoothDome(string key, float radius, float height, float thickness = 0.12f) => RibbedDome(key, radius, height, 8, thickness, 0f);

        /// <summary>Regular polygon prism standing on y = 0 (walls of a drum or lantern), with sides `n`, outer radius r.</summary>
        public static void PolyDrum(MeshBuilder mb, int sub, Vector3 centre, int n, float r, float y0, float y1, float rotDeg = 0)
        {
            var outline = new List<Vector2>();
            for (int i = 0; i < n; i++) { float a = (i / (float)n * 360f + rotDeg) * Mathf.Deg2Rad; outline.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
            mb.Prism(sub, outline, y0, y1, Matrix4x4.TRS(centre, Quaternion.Euler(-90, 0, 0), Vector3.one), true, true, true);
        }

        /// <summary>Wall seen from both sides: front face (frame -Z) with openings through its depth, and a mirrored back face.</summary>
        public static void TwoFacedWall(Transform f, string key, float L, float y0, float y1, float depth, List<MedinaFacade.Opening> ops, Material front, Material back, Material reveal)
        {
            MedinaFacade.Wall(f, key + "_f", L, y0, y1, depth, 0f, ops, front, reveal, false, false);
            var b = Group("BackFace", f, new Vector3(0, 0, depth), Quaternion.Euler(0, 180, 0)).transform;
            MedinaFacade.Wall(b, key + "_b", L, y0, y1, 0.002f, 0f, ops.Select(o => { var m = o; m.cx = -o.cx; m.reveal = 0.002f; return m; }).ToList(), back, reveal, false, false);
        }

        /// <summary>Dark backing panel so a window opening never shows the sky through a hollow mass.</summary>
        public static void Backing(Transform parent, MedinaFacade.Opening o, float z)
        {
            var outline = o.arched ? MedinaMeshes.ArchOutline(o.width, o.spring, o.hs, 16) : new List<Vector2> { new(-o.width / 2, 0), new(o.width / 2, 0), new(o.width / 2, o.spring), new(-o.width / 2, o.spring) };
            var mb = new MeshBuilder(1);
            mb.Prism(0, outline.Select(p => new Vector2(p.x + o.cx, p.y + o.bottom)).ToList(), z, z + 0.01f, Matrix4x4.identity, true, false, false, new Vector2(o.cx, o.bottom + o.spring * 0.6f));
            mb.ToObject("Backing", parent, $"zit_backing_{o.width:0.00}_{o.spring:0.00}_{o.cx:0.00}_{o.bottom:0.00}_{z:0.00}".Replace(',', '.'), new[] { M("M_Recess_Dark") });
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static PortesDeTunisie.EditorTools.MedinaKit;

namespace PortesDeTunisie.EditorTools
{
    public enum WindowType { Grille, GrilleHood, Shutters, Small, Niche }

    /// <summary>
    /// Facade walls with real openings (doors and windows are set into the wall thickness, with reveals),
    /// recessed window types and surface aging (stone plinths, quoins, grime, run-off, plaster loss, spouts).
    /// Local frame: wall face at z = frontZ, street on -Z, wall body towards +Z, x along the facade.
    /// </summary>
    public static class MedinaFacade
    {
        static Material M(string n) => MedinaMaterials.Get(n);

        public struct Opening
        {
            public float cx, bottom, width, spring, hs, reveal; public bool arched; public int revealSub;
            public float X0 => cx - width / 2; public float X1 => cx + width / 2;
            public float Top => arched ? bottom + MedinaMasonry.ArchGeo.From(width, spring, hs).Top : bottom + spring;
        }

        // ================================================================== wall with openings
        /// <summary>Builds the visible shell of a wall (front, reveals, top, ends) as one mesh. Sub 0 = wall, sub 1 = reveal.</summary>
        public static GameObject Wall(Transform parent, string key, float L, float y0, float y1, float depth, float frontZ,
            List<Opening> ops, Material wall, Material reveal, bool backFace = false, bool collider = true)
        {
            var mb = new MeshBuilder(2);
            float xa = -L / 2, xb = L / 2;
            ops = ops.Where(o => o.X1 > xa && o.X0 < xb && o.Top > y0 && o.bottom < y1).ToList();
            Vector3 P(float x, float y, float z = 0) => new Vector3(x, y, frontZ + z);
            // ---- front face: vertical strips between opening edges
            var xs = new List<float> { xa, xb };
            foreach (var o in ops) { xs.Add(Mathf.Clamp(o.X0, xa, xb)); xs.Add(Mathf.Clamp(o.X1, xa, xb)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float s0 = xs[i], s1 = xs[i + 1];
                if (s1 - s0 < 1e-4f) continue;
                var occ = ops.Where(o => o.X0 <= s0 + 1e-4f && o.X1 >= s1 - 1e-4f).Select(o => (o.bottom, o.Top)).OrderBy(v => v.bottom).ToList();
                float y = y0;
                foreach (var (b, t) in occ)
                {
                    if (b > y + 1e-4f) mb.Poly(0, new[] { P(s0, y), P(s1, y), P(s1, Mathf.Min(b, y1)), P(s0, Mathf.Min(b, y1)) }, Vector3.back);
                    y = Mathf.Max(y, t);
                }
                if (y < y1 - 1e-4f) mb.Poly(0, new[] { P(s0, y), P(s1, y), P(s1, y1), P(s0, y1) }, Vector3.back);
            }
            // ---- openings: spandrels of arches + reveal surfaces
            foreach (var o in ops)
            {
                float sy = o.bottom + o.spring, r = o.reveal;
                if (o.arched)
                {
                    var g = MedinaMasonry.ArchGeo.From(o.width, o.spring, o.hs);
                    var arc = new List<Vector2>();
                    int seg = 24;
                    for (int k = 0; k <= seg; k++)
                    {
                        float a = Mathf.Lerp(g.endA, g.startA, k / (float)seg);  // left to right
                        var p = g.At(a, g.R);
                        arc.Add(new Vector2(Mathf.Clamp(o.cx + p.x, o.X0, o.X1), o.bottom + p.y));
                    }
                    float top = o.Top;
                    int apex = arc.Count / 2;
                    var left = new List<Vector3> { P(o.X0, sy) };
                    for (int k = 0; k <= apex; k++) left.Add(P(arc[k].x, arc[k].y));
                    left.Add(P(o.cx, top));
                    mb.Fan(0, P(o.X0, top), left, Vector3.back, false);
                    var right = new List<Vector3> { P(o.cx, top) };
                    for (int k = apex; k < arc.Count; k++) right.Add(P(arc[k].x, arc[k].y));
                    right.Add(P(o.X1, sy));
                    mb.Fan(0, P(o.X1, top), right, Vector3.back, false);
                    var c = new Vector2(o.cx, o.bottom + g.cy);
                    for (int k = 0; k < arc.Count - 1; k++)
                    {
                        Vector2 a = arc[k], b = arc[k + 1];
                        Vector2 mid = (a + b) * 0.5f;
                        mb.Poly(o.revealSub, new[] { P(a.x, a.y), P(b.x, b.y), P(b.x, b.y, r), P(a.x, a.y, r) }, (Vector3)(c - mid));
                    }
                }
                else
                    mb.Poly(o.revealSub, new[] { P(o.X0, sy), P(o.X1, sy), P(o.X1, sy, r), P(o.X0, sy, r) }, Vector3.down);
                mb.Poly(o.revealSub, new[] { P(o.X0, o.bottom), P(o.X0, sy), P(o.X0, sy, r), P(o.X0, o.bottom, r) }, Vector3.right);
                mb.Poly(o.revealSub, new[] { P(o.X1, o.bottom), P(o.X1, sy), P(o.X1, sy, r), P(o.X1, o.bottom, r) }, Vector3.left);
                if (o.bottom > y0 + 1e-3f)
                    mb.Poly(o.revealSub, new[] { P(o.X0, o.bottom), P(o.X1, o.bottom), P(o.X1, o.bottom, r), P(o.X0, o.bottom, r) }, Vector3.up);
            }
            // ---- top and ends
            mb.Poly(0, new[] { P(xa, y1), P(xb, y1), P(xb, y1, depth), P(xa, y1, depth) }, Vector3.up);
            mb.Poly(0, new[] { P(xa, y0), P(xa, y1), P(xa, y1, depth), P(xa, y0, depth) }, Vector3.left);
            mb.Poly(0, new[] { P(xb, y0), P(xb, y1), P(xb, y1, depth), P(xb, y0, depth) }, Vector3.right);
            if (backFace) mb.Poly(0, new[] { P(xa, y0, depth), P(xb, y0, depth), P(xb, y1, depth), P(xa, y1, depth) }, Vector3.forward);
            var go = mb.ToObject("Wall", parent, key, new[] { wall, reveal });
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, (y0 + y1) / 2, frontZ + depth / 2); bc.size = new Vector3(L, y1 - y0, depth);
            }
            return go;
        }

        // ================================================================== windows
        public static Opening WindowOpening(WindowType t, float cx, float bottom) => t switch
        {
            WindowType.Shutters => new Opening { cx = cx, bottom = bottom, width = 0.72f, spring = 0.82f, arched = true, hs = 0f, reveal = 0.22f, revealSub = 1 },
            WindowType.Small => new Opening { cx = cx, bottom = bottom, width = 0.42f, spring = 0.52f, reveal = 0.2f, revealSub = 1 },
            WindowType.Niche => new Opening { cx = cx, bottom = bottom, width = 0.52f, spring = 0.6f, arched = true, hs = 0.12f, reveal = 0.18f, revealSub = 1 },
            _ => new Opening { cx = cx, bottom = bottom, width = 0.8f, spring = 1.0f, reveal = 0.24f, revealSub = 1 },
        };

        public static GameObject WindowPrefab(WindowType t, string paint = "M_Shutter_Blue") =>
            PrefabFactory.Get("Architecture/Windows", $"P_Window_{t}_{paint.Replace("M_", "")}", () => BuildWindow(t, paint));

        static GameObject BuildWindow(WindowType t, string paint)
        {
            var root = new GameObject();
            var o = WindowOpening(t, 0, 0);
            var mb = new MeshBuilder(3); // stone A, stone B, mortar
            if (o.arched) MedinaMasonry.Arch(mb, o.width, o.spring, o.hs, 0.12f, 0.05f, 7, false, false, (int)t * 7 + 3, 0.006f);
            else
            {
                MedinaMasonry.Jambs(mb, o.width, o.spring, 0.12f, 0.05f, false, (int)t + 5, 0.006f);
                mb.BevelBox(0, new Vector3(0, o.spring + 0.07f, -0.025f), new Vector3(o.width + 0.36f, 0.14f, 0.07f), 0.012f, Quaternion.identity);
            }
            // projecting sill
            mb.BevelBox(0, new Vector3(0, -0.04f, -0.06f), new Vector3(o.width + 0.34f, 0.08f, 0.16f), 0.012f, Quaternion.identity);
            mb.ToObject("StoneFrame", root.transform, $"window_{t}_frame", new[] { M("M_Stone_Kadhal"), M("M_Stone_Kadhal"), M("M_Mortar") });

            var inner = new MeshBuilder(4); // dark interior, painted wood, iron, tiles
            float r = o.reveal, w = o.width, h = o.spring, top = o.Top;
            var outline = o.arched ? MedinaMeshes.ArchOutline(w, h, o.hs, 20) : new List<Vector2> { new(-w / 2, 0), new(w / 2, 0), new(w / 2, h), new(-w / 2, h) };
            int backSub = t == WindowType.Niche ? 3 : 0;
            inner.Prism(backSub, outline, r - 0.01f, r, Matrix4x4.identity, true, false, false, new Vector2(0, Mathf.Min(h, top) * 0.6f));
            switch (t)
            {
                case WindowType.Grille:
                case WindowType.GrilleHood:
                {
                    // inner wooden shutters half open inside the reveal
                    foreach (var sx in new[] { -1f, 1f })
                        inner.BevelBox(1, new Vector3(sx * (w / 2 - 0.13f), h / 2, r - 0.13f), new Vector3(0.025f, h - 0.04f, 0.24f), 0.004f, Quaternion.Euler(0, sx * 20f, 0));
                    // bulging wrought-iron grille, the classic barmaqli silhouette
                    for (int i = 0; i < 7; i++)
                    {
                        float x = Mathf.Lerp(-w / 2 + 0.06f, w / 2 - 0.06f, i / 6f);
                        inner.AddMesh(2, CylinderMesh, Matrix4x4.TRS(new Vector3(x, h / 2, -0.17f), Quaternion.identity, new Vector3(0.022f, (h + 0.08f) / 2, 0.022f)));
                    }
                    for (int j = 0; j < 4; j++)
                    {
                        float y = Mathf.Lerp(0.07f, h - 0.07f, j / 3f);
                        inner.AddMesh(2, CylinderMesh, Matrix4x4.TRS(new Vector3(0, y, -0.17f), Quaternion.Euler(0, 0, 90), new Vector3(0.022f, (w + 0.04f) / 2, 0.022f)));
                        foreach (var sx in new[] { -1f, 1f })
                            inner.AddMesh(2, CylinderMesh, Matrix4x4.TRS(new Vector3(sx * (w / 2 + 0.01f), y, -0.08f), Quaternion.Euler(90, 0, 0), new Vector3(0.02f, 0.09f, 0.02f)));
                    }
                    foreach (var sx in new[] { -1f, 1f })
                        inner.AddMesh(2, MedinaMeshes.Torus("torus_scroll", 0.07f, 0.009f), Matrix4x4.TRS(new Vector3(sx * 0.17f, h - 0.14f, -0.17f), Quaternion.identity, Vector3.one));
                    break;
                }
                case WindowType.Shutters:
                {
                    // painted wooden shutters folded open against the facade
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        float sw = w / 2;
                        var half = new List<Vector2>();
                        foreach (var p in outline) if (sx < 0 ? p.x <= 0.001f : p.x >= -0.001f) half.Add(new Vector2(Mathf.Abs(p.x), p.y));
                        half.Add(new Vector2(0, top)); half.Add(new Vector2(0, 0));
                        half = half.Distinct().ToList();
                        Vector2 c = new Vector2(sw * 0.5f, h * 0.5f);
                        half = half.OrderBy(p => Mathf.Atan2(p.y - c.y, p.x - c.x)).ToList();
                        var m = Matrix4x4.TRS(new Vector3(sx * (w / 2 + 0.13f), 0, -0.06f), Quaternion.identity, new Vector3(sx, 1, 1));
                        inner.Prism(1, half, -0.03f, 0, m, true, true, true, c);
                        // louvre lines
                        for (float y = 0.12f; y < h - 0.05f; y += 0.09f)
                            inner.BevelBox(1, new Vector3(sx * (w / 2 + 0.13f + sw * 0.5f), y, -0.095f), new Vector3(sw - 0.08f, 0.02f, 0.012f), 0.003f, Quaternion.Euler(-25, 0, 0));
                        inner.AddMesh(2, CylinderMesh, Matrix4x4.TRS(new Vector3(sx * (w / 2 + 0.13f + sw - 0.06f), h * 0.5f, -0.1f), Quaternion.identity, new Vector3(0.012f, 0.05f, 0.012f)));
                    }
                    break;
                }
                case WindowType.Small:
                {
                    // fine wooden lattice flush in the reveal
                    for (float x = -w / 2 + 0.05f; x < w / 2 - 0.02f; x += 0.06f)
                        inner.BevelBox(1, new Vector3(x, h / 2, 0.06f), new Vector3(0.016f, h, 0.02f), 0.002f, Quaternion.identity);
                    for (float y = 0.05f; y < h - 0.02f; y += 0.06f)
                        inner.BevelBox(1, new Vector3(0, y, 0.065f), new Vector3(w, 0.016f, 0.02f), 0.002f, Quaternion.identity);
                    break;
                }
                case WindowType.Niche:
                    break;
            }
            string wood = t == WindowType.Small ? "M_WoodAged" : paint;
            inner.ToObject("Inner", root.transform, $"window_{t}_{paint}_inner", new[] { M("M_Recess_Dark"), M(wood), M("M_Iron_Blue"), M("M_Tile_Qallaline") });
            if (t == WindowType.GrilleHood)
            {
                var hood = new MeshBuilder(2);
                var rot = Quaternion.Euler(28, 0, 0);
                hood.BevelBox(0, new Vector3(0, top + 0.32f, -0.17f), new Vector3(w + 0.55f, 0.05f, 0.42f), 0.01f, rot);
                for (int i = 0; i < 8; i++)
                    hood.AddMesh(0, CylinderMesh, Matrix4x4.TRS(new Vector3(Mathf.Lerp(-(w + 0.45f) / 2, (w + 0.45f) / 2, i / 7f), top + 0.35f, -0.17f), rot * Quaternion.Euler(90, 0, 0), new Vector3(0.05f, 0.21f, 0.05f)));
                foreach (var sx in new[] { -1f, 1f })
                    hood.BevelBox(1, new Vector3(sx * (w / 2 + 0.16f), top + 0.2f, -0.13f), new Vector3(0.06f, 0.16f, 0.26f), 0.008f, Quaternion.identity);
                hood.ToObject("TileHood", root.transform, "window_hood", new[] { M("M_Glaze_Green"), M("M_WoodAged") });
            }
            if (t == WindowType.Niche)
                PrefabFactory.Place(MedinaProps.Jar("M_Glaze_Blue", "vase"), root.transform, new Vector3(0, 0.0f, r - 0.1f), null, 0.75f);
            return root;
        }

        // ================================================================== dressing
        public struct Dressing
        {
            public bool quoins, patches, spouts, stoneCornice; public int seed;
        }

        /// <summary>Ground-floor plinth made of individual blocks, skipping door openings.</summary>
        public static void Plinth(MeshBuilder mb, float L, float frontZ, List<Opening> ops, int seed)
        {
            var rng = new System.Random(seed);
            float x = -L / 2;
            while (x < L / 2 - 0.05f)
            {
                float len = Mathf.Min(0.35f + (float)rng.NextDouble() * 0.45f, L / 2 - x);
                float cx = x + len / 2;
                bool blocked = ops.Any(o => o.bottom < 0.1f && cx + len / 2 > o.X0 - 0.02f && cx - len / 2 < o.X1 + 0.02f);
                if (!blocked)
                {
                    float hgt = 0.5f + (float)rng.NextDouble() * 0.06f, pz = 0.045f + (float)rng.NextDouble() * 0.02f;
                    mb.BevelBox(0, new Vector3(cx, hgt / 2, frontZ - pz / 2 + 0.01f), new Vector3(len - 0.008f, hgt, pz + 0.02f), 0.012f, Quaternion.identity);
                }
                x += len;
            }
        }

        public static void Quoins(MeshBuilder mb, float L, float H, float frontZ, int seed)
        {
            foreach (var sx in new[] { -1f, 1f })
            {
                float y = 0.58f; int k = 0;
                while (y < H - 0.9f)
                {
                    float ch = 0.32f, bw = (k + (sx > 0 ? 1 : 0)) % 2 == 0 ? 0.5f : 0.32f;
                    mb.BevelBox(0, new Vector3(sx * (L / 2 - bw / 2), y + ch / 2, frontZ - 0.012f), new Vector3(bw, ch - 0.008f, 0.04f), 0.01f, Quaternion.identity);
                    y += ch; k++;
                }
            }
        }

        /// <summary>Decal quads (grime at the foot of the wall, run-off under the cornice), split around openings.</summary>
        public static void Grime(Transform parent, float L, float H, float frontZ, float topZ, List<Opening> ops, int seed)
        {
            var rng = new System.Random(seed);
            var xs = new List<float> { -L / 2, L / 2 };
            foreach (var o in ops.Where(o => o.bottom < 1.6f)) { xs.Add(Mathf.Clamp(o.X0 - 0.05f, -L / 2, L / 2)); xs.Add(Mathf.Clamp(o.X1 + 0.05f, -L / 2, L / 2)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();
            var mb = new MeshBuilder(2);
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float a = xs[i], b = xs[i + 1], mid = (a + b) / 2;
                if (b - a < 0.05f || ops.Any(o => o.bottom < 1.6f && mid > o.X0 - 0.05f && mid < o.X1 + 0.05f)) continue;
                float h = 0.9f + (float)rng.NextDouble() * 0.5f;
                float u0 = a * 0.5f, u1 = b * 0.5f, ys = 0.56f, vs = (ys - 0.02f) / (h - 0.02f);
                // on the plinth face, then on the wall face (keeps the decal against each surface)
                mb.Poly(0, new[] { new Vector3(a, 0.02f, frontZ - 0.07f), new Vector3(b, 0.02f, frontZ - 0.07f), new Vector3(b, ys, frontZ - 0.07f), new Vector3(a, ys, frontZ - 0.07f) }, Vector3.back,
                    new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, vs), new Vector2(u0, vs) });
                mb.Poly(0, new[] { new Vector3(a, ys - 0.02f, frontZ - 0.006f), new Vector3(b, ys - 0.02f, frontZ - 0.006f), new Vector3(b, h, frontZ - 0.006f), new Vector3(a, h, frontZ - 0.006f) }, Vector3.back,
                    new[] { new Vector2(u0, vs), new Vector2(u1, vs), new Vector2(u1, 1), new Vector2(u0, 1) });
            }
            // run-off below the cornice (inverted grime), avoiding high openings
            float ht = 1.1f + (float)rng.NextDouble() * 0.6f;
            mb.Poly(1, new[] { new Vector3(-L / 2, H - 0.3f - ht, topZ - 0.006f), new Vector3(L / 2, H - 0.3f - ht, topZ - 0.006f), new Vector3(L / 2, H - 0.3f, topZ - 0.006f), new Vector3(-L / 2, H - 0.3f, topZ - 0.006f) }, Vector3.back,
                new[] { new Vector2(L * 0.35f, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(L * 0.35f, 0) });
            var go = mb.ToObject("Grime", parent, $"grime_{seed}", new[] { M("M_Grime"), M("M_Grime") });
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility_ClearStatic(go);
        }

        /// <summary>Patch of fallen plaster exposing the rubble masonry.</summary>
        public static void Patch(Transform parent, Vector3 pos, float size, int seed)
        {
            var go = Mesh("PlasterLoss", parent, MedinaMeshes.Quad("quad_patch", 1, 1), M("M_PlasterPatch"), pos, new Vector3(0, 0, seed % 4 * 90f), Vector3.one * size, false, false);
            GameObjectUtility_ClearStatic(go);
        }

        /// <summary>Drain spout projecting from the parapet, with its rain streak below.</summary>
        public static void Spout(Transform parent, float x, float H, float frontZ, int seed)
        {
            // Milestone 6 fix: the mesh is built at the origin and the object carries the position. The previous version baked each
            // spout's position into one shared mesh asset ("spout"), so every spout of the street showed the last one's offset
            // (one floated in front of the souk gateway, at x 3.2 z 35.1).
            var mb = new MeshBuilder(1);
            mb.AddMesh(0, MedinaMeshes.Lathe("spout", new[] { new Vector2(0.05f, 0), new Vector2(0.046f, 0.25f), new Vector2(0.036f, 0.42f), new Vector2(0.032f, 0.46f) }, 12, true, false),
                Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-100, 0, 0), Vector3.one));
            var go = mb.ToObject("Spout", parent, "spout_local", new[] { M("M_Terracotta") });
            go.transform.localPosition = new Vector3(x, H - 0.42f, frontZ + 0.05f);
            var streak = Mesh("SpoutStreak", parent, MedinaMeshes.Quad("quad_streak", 0.5f, 2.6f), M("M_Streak"), new Vector3(x, H - 3.4f, frontZ - 0.008f), null, null, false, false);
            GameObjectUtility_ClearStatic(streak);
        }

        /// <summary>Upper storey projecting on timber joists (encorbellement), seen on older Medina streets.</summary>
        public static void OverhangJoists(Transform parent, float L, float y, float projection, int seed)
        {
            var mb = new MeshBuilder(1);
            var rng = new System.Random(seed);
            for (float x = -L / 2 + 0.25f; x < L / 2 - 0.15f; x += 0.42f)
                mb.BevelBox(0, new Vector3(x, y - 0.08f, -projection / 2 - 0.05f), new Vector3(0.12f, 0.14f, projection + 0.1f + (float)rng.NextDouble() * 0.05f), 0.015f, Quaternion.Euler(0, 0, ((float)rng.NextDouble() - 0.5f) * 3f));
            mb.BevelBox(0, new Vector3(0, y - 0.01f, -projection - 0.03f), new Vector3(L, 0.05f, 0.06f), 0.01f, Quaternion.identity);
            mb.ToObject("Joists", parent, $"joists_{seed}", new[] { M("M_WoodAged") });
        }

        static void GameObjectUtility_ClearStatic(GameObject go) =>
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, UnityEditor.StaticEditorFlags.BatchingStatic);
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    public enum DoorTop { Arch, Flat }
    public enum DoorFrame { AblaqArch, KadhalArch, JoggledLintel, CarvedLintel, WoodLintel }
    public enum DoorKnocker { None, Ring, RingPair, Khamsa }
    public enum StudPattern { Monumental, Blue, Ochre, GreenRect, Aged, AgedArched, Artisan }

    /// <summary>Data describing one door design. All sizes in metres.</summary>
    public class DoorDesign
    {
        public string Id;
        public float Width = 1.3f, Height = 2.1f;    // Height = jamb height (springing line for arches)
        public DoorTop Top = DoorTop.Arch; public float Horseshoe = 0.15f;
        public string Leaf = "M_DoorPaint_Blue", Studs = "M_Iron_Aged", Metal = "M_Brass_Aged";
        public float StudRadius = 0.017f;
        public bool Panelled = true, Khoukha, StrapHinges, BoxLock, DropHandle = true, DoubleOpen;
        public DoorKnocker Knocker = DoorKnocker.Ring;
        public DoorFrame Frame = DoorFrame.KadhalArch;
        public float Band = 0.26f, Protrude = 0.1f, Reveal = 0.32f;
        public bool Alfiz, Keystone;
        public StudPattern Pattern;
        public string Sign;
        public int Seed = 1;

        public bool Arched => Top == DoorTop.Arch;
        public float TopY => Arched ? MedinaMasonry.ArchGeo.From(Width, Height, Horseshoe).Top : Height;
        /// <summary>Overall extent of the stone surround (for placing neighbours and grime).</summary>
        public float OuterHalfWidth => Width * 0.5f + Band + (Alfiz ? 0.55f : 0.1f);
        public float OuterTop => TopY + Band + (Alfiz ? 0.6f : 0.35f);
    }

    /// <summary>
    /// Traditional door builder for the Medina of Tunis.
    /// Documented features used: painted (blue, green, ochre) or bare wooden doors, iron or brass nail heads
    /// arranged in geometric patterns, the khoukha (small door within the large door), ring knockers and
    /// hand-shaped knockers, grey kadhal limestone surrounds, alternating light/dark stone arches, flat
    /// joggled lintels and heavy wooden lintels on workshops. Exact stud compositions are artistic
    /// interpretations in that spirit, not copies of specific doors.
    /// </summary>
    public static partial class MedinaDoors
    {
        const float LeafT = 0.085f, MoldD = 0.024f;
        static Material M(string n) => MedinaMaterials.Get(n);

        public static readonly Dictionary<string, DoorDesign> Designs = new()
        {
            ["01_Monumental"] = new DoorDesign
            {
                Id = "01_Monumental", Width = MedinaLayout.MonumentalDoorWidth, Height = MedinaLayout.MonumentalDoorSpring, Horseshoe = 0.25f,
                Leaf = "M_DoorPaint_Teal", Studs = "M_Iron_Aged", StudRadius = 0.021f, Khoukha = true, BoxLock = true,
                Knocker = DoorKnocker.RingPair, Frame = DoorFrame.AblaqArch, Band = 0.42f, Protrude = 0.15f, Reveal = 0.45f,
                Alfiz = true, Keystone = true, Pattern = StudPattern.Monumental, Seed = 11,
            },
            ["02_Blue"] = new DoorDesign
            {
                Id = "02_Blue", Width = 1.35f, Height = 2.15f, Horseshoe = 0.15f, Leaf = "M_DoorPaint_Blue", Studs = "M_Brass_Aged",
                StudRadius = 0.016f, Knocker = DoorKnocker.Khamsa, Frame = DoorFrame.KadhalArch, Band = 0.27f, Protrude = 0.11f,
                Keystone = true, Pattern = StudPattern.Blue, Seed = 21,
            },
            ["02_Ochre"] = new DoorDesign
            {
                Id = "02_Ochre", Width = 1.3f, Height = 2.05f, Horseshoe = 0.2f, Leaf = "M_DoorPaint_Ochre", Studs = "M_Iron_Aged",
                Khoukha = true, Knocker = DoorKnocker.Ring, Frame = DoorFrame.KadhalArch, Band = 0.24f, Protrude = 0.09f,
                Pattern = StudPattern.Ochre, Seed = 22,
            },
            ["02_Green"] = new DoorDesign
            {
                Id = "02_Green", Width = 1.25f, Height = 2.3f, Top = DoorTop.Flat, Leaf = "M_DoorPaint_Green", Studs = "M_Iron_Aged",
                Knocker = DoorKnocker.Ring, Frame = DoorFrame.JoggledLintel, Band = 0.24f, Protrude = 0.1f, Pattern = StudPattern.GreenRect, Seed = 23,
            },
            ["03_Aged"] = new DoorDesign
            {
                Id = "03_Aged", Width = 1.15f, Height = 2.2f, Top = DoorTop.Flat, Leaf = "M_WoodAged", Studs = "M_Iron_Aged", Metal = "M_Iron_Aged",
                StudRadius = 0.014f, Panelled = false, StrapHinges = true, BoxLock = true, DropHandle = false, Knocker = DoorKnocker.Ring,
                Frame = DoorFrame.WoodLintel, Band = 0.24f, Protrude = 0.08f, Reveal = 0.3f, Pattern = StudPattern.Aged, Seed = 31,
            },
            ["03_AgedArched"] = new DoorDesign
            {
                Id = "03_AgedArched", Width = 1.25f, Height = 1.95f, Horseshoe = 0f, Leaf = "M_WoodAged_Dark", Studs = "M_Iron_Aged", Metal = "M_Iron_Aged",
                StudRadius = 0.015f, Panelled = false, StrapHinges = true, BoxLock = true, DropHandle = false, Knocker = DoorKnocker.Ring,
                Frame = DoorFrame.CarvedLintel, Band = 0.24f, Protrude = 0.09f, Reveal = 0.3f, Pattern = StudPattern.AgedArched, Seed = 32,
            },
            ["04_Artisan"] = new DoorDesign
            {
                Id = "04_Artisan", Width = 2.0f, Height = 2.45f, Top = DoorTop.Flat, Leaf = "M_DoorPaint_BlueGreen", Studs = "M_Brass_Aged",
                StudRadius = 0.012f, DoubleOpen = true, Knocker = DoorKnocker.None, DropHandle = false, Frame = DoorFrame.WoodLintel,
                Band = 0.24f, Protrude = 0.08f, Reveal = 0.05f, Pattern = StudPattern.Artisan, Sign = "M_Sign_Coppersmith", Seed = 41,
            },
        };

        public static MedinaFacade.Opening OpeningFor(DoorDesign d, float cx) => new()
        {
            cx = cx, bottom = 0f, width = d.Width, spring = d.Height, arched = d.Arched, hs = d.Horseshoe,
            reveal = d.Reveal + 0.02f, revealSub = 1
        };

        // ================================================================== prefab
        public static GameObject Prefab(string id) => PrefabFactory.Get("Doors", $"P_Door_{id}", () => Build(Designs[id]));

        static GameObject Build(DoorDesign d)
        {
            var root = new GameObject();
            BuildFrame(d, root.transform);
            // threshold stone, worn
            var th = new MeshBuilder(1);
            th.BevelBox(0, new Vector3(0, 0.05f, (d.Reveal - 0.3f) / 2f), new Vector3(d.Width + d.Band * 2f + 0.12f, 0.1f, d.Reveal + 0.3f), 0.02f, Quaternion.identity);
            th.ToObject("Threshold", root.transform, $"door_{d.Id}_threshold", new[] { M("M_Stone_Kadhal") });

            if (d.DoubleOpen)
            {
                float lw = d.Width * 0.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var hinge = new GameObject(side < 0 ? "Leaf_L" : "Leaf_R").transform;
                    hinge.SetParent(root.transform, false);
                    hinge.localPosition = new Vector3(side * d.Width * 0.5f, 0.1f, d.Reveal);
                    hinge.localRotation = Quaternion.Euler(0, side * 72f, 0);
                    var leaf = BuildLeaf(d, lw, d.Height - 0.1f, false, 0, $"door_{d.Id}_leaf{side}");
                    leaf.transform.SetParent(hinge, false);
                    leaf.transform.localPosition = new Vector3(-side * lw * 0.5f, 0, 0);
                }
            }
            else
            {
                var leaf = BuildLeaf(d, d.Width - 0.01f, d.Height, d.Arched, d.Horseshoe, $"door_{d.Id}_leaf");
                leaf.transform.SetParent(root.transform, false);
                leaf.transform.localPosition = new Vector3(0, 0, d.Reveal);
                PlaceMetal(d, leaf.transform);
            }
            if (d.Sign != null) BuildSign(d, root.transform);
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, d.TopY / 2f, (d.Reveal - d.Protrude) / 2f);
            bc.size = new Vector3(d.Width + d.Band * 2f, d.TopY, d.Reveal + d.Protrude);
            return root;
        }

        // ================================================================== stone surround
        static void BuildFrame(DoorDesign d, Transform parent)
        {
            var mb = new MeshBuilder(5); // A, B, mortar, stucco, wood
            string matA = "M_Stone_Kadhal", matB = "M_Stone_Kadhal";
            switch (d.Frame)
            {
                case DoorFrame.AblaqArch:
                    matA = "M_Stone_Light"; matB = "M_Stone_Dark";
                    MedinaMasonry.Arch(mb, d.Width, d.Height, d.Horseshoe, d.Band, d.Protrude, 13, true, d.Keystone, d.Seed);
                    break;
                case DoorFrame.KadhalArch:
                    MedinaMasonry.Arch(mb, d.Width, d.Height, d.Horseshoe, d.Band, d.Protrude, 11, false, d.Keystone, d.Seed);
                    break;
                case DoorFrame.JoggledLintel:
                    matA = "M_Stone_Light"; matB = "M_Stone_Dark";
                    MedinaMasonry.Jambs(mb, d.Width, d.Height, d.Band, d.Protrude, false, d.Seed);
                    MedinaMasonry.JoggledLintel(mb, d.Width, d.Height, 0.34f, d.Band, d.Protrude + 0.01f, 7, true, d.Seed + 5);
                    break;
                case DoorFrame.CarvedLintel:
                    // arched opening under a relieving lintel: kadhal arch + carved block above
                    MedinaMasonry.Arch(mb, d.Width, d.Height, d.Horseshoe, d.Band, d.Protrude, 9, false, false, d.Seed);
                    MedinaMasonry.CarvedLintel(mb, d.Width, d.TopY + d.Band + 0.04f, 0.3f, d.Band, d.Protrude, Rosette());
                    matB = "M_Stone_Dark";
                    break;
                case DoorFrame.WoodLintel:
                    MedinaMasonry.Jambs(mb, d.Width, d.Height, d.Band, d.Protrude, false, d.Seed);
                    float span = d.Width + d.Band * 2f + 0.5f;
                    mb.BevelBox(4, new Vector3(0, d.Height + 0.13f, -d.Protrude / 2f), new Vector3(span, 0.26f, d.Protrude + 0.25f), 0.025f, Quaternion.Euler(0, 0, 0.6f));
                    // beam ends of the ceiling joists above the lintel
                    for (int i = 0; i < 3; i++)
                        mb.BevelBox(4, new Vector3(-0.35f + i * 0.35f, d.Height + 0.42f, -0.06f), new Vector3(0.13f, 0.13f, 0.14f), 0.015f, Quaternion.identity);
                    break;
            }
            if (d.Alfiz)
            {
                var g = MedinaMasonry.ArchGeo.From(d.Width, d.Height, d.Horseshoe);
                float halfW = g.R + d.Band + 0.28f, topY = g.Top + d.Band + 0.22f;
                MedinaMasonry.Alfiz(mb, halfW, topY, 0.3f, d.Protrude * 0.7f, d.Seed + 3);
                MedinaMasonry.Spandrels(mb, 3, d.Width, d.Height, d.Horseshoe, d.Band, halfW, topY, -0.02f);
                // carved rosettes in the spandrels
                foreach (var sx in new[] { -1f, 1f })
                    mb.AddMesh(0, Rosette(), Matrix4x4.TRS(new Vector3(sx * (halfW - 0.33f), topY - 0.33f, -0.035f), Quaternion.Euler(-90, 0, 0), new Vector3(0.18f, 0.7f, 0.18f)));
            }
            mb.ToObject("StoneSurround", parent, $"door_{d.Id}_frame", new[] { M(matA), M(matB), M("M_Mortar"), M("M_Stucco"), M("M_WoodAged") });
        }

        /// <summary>Carved rosette (lathe): eight-lobed profile suggested by stepped rings and a boss.</summary>
        static Mesh Rosette() => MedinaMeshes.Lathe("rosette_carved", new[]
        {
            new Vector2(1f, 0), new Vector2(0.98f, 0.06f), new Vector2(0.8f, 0.09f), new Vector2(0.72f, 0.04f), new Vector2(0.55f, 0.1f),
            new Vector2(0.45f, 0.16f), new Vector2(0.35f, 0.1f), new Vector2(0.25f, 0.16f), new Vector2(0.12f, 0.24f), new Vector2(0f, 0.26f)
        }, 16, false);

        // ================================================================== leaf
        static Mesh StudMesh => MedinaMeshes.Lathe("stud_dome", new[]
        {
            new Vector2(1f, 0), new Vector2(0.97f, 0.22f), new Vector2(0.85f, 0.52f), new Vector2(0.62f, 0.78f), new Vector2(0.32f, 0.95f), new Vector2(0, 1f)
        }, 10, false);

        class Leaf
        {
            public float w, h, top; public bool arched; public MedinaMasonry.ArchGeo g;
            public float border; public readonly List<Rect> raised = new();
            public readonly List<Vector2> studs = new();
            public readonly List<float> bigStuds = new();
            public bool OnBorder(Vector2 p)
            {
                if (border <= 0) return false;
                if (p.y < 0.16f) return true;
                if (!arched) return Mathf.Abs(p.x) > w / 2 - border || p.y > h - border;
                if (p.y <= g.spring) return Mathf.Abs(p.x) > w / 2 - border;
                return Vector2.Distance(p, new Vector2(0, g.cy)) > g.R - border;
            }
        }

        static GameObject BuildLeaf(DoorDesign d, float w, float h, bool arched, float hs, string key)
        {
            var L = new Leaf { w = w, h = h, arched = arched };
            if (arched) { L.g = MedinaMasonry.ArchGeo.From(w, h, hs); L.top = L.g.Top; } else L.top = h;
            var mb = new MeshBuilder(3); // paint/wood, studs, dark grooves
            var outline = arched ? MedinaMeshes.ArchOutline(w, h, hs, 32) : new List<Vector2> { new(-w / 2, 0), new(w / 2, 0), new(w / 2, h), new(-w / 2, h) };
            mb.Prism(0, outline, -LeafT, 0, Matrix4x4.identity, true, false, true, new Vector2(0, arched ? Mathf.Min(h, L.g.cy) : h * 0.5f));

            if (d.Panelled)
            {
                L.border = w > 2f ? 0.13f : 0.085f;
                BorderMolding(mb, L, outline);
                Rail(mb, L, 0.08f, 0.16f);
            }
            Pattern(d, L, mb);
            float zFront = -LeafT;
            var stud = StudMesh;
            foreach (var p in L.studs) AddStud(mb, L, stud, p, d.StudRadius, zFront);
            for (int i = 0; i < L.bigStuds.Count; i += 3) AddStud(mb, L, stud, new Vector2(L.bigStuds[i], L.bigStuds[i + 1]), L.bigStuds[i + 2], zFront);

            var go = mb.ToObject("Leaf", null, key, new[] { M(d.Leaf), M(d.Studs), M("M_Recess_Dark") });
            return go;
        }

        static void AddStud(MeshBuilder mb, Leaf L, Mesh stud, Vector2 p, float r, float zFront)
        {
            float z = zFront;
            if (L.OnBorder(p)) z -= MoldD;
            else foreach (var rc in L.raised) if (rc.Contains(p)) { z -= MoldD * 0.6f; break; }
            mb.AddMesh(1, stud, Matrix4x4.TRS(new Vector3(p.x, p.y, z + 0.002f), Quaternion.Euler(-90, 0, 0), new Vector3(r, r * 0.75f, r)));
        }

        static void BorderMolding(MeshBuilder mb, Leaf L, List<Vector2> outline)
        {
            float b = L.border, z0 = -LeafT - MoldD, z1 = -LeafT + 0.002f;
            if (!L.arched)
            {
                mb.BevelBox(0, new Vector3(-L.w / 2 + b / 2, L.h / 2, (z0 + z1) / 2), new Vector3(b, L.h, z1 - z0), 0.008f, Quaternion.identity);
                mb.BevelBox(0, new Vector3(L.w / 2 - b / 2, L.h / 2, (z0 + z1) / 2), new Vector3(b, L.h, z1 - z0), 0.008f, Quaternion.identity);
                mb.BevelBox(0, new Vector3(0, L.h - b / 2, (z0 + z1) / 2), new Vector3(L.w - 2 * b, b, z1 - z0), 0.008f, Quaternion.identity);
                return;
            }
            // band following the arched outline (jambs + arc), built as small convex prisms
            var path = new List<Vector2>();
            for (int i = 1; i < outline.Count; i++) path.Add(outline[i]);
            path.Add(outline[0]);
            Vector2 Inset(Vector2 p) => p.y <= L.g.spring + 0.0001f ? new Vector2(p.x - Mathf.Sign(p.x) * b, p.y)
                                                                   : p - (p - new Vector2(0, L.g.cy)).normalized * b;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 a = path[i], c = path[i + 1];
                var quad = new List<Vector2> { a, c, Inset(c), Inset(a) };
                mb.Prism(0, quad, z0, z1, Matrix4x4.identity, true, false, true);
            }
        }

        static void Rail(MeshBuilder mb, Leaf L, float y, float height)
        {
            float x = L.w / 2 - (L.border > 0 ? L.border : 0);
            mb.BevelBox(0, new Vector3(0, y, -LeafT - MoldD / 2 + 0.001f), new Vector3(x * 2, height, MoldD), 0.008f, Quaternion.identity);
            L.raised.Add(new Rect(-x, y - height / 2, 2 * x, height));
        }

        static void RaisedPanel(MeshBuilder mb, Leaf L, float x0, float y0, float x1, float y1)
        {
            mb.BevelBox(0, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, -LeafT - MoldD * 0.3f + 0.001f), new Vector3(x1 - x0, y1 - y0, MoldD * 0.6f), 0.02f, Quaternion.identity);
            L.raised.Add(Rect.MinMaxRect(x0, y0, x1, y1));
        }

        // ------------------------------------------------------------------ stud geometry helpers
        static void Line(Leaf L, Vector2 a, Vector2 b, float sp)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / sp));
            for (int i = 0; i <= n; i++) L.studs.Add(Vector2.Lerp(a, b, i / (float)n));
        }

        static void Path(Leaf L, List<Vector2> pts, float sp)
        {
            float acc = 0;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1]; float l = Vector2.Distance(a, b);
                while (acc <= l) { L.studs.Add(Vector2.Lerp(a, b, acc / l)); acc += sp; }
                acc -= l;
            }
        }

        static void Circle(Leaf L, Vector2 c, float r, int n) { for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; L.studs.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } }

        static void Star8(Leaf L, Vector2 c, float r, float sp)
        {
            for (int sq = 0; sq < 2; sq++)
                for (int k = 0; k < 4; k++)
                {
                    float a0 = sq * Mathf.PI / 4 + k * Mathf.PI / 2 + Mathf.PI / 4, a1 = a0 + Mathf.PI / 2;
                    Line(L, c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r, c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r, sp);
                }
        }

        static void Lozenge(Leaf L, Vector2 c, float rx, float ry, float sp)
        {
            Vector2[] d = { c + Vector2.up * ry, c + Vector2.right * rx, c + Vector2.down * ry, c + Vector2.left * rx };
            for (int k = 0; k < 4; k++) Line(L, d[k], d[(k + 1) % 4], sp);
        }

        static void Big(Leaf L, Vector2 p, float r) { L.bigStuds.Add(p.x); L.bigStuds.Add(p.y); L.bigStuds.Add(r); }

        /// <summary>Path following the leaf outline, inset (jambs move in, arc moves towards its centre).</summary>
        static List<Vector2> OutlinePath(Leaf L, float inset, bool arcOnly = false)
        {
            var pts = new List<Vector2>();
            float y0 = 0.16f + 0.03f;
            if (!L.arched)
            {
                float x = L.w / 2 - inset, top = L.h - inset;
                pts.Add(new Vector2(-x, y0)); pts.Add(new Vector2(-x, top)); pts.Add(new Vector2(x, top)); pts.Add(new Vector2(x, y0));
                return pts;
            }
            var g = L.g; float R = g.R - inset;
            float sA = Mathf.Atan2(g.spring - g.cy, g.r - inset);
            if (!arcOnly) pts.Add(new Vector2(-(g.r - inset), y0));
            int seg = 40;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(Mathf.PI - sA, sA, i / (float)seg);
                var p = new Vector2(Mathf.Cos(a) * R, g.cy + Mathf.Sin(a) * R);
                if (p.y < g.spring) p = new Vector2(Mathf.Sign(p.x) * (g.r - inset), g.spring);
                pts.Add(p);
            }
            if (!arcOnly) pts.Add(new Vector2(g.r - inset, y0));
            return pts;
        }

        // ------------------------------------------------------------------ the compositions
        static void Pattern(DoorDesign d, Leaf L, MeshBuilder mb)
        {
            float w = L.w, h = L.h, sp;
            switch (d.Pattern)
            {
                case StudPattern.Monumental:
                {
                    sp = 0.085f;
                    float band = h * 0.58f;
                    Rail(mb, L, band, 0.14f);
                    Path(L, OutlinePath(L, L.border * 0.5f), sp);
                    Path(L, OutlinePath(L, L.border + 0.07f), sp);
                    Line(L, new Vector2(-w / 2 + L.border, 0.08f), new Vector2(w / 2 - L.border, 0.08f), sp);
                    Line(L, new Vector2(-w / 2 + L.border, band), new Vector2(w / 2 - L.border, band), sp);
                    // khoukha
                    float kw = 0.95f, kh = 1.8f, kx = kw / 2;
                    Khoukha(mb, L, kw, kh);
                    Path(L, new List<Vector2> { new(-kx + 0.03f, 0.19f), new(-kx + 0.03f, kh - 0.03f), new(kx - 0.03f, kh - 0.03f), new(kx - 0.03f, 0.19f) }, sp);
                    // lower side panels: lozenge between rosettes
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        float cx = sx * (kx + (w / 2 - L.border - kx) * 0.5f);
                        float ry = (band - 0.3f) * 0.26f;
                        Lozenge(L, new Vector2(cx, band * 0.5f), 0.17f, ry, sp * 0.9f);
                        Big(L, new Vector2(cx, band * 0.5f), 0.03f);
                        Circle(L, new Vector2(cx, band * 0.5f + ry + 0.22f), 0.07f, 8);
                        Circle(L, new Vector2(cx, band * 0.5f - ry - 0.2f), 0.07f, 8);
                    }
                    // upper field: eight-pointed star (two interlaced squares), ring and boss
                    var sc = new Vector2(0, (band + h) * 0.5f + 0.05f);
                    float sr = Mathf.Min(w * 0.27f, (h - band) * 0.4f);
                    Star8(L, sc, sr, sp * 0.9f);
                    Circle(L, sc, sr * 0.48f, 16);
                    Big(L, sc, 0.045f);
                    foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
                        Big(L, sc + new Vector2(sx * (w / 2 - L.border - 0.2f), sy * (h - band) * 0.32f), 0.026f);
                    // tympanum: fan of rays and an echo of the arch
                    var ac = new Vector2(0, h + 0.05f);
                    for (int k = 1; k < 10; k++) { float a = Mathf.PI * k / 10f; Line(L, ac + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.2f, ac + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (L.g.R - L.border - 0.2f), sp * 1.1f); }
                    Big(L, ac, 0.04f);
                    break;
                }
                case StudPattern.Blue:
                {
                    sp = 0.068f;
                    float rail = 0.95f;
                    Rail(mb, L, rail, 0.1f);
                    float px = w / 2 - L.border - 0.05f;
                    RaisedPanel(mb, L, -px, 0.21f, px, rail - 0.1f);
                    Path(L, OutlinePath(L, L.border * 0.5f), sp);
                    Line(L, new Vector2(-px, rail), new Vector2(px, rail), sp);
                    Line(L, new Vector2(-px, 0.08f), new Vector2(px, 0.08f), sp);
                    Lozenge(L, new Vector2(0, (0.21f + rail - 0.1f) / 2), px * 0.62f, (rail - 0.31f) * 0.36f, sp * 0.8f);
                    Big(L, new Vector2(0, (0.21f + rail - 0.1f) / 2), 0.024f);
                    var c = new Vector2(0, rail + (h - rail) * 0.5f + 0.02f);
                    Circle(L, c, 0.21f, 16);
                    Star8(L, c, 0.14f, sp * 0.75f);
                    Big(L, c, 0.03f);
                    Path(L, OutlinePath(L, L.border + 0.1f, true), sp);
                    var ac = new Vector2(0, h);
                    for (int k = 1; k < 6; k++) { float a = Mathf.PI * k / 6f; Line(L, ac + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.08f, ac + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (L.g.R - L.border - 0.14f), sp); }
                    break;
                }
                case StudPattern.Ochre:
                {
                    sp = 0.075f;
                    float kw = 0.62f, kh = 1.5f;
                    Khoukha(mb, L, kw, kh);
                    Rail(mb, L, kh + 0.12f, 0.1f);
                    Path(L, OutlinePath(L, L.border * 0.5f), sp);
                    Path(L, new List<Vector2> { new(-kw / 2 + 0.03f, 0.19f), new(-kw / 2 + 0.03f, kh - 0.03f), new(kw / 2 - 0.03f, kh - 0.03f), new(kw / 2 - 0.03f, 0.19f) }, sp);
                    foreach (var sx in new[] { -1f, 1f }) Line(L, new Vector2(sx * (kw / 2 + 0.11f), 0.25f), new Vector2(sx * (kw / 2 + 0.11f), kh - 0.1f), sp);
                    // small arched niche motif (mihrab-like) above the rail, a common silhouette on doors
                    var mo = MedinaMeshes.ArchOutline(0.42f, 0.28f, 0.15f, 20);
                    var mp = new List<Vector2>(); for (int i = 1; i < mo.Count; i++) mp.Add(mo[i] + new Vector2(0, kh + 0.25f)); mp.Add(mo[0] + new Vector2(0, kh + 0.25f));
                    Path(L, mp, sp * 0.8f);
                    Big(L, new Vector2(0, kh + 0.45f), 0.026f);
                    Line(L, new Vector2(-w / 2 + L.border, 0.08f), new Vector2(w / 2 - L.border, 0.08f), sp);
                    break;
                }
                case StudPattern.GreenRect:
                {
                    sp = 0.07f;
                    float r1 = 0.8f, r2 = 1.55f, px = w / 2 - L.border - 0.05f;
                    Rail(mb, L, r1, 0.1f); Rail(mb, L, r2, 0.1f);
                    RaisedPanel(mb, L, -px, 0.21f, px, r1 - 0.1f);
                    RaisedPanel(mb, L, -px, r1 + 0.1f, px, r2 - 0.1f);
                    RaisedPanel(mb, L, -px, r2 + 0.1f, px, h - L.border - 0.05f);
                    Path(L, OutlinePath(L, L.border * 0.5f), sp);
                    foreach (var y in new[] { 0.08f, r1, r2 }) Line(L, new Vector2(-px, y), new Vector2(px, y), sp);
                    foreach (var (y0, y1) in new[] { (0.21f, r1 - 0.1f), (r1 + 0.1f, r2 - 0.1f), (r2 + 0.1f, h - L.border - 0.05f) })
                    {
                        var c = new Vector2(0, (y0 + y1) / 2);
                        Lozenge(L, c, px * 0.7f, (y1 - y0) * 0.38f, sp * 0.8f);
                        Big(L, c, 0.022f);
                    }
                    break;
                }
                case StudPattern.Aged:
                case StudPattern.AgedArched:
                {
                    // bare planked door: nail heads clench the planks to the battens behind
                    sp = 0.1f;
                    float top = L.arched ? L.g.spring - 0.12f : h - 0.25f;
                    foreach (var y in new[] { 0.22f, (0.22f + top) / 2f, top })
                        Line(L, new Vector2(-w / 2 + 0.06f, y), new Vector2(w / 2 - 0.06f, y), sp);
                    foreach (var sx in new[] { -1f, 1f })
                        Line(L, new Vector2(sx * (w / 2 - 0.05f), 0.12f), new Vector2(sx * (w / 2 - 0.05f), L.arched ? L.g.spring : h - 0.06f), 0.16f);
                    if (L.arched) Path(L, OutlinePath(L, 0.05f, true), 0.12f);
                    // grooves between planks (V-joints) to show the boards
                    for (int i = -3; i <= 3; i++)
                    {
                        float x = i * w / 7f;
                        mb.BevelBox(2, new Vector3(x, (L.arched ? L.g.Top : h) / 2 - 0.02f, -LeafT - 0.0005f), new Vector3(0.006f, (L.arched ? L.g.spring + Mathf.Sqrt(Mathf.Max(0, L.g.R * L.g.R - x * x)) - 0.04f : h - 0.04f) , 0.002f), 0, Quaternion.identity);
                    }
                    break;
                }
                case StudPattern.Artisan:
                {
                    sp = 0.06f;
                    Rail(mb, L, h * 0.45f, 0.1f);
                    float px = w / 2 - L.border - 0.04f;
                    RaisedPanel(mb, L, -px, 0.2f, px, h * 0.45f - 0.09f);
                    RaisedPanel(mb, L, -px, h * 0.45f + 0.09f, px, h - L.border - 0.04f);
                    Path(L, OutlinePath(L, L.border * 0.5f), sp);
                    Circle(L, new Vector2(0, h * 0.72f), 0.14f, 12); Big(L, new Vector2(0, h * 0.72f), 0.02f);
                    Lozenge(L, new Vector2(0, h * 0.25f), px * 0.6f, 0.2f, sp);
                    break;
                }
            }
        }

        static void Khoukha(MeshBuilder mb, Leaf L, float kw, float kh)
        {
            float b = 0.055f, z = -LeafT - MoldD / 2 + 0.001f;
            mb.BevelBox(0, new Vector3(-kw / 2 + b / 2, kh / 2, z), new Vector3(b, kh, MoldD), 0.007f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(kw / 2 - b / 2, kh / 2, z), new Vector3(b, kh, MoldD), 0.007f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(0, kh - b / 2, z), new Vector3(kw - 2 * b, b, MoldD), 0.007f, Quaternion.identity);
            // the small door's own opening gap
            mb.BevelBox(2, new Vector3(-kw / 2 - 0.004f, kh / 2, -LeafT - 0.001f), new Vector3(0.008f, kh, 0.002f), 0, Quaternion.identity);
            mb.BevelBox(2, new Vector3(kw / 2 + 0.004f, kh / 2, -LeafT - 0.001f), new Vector3(0.008f, kh, 0.002f), 0, Quaternion.identity);
            mb.BevelBox(2, new Vector3(0, kh + 0.004f, -LeafT - 0.001f), new Vector3(kw + 0.016f, 0.008f, 0.002f), 0, Quaternion.identity);
            L.raised.Add(new Rect(-kw / 2, 0, b, kh)); L.raised.Add(new Rect(kw / 2 - b, 0, b, kh)); L.raised.Add(new Rect(-kw / 2, kh - b, kw, b));
        }

        // ================================================================== metalwork
        static void PlaceMetal(DoorDesign d, Transform leaf)
        {
            float zf = -LeafT - MoldD;
            switch (d.Knocker)
            {
                case DoorKnocker.Ring:
                    PrefabFactory.Place(KnockerRing(d.Metal, d.Width > 1.2f ? 0.07f : 0.06f), leaf, new Vector3(d.Width * 0.24f, d.Pattern == StudPattern.Ochre ? 1.3f : 1.45f, zf));
                    break;
                case DoorKnocker.RingPair:
                    PrefabFactory.Place(KnockerRing(d.Metal, 0.11f), leaf, new Vector3(0.28f, 1.62f, zf));
                    PrefabFactory.Place(KnockerRing(d.Metal, 0.07f), leaf, new Vector3(0.28f, 1.12f, zf));
                    break;
                case DoorKnocker.Khamsa:
                    PrefabFactory.Place(KnockerKhamsa(d.Metal), leaf, new Vector3(0, 1.32f, zf + MoldD * 0.4f));
                    break;
            }
            if (d.BoxLock) PrefabFactory.Place(LockPlate("M_Iron_Aged"), leaf, new Vector3(-d.Width * 0.3f, 1.0f, -LeafT));
            if (d.DropHandle) PrefabFactory.Place(DropHandle(), leaf, new Vector3(-d.Width * 0.24f, d.BoxLock ? 1.32f : 1.05f, zf));
            if (d.StrapHinges)
                foreach (var y in new[] { 0.42f, (d.Arched ? d.Height - 0.25f : d.Height - 0.45f) })
                    PrefabFactory.Place(StrapHinge(d.Width * 0.55f), leaf, new Vector3(d.Width * 0.5f, y, -LeafT));
        }

        /// <summary>Stepped rosette backplate shared by knockers and handles.</summary>
        static Mesh PlateMesh => MedinaMeshes.Lathe("knocker_plate", new[] { new Vector2(1f, 0), new Vector2(0.95f, 0.15f), new Vector2(0.7f, 0.2f), new Vector2(0.62f, 0.4f), new Vector2(0.4f, 0.45f), new Vector2(0.25f, 0.7f), new Vector2(0, 0.75f) }, 20, false);

        public static GameObject KnockerRing(string metal, float radius) => PrefabFactory.Get("Doors/Parts", $"P_Knocker_Ring_{(int)(radius * 1000)}_{metal.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(1);
            // rosette backplate
            mb.AddMesh(0, PlateMesh,
                Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(radius * 0.62f, 0.035f, radius * 0.62f)));
            // pin and ring
            mb.AddMesh(0, MedinaMeshes.Torus("knocker_eye", 0.5f, 0.17f, 16, 8), Matrix4x4.TRS(new Vector3(0, -radius * 0.08f, -0.03f), Quaternion.Euler(0, 90, 0), Vector3.one * radius * 0.4f));
            mb.AddMesh(0, MedinaMeshes.Torus("knocker_ring", 1f, 0.13f, 32, 10), Matrix4x4.TRS(new Vector3(0, -radius - radius * 0.05f, -0.035f), Quaternion.Euler(8, 0, 0), Vector3.one * radius));
            // striking boss where the ring falls
            mb.AddMesh(0, StudMesh, Matrix4x4.TRS(new Vector3(0, -radius * 2.05f, 0), Quaternion.Euler(-90, 0, 0), new Vector3(radius * 0.3f, radius * 0.25f, radius * 0.3f)));
            mb.ToObject("Knocker", root.transform, $"knocker_ring_{(int)(radius * 1000)}", new[] { M(metal) });
            return root;
        });

        /// <summary>Hand-shaped knocker (khamsa), used on doors across the Maghreb including Tunisia. Stylised.</summary>
        public static GameObject KnockerKhamsa(string metal) => PrefabFactory.Get("Doors/Parts", $"P_Knocker_Khamsa_{metal.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(1);
            var cyl = MedinaKit.CylinderMesh; var sph = MedinaKit.SphereMesh;
            mb.AddMesh(0, PlateMesh, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(0.04f, 0.03f, 0.04f)));
            // hinge cuff
            mb.AddMesh(0, cyl, Matrix4x4.TRS(new Vector3(0, -0.012f, -0.022f), Quaternion.Euler(0, 0, 90), new Vector3(0.022f, 0.028f, 0.022f)));
            // tilted hand hanging from the cuff
            var tilt = Quaternion.Euler(12, 0, 0);
            Vector3 H(Vector3 p) => tilt * p + new Vector3(0, -0.012f, -0.024f);
            mb.BevelBox(0, H(new Vector3(0, -0.06f, 0)), new Vector3(0.058f, 0.075f, 0.016f), 0.006f, tilt);
            mb.BevelBox(0, H(new Vector3(0, -0.02f, 0)), new Vector3(0.05f, 0.016f, 0.02f), 0.004f, tilt); // bracelet
            float[] fx = { -0.021f, -0.007f, 0.007f, 0.021f }; float[] fl = { 0.042f, 0.052f, 0.054f, 0.046f };
            for (int i = 0; i < 4; i++)
                mb.AddMesh(0, cyl, Matrix4x4.TRS(H(new Vector3(fx[i], -0.0975f - fl[i] / 2, 0)), tilt, new Vector3(0.0135f, fl[i] / 2, 0.0135f)));
            mb.AddMesh(0, cyl, Matrix4x4.TRS(H(new Vector3(0.037f, -0.075f, -0.004f)), tilt * Quaternion.Euler(0, 0, 35), new Vector3(0.014f, 0.02f, 0.014f)));
            mb.AddMesh(0, sph, Matrix4x4.TRS(H(new Vector3(0, -0.152f, -0.008f)), Quaternion.identity, Vector3.one * 0.032f)); // ball held in the fingers
            mb.AddMesh(0, StudMesh, Matrix4x4.TRS(new Vector3(0, -0.175f, 0.02f), Quaternion.Euler(-90, 0, 0), new Vector3(0.022f, 0.018f, 0.022f)));
            mb.ToObject("Knocker_Khamsa", root.transform, "knocker_khamsa", new[] { M(metal) });
            return root;
        });

        public static GameObject LockPlate(string metal) => PrefabFactory.Get("Doors/Parts", $"P_LockPlate_{metal.Replace("M_", "")}", () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(2);
            mb.BevelBox(0, new Vector3(0, 0, -0.006f), new Vector3(0.15f, 0.22f, 0.012f), 0.004f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(0, 0.0f, -0.014f), new Vector3(0.11f, 0.17f, 0.006f), 0.003f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
                mb.AddMesh(0, StudMesh, Matrix4x4.TRS(new Vector3(sx * 0.06f, sy * 0.095f, -0.012f), Quaternion.Euler(-90, 0, 0), new Vector3(0.012f, 0.01f, 0.012f)));
            mb.AddMesh(1, MedinaKit.CylinderMesh, Matrix4x4.TRS(new Vector3(0, 0.02f, -0.018f), Quaternion.Euler(90, 0, 0), new Vector3(0.022f, 0.002f, 0.022f)));
            mb.BevelBox(1, new Vector3(0, -0.005f, -0.018f), new Vector3(0.01f, 0.04f, 0.004f), 0, Quaternion.identity);
            mb.ToObject("Lock", root.transform, "lock_plate", new[] { M(metal), M("M_Recess_Dark") });
            return root;
        });

        public static GameObject DropHandle() => PrefabFactory.Get("Doors/Parts", "P_DropHandle_Bronze", () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(1);
            mb.AddMesh(0, PlateMesh, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(0.035f, 0.03f, 0.035f)));
            mb.AddMesh(0, MedinaMeshes.Torus("knocker_ring", 1f, 0.13f, 32, 10), Matrix4x4.TRS(new Vector3(0, -0.035f, -0.02f), Quaternion.Euler(5, 0, 0), Vector3.one * 0.035f));
            mb.ToObject("Handle", root.transform, "drop_handle", new[] { M("M_Bronze_Aged") });
            return root;
        });

        /// <summary>Wrought-iron strap hinge (pivot at the hinge edge, strap runs towards -X).</summary>
        public static GameObject StrapHinge(float length) => PrefabFactory.Get("Doors/Parts", $"P_StrapHinge_{(int)(length * 100)}", () =>
        {
            var root = new GameObject();
            var mb = new MeshBuilder(1);
            mb.BevelBox(0, new Vector3(-length / 2, 0, -0.005f), new Vector3(length, 0.05f, 0.009f), 0.003f, Quaternion.identity);
            mb.AddMesh(0, MedinaKit.CylinderMesh, Matrix4x4.TRS(new Vector3(-length, 0, -0.005f), Quaternion.Euler(90, 0, 0), new Vector3(0.075f, 0.0045f, 0.075f)));
            mb.AddMesh(0, MedinaKit.CylinderMesh, Matrix4x4.TRS(new Vector3(0.0f, 0, -0.012f), Quaternion.identity, new Vector3(0.026f, 0.04f, 0.026f)));
            for (int i = 0; i < 4; i++)
                mb.AddMesh(0, StudMesh, Matrix4x4.TRS(new Vector3(-0.07f - i * (length - 0.1f) / 3f, 0, -0.01f), Quaternion.Euler(-90, 0, 0), new Vector3(0.011f, 0.009f, 0.011f)));
            mb.ToObject("Hinge", root.transform, $"strap_hinge_{(int)(length * 100)}", new[] { M("M_Iron_Aged") });
            return root;
        });

        // ================================================================== artisan sign
        static void BuildSign(DoorDesign d, Transform parent)
        {
            var mb = new MeshBuilder(3); // iron, wood, sign face
            float x = d.Width * 0.5f + d.Band + 0.25f, y = d.Height + 0.75f;
            mb.BevelBox(0, new Vector3(x, y, -0.4f), new Vector3(0.025f, 0.025f, 0.8f), 0.004f, Quaternion.identity);
            mb.BevelBox(0, new Vector3(x, y - 0.12f, -0.2f), new Vector3(0.018f, 0.018f, 0.42f), 0.003f, Quaternion.Euler(-28, 0, 0));
            mb.AddMesh(0, MedinaMeshes.Torus("sign_scroll", 1f, 0.12f, 20, 6), Matrix4x4.TRS(new Vector3(x, y - 0.06f, -0.07f), Quaternion.Euler(0, 90, 0), Vector3.one * 0.05f));
            foreach (var z in new[] { -0.2f, -0.66f })
                mb.AddMesh(0, MedinaKit.CylinderMesh, Matrix4x4.TRS(new Vector3(x, y - 0.07f, z), Quaternion.identity, new Vector3(0.006f, 0.07f, 0.006f)));
            float bw = 0.62f, bh = 0.32f, bz = -0.43f, by = y - 0.14f - bh / 2;
            mb.BevelBox(1, new Vector3(x, by, bz), new Vector3(0.03f, bh + 0.05f, bw + 0.05f), 0.008f, Quaternion.identity);
            var face = new List<Vector3> { new(x - 0.016f, by - bh / 2, bz - bw / 2), new(x - 0.016f, by - bh / 2, bz + bw / 2), new(x - 0.016f, by + bh / 2, bz + bw / 2), new(x - 0.016f, by + bh / 2, bz - bw / 2) };
            mb.Poly(2, face, Vector3.left, new[] { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) });
            var back = new List<Vector3>(); foreach (var p in face) back.Add(p + new Vector3(0.032f, 0, 0));
            mb.Poly(2, back, Vector3.right, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            mb.ToObject("TradeSign", parent, $"door_{d.Id}_sign", new[] { M("M_Iron_Aged"), M("M_WoodAged"), M(d.Sign) });
        }
    }
}

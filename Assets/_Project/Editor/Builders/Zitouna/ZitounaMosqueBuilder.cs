using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static PortesDeTunisie.EditorTools.MedinaKit;
using static PortesDeTunisie.EditorTools.ZitounaKit;
using static PortesDeTunisie.EditorTools.ZitounaLayout;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// The Great Mosque of Zitouna (Jamaa ez-Zitouna), as a respectful game-scale adaptation for an 18th-century setting.
    ///
    /// Documented features reproduced (see Docs/Milestone5_Zitouna.md for sources):
    ///   - the eastern facade is the mosque's only external facade, fronted by an arcaded loggia added in 1637,
    ///     raised above the street and reached by steps;
    ///   - a trapezoidal courtyard (sahn) paved with re-used antique marble slabs, with wells, surrounded by galleries;
    ///   - the southern gallery in front of the prayer hall (Zirid restoration, 990-995) on re-used antique columns, with
    ///     the ribbed Qubbat al-Bahw dome (991) over its central bay: octagonal drum on a square base, ablaq stonework;
    ///   - the hypostyle prayer hall (Aghlabid, 9th c.) of about 160 re-used antique columns, horseshoe arches perpendicular
    ///     to the qibla wall, a wider central aisle, timber ceiling. The player enters it through its open doors.
    ///   - orientation: prayer hall to the south, minaret at the north-west corner of the courtyard.
    /// Artistic adaptations: reduced dimensions and column count; plain capitals on the courtyard galleries (rebuilt in the
    /// 17th and 19th c., the present Italian marble columns date from the mid-19th c. and are therefore not shown).
    /// Reconstruction: the pre-1894 minaret (first attested 1438-39, Hafsid) is known mainly from old photographs as a
    /// cuboid tower topped by an arcaded gallery and a polygonal lantern; its proportions and details here are interpretive.
    /// No inscriptions, mihrab decoration or other sacred elements are invented.
    /// </summary>
    public static class ZitounaMosqueBuilder
    {
        static Material M(string n) => ZitounaMaterials.Get(n);
        const float PY = PlatformY;
        const float SY = PY + 0.12f;                                  // raised floor of the galleries
        const float SouthColTop = SY + 3.0f, SouthTop = PY + 6.0f;    // Zirid gallery, taller
        const float GalColTop = SY + 2.7f, GalTop = PY + 5.0f;        // other courtyard galleries
        const float HallColTop = PY + 3.6f, HallTop = PY + 7.0f;      // prayer hall
        const float EastWallTop = PY + 6.8f;
        static readonly string[] Spolia = { "M_Marble", "M_Marble_Grey", "M_Marble_Rose", "M_Marble", "M_Marble_Green", "M_Marble_Grey" };
        static readonly string[] GalleryMarble = { "M_Marble", "M_Marble", "M_Marble_Grey" };

        public static Vector3 DomeCentre => new(-11.5f, SouthTop, DomeZ);
        public static Vector3 MinaretBase => new(MinaretXZ.x, 0, MinaretXZ.y);
        public static float MinaretTop { get; private set; }

        public static Transform Build(Transform q)
        {
            var root = Group("Zitouna_Mosque", q).transform;
            BuildBase(Group("Base_And_Steps", root).transform);
            BuildLoggia(Group("Loggia_East_1637", root).transform);
            BuildEastWall(Group("East_Wall", root).transform);
            BuildCourtyard(Group("Courtyard_Sahn", root).transform);
            BuildGalleries(Group("Galleries", root).transform);
            BuildPrayerHall(Group("PrayerHall", root).transform);
            BuildDome(Group("Qubbat_al_Bahw", root).transform);
            BuildMinaret(Group("Minaret_Pre1894_Reconstruction", root).transform);
            return root;
        }

        // ================================================================== podium and steps
        static void BuildBase(Transform g)
        {
            float x0 = QiblaX - 0.8f, x1 = MinaretXZ.x + MinaretSide / 2, z0 = LoggiaZ0, z1 = WestWallZ + 1.5f;
            Box("Podium", g, new Vector3(x1 - x0, PY, z1 - z0), M("M_MarbleSlabs"), new Vector3((x0 + x1) / 2, PY / 2, (z0 + z1) / 2), null, true);
            float sw = 12f, depth = (StepsZ1 - StepsZ0) / StepCount;
            var steps = new MeshBuilder(2);
            for (int i = 0; i < StepCount; i++)
            {
                float h = (i + 1) * StepRise, z = StepsZ0 + i * depth;
                steps.BevelBox(0, new Vector3(0, h / 2, z + depth / 2 + 0.01f), new Vector3(sw, h, depth + 0.02f), 0.012f, Quaternion.identity);
                steps.BevelBox(1, new Vector3(0, h - 0.015f, z + 0.04f), new Vector3(sw + 0.02f, 0.03f, 0.08f), 0.008f, Quaternion.identity); // worn marble nosing
            }
            var st = steps.ToObject("Steps", g, "zit_steps", new[] { M("M_Stone_Kadhal"), M("M_Marble") });
            for (int i = 0; i < StepCount; i++)
            {
                float h = (i + 1) * StepRise, z = StepsZ0 + i * depth;
                var bc = st.AddComponent<BoxCollider>(); bc.center = new Vector3(0, h / 2, z + depth / 2); bc.size = new Vector3(sw, h, depth);
            }
            // stone cheeks flanking the flight of steps, with glazed jars
            foreach (var sx in new[] { -1f, 1f })
            {
                float cw = ForeHalf - sw / 2;
                var cheek = new MeshBuilder(1);
                cheek.BevelBox(0, new Vector3(sx * (sw / 2 + cw / 2), (PY + 0.35f) / 2, (StepsZ0 + StepsZ1) / 2), new Vector3(cw, PY + 0.35f, StepsZ1 - StepsZ0), 0.02f, Quaternion.identity);
                cheek.BevelBox(0, new Vector3(sx * (sw / 2 + cw / 2), PY + 0.38f, (StepsZ0 + StepsZ1) / 2), new Vector3(cw + 0.08f, 0.07f, StepsZ1 - StepsZ0 + 0.08f), 0.015f, Quaternion.identity);
                var go = cheek.ToObject(sx < 0 ? "Cheek_L" : "Cheek_R", g, $"zit_cheek_{(sx < 0 ? "L" : "R")}", new[] { M("M_Kadhal") }, false);
                var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(sx * (sw / 2 + cw / 2), (PY + 0.4f) / 2, (StepsZ0 + StepsZ1) / 2); bc.size = new Vector3(cw, PY + 0.4f, StepsZ1 - StepsZ0);
                PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.2f, "M_Glaze_Green"), g, new Vector3(sx * (sw / 2 + cw / 2), PY + 0.41f, (StepsZ0 + StepsZ1) / 2));
            }
        }

        // ================================================================== loggia (1637)
        static void BuildLoggia(Transform g)
        {
            float lineZ = LoggiaZ0 + 0.35f;
            var f = Frame(g, "Arcade", new Vector3(0, 0, lineZ), Vector3.back);
            var sup = new List<Support> { Pier(-8.35f, 0.5f), Pier(8.35f, 0.5f) };
            foreach (var x in new[] { -6f, -3.6f, -1.2f, 1.2f, 3.6f, 6f }) sup.Add(Col(x));
            Arcade(f, "Loggia", sup, PY, PY + LoggiaColH, PY + LoggiaTop, 0.5f, 0.1f, M("M_Plaster_Mosque"), M("M_Stone_Light"), GalleryMarble, 1, true, false, 1637);
            float top = PY + LoggiaTop, d = EastWallZ0 - lineZ + 0.25f, zc = lineZ - 0.25f + d / 2;
            Box("Roof", g, new Vector3(17.2f, 0.26f, d), M("M_Plaster_Mosque"), new Vector3(0, top + 0.13f, zc));
            Box("Cornice", g, new Vector3(17.4f, 0.14f, 0.36f), M("M_Plaster_Mosque"), new Vector3(0, top + 0.31f, lineZ - 0.2f));
            Box("Parapet", g, new Vector3(17.2f, 0.42f, 0.26f), M("M_Plaster_Mosque"), new Vector3(0, top + 0.47f, lineZ - 0.1f));
            var beams = new MeshBuilder(1);
            for (float x = -8.1f; x <= 8.11f; x += 0.55f)
                beams.BevelBox(0, new Vector3(x, top - 0.08f, zc + 0.1f), new Vector3(0.12f, 0.16f, d - 0.3f), 0.01f, Quaternion.identity);
            beams.BevelBox(0, new Vector3(0, top - 0.2f, lineZ + 0.32f), new Vector3(16.6f, 0.22f, 0.16f), 0.01f, Quaternion.identity);
            beams.ToObject("CeilingBeams", g, "zit_loggia_beams", new[] { M("M_WoodAged") });
            Box("Ceiling", g, new Vector3(17f, 0.03f, d - 0.2f), M("M_Ceiling_Wood"), new Vector3(0, top - 0.005f, zc + 0.1f));
            // two lanterns hang in the loggia
            foreach (var x in new[] { -4.8f, 4.8f }) PrefabFactory.Place(MedinaProps.Lantern(false, 0.5f), g, new Vector3(x, top - 0.16f, lineZ + 1.2f));
        }

        // ================================================================== eastern wall, the only external facade
        static void BuildEastWall(Transform g)
        {
            float x0 = QiblaX - 0.8f, x1 = MinaretXZ.x + MinaretSide / 2, L = x1 - x0, cx = (x0 + x1) / 2;
            var f = Frame(g, "Wall", new Vector3(cx, 0, EastWallZ0), Vector3.back);
            float t = EastWallZ1 - EastWallZ0;
            var doors = new[] { (x: 0f, w: 2.2f, s: 3.0f, hs: 0.15f, main: true), (x: -4.8f, w: 1.4f, s: 2.35f, hs: 0.12f, main: false), (x: 4.8f, w: 1.4f, s: 2.35f, hs: 0.12f, main: false) };
            var ops = doors.Select(d => new MedinaFacade.Opening { cx = d.x - cx, bottom = PY, width = d.w, spring = d.s, arched = true, hs = d.hs, reveal = t, revealSub = 1 }).ToList();
            DoubleWall(f, "zit_eastwall", L, 0, EastWallTop, t, ops, M("M_Plaster_Mosque"), M("M_Stone_Light"));
            MedinaFacade.Grime(f, L, EastWallTop, 0f, 0f, ops, 1637);
            Box("Cornice", f, new Vector3(L, 0.2f, t + 0.3f), M("M_Plaster_Mosque"), new Vector3(0, EastWallTop + 0.1f, t / 2 - 0.15f));
            Box("Parapet", f, new Vector3(L, 0.5f, 0.3f), M("M_Plaster_Mosque"), new Vector3(0, EastWallTop + 0.45f, 0.1f));
            foreach (var d in doors)
            {
                var dg = Group(d.main ? "MainDoor" : "SideDoor", f, new Vector3(d.x - cx, PY, 0)).transform;
                var mb = new MeshBuilder(3);
                MedinaMasonry.Arch(mb, d.w, d.s, d.hs, d.main ? 0.32f : 0.22f, d.main ? 0.1f : 0.07f, d.main ? 13 : 9, d.main, d.main, d.main ? 991 : 37);
                mb.ToObject("StoneFrame", dg, $"zit_eastdoor_{(d.main ? "main" : "side")}", new[] { M("M_Stone_Light"), M("M_Stone_Dark"), M("M_Mortar") });
                OpenLeaves(dg, d.w, d.s, t, "M_WoodAged_Dark", d.main ? 7 : 5);
                if (d.main) BuildMainPortal(dg, d.w, d.s, d.hs);
            }
            // colliders: solid wall between the doorways
            var xs = new List<float> { x0 };
            foreach (var d in doors.OrderBy(d => d.x)) { xs.Add(d.x - d.w / 2); xs.Add(d.x + d.w / 2); }
            xs.Add(x1);
            for (int i = 0; i < xs.Count; i += 2)
            {
                var c = Group("Collider", g, new Vector3((xs[i] + xs[i + 1]) / 2, 4f, EastWallZ0 + t / 2)).AddComponent<BoxCollider>();
                c.size = new Vector3(xs[i + 1] - xs[i], 8f, t);
            }
        }

        /// <summary>
        /// Milestone 6: the main door of the eastern facade dressed as the monument's entrance, distinct from every shop and house door.
        /// Artistic reconstruction (stated in Docs/Milestone6_Accessibility_Entrances.md): a rectangular alfiz of dressed stone around the
        /// ablaq horseshoe arch, a pair of re-used marble columns carrying the springing (spolia, as in the prayer hall and the
        /// Zirid gallery), a wide marble threshold slab, a large lantern in the loggia bay in front of the door and a warm,
        /// unshadowed fill light. No inscription, no sacred decoration. Nothing enters the 2.2 m opening.
        /// </summary>
        static void BuildMainPortal(Transform dg, float w, float spring, float hs)
        {
            var geo = MedinaMasonry.ArchGeo.From(w, spring, hs);
            var p = Group("Monumental_Portal", dg).transform;
            // alfiz (kept under the loggia ceiling beams, which reach the wall at y = LoggiaTop - 0.16)
            var mb = new MeshBuilder(3);
            float alfizTop = Mathf.Min(geo.Top + 0.34f + 0.1f, LoggiaTop - 0.24f);
            MedinaMasonry.Alfiz(mb, geo.R + 0.34f + 0.05f, alfizTop, 0.22f, 0.07f, 1637);
            mb.ToObject("Alfiz", p, "zit_portal_alfiz", new[] { M("M_Stone_Light"), M("M_Stone_Kadhal"), M("M_Mortar") });
            // a slender band of dark stone just inside the alfiz, framing the spandrels
            var band = new MeshBuilder(1);
            float bh = geo.R + 0.34f;
            band.BevelBox(0, new Vector3(0, alfizTop - 0.06f, -0.03f), new Vector3(2 * bh, 0.07f, 0.04f), 0.01f, Quaternion.identity);
            band.ToObject("Band", p, "zit_portal_band", new[] { M("M_Stone_Dark") });
            // twin spolia columns under the springing, half engaged in the jambs
            foreach (var sx in new[] { -1f, 1f })
                PrefabFactory.Place(ZitounaKit.Column(sx < 0 ? "M_Marble_Rose" : "M_Marble_Grey", 0, spring - 0.02f), p, new Vector3(sx * (w / 2 + 0.22f), 0, -0.16f));
            // marble threshold slab (3 cm: walkable, no step)
            Box("Threshold", p, new Vector3(w + 0.9f, 0.03f, 0.7f), M("M_Marble"), new Vector3(0, 0.015f, -0.3f));
            // a large lantern in the central bay of the loggia, on the axis of the door, and a warm fill light on the portal
            PrefabFactory.Place(MedinaProps.Lantern(false, 0.45f), p, new Vector3(0, LoggiaTop - 0.18f, -1.5f));
            PointLight("PortalGlow", p, new Vector3(0, 2.6f, -1.6f), new Color(1f, 0.78f, 0.52f), 1.3f, 5.5f);
        }

        /// <summary>Wall seen from both sides: front (facing the frame's -Z) and a mirrored inner face at z = depth.</summary>
        static void DoubleWall(Transform f, string key, float L, float y0, float y1, float depth, List<MedinaFacade.Opening> ops, Material wall, Material reveal)
        {
            MedinaFacade.Wall(f, key + "_f", L, y0, y1, depth, 0f, ops, wall, reveal, false, false);
            var back = Group("InnerFace", f, new Vector3(0, 0, depth), Quaternion.Euler(0, 180, 0)).transform;
            MedinaFacade.Wall(back, key + "_b", L, y0, y1, 0.002f, 0f, ops.Select(o => { var m = o; m.cx = -o.cx; m.reveal = 0.002f; return m; }).ToList(), wall, reveal, false, false);
        }

        /// <summary>Studded wooden door leaves swung open inwards, folded against the reveals (pivot = opening bottom centre).</summary>
        static void OpenLeaves(Transform parent, float w, float h, float revealDepth, string wood, int seed)
        {
            var mb = new MeshBuilder(2);
            float lw = w / 2f - 0.02f;
            foreach (var sx in new[] { -1f, 1f })
            {
                float x = sx * (w / 2f - 0.05f);
                float zc = 0.12f + lw / 2f;
                mb.BevelBox(0, new Vector3(x, h / 2f, zc), new Vector3(0.07f, h - 0.04f, lw), 0.012f, Quaternion.identity);
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 3; c++)
                    {
                        float yy = 0.3f + r * (h - 0.6f) / 6f, zz = 0.12f + 0.12f + c * (lw - 0.24f) / 2f;
                        mb.BevelBox(1, new Vector3(x - sx * 0.04f, yy, zz), new Vector3(0.02f, 0.035f, 0.035f), 0.008f, Quaternion.identity);
                    }
            }
            mb.ToObject("Leaves_Open", parent, $"zit_leaves_{w:0.00}_{h:0.00}_{wood}".Replace(',', '.'), new[] { M(wood), M("M_Iron_Aged") });
        }

        // ================================================================== courtyard
        static void BuildCourtyard(Transform g)
        {
            // raised gallery floors (non overlapping), the open court keeps the podium's antique marble slabs
            float e = 0.35f;
            var fl = new MeshBuilder(1);
            void Floor(float xa, float xb, float za, float zb) => fl.BevelBox(0, new Vector3((xa + xb) / 2, PY + 0.06f, (za + zb) / 2), new Vector3(xb - xa, 0.12f, zb - za), 0.01f, Quaternion.identity);
            Floor(PrayerWallX, NorthWallX, EastWallZ1, CourtZ0 + e);                          // east gallery
            Floor(PrayerWallX, MinaretXZ.x - MinaretSide / 2, CourtZ1 - e, WestWallZ);       // west gallery
            Floor(PrayerWallX, SouthArcadeX + e, CourtZ0 + e, CourtZ1 - e);                   // south (Zirid) gallery
            Floor(NorthArcadeX - e, NorthWallX, CourtZ0 + e, MinaretXZ.y - MinaretSide / 2);  // north gallery
            var fgo = fl.ToObject("GalleryFloors", g, "zit_gallery_floors", new[] { M("M_Flagstone") });
            foreach (var r in new[] { (PrayerWallX, NorthWallX, EastWallZ1, CourtZ0 + e), (PrayerWallX, MinaretXZ.x - MinaretSide / 2, CourtZ1 - e, WestWallZ), (PrayerWallX, SouthArcadeX + e, CourtZ0 + e, CourtZ1 - e), (NorthArcadeX - e, NorthWallX, CourtZ0 + e, MinaretXZ.y - MinaretSide / 2) })
            {
                var bc = fgo.AddComponent<BoxCollider>(); bc.center = new Vector3((r.Item1 + r.Item2) / 2, PY + 0.06f, (r.Item3 + r.Item4) / 2); bc.size = new Vector3(r.Item2 - r.Item1, 0.12f, r.Item4 - r.Item3);
            }
            // wells of the cisterns beneath the courtyard: marble well-heads grooved by ropes
            var wellProfile = new[] { new Vector2(0.28f, 0), new Vector2(0.42f, 0), new Vector2(0.44f, 0.05f), new Vector2(0.4f, 0.12f), new Vector2(0.41f, 0.52f), new Vector2(0.45f, 0.56f), new Vector2(0.44f, 0.62f), new Vector2(0.3f, 0.62f), new Vector2(0.28f, 0.55f), new Vector2(0.28f, 0f) };
            foreach (var p in new[] { new Vector3(-3.2f, PY, 47.8f), new Vector3(3.4f, PY, 59.4f) })
            {
                var w = Group("WellHead", g, p).transform;
                Mesh("Ring", w, MedinaMeshes.Lathe("zit_wellhead", wellProfile, 32, false, false), M("M_Marble"), Vector3.zero);
                Cylinder("Dark", w, 0.28f, 0.02f, M("M_Recess_Dark"), new Vector3(0, 0.45f, 0));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 71f;
                    Box("RopeGroove", w, new Vector3(0.025f, 0.05f, 0.12f), M("M_Marble_Grey"), Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 0.36f) + Vector3.up * 0.6f, new Vector3(0, a, 0));
                }
                var cc = w.gameObject.AddComponent<CapsuleCollider>(); cc.radius = 0.45f; cc.height = 1.4f; cc.center = new Vector3(0, 0.6f, 0);
            }
            // drain of the courtyard (rain water was collected in cisterns)
            Box("Drain", g, new Vector3(0.5f, 0.02f, 0.5f), M("M_Stone_Kadhal"), new Vector3(0f, PY + 0.008f, DomeZ));
            for (int i = 0; i < 5; i++) Box("DrainSlot", g, new Vector3(0.38f, 0.022f, 0.025f), M("M_Recess_Dark"), new Vector3(0f, PY + 0.01f, DomeZ - 0.16f + i * 0.08f));
        }

        // ================================================================== galleries around the courtyard
        static void BuildGalleries(Transform g)
        {
            float pierW = 0.7f;
            // ---- southern gallery (Zirid, 990-995): re-used antique columns, wider central bay under the dome
            {
                var f = Frame(g, "South_Zirid", new Vector3(SouthArcadeX, 0, 0), Vector3.right);
                var lines = AisleLines().Where(z => z > CourtZ0 + 0.1f && z < CourtZ1 - 0.1f).ToList();
                var sup = new List<Support> { Ghost(Along(f, new Vector3(SouthArcadeX, 0, CourtZ0)), pierW), Ghost(Along(f, new Vector3(SouthArcadeX, 0, CourtZ1)), pierW) };
                foreach (var z in lines) sup.Add(Col(Along(f, new Vector3(SouthArcadeX, 0, z))));
                Arcade(f, "SouthGallery", sup, SY, SouthColTop, SouthTop, 0.55f, 0.14f, M("M_Plaster_Mosque"), M("M_Stone_Light"), Spolia, 0, true, false, 995);
                // transverse arches across the central bay carry the square base of the dome
                foreach (var z in new[] { DomeZ - CentralAisle / 2, DomeZ + CentralAisle / 2 })
                {
                    var tf = Frame(g, "Transverse", new Vector3(0, 0, z), Vector3.back);
                    Arcade(tf, $"Transverse_{z:0}", new List<Support> { Ghost(SouthArcadeX - 0.1f, 0.4f), Ghost(PrayerWallX + 0.2f, 0.4f) }, SY, SouthColTop, SouthTop, 0.5f, 0.1f, M("M_Plaster_Mosque"), M("M_Stone_Light"), Spolia, 0, false, false, 7);
                }
                RoofSlab(g, "Roof_South_1", PrayerWallX, SouthArcadeX + 0.28f, CourtZ0 - 0.35f, DomeZ - CentralAisle / 2 - 0.25f, SouthTop);
                RoofSlab(g, "Roof_South_2", PrayerWallX, SouthArcadeX + 0.28f, DomeZ + CentralAisle / 2 + 0.25f, CourtZ1 + 0.35f, SouthTop);
                CornerBlock(g, new Vector3(SouthArcadeX, 0, CourtZ0), GalColTop, SouthTop + 0.26f);
                CornerBlock(g, new Vector3(SouthArcadeX, 0, CourtZ1), GalColTop, SouthTop + 0.26f);
                Parapet(g, "Parapet_South", new Vector3(SouthArcadeX, SouthTop + 0.26f, DomeZ), new Vector3(0.3f, 0.55f, CourtZ1 - CourtZ0 + 0.7f));
            }
            // ---- northern gallery
            {
                var f = Frame(g, "North", new Vector3(NorthArcadeX, 0, 0), Vector3.left);
                var sup = new List<Support> { Ghost(Along(f, new Vector3(NorthArcadeX, 0, CourtZ0)), pierW), Ghost(Along(f, new Vector3(NorthArcadeX, 0, CourtZ1)), pierW) };
                for (int i = 1; i < 8; i++) sup.Add(Col(Along(f, new Vector3(NorthArcadeX, 0, CourtZ0 + i * 3f))));
                Arcade(f, "NorthGallery", sup, SY, GalColTop, GalTop, 0.5f, 0.1f, M("M_Plaster_Mosque"), M("M_Stone_Light"), GalleryMarble, 1, true, false, 1700);
                RoofSlab(g, "Roof_North", NorthArcadeX - 0.26f, NorthWallX, CourtZ0 - 0.35f, MinaretXZ.y - MinaretSide / 2, GalTop);
                Parapet(g, "Parapet_North", new Vector3(NorthArcadeX, GalTop + 0.26f, (CourtZ0 + CourtZ1) / 2), new Vector3(0.3f, 0.55f, CourtZ1 - CourtZ0 + 0.7f));
            }
            // ---- eastern and western galleries (7 bays, central arch on the axis of the main door)
            foreach (var east in new[] { true, false })
            {
                float z = east ? CourtZ0 : CourtZ1;
                var f = Frame(g, east ? "East" : "West", new Vector3(0, 0, z), east ? Vector3.forward : Vector3.back);
                var sup = new List<Support> { Pier(Along(f, new Vector3(-CourtHalfX, 0, z)), pierW), Pier(Along(f, new Vector3(CourtHalfX, 0, z)), pierW) };
                for (int i = 1; i < 7; i++) sup.Add(Col(Along(f, new Vector3(-CourtHalfX + i * (2 * CourtHalfX) / 7f, 0, z))));
                Arcade(f, east ? "EastGallery" : "WestGallery", sup, SY, GalColTop, GalTop, 0.5f, 0.1f, M("M_Plaster_Mosque"), M("M_Stone_Light"), GalleryMarble, 1, true, false, east ? 1650 : 1680);
                if (east) RoofSlab(g, "Roof_East", PrayerWallX, NorthWallX, EastWallZ1, CourtZ0 + 0.26f, GalTop);
                else RoofSlab(g, "Roof_West", PrayerWallX, MinaretXZ.x - MinaretSide / 2, CourtZ1 - 0.26f, WestWallZ, GalTop);
                Parapet(g, east ? "Parapet_East" : "Parapet_West", new Vector3(0, GalTop + 0.26f, z), new Vector3(2 * CourtHalfX + 0.7f, 0.55f, 0.3f));
            }
            // ---- outer walls of the galleries
            {
                // north wall, with two closed doors to the street outside
                float za = EastWallZ1, zb = MinaretXZ.y - MinaretSide / 2, L = zb - za;
                var f = Frame(g, "NorthWall", new Vector3(NorthWallX, 0, (za + zb) / 2), Vector3.left);
                var d = MedinaDoors.Designs["03_AgedArched"];
                var ops = new List<MedinaFacade.Opening>();
                foreach (var z in new[] { 46.1f, 60.5f }) { var o = MedinaDoors.OpeningFor(d, Along(f, new Vector3(NorthWallX, 0, z))); o.bottom = SY; ops.Add(o); }
                MedinaFacade.Wall(f, "zit_northwall", L, 0, GalTop + 0.8f, 0.8f, 0f, ops, M("M_Plaster_Mosque"), M("M_Stone_Kadhal"));
                foreach (var o in ops) PrefabFactory.Place(MedinaDoors.Prefab("03_AgedArched"), f, new Vector3(o.cx, SY, 0));
                MedinaFacade.Grime(f, L, GalTop + 0.8f, 0f, 0f, ops, 1701);
                // west wall closes the west gallery and the prayer hall
                float xa = QiblaX - 0.8f, xb = MinaretXZ.x - MinaretSide / 2;
                Box("WestWall", g, new Vector3(xb - xa, HallTop + 0.6f, 0.8f), M("M_Plaster_Mosque"), new Vector3((xa + xb) / 2, (HallTop + 0.6f) / 2, WestWallZ + 0.4f), null, true);
            }
        }

        static void RoofSlab(Transform g, string name, float xa, float xb, float za, float zb, float y)
        {
            float x0 = Mathf.Min(xa, xb), x1 = Mathf.Max(xa, xb), z0 = Mathf.Min(za, zb), z1 = Mathf.Max(za, zb);
            Box(name, g, new Vector3(x1 - x0, 0.26f, z1 - z0), M("M_Plaster_Mosque"), new Vector3((x0 + x1) / 2, y + 0.13f, (z0 + z1) / 2));
            Box(name + "_Ceiling", g, new Vector3(x1 - x0, 0.03f, z1 - z0), M("M_Ceiling_Wood"), new Vector3((x0 + x1) / 2, y - 0.005f, (z0 + z1) / 2));
            var beams = new MeshBuilder(1);
            bool alongX = (x1 - x0) < (z1 - z0); // beams span the short direction
            if (alongX) for (float z = z0 + 0.3f; z < z1 - 0.2f; z += 0.55f) beams.BevelBox(0, new Vector3((x0 + x1) / 2, y - 0.09f, z), new Vector3(x1 - x0 - 0.1f, 0.15f, 0.12f), 0.01f, Quaternion.identity);
            else for (float x = x0 + 0.3f; x < x1 - 0.2f; x += 0.55f) beams.BevelBox(0, new Vector3(x, y - 0.09f, (z0 + z1) / 2), new Vector3(0.12f, 0.15f, z1 - z0 - 0.1f), 0.01f, Quaternion.identity);
            beams.ToObject(name + "_Beams", g, $"zit_beams_{name}", new[] { M("M_WoodAged") });
        }

        static void Parapet(Transform g, string name, Vector3 baseCentre, Vector3 size)
        {
            Box(name, g, size, M("M_Plaster_Mosque"), baseCentre + Vector3.up * size.y / 2);
            Box(name + "_Coping", g, size + new Vector3(0.08f, -size.y + 0.06f, 0.08f), M("M_Stone_Light"), baseCentre + Vector3.up * (size.y + 0.03f));
        }

        static void CornerBlock(Transform g, Vector3 p, float y0, float y1) =>
            Box("CornerBlock", g, new Vector3(0.74f, y1 - y0, 0.74f), M("M_Plaster_Mosque"), new Vector3(p.x, (y0 + y1) / 2, p.z));

        // ================================================================== prayer hall (entered through its open doors)
        static void BuildPrayerHall(Transform g)
        {
            float zc = (EastWallZ1 + WestWallZ) / 2, L = WestWallZ - EastWallZ1, t = 0.8f;
            var lines = AisleLines();
            // ---- front wall on the courtyard gallery, one door per aisle
            var f = Frame(g, "FrontWall", new Vector3(PrayerWallX, 0, zc), Vector3.right);
            var ops = new List<MedinaFacade.Opening>();
            for (int i = 0; i < lines.Count - 1; i++)
            {
                float c = (lines[i] + lines[i + 1]) / 2;
                if (c < CourtZ0 || c > CourtZ1) continue;
                bool central = Mathf.Abs(c - DomeZ) < 0.1f;
                ops.Add(new MedinaFacade.Opening { cx = Along(f, new Vector3(PrayerWallX, 0, c)), bottom = SY, width = central ? 2.4f : 1.7f, spring = central ? 3.0f : 2.4f, arched = true, hs = 0.12f, reveal = t, revealSub = 1 });
            }
            DoubleWall(f, "zit_hall_front", L, 0, HallTop + 0.26f, t, ops, M("M_Plaster_Mosque"), M("M_Stone_Light")); // inner face seen from inside the hall
            // colliders: solid wall between the doorways (the hall is walkable), lintel band above them
            var xs = new List<float> { -L / 2 };
            foreach (var o in ops.OrderBy(o => o.cx)) { xs.Add(o.X0); xs.Add(o.X1); }
            xs.Add(L / 2);
            for (int i = 0; i < xs.Count; i += 2)
            {
                var c = Group("Collider", f, new Vector3((xs[i] + xs[i + 1]) / 2, (HallTop + 0.26f) / 2, t / 2)).AddComponent<BoxCollider>();
                c.size = new Vector3(xs[i + 1] - xs[i], HallTop + 0.26f, t);
            }
            float lintel = ops.Max(o => o.Top);
            var lc = Group("Collider_Lintel", f, new Vector3(0, (lintel + HallTop + 0.26f) / 2, t / 2)).AddComponent<BoxCollider>();
            lc.size = new Vector3(L, HallTop + 0.26f - lintel, t);
            foreach (var o in ops)
            {
                var dg = Group("Door", f, new Vector3(o.cx, o.bottom, 0)).transform;
                var mb = new MeshBuilder(3);
                ArchRing(mb, 0, o.spring, o.width, o.hs, 0.16f, 0.04f, 9, false, (int)(o.cx * 10));
                MedinaMasonry.Jambs(mb, o.width, o.spring, 0.16f, 0.04f, false, 11 + (int)o.cx);
                mb.ToObject("Frame", dg, $"zit_halldoor_frame_{o.width:0.0}".Replace(',', '.'), new[] { M("M_Stone_Light"), M("M_Stone_Light"), M("M_Mortar") });
                OpenLeaves(dg, o.width, o.spring, t, "M_WoodAged", 3);
            }
            // ---- floor mats, qibla wall, ceiling
            float x0 = QiblaX, x1 = PrayerWallX - t;
            Box("Mats", g, new Vector3(x1 - x0, 0.014f, L), M("M_Hasira"), new Vector3((x0 + x1) / 2, PY + 0.007f, zc));
            Box("QiblaWall", g, new Vector3(0.8f, HallTop + 0.26f, L + 2f), M("M_Plaster_Mosque"), new Vector3(QiblaX - 0.4f, (HallTop + 0.26f) / 2, zc), null, true);
            Box("Ceiling", g, new Vector3(x1 - x0 + 0.8f, 0.26f, L), M("M_Ceiling_Wood"), new Vector3((x0 + x1) / 2 - 0.4f, HallTop + 0.13f, zc));
            Box("Roof_Parapet_Court", g, new Vector3(0.3f, 0.5f, L), M("M_Plaster_Mosque"), new Vector3(PrayerWallX - 0.15f, HallTop + 0.51f, zc));
            var beams = new MeshBuilder(1);
            var bounds = new List<float> { EastWallZ1 }; bounds.AddRange(lines.Where(z => z > EastWallZ1 + 0.5f && z < WestWallZ - 0.5f)); bounds.Add(WestWallZ);
            for (int i = 0; i < bounds.Count - 1; i++)
                for (float x = x0 + 0.3f; x < x1 - 0.2f; x += 0.5f)
                    beams.BevelBox(0, new Vector3(x, HallTop - 0.09f, (bounds[i] + bounds[i + 1]) / 2), new Vector3(0.11f, 0.16f, bounds[i + 1] - bounds[i] - 0.45f), 0.01f, Quaternion.identity);
            beams.ToObject("CeilingBeams", g, "zit_hall_beams", new[] { M("M_WoodAged_Dark") });
            // ---- hypostyle: arcades perpendicular to the qibla wall, on re-used antique columns
            var colX = new[] { -17.35f, -20.4f, -23.45f };
            foreach (var z in lines.Where(z => z > EastWallZ1 + 0.5f && z < WestWallZ - 0.5f))
            {
                var af = Frame(g, $"Arcade_{z:0.0}", new Vector3(0, 0, z), Vector3.back);
                var sup = new List<Support> { Ghost(x1 + 0.1f, 0.2f), Ghost(QiblaX + 0.1f, 0.2f) };
                foreach (var x in colX) sup.Add(Col(Along(af, new Vector3(x, 0, z))));
                Arcade(af, $"HallArcade_{z:0.0}".Replace(',', '.'), sup, PY, HallColTop, HallTop, 0.45f, 0.14f, M("M_Plaster_Mosque"), M("M_Plaster_Mosque"), Spolia, 0, false, false, (int)(z * 10));
            }
            // soft warm interior light (no shadows), the hall is otherwise lit by the open doors
            foreach (var p in new[] { new Vector3(-17f, PY + 3.2f, DomeZ), new Vector3(-22.5f, PY + 3.2f, DomeZ), new Vector3(-18.5f, PY + 3f, 45.5f), new Vector3(-18.5f, PY + 3f, 61.5f) })
                PointLight("HallGlow", g, p, new Color(1f, 0.78f, 0.55f), 1.1f, 8f);
        }

        // ================================================================== Qubbat al-Bahw (991), over the central bay of the Zirid gallery
        static void BuildDome(Transform g)
        {
            float side = 4.8f, wt = 0.5f, baseH = 1.7f, y0 = SouthTop;
            var c = new Vector3(-11.5f, 0, DomeZ);
            // square base in ablaq courses (alternating light and dark stone)
            var bmb = new MeshBuilder(2);
            int courses = 6; float ch = baseH / courses;
            for (int k = 0; k < courses; k++)
            {
                int sub = k % 2;
                float y = y0 + ch * (k + 0.5f);
                bmb.BevelBox(sub, c + new Vector3(0, y, -side / 2 + wt / 2), new Vector3(side, ch - 0.004f, wt), 0.008f, Quaternion.identity);
                bmb.BevelBox(sub, c + new Vector3(0, y, side / 2 - wt / 2), new Vector3(side, ch - 0.004f, wt), 0.008f, Quaternion.identity);
                bmb.BevelBox(sub, c + new Vector3(-side / 2 + wt / 2, y, 0), new Vector3(wt, ch - 0.004f, side - 2 * wt), 0.008f, Quaternion.identity);
                bmb.BevelBox(sub, c + new Vector3(side / 2 - wt / 2, y, 0), new Vector3(wt, ch - 0.004f, side - 2 * wt), 0.008f, Quaternion.identity);
            }
            // blind arched niches on the courtyard face
            for (int i = -1; i <= 1; i++)
            {
                var o = new MedinaFacade.Opening { cx = 0, bottom = 0, width = 0.75f, spring = 0.55f, arched = true, hs = 0.12f };
                var outline = MedinaMeshes.ArchOutline(o.width, o.spring, o.hs, 14);
                var m = Matrix4x4.TRS(c + new Vector3(side / 2 + 0.005f, y0 + 0.4f, i * 1.35f), Quaternion.Euler(0, -90, 0), Vector3.one);
                bmb.Prism(1, outline, -0.03f, 0.0f, m, true, false, true, new Vector2(0, 0.45f));
            }
            bmb.ToObject("Base_Ablaq", g, "zit_qubba_base", new[] { M("M_Stone_Light"), M("M_Stone_Dark") });
            // squinches: corner slabs turning the square into an octagon
            float half = side / 2 - wt, tan = Mathf.Tan(22.5f * Mathf.Deg2Rad);
            var sq = new MeshBuilder(1);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
            {
                var tri = new List<Vector2> { new(sx * half, sz * half), new(sx * half, sz * half * tan), new(sx * half * tan, sz * half) };
                sq.Prism(0, tri, y0 + baseH - 0.3f, y0 + baseH, Matrix4x4.TRS(c, Quaternion.Euler(-90, 0, 0), Vector3.one) * Matrix4x4.Scale(new Vector3(1, -1, 1)), true, true, true);
            }
            sq.ToObject("Squinches", g, "zit_qubba_squinch", new[] { M("M_Plaster_Mosque") });
            // octagonal drum with small windows on the cardinal faces
            float apo = half, drumH = 1.25f, yd = y0 + baseH;
            var dmb = new MeshBuilder(3);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var rot = Quaternion.Euler(0, a, 0);
                float pw = 2f * (apo + 0.4f) * tan + 0.02f;
                dmb.BevelBox(0, c + rot * new Vector3(0, yd + drumH * 0.4f, apo + 0.2f), new Vector3(pw, drumH * 0.8f, 0.4f), 0.01f, rot);
                dmb.BevelBox(1, c + rot * new Vector3(0, yd + drumH * 0.9f, apo + 0.2f), new Vector3(pw, drumH * 0.2f, 0.42f), 0.01f, rot);
                if (i % 2 == 0)
                {
                    var outline = MedinaMeshes.ArchOutline(0.32f, 0.42f, 0.1f, 12);
                    dmb.Prism(2, outline, -0.01f, 0f, Matrix4x4.TRS(c + rot * new Vector3(0, yd + 0.2f, apo + 0.41f), rot * Quaternion.Euler(0, 180, 0), Vector3.one), true, false, false, new Vector2(0, 0.3f));
                }
            }
            dmb.ToObject("Drum", g, "zit_qubba_drum", new[] { M("M_Stone_Light"), M("M_Stone_Dark"), M("M_Recess_Dark") });
            // ribbed dome
            var dome = Mesh("Dome_Ribbed", g, RibbedDome("zit_qubba_dome", apo + 0.3f, 2.1f, 16, 0.16f), M("M_Stone_Light"), c + new Vector3(0, yd + drumH, 0));
            dome.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            Mesh("Finial", g, MedinaMeshes.Lathe("zit_qubba_finial", new[] { new Vector2(0, 0), new Vector2(0.12f, 0), new Vector2(0.08f, 0.12f), new Vector2(0.1f, 0.2f), new Vector2(0.03f, 0.32f), new Vector2(0, 0.34f) }, 16), M("M_Stone_Light"), c + new Vector3(0, yd + drumH + 2.08f, 0));
        }

        // ================================================================== minaret: reconstruction of the pre-1894 tower
        static void BuildMinaret(Transform g)
        {
            var m = Group("Minaret", g, MinaretBase).transform;
            float S = MinaretSide, h = S / 2, t = 0.7f, shaftTop = 24f;
            var plaster = M("M_Plaster_Minaret"); var stone = M("M_Stone_Kadhal");
            // ---- shaft: four walls, real window openings on the two faces seen from the courtyard
            var winW = new[] { 4.6f, 9.9f, 15.3f, 20.4f };
            var winS = new[] { 7.3f, 12.6f, 17.9f };
            MedinaFacade.Opening Slit(float cx, float y) => new() { cx = cx, bottom = y, width = 0.34f, spring = 0.78f, arched = true, hs = 0.15f, reveal = 0.3f, revealSub = 1 };
            var fw = Frame(m, "Face_W", new Vector3(-h, 0, 0), Vector3.left);
            var opsW = winW.Select((y, i) => Slit(i % 2 == 0 ? -0.6f : 0.6f, y)).ToList();
            MedinaFacade.Wall(fw, "zit_minaret_w", S, 0, shaftTop, t, 0f, opsW, plaster, stone, false, false);
            var fs = Frame(m, "Face_S", new Vector3(0, 0, -h), Vector3.back);
            var door = MedinaDoors.OpeningFor(MedinaDoors.Designs["03_AgedArched"], -1.5f); door.bottom = SY;
            var opsS = winS.Select(y => Slit(0.4f, y)).Append(door).ToList();
            MedinaFacade.Wall(fs, "zit_minaret_s", S - 2 * t, 0, shaftTop, t, 0f, opsS, plaster, stone, false, false);
            PrefabFactory.Place(MedinaDoors.Prefab("03_AgedArched"), fs, new Vector3(-1.5f, SY, 0));
            MedinaFacade.Wall(Frame(m, "Face_E", new Vector3(h, 0, 0), Vector3.right), "zit_minaret_e", S, 0, shaftTop, t, 0f, new List<MedinaFacade.Opening>(), plaster, stone, false, false);
            MedinaFacade.Wall(Frame(m, "Face_N", new Vector3(0, 0, h), Vector3.forward), "zit_minaret_n", S - 2 * t, 0, shaftTop, t, 0f, new List<MedinaFacade.Opening>(), plaster, stone, false, false);
            foreach (var (frame, ops) in new[] { (fw, opsW), (fs, opsS.Take(winS.Length).ToList()) })
            {
                var mb = new MeshBuilder(3);
                foreach (var o in ops)
                {
                    ArchRing(mb, o.cx, o.bottom + o.spring, o.width, o.hs, 0.1f, 0.03f, 7, false, (int)(o.bottom * 10));
                    mb.BevelBox(0, new Vector3(o.cx, o.bottom - 0.04f, -0.05f), new Vector3(o.width + 0.24f, 0.08f, 0.12f), 0.01f, Quaternion.identity); // sill
                }
                mb.ToObject("WindowFrames", frame, $"zit_minaret_winframes_{frame.name}", new[] { stone, stone, M("M_Mortar") });
                foreach (var o in ops) Backing(frame, o, o.reveal);
            }
            MedinaFacade.Grime(fw, S, shaftTop, 0f, 0f, opsW, 1438);
            var col = m.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, shaftTop / 2, 0); col.size = new Vector3(S, shaftTop, S);
            // ---- dressed-stone quoins at the corners and string courses
            var q = new MeshBuilder(1);
            int n = Mathf.FloorToInt(shaftTop / 0.45f);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                for (int k = 0; k < n; k++)
                {
                    bool longX = k % 2 == 0;
                    float y = k * 0.45f + 0.225f, lx = longX ? 0.62f : 0.34f, lz = longX ? 0.34f : 0.62f;
                    q.BevelBox(0, new Vector3(sx * (h - lx / 2 + 0.015f), y, sz * (h - lz / 2 + 0.015f)), new Vector3(lx, 0.44f, lz), 0.015f, Quaternion.identity);
                }
            foreach (var y in new[] { 8.1f, 14.1f, 20.1f })
            {
                q.BevelBox(0, new Vector3(0, y, -h - 0.03f), new Vector3(S + 0.12f, 0.2f, 0.1f), 0.015f, Quaternion.identity);
                q.BevelBox(0, new Vector3(0, y, h + 0.03f), new Vector3(S + 0.12f, 0.2f, 0.1f), 0.015f, Quaternion.identity);
                q.BevelBox(0, new Vector3(-h - 0.03f, y, 0), new Vector3(0.1f, 0.2f, S), 0.015f, Quaternion.identity);
                q.BevelBox(0, new Vector3(h + 0.03f, y, 0), new Vector3(0.1f, 0.2f, S), 0.015f, Quaternion.identity);
            }
            // ---- corbelled cornice at the top of the shaft
            for (float a = -h + 0.2f; a <= h - 0.19f; a += 0.4f)
            {
                q.BevelBox(0, new Vector3(a, shaftTop - 0.2f, -h - 0.12f), new Vector3(0.14f, 0.28f, 0.24f), 0.012f, Quaternion.identity);
                q.BevelBox(0, new Vector3(a, shaftTop - 0.2f, h + 0.12f), new Vector3(0.14f, 0.28f, 0.24f), 0.012f, Quaternion.identity);
                q.BevelBox(0, new Vector3(-h - 0.12f, shaftTop - 0.2f, a), new Vector3(0.24f, 0.28f, 0.14f), 0.012f, Quaternion.identity);
                q.BevelBox(0, new Vector3(h + 0.12f, shaftTop - 0.2f, a), new Vector3(0.24f, 0.28f, 0.14f), 0.012f, Quaternion.identity);
            }
            q.BevelBox(0, new Vector3(0, shaftTop + 0.12f, 0), new Vector3(S + 0.6f, 0.24f, S + 0.6f), 0.02f, Quaternion.identity);
            q.ToObject("Quoins_Courses_Cornice", m, "zit_minaret_quoins", new[] { stone });
            // ---- arcaded gallery: three arches on each face
            float gy = shaftTop + 0.24f, gColTop = gy + 2.2f, gTop = gy + 3.6f;
            Box("Core", m, new Vector3(2.4f, gTop - gy, 2.4f), M("M_Hall_Shadow"), new Vector3(0, (gy + gTop) / 2, 0));
            foreach (var (dir, nm) in new[] { (Vector3.left, "W"), (Vector3.back, "S"), (Vector3.right, "E"), (Vector3.forward, "N") })
            {
                var af = Frame(m, "Gallery_" + nm, dir * (h - 0.2f), dir);
                var sup = new List<Support> { Pier(-h + 0.4f, 0.8f), Pier(h - 0.4f, 0.8f), Col(-0.9f), Col(0.9f) };
                Arcade(af, "MinaretGallery_" + nm, sup, gy, gColTop, gTop, 0.35f, 0.1f, plaster, stone, GalleryMarble, 1, true, false, 40 + nm[0]);
            }
            // roof terrace with stepped merlons
            float ry = gTop;
            Box("GalleryRoof", m, new Vector3(S - 0.1f, 0.25f, S - 0.1f), plaster, new Vector3(0, ry + 0.125f, 0));
            var mer = new MeshBuilder(1);
            for (float a = -h + 0.35f; a <= h - 0.34f; a += 0.6f)
                foreach (var p in new[] { new Vector3(a, 0, -h + 0.15f), new Vector3(a, 0, h - 0.15f), new Vector3(-h + 0.15f, 0, a), new Vector3(h - 0.15f, 0, a) })
                {
                    mer.BevelBox(0, p + Vector3.up * (ry + 0.45f), new Vector3(0.36f, 0.4f, 0.36f), 0.01f, Quaternion.identity);
                    mer.BevelBox(0, p + Vector3.up * (ry + 0.73f), new Vector3(0.2f, 0.16f, 0.2f), 0.01f, Quaternion.identity);
                }
            mer.BevelBox(0, new Vector3(0, ry + 0.3f, -h + 0.15f), new Vector3(S - 0.1f, 0.12f, 0.3f), 0.01f, Quaternion.identity);
            mer.BevelBox(0, new Vector3(0, ry + 0.3f, h - 0.15f), new Vector3(S - 0.1f, 0.12f, 0.3f), 0.01f, Quaternion.identity);
            mer.BevelBox(0, new Vector3(-h + 0.15f, ry + 0.3f, 0), new Vector3(0.3f, 0.12f, S - 0.1f), 0.01f, Quaternion.identity);
            mer.BevelBox(0, new Vector3(h - 0.15f, ry + 0.3f, 0), new Vector3(0.3f, 0.12f, S - 0.1f), 0.01f, Quaternion.identity);
            mer.ToObject("Merlons", m, "zit_minaret_merlons", new[] { plaster });
            // ---- polygonal lantern, small dome and brass finial (jamour)
            float ly = ry + 0.25f, lh = 3.6f, lr = 1.45f;
            var lan = new MeshBuilder(3);
            PolyDrum(lan, 0, Vector3.zero, 8, lr, ly, ly + lh, 22.5f);
            PolyDrum(lan, 1, Vector3.zero, 8, lr + 0.14f, ly + lh, ly + lh + 0.16f, 22.5f);
            PolyDrum(lan, 1, Vector3.zero, 8, lr + 0.08f, ly, ly + 0.3f, 22.5f);
            float apo = lr * Mathf.Cos(22.5f * Mathf.Deg2Rad);
            for (int i = 0; i < 8; i++)
            {
                var rot = Quaternion.Euler(0, i * 45f, 0);
                var outline = MedinaMeshes.ArchOutline(i % 2 == 0 ? 0.42f : 0.3f, i % 2 == 0 ? 0.9f : 0.5f, 0.12f, 12);
                lan.Prism(2, outline, -0.01f, 0f, Matrix4x4.TRS(rot * new Vector3(0, ly + (i % 2 == 0 ? 1.1f : 1.6f), apo + 0.005f), rot * Quaternion.Euler(0, 180, 0), Vector3.one), true, false, false, new Vector2(0, 0.4f));
            }
            lan.ToObject("Lantern_Octagonal", m, "zit_minaret_lantern", new[] { plaster, stone, M("M_Recess_Dark") });
            float dy = ly + lh + 0.16f;
            Mesh("Lantern_Dome", m, SmoothDome("zit_minaret_dome", lr + 0.02f, 1.2f), plaster, new Vector3(0, dy, 0));
            float fy = dy + 1.15f;
            Cylinder("Jamour_Rod", m, 0.025f, 2.0f, M("M_Brass_Aged"), new Vector3(0, fy + 1.0f, 0));
            float[] rr = { 0.2f, 0.16f, 0.11f }; float sy = fy + 0.35f;
            foreach (var r in rr) { Sphere("Jamour_Sphere", m, r, M("M_Brass_Aged"), new Vector3(0, sy, 0)); sy += r * 2f + 0.12f; }
            MinaretTop = fy + 2.0f;
        }
    }
}

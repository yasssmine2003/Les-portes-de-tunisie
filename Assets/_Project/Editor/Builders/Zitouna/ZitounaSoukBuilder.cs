using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static PortesDeTunisie.EditorTools.MedinaKit;
using static PortesDeTunisie.EditorTools.ZitounaKit;
using static PortesDeTunisie.EditorTools.ZitounaLayout;
using Spec = PortesDeTunisie.EditorTools.MedinaStreetBuilder.Spec;
using Win = PortesDeTunisie.EditorTools.MedinaStreetBuilder.Win;
using Kind = PortesDeTunisie.EditorTools.MedinaStreetBuilder.Kind;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// The commercial streets around the Zitouna: a gateway from the fountain square, a vaulted souk lane and a sunlit
    /// forecourt in front of the mosque. Shops are traditional "hanout": a small raised room opening on the lane, closed at
    /// night by a hinged wooden shutter that is propped up as an awning by day (reusing the Medina facade modules).
    /// Each shop has its own trade and display logic: hung plates, shelves, stands at the threshold, goods on the platform.
    /// Placement of the ceramic shops next to the mosque is an artistic adaptation (see Docs/Milestone5_Zitouna.md).
    /// </summary>
    public static class ZitounaSoukBuilder
    {
        static Material M(string n) => ZitounaMaterials.Get(n);
        static GameObject P(GameObject prefab, Transform t, Vector3 pos, Vector3? euler = null, float scale = 1f) => PrefabFactory.Place(prefab, t, pos, euler, scale);
        const float Floor = 0.42f, Oh = 2.45f, Depth = 2.45f, Ow = 2.3f;   // shop shell of MedinaStreetBuilder
        public static readonly Dictionary<string, Transform> Shops = new();

        public static void Build(Transform q)
        {
            Shops.Clear();
            var root = Group("Souk_ez_Zitouna", q).transform;
            BuildGateway(Group("Gateway_From_Square", root).transform);
            BuildGround(Group("Ground", root).transform);
            BuildLane(Group("Lane", root).transform);
            BuildVault(Group("Vault", root).transform);
            BuildForecourt(Group("Forecourt", root).transform);
        }

        // ================================================================== gateway (replaces the plain facade R 32..36.5 of the square)
        static void BuildGateway(Transform g)
        {
            var f = Frame(g, "Facade", Vector3.zero, Vector3.back);
            float L = 2 * LaneHalf + 0.3f;
            var arch = new MedinaFacade.Opening { cx = 0, bottom = 0, width = 2 * GateHalf, spring = GateSpring, arched = true, hs = GateHs, reveal = GateLen, revealSub = 1 };
            var win = MedinaFacade.WindowOpening(WindowType.Small, 0f, 5.85f); // Milestone 6: raised from 5.25 above the new entrance canopy
            var front = new List<MedinaFacade.Opening> { arch, win };
            MedinaFacade.Wall(f, "zit_gate_front", L, 0, GateWallH, GateLen, 0f, front, M("M_Plaster_Ochre"), M("M_Plaster_White"), false, false);
            var back = Group("BackFace", f, new Vector3(0, 0, GateLen), Quaternion.Euler(0, 180, 0)).transform;
            var ba = arch; ba.reveal = 0.002f;
            MedinaFacade.Wall(back, "zit_gate_back", L, 0, GateWallH, 0.002f, 0f, new List<MedinaFacade.Opening> { ba }, M("M_Plaster_White"), M("M_Plaster_White"), false, false);
            PrefabFactory.Place(MedinaFacade.WindowPrefab(WindowType.Small), f, new Vector3(0, 5.85f, 0));
            // ablaq voussoirs and rectangular alfiz frame, as on the vaulted passages of the main street
            var mb = new MeshBuilder(3);
            MedinaMasonry.Arch(mb, 2 * GateHalf, GateSpring, GateHs, 0.3f, 0.1f, 11, true, true, 3425);
            var geo = MedinaMasonry.ArchGeo.From(2 * GateHalf, GateSpring, GateHs);
            MedinaMasonry.Alfiz(mb, geo.R + 0.3f + 0.05f, geo.Top + 0.38f, 0.2f, 0.08f, 3426);
            mb.ToObject("Masonry_Arch", f, "zit_gate_arch", new[] { M("M_Stone_Light"), M("M_Stone_Dark"), M("M_Mortar") });
            var pl = new MeshBuilder(1);
            MedinaFacade.Plinth(pl, L, 0f, front, 3427);
            pl.ToObject("Masonry", f, "zit_gate_plinth", new[] { M("M_Stone_Kadhal") });
            MedinaFacade.Grime(f, L, GateWallH, 0f, 0f, front, 3428);
            Box("Cornice", f, new Vector3(L, 0.16f, 0.24f), M("M_Plaster_Ochre"), new Vector3(0, GateWallH - 0.08f, -0.1f));
            Box("Band", f, new Vector3(L, 0.06f, 0.1f), M("M_Plaster_Ochre"), new Vector3(0, GateWallH - 0.4f, -0.04f));
            PrefabFactory.Place(MedinaProps.Spill("M_Leaf_Jasmine", 2.6f, 45), f, new Vector3(0.2f, GateWallH - 0.1f, -0.2f));
            // Milestone 6: the potted jasmine at x 1.85 gave way to the stone pilaster of the grand entrance
            PrefabFactory.Place(MedinaProps.Lantern(false, 0.4f), g, new Vector3(0, geo.Top - 0.05f, GateLen / 2));
            BuildGrandEntrance(g, f, geo);
            // solid masses either side of the passage
            foreach (var sx in new[] { -1f, 1f })
                Group("Collider", g, new Vector3(sx * (GateHalf + (L / 2 - GateHalf) / 2), 3f, GateLen / 2)).AddComponent<BoxCollider>().size = new Vector3(L / 2 - GateHalf, 6f, GateLen);
        }

        // ================================================================== Milestone 6: grand entrance of the souk
        /// <summary>
        /// Dresses the gateway as the entrance of a commercial district, in the vocabulary of the Medina's own doorways:
        /// ablaq stone pilasters framing the alfiz, a timber canopy on carved corbels under green glazed tiles (as over
        /// many doors of Tunis), a panel of painted Qallaline tiles on its fascia as the trade's emblem (no lettering), a painted
        /// plate on an iron bracket (the shop sign of the ceramic sellers inside), wall lanterns, kilims hung flat against
        /// the passage walls and two painted jars beside the arch. Nothing narrows the 2.4 m passage; textiles have no colliders.
        /// </summary>
        static void BuildGrandEntrance(Transform g, Transform f, MedinaMasonry.ArchGeo geo)
        {
            var e = Group("Grand_Entrance", f).transform;
            float alfizHalf = geo.R + 0.3f + 0.05f + 0.2f, alfizTop = geo.Top + 0.38f;
            // ---- ablaq pilasters (alternating light and kadhal courses), just outside the alfiz
            var pil = new MeshBuilder(2);
            const float pw = 0.4f, pd = 0.14f;
            float px = alfizHalf + 0.03f + pw / 2, ph = alfizTop + 0.5f;
            int courses = 10;
            foreach (var sx in new[] { -1f, 1f })
            {
                for (int i = 0; i < courses; i++)
                {
                    float h = ph / courses, y = i * h;
                    pil.BevelBox(i % 2, new Vector3(sx * px, y + h / 2, -pd / 2), new Vector3(pw, h - 0.012f, pd), 0.012f, Quaternion.identity);
                }
                pil.BevelBox(0, new Vector3(sx * px, 0.12f, -pd / 2 - 0.02f), new Vector3(pw + 0.08f, 0.24f, pd + 0.04f), 0.015f, Quaternion.identity); // plinth
                pil.BevelBox(0, new Vector3(sx * px, ph + 0.05f, -pd / 2 - 0.02f), new Vector3(pw + 0.1f, 0.1f, pd + 0.06f), 0.015f, Quaternion.identity); // impost
            }
            pil.ToObject("Pilasters", e, "zit_gate_pilasters", new[] { M("M_Stone_Light"), M("M_Stone_Kadhal") });

            // ---- timber canopy (auvent) on carved corbels, green glazed tiles
            float cw = 2 * (px + pw / 2) + 0.1f, cy = ph + 0.12f, depth = 0.72f;
            var can = new MeshBuilder(1);
            can.BevelBox(0, new Vector3(0, cy + 0.06f, -0.06f), new Vector3(cw, 0.12f, 0.12f), 0.01f, Quaternion.identity);          // wall plate
            can.BevelBox(0, new Vector3(0, cy + 0.07f, -depth), new Vector3(cw, 0.14f, 0.07f), 0.01f, Quaternion.identity);         // fascia
            int nc = 7;
            for (int i = 0; i < nc; i++)
            {
                float x = -cw / 2 + 0.1f + i * (cw - 0.2f) / (nc - 1);
                can.BevelBox(0, new Vector3(x, cy + 0.07f, -depth / 2), new Vector3(0.07f, 0.1f, depth), 0.008f, Quaternion.identity); // joists
                // stepped corbel under each joist (three diminishing blocks: the carved profile of Tunis canopies)
                for (int k = 0; k < 3; k++)
                    can.BevelBox(0, new Vector3(x, cy - 0.04f - k * 0.075f, -0.06f - (0.34f - k * 0.1f) / 2), new Vector3(0.065f, 0.07f, 0.34f - k * 0.1f), 0.008f, Quaternion.identity);
            }
            can.ToObject("Canopy_Timber", e, "zit_gate_canopy", new[] { M("M_WoodAged") });
            // glazed tile roof: rows of half-round tiles down the slope
            var roof = Group("Canopy_Tiles", e, new Vector3(0, cy + 0.16f, -0.02f), Quaternion.Euler(24f, 0, 0)).transform;
            float slope = depth / Mathf.Cos(24f * Mathf.Deg2Rad) + 0.06f;
            Box("Underlay", roof, new Vector3(cw + 0.04f, 0.03f, slope), M("M_WoodAged_Dark"), new Vector3(0, 0, -slope / 2));
            for (float x = -cw / 2 + 0.07f; x < cw / 2 - 0.05f; x += 0.14f)
                Mesh("Tile", roof, CylinderMesh, M("M_Glaze_Green"), new Vector3(x, 0.03f, -slope / 2), new Vector3(90, 0, 0), new Vector3(0.12f, slope / 2, 0.07f), false, true);
            Box("Ridge", roof, new Vector3(cw + 0.06f, 0.07f, 0.1f), M("M_Glaze_Green"), new Vector3(0, 0.05f, -0.04f));
            // the trade's emblem on the fascia: a framed panel of painted Qallaline tiles (motif only, no lettering)
            P(ZitounaProps.TilePanel("M_Tile_Qallaline", 6, 1, "M_WoodAged"), e, new Vector3(0, cy - 0.33f, -depth - 0.04f), null, 0.9f);

            // ---- lanterns on wrought-iron brackets and the ceramic sellers' plate sign
            foreach (var sx in new[] { -1f, 1f })
                P(MedinaProps.WallLantern(), e, new Vector3(sx * px, 2.75f, -pd));
            P(ZitounaProps.PlateSign(4), e, new Vector3(px, 3.7f, -pd), null, 1.0f);

            // ---- kilims hung flat against the passage walls (no colliders, 3 cm from the wall, above the floor)
            P(ZitounaProps.Hanging("M_Mergoum_Red", 1.1f, 1.55f), e, new Vector3(-GateHalf + 0.03f, 2.5f, GateLen * 0.5f), new Vector3(0, -90, 0));
            P(ZitounaProps.Hanging("M_Kilim_Indigo", 1.1f, 1.55f), e, new Vector3(GateHalf - 0.03f, 2.5f, GateLen * 0.5f), new Vector3(0, 90, 0));

            // ---- painted storage jars flanking the arch, against the pilasters (outside the passage)
            P(ZitounaProps.PaintedVessel("jar", 2), e, new Vector3(-(GateHalf + 0.42f), 0, -0.52f), new Vector3(0, 30, 0), 1.6f);
            P(ZitounaProps.PaintedVessel("jar", 0), e, new Vector3(GateHalf + 0.42f, 0, -0.52f), new Vector3(0, 200, 0), 1.45f);

            // ---- warm light pulling the eye into the lane (unshadowed)
            PointLight("EntranceGlow", e, new Vector3(0, 2.4f, -0.9f), new Color(1f, 0.74f, 0.46f), 0.9f, 4.5f);
            PointLight("LaneGlow", g, new Vector3(0, 2.3f, 5.6f), new Color(1f, 0.7f, 0.42f), 1.0f, 5.5f);
        }

        // ================================================================== ground
        static void BuildGround(Transform g)
        {
            Box("Threshold", g, new Vector3(2 * GateHalf, 0.06f, 0.5f), M("M_Stone_Kadhal"), new Vector3(0, 0.0f, 0.25f), null, true);
            Box("Lane_Paving", g, new Vector3(2 * LaneHalf + 0.6f, 0.2f, LaneEnd - 0.5f), M("M_Cobble"), new Vector3(0, -0.1f, 0.5f + (LaneEnd - 0.5f) / 2), null, true);
            Box("Lane_Gutter", g, new Vector3(0.36f, 0.012f, LaneEnd - 0.5f), M("M_Kadhal"), new Vector3(0, 0.0f, 0.5f + (LaneEnd - 0.5f) / 2));
            float fl = StepsZ0 - ForeStart;
            Box("Forecourt_Paving", g, new Vector3(2 * ForeHalf, 0.2f, fl), M("M_Flagstone"), new Vector3(0, -0.1f, ForeStart + fl / 2), null, true);
            Box("Forecourt_Border", g, new Vector3(9f, 0.014f, 4.2f), M("M_Stone_Kadhal"), new Vector3(0, 0.001f, 28.0f));
            Box("Forecourt_Inner", g, new Vector3(8.4f, 0.016f, 3.6f), M("M_Cobble"), new Vector3(0, 0.002f, 28.0f));
            // contact grime along the walls
            var mb = new MeshBuilder(1);
            foreach (var sx in new[] { -1f, 1f })
            {
                float x = sx * LaneHalf;
                mb.Poly(0, new[] { new Vector3(x, 0.012f, LaneStart), new Vector3(x, 0.012f, LaneEnd), new Vector3(x - sx * 0.6f, 0.012f, LaneEnd), new Vector3(x - sx * 0.6f, 0.012f, LaneStart) }, Vector3.up,
                    new[] { new Vector2(0, 0), new Vector2(LaneEnd * 0.5f, 0), new Vector2(LaneEnd * 0.5f, 1), new Vector2(0, 1) });
                float fx = sx * ForeHalf;
                mb.Poly(0, new[] { new Vector3(fx, 0.012f, ForeStart), new Vector3(fx, 0.012f, StepsZ0), new Vector3(fx - sx * 0.6f, 0.012f, StepsZ0), new Vector3(fx - sx * 0.6f, 0.012f, ForeStart) }, Vector3.up,
                    new[] { new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 1), new Vector2(0, 1) });
            }
            mb.Poly(0, new[] { new Vector3(-ForeHalf, 0.012f, StepsZ0 + 0.02f), new Vector3(ForeHalf, 0.012f, StepsZ0 + 0.02f), new Vector3(ForeHalf, 0.012f, StepsZ0 - 0.6f), new Vector3(-ForeHalf, 0.012f, StepsZ0 - 0.6f) }, Vector3.up,
                new[] { new Vector2(0, 0), new Vector2(8, 0), new Vector2(8, 1), new Vector2(0, 1) });
            var go = mb.ToObject("Ground_ContactGrime", g, "zit_ground_grime", new[] { M("M_GroundGrime") });
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================================================================== the lane: shops and houses
        static Transform LaneModule(Transform g, int side, float z0, float z1, Spec s)
        {
            string key = $"zit_{(side < 0 ? "L" : "R")}_{z0:0.#}".Replace(',', '.');
            var t = Frame(g, $"{(side < 0 ? "L" : "R")}_{z0:0.#}_{s.kind}{(s.shop != null ? "_" + s.shop : "")}".Replace(',', '.'), new Vector3(side * LaneHalf, 0, (z0 + z1) / 2), new Vector3(-side, 0, 0));
            s.side = side; s.z0 = z0; s.z1 = z1;
            MedinaStreetBuilder.BuildModuleContent(s, t, z1 - z0, key);
            if (s.shop != null) Shops[s.shop] = t;
            return t;
        }

        static void BuildLane(Transform g)
        {
            float H = LaneWallH;
            const WindowType SM = WindowType.Small, NI = WindowType.Niche;
            // left side (the sun reaches these shop fronts through the skylights)
            LaneModule(g, -1, 3f, 7f, new Spec { kind = Kind.Shop, shop = "Qallaline", plaster = "M_Plaster_White", height = H });
            LaneModule(g, -1, 7f, 10f, new Spec { door = "03_Aged", doorX = 0.25f, plaster = "M_Plaster_Sand", height = H, windows = new[] { new Win(NI, -1.0f, 1.25f) }, patches = 1 });
            LaneModule(g, -1, 10f, 13.5f, new Spec { kind = Kind.Shop, shop = "Textiles", plaster = "M_Plaster_Ochre", height = H });
            LaneModule(g, -1, 13.5f, 17.5f, new Spec { kind = Kind.Shop, shop = "Brass", plaster = "M_Plaster_White", height = H });
            LaneModule(g, -1, 17.5f, LaneShopsEnd, new Spec { kind = Kind.Shop, shop = "Woodcraft", plaster = "M_Plaster_Sand", height = H });
            // right side (in shade, lit by the shops' own glow)
            LaneModule(g, 1, 3f, 6f, new Spec { kind = Kind.Plain, plaster = "M_Plaster_Sand", height = H, wallLantern = true, wallLanternX = 0.2f });
            LaneModule(g, 1, 6f, 10f, new Spec { kind = Kind.Shop, shop = "GlazedWare", plaster = "M_Plaster_White", height = H });
            LaneModule(g, 1, 10f, 13.5f, new Spec { kind = Kind.Shop, shop = "TileMaker", plaster = "M_Plaster_Ochre", height = H });
            LaneModule(g, 1, 13.5f, 16.5f, new Spec { door = "02_Green", doorX = -0.2f, plaster = "M_Plaster_Terracotta", height = H, windows = new[] { new Win(SM, 1.0f, 2.85f) }, potX = 1.05f });
            LaneModule(g, 1, 16.5f, LaneShopsEnd, new Spec { kind = Kind.Shop, shop = "Pottery", plaster = "M_Plaster_White", height = H });

            Qallaline(Shops["Qallaline"], 4f);
            GlazedWare(Shops["GlazedWare"], 4f);
            TileMaker(Shops["TileMaker"], 3.5f);
            Pottery(Shops["Pottery"], 4.5f);
            Textiles(Shops["Textiles"], 3.5f);
            Brass(Shops["Brass"], 4f);
            Woodcraft(Shops["Woodcraft"], 3.5f);

            // hanging lanterns along the vault and a line of cloths near the textile merchant
            foreach (var z in new[] { 6.6f, 13.6f, 19.8f }) P(MedinaProps.Lantern(z > 10 && z < 15, 1.1f), g, new Vector3(0, LaneWallH + LaneHalf - 0.05f, z));
            // Milestone 6: the cloth line moved from z 11.8 (0.4 m in front of the former gateway camera, whose view it filled)
            // to z 15.2, raised, the two carpets close to the walls and a light fouta in the middle: the middle of the lane stays open
            var line = Group("ClothLine", g, new Vector3(0, 3.5f, 15.2f)).transform;
            Cylinder("Rope", line, 0.007f, 2 * LaneHalf, M("M_Leather"), Vector3.zero, new Vector3(0, 0, 90));
            string[] cl = { "M_Mergoum_Red", "M_Fouta", "M_Kilim_Indigo" };
            float[] cx = { -1.5f, 0f, 1.5f }, ch = { 0.8f, 0.55f, 0.8f };
            for (int i = 0; i < 3; i++) P(ZitounaProps.Hanging(cl[i], 0.6f, ch[i]), line, new Vector3(cx[i], 0, 0), new Vector3(0, (i - 1) * 7f, 0));
        }

        static float PierX(float L) => Ow / 2 + ((L + 0.04f - Ow) / 2) / 2;

        static void WallPlate(Transform t, int design, float x, float y, float z, float scale = 1f) => P(ZitounaProps.PaintedPlate(design), t, new Vector3(x, y, z), new Vector3(-90, 0, 0), scale);

        // ------------------------------------------------------------------ Qallaline-style painted ware (hero shop)
        static void Qallaline(Transform t, float L)
        {
            var g = Group("Goods_Qallaline", t).transform;
            int d = 0;
            // the back wall covered with hand-painted plates
            float[] ys = { 1.28f, 1.72f, 2.13f };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    WallPlate(g, (d++) % 6, -0.84f + c * 0.56f + (r == 1 ? 0.0f : 0.0f), ys[r], Depth - 0.03f, r == 1 ? 1.12f : 0.98f);
            P(ZitounaProps.Shelf(2.2f, 0.28f), g, new Vector3(0, 0.95f, Depth));
            for (int i = 0; i < 6; i++)
            {
                float x = -0.92f + i * 0.37f;
                if (i % 2 == 0) P(ZitounaProps.PaintedBowl((i + 1) % 6), g, new Vector3(x, 0.95f, Depth - 0.15f), new Vector3(0, i * 40f, 0), 0.85f);
                else P(ZitounaProps.PaintedVessel(i % 4 == 1 ? "albarello" : "bottle", i % 3), g, new Vector3(x, 0.95f, Depth - 0.15f), new Vector3(0, i * 55f, 0), 0.85f);
            }
            // side shelves with vases and small jars
            foreach (var sx in new[] { -1f, 1f })
                foreach (var y in new[] { 1.05f, 1.55f })
                {
                    P(ZitounaProps.Shelf(1.6f, 0.25f), g, new Vector3(sx * (Ow / 2 - 0.02f), y, 1.45f), new Vector3(0, sx < 0 ? -90 : 90, 0));
                    for (int i = 0; i < 3; i++)
                    {
                        var shape = (i + (y > 1.2f ? 1 : 0)) % 2 == 0 ? "vase" : "jar";
                        P(ZitounaProps.PaintedVessel(shape, (i + (sx > 0 ? 1 : 0)) % 3), g, new Vector3(sx * (Ow / 2 - 0.15f), y, 0.95f + i * 0.5f), new Vector3(0, i * 70f, 0), shape == "jar" ? 0.6f : 0.75f);
                    }
                }
            // on the platform: stacks of plates, a large painted jar, a basket of bowls
            P(ZitounaProps.PlateStack(0, 6), g, new Vector3(-0.55f, Floor, 0.75f), null, 0.95f);
            P(ZitounaProps.PlateStack(3, 4), g, new Vector3(-0.2f, Floor, 0.95f), new Vector3(0, 30, 0), 0.95f);
            P(ZitounaProps.PaintedVessel("jar", 0), g, new Vector3(0.75f, Floor, 1.9f), new Vector3(0, 200, 0), 1.5f);
            P(MedinaProps.Basket(1.1f), g, new Vector3(0.45f, Floor, 0.75f));
            for (int i = 0; i < 3; i++) P(ZitounaProps.PaintedBowl(i + 2), g, new Vector3(0.45f + (i - 1) * 0.09f, Floor + 0.1f + i * 0.02f, 0.75f + (i - 1) * 0.05f), new Vector3(0, i * 50, 0), 0.7f);
            P(MedinaProps.Stool(), g, new Vector3(0.1f, Floor, 1.7f), new Vector3(0, 20, 0));
            P(MedinaProps.Lantern(true, 0.3f), g, new Vector3(0, Oh - 0.05f, 1.0f));
            // facade: a tile panel on the left pier, plates on the right pier, the merchant's plate sign
            float px = PierX(L);
            P(ZitounaProps.TilePanel("M_Tile_Floral", 3, 6), g, new Vector3(-px, 0.95f, 0f));
            foreach (var (y, dd) in new[] { (1.25f, 1), (1.75f, 4), (2.25f, 2) }) WallPlate(g, dd, px, y, -0.0f, 1.05f);
            P(ZitounaProps.PlateSign(0), g, new Vector3(-px, 3.25f, 0f));
            // threshold display: low table with plates leaning, painted jars at the corners
            P(ZitounaProps.DisplayTable(1.1f, 0.5f, 0.55f), g, new Vector3(0.05f, 0, -0.42f));
            for (int i = 0; i < 3; i++) P(ZitounaProps.PaintedPlate(i + 3), g, new Vector3(-0.35f + i * 0.35f, 0.55f, -0.3f), new Vector3(-70, 0, 0));
            P(ZitounaProps.PaintedVessel("vase", 2), g, new Vector3(0.42f, 0.55f, -0.52f), null, 0.9f);
            P(ZitounaProps.PaintedBowl(5), g, new Vector3(-0.4f, 0.55f, -0.55f), null, 0.9f);
            P(ZitounaProps.PaintedVessel("jar", 1), g, new Vector3(-Ow / 2 - 0.3f, 0, -0.38f), new Vector3(0, 20, 0), 1.7f);
            P(ZitounaProps.GlazedVessel("vase", "M_Glaze_Turquoise"), g, new Vector3(Ow / 2 + 0.35f, 0, -0.32f), new Vector3(0, 0, 0), 1.9f);
        }

        // ------------------------------------------------------------------ single-colour glazed ware
        static void GlazedWare(Transform t, float L)
        {
            var g = Group("Goods_GlazedWare", t).transform;
            string[] glazes = { "M_Glaze_Green", "M_Glaze_Honey", "M_Glaze_Turquoise", "M_Glaze_White", "M_Glaze_Cobalt", "M_Glaze_Yellow" };
            string[] shapes = { "vase", "jar", "albarello", "bowl", "bottle" };
            int k = 0;
            foreach (var y in new[] { 0.92f, 1.4f, 1.88f })
            {
                P(ZitounaProps.Shelf(2.2f, 0.3f), g, new Vector3(0, y, Depth));
                for (float x = -0.9f; x <= 0.91f; x += 0.3f, k++)
                {
                    var s = shapes[k % shapes.Length];
                    P(ZitounaProps.GlazedVessel(s, glazes[(k * 7) % glazes.Length]), g, new Vector3(x, y, Depth - 0.15f), new Vector3(0, k * 33f, 0), s == "jar" ? 0.55f : 0.72f);
                }
            }
            for (int i = 0; i < 5; i++) P(ZitounaProps.GlazedVessel("plate", glazes[i]), g, new Vector3(-0.9f + i * 0.45f, 2.28f, Depth - 0.03f), new Vector3(-90, 0, 0), 0.85f);
            P(ZitounaProps.GlazedVessel("jar", "M_Glaze_Green"), g, new Vector3(-0.75f, Floor, 1.5f), new Vector3(0, 40, 0), 1.6f);
            P(ZitounaProps.GlazedVessel("jar", "M_Glaze_Honey"), g, new Vector3(-0.3f, Floor, 1.75f), new Vector3(0, 110, 0), 1.3f);
            for (int i = 0; i < 4; i++) P(ZitounaProps.GlazedVessel("bowl", glazes[i]), g, new Vector3(0.5f, Floor + i * 0.035f, 0.8f), new Vector3(0, i * 23, 0), 1f - i * 0.04f);
            P(MedinaProps.Lantern(false, 0.3f), g, new Vector3(0, Oh - 0.05f, 1.0f));
            // three-tier stand at the threshold and plates on the piers
            float px = PierX(L);
            var stand = P(ZitounaProps.TieredStand(1.3f), g, new Vector3(-0.85f, 0, -0.82f));
            for (int tier = 0; tier < 3; tier++)
                for (int i = 0; i < 3; i++)
                {
                    var s = tier == 0 ? "jar" : (i % 2 == 0 ? "vase" : "albarello");
                    P(ZitounaProps.GlazedVessel(s, glazes[(tier * 3 + i) % glazes.Length]), stand.transform, new Vector3(-0.42f + i * 0.42f, 0.3f + tier * 0.3f, tier * 0.22f), new Vector3(0, i * 60f, 0), s == "jar" ? 0.75f : 0.85f);
                }
            foreach (var sx in new[] { -1f, 1f })
                for (int i = 0; i < 2; i++) P(ZitounaProps.GlazedVessel("plate", glazes[(i + (sx > 0 ? 2 : 0)) % glazes.Length]), g, new Vector3(sx * px, 1.45f + i * 0.5f, 0f), new Vector3(-90, 0, 0), 1.05f);
            P(ZitounaProps.GlazedVessel("jar", "M_Glaze_Turquoise"), g, new Vector3(Ow / 2 + 0.3f, 0, -0.35f), new Vector3(0, 70, 0), 1.8f);
        }

        // ------------------------------------------------------------------ the tile maker
        static void TileMaker(Transform t, float L)
        {
            var g = Group("Goods_TileMaker", t).transform;
            P(ZitounaProps.TilePanel("M_Tile_Star", 10, 8, "M_WoodAged"), g, new Vector3(0, 0.62f, Depth));
            // sample boards leaning against the side wall
            P(ZitounaProps.TilePanel("M_Tile_Floral", 4, 4, "M_WoodAged"), g, new Vector3(-Ow / 2 + 0.12f, Floor, 0.9f), new Vector3(-12, -90, 0));
            P(ZitounaProps.TilePanel("M_Tile_Qallaline", 4, 4, "M_WoodAged"), g, new Vector3(-Ow / 2 + 0.16f, Floor, 1.6f), new Vector3(-10, -90, 0));
            string[] tiles = { "M_Tile_Star", "M_Tile_Floral", "M_Tile_Border", "M_Tile_Qallaline" };
            for (int i = 0; i < 4; i++) P(ZitounaProps.TileStack(tiles[i], 10 + i * 3), g, new Vector3(0.3f + (i % 2) * 0.22f, Floor, 1.65f + (i / 2) * 0.24f), new Vector3(0, i * 11, 0));
            // low painting table: pigment bowls (cobalt, green, yellow, manganese), brushes, a tile being decorated
            P(ZitounaProps.DisplayTable(0.9f, 0.5f, 0.34f), g, new Vector3(0.2f, Floor, 0.75f));
            string[] pig = { "M_Pigment_Cobalt", "M_Pigment_Green", "M_Pigment_Yellow", "M_Pigment_Manganese" };
            for (int i = 0; i < 4; i++)
            {
                var b = P(ZitounaProps.GlazedVessel("bowl", "M_Glaze_White"), g, new Vector3(-0.1f + i * 0.17f, Floor + 0.34f, 0.62f), null, 0.5f);
                Cylinder("Pigment", b.transform, 0.07f, 0.012f, M(pig[i]), new Vector3(0, 0.055f, 0));
            }
            Box("TileOnTable", g, new Vector3(0.15f, 0.012f, 0.15f), M("M_Tile_Floral"), new Vector3(0.3f, Floor + 0.346f, 0.85f), new Vector3(0, 12, 0));
            for (int i = 0; i < 3; i++) Cylinder("Brush", g, 0.004f, 0.18f, M("M_WoodAged"), new Vector3(0.48f, Floor + 0.35f, 0.82f + i * 0.03f), new Vector3(90, 0, 80 + i * 6));
            P(MedinaProps.Stool(), g, new Vector3(0.25f, Floor, 1.2f), new Vector3(0, -15, 0));
            P(MedinaProps.Lantern(false, 0.35f), g, new Vector3(0, Oh - 0.05f, 1.1f));
            float px = PierX(L);
            P(ZitounaProps.TilePanel("M_Tile_Star", 1, 6), g, new Vector3(-px, 0.95f, 0f));
            P(ZitounaProps.TilePanel("M_Tile_Floral", 1, 6), g, new Vector3(px, 0.95f, 0f));
            P(ZitounaProps.TileStack("M_Tile_Border", 14), g, new Vector3(-Ow / 2 - 0.25f, 0, -0.3f));
        }

        // ------------------------------------------------------------------ unglazed earthenware
        static void Pottery(Transform t, float L)
        {
            var g = Group("Goods_Pottery", t).transform;
            string[] clay = { "M_Terracotta", "M_Terracotta_Pale", "M_Terracotta_Dark" };
            string[] kinds = { "pot", "pitcher", "brazier", "pitcher", "pot" };
            int k = 0;
            foreach (var y in new[] { 0.98f, 1.55f })
            {
                P(ZitounaProps.Shelf(2.2f, 0.3f), g, new Vector3(0, y, Depth));
                for (float x = -0.85f; x <= 0.86f; x += 0.42f, k++)
                    P(ZitounaProps.Earthenware(kinds[k % kinds.Length], clay[k % 3]), g, new Vector3(x, y, Depth - 0.16f), new Vector3(0, k * 47, 0), 0.8f);
            }
            P(ZitounaProps.Earthenware("storage", "M_Terracotta_Pale"), g, new Vector3(-0.7f, Floor, 1.9f), new Vector3(0, 30, 0), 0.95f);
            P(ZitounaProps.Earthenware("water", "M_Terracotta"), g, new Vector3(0.1f, Floor, 1.8f), new Vector3(0, 80, 0));
            P(ZitounaProps.Earthenware("water", "M_Terracotta_Pale"), g, new Vector3(0.55f, Floor, 1.5f), new Vector3(0, 10, 0), 0.9f);
            P(ZitounaProps.EarthStack("basin", "M_Terracotta", 5), g, new Vector3(-0.4f, Floor, 0.75f));
            P(ZitounaProps.Earthenware("brazier", "M_Terracotta_Dark"), g, new Vector3(0.6f, Floor, 0.7f));
            P(MedinaProps.Lantern(false, 0.3f), g, new Vector3(0, Oh - 0.05f, 1.0f));
            // large jars and water jars at the threshold
            P(ZitounaProps.Earthenware("storage", "M_Terracotta"), g, new Vector3(-Ow / 2 - 0.28f, 0, -0.42f), new Vector3(0, 15, 0), 1.05f);
            P(ZitounaProps.Earthenware("water", "M_Terracotta_Pale"), g, new Vector3(-Ow / 2 + 0.35f, 0, -0.35f), new Vector3(0, 60, 0));
            P(ZitounaProps.EarthStack("pot", "M_Terracotta", 3), g, new Vector3(Ow / 2 - 0.1f, 0, -0.32f));
            P(ZitounaProps.Earthenware("pitcher", "M_Terracotta_Pale"), g, new Vector3(Ow / 2 + 0.3f, 0, -0.3f), new Vector3(0, 200, 0), 1.2f);
        }

        // ------------------------------------------------------------------ textiles and cushions
        static void Textiles(Transform t, float L)
        {
            var g = Group("Goods_Textiles", t).transform;
            string[] cloths = { "M_Fouta", "M_Kilim_Ochre", "M_Mergoum_Indigo", "M_Awning" };
            for (int i = 0; i < 3; i++) P(ZitounaProps.Hanging(cloths[i], 0.62f, 1.35f), g, new Vector3(-0.72f + i * 0.72f, Oh - 0.08f, 0.28f), new Vector3(0, (i - 1) * 4f, 0));
            string[] bolts = { "M_Fouta", "M_Kilim_Red", "M_Mergoum_Red", "M_Kilim_Indigo", "M_Awning", "M_Kilim_Ochre", "M_Mergoum_Indigo" };
            int k = 0;
            foreach (var y in new[] { 0.9f, 1.36f, 1.82f })
            {
                P(ZitounaProps.Shelf(2.2f, 0.38f), g, new Vector3(0, y, Depth));
                for (float x = -0.85f; x <= 0.86f; x += 0.38f)
                    for (int s = 0; s < 3; s++, k++)
                        Box("Bolt", g, new Vector3(0.34f, 0.075f, 0.32f), M(bolts[k % bolts.Length]), new Vector3(x, y + 0.04f + s * 0.078f, Depth - 0.2f), new Vector3(0, (k % 5 - 2) * 2.5f, 0));
            }
            for (int i = 0; i < 4; i++) P(ZitounaProps.Cushion(i % 2 == 0 ? "M_Kilim_Red" : "M_Mergoum_Indigo"), g, new Vector3(-0.6f, Floor + i * 0.15f, 1.0f), new Vector3(0, i * 9f, 0));
            P(ZitounaProps.Cushion("M_Kilim_Ochre"), g, new Vector3(0.55f, Floor, 0.85f), new Vector3(0, 20, 0));
            P(ZitounaProps.Rolled("M_Mergoum_Red", 1.3f), g, new Vector3(0.2f, Floor, 2.1f), new Vector3(0, 0, 0));
            P(ZitounaProps.Rolled("M_Kilim_Indigo", 1.1f), g, new Vector3(0.25f, Floor + 0.2f, 2.0f), new Vector3(0, 8, 0));
            P(MedinaProps.Lantern(true, 0.35f), g, new Vector3(0.4f, Oh - 0.05f, 1.3f));
            float px = PierX(L);
            P(ZitounaProps.Hanging("M_Mergoum_Red", 0.5f, 1.7f), g, new Vector3(-px, 2.3f, -0.04f));
            P(ZitounaProps.Hanging("M_Kilim_Red", 0.5f, 1.7f), g, new Vector3(px, 2.3f, -0.04f));
            P(ZitounaProps.Cushion("M_Mergoum_Indigo"), g, new Vector3(Ow / 2 + 0.25f, 0, -0.35f), new Vector3(0, 12, 0));
            P(ZitounaProps.Cushion("M_Kilim_Red"), g, new Vector3(Ow / 2 + 0.25f, 0.15f, -0.35f), new Vector3(0, -8, 0));
        }

        // ------------------------------------------------------------------ copper, brass and lanterns
        static void Brass(Transform t, float L)
        {
            var g = Group("Goods_Brass", t).transform;
            foreach (var (x, y, r) in new[] { (-0.72f, 1.55f, 0.3f), (0.0f, 1.62f, 0.33f), (0.72f, 1.55f, 0.28f), (-0.4f, 2.15f, 0.2f), (0.4f, 2.15f, 0.2f) })
                P(ZitounaProps.EngravedTray(r), g, new Vector3(x, y - r, Depth - 0.03f), new Vector3(-90, 0, 0));
            P(ZitounaProps.Shelf(2.2f, 0.3f), g, new Vector3(0, 0.95f, Depth));
            for (int i = 0; i < 6; i++) P(MedinaProps.CopperPot(i % 2 == 0 ? "M_Copper" : "M_Brass", i % 3 == 0), g, new Vector3(-0.9f + i * 0.36f, 0.95f, Depth - 0.15f), new Vector3(0, i * 50, 0), 0.75f);
            for (int i = 0; i < 4; i++) P(MedinaProps.Lantern(i % 2 == 1, 0.2f + i * 0.12f), g, new Vector3(-0.75f + i * 0.5f, Oh - 0.05f, 0.6f + (i % 2) * 0.7f));
            P(MedinaProps.CopperPot("M_Copper", false), g, new Vector3(-0.6f, Floor, 1.2f), new Vector3(0, 10, 0), 1.6f);
            for (int i = 0; i < 4; i++) P(ZitounaProps.EngravedTray(0.33f - i * 0.03f), g, new Vector3(0.45f, Floor + i * 0.03f, 1.0f), new Vector3(0, i * 20, 0));
            float px = PierX(L);
            foreach (var sx in new[] { -1f, 1f })
                for (int i = 0; i < 2; i++) P(MedinaProps.CopperTray(0.2f), g, new Vector3(sx * px, 1.25f + i * 0.55f, -0.04f), new Vector3(-90, 0, 0));
            P(MedinaProps.Lantern(false, 0.35f), g, new Vector3(-Ow / 2 + 0.2f, Oh, -0.3f));
            P(MedinaProps.Lantern(true, 0.55f), g, new Vector3(Ow / 2 - 0.2f, Oh, -0.3f));
            P(ZitounaProps.TrayTable(), g, new Vector3(0.1f, 0, -0.55f), new Vector3(0, 15, 0));
        }

        // ------------------------------------------------------------------ woodcraft and basketry
        static void Woodcraft(Transform t, float L)
        {
            var g = Group("Goods_Woodcraft", t).transform;
            P(ZitounaProps.PaintedChest("M_Wood_PaintedRed"), g, new Vector3(-0.45f, Floor, 1.9f), new Vector3(0, 0, 0));
            P(ZitounaProps.PaintedChest("M_Wood_PaintedGreen"), g, new Vector3(-0.45f, Floor + 0.5f, 1.95f), new Vector3(0, 6, 0), 0.8f);
            P(ZitounaProps.Shelf(2.2f, 0.3f), g, new Vector3(0, 1.55f, Depth));
            for (int i = 0; i < 5; i++) P(ZitounaProps.WoodBowl(), g, new Vector3(-0.85f + i * 0.42f, 1.55f, Depth - 0.15f), new Vector3(0, i * 37, 0), 0.9f + (i % 2) * 0.2f);
            for (int i = 0; i < 4; i++) P(MedinaProps.Basket(0.8f + (i % 2) * 0.3f), g, new Vector3(-0.8f + i * 0.53f, 2.05f, Depth - 0.03f), new Vector3(-90, 0, 0));
            P(ZitounaProps.LowTable(), g, new Vector3(0.5f, Floor, 1.0f));
            P(ZitounaProps.WoodBowl(), g, new Vector3(0.5f, Floor + 0.3f, 1.0f));
            for (int k = 0; k < 3; k++) P(MedinaProps.Basket(1.2f - k * 0.12f), g, new Vector3(0.6f, Floor + k * 0.04f, 1.9f), new Vector3(0, k * 30, 0));
            P(MedinaProps.Lantern(false, 0.3f), g, new Vector3(0, Oh - 0.05f, 1.0f));
            float px = PierX(L);
            foreach (var sx in new[] { -1f, 1f })
                for (int i = 0; i < 2; i++) P(MedinaProps.Basket(0.9f + i * 0.2f), g, new Vector3(sx * px, 1.2f + i * 0.6f, -0.03f), new Vector3(-90, 0, 0));
            P(ZitounaProps.LowTable(), g, new Vector3(-Ow / 2 + 0.2f, 0, -0.45f), new Vector3(0, 30, 0));
            P(ZitounaProps.WoodBowl(), g, new Vector3(-Ow / 2 + 0.2f, 0.3f, -0.45f), null, 1.2f);
            P(MedinaProps.Basket(1.4f), g, new Vector3(Ow / 2 + 0.25f, 0, -0.35f));
            P(MedinaProps.Basket(1.1f), g, new Vector3(Ow / 2 + 0.25f, 0.27f, -0.35f), new Vector3(0, 30, 0));
        }

        // ================================================================== vault over the lane, with skylights
        public static readonly float[] SkylightZ = { 4.4f, 11.6f, 18.2f };
        public const float SkylightA0 = 32f, SkylightA1 = 56f; // degrees from the right springing: the light falls on the left shop fronts

        static void BuildVault(Transform g)
        {
            float r = LaneHalf, y0 = LaneWallH, z0 = LaneStart, z1 = LaneEnd - 0.6f;
            var mb = new MeshBuilder(1);
            int seg = 24; float dz = 0.4f;
            for (float z = z0; z < z1 - 0.001f; z += dz)
            {
                float za = z, zb = Mathf.Min(z + dz, z1);
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * 180f / seg, a1 = (i + 1) * 180f / seg, zm = (za + zb) / 2, am = (a0 + a1) / 2;
                    bool hole = false;
                    foreach (var sz in SkylightZ) if (Mathf.Abs(zm - sz) < 0.5f && am > SkylightA0 && am < SkylightA1) hole = true;
                    if (hole) continue;
                    Vector3 V(float a, float zz) => new(Mathf.Cos(a * Mathf.Deg2Rad) * r, y0 + Mathf.Sin(a * Mathf.Deg2Rad) * r, zz);
                    var p = new[] { V(a0, za), V(a1, za), V(a1, zb), V(a0, zb) };
                    var inward = -new Vector3(Mathf.Cos(am * Mathf.Deg2Rad), Mathf.Sin(am * Mathf.Deg2Rad), 0);
                    mb.Poly(0, p, inward, new[] { new Vector2(a0 * Mathf.Deg2Rad * r, za), new Vector2(a1 * Mathf.Deg2Rad * r, za), new Vector2(a1 * Mathf.Deg2Rad * r, zb), new Vector2(a0 * Mathf.Deg2Rad * r, zb) });
                }
            }
            var vault = mb.ToObject("Vault_Lime", g, "zit_lane_vault", new[] { M("M_Plaster_White") });
            vault.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            // transverse ribs and skylight curbs
            foreach (var z in new[] { 3.15f, 7f, 10f, 13.5f, 17.5f, 21f })
                Mesh("Rib", g, MedinaMeshes.ArchFrame("zit_lane_rib", 2 * r, 0.05f, 0f, 0.18f, 0.3f, 24), M("M_Plaster_White"), new Vector3(0, y0 - 0.05f, z));
            var curb = new MeshBuilder(1);
            foreach (var sz in SkylightZ)
            {
                float am = (SkylightA0 + SkylightA1) / 2 * Mathf.Deg2Rad;
                var c = new Vector3(Mathf.Cos(am) * (r + 0.15f), y0 + Mathf.Sin(am) * (r + 0.15f), sz);
                var rot = Quaternion.Euler(0, 0, (SkylightA0 + SkylightA1) / 2 - 90f);
                float w = 2f * r * Mathf.Sin((SkylightA1 - SkylightA0) / 2 * Mathf.Deg2Rad);
                curb.BevelBox(0, c + rot * new Vector3(0, 0, -0.55f), new Vector3(w + 0.2f, 0.35f, 0.1f), 0.01f, rot);
                curb.BevelBox(0, c + rot * new Vector3(0, 0, 0.55f), new Vector3(w + 0.2f, 0.35f, 0.1f), 0.01f, rot);
                curb.BevelBox(0, c + rot * new Vector3(-w / 2 - 0.05f, 0, 0), new Vector3(0.1f, 0.35f, 1.0f), 0.01f, rot);
                curb.BevelBox(0, c + rot * new Vector3(w / 2 + 0.05f, 0, 0), new Vector3(0.1f, 0.35f, 1.0f), 0.01f, rot);
            }
            curb.ToObject("SkylightCurbs", g, "zit_lane_curbs", new[] { M("M_Plaster_White") });
            // outer cover of the vault (never seen, keeps shadows and probes coherent): roof mass above the shops
            foreach (var sx in new[] { -1f, 1f })
                Box("RoofMass", g, new Vector3(3f, 2.4f, LaneShopsEnd - LaneStart), M("M_Plaster_Sand"), new Vector3(sx * (LaneHalf + 1.5f), y0 + 1.2f, (LaneStart + LaneShopsEnd) / 2));
            // the lane mouth: an arch carrying the corner houses, framing the mosque
            var f = Frame(g, "LaneMouth", new Vector3(0, 0, LaneEnd), Vector3.forward);
            var op = new MedinaFacade.Opening { cx = 0, bottom = 0, width = 2 * LaneHalf - 0.04f, spring = LaneWallH, arched = true, hs = 0f, reveal = 0.6f, revealSub = 1 };
            TwoFacedWall(f, "zit_lanemouth", 2 * LaneHalf, 0, 7.2f, 0.6f, new List<MedinaFacade.Opening> { op }, M("M_Plaster_White"), M("M_Plaster_White"), M("M_Stone_Kadhal"));
            var vm = new MeshBuilder(3);
            ArchRing(vm, 0, LaneWallH, 2 * LaneHalf - 0.04f, 0f, 0.22f, 0.06f, 13, true, 2424);
            vm.ToObject("Voussoirs", f, "zit_lanemouth_vous", new[] { M("M_Stone_Light"), M("M_Stone_Dark"), M("M_Mortar") });
            Box("Cornice", f, new Vector3(2 * LaneHalf, 0.16f, 0.3f), M("M_Plaster_White"), new Vector3(0, 7.12f, -0.05f));
        }

        // ================================================================== forecourt
        static Transform ForeModule(Transform g, int side, float z0, float z1, Spec s)
        {
            string key = $"zit_F{(side < 0 ? "L" : "R")}_{z0:0.#}".Replace(',', '.');
            var t = Frame(g, $"F{(side < 0 ? "L" : "R")}_{z0:0.#}_{s.kind}{(s.shop != null ? "_" + s.shop : "")}".Replace(',', '.'), new Vector3(side * ForeHalf, 0, (z0 + z1) / 2), new Vector3(-side, 0, 0));
            s.side = side; s.z0 = z0; s.z1 = z1;
            MedinaStreetBuilder.BuildModuleContent(s, t, z1 - z0, key);
            if (s.shop != null) Shops[s.shop] = t;
            return t;
        }

        static void BuildForecourt(Transform g)
        {
            const WindowType G = WindowType.Grille, GH = WindowType.GrilleHood, SH = WindowType.Shutters, SM = WindowType.Small;
            // corner houses at the lane mouth, facing the mosque
            foreach (var sx in new[] { -1, 1 })
            {
                float xa = LaneHalf, xb = ForeHalf, L = xb - xa;
                var t = Frame(g, sx < 0 ? "Corner_L" : "Corner_R", new Vector3(sx * (xa + xb) / 2, 0, LaneEnd), Vector3.forward);
                var s = sx < 0
                    ? new Spec { height = 7.6f, plaster = "M_Plaster_White", windows = new[] { new Win(G, 1.5f, 1.35f), new Win(SH, -1.2f, 4.5f) }, mouchX = 1.4f, mouchY = 3.9f, mouchMat = "M_Shutter_Blue", wallLantern = true, wallLanternX = -2.6f, quoins = true, patches = 1 }
                    : new Spec { height = 7.8f, plaster = "M_Plaster_Ochre", windows = new[] { new Win(GH, -1.4f, 1.35f), new Win(SM, -1.4f, 4.6f), new Win(SH, 1.5f, 4.4f, "M_Shutter_Green") }, spill = "M_Leaf_Bougainvillea", climber = "M_Leaf_Bougainvillea", climberX = 1.6f };
                MedinaStreetBuilder.BuildModuleContent(s, t, L, sx < 0 ? "zit_corner_L" : "zit_corner_R");
            }
            // left: open-air pottery yard, house, and the wall beside the steps
            var yard = ForeModule(g, -1, ForeStart, 28.2f, new Spec { kind = Kind.Plain, height = 7.0f, plaster = "M_Plaster_Sand", windows = new[] { new Win(SM, 0.6f, 4.4f) } });
            ForeModule(g, -1, 28.2f, StepsZ0, new Spec { door = "03_AgedArched", doorX = 0.2f, height = 7.4f, plaster = "M_Plaster_White", windows = new[] { new Win(SH, 0.2f, 4.3f) }, potX = -1.15f, quoins = true });
            ForeModule(g, -1, StepsZ0, EastWallZ0, new Spec { kind = Kind.Plain, height = 7.6f, plaster = "M_Plaster_Ochre", climber = "M_Leaf_Jasmine", climberX = 0.4f, windows = new[] { new Win(SM, -1.6f, 4.8f) } });
            // right: carpet merchant, house, wall beside the steps
            ForeModule(g, 1, ForeStart, 27.8f, new Spec { kind = Kind.Shop, shop = "Carpets", height = 7.2f, plaster = "M_Plaster_White" });
            ForeModule(g, 1, 27.8f, StepsZ0, new Spec { door = "02_Ochre", doorX = -0.1f, height = 7.0f, plaster = "M_Plaster_Sand", windows = new[] { new Win(G, 1.2f, 1.35f), new Win(SM, -0.1f, 4.5f) }, wallLantern = true, wallLanternX = 1.2f });
            ForeModule(g, 1, StepsZ0, EastWallZ0, new Spec { kind = Kind.Plain, height = 7.8f, plaster = "M_Plaster_White", spill = "M_Leaf_Bougainvillea", windows = new[] { new Win(SM, 1.4f, 4.6f) }, quoins = true });

            PotteryYard(yard, ForeStart - 28.2f);
            Carpets(Shops["Carpets"], 27.8f - ForeStart);
        }

        static void PotteryYard(Transform t, float len)
        {
            var g = Group("Goods_PotteryYard", t).transform;
            float L = Mathf.Abs(len);
            // reed awning on a light timber frame
            foreach (var x in new[] { -L / 2 + 0.25f, L / 2 - 0.25f })
                Cylinder("Post", g, 0.045f, 2.55f, M("M_WoodAged"), new Vector3(x, 1.275f, -1.75f));
            Box("Beam", g, new Vector3(L - 0.3f, 0.1f, 0.1f), M("M_WoodAged"), new Vector3(0, 2.55f, -1.75f));
            Box("WallBeam", g, new Vector3(L - 0.3f, 0.1f, 0.12f), M("M_WoodAged"), new Vector3(0, 2.95f, -0.06f));
            var reed = Mesh("ReedAwning", g, MedinaMeshes.Quad("quad_reed", 1, 1, true), M("M_ReedMat"), new Vector3(0, 2.97f, -0.06f), new Vector3(77, 0, 0), new Vector3(L - 0.2f, 1.78f, 1));
            for (float x = -L / 2 + 0.4f; x < L / 2 - 0.3f; x += 0.8f)
                Box("Rafter", g, new Vector3(0.06f, 0.06f, 1.75f), M("M_WoodAged"), new Vector3(x, 2.76f, -0.9f), new Vector3(-12.8f, 0, 0));
            // big storage jars along the wall, water jars in front, stacks of basins, braziers
            for (int i = 0; i < 4; i++) P(ZitounaProps.Earthenware("storage", i % 2 == 0 ? "M_Terracotta" : "M_Terracotta_Pale"), g, new Vector3(-1.45f + i * 0.95f, 0, -0.45f), new Vector3(0, i * 40, 0), 1.0f + (i % 2) * 0.12f);
            for (int i = 0; i < 4; i++) P(ZitounaProps.Earthenware("water", i % 2 == 0 ? "M_Terracotta_Pale" : "M_Terracotta"), g, new Vector3(-1.2f + i * 0.62f, 0, -1.15f), new Vector3(0, i * 75, 0), 1f);
            P(ZitounaProps.EarthStack("basin", "M_Terracotta", 6), g, new Vector3(1.55f, 0, -1.25f));
            P(ZitounaProps.DisplayTable(1.2f, 0.55f, 0.32f), g, new Vector3(-0.2f, 0, -1.95f), new Vector3(0, 0, 0));
            for (int i = 0; i < 4; i++) P(ZitounaProps.Earthenware(i % 2 == 0 ? "pitcher" : "brazier", i < 2 ? "M_Terracotta_Pale" : "M_Terracotta_Dark"), g, new Vector3(-0.62f + i * 0.28f, 0.32f, -1.95f), new Vector3(0, i * 60, 0), 0.85f);
            P(ZitounaProps.EarthStack("pot", "M_Terracotta_Pale", 3), g, new Vector3(1.6f, 0, -0.55f));
            P(MedinaProps.Basket(1.3f), g, new Vector3(-1.75f, 0, -1.6f));
        }

        static void Carpets(Transform t, float L)
        {
            var g = Group("Goods_Carpets", t).transform;
            float px = PierX(L);
            // carpets displayed on the sunny facade, above the propped shutter and on the piers
            P(ZitounaProps.Hanging("M_Mergoum_Red", 1.5f, 2.1f), g, new Vector3(-0.05f, 5.4f, -0.04f));
            P(ZitounaProps.Hanging("M_Kilim_Indigo", 0.55f, 1.9f), g, new Vector3(-px, 2.4f, -0.04f));
            P(ZitounaProps.Hanging("M_Mergoum_Indigo", 0.55f, 1.9f), g, new Vector3(px, 2.4f, -0.04f));
            // inside: a pile of folded carpets, rolls against the back wall, a hanging rug at the back
            P(ZitounaProps.Hanging("M_Kilim_Red", 1.6f, 1.7f), g, new Vector3(0, 2.3f, Depth - 0.04f));
            string[] mats = { "M_Kilim_Red", "M_Mergoum_Indigo", "M_Kilim_Ochre", "M_Mergoum_Red", "M_Kilim_Indigo" };
            for (int i = 0; i < 5; i++) Box("Folded", g, new Vector3(0.8f, 0.08f, 0.55f), M(mats[i]), new Vector3(-0.35f, Floor + 0.04f + i * 0.08f, 0.85f), new Vector3(0, i * 5f - 10f, 0));
            for (int i = 0; i < 4; i++) P(ZitounaProps.Rolled(mats[(i + 2) % 5], 1.5f), g, new Vector3(0.65f + i * 0.1f, Floor + 0.75f, 2.0f + (i % 2) * 0.1f), new Vector3(0, 0, 78 + i * 3));
            P(ZitounaProps.Cushion("M_Mergoum_Red"), g, new Vector3(0.55f, Floor, 0.8f));
            P(MedinaProps.Lantern(true, 0.4f), g, new Vector3(0, Oh - 0.05f, 1.2f));
            // two rolled carpets and a cushion pile on the threshold
            P(ZitounaProps.Rolled("M_Mergoum_Indigo", 1.4f), g, new Vector3(-Ow / 2 - 0.2f, 0.7f, -0.3f), new Vector3(0, 90, 76));
            P(ZitounaProps.Rolled("M_Kilim_Red", 1.2f), g, new Vector3(-Ow / 2 - 0.05f, 0.6f, -0.4f), new Vector3(0, 80, 70));
            for (int i = 0; i < 3; i++) P(ZitounaProps.Cushion(mats[i]), g, new Vector3(Ow / 2 + 0.2f, i * 0.15f, -0.45f), new Vector3(0, i * 14f, 0));
        }
    }
}

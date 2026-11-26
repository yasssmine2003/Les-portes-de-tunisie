using UnityEngine;
using static PortesDeTunisie.EditorTools.MedinaKit;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Phase 1, défi 4 : la ruelle de l'est. Elle part de la place de la fontaine, en face de l'entrée du quartier de la
    /// Zitouna, et file vers l'est, vers la mer : c'est le prolongement de la rue Jamaa ez-Zitouna qui, dans la vraie médina,
    /// mène à Bab el Bhar (la Porte de la Mer, Phase 3).
    ///   x -4.5 .. -7.5   entrée couverte (passage voûté sous la maison qui bordait la place)
    ///   x -7.5 .. -14    ruelle (largeur 2,6 m), un sabat (pièce posée au-dessus de la ruelle) vers x -8.4 .. -9.8
    ///   x -10.5 .. -12.5 impasse vers le sud, jusqu'à z 41 : la maison au bout, porte entrouverte (destination du messager)
    ///   x -14 .. -18.5   petite placette fermée à l'est : l'emplacement réservé à Bab el Bhar (Phase 3)
    /// Construite avec les modules de façade de la rue (mêmes murs pleins de 3 m, portes, fenêtres, plâtres) ; les murs ont
    /// des collisions, le sol aussi : le NavMesh d'exécution et le joueur la prennent en compte sans autre réglage.
    /// </summary>
    public static class MessengerAlleyBuilder
    {
        public const float AlleyZ = 34.25f, AlleyHalf = 1.3f, EntranceX = -4.5f, PassageEnd = -7.5f, AlleyEnd = -14f, PlazaEnd = -18.5f;
        public const float ImpasseX = -11.5f, ImpasseHalf = 1.0f, ImpasseEnd = 41f;
        public const float SabatX0 = -8.4f, SabatX1 = -9.8f;
        public static readonly Vector3 DoorPoint = new(ImpasseX, 0f, ImpasseEnd - 0.9f);

        static Material Mt(string n) => MedinaMaterials.Get(n);
        const WindowType G = WindowType.Grille, GH = WindowType.GrilleHood, SH = WindowType.Shutters, SM = WindowType.Small, NI = WindowType.Niche;

        public static Transform BuildInto(Transform env, Transform fx)
        {
            var root = Group("RUELLE_Est", env).transform;
            float zN = AlleyZ - AlleyHalf, zS = AlleyZ + AlleyHalf; // 32.95 / 35.55

            // ---- sol pavé (légèrement au-dessus du dallage de la place pour éviter le scintillement)
            var ground = Group("Ground", root).transform;
            Box("Paving_Alley", ground, new Vector3(EntranceX - AlleyEnd + 0.4f, 0.2f, AlleyHalf * 2 + 0.2f), Mt("M_Cobble"), new Vector3((EntranceX - 0.1f + AlleyEnd) / 2, -0.096f, AlleyZ), null, true);
            Box("Paving_Plaza", ground, new Vector3(AlleyEnd - PlazaEnd, 0.2f, 4.9f), Mt("M_Cobble"), new Vector3((AlleyEnd + PlazaEnd) / 2, -0.096f, AlleyZ + 0.0f), null, true);
            Box("Paving_Impasse", ground, new Vector3(ImpasseHalf * 2 + 0.1f, 0.2f, ImpasseEnd - zS + 0.2f), Mt("M_Cobble"), new Vector3(ImpasseX, -0.095f, (zS + ImpasseEnd) / 2), null, true);
            Box("Gutter", ground, new Vector3(EntranceX - AlleyEnd, 0.02f, 0.26f), Mt("M_Kadhal"), new Vector3((EntranceX + AlleyEnd) / 2, 0.006f, AlleyZ));

            // ---- la maison qui bordait la place, percée d'une entrée couverte
            var entry = Group("Entrance", root).transform;
            Module(entry, -1, 32f, zN, 7.6f, new MedinaStreetBuilder.Spec { kind = MedinaStreetBuilder.Kind.Plain, plaster = "M_Plaster_White" }, "alley_flank_n");
            Module(entry, -1, zS, 37f, 7.6f, new MedinaStreetBuilder.Spec { kind = MedinaStreetBuilder.Kind.Plain, plaster = "M_Plaster_White" }, "alley_flank_s");
            const float clear = 3.0f;
            Box("Mass_Above", entry, new Vector3(EntranceX - PassageEnd, 7.6f - clear, AlleyHalf * 2 + 0.6f), Mt("M_Plaster_White"), new Vector3((EntranceX + PassageEnd) / 2, clear + (7.6f - clear) / 2, AlleyZ), null, true);
            Box("Lintel", entry, new Vector3(0.24f, 0.22f, AlleyHalf * 2 + 0.3f), Mt("M_WoodAged"), new Vector3(EntranceX + 0.06f, clear - 0.08f, AlleyZ));
            foreach (var z in new[] { zN, zS })
                Box("Jamb", entry, new Vector3(0.32f, clear - 0.2f, 0.22f), Mt("M_Stone_Kadhal"), new Vector3(EntranceX + 0.1f, (clear - 0.2f) / 2, z + (z < AlleyZ ? 0.11f : -0.11f)));
            foreach (var z in new[] { zN - 0.3f, zS + 0.3f })
                Box("PassageWall", entry, new Vector3(EntranceX - PassageEnd, clear, 0.6f), Mt("M_Plaster_Sand"), new Vector3((EntranceX + PassageEnd) / 2, clear / 2, z), null, true);
            for (int i = 0; i < 5; i++)
                Box("Beam", entry, new Vector3(0.12f, 0.12f, AlleyHalf * 2), Mt("M_Wood_Dark"), new Vector3(EntranceX - 0.4f - i * 0.6f, clear - 0.07f, AlleyZ));
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Jasmine", 1.1f), entry, new Vector3(-4.0f, 0, 32.55f));

            // ---- la ruelle : façades nord (z 32.95, face +Z) et sud (z 35.55, face -Z)
            var n = Group("Facades_North", root).transform; var s = Group("Facades_South", root).transform;
            AlleyModule(n, true, PassageEnd, -11f, new MedinaStreetBuilder.Spec { height = 6.8f, plaster = "M_Plaster_White", door = "02_Blue", doorX = 0.4f, windows = new[] { new MedinaStreetBuilder.Win(SM, -1.0f, 1.7f), new MedinaStreetBuilder.Win(GH, 0.4f, 4.3f) }, patches = 2 });
            AlleyModule(n, true, -11f, AlleyEnd, new MedinaStreetBuilder.Spec { height = 7.2f, plaster = "M_Plaster_Sand", windows = new[] { new MedinaStreetBuilder.Win(G, 0.5f, 1.35f), new MedinaStreetBuilder.Win(SH, 0.5f, 4.4f, "M_Shutter_Green") }, spill = "M_Leaf_Bougainvillea" });
            AlleyModule(s, false, PassageEnd, ImpasseX + ImpasseHalf, new MedinaStreetBuilder.Spec { height = 6.4f, plaster = "M_Plaster_Ochre", windows = new[] { new MedinaStreetBuilder.Win(NI, 0f, 1.25f), new MedinaStreetBuilder.Win(SM, 0f, 4.2f) }, patches = 1 });
            AlleyModule(s, false, ImpasseX - ImpasseHalf, AlleyEnd, new MedinaStreetBuilder.Spec { kind = MedinaStreetBuilder.Kind.Plain, height = 7.0f, plaster = "M_Plaster_White" });

            // ---- le sabat : une pièce posée au-dessus de la ruelle, sur deux poutres
            var sabat = Group("Sabat", root).transform;
            Box("Room", sabat, new Vector3(SabatX0 - SabatX1, 2.6f, AlleyHalf * 2 + 0.2f), Mt("M_Plaster_Ochre"), new Vector3((SabatX0 + SabatX1) / 2, 3.15f + 1.3f, AlleyZ), null, true);
            for (int i = 0; i < 4; i++)
                Box("Joist", sabat, new Vector3(0.1f, 0.14f, AlleyHalf * 2 + 0.2f), Mt("M_Wood_Dark"), new Vector3(SabatX0 - 0.15f - i * 0.37f, 3.08f, AlleyZ));
            Box("WindowGrille", sabat, new Vector3(0.04f, 0.7f, 0.9f), Mt("M_Shutter_Blue"), new Vector3(SabatX0 + 0.02f, 4.6f, AlleyZ));

            // ---- l'impasse et la maison du bout, porte entrouverte
            var imp = Group("Impasse", root).transform;
            ImpasseModule(imp, true, zS, ImpasseEnd, new MedinaStreetBuilder.Spec { height = 6.6f, plaster = "M_Plaster_White", windows = new[] { new MedinaStreetBuilder.Win(SM, 0.8f, 2.0f) }, patches = 2, potX = -1.6f, potLeaf = "M_Leaf_Bougainvillea" });
            ImpasseModule(imp, false, zS, ImpasseEnd, new MedinaStreetBuilder.Spec { height = 6.2f, plaster = "M_Plaster_Sand", windows = new[] { new MedinaStreetBuilder.Win(GH, -0.6f, 1.4f) } });
            BuildAjarDoor(imp, fx);

            // ---- la placette réservée à Bab el Bhar : murs aveugles et vieilles pierres (Phase 3 y ouvrira la Porte de la Mer)
            var plaza = Group("Placette_Est", root).transform;
            Box("Wall_N", plaza, new Vector3(AlleyEnd - PlazaEnd, 7f, 0.6f), Mt("M_Plaster_Sand"), new Vector3((AlleyEnd + PlazaEnd) / 2, 3.5f, AlleyZ - 2.45f - 0.3f), null, true);
            Box("Wall_S", plaza, new Vector3(AlleyEnd - PlazaEnd, 7f, 0.6f), Mt("M_Plaster_White"), new Vector3((AlleyEnd + PlazaEnd) / 2, 3.5f, AlleyZ + 2.45f + 0.3f), null, true);
            Box("Return_N", plaza, new Vector3(0.6f, 7f, 1.2f), Mt("M_Plaster_Sand"), new Vector3(AlleyEnd - 0.3f, 3.5f, zN - 0.6f), null, true);
            Box("Return_S", plaza, new Vector3(0.6f, 7f, 1.2f), Mt("M_Plaster_White"), new Vector3(AlleyEnd - 0.3f, 3.5f, zS + 0.6f), null, true);
            // ---- Bab el Bhar, la Porte de la Mer (le passage vers Sidi Bou Saïd) : le mur de fond devient la porte
            var bab = Group("BabElBhar", plaza).transform;
            bab.SetPositionAndRotation(new Vector3(PlazaEnd, 0f, AlleyZ), Quaternion.LookRotation(Vector3.left));
            MedinaDoors.BuildBabElBhar(bab, 5.6f, 8.5f);
            foreach (var sx in new[] { -1f, 1f }) PrefabFactory.Place(MedinaProps.WallLantern(), bab, new Vector3(sx * 2.5f, 3.05f, 0f));
            var rake = new GameObject("Lumiere_Rasante").AddComponent<Light>();
            rake.transform.SetParent(bab, false);
            rake.transform.localPosition = new Vector3(0.6f, 6.4f, -2.6f);
            rake.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1.9f, 0.5f) - rake.transform.localPosition);
            rake.type = LightType.Spot; rake.spotAngle = 62f; rake.innerSpotAngle = 30f; rake.range = 10f; rake.intensity = 7f;
            rake.color = new Color(1f, 0.83f, 0.62f); rake.shadows = LightShadows.Soft; rake.shadowStrength = 0.75f;
            MedinaStreetBuilder.Dust("Dust_BabElBhar", new Vector3(PlazaEnd + 1.3f, 2.0f, AlleyZ), new Vector3(2.4f, 3.2f, 3.6f), 40);
            PrefabFactory.Place(MedinaProps.PottedPlant("M_Leaf_Bougainvillea", 1.0f), plaza, new Vector3(PlazaEnd + 0.5f, 0, AlleyZ - 1.9f));
            PrefabFactory.Place(MedinaProps.Basket(1.2f), plaza, new Vector3(PlazaEnd + 0.6f, 0, AlleyZ + 1.9f), new Vector3(0, 25, 0));

            // ---- lumière : lanternes chaudes (sans ombres) et poussière dans les passages
            var lights = Group("Lights", root).transform;
            PrefabFactory.Place(MedinaProps.Lantern(false, 0.4f), lights, new Vector3((SabatX0 + SabatX1) / 2, 3.0f, AlleyZ));
            PointLight("Glow_Sabat", lights, new Vector3((SabatX0 + SabatX1) / 2, 2.5f, AlleyZ), new Color(1f, 0.72f, 0.45f), 1.1f, 4.5f);
            PrefabFactory.Place(MedinaProps.Lantern(false, 0.3f), lights, new Vector3(EntranceX - 1.5f, clear - 0.1f, AlleyZ));
            PointLight("Glow_Entrance", lights, new Vector3(EntranceX - 1.5f, 2.4f, AlleyZ), new Color(1f, 0.74f, 0.5f), 0.8f, 4f);
            PointLight("Glow_Plaza", lights, new Vector3(-16.2f, 3.2f, AlleyZ), new Color(1f, 0.82f, 0.62f), 0.6f, 6f);
            MedinaStreetBuilder.Dust("Dust_Ruelle", new Vector3(-9f, 2f, AlleyZ), new Vector3(9f, 3.5f, 2.4f), 70);
            return root;
        }

        static void Module(Transform parent, int side, float z0, float z1, float height, MedinaStreetBuilder.Spec spec, string key)
        {
            var pose = MedinaLayout.FacadePose(side, z0, z1);
            var t = Group(key, parent).transform;
            t.SetPositionAndRotation(pose.position, pose.rotation);
            spec.side = side; spec.z0 = z0; spec.z1 = z1; spec.height = height;
            MedinaStreetBuilder.BuildModuleContent(spec, t, z1 - z0, key);
        }

        /// <summary>Module de la ruelle (le long de -X). nord : face +Z ; sud : face -Z.</summary>
        static void AlleyModule(Transform parent, bool north, float x0, float x1, MedinaStreetBuilder.Spec spec)
        {
            float len = Mathf.Abs(x1 - x0), xc = (x0 + x1) / 2;
            string key = $"alley_{(north ? "N" : "S")}_{-x0:0.#}".Replace(',', '.');
            var t = Group(key, parent).transform;
            t.SetPositionAndRotation(new Vector3(xc, 0, north ? AlleyZ - AlleyHalf : AlleyZ + AlleyHalf), Quaternion.LookRotation(north ? Vector3.back : Vector3.forward));
            MedinaStreetBuilder.BuildModuleContent(spec, t, len, key);
        }

        /// <summary>Module de l'impasse (le long de +Z). ouest : face +X ; est : face -X.</summary>
        static void ImpasseModule(Transform parent, bool west, float z0, float z1, MedinaStreetBuilder.Spec spec)
        {
            string key = $"impasse_{(west ? "W" : "E")}";
            var t = Group(key, parent).transform;
            t.SetPositionAndRotation(new Vector3(west ? ImpasseX - ImpasseHalf : ImpasseX + ImpasseHalf, 0, (z0 + z1) / 2), Quaternion.LookRotation(west ? Vector3.left : Vector3.right));
            MedinaStreetBuilder.BuildModuleContent(spec, t, z1 - z0, key);
        }

        /// <summary>Mur du fond de l'impasse avec une porte cloutée entrouverte : un rai de lumière chaude filtre de l'intérieur.</summary>
        static void BuildAjarDoor(Transform parent, Transform fx)
        {
            var g = Group("Dar_AjarDoor", parent).transform;
            float w = 1.2f, h = 2.25f, z = ImpasseEnd, half = ImpasseHalf + 0.4f;
            Box("Wall_L", g, new Vector3(half - w / 2, 6.4f, 0.6f), Mt("M_Plaster_White"), new Vector3(ImpasseX - (w / 2 + (half - w / 2) / 2), 3.2f, z + 0.3f), null, true);
            Box("Wall_R", g, new Vector3(half - w / 2, 6.4f, 0.6f), Mt("M_Plaster_White"), new Vector3(ImpasseX + (w / 2 + (half - w / 2) / 2), 3.2f, z + 0.3f), null, true);
            Box("Wall_Top", g, new Vector3(w, 6.4f - h, 0.6f), Mt("M_Plaster_White"), new Vector3(ImpasseX, h + (6.4f - h) / 2, z + 0.3f), null, true);
            Box("Plinth", g, new Vector3(half * 2, 0.45f, 0.08f), Mt("M_Shutter_Blue"), new Vector3(ImpasseX, 0.225f, z - 0.02f));
            // encadrement de pierre (kadhel) et seuil
            Box("Frame_L", g, new Vector3(0.18f, h + 0.1f, 0.22f), Mt("M_Stone_Kadhal"), new Vector3(ImpasseX - w / 2 - 0.09f, (h + 0.1f) / 2, z - 0.05f));
            Box("Frame_R", g, new Vector3(0.18f, h + 0.1f, 0.22f), Mt("M_Stone_Kadhal"), new Vector3(ImpasseX + w / 2 + 0.09f, (h + 0.1f) / 2, z - 0.05f));
            Box("Frame_Top", g, new Vector3(w + 0.54f, 0.24f, 0.24f), Mt("M_Stone_Kadhal"), new Vector3(ImpasseX, h + 0.12f, z - 0.05f));
            Box("Threshold", g, new Vector3(w + 0.3f, 0.06f, 0.4f), Mt("M_Kadhal"), new Vector3(ImpasseX, 0.03f, z - 0.05f));
            // l'intérieur : vestibule sombre (skifa), éclairé d'une lampe
            Box("Skifa_Floor", g, new Vector3(2.6f, 0.1f, 2.6f), Mt("M_Kadhal"), new Vector3(ImpasseX, -0.05f, z + 1.6f));
            Box("Skifa_Back", g, new Vector3(2.6f, 3f, 0.3f), Mt("M_Plaster_Sand"), new Vector3(ImpasseX, 1.5f, z + 2.9f));
            Box("Skifa_L", g, new Vector3(0.3f, 3f, 2.6f), Mt("M_Plaster_Sand"), new Vector3(ImpasseX - 1.3f, 1.5f, z + 1.6f));
            Box("Skifa_R", g, new Vector3(0.3f, 3f, 2.6f), Mt("M_Plaster_Sand"), new Vector3(ImpasseX + 1.3f, 1.5f, z + 1.6f));
            Box("Skifa_Ceiling", g, new Vector3(2.6f, 0.2f, 2.6f), Mt("M_Wood_Dark"), new Vector3(ImpasseX, 3.0f, z + 1.6f));
            PointLight("Skifa_Lamp", g, new Vector3(ImpasseX + 0.3f, 2.0f, z + 1.4f), new Color(1f, 0.66f, 0.38f), 2.8f, 4.5f);
            // le battant, entrouvert vers l'intérieur (pivot sur le montant gauche), clous de fer
            var hinge = Group("Leaf_Hinge", g, new Vector3(ImpasseX - w / 2, 0, z + 0.02f), Quaternion.Euler(0, -58f, 0)).transform;
            Box("Leaf", hinge, new Vector3(w, h - 0.02f, 0.07f), Mt("M_DoorPaint_Blue"), new Vector3(w / 2, h / 2, 0.035f));
            for (int r = 0; r < 6; r++) for (int c = 0; c < 3; c++)
                Sphere("Stud", hinge, 0.018f, Mt("M_Iron_Aged"), new Vector3(0.22f + c * 0.38f, 0.35f + r * 0.32f, -0.01f));
            // le passage est libre (le joueur s'arrête au seuil : le défi se valide avant d'entrer)
            var block = Group("Threshold_Blocker", g, new Vector3(ImpasseX, 1.2f, z + 0.25f)).AddComponent<BoxCollider>();
            block.size = new Vector3(w, 2.4f, 0.2f);
        }
    }
}

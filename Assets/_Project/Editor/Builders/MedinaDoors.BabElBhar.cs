using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Bab el Bhar, la Porte de la Mer : la grande porte de sortie de la médina, au bout de la ruelle de l'est.
    /// Reconstitution : arc outrepassé en claveaux alternés clairs et sombres (ablaq) sous un alfiz, deux lourds vantaux de bois
    /// sombre cloutés de fer, pivotant sur leurs gonds (bords extérieurs), une petite porte (khoukha) dans le vantail gauche,
    /// un tympan fixe au-dessus de la traverse, des anneaux heurtoirs. Quatre médaillons de clous attendent les motifs des
    /// fragments gagnés dans la médina (croissant, cyprès, étoile, poisson) : c'est la condition d'ouverture du jeu.
    /// Derrière, un court passage voûté (skifa) baigné de la lumière de la mer, visible quand la porte s'ouvre.
    /// Le repère : origine au nu du mur, au centre de l'arc ; -Z local vers la placette (face avant), +Z dans la maçonnerie.
    /// </summary>
    public static partial class MedinaDoors
    {
        public const float BabWidth = 2.5f, BabSpring = 3.2f, BabHs = 0.22f, BabReveal = 0.55f, BabWallDepth = 0.8f, BabPassage = 3.6f;
        public const float BabLeafBottom = 0.1f;
        const string BabFolder = "Assets/_Project/Art/Materials/Progression";

        public static readonly DoorDesign BabElBharDesign = new()
        {
            Id = "05_BabElBhar", Width = BabWidth, Height = BabSpring, Horseshoe = BabHs,
            Leaf = "M_WoodAged_Dark", Studs = "M_Iron_Aged", Metal = "M_Iron_Aged", StudRadius = 0.021f, Khoukha = true,
            Knocker = DoorKnocker.RingPair, Frame = DoorFrame.AblaqArch, Band = 0.44f, Protrude = 0.17f, Reveal = BabReveal,
            Alfiz = true, Keystone = true, Pattern = StudPattern.Monumental, Seed = 55,
        };

        /// <summary>Emplacements des médaillons : (motif, vantail gauche ?, médaillon du haut ?).</summary>
        public static readonly (DoorMotif motif, bool left, bool upper)[] BabMedallions =
        {
            (DoorMotif.Croissant, true, true), (DoorMotif.Cypres, true, false), (DoorMotif.Etoile, false, true), (DoorMotif.Poisson, false, false),
        };

        // ---------------------------------------------------------------- matériaux propres à la porte
        public static Material BabMaterial(string name, System.Action<Material> fill)
        {
            MedinaAssetUtil.EnsureFolder(BabFolder);
            string path = $"{BabFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, path); }
            fill(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Laiton des médaillons : celui des heurtoirs, avec une émission pilotée par la porte (MaterialPropertyBlock).</summary>
        public static Material BabBrass() => BabMaterial("M_BabElBhar_LaitonMedaillon", m =>
        {
            var src = M("M_Brass_Aged");
            if (src != null) { m.shader = src.shader; m.CopyPropertiesFromMaterial(src); }
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        });

        /// <summary>Lumière de l'autre côté : surface sombre dont seule l'émission s'allume à l'ouverture.</summary>
        public static Material BabSeaLight() => BabMaterial("M_BabElBhar_LumiereMer", m =>
        {
            m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.06f));
            m.SetFloat("_Smoothness", 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        });

        // ---------------------------------------------------------------- construction
        /// <summary>Construit la porte dans <paramref name="t"/> (mur, encadrement, vantaux sur gonds, médaillons, passage).</summary>
        public static void BuildBabElBhar(Transform t, float wallLength, float wallHeight)
        {
            var d = BabElBharDesign;
            var stone = M("M_Stone_Kadhal");
            var op = OpeningFor(d, 0f);
            op.reveal = BabWallDepth; // tableaux sur toute l'épaisseur : le mur n'est jamais creux vu de biais, porte ouverte
            var ops = new List<MedinaFacade.Opening> { op };

            // ---- le mur de la porte (collisions posées à la main : la baie doit rester franchissable)
            MedinaFacade.Wall(t, "babelbhar_wall", wallLength, 0f, wallHeight, BabWallDepth, 0f, ops, stone, M("M_Kadhal"), false, false);
            var mason = new MeshBuilder(1);
            MedinaFacade.Plinth(mason, wallLength, 0f, ops, 5501);
            mason.ToObject("Plinth", t, "babelbhar_plinth", new[] { M("M_Kadhal") });
            MedinaFacade.Grime(t, wallLength, wallHeight, 0f, 0f, ops, 5502);
            float half = d.Width / 2f, sideW = (wallLength / 2f - half);
            foreach (var sx in new[] { -1f, 1f })
                Collider(t, "Col_Mur", new Vector3(sx * (half + sideW / 2f), wallHeight / 2f, BabWallDepth / 2f), new Vector3(sideW, wallHeight, BabWallDepth));
            float topY = op.Top;
            Collider(t, "Col_DessusArc", new Vector3(0, (topY - 0.3f + wallHeight) / 2f, BabWallDepth / 2f), new Vector3(d.Width, wallHeight - topY + 0.3f, BabWallDepth));

            // ---- encadrement : arc ablaq sous alfiz, écoinçons sculptés
            BuildFrame(d, t);
            // couronnement : corniche de pierre et merlons (une porte de rempart)
            var crown = new MeshBuilder(1);
            crown.BevelBox(0, new Vector3(0, d.OuterTop + 0.55f, -0.1f), new Vector3(d.OuterHalfWidth * 2f + 0.5f, 0.16f, 0.24f), 0.02f, Quaternion.identity);
            crown.BevelBox(0, new Vector3(0, d.OuterTop + 0.68f, -0.06f), new Vector3(d.OuterHalfWidth * 2f + 0.3f, 0.1f, 0.16f), 0.015f, Quaternion.identity);
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Lerp(-wallLength / 2f + 0.45f, wallLength / 2f - 0.45f, i / 6f);
                crown.BevelBox(0, new Vector3(x, wallHeight + 0.28f, 0.4f), new Vector3(0.48f, 0.56f, 0.8f), 0.02f, Quaternion.identity);
            }
            crown.ToObject("Couronnement", t, "babelbhar_crown", new[] { M("M_Stone_Light") });

            // ---- seuil de marbre usé, une marche
            var th = new MeshBuilder(1);
            th.BevelBox(0, new Vector3(0, 0.04f, BabReveal / 2f - 0.06f), new Vector3(d.Width + 0.2f, 0.08f, BabReveal + 0.32f), 0.02f, Quaternion.identity);
            th.BevelBox(0, new Vector3(0, 0.025f, -0.42f), new Vector3(d.Width + 1.1f, 0.05f, 0.36f), 0.015f, Quaternion.identity);
            th.ToObject("Seuil", t, "babelbhar_threshold", new[] { M("M_Marble") });

            // ---- le tympan fixe, au-dessus de la traverse
            BuildBabTympanum(d, t);

            // ---- les deux vantaux sur leurs gonds
            var brass = BabBrass();
            float lw = d.Width / 2f - 0.006f, lh = d.Height - BabLeafBottom - 0.06f;
            var meds = new List<Renderer>();
            for (int s = -1; s <= 1; s += 2)
            {
                bool left = s < 0;
                var hinge = new GameObject(left ? "Gond_Gauche" : "Gond_Droit").transform;
                hinge.SetParent(t, false);
                hinge.localPosition = new Vector3(s * d.Width / 2f, BabLeafBottom, BabReveal);
                var leaf = BuildBabLeaf(d, lw, lh, left, brass, meds);
                leaf.transform.SetParent(hinge, false);
                leaf.transform.localPosition = new Vector3(-s * lw / 2f, 0, 0);
                var bc = leaf.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, lh / 2f, -LeafT / 2f); bc.size = new Vector3(lw, lh, LeafT + 0.04f);
                // pivot apparent : crapaudine de fer au pied, collier en haut
                PartMesh("Crapaudine", hinge, MedinaKit.CylinderMesh, M("M_Iron_Aged"), new Vector3(0, -0.02f, -LeafT / 2f), null, new Vector3(0.09f, 0.03f, 0.09f));
                PartMesh("Collier", hinge, MedinaKit.CylinderMesh, M("M_Iron_Aged"), new Vector3(0, lh - 0.05f, -LeafT / 2f), null, new Vector3(0.07f, 0.05f, 0.07f));
                foreach (var r in hinge.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            }

            // ---- filet de lumière sous les vantaux (la porte est prête : la mer est derrière)
            var leak = new MeshBuilder(1);
            leak.BevelBox(0, new Vector3(0, BabLeafBottom - 0.012f, BabReveal + 0.03f), new Vector3(d.Width - 0.04f, 0.03f, 0.02f), 0, Quaternion.identity);
            var leakGo = leak.ToObject("FiletDeLumiere", t, "babelbhar_leak", new[] { BabSeaLight() });
            leakGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(leakGo, 0);

            BuildBabPassage(d, t);
        }

        static void Collider(Transform parent, string name, Vector3 c, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = c;
            go.AddComponent<BoxCollider>().size = size;
        }

        static GameObject PartMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3? euler, Vector3 scale) =>
            MedinaKit.Mesh(name, parent, mesh, mat, pos, euler, scale);

        /// <summary>Tympan fixe en bois clouté : éventail de rayons de clous, bordure, boss central ; traverse moulurée dessous.</summary>
        static void BuildBabTympanum(DoorDesign d, Transform t)
        {
            var g = MedinaMasonry.ArchGeo.From(d.Width, d.Height, d.Horseshoe);
            var outline = MedinaMeshes.ArchOutline(d.Width - 0.01f, d.Height, d.Horseshoe, 32);
            var tymp = new List<Vector2>();
            for (int i = 2; i < outline.Count; i++) tymp.Add(outline[i]);
            var mb = new MeshBuilder(2);
            var m = Matrix4x4.Translate(new Vector3(0, 0, BabReveal));
            mb.Prism(0, tymp, -LeafT, 0, m, true, true, true, new Vector2(0, d.Height + 0.05f));
            // traverse (dormant) entre vantaux et tympan
            mb.BevelBox(0, new Vector3(0, d.Height - 0.03f, BabReveal - LeafT - 0.02f), new Vector3(d.Width - 0.02f, 0.16f, 0.06f), 0.012f, Quaternion.identity);
            var stud = StudMesh;
            void S(Vector2 p, float r) => mb.AddMesh(1, stud, Matrix4x4.TRS(new Vector3(p.x, p.y, BabReveal - LeafT + 0.002f), Quaternion.Euler(-90, 0, 0), new Vector3(r, r * 0.75f, r)));
            var c = new Vector2(0, d.Height + 0.08f);
            for (int k = 1; k < 12; k++)
            {
                float a = Mathf.PI * k / 12f; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (float r = 0.2f; r < g.R - 0.16f; r += 0.09f) S(c + dir * r, 0.019f);
            }
            int n = 30;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(g.startA, g.endA, i / (float)n);
                var p = g.At(a, g.R - 0.07f);
                if (p.y > d.Height + 0.06f) S(p, 0.019f);
            }
            S(c, 0.05f);
            for (float x = -d.Width / 2f + 0.1f; x <= d.Width / 2f - 0.09f; x += 0.085f) S(new Vector2(x, d.Height - 0.03f), 0.017f);
            var go = mb.ToObject("Tympan", t, "babelbhar_tympanum", new[] { M(d.Leaf), M(d.Studs) });
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, (d.Height + g.Top) / 2f, BabReveal - LeafT / 2f); bc.size = new Vector3(d.Width, g.Top - d.Height, LeafT);
        }

        /// <summary>Un vantail : cadre mouluré, traverses, champ haut à médaillon, champ bas à khoukha (gauche) ou losange (droit).</summary>
        static GameObject BuildBabLeaf(DoorDesign d, float w, float h, bool left, Material brass, List<Renderer> medRenderers)
        {
            var L = new Leaf { w = w, h = h, arched = false };
            var mb = new MeshBuilder(3);
            var outline = new List<Vector2> { new(-w / 2, 0), new(w / 2, 0), new(w / 2, h), new(-w / 2, h) };
            mb.Prism(0, outline, -LeafT, 0, Matrix4x4.identity, true, true, true, new Vector2(0, h * 0.5f));
            L.border = 0.12f;
            BorderMolding(mb, L, outline);
            Rail(mb, L, 0.08f, 0.16f);
            const float mid = 1.9f, sp = 0.082f;
            Rail(mb, L, mid, 0.14f);
            Path(L, OutlinePath(L, L.border * 0.5f), sp);
            Path(L, OutlinePath(L, L.border + 0.07f), sp);
            Line(L, new Vector2(-w / 2 + L.border, 0.08f), new Vector2(w / 2 - L.border, 0.08f), sp);
            Line(L, new Vector2(-w / 2 + L.border, mid), new Vector2(w / 2 - L.border, mid), sp);

            float yU = (mid + 0.07f + h - L.border) / 2f, yL = 1.0f;
            // champ haut : couronne de clous et quatre gros clous d'angle
            Circle(L, new Vector2(0, yU), 0.4f, 34);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sy in new[] { -1f, 1f })
                Big(L, new Vector2(sx * (w / 2 - L.border - 0.14f), yU + sy * 0.42f), 0.03f);
            // champ bas
            if (left)
            {
                float kw = 0.82f, kh = 1.72f;
                Khoukha(mb, L, kw, kh);
                Path(L, new List<Vector2> { new(-kw / 2 + 0.03f, 0.19f), new(-kw / 2 + 0.03f, kh - 0.03f), new(kw / 2 - 0.03f, kh - 0.03f), new(kw / 2 - 0.03f, 0.19f) }, sp);
                Lozenge(L, new Vector2(0, yL), 0.3f, 0.55f, sp * 0.9f); // le cyprès, haut et étroit, dans un losange
            }
            else
            {
                Lozenge(L, new Vector2(0, yL), w / 2 - L.border - 0.06f, 0.74f, sp * 0.9f);
                Circle(L, new Vector2(0, yL), 0.33f, 28);
                foreach (var sy in new[] { -1f, 1f }) Big(L, new Vector2(0, yL + sy * 0.6f), 0.026f);
            }
            var stud = StudMesh;
            foreach (var p in L.studs) AddStud(mb, L, stud, p, d.StudRadius, -LeafT);
            for (int i = 0; i < L.bigStuds.Count; i += 3) AddStud(mb, L, stud, new Vector2(L.bigStuds[i], L.bigStuds[i + 1]), L.bigStuds[i + 2], -LeafT);
            var go = mb.ToObject("Vantail", null, $"babelbhar_leaf_{(left ? "L" : "R")}", new[] { M(d.Leaf), M(d.Studs), M("M_Recess_Dark") });

            // ---- médaillons : les clous du motif (laiton) et, tant qu'il manque, les trous qui l'attendent
            foreach (var (motif, l, upper) in BabMedallions)
            {
                if (l != left) continue;
                var p = DoorPatternLibrary.Get(motif);
                var root = new GameObject($"Medaillon_{p.id}").transform;
                root.SetParent(go.transform, false);
                root.localPosition = new Vector3(0, upper ? yU : yL, 0);
                var studs = new MeshBuilder(1);
                foreach (var s in p.studs)
                    studs.AddMesh(0, stud, Matrix4x4.TRS(new Vector3(s.x, s.y, -LeafT + 0.002f), Quaternion.Euler(-90, 0, 0), new Vector3(0.019f, 0.016f, 0.019f)));
                var sg = studs.ToObject("Clous", root, $"babelbhar_med_{motif}_studs", new[] { brass });
                medRenderers.Add(sg.GetComponent<MeshRenderer>());
                var holes = new MeshBuilder(1);
                foreach (var s in p.studs)
                    holes.AddMesh(0, MedinaKit.CylinderMesh, Matrix4x4.TRS(new Vector3(s.x, s.y, -LeafT - 0.0006f), Quaternion.Euler(90, 0, 0), new Vector3(0.011f, 0.0008f, 0.011f)));
                holes.ToObject("Empreintes", root, $"babelbhar_med_{motif}_holes", new[] { M("M_Recess_Dark") });
            }

            // ---- ferrures : grands anneaux au bord de rencontre, serrure et anneau de la khoukha (gauche), poignée (droit)
            float zf = -LeafT - MoldD, meet = left ? w / 2 - 0.24f : -(w / 2 - 0.24f);
            PrefabFactory.Place(KnockerRing(d.Metal, 0.12f), go.transform, new Vector3(meet, 2.1f, zf));
            if (left)
            {
                PrefabFactory.Place(LockPlate("M_Iron_Aged"), go.transform, new Vector3(w / 2 - 0.13f, 1.12f, -LeafT));
                // l'entrée de la serrure : +Z entre dans le vantail (la clé de Sidi Bou Saïd s'y engage)
                var trou = new GameObject("TrouDeSerrure").transform; trou.SetParent(go.transform, false);
                trou.localPosition = new Vector3(w / 2 - 0.13f, 1.14f, -LeafT - 0.018f);
                PrefabFactory.Place(KnockerRing(d.Metal, 0.06f), go.transform, new Vector3(0.24f, 1.42f, zf));
            }
            else PrefabFactory.Place(DropHandle(), go.transform, new Vector3(-(w / 2 - 0.17f), 1.18f, zf));
            return go;
        }

        /// <summary>Le passage voûté derrière la porte, éclairé par la mer : invisible porte close, lumineux à l'ouverture.</summary>
        static void BuildBabPassage(DoorDesign d, Transform t)
        {
            var g = new GameObject("Passage_VersLaMer").transform; g.SetParent(t, false);
            float z0 = BabWallDepth, z1 = BabWallDepth + BabPassage, hw = 1.4f, H = 3.6f;
            var plaster = M("M_Plaster_Sand");
            MedinaKit.Box("Sol", g, new Vector3(hw * 2 + 0.4f, 0.2f, z1 - z0 + BabWallDepth), M("M_Kadhal"), new Vector3(0, -0.1f, (z0 + z1) / 2f - BabWallDepth / 2f), null, true);
            foreach (var sx in new[] { -1f, 1f })
                MedinaKit.Box("Mur", g, new Vector3(0.3f, H + 0.5f, z1 - z0), plaster, new Vector3(sx * (hw + 0.15f), (H + 0.5f) / 2f, (z0 + z1) / 2f), null, true);
            // la baie est plus étroite que le passage : retours de mur derrière l'arc
            foreach (var sx in new[] { -1f, 1f })
                MedinaKit.Box("Retour", g, new Vector3(hw - d.Width / 2f + 0.02f, H + 0.5f, 0.12f), plaster, new Vector3(sx * (d.Width / 2f + (hw - d.Width / 2f) / 2f), (H + 0.5f) / 2f, z0 + 0.06f));
            MedinaKit.Box("Plafond", g, new Vector3(hw * 2 + 0.6f, 0.3f, z1 - z0 + 0.2f), plaster, new Vector3(0, H + 0.15f, (z0 + z1) / 2f));
            for (int i = 0; i < 6; i++)
                MedinaKit.Box("Poutre", g, new Vector3(hw * 2, 0.13f, 0.13f), M("M_Wood_Dark"), new Vector3(0, H - 0.06f, z0 + 0.3f + i * (z1 - z0 - 0.6f) / 5f));
            // le bout du passage : la lumière (un voile lumineux, pas de géométrie à voir : le fondu commence quand on s'en approche)
            var glow = MedinaKit.Box("LumiereDeLaMer", g, new Vector3(hw * 2 + 0.2f, H + 0.3f, 0.05f), BabSeaLight(), new Vector3(0, H / 2f, z1 - 0.05f));
            glow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(glow, 0);
            var bl = MedinaKit.Box("Fond_Collision", g, new Vector3(hw * 2, H, 0.3f), plaster, new Vector3(0, H / 2f, z1 + 0.2f), null, true);
            Object.DestroyImmediate(bl.GetComponent<MeshRenderer>()); Object.DestroyImmediate(bl.GetComponent<MeshFilter>());
            var lgo = new GameObject("Lumiere_Mer"); lgo.transform.SetParent(g, false); lgo.transform.localPosition = new Vector3(0, 2.1f, z1 - 0.9f);
            var light = lgo.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.96f, 0.88f); light.range = 9f; light.intensity = 0f; light.shadows = LightShadows.None;
            light.enabled = false;
        }
    }
}

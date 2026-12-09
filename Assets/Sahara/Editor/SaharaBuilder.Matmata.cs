using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    public static partial class SaharaBuilder
    {
        const string NomMatmata = "Matmata_Troglodyte";

        /// <summary>
        /// Commande « matmata » : installe (ou réinstalle) la maison troglodyte dans la scène du Sahara déjà construite,
        /// sans régénérer l'erg : seule une zone de ≈ 84 m de la tuile centrale est retouchée.
        /// </summary>
        public static string InstallerMatmata()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            if (racine == null) return "ÉCHEC : racine SAHARA_GrandErg_Douz introuvable (reconstruire l'erg)";
            _env = racine.Find("Environnement"); _jeu = racine.Find("Gameplay");
            var terrain = _env.Find("Erg")?.GetComponentsInChildren<Terrain>().FirstOrDefault(t => t.name == "Erg_0_0");
            if (terrain == null) return "ÉCHEC : tuile centrale Erg_0_0 introuvable";
            var sb = new StringBuilder();
            sb.AppendLine(MatmataSA.RetoucherTerrain(terrain));
            sb.AppendLine(DegagerEmprise());
            sb.AppendLine(ConstruireMatmata(racine));
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        /// <summary>Retire les plantes, cailloux et dalles qui tomberaient dans la cour, la tranchée ou sur les déblais.</summary>
        static string DegagerEmprise()
        {
            int tris = 0, objets = 0;
            var veg = _env.Find("Vegetation");
            if (veg != null)
                foreach (var mf in veg.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = mf.sharedMesh; var mr = mf.GetComponent<Renderer>();
                    if (mesh == null || mr == null) continue;
                    var b = mr.bounds;
                    if (b.max.x < MatmataSA.Centre.x - 60 || b.min.x > MatmataSA.Centre.x + 60 || b.max.z < MatmataSA.Centre.y - 60 || b.min.z > MatmataSA.Centre.y + 60) continue;
                    tris += RetirerComposantes(mesh, mf.transform);
                }
            var aff = _env.Find("Affleurements");
            if (aff != null)
                foreach (Transform t in aff.Cast<Transform>().ToList())
                    if (MatmataSA.Exclu(t.position.x, t.position.z, 14f)) { Object.DestroyImmediate(t.gameObject); objets++; }
            return $"emprise dégagée : {tris} triangles de végétation retirés, {objets} dalles retirées";
        }

        /// <summary>Supprime d'un maillage combiné les touffes (composantes connexes) dont le centre tombe dans l'emprise.</summary>
        static int RetirerComposantes(Mesh mesh, Transform tr)
        {
            int retires = 0;
            var v = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                var parent = new int[v.Length]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
                int Racine(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
                for (int k = 0; k < t.Length; k += 3) { int a = Racine(t[k]), b = Racine(t[k + 1]), c = Racine(t[k + 2]); parent[b] = a; parent[Racine(c)] = a; }
                var somme = new Dictionary<int, (Vector3, int)>();
                for (int k = 0; k < t.Length; k++)
                {
                    int r = Racine(t[k]); somme.TryGetValue(r, out var e);
                    somme[r] = (e.Item1 + tr.TransformPoint(v[t[k]]), e.Item2 + 1);
                }
                var garde = new List<int>(t.Length);
                for (int k = 0; k < t.Length; k += 3)
                {
                    var (p, n) = somme[Racine(t[k])]; p /= n;
                    if (MatmataSA.Exclu(p.x, p.z)) { retires += 3; continue; }
                    garde.Add(t[k]); garde.Add(t[k + 1]); garde.Add(t[k + 2]);
                }
                if (garde.Count != t.Length) mesh.SetTriangles(garde, s);
            }
            if (retires > 0) { mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); }
            return retires / 3;
        }

        /// <summary>Construit la maison (maillages enregistrés, objets, collisions) et ses points de vue.</summary>
        static Terrain _terrainMatmata;

        static string ConstruireMatmata(Transform racine)
        {
            _terrainMatmata = _env.Find("Erg")?.GetComponentsInChildren<Terrain>().FirstOrDefault(t => t.name == "Erg_0_0");
            var ancien = _env.Find(NomMatmata); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            var cams = racine.Find("_Cameras");
            foreach (var nom in new[] { "Zones/Zone_Matmata_Cour", "Zones/Zone_Matmata_Tranchee", "_QC/QC_M1_Matmata_DansLErg", "_QC/QC_M2_Matmata_LaCour", "_QC/QC_M3_Matmata_PortesEtObjets", "_QC/QC_M4_Matmata_Entree" })
            { var t = cams?.Find(nom); if (t != null) Object.DestroyImmediate(t.gameObject); }

            MedinaAssetUtil.EnsureFolder(MatmataSA.DossierMaillages);
            var mm = MatmataSA.Materiaux_();
            var ouv = MatmataSA.Ouvertures();
            var maison = Groupe(NomMatmata, _env, MatmataSA.Origine);
            int tris = 0;

            GameObject Piece(string nom, Mesh mesh, Material[] mats, bool collision, ShadowCastingMode ombres = ShadowCastingMode.TwoSided, Transform parent = null)
            {
                string chemin = $"{MatmataSA.DossierMaillages}/{mesh.name}.asset";
                AssetDatabase.DeleteAsset(chemin); AssetDatabase.CreateAsset(mesh, chemin);
                var go = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent ?? maison, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = mats; mr.shadowCastingMode = ombres;
                if (collision) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                tris += mesh.triangles.Length / 3;
                return go;
            }

            var cour = Groupe("Cour", maison);
            Piece("Paroi", MatmataSA.ParoiCour(ouv), new[] { mm.paroi }, true, parent: cour);
            Piece("Fond", MatmataSA.FondCour(), new[] { mm.sol }, true, parent: cour);
            Piece("Pieces_Niches_Greniers", MatmataSA.Pieces(ouv), new[] { mm.paroi, mm.interieur, mm.fond, mm.chaux }, true, parent: cour);
            Piece("Portes", MatmataSA.Portes(ouv), new[] { mm.bois, mm.paroi, mm.chaux }, true, parent: cour);

            var entree = Groupe("Entree", maison);
            var porte = ouv.First(o => o.tunnel);
            var mEntree = MatmataSA.Entree(porte, out var rampe);
            Piece("Tunnel_Tranchee_Marches", mEntree, new[] { mm.paroi, mm.abords }, false, parent: entree).AddComponent<MeshCollider>().sharedMesh = mEntree;
            var r = Piece("Rampe_Collision", rampe, new[] { mm.sol }, true, ShadowCastingMode.Off, entree);
            r.GetComponent<MeshRenderer>().enabled = false;

            Piece("Abords_TerreTassee", MatmataSA.Abords(_terrainMatmata == null ? null : q => _terrainMatmata.SampleHeight(MatmataSA.Origine + new Vector3(q.x, 0, q.y)) + _terrainMatmata.transform.position.y - MatmataSA.Origine.y), new[] { mm.abords }, true, ShadowCastingMode.Off, maison);

            var objets = Piece("Objets", MatmataSA.Objets(ouv, out var obstacles), new[] { mm.terreCuite, mm.halfa, mm.margoum, mm.bois, mm.pierre, mm.paroi, mm.fond }, false, ShadowCastingMode.On, maison);
            foreach (var (c, taille) in obstacles)
            {
                var bc = objets.AddComponent<BoxCollider>(); bc.center = c; bc.size = taille;
            }
            Pierres(maison);

            // ------- points de vue : quatre plans de contrôle (jamais actifs en jeu) et deux zones de jeu
            var O = MatmataSA.Origine;
            Vector3 P(float az, float r, float y) { var d = new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0, Mathf.Cos(az * Mathf.Deg2Rad)); return O + d * r + Vector3.up * y; }
            Vector3 SolEn(float az, float r, float dessus) { var p = P(az, r, 0); return Sol(p.x, p.z, dessus); }
            var qc = cams.Find("_QC") ?? Groupe("_QC", cams);
            float fond = -MatmataSA.Profondeur;
            float s0 = MatmataSA.DebutTranchee, s1 = MatmataSA.FinTranchee, az = MatmataSA.AzEntree;
            CamFixe(qc, "QC_M1_Matmata_DansLErg", SolEn(176f, 46f, 6.5f), P(0f, 3f, -2.2f), 46f, -10);
            CamFixe(qc, "QC_M2_Matmata_LaCour", P(268f, 8.6f, 8.2f), P(75f, 2.2f, fond + 0.6f), 52f, -10);
            CamFixe(qc, "QC_M3_Matmata_PortesEtObjets", P(258f, 3.0f, fond + 1.55f), P(88f, 4.6f, fond + 0.95f), 50f, -10);
            // en haut de l'escalier, à hauteur d'homme, le regard plonge vers le tunnel
            Vector3 Axe(float s, float y) { var d = new Vector3(Mathf.Sin(az * Mathf.Deg2Rad), 0, Mathf.Cos(az * Mathf.Deg2Rad)); return O + d * s + Vector3.Cross(Vector3.up, d) * MatmataSA.Decalage(s) + Vector3.up * y; }
            CamFixe(qc, "QC_M4_Matmata_Entree", Axe(s1 + 0.9f, 1.75f), Axe(s0 + 1.2f, fond + 0.9f), 60f, -10);

            var zones = cams.Find("Zones");
            if (zones != null)
            {
                Vector2 C2 = MatmataSA.Centre;
                Vector2 axe = new Vector2(Mathf.Sin(az * Mathf.Deg2Rad), Mathf.Cos(az * Mathf.Deg2Rad));
                // dans la cour : depuis le bord sud-ouest, en surplomb, la caméra pivote pour garder le voyageur
                Zone(zones, "Matmata_Cour", C2 + axe * 1.5f, new Vector2(14f, 15f), az, 6, P(232f, 8.4f, 7.6f), P(52f, 1.5f, fond + 0.8f), 52f);
                // dans la tranchée : depuis le haut des marches, dans l'axe
                var milieu = C2 + axe * ((s0 + s1) * 0.5f);
                Zone(zones, "Matmata_Tranchee", milieu, new Vector2(5f, s1 - s0 + 1.5f), az, 6, P(az, s1 + 4.5f, 4.2f), P(az, s0, fond + 1.0f), 48f);
            }
            string carte = InstallerCarte(racine);
            return $"{carte}\nmaison troglodyte : {tris} triangles, {maison.GetComponentsInChildren<MeshRenderer>().Length} objets de rendu, {obstacles.Count} obstacles ; 4 plans QC_M*, 2 zones de caméra";
        }

        // ==================================================================== carte interactive du désert
        const string CheminFondDeCarte = "Assets/Sahara/Art/Carte/T_SA_FondDeCarte.png";

        /// <summary>
        /// Installe la carte du désert (boussole, médaillon, grande carte [M]) sur les systèmes de la scène et prépare
        /// son fond : l'erg filmé de dessus, passé en encre sur parchemin, avec un quadrillage de 200 m.
        /// </summary>
        static string InstallerCarte(Transform racine)
        {
            var systemes = racine.Find("Gameplay/Systemes");
            var joueur = racine.Find("Gameplay/Player_Voyageur");
            if (systemes == null || joueur == null) return "carte : systèmes ou voyageur introuvables";
            var fond = PreparerFondDeCarte();
            var carte = systemes.GetComponent<SaharaCarte>() ?? systemes.gameObject.AddComponent<SaharaCarte>();
            carte.theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/UITheme_Medina.asset");
            carte.pictos = AssetDatabase.LoadAssetAtPath<MapConfig>("Assets/_Project/ScriptableObjects/Locations/MapConfig.asset");
            carte.fond = fond;
            carte.mondeMin = new Vector2(-DemiCarte, -DemiCarte); carte.mondeTaille = 2f * DemiCarte;
            carte.joueur = joueur;
            // positions prises dans la scène construite (le point de départ et l'étape du sommet)
            var spawn = racine.Find("Gameplay/PlayerSpawn");
            var sommet = racine.Find("Gameplay/ParcoursDeTest/Etape_05_SommetDeLaDune");
            if (spawn == null || sommet == null) return "carte : point de départ ou sommet introuvable";
            carte.lieux = new List<SaharaCarte.Lieu>
            {
                new() { nom = "Maison troglodyte", court = "Maison", objectif = true, arche = true, rayonArrivee = 12f, position = MatmataSA.Origine,
                        detail = "Une maison creusée dans la terre, à la manière de Matmata : une cour ronde à ciel ouvert, six mètres sous le sol, et des pièces voûtées taillées tout autour.\n\nOn y descend par l'escalier de la tranchée, côté nord-ouest." },
                new() { nom = "Ksar des greniers", court = "Ksar", drapeau = "sahara.indice.1", arche = true, rayonArrivee = 30f, position = KsarSA.Centre,
                        detail = "Un ksar de greniers collectifs, à la manière de Ksar Ouled Soltane : des ghorfas voûtées empilées sur trois et quatre niveaux autour d'une cour fermée.\n\nOn y entre par la porte voûtée, côté nord-ouest." },
                new() { nom = "Oasis de la source", court = "Oasis", drapeau = "sahara.indice.2", rayonArrivee = 40f, position = new Vector3(OasisSA.Centre.x, OasisSA.Sol, OasisSA.Centre.y),
                        detail = "Une source chaude au creux des dunes, comme à Ksar Ghilane : un bassin, le ruisseau qui s'en échappe et la palmeraie de dattiers.\n\nUne halte sous un abri de palmes, à l'ouest du bassin." },
                new() { nom = "Sommet de la grande dune", court = "Sommet", drapeau = "sahara.indice.3", rayonArrivee = 10f, position = sommet.position,
                        detail = "Le plus haut point des environs. De là-haut on voit tout le couloir et, au sud-est, le cercle sombre de la maison creusée." },
                new() { nom = "Point de départ", court = "Départ", rayonArrivee = 8f, position = spawn.position,
                        detail = "Là où le voyageur est entré dans l'erg." },
            };
            EditorUtility.SetDirty(carte);
            return $"carte du désert : fond {fond.width} px sur {2 * DemiCarte:0} m, {carte.lieux.Count} lieux : " + string.Join(", ", carte.lieux.Select(l => l.nom));
        }

        static float DemiCarte => SaharaLieux.DemiJouable;

        static Texture2D PreparerFondDeCarte()
        {
            // relief ombré (lumière du nord-ouest, comme sur les cartes) et courbes de niveau tous les 10 m,
            // calculés sur les hauteurs de la tuile centrale : indépendant de l'heure du soleil de la scène
            const int R = 1024;
            var terrain = _terrainMatmata != null ? _terrainMatmata : Terrain.activeTerrain;
            var H = new float[R, R]; float hmin = float.MaxValue, hmax = float.MinValue;
            float m = 2f * DemiCarte / R;
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    var w = new Vector3(-DemiCarte + (x + 0.5f) * m, 0, -DemiCarte + (y + 0.5f) * m);
                    float h = terrain.SampleHeight(w) + terrain.transform.position.y;
                    H[y, x] = h; hmin = Mathf.Min(hmin, h); hmax = Mathf.Max(hmax, h);
                }
            var lum = new Vector3(-1f, 1.4f, 1f).normalized;
            var src = new Texture2D(R, R, TextureFormat.RGBA32, false);
            var px = new Color[R * R];
            Color papier = new(0.95f, 0.89f, 0.76f), creux = new(0.82f, 0.71f, 0.53f), encre = new(0.30f, 0.20f, 0.11f);
            float pasGrille = 200f / (2f * DemiCarte) * R;
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    int x0 = Mathf.Max(0, x - 1), x1 = Mathf.Min(R - 1, x + 1), y0 = Mathf.Max(0, y - 1), y1 = Mathf.Min(R - 1, y + 1);
                    float dx = (H[y, x1] - H[y, x0]) / ((x1 - x0) * m), dz = (H[y1, x] - H[y0, x]) / ((y1 - y0) * m);
                    var n = new Vector3(-dx, 1f, -dz).normalized;
                    float ombre = Mathf.Clamp01(Vector3.Dot(n, lum));
                    float alt = Mathf.InverseLerp(hmin, hmax, H[y, x]);
                    var col = Color.Lerp(creux, papier, Mathf.SmoothStep(0f, 1f, alt * 1.3f));
                    col *= 0.62f + 0.5f * ombre;
                    // courbes de niveau (10 m), plus marquées tous les 50 m
                    float h = H[y, x];
                    bool courbe = Mathf.Floor(h / 10f) != Mathf.Floor(H[y, x1] / 10f) || Mathf.Floor(h / 10f) != Mathf.Floor(H[y1, x] / 10f);
                    bool maitresse = Mathf.Floor(h / 50f) != Mathf.Floor(H[y, x1] / 50f) || Mathf.Floor(h / 50f) != Mathf.Floor(H[y1, x] / 50f);
                    if (courbe) col = Color.Lerp(col, encre, maitresse ? 0.45f : 0.22f);
                    // quadrillage de 200 m, très discret
                    float gx = Mathf.Abs(Mathf.Repeat(x + pasGrille * 0.5f, pasGrille) - pasGrille * 0.5f), gy = Mathf.Abs(Mathf.Repeat(y + pasGrille * 0.5f, pasGrille) - pasGrille * 0.5f);
                    if (Mathf.Min(gx, gy) < 0.8f) col = Color.Lerp(col, encre, 0.12f);
                    // bords brunis
                    float bx = Mathf.Min(x, R - 1 - x) / (float)R, by = Mathf.Min(y, R - 1 - y) / (float)R;
                    col = Color.Lerp(col * 0.8f, col, Mathf.SmoothStep(0f, 0.05f, Mathf.Min(bx, by)));
                    col.a = 1f; px[y * R + x] = col;
                }
            // la cour creusée et la tranchée : en encre (le terrain y est troué, ses hauteurs n'en disent rien)
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    var w = new Vector2(-DemiCarte + (x + 0.5f) * m, -DemiCarte + (y + 0.5f) * m) - MatmataSA.Centre;
                    if (w.sqrMagnitude > 900f) continue;
                    float d = MatmataSA.DistanceOuverture(w);
                    if (d < 0f) px[y * R + x] = Color.Lerp(encre, Color.black, 0.2f);
                    else if (d < 1.2f) px[y * R + x] = Color.Lerp(px[y * R + x], encre, 0.5f);
                }
            // le ksar (corps de ghorfas en encre, cour claire) et l'oasis (eau, ruisseau, palmiers en points verts)
            Color eau = new(0.25f, 0.42f, 0.42f), palme = new(0.28f, 0.38f, 0.16f);
            var rnd = new System.Random(4);
            for (int y = 0; y < R; y++)
                for (int x = 0; x < R; x++)
                {
                    float wx = -DemiCarte + (x + 0.5f) * m, wz = -DemiCarte + (y + 0.5f) * m;
                    if (KsarSA.DistanceEmprise(wx, wz) < 0.8f)
                    {
                        var k = KsarSA.VersKsar(wx, wz);
                        bool cour = k.x > KsarSA.D + 0.5f && k.x < KsarSA.L - KsarSA.D - 0.5f && k.y > KsarSA.D + 0.5f && k.y < KsarSA.W - KsarSA.D - 0.5f;
                        px[y * R + x] = cour ? Color.Lerp(px[y * R + x], papier, 0.4f) : Color.Lerp(encre, Color.black, 0.15f);
                    }
                    var l = new Vector2(wx, wz) - OasisSA.Centre;
                    if (l.sqrMagnitude > 70f * 70f) continue;
                    if (OasisSA.DistanceRive(l) < 0.5f) px[y * R + x] = eau;
                    else if (l.magnitude < 55f) px[y * R + x] = Color.Lerp(px[y * R + x], palme, 0.18f * (1f - l.magnitude / 55f) + 0.06f);
                }
            foreach (var q in OasisSA.Ruisseau)
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int x = Mathf.FloorToInt((OasisSA.Centre.x + q.x + DemiCarte) / m) + dx, y = Mathf.FloorToInt((OasisSA.Centre.y + q.y + DemiCarte) / m) + dy;
                    if (x >= 0 && y >= 0 && x < R && y < R && (dx == 0 || dy == 0)) px[y * R + x] = eau;
                }
            var oasis = _env != null ? _env.Find("Oasis_KsarGhilane/Collisions_Stipes") : null;
            if (oasis != null)
                foreach (var cc in oasis.GetComponents<CapsuleCollider>())
                {
                    var c = oasis.TransformPoint(cc.center);
                    int cx = Mathf.FloorToInt((c.x + DemiCarte) / m), cy = Mathf.FloorToInt((c.z + DemiCarte) / m);
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                    {
                        if (dx * dx + dy * dy > 4) continue; int x = cx + dx, y = cy + dy;
                        if (x >= 0 && y >= 0 && x < R && y < R) px[y * R + x] = Color.Lerp(px[y * R + x], palme, dx * dx + dy * dy <= 1 ? 0.85f : 0.45f);
                    }
                }
            src.SetPixels(px); src.Apply();
            MedinaAssetUtil.EnsureFolder("Assets/Sahara/Art/Carte");
            System.IO.File.WriteAllBytes(CheminFondDeCarte, src.EncodeToPNG());
            Object.DestroyImmediate(src);
            AssetDatabase.ImportAsset(CheminFondDeCarte, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(CheminFondDeCarte);
            imp.textureType = TextureImporterType.Default; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true;
            imp.maxTextureSize = R; imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.anisoLevel = 2;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(CheminFondDeCarte);
        }

        /// <summary>Quelques pierres prises dans le sol : au bord de la tranchée, au pied des parois.</summary>
        static void Pierres(Transform maison)
        {
            var kitA = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sahara/Prefabs/Vegetation/P_SA_Cailloux_A.prefab");
            var kitB = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sahara/Prefabs/Vegetation/P_SA_Cailloux_B.prefab");
            if (kitA == null || kitB == null) return;
            var g = Groupe("Pierres", maison);
            var rnd = new System.Random(66);
            float az = MatmataSA.AzEntree * Mathf.Deg2Rad;
            Vector3 D = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az)), L = Vector3.Cross(Vector3.up, D);
            var places = new List<Vector3>();
            // le long des bords de la tranchée (déblais), en surface
            for (int k = 0; k < 7; k++)
            {
                float s = Mathf.Lerp(MatmataSA.DebutTranchee + 1f, MatmataSA.FinTranchee - 0.5f, (float)rnd.NextDouble());
                float cote = rnd.NextDouble() < 0.5 ? -1f : 1f;
                places.Add(D * s + L * cote * (1.9f + (float)rnd.NextDouble() * 1.2f) + Vector3.up * 0.06f);
            }
            // au pied des parois de la cour
            foreach (float a in new[] { 12f, 61f, 155f, 236f, 293f })
            {
                var d = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad));
                places.Add(d * (MatmataSA.RayonParoi(a * Mathf.Deg2Rad, -MatmataSA.Profondeur + 0.3f) - 0.35f) + Vector3.up * (-MatmataSA.Profondeur - 0.03f));
            }
            int i = 0;
            foreach (var p in places)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(rnd.NextDouble() < 0.5 ? kitA : kitB, g);
                go.name = $"Pierre_{i++:00}";
                go.transform.localPosition = p;
                go.transform.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.7f, (float)rnd.NextDouble());
            }
        }
    }
}

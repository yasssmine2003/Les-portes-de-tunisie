using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Le terrain de l'erg : une grille 5 x 5 de tuiles de 1536 m (7,7 km de côté) échantillonnant la même fonction de relief.
    ///  - tuile centrale (jouable) : 1025² points (1,5 m), collisions, sables détaillés, végétation et cailloux ;
    ///  - premier anneau : 513² points (3 m), ombres portées, sans collisions ;
    ///  - second anneau : 129² points (12 m), sans ombres : il ne sert qu'à l'horizon (brume).
    /// Les bords d'une tuile plus fine qui touchent une tuile plus grossière sont interpolés sur la grille grossière :
    /// pas de fente entre deux tuiles de résolutions différentes.
    /// </summary>
    public static class TerrainSA
    {
        public const string Dossier = "Assets/Sahara/Art/Textures/Sol";
        const string DossierCouches = "Assets/Sahara/Art/Terrain";
        public const float Taille = 1536f, HauteurMax = 120f;
        public const int Rayon = 2;

        static int Resolution(int anneau) => 1025; // même résolution partout : tuiles voisines raccordées par Unity, sans ligne d'éclairage
        static int ResolutionSplat(int anneau) => anneau == 0 ? 1024 : anneau == 1 ? 512 : 128;

        // ---------------------------------------------------------------- couches de sol
        static void ImporterTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dossier }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                bool normale = p.EndsWith("_Normal.png"), masque = p.EndsWith("_Masque.png");
                bool change = false;
                void Regle<T>(T actuel, T voulu, System.Action<T> f) { if (!EqualityComparer<T>.Default.Equals(actuel, voulu)) { f(voulu); change = true; } }
                Regle(imp.textureType, normale ? TextureImporterType.NormalMap : TextureImporterType.Default, v => imp.textureType = v);
                Regle(imp.sRGBTexture, !normale && !masque, v => imp.sRGBTexture = v);
                Regle(imp.maxTextureSize, masque ? 1024 : 2048, v => imp.maxTextureSize = v);
                Regle(imp.anisoLevel, 8, v => imp.anisoLevel = v);
                Regle(imp.textureCompression, TextureImporterCompression.CompressedHQ, v => imp.textureCompression = v);
                Regle(imp.alphaSource, masque ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None, v => imp.alphaSource = v);
                if (change) imp.SaveAndReimport();
            }
        }

        static TerrainLayer Couche(string nom, float tuile, Vector2 decalage, float normale, float lisseMax)
        {
            MedinaAssetUtil.EnsureFolder(DossierCouches);
            string chemin = $"{DossierCouches}/TL_{nom}.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(chemin);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, chemin); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/T_SA_{nom}_Albedo.png");
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/T_SA_{nom}_Normal.png");
            l.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/T_SA_{nom}_Masque.png");
            l.tileSize = new Vector2(tuile, tuile); l.tileOffset = decalage;
            l.normalScale = normale; l.metallic = 0f; l.smoothness = 0f;
            l.maskMapRemapMin = new Vector4(0f, 0f, 0f, 0f);
            l.maskMapRemapMax = new Vector4(0f, 1f, 1f, lisseMax);
            l.diffuseRemapMin = Vector4.zero; l.diffuseRemapMax = Vector4.one;
            EditorUtility.SetDirty(l);
            return l;
        }

        public static TerrainLayer[] Couches()
        {
            ImporterTextures();
            return new[]
            {
                Couche("SableDune", 4.6f, new Vector2(0.3f, 0.7f), 0.35f, 0.16f),   // sable fin des versants
                Couche("SableRides", 4.2f, Vector2.zero, 0.75f, 0.18f),            // rides du vent, versants au vent et crêtes
                Couche("SableOcre", 11.3f, new Vector2(2.1f, 5.4f), 0.3f, 0.12f),  // ocre des faces d'avalanche et des creux
                Couche("RegTasse", 3.7f, new Vector2(1.3f, 0.2f), 0.8f, 0.2f),     // sable tassé et graviers des couloirs
            };
        }

        public static Material Materiau()
        {
            MedinaAssetUtil.EnsureFolder(DossierCouches);
            string chemin = $"{DossierCouches}/M_SA_Terrain.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetFloat("_EnableHeightBlend", 1f); m.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
            m.SetFloat("_HeightTransition", 0.35f);
            m.SetFloat("_EnableInstancedPerPixelNormal", 1f); m.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- tuiles
        public class Tuiles
        {
            public Terrain centre;
            public readonly Dictionary<(int, int), Terrain> toutes = new();
        }

        public static Tuiles Construire(Transform parent, string dossierDonnees, VegetationSA.Kit kit, System.Text.StringBuilder rapport)
        {
            var couches = Couches();
            var mat = Materiau();
            MedinaAssetUtil.EnsureFolder(dossierDonnees);
            var res = new Tuiles();
            for (int j = -Rayon; j <= Rayon; j++)
                for (int i = -Rayon; i <= Rayon; i++)
                {
                    int anneau = Mathf.Max(Mathf.Abs(i), Mathf.Abs(j));
                    var t = Tuile(parent, dossierDonnees, i, j, anneau, couches, mat, kit);
                    res.toutes[(i, j)] = t;
                    if (anneau == 0) res.centre = t;
                }
            foreach (var kv in res.toutes)
            {
                var (i, j) = kv.Key;
                res.toutes.TryGetValue((i - 1, j), out var g); res.toutes.TryGetValue((i + 1, j), out var d);
                res.toutes.TryGetValue((i, j + 1), out var h); res.toutes.TryGetValue((i, j - 1), out var b);
                // voisins seulement entre tuiles de même résolution (Unity refuse les autres ; les raccords sont faits à la main)
                int n0 = kv.Value.terrainData.heightmapResolution;
                Terrain Meme(Terrain x) => x != null && x.terrainData.heightmapResolution == n0 ? x : null;
                kv.Value.SetNeighbors(Meme(g), Meme(h), Meme(d), Meme(b));
            }
            rapport.AppendLine($"Terrain : {res.toutes.Count} tuiles de {Taille} m ({(2 * Rayon + 1) * Taille / 1000f:0.0} km de côté), 1025² points par tuile (1,5 m).");
            return res;
        }

        static Terrain Tuile(Transform parent, string dossier, int i, int j, int anneau, TerrainLayer[] couches, Material mat, VegetationSA.Kit kit)
        {
            int n = Resolution(anneau);
            Vector3 origine = new Vector3((i - 0.5f) * Taille, 0f, (j - 0.5f) * Taille);
            var td = new TerrainData { heightmapResolution = n };
            td.size = new Vector3(Taille, HauteurMax, Taille);

            // hauteurs
            float pas = Taille / (n - 1);
            var H = new float[n, n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    H[r, c] = Mathf.Clamp01(DunesSA.Hauteur(origine.x + c * pas, origine.z + r * pas) / HauteurMax);
            // raccords avec les tuiles voisines plus grossières
            int ResVoisin(int di, int dj)
            {
                int vi = i + di, vj = j + dj;
                if (Mathf.Abs(vi) > Rayon || Mathf.Abs(vj) > Rayon) return n;
                return Resolution(Mathf.Max(Mathf.Abs(vi), Mathf.Abs(vj)));
            }
            Raccorder(H, n, ResVoisin(-1, 0), 0); Raccorder(H, n, ResVoisin(1, 0), 1);
            Raccorder(H, n, ResVoisin(0, -1), 2); Raccorder(H, n, ResVoisin(0, 1), 3);
            td.SetHeights(0, 0, H);

            // sables
            td.terrainLayers = couches;
            int ns = ResolutionSplat(anneau);
            td.alphamapResolution = ns;
            td.baseMapResolution = anneau == 0 ? 1024 : 256;
            var A = new float[ns, ns, couches.Length];
            for (int r = 0; r < ns; r++)
                for (int c = 0; c < ns; c++)
                {
                    float u = (c + 0.5f) / ns, v = (r + 0.5f) / ns;
                    float x = origine.x + u * Taille, z = origine.z + v * Taille;
                    var w = PoidsSables(td, u, v, x, z);
                    for (int k = 0; k < 4; k++) A[r, c, k] = w[k];
                }
            td.SetAlphamaps(0, 0, A);


            string nom = $"TD_Erg_{i + Rayon}{j + Rayon}";
            string chemin = $"{dossier}/{nom}.asset";
            AssetDatabase.DeleteAsset(chemin); AssetDatabase.CreateAsset(td, chemin);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = $"Erg_{i:+0;-0;0}_{j:+0;-0;0}";
            go.transform.SetParent(parent, false); go.transform.position = origine;
            go.isStatic = true;
            var t = go.GetComponent<Terrain>();
            t.materialTemplate = mat; t.drawInstanced = true; t.groupingID = 7;
            t.allowAutoConnect = false;
            t.heightmapPixelError = anneau == 0 ? 3f : anneau == 1 ? 6f : 20f;
            t.basemapDistance = 320f; // identique partout : sinon une ligne marque le passage d'une tuile à l'autre
            t.shadowCastingMode = anneau == 2 ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided;
            t.reflectionProbeUsage = ReflectionProbeUsage.Off;
            t.drawTreesAndFoliage = false;
            t.treeDistance = 900f; t.treeBillboardDistance = 900f; t.treeMaximumFullLODCount = 1000;
            t.detailObjectDistance = 110f; t.detailObjectDensity = 1f;
            if (anneau != 0) Object.DestroyImmediate(go.GetComponent<TerrainCollider>());
            return t;
        }

        /// <summary>Côté 0 = x min, 1 = x max, 2 = z min, 3 = z max : les points intermédiaires suivent la grille grossière.</summary>
        static void Raccorder(float[,] H, int n, int nVoisin, int cote)
        {
            if (nVoisin >= n) return;
            int k = (n - 1) / (nVoisin - 1);
            for (int a = 0; a < n - 1; a += k)
                for (int m = 1; m < k; m++)
                {
                    float f = m / (float)k;
                    if (cote <= 1) { int c = cote == 0 ? 0 : n - 1; H[a + m, c] = Mathf.Lerp(H[a, c], H[a + k, c], f); }
                    else { int r = cote == 2 ? 0 : n - 1; H[r, a + m] = Mathf.Lerp(H[r, a], H[r, a + k], f); }
                }
        }

        static float Lisse(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>
        /// Répartition des sables : rides sur les versants doux au vent et les crêtes, ocre sur les faces d'avalanche
        /// et par grandes plages irrégulières, sable tassé et graviers sur les planchers des couloirs.
        /// </summary>
        public static float[] PoidsSables(TerrainData td, float u, float v, float x, float z)
        {
            var e = DunesSA.Calculer(x, z);
            float pente = td.GetSteepness(u, v);
            float doux = 1f - Lisse(9f, 22f, pente);
            float raide = Lisse(18f, 30f, pente);
            float plage = Lisse(-0.15f, 0.35f, DunesSA.Fbm(x / 160f + 40f, z / 160f + 12f, 3));
            float plage2 = Lisse(-0.1f, 0.4f, DunesSA.Fbm(x / 70f + 3f, z / 70f + 77f, 2));

            float reg = e.couloir * Lisse(-0.25f, 0.15f, DunesSA.Fbm(x / 55f + 9f, z / 55f + 1f, 3)) * doux;
            float rides = doux * (1f - e.couloir * 0.6f) * (1f - e.sousLeVent) * (0.55f + 0.45f * plage2) + e.crete * 0.9f;
            float ocre = raide * e.sousLeVent * 0.75f + 0.45f * plage * (1f - e.crete) + 0.25f * e.couloir * (1f - reg);
            float dune = 0.35f + 0.5f * Lisse(10f, 24f, pente) * (1f - e.sousLeVent) + 0.3f * (1f - plage2);
            float s = reg + rides + ocre + dune;
            return new[] { dune / s, rides / s, ocre / s, reg / s };
        }

        // ---------------------------------------------------------------- végétation et cailloux (tuile centrale)
        /// <summary>
        /// Plantes et cailloux, placés sur la tuile centrale puis regroupés par parcelles de 64 m en maillages fixes
        /// (un par parcelle et par matériau) qui disparaissent au loin (LODGroup). Le système de détails instanciés du
        /// terrain n'est pas utilisé : il fait planter le pilote de la carte graphique intégrée (BatchRenderer).
        /// </summary>
        public static void Vegetation(Terrain terrain, VegetationSA.Kit kit, Transform parent, System.Text.StringBuilder rapport)
        {
            var td = terrain.terrainData; Vector3 origine = terrain.transform.position;
            var r = new System.Random(2026);
            var semis = new Semis(parent);
            int nDrinn = 0, nCailloux = 0, nBuissons = 0;
            const float pas = 3f;
            int n = (int)(Taille / pas);
            for (int rr = 0; rr < n; rr++)
                for (int c = 0; c < n; c++)
                {
                    float u = (c + (float)r.NextDouble()) / n, v = (rr + (float)r.NextDouble()) / n;
                    float x = origine.x + u * Taille, z = origine.z + v * Taille;
                    if (Mathf.Abs(x) > SaharaLieux.DemiJouable + 60f || Mathf.Abs(z) > SaharaLieux.DemiJouable + 60f) continue;
                    if (MatmataSA.Exclu(x, z) || KsarSA.Exclu(x, z) || OasisSA.Exclu(x, z, -4f)) continue;
                    var e = DunesSA.Calculer(x, z);
                    float pente = td.GetSteepness(u, v);
                    float y = td.GetInterpolatedHeight(u, v);
                    Vector3 nrm = td.GetInterpolatedNormal(u, v);
                    // le drinn colonise les pieds de dunes et les bas de versants au vent, en touffes groupées
                    float groupe = Lisse(0.12f, 0.45f, DunesSA.Fbm(x / 45f + 61f, z / 45f + 17f, 3)) * Lisse(-0.1f, 0.3f, DunesSA.Fbm(x / 300f + 5f, z / 300f + 5f, 2));
                    float habitat = (1f - e.sousLeVent) * (1f - Lisse(14f, 24f, pente)) * (1f - e.crete) * Lisse(0.5f, 6f, 30f - (e.h - 7f) + 20f * e.couloir);
                    float p = groupe * habitat;
                    if (p > 0.05f && r.NextDouble() < p * 0.22f)
                    {
                        int k = r.Next(kit.drinn.Length);
                        semis.Ajouter(kit.drinn[k], new Vector3(x, y - 0.03f, z), Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0), Mathf.Lerp(0.75f, 1.35f, (float)r.NextDouble()), 160f);
                        nDrinn++;
                    }
                    // cailloux : planchers de reg seulement
                    float reg = e.couloir * Lisse(-0.25f, 0.15f, DunesSA.Fbm(x / 55f + 9f, z / 55f + 1f, 3)) * (1f - Lisse(4f, 10f, pente));
                    if (reg > 0.2f && r.NextDouble() < reg * 0.35f)
                    {
                        int k = r.Next(kit.cailloux.Length);
                        var rot = Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
                        semis.Ajouter(kit.cailloux[k], new Vector3(x, y, z), rot, Mathf.Lerp(0.7f, 1.4f, (float)r.NextDouble()), 70f);
                        nCailloux++;
                    }
                }

            // arbustes (rtem, arta, buissons morts) : couloirs abrités, en petits groupes
            int essais = 0;
            while (nBuissons < 300 && essais++ < 60000)
            {
                float u = (float)r.NextDouble(), v = (float)r.NextDouble();
                float x = origine.x + u * Taille, z = origine.z + v * Taille;
                if (Mathf.Abs(x) > SaharaLieux.DemiJouable + 200f || Mathf.Abs(z) > SaharaLieux.DemiJouable + 200f) continue;
                var e = DunesSA.Calculer(x, z);
                if (e.couloir < 0.6f || td.GetSteepness(u, v) > 12f) continue;
                float groupe = Lisse(0.1f, 0.45f, DunesSA.Fbm(x / 90f + 31f, z / 90f + 47f, 3));
                if (r.NextDouble() > groupe * 0.6f) continue;
                int nb = 1 + r.Next(4);
                for (int k = 0; k < nb; k++)
                {
                    float bx = x + (float)(r.NextDouble() - 0.5) * 14f, bz = z + (float)(r.NextDouble() - 0.5) * 14f;
                    if (MatmataSA.Exclu(bx, bz) || KsarSA.Exclu(bx, bz, 7f) || OasisSA.Exclu(bx, bz, -4f)) continue;
                    int type = r.NextDouble() < 0.45 ? r.Next(2) : r.NextDouble() < 0.75 ? 2 + r.Next(2) : 4;
                    float s = Mathf.Lerp(0.6f, 1.25f, (float)r.NextDouble());
                    float by = terrain.SampleHeight(new Vector3(bx, 0, bz)) + origine.y;
                    semis.Ajouter(kit.buissons[type], new Vector3(bx, by - 0.08f, bz), Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0), s, 900f);
                    nBuissons++;
                }
            }
            int obj = semis.Terminer();
            rapport.AppendLine($"Végétation : {nDrinn} touffes de drinn, {nCailloux} groupes de cailloux, {nBuissons} arbustes, en {obj} maillages de parcelle.");
        }

        /// <summary>Regroupe des instances de prefabs (un maillage, un matériau) en maillages de parcelles de 64 m.</summary>
        class Semis
        {
            const float Parcelle = 64f;
            readonly Transform _parent;
            readonly Dictionary<(int, int, Material, float), List<CombineInstance>> _lots = new();
            public Semis(Transform parent) { _parent = parent; }

            public void Ajouter(GameObject prefab, Vector3 pos, Quaternion rot, float echelle, float distance)
            {
                var mf = prefab.GetComponent<MeshFilter>(); var mr = prefab.GetComponent<MeshRenderer>();
                var cle = (Mathf.FloorToInt(pos.x / Parcelle), Mathf.FloorToInt(pos.z / Parcelle), mr.sharedMaterial, distance);
                if (!_lots.TryGetValue(cle, out var l)) _lots[cle] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = mf.sharedMesh, transform = Matrix4x4.TRS(pos, rot, Vector3.one * echelle) });
            }

            public int Terminer()
            {
                const string dossier = "Assets/Sahara/Scenes/Sahara_GrandErg_Douz/Semis";
                if (AssetDatabase.IsValidFolder(dossier)) AssetDatabase.DeleteAsset(dossier);
                MedinaAssetUtil.EnsureFolder(dossier);
                int n = 0;
                foreach (var kv in _lots)
                {
                    var (i, j, mat, distance) = kv.Key;
                    Vector3 centre = new Vector3((i + 0.5f) * Parcelle, 0, (j + 0.5f) * Parcelle);
                    var lot = kv.Value;
                    for (int k = 0; k < lot.Count; k++) { var ci = lot[k]; ci.transform = Matrix4x4.Translate(-centre) * ci.transform; lot[k] = ci; }
                    var mesh = new Mesh { name = $"Semis_{mat.name}_{i}_{j}", indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(lot.ToArray(), true, true);
                    mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh, $"{dossier}/{mesh.name}.asset");
                    var go = new GameObject(mesh.name); go.transform.SetParent(_parent, false);
                    go.transform.position = centre; go.isStatic = true;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                    mr.shadowCastingMode = distance > 100f ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    // disparaît au-delà de « distance » (taille de référence : la parcelle)
                    var lg = go.AddComponent<LODGroup>();
                    lg.SetLODs(new[] { new LOD(Mathf.Clamp(Parcelle / (distance * 0.93f), 0.005f, 0.9f), new Renderer[] { mr }) });
                    lg.size = Parcelle; lg.localReferencePoint = Vector3.zero;
                    n++;
                }
                return n;
            }
        }
    }
}

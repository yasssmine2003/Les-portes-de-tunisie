using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;
using Maillage = PortesDeTunisie.Sahara.EditorTools.MatmataSA.Maillage;

namespace PortesDeTunisie.Sahara.EditorTools
{
    public static partial class SaharaBuilder
    {
        const string NomOasis = "Oasis_KsarGhilane";

        /// <summary>Commande « oasis » : installe (ou réinstalle) l'oasis dans la scène déjà construite, sans régénérer l'erg.</summary>
        public static string InstallerOasis()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            if (racine == null) return "ÉCHEC : racine SAHARA_GrandErg_Douz introuvable";
            _env = racine.Find("Environnement"); _jeu = racine.Find("Gameplay");
            var terrain = _env.Find("Erg")?.GetComponentsInChildren<Terrain>().FirstOrDefault(t => t.name == "Erg_0_0");
            if (terrain == null) return "ÉCHEC : tuile centrale introuvable";
            var sb = new StringBuilder();
            sb.AppendLine(OasisSA.RetoucherTerrain(terrain));
            sb.AppendLine(DegagerOasis());
            sb.AppendLine(ConstruireOasis(terrain));
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        /// <summary>Commande « majcarte » : refait le fond de la carte et la liste des lieux (maison, ksar, oasis…).</summary>
        public static string MettreAJourCarte()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            if (racine == null) return "ÉCHEC : racine introuvable";
            _env = racine.Find("Environnement"); _jeu = racine.Find("Gameplay");
            _terrainMatmata = _env.Find("Erg")?.GetComponentsInChildren<Terrain>().FirstOrDefault(t => t.name == "Erg_0_0");
            string r = InstallerCarte(racine);
            EditorSceneManager.MarkSceneDirty(racine.gameObject.scene);
            EditorSceneManager.SaveScene(racine.gameObject.scene);
            return r;
        }

        static string DegagerOasis()
        {
            int tris = 0, objets = 0; var c = OasisSA.Centre;
            var veg = _env.Find("Vegetation");
            if (veg != null)
                foreach (var mf in veg.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = mf.sharedMesh; var mr = mf.GetComponent<Renderer>();
                    if (mesh == null || mr == null) continue;
                    var b = mr.bounds;
                    if (b.max.x < c.x - 80 || b.min.x > c.x + 80 || b.max.z < c.y - 80 || b.min.z > c.y + 80) continue;
                    tris += RetirerComposantes(mesh, mf.transform, p => OasisSA.Exclu(p.x, p.z, -4f));
                }
            var aff = _env.Find("Affleurements");
            if (aff != null)
                foreach (Transform t in aff.Cast<Transform>().ToList())
                    if (OasisSA.Exclu(t.position.x, t.position.z, 2f)) { Object.DestroyImmediate(t.gameObject); objets++; }
            return $"emprise de l'oasis dégagée : {tris} touffes retirées, {objets} dalles retirées";
        }

        static string ConstruireOasis(Terrain terrain)
        {
            var ancien = _env.Find(NomOasis); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            if (AssetDatabase.IsValidFolder(OasisSA.DossierMaillages)) AssetDatabase.DeleteAsset(OasisSA.DossierMaillages);
            MedinaAssetUtil.EnsureFolder(OasisSA.DossierMaillages);
            var mats = OasisSA.Materiaux_();
            float ty = terrain.transform.position.y;
            float Sol(float x, float z) => terrain.SampleHeight(new Vector3(x, 0, z)) + ty;

            var origine = new Vector3(OasisSA.Centre.x, OasisSA.Sol, OasisSA.Centre.y);
            var oasis = new GameObject(NomOasis).transform; oasis.SetParent(_env, false); oasis.position = origine;
            int tris = 0;
            GameObject Piece(string nom, Transform parent, Vector3 pos, Mesh mesh, Material[] m, ShadowCastingMode ombres = ShadowCastingMode.On)
            {
                AssetDatabase.CreateAsset(mesh, $"{OasisSA.DossierMaillages}/{mesh.name}.asset");
                var go = new GameObject(nom); go.transform.SetParent(parent, false); go.transform.position = pos;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = m; mr.shadowCastingMode = ombres;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                tris += mesh.triangles.Length / 3;
                return go;
            }

            // eau et berge
            var eau = Piece("Eau_Source", oasis, origine, OasisSA.Eau_(origine), new[] { mats.eau }, ShadowCastingMode.Off);
            eau.GetComponent<MeshRenderer>().receiveShadows = true;
            GameObjectUtility.SetStaticEditorFlags(eau, 0);
            eau.AddComponent<EauOasis>();
            Piece("Berge_Humide", oasis, origine, OasisSA.Berge(origine, Sol), new[] { mats.berge }, ShadowCastingMode.Off);

            // palmeraie : six secteurs, chacun un maillage détaillé et un maillage lointain (LODGroup)
            var plan = OasisSA.Placer(Sol);
            var palmeraie = new GameObject("Palmeraie").transform; palmeraie.SetParent(oasis, false);
            var col = new GameObject("Collisions_Stipes"); col.transform.SetParent(oasis, false); col.transform.position = Vector3.zero;
            const int secteurs = 6;
            for (int s = 0; s < secteurs; s++)
            {
                var lot = plan.palmiers.Where(p => Secteur(p.pied) == s).ToList();
                var rej = plan.rejets.Where(p => Secteur(p.p) == s).ToList();
                if (lot.Count == 0 && rej.Count == 0) continue;
                var centre = lot.Concat(rej.Select(q => new OasisSA.Palmier { pied = q.p })).Aggregate(Vector3.zero, (a, p) => a + p.pied) / (lot.Count + rej.Count);
                var groupe = new GameObject($"Secteur_{s}").transform; groupe.SetParent(palmeraie, false); groupe.position = centre;
                var renderers = new List<Renderer>[2];
                for (int lod = 0; lod < 2; lod++)
                {
                    var m = new Maillage(5);
                    foreach (var p in lot) OasisSA.Dattier(m, p, centre, lod == 0);
                    if (lod == 0) foreach (var (p, taille, g) in rej) RejetPublic(m, p - centre, taille, g);
                    var go = Piece(lod == 0 ? "Detail" : "Lointain", groupe, centre, m.Construire($"SM_Oasis_Palmiers_{s}_LOD{lod}"), mats.Palmier);
                    renderers[lod] = new List<Renderer> { go.GetComponent<Renderer>() };
                }
                var lg = groupe.gameObject.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.22f, renderers[0].ToArray()), new LOD(0.015f, renderers[1].ToArray()) });
                lg.RecalculateBounds();
                foreach (var p in lot)
                {
                    var cc = col.AddComponent<CapsuleCollider>();
                    cc.center = p.pied + Vector3.up * 1.5f; cc.radius = 0.32f; cc.height = 3f;
                }
            }
            int Secteur(Vector3 p) { float a = Mathf.Atan2(p.x - OasisSA.Centre.x, p.z - OasisSA.Centre.y); return Mathf.Clamp(Mathf.FloorToInt((a + Mathf.PI) / (2 * Mathf.PI) * secteurs), 0, secteurs - 1); }

            // roseaux
            var mr2 = new Maillage(1);
            int g2 = 0; foreach (var (p, r) in plan.roseaux) OasisSA.Roseaux(mr2, 0, p - origine, r, g2++);
            Piece("Roseaux", oasis, origine, mr2.Construire("SM_Oasis_Roseaux"), new[] { mats.roseau });

            // herbes et arbustes du désert : maillages existants de l'erg, regroupés
            Piece("Herbes_Arbustes", oasis, origine, SousBois(origine, Sol, out var matsSB, mats), matsSB);

            Piece("Rochers", oasis, origine, OasisSA.Rochers(origine, Sol), new[] { mats.pierre });
            Piece("Halte_Abri", oasis, origine, OasisSA.Halte(origine, Sol), mats.objets);
            string dromadaires = PlacerDromadaires(oasis, Sol);
            return $"oasis construite en ({OasisSA.Centre.x:0}, {OasisSA.Centre.y:0}) : {plan.palmiers.Count} dattiers, {plan.rejets.Count} rejets, {plan.roseaux.Count} touffes de roseaux, {tris} triangles (tous niveaux de détail)\n{dromadaires}";
        }

        static void RejetPublic(Maillage m, Vector3 o, float taille, int graine)
        {
            OasisSA.Rejet(m, o, taille, graine);
        }

        /// <summary>Herbe verte près de l'eau, drinn et rtem en s'éloignant, cailloux : instances combinées par matériau.</summary>
        static Mesh SousBois(Vector3 origine, System.Func<float, float, float> sol, out Material[] mats, OasisSA.Materiaux om)
        {
            const string d = "Assets/Sahara/Art/Vegetation/Maillages/";
            Mesh M(string n) => AssetDatabase.LoadAssetAtPath<Mesh>(d + n + ".asset");
            Material Mt(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Sahara/Art/Vegetation/" + n + ".mat");
            var types = new (Mesh mesh, Material mat)[]
            {
                (M("SA_Drinn_A"), om.herbe), (M("SA_Drinn_B"), om.herbe), (M("SA_Drinn_C"), Mt("M_SA_Drinn")),
                (M("SA_Retam_A"), Mt("M_SA_Retam")), (M("SA_Arta_A"), Mt("M_SA_Arta")), (M("SA_Cailloux_A"), Mt("M_SA_Cailloux")), (M("SA_Cailloux_B"), Mt("M_SA_Cailloux")),
            };
            var lots = new Dictionary<Material, List<CombineInstance>>();
            var r = new System.Random(31); float R() => (float)r.NextDouble();
            void Poser(int k, Vector2 l, float ech)
            {
                var (mesh, mat) = types[k]; if (mesh == null || mat == null) return;
                float x = OasisSA.Centre.x + l.x, z = OasisSA.Centre.y + l.y;
                if (!lots.TryGetValue(mat, out var lst)) lots[mat] = lst = new List<CombineInstance>();
                lst.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(new Vector3(x, sol(x, z) - 0.04f, z) - origine, Quaternion.Euler(0, R() * 360f, 0), Vector3.one * ech) });
            }
            for (int i = 0; i < 4200; i++)
            {
                var l = new Vector2((R() * 2 - 1) * 66f, (R() * 2 - 1) * 66f);
                float sd = OasisSA.DistanceRive(l), rr = l.magnitude;
                if (sd < 0.8f || rr > 66f) continue;
                float pres = 1f - Mathf.Clamp01((sd - 1.5f) / 26f);             // herbe verte : près de l'eau
                float loin = Mathf.Clamp01((rr - 30f) / 25f);                    // désert : vers les dunes
                float u = R();
                if (u < pres * pres * 0.6f) Poser(R() < 0.5f ? 0 : 1, l, 0.8f + 0.8f * R());
                else if (u < pres * pres * 0.6f + loin * 0.06f) Poser(R() < 0.6f ? 2 : R() < 0.5f ? 3 : 4, l, 0.6f + 0.6f * R());
                else if (u < pres * pres * 0.6f + loin * 0.06f + 0.012f) Poser(R() < 0.5f ? 5 : 6, l, 0.6f + 0.8f * R());
            }
            var m = new Mesh { name = "SM_Oasis_SousBois", indexFormat = IndexFormat.UInt32 };
            var parts = new List<CombineInstance>(); mats = lots.Keys.ToArray();
            foreach (var mat in mats)
            {
                var sous = new Mesh { indexFormat = IndexFormat.UInt32 }; sous.CombineMeshes(lots[mat].ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = sous, transform = Matrix4x4.identity });
            }
            m.CombineMeshes(parts.ToArray(), false, false);
            m.RecalculateBounds();
            return m;
        }
    }
}

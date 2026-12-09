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
        const string NomKsar = "Ksar_OuledSoltane";

        /// <summary>Commande « ksar » : installe (ou réinstalle) le ksar dans la scène déjà construite, sans régénérer l'erg.</summary>
        public static string InstallerKsar()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            if (racine == null) return "ÉCHEC : racine SAHARA_GrandErg_Douz introuvable";
            _env = racine.Find("Environnement"); _jeu = racine.Find("Gameplay");
            var terrain = TerrainDuKsar();
            if (terrain == null) return "ÉCHEC : aucune tuile de terrain sous le ksar";
            var sb = new StringBuilder();
            sb.AppendLine(KsarSA.RetoucherTerrain(terrain));
            sb.AppendLine(DegagerKsar());
            sb.AppendLine(ConstruireKsar(terrain));
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        static Terrain TerrainDuKsar()
        {
            var erg = _env.Find("Erg"); if (erg == null) return null;
            var c = KsarSA.Centre;
            return erg.GetComponentsInChildren<Terrain>().FirstOrDefault(t =>
            {
                var o = t.transform.position; var s = t.terrainData.size;
                return c.x > o.x + 60 && c.x < o.x + s.x - 60 && c.z > o.z + 60 && c.z < o.z + s.z - 60;
            });
        }

        static string DegagerKsar()
        {
            int tris = 0, objets = 0;
            var veg = _env.Find("Vegetation");
            if (veg != null)
                foreach (var mf in veg.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = mf.sharedMesh; var mr = mf.GetComponent<Renderer>();
                    if (mesh == null || mr == null) continue;
                    var b = mr.bounds; var c = KsarSA.Centre;
                    if (b.max.x < c.x - 50 || b.min.x > c.x + 50 || b.max.z < c.z - 50 || b.min.z > c.z + 50) continue;
                    tris += RetirerComposantes(mesh, mf.transform, p => KsarSA.Exclu(p.x, p.z, 3f));
                }
            var aff = _env.Find("Affleurements");
            if (aff != null)
                foreach (Transform t in aff.Cast<Transform>().ToList())
                    if (KsarSA.Exclu(t.position.x, t.position.z, 6f)) { Object.DestroyImmediate(t.gameObject); objets++; }
            return $"emprise du ksar dégagée : {tris} touffes retirées, {objets} dalles retirées";
        }

        static int RetirerComposantes(Mesh mesh, Transform tr, System.Func<Vector3, bool> exclu)
        {
            int retires = 0; var v = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                var parent = new int[v.Length]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
                int Racine(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
                for (int k = 0; k < t.Length; k += 3) { int a = Racine(t[k]), b = Racine(t[k + 1]), c = Racine(t[k + 2]); parent[b] = a; parent[Racine(c)] = a; }
                var somme = new Dictionary<int, (Vector3, int)>();
                for (int k = 0; k < t.Length; k++) { int r = Racine(t[k]); somme.TryGetValue(r, out var e); somme[r] = (e.Item1 + tr.TransformPoint(v[t[k]]), e.Item2 + 1); }
                var garde = new List<int>(t.Length);
                for (int k = 0; k < t.Length; k += 3)
                {
                    var (p, n) = somme[Racine(t[k])]; p /= n;
                    if (exclu(p)) { retires += 3; continue; }
                    garde.Add(t[k]); garde.Add(t[k + 1]); garde.Add(t[k + 2]);
                }
                if (garde.Count != t.Length) mesh.SetTriangles(garde, s);
            }
            if (retires > 0) { mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); }
            return retires / 3;
        }

        static string ConstruireKsar(Terrain terrain)
        {
            var ancien = _env.Find(NomKsar); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            MedinaAssetUtil.EnsureFolder(KsarSA.DossierMaillages);
            var mats = KsarSA.Materiaux_();
            float ty = terrain.transform.position.y, sol = KsarSA.Sol;
            var res = KsarSA.Construire(q => terrain.SampleHeight(KsarSA.VersMonde(new Vector3(q.x, 0, q.y))) + ty - sol);

            var ksar = new GameObject(NomKsar).transform;
            ksar.SetParent(_env, false);
            ksar.SetPositionAndRotation(KsarSA.Centre, Quaternion.Euler(0, KsarSA.Orientation, 0));
            int tris = 0;
            GameObject Piece(string nom, Mesh mesh, Material[] m)
            {
                string chemin = $"{KsarSA.DossierMaillages}/{mesh.name}.asset";
                AssetDatabase.DeleteAsset(chemin); AssetDatabase.CreateAsset(mesh, chemin);
                var go = new GameObject(nom); go.transform.SetParent(ksar, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = m; mr.shadowCastingMode = ShadowCastingMode.On;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                tris += mesh.triangles.Length / 3;
                return go;
            }
            foreach (var (nom, mesh, patine) in res.corps) Piece("Corps_" + nom, mesh, patine ? mats.corpsB : mats.corpsA);
            Piece("Greniers_Pierres_Eboulis", res.objets, mats.objets);

            var col = new GameObject("Collisions"); col.transform.SetParent(ksar, false);
            foreach (var (c, t) in res.collisions) { var bc = col.AddComponent<BoxCollider>(); bc.center = c; bc.size = t; }
            return $"ksar construit en ({KsarSA.Site.x:0}, {KsarSA.Site.y:0}) : {res.corps.Count} corps de ghorfas, {tris} triangles, {res.collisions.Count} boîtes de collision";
        }
    }
}

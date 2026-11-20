using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Petit accumulateur de géométrie pour Sidi Bou Saïd : dalles (polygones convexes extrudés vers le bas),
    /// boîtes orientées et quads, fusionnés en un seul maillage. Les UV sont planaires, en mètres,
    /// pour que les matériaux tuilés gardent une densité constante. Les maillages sont enregistrés
    /// dans Assets/SidiBou/Art/Meshes (jamais dans les dossiers de la Médina).
    /// </summary>
    public class MaillageSB
    {
        public const string Dossier = "Assets/SidiBou/Art/Meshes";
        readonly List<Vector3> _v = new();
        readonly List<Vector3> _n = new();
        readonly List<Vector2> _uv = new();
        readonly List<int> _t = new();
        public int NombreSommets => _v.Count;

        static Vector2 UvPlanaire(Vector3 p, Vector3 n)
        {
            Vector3 a = new(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (a.x >= a.y && a.x >= a.z) return new Vector2(n.x > 0 ? -p.z : p.z, p.y);
            if (a.y >= a.z) return new Vector2(p.x, p.z);
            return new Vector2(n.z > 0 ? -p.x : p.x, p.y);
        }

        /// <summary>Polygone convexe (éventail). « dehors » indique le côté visible : l'ordre des sommets est corrigé si besoin.</summary>
        public void Poly(IList<Vector3> pts, Vector3 dehors)
        {
            if (pts.Count < 3) return;
            Vector3 n = Vector3.zero;
            for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; n += new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)); }
            bool inverse = Vector3.Dot(n, dehors) < 0;
            Vector3 nn = n.sqrMagnitude > 1e-12f ? (inverse ? -n : n).normalized : dehors.normalized;
            int s = _v.Count;
            foreach (var p in pts) { _v.Add(p); _n.Add(nn); _uv.Add(UvPlanaire(p, nn)); }
            for (int i = 1; i < pts.Count - 1; i++)
            {
                if (!inverse) { _t.Add(s); _t.Add(s + i); _t.Add(s + i + 1); }
                else { _t.Add(s); _t.Add(s + i + 1); _t.Add(s + i); }
            }
        }

        /// <summary>
        /// Dalle : un polygone convexe de dessus (sommets éventuellement à des hauteurs différentes, pour une rampe)
        /// extrudé verticalement jusqu'à yBas. Sert aux rues, marches, terrasses et maisons.
        /// </summary>
        public void Dalle(IList<Vector3> dessus, float yBas, bool faceDessous = false)
        {
            Vector3 c = Vector3.zero; foreach (var p in dessus) c += p; c /= dessus.Count;
            Poly(dessus, Vector3.up);
            for (int i = 0; i < dessus.Count; i++)
            {
                Vector3 a = dessus[i], b = dessus[(i + 1) % dessus.Count];
                Vector3 m = (a + b) * 0.5f; Vector3 dehors = new Vector3(m.x - c.x, 0, m.z - c.z);
                Poly(new[] { a, b, new Vector3(b.x, yBas, b.z), new Vector3(a.x, yBas, a.z) }, dehors);
            }
            if (faceDessous)
            {
                var bas = new List<Vector3>(); foreach (var p in dessus) bas.Add(new Vector3(p.x, yBas, p.z));
                Poly(bas, Vector3.down);
            }
        }

        /// <summary>Boîte orientée autour d'un axe vertical (lacet), de yBas à yHaut.</summary>
        public void Boite(Vector2 centreXZ, Vector2 tailleXZ, float lacetDeg, float yBas, float yHaut)
        {
            var q = Quaternion.Euler(0, lacetDeg, 0);
            Vector3 hx = q * new Vector3(tailleXZ.x * 0.5f, 0, 0), hz = q * new Vector3(0, 0, tailleXZ.y * 0.5f);
            Vector3 c = new(centreXZ.x, yHaut, centreXZ.y);
            Dalle(new[] { c - hx - hz, c + hx - hz, c + hx + hz, c - hx + hz }, yBas);
        }

        public Mesh Sauver(string sousDossier, string nom)
        {
            var m = new Mesh { name = nom, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv); m.SetTriangles(_t, 0);
            m.RecalculateTangents(); m.RecalculateBounds();
            return Enregistrer(m, sousDossier, nom);
        }

        public static Mesh Enregistrer(Mesh m, string sousDossier, string nom)
        {
            string dossier = $"{Dossier}/{sousDossier}";
            MedinaAssetUtil.EnsureFolder(dossier);
            string chemin = $"{dossier}/{nom}.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant != null) { EditorUtility.CopySerialized(m, existant); Object.DestroyImmediate(m); return existant; }
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Crée l'objet de scène (statique) avec ce maillage, et un MeshCollider si demandé.</summary>
        public GameObject VersObjet(string nom, Transform parent, string sousDossier, Material mat, bool collision, bool ombres = true)
        {
            var mesh = Sauver(sousDossier, nom);
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = ombres ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collision) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
            return go;
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Accès à la maison troglodyte : la collision de la tranchée et du tunnel est remplacée par une copie filtrée du même
    /// maillage (le visuel ne change pas). On en retire les marches (girons et contremarches : la rampe lisse
    /// « Rampe_Collision » porte déjà le voyageur, les arêtes des marches le faisaient buter) et les faces tournées vers le bas
    /// (plafond du tunnel, dessous du linteau : le voyageur ne saute pas, mais sa capsule y accrochait la tête au pied de l'escalier).
    /// Les parois restent pleines. Commande « acces » (aussi appelée par l'installation du trésor).
    /// </summary>
    public static partial class SaharaBuilder
    {
        public static string AmeliorerAccesMatmata()
        {
            var t = GameObject.Find("Tunnel_Tranchee_Marches");
            var mc = t != null ? t.GetComponent<MeshCollider>() : null;
            var mf = t != null ? t.GetComponent<MeshFilter>() : null;
            if (mc == null || mf == null) return "accès Matmata : tunnel introuvable";
            var src = mf.sharedMesh;
            float az = MatmataSA.AzEntree * Mathf.Deg2Rad;
            var d = new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az)); var lat = Vector3.Cross(Vector3.up, d);
            var C = new Vector3(MatmataSA.Centre.x, 0, MatmataSA.Centre.y);
            float s0 = MatmataSA.DebutTranchee - 0.05f, s1 = MatmataSA.FinTranchee + 0.15f;

            var v = src.vertices; var tri = src.triangles; var keep = new List<int>(tri.Length);
            int marches = 0, plafonds = 0;
            var M = t.transform.localToWorldMatrix;
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(v[tri[i]]), b = M.MultiplyPoint3x4(v[tri[i + 1]]), c = M.MultiplyPoint3x4(v[tri[i + 2]]);
                var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize();
                var g = (a + b + c) / 3f - C;
                float s = Vector3.Dot(g, d), l = Mathf.Abs(Vector3.Dot(g, lat));
                if (n.y < -0.3f) { plafonds++; continue; }
                if (s > s0 && s < s1 && l < 1.2f && (n.y > 0.7f || Mathf.Abs(Vector3.Dot(n, d)) > 0.7f)) { marches++; continue; }
                keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
            }
            var col = new Mesh { name = "MA_Entree_Collision", indexFormat = src.indexFormat };
            col.vertices = v; col.SetTriangles(keep, 0); col.RecalculateBounds();
            var chemin = MatmataSA.DossierMaillages + "/MA_Entree_Collision.asset";
            var ancien = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (ancien != null) { EditorUtility.CopySerialized(col, ancien); col = ancien; } else AssetDatabase.CreateAsset(col, chemin);
            EditorUtility.SetDirty(col);
            mc.sharedMesh = null; mc.sharedMesh = col;
            EditorUtility.SetDirty(mc);
            Physics.SyncTransforms();
            return $"accès Matmata : collision de l'escalier filtrée ({marches} faces de marches, {plafonds} faces de plafond/linteau retirées)";
        }
    }
}

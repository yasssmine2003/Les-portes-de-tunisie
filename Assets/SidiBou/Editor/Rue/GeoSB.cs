using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Accumulateur de géométrie multi-matériaux pour la rue de Sidi Bou Saïd (même principe que le MeshBuilder
    /// de la Médina : polygones convexes, prismes, blocs chanfreinés, maillages instanciés, UV planaires en mètres),
    /// mais les maillages sont enregistrés dans Assets/SidiBou/Art/Meshes/Rue : aucun fichier de la Médina n'est réécrit.
    /// </summary>
    public class GeoSB
    {
        public const string Dossier = "Assets/SidiBou/Art/Meshes/Rue";
        readonly List<Vector3> _v = new();
        readonly List<Vector3> _n = new();
        readonly List<Vector2> _uv = new();
        readonly List<List<int>> _sub = new();
        public Vector2 DecalageUV;

        public GeoSB(int sousMaillages = 1) { for (int i = 0; i < sousMaillages; i++) _sub.Add(new List<int>()); }
        public int NombreSommets => _v.Count;

        static Vector2 Planaire(Vector3 p, Vector3 n)
        {
            Vector3 a = new(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (a.x >= a.y && a.x >= a.z) return new Vector2(n.x > 0 ? -p.z : p.z, p.y);
            if (a.y >= a.z) return new Vector2(p.x, p.z);
            return new Vector2(n.z > 0 ? -p.x : p.x, p.y);
        }

        /// <summary>Polygone convexe (éventail). dehors = côté visible.</summary>
        public void Poly(int sub, IList<Vector3> pts, Vector3 dehors, IList<Vector2> uvs = null, bool normaleLisse = false)
        {
            if (pts.Count < 3) return;
            Vector3 n = Vector3.zero;
            for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; n += new Vector3((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)); }
            bool inverse = Vector3.Dot(n, dehors) < 0;
            Vector3 nn = dehors.normalized;
            int s = _v.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                _v.Add(pts[i]); _n.Add(nn);
                _uv.Add(uvs != null ? uvs[i] : Planaire(pts[i], nn) + DecalageUV);
            }
            for (int i = 1; i < pts.Count - 1; i++)
            {
                if (!inverse) { _sub[sub].Add(s); _sub[sub].Add(s + i); _sub[sub].Add(s + i + 1); }
                else { _sub[sub].Add(s); _sub[sub].Add(s + i + 1); _sub[sub].Add(s + i); }
            }
        }

        /// <summary>Quadrilatère avec normales par sommet (surfaces courbes lissées : arrondis de chaux, voûtes).</summary>
        public void QuadLisse(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2? uva = null, Vector2? uvb = null, Vector2? uvc = null, Vector2? uvd = null)
        {
            int s = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
            _n.Add(na.normalized); _n.Add(nb.normalized); _n.Add(nc.normalized); _n.Add(nd.normalized);
            _uv.Add(uva ?? Planaire(a, na)); _uv.Add(uvb ?? Planaire(b, nb)); _uv.Add(uvc ?? Planaire(c, nc)); _uv.Add(uvd ?? Planaire(d, nd));
            Vector3 fn = Vector3.Cross(b - a, c - a);
            bool inverse = Vector3.Dot(fn, na + nb + nc + nd) < 0;
            // comme Poly : le triangle (a, b, c) est vu de face du côté de cross(b - a, c - a)
            if (!inverse) _sub[sub].AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            else _sub[sub].AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
        }

        public void Eventail(int sub, Vector3 centre, IList<Vector3> anneau, Vector3 dehors, bool ferme = true)
        {
            int n = anneau.Count;
            for (int i = 0; i < (ferme ? n : n - 1); i++)
            {
                var a = anneau[i]; var b = anneau[(i + 1) % n];
                if (Vector3.Cross(a - centre, b - centre).sqrMagnitude < 1e-10f) continue;
                Poly(sub, new[] { centre, a, b }, dehors);
            }
        }

        /// <summary>Extrusion d'un contour 2D (plan XY) de z0 (face avant, vers -Z) à z1.</summary>
        public void Prisme(int sub, IList<Vector2> contour, float z0, float z1, Matrix4x4 m, bool avant = true, bool arriere = false, bool cotes = true, Vector2? centre = null)
        {
            Vector2 c = Vector2.zero; foreach (var p in contour) c += p; c /= contour.Count;
            if (centre.HasValue) c = centre.Value;
            Vector3 P(Vector2 p, float z) => m.MultiplyPoint3x4(new Vector3(p.x, p.y, z));
            Vector3 D(Vector3 d) => m.MultiplyVector(d);
            if (avant) { var r = new List<Vector3>(); foreach (var p in contour) r.Add(P(p, z0)); Eventail(sub, P(c, z0), r, D(Vector3.back)); }
            if (arriere) { var r = new List<Vector3>(); foreach (var p in contour) r.Add(P(p, z1)); Eventail(sub, P(c, z1), r, D(Vector3.forward)); }
            if (!cotes) return;
            for (int i = 0; i < contour.Count; i++)
            {
                Vector2 a = contour[i], b = contour[(i + 1) % contour.Count];
                Vector2 mid = (a + b) * 0.5f; Vector2 e = b - a;
                Vector2 nrm = new Vector2(e.y, -e.x);
                if (Vector2.Dot(nrm, mid - c) < 0) nrm = -nrm;
                Poly(sub, new[] { P(a, z0), P(b, z0), P(b, z1), P(a, z1) }, D(new Vector3(nrm.x, nrm.y, 0)));
            }
        }

        /// <summary>Bloc aux arêtes chanfreinées (pierre taillée, bois raboté, chaux épaisse).</summary>
        public void Bloc(int sub, Vector3 centre, Vector3 taille, float chanfrein, Quaternion rot)
        {
            Vector3 h = taille * 0.5f;
            float c = Mathf.Min(chanfrein, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            Vector3 W(Vector3 p) => centre + rot * p;
            Vector3 V(int axe, int sx, int sy, int sz) => W(new Vector3(sx * (h.x - (axe == 0 ? 0 : c)), sy * (h.y - (axe == 1 ? 0 : c)), sz * (h.z - (axe == 2 ? 0 : c))));
            int[] sg = { -1, 1 };
            int[,] anneau = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
            for (int axe = 0; axe < 3; axe++)
                foreach (int s in sg)
                {
                    var pts = new List<Vector3>();
                    for (int k = 0; k < 4; k++)
                    {
                        int a = anneau[k, 0], b = anneau[k, 1];
                        pts.Add(axe == 0 ? V(0, s, a, b) : axe == 1 ? V(1, a, s, b) : V(2, a, b, s));
                    }
                    var o = Vector3.zero; o[axe] = s;
                    Poly(sub, pts, rot * o);
                }
            if (c <= 0.0001f) return;
            for (int axe = 0; axe < 3; axe++)
            {
                int a1 = (axe + 1) % 3, a2 = (axe + 2) % 3;
                foreach (int s1 in sg) foreach (int s2 in sg)
                {
                    Vector3 Coin(int sAxe, int faceAxe) { int[] sv = new int[3]; sv[axe] = sAxe; sv[a1] = s1; sv[a2] = s2; return V(faceAxe, sv[0], sv[1], sv[2]); }
                    var o = Vector3.zero; o[a1] = s1; o[a2] = s2;
                    Poly(sub, new[] { Coin(-1, a1), Coin(1, a1), Coin(1, a2), Coin(-1, a2) }, rot * o);
                }
            }
            foreach (int sx in sg) foreach (int sy in sg) foreach (int sz in sg)
                Poly(sub, new[] { V(0, sx, sy, sz), V(1, sx, sy, sz), V(2, sx, sy, sz) }, rot * new Vector3(sx, sy, sz));
        }

        /// <summary>Barre cylindrique de a à b (fer forgé, barreaux de cage, montants). Facettes lissées.</summary>
        public void Barre(int sub, Vector3 a, Vector3 b, float rayon, int cotes = 6)
        {
            Vector3 axe = b - a; float l = axe.magnitude; if (l < 1e-5f) return;
            axe /= l;
            Vector3 u = Vector3.Cross(axe, Mathf.Abs(axe.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(axe, u);
            for (int i = 0; i < cotes; i++)
            {
                float a0 = i / (float)cotes * Mathf.PI * 2, a1 = (i + 1) / (float)cotes * Mathf.PI * 2;
                Vector3 n0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), n1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                QuadLisse(sub, a + n0 * rayon, a + n1 * rayon, b + n1 * rayon, b + n0 * rayon, n0, n1, n1, n0,
                    new Vector2(i / (float)cotes, 0), new Vector2((i + 1) / (float)cotes, 0), new Vector2((i + 1) / (float)cotes, l), new Vector2(i / (float)cotes, l));
            }
        }

        /// <summary>Barre suivant une polyligne (volutes, arceaux), articulations comprises.</summary>
        public void Tige(int sub, IList<Vector3> pts, float rayon, int cotes = 6)
        {
            for (int i = 0; i < pts.Count - 1; i++) Barre(sub, pts[i], pts[i + 1], rayon, cotes);
        }

        /// <summary>Surface de révolution (profil rayon/hauteur, de bas en haut), ajoutée directement au maillage.</summary>
        public void Tour(int sub, Vector2[] profil, Matrix4x4 m, int cotes = 24, bool fondBas = true, bool fondHaut = false)
        {
            var nm = m.inverse.transpose;
            for (int i = 0; i < profil.Length - 1; i++)
            {
                Vector2 p0 = profil[i], p1 = profil[i + 1];
                Vector2 t = (p1 - p0).normalized; Vector2 n2 = new Vector2(t.y, -t.x); // normale vers l'extérieur
                for (int s = 0; s < cotes; s++)
                {
                    float a0 = s / (float)cotes * Mathf.PI * 2, a1 = (s + 1) / (float)cotes * Mathf.PI * 2;
                    Vector3 r0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), r1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Vector3 A = r0 * p0.x + Vector3.up * p0.y, B = r1 * p0.x + Vector3.up * p0.y, C = r1 * p1.x + Vector3.up * p1.y, D = r0 * p1.x + Vector3.up * p1.y;
                    Vector3 nA = r0 * n2.x + Vector3.up * n2.y, nB = r1 * n2.x + Vector3.up * n2.y;
                    QuadLisse(sub, m.MultiplyPoint3x4(A), m.MultiplyPoint3x4(B), m.MultiplyPoint3x4(C), m.MultiplyPoint3x4(D),
                        nm.MultiplyVector(nA), nm.MultiplyVector(nB), nm.MultiplyVector(nB), nm.MultiplyVector(nA),
                        new Vector2(s / (float)cotes, p0.y), new Vector2((s + 1) / (float)cotes, p0.y), new Vector2((s + 1) / (float)cotes, p1.y), new Vector2(s / (float)cotes, p1.y));
                }
            }
            void Fond(Vector2 p, bool haut)
            {
                if (p.x < 1e-4f) return;
                var anneau = new List<Vector3>();
                for (int s = 0; s < cotes; s++) { float a = s / (float)cotes * Mathf.PI * 2; anneau.Add(m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x))); }
                Eventail(sub, m.MultiplyPoint3x4(new Vector3(0, p.y, 0)), anneau, m.MultiplyVector(haut ? Vector3.up : Vector3.down));
            }
            if (fondBas) Fond(profil[0], false);
            if (fondHaut) Fond(profil[^1], true);
        }

        /// <summary>Anneau torique (cerclage, anneau de suspension). Axe = Z local de m.</summary>
        public void Tore(int sub, float rayon, float tube, Matrix4x4 m, int seg = 20, int segTube = 6, float arc = 360f)
        {
            var nm = m.inverse.transpose;
            float arcR = arc * Mathf.Deg2Rad;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < segTube; j++)
                {
                    float u0 = i / (float)seg * arcR, u1 = (i + 1) / (float)seg * arcR;
                    float v0 = j / (float)segTube * Mathf.PI * 2, v1 = (j + 1) / (float)segTube * Mathf.PI * 2;
                    Vector3 P(float u, float v) => new Vector3(Mathf.Cos(u) * (rayon + Mathf.Cos(v) * tube), Mathf.Sin(u) * (rayon + Mathf.Cos(v) * tube), Mathf.Sin(v) * tube);
                    Vector3 N(float u, float v) => new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(u) * Mathf.Cos(v), Mathf.Sin(v));
                    QuadLisse(sub, m.MultiplyPoint3x4(P(u0, v0)), m.MultiplyPoint3x4(P(u1, v0)), m.MultiplyPoint3x4(P(u1, v1)), m.MultiplyPoint3x4(P(u0, v1)),
                        nm.MultiplyVector(N(u0, v0)), nm.MultiplyVector(N(u1, v0)), nm.MultiplyVector(N(u1, v1)), nm.MultiplyVector(N(u0, v1)));
                }
        }

        public void Sphere(int sub, Vector3 centre, Vector3 rayons, int seg = 10)
        {
            var prof = new Vector2[seg + 1];
            for (int i = 0; i <= seg; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / seg; prof[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
            prof[0].x = 0; prof[seg].x = 0;
            Tour(sub, prof, Matrix4x4.TRS(centre, Quaternion.identity, rayons), seg * 2, false, false);
        }

        /// <summary>Ellipsoïde orienté (palmes, feuilles, pierres).</summary>
        public void SphereOrientee(int sub, Vector3 centre, Vector3 rayons, Quaternion rot, int seg = 8)
        {
            var prof = new Vector2[seg + 1];
            for (int i = 0; i <= seg; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / seg; prof[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
            prof[0].x = 0; prof[seg].x = 0;
            Tour(sub, prof, Matrix4x4.TRS(centre, rot, rayons), seg * 2, false, false);
        }

        public void AjouterMaillage(int sub, Mesh mesh, Matrix4x4 m)
        {
            var mv = mesh.vertices; var mn = mesh.normals; var muv = mesh.uv; var mt = mesh.triangles;
            int s = _v.Count; var nm = m.inverse.transpose;
            for (int i = 0; i < mv.Length; i++)
            {
                _v.Add(m.MultiplyPoint3x4(mv[i])); _n.Add(nm.MultiplyVector(mn[i]).normalized);
                _uv.Add(muv.Length > 0 ? muv[i] : Vector2.zero);
            }
            foreach (var t in mt) _sub[sub].Add(s + t);
        }

        public Mesh VersMaillage(string cle)
        {
            var m = new Mesh { name = cle, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv);
            m.subMeshCount = _sub.Count;
            for (int i = 0; i < _sub.Count; i++) m.SetTriangles(_sub[i], i);
            m.RecalculateTangents(); m.RecalculateBounds();
            return Enregistrer(cle, m);
        }

        public static Mesh Enregistrer(string cle, Mesh m)
        {
            MedinaAssetUtil.EnsureFolder(Dossier);
            string chemin = $"{Dossier}/{cle}.asset";
            m.name = cle;
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant != null) { existant.Clear(); EditorUtility.CopySerialized(m, existant); Object.DestroyImmediate(m); EditorUtility.SetDirty(existant); return existant; }
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Objet de scène (statique) rendant ce maillage, un matériau par sous-maillage. Sous-maillages vides ignorés.</summary>
        public GameObject VersObjet(string nom, Transform parent, string cle, Material[] mats, bool collision = false, bool ombres = true)
        {
            // retire les sous-maillages vides (et leurs matériaux) pour ne pas multiplier les appels de rendu
            var subs = new List<List<int>>(); var ms = new List<Material>();
            for (int i = 0; i < _sub.Count; i++) if (_sub[i].Count > 0) { subs.Add(_sub[i]); ms.Add(mats[Mathf.Min(i, mats.Length - 1)]); }
            _sub.Clear(); _sub.AddRange(subs);
            var mesh = VersMaillage(cle);
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = ms.ToArray();
            mr.shadowCastingMode = ombres ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collision) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
            return go;
        }

        // ------------------------------------------------------------------ contours
        /// <summary>Contour d'une baie cintrée (plein cintre ou outrepassé). Origine en bas au centre, sens trigonométrique.</summary>
        public static List<Vector2> ContourArc(float largeur, float naissance, float outrepasse = 0f, int seg = 24)
        {
            var pts = new List<Vector2>();
            float r = largeur * 0.5f;
            float extra = Mathf.Clamp(outrepasse, 0f, 0.6f);
            float R = r / Mathf.Cos(Mathf.Asin(Mathf.Clamp01(extra)));
            float cy = naissance + Mathf.Sqrt(Mathf.Max(0f, R * R - r * r));
            if (extra <= 0.001f) { R = r; cy = naissance; }
            float a0 = Mathf.Atan2(naissance - cy, r), a1 = Mathf.PI - a0;
            pts.Add(new Vector2(-r, 0)); pts.Add(new Vector2(r, 0)); pts.Add(new Vector2(r, naissance));
            for (int i = 1; i < seg; i++) { float a = Mathf.Lerp(a0, a1, i / (float)seg); pts.Add(new Vector2(Mathf.Cos(a) * R, cy + Mathf.Sin(a) * R)); }
            pts.Add(new Vector2(-r, naissance));
            return pts;
        }

        public static float SommetArc(float largeur, float naissance, float outrepasse)
        {
            float m = 0; foreach (var p in ContourArc(largeur, naissance, outrepasse)) m = Mathf.Max(m, p.y); return m;
        }
    }
}

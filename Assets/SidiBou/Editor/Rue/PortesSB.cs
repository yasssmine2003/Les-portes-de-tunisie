using System.Collections.Generic;
using UnityEngine;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    public enum CadrePorte { PierreColonnettes, Chaux, Linteau }
    public enum MotifClous { Grande, Maison, Panneaux, Planches }

    /// <summary>Une porte de Sidi Bou Saïd. Cotes en mètres ; Naissance = hauteur des piédroits (naissance de l'arc).</summary>
    public class PorteSB
    {
        public string Id;
        public float Largeur = 1.3f, Naissance = 2.1f, Outre = 0.1f, Tableau = 0.32f;
        public bool Cintree = true;
        public string Vantail = "M_SB_BleuPorte", Clous = "M_SB_FerNoir";
        public CadrePorte Cadre = CadrePorte.Chaux;
        public MotifClous Motif = MotifClous.Maison;
        public bool Khoukha, HeurtoirMain, DeuxAnneaux = true;
        public float RayonClou = 0.017f;
        public float Sommet => Cintree ? ArchiSB.GeoArc.De(Largeur, Naissance, Outre).Sommet : Naissance;
        public ArchiSB.Ouverture Ouverture(float cx) => Cintree
            ? ArchiSB.Ouverture.Arc(cx, 0, Largeur, Naissance, Outre, Tableau + 0.02f)
            : ArchiSB.Ouverture.Rect(cx, 0, Largeur, Naissance, Tableau + 0.02f);
    }

    /// <summary>
    /// Portes de Sidi Bou Saïd. Ce qu'on y voit : vantaux de bois peints d'un bleu profond (parfois vert, ou bois nu
    /// sur les plus modestes), clous à tête ronde en fer noir dessinant arcs, losanges, rosaces et colonnes,
    /// heurtoirs en anneau (parfois une main), petite porte (khoukha) dans le grand vantail, encadrement cintré
    /// de pierre sur deux colonnettes pour les maisons importantes, simple bandeau de chaux ailleurs.
    /// Les compositions de clous sont des interprétations dans cet esprit, pas des copies de portes réelles.
    /// </summary>
    public static class PortesSB
    {
        const float Ep = 0.085f, Mou = 0.026f;

        public static GameObject Construire(Transform parent, PorteSB d)
        {
            var root = new GameObject($"Porte_{d.Id}").transform; root.SetParent(parent, false);
            Encadrement(root, d);
            // seuil de pierre usé, légèrement débordant
            var seuil = new GeoSB(1);
            seuil.Bloc(0, new Vector3(0, 0.06f, d.Tableau / 2f - 0.08f), new Vector3(d.Largeur + 0.3f, 0.12f, d.Tableau + 0.2f), 0.025f, Quaternion.identity);
            seuil.VersObjet("Seuil", root, $"porte_{d.Id}_seuil", new[] { M.Get("M_SB_PierreMarche") });
            var vantail = Vantail(d, $"porte_{d.Id}_vantail");
            vantail.transform.SetParent(root, false);
            vantail.transform.localPosition = new Vector3(0, 0.12f, d.Tableau);
            Ferrures(d, vantail.transform);
            var bc = root.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, d.Sommet / 2, d.Tableau / 2); bc.size = new Vector3(d.Largeur + 0.5f, d.Sommet, d.Tableau + 0.2f);
            return root.gameObject;
        }

        // ================================================================== encadrement
        static void Encadrement(Transform root, PorteSB d)
        {
            var g = new GeoSB(4); // 0 pierre, 1 marbre, 2 chaux, 3 bleu (filet peint)
            var o = d.Ouverture(0);
            switch (d.Cadre)
            {
                case CadrePorte.PierreColonnettes:
                {
                    var ga = ArchiSB.GeoArc.De(d.Largeur, d.Naissance, d.Outre);
                    float bande = 0.22f, saillie = 0.07f;
                    // claveaux de l'arc (nombre impair, clé un peu plus saillante)
                    int n = 13;
                    for (int i = 0; i < n; i++)
                    {
                        float a0 = Mathf.Lerp(ga.a1, ga.a0, i / (float)n) - 0.003f, a1 = Mathf.Lerp(ga.a1, ga.a0, (i + 1) / (float)n) + 0.003f;
                        bool cle = i == n / 2;
                        float rOut = ga.R + bande + (cle ? 0.05f : 0f);
                        float am = (a0 + a1) / 2;
                        var bloc = new List<Vector2> { ga.En(a0, ga.R), ga.En(am, ga.R), ga.En(a1, ga.R), ga.En(a1, rOut), ga.En(am, rOut), ga.En(a0, rOut) };
                        g.Prisme(0, bloc, -saillie - (cle ? 0.02f : 0f), 0.02f, Matrix4x4.identity);
                    }
                    // piédroits en assises alternées (boutisses et carreaux)
                    float y = 0f; int k = 0;
                    while (y < d.Naissance - 0.05f)
                    {
                        float hA = Mathf.Min(0.36f, d.Naissance - y);
                        float lb = k % 2 == 0 ? bande + 0.08f : bande;
                        foreach (var sx in new[] { -1f, 1f })
                            g.Bloc(0, new Vector3(sx * (d.Largeur / 2 + lb / 2), y + hA / 2, -saillie / 2 + 0.01f), new Vector3(lb - 0.006f, hA - 0.006f, saillie + 0.02f), 0.012f, Quaternion.identity);
                        y += hA; k++;
                    }
                    // impostes moulurées à la naissance
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        g.Bloc(0, new Vector3(sx * (d.Largeur / 2 + bande / 2 - 0.02f), d.Naissance + 0.04f, -saillie / 2 - 0.02f), new Vector3(bande + 0.14f, 0.08f, saillie + 0.1f), 0.015f, Quaternion.identity);
                        g.Bloc(0, new Vector3(sx * (d.Largeur / 2 + bande / 2 - 0.02f), d.Naissance - 0.02f, -saillie / 2 - 0.01f), new Vector3(bande + 0.08f, 0.04f, saillie + 0.06f), 0.01f, Quaternion.identity);
                    }
                    // colonnettes de marbre engagées dans l'angle des piédroits : base, fût galbé, chapiteau
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        float cx = sx * (d.Largeur / 2 + 0.02f), cz = -saillie - 0.075f;
                        var m = Matrix4x4.Translate(new Vector3(cx, 0, cz));
                        g.Tour(1, new[] { new Vector2(0.1f, 0), new Vector2(0.1f, 0.06f), new Vector2(0.085f, 0.08f), new Vector2(0.09f, 0.11f), new Vector2(0.07f, 0.14f) }, m, 16, true, false);
                        g.Tour(1, new[] { new Vector2(0.065f, 0.14f), new Vector2(0.07f, 0.5f), new Vector2(0.066f, 1.2f), new Vector2(0.058f, d.Naissance - 0.32f) }, m, 16, false, false);
                        float yc = d.Naissance - 0.32f;
                        g.Tour(1, new[] { new Vector2(0.075f, yc), new Vector2(0.075f, yc + 0.03f), new Vector2(0.065f, yc + 0.05f), new Vector2(0.09f, yc + 0.17f), new Vector2(0.11f, yc + 0.24f) }, m, 16, false, false);
                        g.Bloc(1, new Vector3(cx, yc + 0.27f, cz), new Vector3(0.24f, 0.06f, 0.24f), 0.01f, Quaternion.identity);
                    }
                    // cadre rectangulaire (alfiz) en léger relief, écoinçons chaulés et deux rosaces
                    float hw = ga.R + bande + 0.22f, top = ga.Sommet + bande + 0.2f, b2 = 0.12f;
                    g.Bloc(0, new Vector3(0, top + b2 / 2, -0.035f), new Vector3(hw * 2 + b2 * 2, b2, 0.07f), 0.015f, Quaternion.identity);
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        g.Bloc(0, new Vector3(sx * (hw + b2 / 2), (d.Naissance + top + b2) / 2, -0.035f), new Vector3(b2, top + b2 - d.Naissance, 0.07f), 0.015f, Quaternion.identity);
                        var c = new Vector3(sx * (hw - 0.24f), top - 0.24f, -0.03f);
                        g.Tour(0, new[] { new Vector2(0.11f, 0), new Vector2(0.105f, 0.015f), new Vector2(0.08f, 0.02f), new Vector2(0.06f, 0.035f), new Vector2(0.03f, 0.045f), new Vector2(0, 0.05f) }, Matrix4x4.TRS(c, Quaternion.Euler(-90, 0, 0), Vector3.one), 16, false, false);
                    }
                    break;
                }
                case CadrePorte.Chaux:
                {
                    // bandeau de chaux en relief qui suit l'arc, souligné d'un filet bleu
                    ArchiSB.EncadrementChaux(g, 2, o, 0.15f, 0.045f, false);
                    var filet = o; filet.largeur += 0.3f; filet.naissance -= 0f;
                    if (o.arc)
                    {
                        var ga = ArchiSB.GeoArc.De(filet.largeur, filet.naissance, filet.outre);
                        int seg = 24;
                        for (int i = 0; i < seg; i++)
                        {
                            float a0 = Mathf.Lerp(ga.a1, ga.a0, i / (float)seg), a1 = Mathf.Lerp(ga.a1, ga.a0, (i + 1) / (float)seg);
                            var q = new List<Vector2> { ga.En(a0, ga.R + 0.005f), ga.En(a1, ga.R + 0.005f), ga.En(a1, ga.R + 0.035f), ga.En(a0, ga.R + 0.035f) };
                            g.Prisme(3, q, -0.008f, 0.004f, Matrix4x4.identity, true, false, false);
                        }
                    }
                    foreach (var sx in new[] { -1f, 1f })
                        g.Bloc(3, new Vector3(sx * (filet.largeur / 2 + 0.02f), filet.naissance / 2 + 0.3f, -0.003f), new Vector3(0.03f, filet.naissance - 0.6f, 0.01f), 0f, Quaternion.identity);
                    break;
                }
                case CadrePorte.Linteau:
                {
                    // porte modeste : piédroits de pierre, linteau de bois d'olivier, deux abouts de solives
                    foreach (var sx in new[] { -1f, 1f })
                        g.Bloc(0, new Vector3(sx * (d.Largeur / 2 + 0.1f), d.Naissance / 2, -0.03f), new Vector3(0.2f, d.Naissance, 0.08f), 0.015f, Quaternion.identity);
                    g.Bloc(0, new Vector3(0, d.Naissance + 0.11f, -0.05f), new Vector3(d.Largeur + 0.55f, 0.22f, 0.12f), 0.02f, Quaternion.Euler(0, 0, 0.5f));
                    break;
                }
            }
            g.VersObjet("Encadrement", root, $"porte_{d.Id}_cadre", new[] { M.Get(d.Cadre == CadrePorte.Linteau ? "M_SB_PierreGrise" : "M_SB_PierreTaille"), M.Get("M_SB_Marbre"), M.Get("M_SB_ChauxChaude"), M.Get("M_SB_BleuVolet") });
        }

        // ================================================================== vantail
        class Feuille
        {
            public float w, h; public bool arc; public ArchiSB.GeoArc g; public float bord;
            public readonly List<Vector2> clous = new(); public readonly List<Vector3> gros = new();
            public readonly List<Rect> relief = new();
            public bool SurBord(Vector2 p)
            {
                if (bord <= 0) return false;
                if (p.y < 0.14f) return true;
                if (!arc || p.y <= g.naissance) return Mathf.Abs(p.x) > w / 2 - bord || (!arc && p.y > h - bord);
                return Vector2.Distance(p, new Vector2(0, g.cy)) > g.R - bord;
            }
        }

        public static GameObject Vantail(PorteSB d, string cle)
        {
            float w = d.Largeur - 0.01f, h = d.Naissance - 0.12f;
            var F = new Feuille { w = w, h = h, arc = d.Cintree };
            if (F.arc) F.g = ArchiSB.GeoArc.De(w, h, d.Outre);
            var g = new GeoSB(3); // bois peint, clous, rainures sombres
            var contour = F.arc ? GeoSB.ContourArc(w, h, d.Outre, 32) : new List<Vector2> { new(-w / 2, 0), new(w / 2, 0), new(w / 2, h), new(-w / 2, h) };
            g.Prisme(0, contour, -Ep, 0, Matrix4x4.identity, true, false, true, new Vector2(0, F.arc ? Mathf.Min(h, F.g.cy) * 0.8f : h * 0.5f));
            if (d.Motif != MotifClous.Planches)
            {
                F.bord = 0.09f;
                Bordure(g, F, contour);
                Traverse(g, F, 0.07f, 0.14f);
            }
            Motif(d, F, g);
            var tete = TeteClou();
            foreach (var p in F.clous) Clou(g, F, tete, p, d.RayonClou);
            foreach (var p in F.gros) Clou(g, F, tete, new Vector2(p.x, p.y), p.z);
            return g.VersObjet("Vantail", null, cle, new[] { M.Get(d.Vantail), M.Get(d.Clous), M.Get("M_SB_Fond") });
        }

        static Mesh _tete;
        static Mesh TeteClou()
        {
            if (_tete != null) return _tete;
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(1f, 0), new Vector2(0.97f, 0.22f), new Vector2(0.85f, 0.52f), new Vector2(0.62f, 0.78f), new Vector2(0.32f, 0.95f), new Vector2(0, 1f) }, Matrix4x4.identity, 10, false, false);
            return _tete = g.VersMaillage("clou_tete");
        }

        public static void ViderCache() => _tete = null;

        static void Clou(GeoSB g, Feuille F, Mesh tete, Vector2 p, float r)
        {
            float z = -Ep;
            if (F.SurBord(p)) z -= Mou;
            else foreach (var rc in F.relief) if (rc.Contains(p)) { z -= Mou * 0.6f; break; }
            g.AjouterMaillage(1, tete, Matrix4x4.TRS(new Vector3(p.x, p.y, z + 0.002f), Quaternion.Euler(-90, 0, 0), new Vector3(r, r * 0.8f, r)));
        }

        static void Bordure(GeoSB g, Feuille F, List<Vector2> contour)
        {
            float b = F.bord, z0 = -Ep - Mou, z1 = -Ep + 0.002f;
            if (!F.arc)
            {
                g.Bloc(0, new Vector3(-F.w / 2 + b / 2, F.h / 2, (z0 + z1) / 2), new Vector3(b, F.h, z1 - z0), 0.008f, Quaternion.identity);
                g.Bloc(0, new Vector3(F.w / 2 - b / 2, F.h / 2, (z0 + z1) / 2), new Vector3(b, F.h, z1 - z0), 0.008f, Quaternion.identity);
                g.Bloc(0, new Vector3(0, F.h - b / 2, (z0 + z1) / 2), new Vector3(F.w - 2 * b, b, z1 - z0), 0.008f, Quaternion.identity);
                return;
            }
            var chemin = new List<Vector2>();
            for (int i = 1; i < contour.Count; i++) chemin.Add(contour[i]);
            chemin.Add(contour[0]);
            Vector2 Retrait(Vector2 p) => p.y <= F.g.naissance + 0.0001f ? new Vector2(p.x - Mathf.Sign(p.x) * b, p.y) : p - (p - new Vector2(0, F.g.cy)).normalized * b;
            for (int i = 0; i < chemin.Count - 1; i++)
            {
                Vector2 a = chemin[i], c = chemin[i + 1];
                if (a.y < 0.001f && c.y < 0.001f) continue; // pas de bordure le long du bas (la traverse basse la remplace)
                g.Prisme(0, new List<Vector2> { a, c, Retrait(c), Retrait(a) }, z0, z1, Matrix4x4.identity, true, false, true);
            }
        }

        static void Traverse(GeoSB g, Feuille F, float y, float hauteur)
        {
            float x = F.w / 2 - F.bord;
            g.Bloc(0, new Vector3(0, y, -Ep - Mou / 2 + 0.001f), new Vector3(x * 2, hauteur, Mou), 0.008f, Quaternion.identity);
            F.relief.Add(new Rect(-x, y - hauteur / 2, 2 * x, hauteur));
        }

        static void Panneau(GeoSB g, Feuille F, float x0, float y0, float x1, float y1)
        {
            g.Bloc(0, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, -Ep - Mou * 0.3f + 0.001f), new Vector3(x1 - x0, y1 - y0, Mou * 0.6f), 0.02f, Quaternion.identity);
            F.relief.Add(Rect.MinMaxRect(x0, y0, x1, y1));
        }

        static void Khoukha(GeoSB g, Feuille F, float kw, float kh)
        {
            float b = 0.055f, z = -Ep - Mou / 2 + 0.001f;
            g.Bloc(0, new Vector3(-kw / 2 + b / 2, kh / 2, z), new Vector3(b, kh, Mou), 0.007f, Quaternion.identity);
            g.Bloc(0, new Vector3(kw / 2 - b / 2, kh / 2, z), new Vector3(b, kh, Mou), 0.007f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, kh - b / 2, z), new Vector3(kw - 2 * b, b, Mou), 0.007f, Quaternion.identity);
            // jour de la petite porte
            g.Bloc(2, new Vector3(-kw / 2 - 0.004f, kh / 2, -Ep - 0.001f), new Vector3(0.008f, kh, 0.002f), 0, Quaternion.identity);
            g.Bloc(2, new Vector3(kw / 2 + 0.004f, kh / 2, -Ep - 0.001f), new Vector3(0.008f, kh, 0.002f), 0, Quaternion.identity);
            g.Bloc(2, new Vector3(0, kh + 0.004f, -Ep - 0.001f), new Vector3(kw + 0.016f, 0.008f, 0.002f), 0, Quaternion.identity);
            F.relief.Add(new Rect(-kw / 2, 0, b, kh)); F.relief.Add(new Rect(kw / 2 - b, 0, b, kh)); F.relief.Add(new Rect(-kw / 2, kh - b, kw, b));
        }

        // ------------------------------------------------------------------ tracés de clous
        static void Ligne(Feuille F, Vector2 a, Vector2 b, float pas)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / pas));
            for (int i = 0; i <= n; i++) F.clous.Add(Vector2.Lerp(a, b, i / (float)n));
        }
        static void Chemin(Feuille F, List<Vector2> pts, float pas)
        {
            float acc = 0;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1]; float l = Vector2.Distance(a, b);
                while (acc <= l) { F.clous.Add(Vector2.Lerp(a, b, acc / l)); acc += pas; }
                acc -= l;
            }
        }
        static void Cercle(Feuille F, Vector2 c, float r, int n) { for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2; F.clous.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } }
        static void Losange(Feuille F, Vector2 c, float rx, float ry, float pas)
        {
            Vector2[] p = { c + Vector2.up * ry, c + Vector2.right * rx, c + Vector2.down * ry, c + Vector2.left * rx };
            for (int k = 0; k < 4; k++) Ligne(F, p[k], p[(k + 1) % 4], pas);
        }
        static void Gros(Feuille F, Vector2 p, float r) => F.gros.Add(new Vector3(p.x, p.y, r));
        static void Croissant(Feuille F, Vector2 c, float r, float pas)
        {
            // croissant ouvert vers le haut : deux arcs de cercles décalés
            var a = new List<Vector2>(); var b = new List<Vector2>();
            for (int i = 0; i <= 16; i++) { float t = Mathf.Lerp(Mathf.PI * 1.1f, Mathf.PI * 1.9f, i / 16f); a.Add(c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r); b.Add(c + new Vector2(0, -r * 0.35f) + new Vector2(Mathf.Cos(t), Mathf.Sin(t) * 0.55f) * r * 0.82f); }
            Chemin(F, a, pas); Chemin(F, b, pas);
        }

        /// <summary>Tracé qui suit le contour du vantail en retrait (piédroits rentrés, arc recentré).</summary>
        static List<Vector2> Contour(Feuille F, float retrait, bool arcSeul = false, float yBas = 0.17f)
        {
            var pts = new List<Vector2>();
            if (!F.arc)
            {
                float x = F.w / 2 - retrait, top = F.h - retrait;
                pts.Add(new Vector2(-x, yBas)); pts.Add(new Vector2(-x, top)); pts.Add(new Vector2(x, top)); pts.Add(new Vector2(x, yBas));
                return pts;
            }
            var g = F.g; float R = g.R - retrait;
            float sA = Mathf.Atan2(g.naissance - g.cy, g.r - retrait);
            if (!arcSeul) pts.Add(new Vector2(-(g.r - retrait), yBas));
            int seg = 40;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(Mathf.PI - sA, sA, i / (float)seg);
                var p = new Vector2(Mathf.Cos(a) * R, g.cy + Mathf.Sin(a) * R);
                if (p.y < g.naissance) p = new Vector2(Mathf.Sign(p.x) * (g.r - retrait), g.naissance);
                pts.Add(p);
            }
            if (!arcSeul) pts.Add(new Vector2(g.r - retrait, yBas));
            return pts;
        }

        /// <summary>Petit arc (« mihrab ») dessiné en clous : piédroits + demi-cercle, de largeur l et hauteur h depuis (cx, y).</summary>
        static void Arcature(Feuille F, float cx, float y, float l, float h, float pas)
        {
            var pts = new List<Vector2> { new(cx - l / 2, y), new(cx - l / 2, y + h - l / 2) };
            for (int i = 1; i <= 16; i++) { float a = Mathf.PI - Mathf.PI * i / 16f; pts.Add(new Vector2(cx + Mathf.Cos(a) * l / 2, y + h - l / 2 + Mathf.Sin(a) * l / 2)); }
            pts.Add(new Vector2(cx + l / 2, y));
            Chemin(F, pts, pas);
        }

        static void Motif(PorteSB d, Feuille F, GeoSB g)
        {
            float w = F.w, h = F.h, pas;
            switch (d.Motif)
            {
                case MotifClous.Grande:
                {
                    // grande porte de maison : double rang de clous en bordure, traverse haute, khoukha,
                    // arcature à deux colonnes dans le bas, grand arc intérieur et rosace dans le tympan
                    pas = 0.062f;
                    float tr = h * 0.62f;
                    Traverse(g, F, tr, 0.12f);
                    Chemin(F, Contour(F, F.bord * 0.5f), pas);
                    Chemin(F, Contour(F, F.bord + 0.06f, false, 0.2f), pas);
                    Ligne(F, new Vector2(-w / 2 + F.bord, 0.07f), new Vector2(w / 2 - F.bord, 0.07f), pas);
                    Ligne(F, new Vector2(-w / 2 + F.bord, tr), new Vector2(w / 2 - F.bord, tr), pas);
                    float kw = 0.68f, kh = 1.42f;
                    if (d.Khoukha)
                    {
                        Khoukha(g, F, kw, kh);
                        Chemin(F, new List<Vector2> { new(-kw / 2 + 0.03f, 0.18f), new(-kw / 2 + 0.03f, kh - 0.03f), new(kw / 2 - 0.03f, kh - 0.03f), new(kw / 2 - 0.03f, 0.18f) }, pas);
                        // dans la khoukha : petite arcature et clou central
                        Arcature(F, 0, 0.42f, 0.36f, 0.78f, pas * 0.85f);
                        Gros(F, new Vector2(0, 0.95f), 0.026f);
                    }
                    // colonnes de clous de part et d'autre de la khoukha
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        float cx = sx * (kw / 2 + (w / 2 - F.bord - kw / 2) * 0.5f);
                        Ligne(F, new Vector2(cx, 0.25f), new Vector2(cx, tr - 0.36f), pas);
                        Cercle(F, new Vector2(cx, tr - 0.22f), 0.07f, 10);
                        Gros(F, new Vector2(cx, tr - 0.22f), 0.024f);
                        Losange(F, new Vector2(cx, 0.55f), 0.08f, 0.16f, pas * 0.8f);
                    }
                    // tympan : arc intérieur, croissant et rosace à huit branches
                    if (F.arc)
                    {
                        Chemin(F, Contour(F, F.bord + 0.2f, true), pas);
                        var c = new Vector2(0, tr + (F.g.Sommet - tr) * 0.45f);
                        Cercle(F, c, 0.17f, 16);
                        for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; Ligne(F, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.04f, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.13f, pas * 0.75f); }
                        Gros(F, c, 0.032f);
                        Croissant(F, c + new Vector2(0, 0.36f), 0.1f, pas * 0.7f);
                        foreach (var sx in new[] { -1f, 1f }) Gros(F, new Vector2(sx * (w / 2 - F.bord - 0.16f), tr + 0.16f), 0.024f);
                    }
                    break;
                }
                case MotifClous.Maison:
                {
                    pas = 0.066f;
                    float tr = 0.95f;
                    Traverse(g, F, tr, 0.1f);
                    float px = w / 2 - F.bord - 0.05f;
                    Panneau(g, F, -px, 0.2f, px, tr - 0.1f);
                    Chemin(F, Contour(F, F.bord * 0.5f), pas);
                    Ligne(F, new Vector2(-px, tr), new Vector2(px, tr), pas);
                    Ligne(F, new Vector2(-px, 0.07f), new Vector2(px, 0.07f), pas);
                    // bas : chaîne de deux losanges
                    Losange(F, new Vector2(-px * 0.48f, (0.2f + tr - 0.1f) / 2), px * 0.36f, (tr - 0.32f) * 0.36f, pas * 0.8f);
                    Losange(F, new Vector2(px * 0.48f, (0.2f + tr - 0.1f) / 2), px * 0.36f, (tr - 0.32f) * 0.36f, pas * 0.8f);
                    Gros(F, new Vector2(-px * 0.48f, (0.2f + tr - 0.1f) / 2), 0.022f); Gros(F, new Vector2(px * 0.48f, (0.2f + tr - 0.1f) / 2), 0.022f);
                    // haut : grande arcature (porte dans la porte), rosace, croissant
                    Arcature(F, 0, tr + 0.12f, w - 2 * F.bord - 0.22f, h - tr - 0.12f + (F.arc ? (F.g.Sommet - h) * 0.55f : -0.12f), pas);
                    var c = new Vector2(0, tr + (h - tr) * 0.55f);
                    Cercle(F, c, 0.15f, 14); Cercle(F, c, 0.07f, 8); Gros(F, c, 0.03f);
                    if (F.arc) Croissant(F, new Vector2(0, F.g.Sommet - 0.32f), 0.08f, pas * 0.7f);
                    break;
                }
                case MotifClous.Panneaux:
                {
                    pas = 0.07f;
                    float r1 = 0.78f, r2 = 1.5f, px = w / 2 - F.bord - 0.05f;
                    Traverse(g, F, r1, 0.1f); Traverse(g, F, r2, 0.1f);
                    Panneau(g, F, -px, 0.2f, px, r1 - 0.1f);
                    Panneau(g, F, -px, r1 + 0.1f, px, r2 - 0.1f);
                    Chemin(F, Contour(F, F.bord * 0.5f), pas);
                    foreach (var y in new[] { 0.07f, r1, r2 }) Ligne(F, new Vector2(-px, y), new Vector2(px, y), pas);
                    foreach (var (y0, y1) in new[] { (0.2f, r1 - 0.1f), (r1 + 0.1f, r2 - 0.1f) })
                    {
                        var c = new Vector2(0, (y0 + y1) / 2);
                        Losange(F, c, px * 0.7f, (y1 - y0) * 0.38f, pas * 0.8f);
                        Gros(F, c, 0.022f);
                    }
                    if (F.arc) { var c = new Vector2(0, r2 + (F.g.Sommet - r2) * 0.42f); Cercle(F, c, 0.12f, 12); Gros(F, c, 0.026f); }
                    break;
                }
                case MotifClous.Planches:
                {
                    // porte de planches nues : clous de cloutage alignés sur les barres arrière, rainures entre les planches
                    pas = 0.1f;
                    float haut = F.arc ? F.g.naissance - 0.1f : h - 0.25f;
                    foreach (var y in new[] { 0.2f, (0.2f + haut) / 2f, haut }) Ligne(F, new Vector2(-w / 2 + 0.06f, y), new Vector2(w / 2 - 0.06f, y), pas);
                    for (int i = -3; i <= 3; i++)
                    {
                        float x = i * w / 7f;
                        float hh = F.arc ? F.g.cy + Mathf.Sqrt(Mathf.Max(0, F.g.R * F.g.R - x * x)) - 0.04f : h - 0.04f;
                        g.Bloc(2, new Vector3(x, hh / 2, -Ep - 0.0005f), new Vector3(0.007f, hh, 0.002f), 0, Quaternion.identity);
                    }
                    break;
                }
            }
        }

        // ================================================================== ferrures (fer noir)
        public static void Ferrures(PorteSB d, Transform vantail)
        {
            var g = new GeoSB(2);
            float zf = -Ep - Mou;
            void Anneau(Vector3 p, float r)
            {
                g.Tour(0, new[] { new Vector2(r * 0.55f, 0), new Vector2(r * 0.5f, 0.008f), new Vector2(r * 0.35f, 0.012f), new Vector2(r * 0.28f, 0.022f), new Vector2(r * 0.12f, 0.03f), new Vector2(0, 0.032f) }, Matrix4x4.TRS(p, Quaternion.Euler(-90, 0, 0), Vector3.one), 16, false, false);
                g.Tore(0, r * 0.12f, r * 0.04f, Matrix4x4.TRS(p + new Vector3(0, -r * 0.08f, -0.032f), Quaternion.Euler(0, 90, 0), Vector3.one), 10, 5);
                g.Tore(0, r, r * 0.11f, Matrix4x4.TRS(p + new Vector3(0, -r - r * 0.1f, -0.036f), Quaternion.Euler(8, 0, 0), Vector3.one), 28, 6);
                g.Sphere(0, p + new Vector3(0, -r * 2.1f, -0.006f), new Vector3(r * 0.22f, r * 0.22f, r * 0.12f), 8); // contre-heurtoir
            }
            if (d.DeuxAnneaux) { Anneau(new Vector3(d.Largeur * 0.22f, 1.48f, zf), 0.075f); Anneau(new Vector3(-d.Largeur * 0.22f, 1.48f, zf), 0.075f); }
            else Anneau(new Vector3(d.Largeur * 0.24f, 1.45f, zf), 0.07f);
            if (d.HeurtoirMain)
            {
                // main (khamsa) stylisée au centre, au-dessus de la khoukha
                var p = new Vector3(0, 1.62f, zf - 0.01f);
                g.Bloc(0, p + new Vector3(0, -0.06f, -0.012f), new Vector3(0.06f, 0.075f, 0.016f), 0.006f, Quaternion.Euler(10, 0, 0));
                float[] fx = { -0.021f, -0.007f, 0.007f, 0.021f }; float[] fl = { 0.042f, 0.052f, 0.054f, 0.046f };
                for (int i = 0; i < 4; i++) g.Barre(0, p + new Vector3(fx[i], -0.1f, -0.016f), p + new Vector3(fx[i], -0.1f - fl[i], -0.022f), 0.0068f, 6);
                g.Barre(0, p + new Vector3(0.034f, -0.07f, -0.014f), p + new Vector3(0.05f, -0.1f, -0.02f), 0.007f, 6);
                g.Sphere(0, p + new Vector3(0, -0.17f, -0.026f), Vector3.one * 0.016f, 8);
                g.Tour(0, new[] { new Vector2(0.035f, 0), new Vector2(0.03f, 0.012f), new Vector2(0.015f, 0.02f), new Vector2(0, 0.022f) }, Matrix4x4.TRS(p, Quaternion.Euler(-90, 0, 0), Vector3.one), 12, false, false);
            }
            // serrure à moraillon et entrée de clé
            var lp = new Vector3(-d.Largeur * 0.3f, 1.05f, -Ep);
            g.Bloc(0, lp + new Vector3(0, 0, -0.006f), new Vector3(0.13f, 0.2f, 0.012f), 0.004f, Quaternion.identity);
            g.Bloc(0, lp + new Vector3(0, 0, -0.014f), new Vector3(0.09f, 0.15f, 0.006f), 0.003f, Quaternion.identity);
            g.Bloc(1, lp + new Vector3(0, 0.01f, -0.018f), new Vector3(0.014f, 0.04f, 0.004f), 0, Quaternion.identity);
            // poignée tombante
            g.Tore(0, 0.035f, 0.005f, Matrix4x4.TRS(new Vector3(-d.Largeur * 0.24f, 1.3f, zf - 0.02f), Quaternion.Euler(5, 0, 0), Vector3.one), 16, 5);
            var go = g.VersObjet("Ferrures", vantail, $"porte_{d.Id}_ferrures", new[] { M.Get("M_SB_FerNoir"), M.Get("M_SB_Fond") });
        }
    }
}

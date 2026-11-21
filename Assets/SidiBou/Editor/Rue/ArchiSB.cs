using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Architecture de Sidi Bou Saïd : murs épais chaulés aux arêtes adoucies, baies percées dans l'épaisseur
    /// (tableaux profonds), soubassements, bandeaux et acrotères arrondis, angles arrondis par les couches de chaux.
    /// Repère local de façade (comme la Médina) : nu du mur en z = avant, rue vers -Z, maçonnerie vers +Z, x le long de la façade.
    /// </summary>
    public static class ArchiSB
    {
        // ================================================================== géométrie d'un arc
        public struct GeoArc
        {
            public float r, R, cy, naissance, a0, a1;
            public static GeoArc De(float largeur, float naissance, float outre)
            {
                var g = new GeoArc { r = largeur * 0.5f, naissance = naissance };
                float e = Mathf.Clamp(outre, 0f, 0.6f);
                if (e < 0.001f) { g.R = g.r; g.cy = naissance; }
                else { g.R = g.r / Mathf.Cos(Mathf.Asin(e)); g.cy = naissance + Mathf.Sqrt(g.R * g.R - g.r * g.r); }
                g.a0 = Mathf.Atan2(naissance - g.cy, g.r); g.a1 = Mathf.PI - g.a0;
                return g;
            }
            public Vector2 En(float a, float rayon) => new Vector2(Mathf.Cos(a) * rayon, cy + Mathf.Sin(a) * rayon);
            public float Sommet => cy + R;
        }

        public struct Ouverture
        {
            public float cx, bas, largeur, naissance, outre, tableau; public bool arc;
            public float X0 => cx - largeur / 2; public float X1 => cx + largeur / 2;
            public float Haut => arc ? bas + GeoArc.De(largeur, naissance, outre).Sommet : bas + naissance;
            public static Ouverture Rect(float cx, float bas, float l, float h, float tableau = 0.3f) => new() { cx = cx, bas = bas, largeur = l, naissance = h, tableau = tableau };
            public static Ouverture Arc(float cx, float bas, float l, float naissance, float outre = 0f, float tableau = 0.3f) => new() { cx = cx, bas = bas, largeur = l, naissance = naissance, outre = outre, tableau = tableau, arc = true };
        }

        // ================================================================== mur percé
        /// <summary>Face avant, tableaux des baies, dessus et extrémités d'un mur en un seul maillage. Sous-maillage 0 = mur, 1 = tableaux.</summary>
        public static GameObject Mur(Transform parent, string cle, float L, float y0, float y1, float prof, float avant, List<Ouverture> ops, Material mur, Material tableau, bool collision = true, bool dessus = true, bool dos = false)
        {
            var g = new GeoSB(2);
            float xa = -L / 2, xb = L / 2;
            ops = ops.Where(o => o.X1 > xa && o.X0 < xb && o.Haut > y0 && o.bas < y1).ToList();
            Vector3 P(float x, float y, float z = 0) => new Vector3(x, y, avant + z);
            var xs = new List<float> { xa, xb };
            foreach (var o in ops) { xs.Add(Mathf.Clamp(o.X0, xa, xb)); xs.Add(Mathf.Clamp(o.X1, xa, xb)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float s0 = xs[i], s1 = xs[i + 1];
                if (s1 - s0 < 1e-4f) continue;
                var occ = ops.Where(o => o.X0 <= s0 + 1e-4f && o.X1 >= s1 - 1e-4f).Select(o => (o.bas, o.Haut)).OrderBy(v => v.bas).ToList();
                float y = y0;
                foreach (var (b, t) in occ)
                {
                    if (b > y + 1e-4f) g.Poly(0, new[] { P(s0, y), P(s1, y), P(s1, Mathf.Min(b, y1)), P(s0, Mathf.Min(b, y1)) }, Vector3.back);
                    y = Mathf.Max(y, t);
                }
                if (y < y1 - 1e-4f) g.Poly(0, new[] { P(s0, y), P(s1, y), P(s1, y1), P(s0, y1) }, Vector3.back);
            }
            foreach (var o in ops)
            {
                float sy = o.bas + o.naissance, r = o.tableau;
                if (o.arc)
                {
                    var ga = GeoArc.De(o.largeur, o.naissance, o.outre);
                    var arc = new List<Vector2>();
                    int seg = 24;
                    for (int k = 0; k <= seg; k++)
                    {
                        float a = Mathf.Lerp(ga.a1, ga.a0, k / (float)seg);
                        var p = ga.En(a, ga.R);
                        arc.Add(new Vector2(Mathf.Clamp(o.cx + p.x, o.X0, o.X1), o.bas + p.y));
                    }
                    float top = o.Haut; int apex = arc.Count / 2;
                    var gauche = new List<Vector3> { P(o.X0, sy) };
                    for (int k = 0; k <= apex; k++) gauche.Add(P(arc[k].x, arc[k].y));
                    gauche.Add(P(o.cx, top));
                    g.Eventail(0, P(o.X0, top), gauche, Vector3.back, false);
                    var droite = new List<Vector3> { P(o.cx, top) };
                    for (int k = apex; k < arc.Count; k++) droite.Add(P(arc[k].x, arc[k].y));
                    droite.Add(P(o.X1, sy));
                    g.Eventail(0, P(o.X1, top), droite, Vector3.back, false);
                    var c = new Vector2(o.cx, o.bas + ga.cy);
                    for (int k = 0; k < arc.Count - 1; k++)
                    {
                        Vector2 a = arc[k], b = arc[k + 1], mid = (a + b) * 0.5f;
                        g.Poly(1, new[] { P(a.x, a.y), P(b.x, b.y), P(b.x, b.y, r), P(a.x, a.y, r) }, (Vector3)(c - mid));
                    }
                }
                else g.Poly(1, new[] { P(o.X0, sy), P(o.X1, sy), P(o.X1, sy, r), P(o.X0, sy, r) }, Vector3.down);
                g.Poly(1, new[] { P(o.X0, o.bas), P(o.X0, sy), P(o.X0, sy, r), P(o.X0, o.bas, r) }, Vector3.right);
                g.Poly(1, new[] { P(o.X1, o.bas), P(o.X1, sy), P(o.X1, sy, r), P(o.X1, o.bas, r) }, Vector3.left);
                if (o.bas > y0 + 1e-3f && o.bas > 0.05f) g.Poly(1, new[] { P(o.X0, o.bas), P(o.X1, o.bas), P(o.X1, o.bas, r), P(o.X0, o.bas, r) }, Vector3.up);
            }
            if (dessus) g.Poly(0, new[] { P(xa, y1), P(xb, y1), P(xb, y1, prof), P(xa, y1, prof) }, Vector3.up);
            g.Poly(0, new[] { P(xa, y0), P(xa, y1), P(xa, y1, prof), P(xa, y0, prof) }, Vector3.left);
            g.Poly(0, new[] { P(xb, y0), P(xb, y1), P(xb, y1, prof), P(xb, y0, prof) }, Vector3.right);
            if (dos) g.Poly(0, new[] { P(xa, y0, prof), P(xb, y0, prof), P(xb, y1, prof), P(xa, y1, prof) }, Vector3.forward);
            var go = g.VersObjet("Mur", parent, cle, new[] { mur, tableau });
            if (collision)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, (y0 + y1) / 2, avant + prof / 2); bc.size = new Vector3(L, y1 - y0, prof);
            }
            return go;
        }

        // ================================================================== modénature de chaux
        /// <summary>Boudin horizontal (demi-cylindre aplati) le long de x : bandeaux, acrotères, appuis arrondis.</summary>
        public static void Boudin(GeoSB g, int sub, float x0, float x1, float y, float z, float rayon, float saillie, float hauteur, bool bouts = true, int seg = 8)
        {
            // demi-section : de bas (y - h/2, z) à haut (y + h/2, z) en passant par l'avant (y, z - saillie)
            for (int i = 0; i < seg; i++)
            {
                float a0 = -Mathf.PI / 2 + Mathf.PI * i / seg, a1 = -Mathf.PI / 2 + Mathf.PI * (i + 1) / seg;
                Vector3 S(float a) => new Vector3(0, y + Mathf.Sin(a) * hauteur * 0.5f, z - Mathf.Cos(a) * saillie);
                Vector3 N(float a) => new Vector3(0, Mathf.Sin(a) / (hauteur * 0.5f), -Mathf.Cos(a) / saillie);
                Vector3 p0 = S(a0), p1 = S(a1);
                g.QuadLisse(sub, new Vector3(x0, p0.y, p0.z), new Vector3(x1, p0.y, p0.z), new Vector3(x1, p1.y, p1.z), new Vector3(x0, p1.y, p1.z), N(a0), N(a0), N(a1), N(a1));
            }
            if (!bouts) return;
            foreach (var (x, sx) in new[] { (x0, -1f), (x1, 1f) })
            {
                var anneau = new List<Vector3>();
                for (int i = 0; i <= seg; i++) { float a = -Mathf.PI / 2 + Mathf.PI * i / seg; anneau.Add(new Vector3(x, y + Mathf.Sin(a) * hauteur * 0.5f, z - Mathf.Cos(a) * saillie)); }
                g.Eventail(sub, new Vector3(x, y, z), anneau, new Vector3(sx, 0, 0), false);
            }
        }

        /// <summary>Acrotère arrondi : dessus du parapet en demi-rond (chaux épaisse), sur toute la profondeur visible.</summary>
        public static void Acrotere(GeoSB g, int sub, float x0, float x1, float y, float zAvant, float epaisseur, int seg = 8)
        {
            float r = epaisseur * 0.5f, zc = zAvant + r;
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
                Vector3 S(float a) => new Vector3(0, y + Mathf.Sin(a) * r * 0.7f, zc - Mathf.Cos(a) * r);
                Vector3 N(float a) => new Vector3(0, Mathf.Sin(a), -Mathf.Cos(a));
                Vector3 p0 = S(a0), p1 = S(a1);
                g.QuadLisse(sub, new Vector3(x0, p0.y, p0.z), new Vector3(x1, p0.y, p0.z), new Vector3(x1, p1.y, p1.z), new Vector3(x0, p1.y, p1.z), N(a0), N(a0), N(a1), N(a1));
            }
            foreach (var (x, sx) in new[] { (x0, -1f), (x1, 1f) })
            {
                var anneau = new List<Vector3>();
                for (int i = 0; i <= seg; i++) { float a = Mathf.PI * i / seg; anneau.Add(new Vector3(x, y + Mathf.Sin(a) * r * 0.7f, zc - Mathf.Cos(a) * r)); }
                g.Eventail(sub, new Vector3(x, y, zc), anneau, new Vector3(sx, 0, 0), false);
            }
        }

        /// <summary>
        /// Arête verticale adoucie à l'extrémité d'une façade : les couches de chaux successives arrondissent les angles.
        /// Un boudin vertical centré sur l'arête (les trois quarts visibles) masque l'arête vive du mur.
        /// </summary>
        public static void AngleArrondi(GeoSB g, int sub, float x, float y0, float y1, float avant, float rayon, int seg = 12)
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = Mathf.PI * 2 * i / seg, a1 = Mathf.PI * 2 * (i + 1) / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 c0 = new Vector3(x, y0, avant), c1 = new Vector3(x, y1, avant);
                g.QuadLisse(sub, c0 + d0 * rayon, c0 + d1 * rayon, c1 + d1 * rayon, c1 + d0 * rayon, d0, d1, d1, d0);
            }
        }

        /// <summary>Soubassement : surépaisseur de chaux en pied de mur (40 à 55 cm), arête supérieure arrondie. Saute les portes.</summary>
        public static void Soubassement(GeoSB g, int sub, float L, float avant, List<Ouverture> ops, float h = 0.48f, float saillie = 0.035f)
        {
            var xs = new List<(float, float)>();
            float x = -L / 2;
            foreach (var o in ops.Where(o => o.bas < 0.3f).OrderBy(o => o.X0))
            {
                if (o.X0 - 0.05f > x + 0.05f) xs.Add((x, o.X0 - 0.05f));
                x = Mathf.Max(x, o.X1 + 0.05f);
            }
            if (x < L / 2 - 0.05f) xs.Add((x, L / 2));
            foreach (var (a, b) in xs)
            {
                g.Poly(sub, new[] { new Vector3(a, 0, avant - saillie), new Vector3(b, 0, avant - saillie), new Vector3(b, h - saillie, avant - saillie), new Vector3(a, h - saillie, avant - saillie) }, Vector3.back);
                // arrondi supérieur (quart de rond) qui rejoint le nu du mur
                int seg = 4;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = Mathf.PI / 2 * i / seg, a1 = Mathf.PI / 2 * (i + 1) / seg;
                    Vector3 S(float t) => new Vector3(0, h - saillie + Mathf.Sin(t) * saillie, avant - Mathf.Cos(t) * saillie);
                    Vector3 N(float t) => new Vector3(0, Mathf.Sin(t), -Mathf.Cos(t));
                    var p0 = S(a0); var p1 = S(a1);
                    g.QuadLisse(sub, new Vector3(a, p0.y, p0.z), new Vector3(b, p0.y, p0.z), new Vector3(b, p1.y, p1.z), new Vector3(a, p1.y, p1.z), N(a0), N(a0), N(a1), N(a1));
                }
                foreach (var (xx, sx) in new[] { (a, -1f), (b, 1f) })
                    g.Poly(sub, new[] { new Vector3(xx, 0, avant - saillie), new Vector3(xx, 0, avant), new Vector3(xx, h, avant), new Vector3(xx, h - saillie, avant - saillie) }, new Vector3(sx, 0, 0));
            }
        }

        /// <summary>Encadrement de chaux en relief autour d'une baie (bande de 10 à 14 cm, légère saillie).</summary>
        public static void EncadrementChaux(GeoSB g, int sub, Ouverture o, float bande, float saillie, bool appui)
        {
            float z0 = -saillie, z1 = 0.005f;
            if (o.arc)
            {
                var ga = GeoArc.De(o.largeur, o.naissance, o.outre);
                int seg = 18;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = Mathf.Lerp(ga.a1, ga.a0, i / (float)seg), a1 = Mathf.Lerp(ga.a1, ga.a0, (i + 1) / (float)seg);
                    var q = new List<Vector2> { ga.En(a0, ga.R) , ga.En(a1, ga.R), ga.En(a1, ga.R + bande), ga.En(a0, ga.R + bande) };
                    for (int k = 0; k < 4; k++) q[k] += new Vector2(o.cx, o.bas);
                    g.Prisme(sub, q, z0, z1, Matrix4x4.identity);
                }
            }
            else g.Bloc(sub, new Vector3(o.cx, o.bas + o.naissance + bande / 2, (z0 + z1) / 2), new Vector3(o.largeur + bande * 2, bande, z1 - z0), 0.015f, Quaternion.identity);
            float hJ = o.naissance - (appui ? 0f : 0f);
            foreach (var sx in new[] { -1f, 1f })
                g.Bloc(sub, new Vector3(o.cx + sx * (o.largeur / 2 + bande / 2), o.bas + hJ / 2, (z0 + z1) / 2), new Vector3(bande, hJ, z1 - z0), 0.015f, Quaternion.identity);
        }

        // ================================================================== fenêtres
        public enum TypeFenetre { Grille, Volets, Petite, Lucarne }

        public static Ouverture OuvertureFenetre(TypeFenetre t, float cx, float bas) => t switch
        {
            TypeFenetre.Grille => Ouverture.Rect(cx, bas, 0.82f, 1.12f, 0.34f),
            TypeFenetre.Volets => Ouverture.Arc(cx, bas, 0.72f, 0.92f, 0f, 0.3f),
            TypeFenetre.Petite => Ouverture.Rect(cx, bas, 0.42f, 0.52f, 0.28f),
            _ => Ouverture.Arc(cx, bas, 0.36f, 0.34f, 0.1f, 0.26f),
        };

        /// <summary>Fenêtre complète posée dans sa baie (pivot = bas de la baie, au nu du mur).</summary>
        public static GameObject Fenetre(Transform parent, TypeFenetre t, string cle, string peinture = "M_SB_BleuVolet")
        {
            var root = new GameObject($"Fenetre_{t}").transform; root.SetParent(parent, false);
            var o = OuvertureFenetre(t, 0, 0);
            float w = o.largeur, h = o.naissance, r = o.tableau, top = o.Haut;
            // ---- encadrement et appui
            var cadre = new GeoSB(2);
            EncadrementChaux(cadre, 0, o, t == TypeFenetre.Petite ? 0.08f : 0.12f, 0.03f, true);
            // appui de pierre saillant, arête avant arrondie
            float la = w + (t == TypeFenetre.Petite ? 0.2f : 0.34f);
            cadre.Bloc(1, new Vector3(0, -0.035f, -0.05f), new Vector3(la, 0.07f, 0.16f), 0.02f, Quaternion.identity);
            cadre.VersObjet("Encadrement", root, $"{cle}_cadre", new[] { M.Get("M_SB_ChauxChaude"), M.Get("M_SB_PierreTaille") });

            // ---- fond (vitrage sombre derrière la menuiserie) et menuiserie dans le tableau
            var inner = new GeoSB(4); // 0 fond, 1 bois peint, 2 fer, 3 vitre
            var contour = o.arc ? GeoSB.ContourArc(w, h, o.outre, 20) : new List<Vector2> { new(-w / 2, 0), new(w / 2, 0), new(w / 2, h), new(-w / 2, h) };
            inner.Prisme(0, contour, r - 0.01f, r, Matrix4x4.identity, true, false, false, new Vector2(0, Mathf.Min(h, top) * 0.5f));
            // dormant (cadre de bois) au fond du tableau
            float ep = 0.05f, zc = r - 0.06f;
            inner.Bloc(1, new Vector3(-w / 2 + ep / 2, h / 2, zc), new Vector3(ep, h, 0.06f), 0.006f, Quaternion.identity);
            inner.Bloc(1, new Vector3(w / 2 - ep / 2, h / 2, zc), new Vector3(ep, h, 0.06f), 0.006f, Quaternion.identity);
            inner.Bloc(1, new Vector3(0, ep / 2, zc), new Vector3(w, ep, 0.06f), 0.006f, Quaternion.identity);
            if (!o.arc) inner.Bloc(1, new Vector3(0, h - ep / 2, zc), new Vector3(w, ep, 0.06f), 0.006f, Quaternion.identity);
            if (t != TypeFenetre.Lucarne)
            {
                // croisillons du châssis vitré
                inner.Bloc(1, new Vector3(0, h / 2, zc + 0.01f), new Vector3(0.035f, h, 0.04f), 0.004f, Quaternion.identity);
                for (int k = 1; k < 3; k++) inner.Bloc(1, new Vector3(0, h * k / 3f, zc + 0.01f), new Vector3(w, 0.03f, 0.04f), 0.004f, Quaternion.identity);
                inner.Prisme(3, contour, zc + 0.02f, zc + 0.025f, Matrix4x4.identity, true, false, false, new Vector2(0, h * 0.5f));
            }
            switch (t)
            {
                case TypeFenetre.Grille:
                {
                    // volets intérieurs entrouverts, rabattus contre les tableaux
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        var rot = Quaternion.Euler(0, sx * -62f, 0);
                        Vector3 pivot = new Vector3(sx * (w / 2 - 0.03f), 0, r - 0.1f);
                        float lv = w / 2 - 0.04f;
                        Vector3 c = pivot + rot * new Vector3(-sx * lv / 2, h / 2, 0);
                        inner.Bloc(1, c, new Vector3(lv, h - 0.06f, 0.03f), 0.006f, rot);
                        // persiennes
                        for (float y = 0.12f; y < h - 0.1f; y += 0.075f)
                            inner.Bloc(1, pivot + rot * new Vector3(-sx * lv / 2, y, -0.02f), new Vector3(lv - 0.08f, 0.018f, 0.012f), 0.002f, rot * Quaternion.Euler(-30, 0, 0));
                    }
                    GrilleBombee(inner, 2, w, h);
                    break;
                }
                case TypeFenetre.Volets:
                {
                    // volets à persiennes ouverts, plaqués contre la façade de part et d'autre
                    foreach (var sx in new[] { -1f, 1f })
                    {
                        float sw = w / 2 + 0.02f;
                        float xc = sx * (w / 2 + 0.14f + sw / 2);
                        // demi-volet : rectangle dont le haut reprend la courbe de l'arc (côté baie plus haut que côté extérieur)
                        var ga = GeoArc.De(w, h, o.outre);
                        var demi = new List<Vector2> { new(-sw / 2, 0), new(sw / 2, 0) };
                        int seg = 8;
                        for (int i = 0; i <= seg; i++)
                        {
                            float xx = Mathf.Lerp(sw / 2, -sw / 2, i / (float)seg);
                            // abscisse équivalente dans la baie (le volet ouvert est le reflet du volet fermé)
                            float xb = Mathf.Clamp(sx > 0 ? (sw / 2 - xx) : (xx + sw / 2), 0, ga.R - 0.001f);
                            demi.Add(new Vector2(xx, ga.cy + Mathf.Sqrt(ga.R * ga.R - xb * xb) - 0.02f));
                        }
                        inner.Prisme(1, demi, -0.07f, -0.035f, Matrix4x4.Translate(new Vector3(xc, 0, 0)), true, false, true);
                        for (float y = 0.1f; y < h - 0.05f; y += 0.07f)
                            inner.Bloc(1, new Vector3(xc, y, -0.08f), new Vector3(sw - 0.09f, 0.02f, 0.012f), 0.002f, Quaternion.Euler(-28, 0, 0));
                        inner.Bloc(1, new Vector3(xc, h * 0.5f, -0.075f), new Vector3(sw - 0.06f, 0.05f, 0.015f), 0.003f, Quaternion.identity);
                        // arrêt de volet en fer (petite main forgée)
                        inner.Barre(2, new Vector3(xc + sx * (sw / 2 - 0.03f), 0.55f, 0f), new Vector3(xc + sx * (sw / 2 - 0.03f), 0.55f, -0.09f), 0.008f);
                    }
                    // petite grille droite dans la baie
                    for (int i = 0; i < 5; i++) { float x = Mathf.Lerp(-w / 2 + 0.1f, w / 2 - 0.1f, i / 4f); inner.Barre(2, new Vector3(x, 0.02f, 0.06f), new Vector3(x, h, 0.06f), 0.009f); }
                    inner.Barre(2, new Vector3(-w / 2, h * 0.5f, 0.06f), new Vector3(w / 2, h * 0.5f, 0.06f), 0.009f);
                    break;
                }
                case TypeFenetre.Petite:
                {
                    // claustra de bois peint (grille de lattes) affleurant le tableau
                    for (float x = -w / 2 + 0.06f; x < w / 2 - 0.03f; x += 0.06f)
                        inner.Bloc(1, new Vector3(x, h / 2, 0.08f), new Vector3(0.016f, h, 0.02f), 0.003f, Quaternion.identity);
                    for (float y = 0.06f; y < h - 0.03f; y += 0.06f)
                        inner.Bloc(1, new Vector3(0, y, 0.085f), new Vector3(w, 0.016f, 0.02f), 0.003f, Quaternion.identity);
                    break;
                }
                case TypeFenetre.Lucarne:
                {
                    for (int i = 0; i < 3; i++) { float x = Mathf.Lerp(-w / 2 + 0.09f, w / 2 - 0.09f, i / 2f); inner.Barre(2, new Vector3(x, 0, 0.05f), new Vector3(x, h + 0.08f, 0.05f), 0.008f); }
                    break;
                }
            }
            inner.VersObjet("Menuiserie", root, $"{cle}_menuiserie", new[] { M.Get("M_SB_Fond"), M.Get(peinture), M.Get("M_SB_FerBleu"), M.Get("M_SB_Vitre") });
            return root.gameObject;
        }

        /// <summary>Grille en fer forgé bombée vers la rue (le ventre classique des grilles tunisoises), volutes en couronnement.</summary>
        public static void GrilleBombee(GeoSB g, int sub, float w, float h, float ventre = 0.16f)
        {
            float z0 = -0.03f;
            float Bombe(float y) { float t = Mathf.Clamp01(y / h); return z0 - ventre * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.85f)); }
            int nv = Mathf.Max(5, Mathf.RoundToInt(w / 0.11f));
            for (int i = 0; i < nv; i++)
            {
                float x = Mathf.Lerp(-w / 2 + 0.06f, w / 2 - 0.06f, i / (float)(nv - 1));
                var pts = new List<Vector3>();
                for (int k = 0; k <= 10; k++) { float y = -0.02f + (h + 0.06f) * k / 10f; pts.Add(new Vector3(x, y, Bombe(y))); }
                g.Tige(sub, pts, 0.011f, 6);
            }
            // traverses qui suivent le ventre
            foreach (var y in new[] { h * 0.06f, h * 0.38f, h * 0.68f, h * 0.94f })
            {
                float z = Bombe(y);
                g.Barre(sub, new Vector3(-w / 2 - 0.02f, y, z), new Vector3(w / 2 + 0.02f, y, z), 0.012f, 6);
                foreach (var sx in new[] { -1f, 1f })   // pattes de scellement dans le tableau
                    g.Barre(sub, new Vector3(sx * (w / 2 + 0.02f), y, z), new Vector3(sx * (w / 2 + 0.02f), y, 0.04f), 0.01f, 5);
            }
            // volutes (S affrontés) dans la frise haute
            float yv = h * 0.81f;
            for (int i = 0; i < nv - 1; i++)
            {
                float xa = Mathf.Lerp(-w / 2 + 0.06f, w / 2 - 0.06f, i / (float)(nv - 1)), xb = Mathf.Lerp(-w / 2 + 0.06f, w / 2 - 0.06f, (i + 1) / (float)(nv - 1));
                float rr = (xb - xa) * 0.45f;
                g.Tore(sub, rr, 0.007f, Matrix4x4.TRS(new Vector3((xa + xb) / 2, yv, Bombe(yv)), Quaternion.identity, Vector3.one), 14, 5);
            }
            // pointes en fer de lance au sommet
            for (int i = 0; i < nv; i++)
            {
                float x = Mathf.Lerp(-w / 2 + 0.06f, w / 2 - 0.06f, i / (float)(nv - 1));
                g.Sphere(sub, new Vector3(x, h * 0.38f, Bombe(h * 0.38f)), Vector3.one * 0.02f, 6);
            }
        }

        // ================================================================== moucharabieh bleu en encorbellement
        /// <summary>
        /// Moucharabieh (fenêtre en saillie fermée de claustras de bois), emblème des façades de Sidi Bou Saïd :
        /// plancher sur consoles chantournées, panneaux bas pleins, claustras en treillis, corniche et toit bombé.
        /// Pivot = milieu du bas de la baie qu'il couvre, au nu du mur.
        /// </summary>
        public static GameObject Moucharabieh(Transform parent, string cle, float largeur = 1.5f, float hauteur = 1.55f, float saillie = 0.58f, string peinture = "M_SB_BleuVolet")
        {
            var root = new GameObject("Moucharabieh").transform; root.SetParent(parent, false);
            var g = new GeoSB(3); // 0 bois peint, 1 fond sombre, 2 chaux (toit)
            float L = largeur, H = hauteur, S = saillie, zf = -S;
            // consoles chantournées (trois), profil en quart de cercle
            foreach (var x in new[] { -L / 2 + 0.1f, 0f, L / 2 - 0.1f })
            {
                int seg = 8;
                // console en quart de rond entre le mur et le dessous du plancher
                // console chantournée : large sous le plancher, profil concave qui rejoint le mur 38 cm plus bas
                float d = S * 0.82f, hc = 0.38f;
                var contour = new List<Vector2> { new(0, -hc), new(0, 0), new(-d, 0), new(-d, -0.05f) };
                for (int i = 1; i < seg; i++) { float a = Mathf.PI / 2 * i / seg; contour.Add(new Vector2(-d + d * Mathf.Sin(a), -hc + (hc - 0.05f) * Mathf.Cos(a))); } // arc concave centré sous le nez
                var m = Matrix4x4.TRS(new Vector3(x + 0.025f, 0, 0), Quaternion.Euler(0, -90, 0), Vector3.one);
                g.Prisme(0, contour, 0, 0.05f, m, true, true, true, new Vector2(-0.03f, -0.03f));
                g.Bloc(0, new Vector3(x, -hc - 0.02f, -0.03f), new Vector3(0.08f, 0.05f, 0.06f), 0.01f, Quaternion.identity);
            }
            // plancher et moulure basse
            g.Bloc(0, new Vector3(0, 0.03f, zf / 2), new Vector3(L + 0.08f, 0.06f, S + 0.02f), 0.012f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, 0.075f, zf - 0.005f), new Vector3(L + 0.04f, 0.04f, 0.04f), 0.01f, Quaternion.identity);
            // montants d'angle
            foreach (var sx in new[] { -1f, 1f })
            {
                g.Bloc(0, new Vector3(sx * (L / 2 - 0.03f), H / 2, zf + 0.03f), new Vector3(0.06f, H, 0.06f), 0.01f, Quaternion.identity);
                g.Bloc(0, new Vector3(sx * (L / 2 - 0.03f), H / 2, -0.03f), new Vector3(0.06f, H, 0.06f), 0.01f, Quaternion.identity);
            }
            // panneau bas plein (face) avec cadre mouluré
            float hb = 0.42f;
            g.Bloc(0, new Vector3(0, 0.06f + hb / 2, zf + 0.015f), new Vector3(L - 0.06f, hb, 0.03f), 0.006f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, 0.06f + hb / 2, zf + 0.0f), new Vector3(L - 0.24f, hb - 0.12f, 0.02f), 0.01f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f })
                g.Bloc(0, new Vector3(sx * (L / 2 - 0.015f), 0.06f + hb / 2, zf / 2), new Vector3(0.03f, hb, -zf - 0.06f), 0.006f, Quaternion.identity);
            // traverse d'appui
            g.Bloc(0, new Vector3(0, 0.06f + hb + 0.025f, zf + 0.02f), new Vector3(L, 0.05f, 0.07f), 0.01f, Quaternion.identity);
            // claustras en treillis (face et côtés)
            float yb = 0.06f + hb + 0.05f, yt = H - 0.12f, pas = 0.065f;
            void Treillis(Vector3 o, Vector3 axeX, float lx, float zDecal)
            {
                for (float u = pas * 0.5f; u < lx; u += pas)
                    g.Bloc(0, o + axeX * (u - lx / 2) + new Vector3(0, (yb + yt) / 2, 0), new Vector3(Mathf.Abs(axeX.x) > 0.5f ? 0.018f : 0.022f, yt - yb, Mathf.Abs(axeX.x) > 0.5f ? 0.022f : 0.018f), 0.003f, Quaternion.identity);
                for (float y = yb + pas * 0.5f; y < yt; y += pas)
                    g.Bloc(0, o + new Vector3(0, y, 0) + axeX * 0f + new Vector3(0, 0, zDecal), new Vector3(Mathf.Abs(axeX.x) > 0.5f ? lx : 0.02f, 0.016f, Mathf.Abs(axeX.x) > 0.5f ? 0.02f : lx), 0.003f, Quaternion.identity);
            }
            Treillis(new Vector3(0, 0, zf + 0.025f), Vector3.right, L - 0.1f, -0.005f);
            foreach (var sx in new[] { -1f, 1f }) Treillis(new Vector3(sx * (L / 2 - 0.02f), 0, zf / 2), Vector3.forward, S - 0.1f, 0);
            // fond sombre (intérieur) derrière le treillis
            g.Poly(1, new[] { new Vector3(-L / 2 + 0.06f, yb, zf + 0.1f), new Vector3(L / 2 - 0.06f, yb, zf + 0.1f), new Vector3(L / 2 - 0.06f, yt, zf + 0.1f), new Vector3(-L / 2 + 0.06f, yt, zf + 0.1f) }, Vector3.back);
            foreach (var sx in new[] { -1f, 1f })
                g.Poly(1, new[] { new Vector3(sx * (L / 2 - 0.1f), yb, zf + 0.1f), new Vector3(sx * (L / 2 - 0.1f), yb, -0.02f), new Vector3(sx * (L / 2 - 0.1f), yt, -0.02f), new Vector3(sx * (L / 2 - 0.1f), yt, zf + 0.1f) }, new Vector3(-sx, 0, 0));
            // linteau, corniche moulurée à deux ressauts
            g.Bloc(0, new Vector3(0, H - 0.06f, zf / 2), new Vector3(L, 0.12f, S), 0.01f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, H + 0.02f, zf / 2 - 0.02f), new Vector3(L + 0.1f, 0.05f, S + 0.06f), 0.012f, Quaternion.identity);
            g.Bloc(0, new Vector3(0, H + 0.07f, zf / 2 - 0.035f), new Vector3(L + 0.18f, 0.05f, S + 0.1f), 0.014f, Quaternion.identity);
            // toit bombé chaulé (quart de berceau)
            int segT = 8; float rT = S + 0.05f, y0 = H + 0.095f;
            for (int i = 0; i < segT; i++)
            {
                float a0 = Mathf.PI / 2 * i / segT, a1 = Mathf.PI / 2 * (i + 1) / segT;
                Vector3 P(float a, float x) => new Vector3(x, y0 + Mathf.Sin(a) * rT * 0.55f, -Mathf.Cos(a) * rT);
                Vector3 N(float a) => new Vector3(0, Mathf.Sin(a) / 0.55f, -Mathf.Cos(a));
                float xl = -(L + 0.16f) / 2, xr = (L + 0.16f) / 2;
                g.QuadLisse(2, P(a0, xl), P(a0, xr), P(a1, xr), P(a1, xl), N(a0), N(a0), N(a1), N(a1));
            }
            foreach (var sx in new[] { -1f, 1f })
            {
                var anneau = new List<Vector3>();
                for (int i = 0; i <= segT; i++) { float a = Mathf.PI / 2 * i / segT; anneau.Add(new Vector3(sx * (L + 0.16f) / 2, y0 + Mathf.Sin(a) * rT * 0.55f, -Mathf.Cos(a) * rT)); }
                g.Eventail(2, new Vector3(sx * (L + 0.16f) / 2, y0, 0), anneau, new Vector3(sx, 0, 0), false);
            }
            g.VersObjet("Moucharabieh", root, cle, new[] { M.Get(peinture), M.Get("M_SB_Fond"), M.Get("M_SB_ChauxBleutee") });
            return root.gameObject;
        }

        // ================================================================== balcon de fer forgé
        /// <summary>Petit balcon : dalle de pierre sur deux consoles, garde-corps bleu à barreaux bombés et volutes. Pivot = nu du mur, niveau de la dalle.</summary>
        public static GameObject Balcon(Transform parent, string cle, float largeur = 1.3f, float saillie = 0.45f)
        {
            var root = new GameObject("Balcon").transform; root.SetParent(parent, false);
            var g = new GeoSB(3); // pierre, fer, chaux
            g.Bloc(0, new Vector3(0, -0.05f, -saillie / 2), new Vector3(largeur + 0.1f, 0.1f, saillie), 0.02f, Quaternion.identity);
            foreach (var sx in new[] { -1f, 1f })
            {
                var c = new List<Vector2> { new(0, 0), new(0, -0.32f) };
                for (int i = 1; i <= 6; i++) { float a = Mathf.PI / 2 * i / 6; c.Add(new Vector2(-(saillie - 0.06f) * Mathf.Sin(a), -0.32f * Mathf.Cos(a))); }
                g.Prisme(2, c, 0, 0.08f, Matrix4x4.TRS(new Vector3(sx * (largeur / 2 - 0.12f) + 0.04f, -0.1f, 0), Quaternion.Euler(0, -90, 0), Vector3.one), true, true, true, new Vector2(-0.1f, -0.1f));
            }
            float hg = 0.92f, z = -saillie + 0.04f;
            // main courante et lisse basse
            g.Barre(1, new Vector3(-largeur / 2, hg, z), new Vector3(largeur / 2, hg, z), 0.016f);
            g.Barre(1, new Vector3(-largeur / 2, 0.06f, z), new Vector3(largeur / 2, 0.06f, z), 0.012f);
            foreach (var sx in new[] { -1f, 1f })
            {
                g.Barre(1, new Vector3(sx * largeur / 2, hg, z), new Vector3(sx * largeur / 2, hg, -0.02f), 0.016f);
                g.Barre(1, new Vector3(sx * largeur / 2, 0.06f, z), new Vector3(sx * largeur / 2, 0.06f, -0.02f), 0.012f);
                for (float zz = z; zz < -0.05f; zz += 0.11f) g.Barre(1, new Vector3(sx * largeur / 2, 0.06f, zz), new Vector3(sx * largeur / 2, hg, zz), 0.01f);
            }
            int n = Mathf.RoundToInt(largeur / 0.1f);
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(-largeur / 2, largeur / 2, i / (float)n);
                var pts = new List<Vector3>();
                for (int k = 0; k <= 8; k++) { float y = 0.06f + (hg - 0.06f) * k / 8f; pts.Add(new Vector3(x, y, z - 0.05f * Mathf.Sin(Mathf.PI * k / 8f))); }
                g.Tige(1, pts, 0.008f, 5);
            }
            for (int i = 0; i < n; i += 2)
            {
                float x = Mathf.Lerp(-largeur / 2, largeur / 2, (i + 1f) / n);
                g.Tore(1, 0.045f, 0.006f, Matrix4x4.TRS(new Vector3(x, hg - 0.12f, z - 0.02f), Quaternion.identity, Vector3.one), 12, 4);
                g.Tore(1, 0.045f, 0.006f, Matrix4x4.TRS(new Vector3(x, 0.18f, z - 0.02f), Quaternion.identity, Vector3.one), 12, 4);
            }
            g.VersObjet("Balcon", root, cle, new[] { M.Get("M_SB_PierreTaille"), M.Get("M_SB_FerBleu"), M.Get("M_SB_Chaux") });
            var bc = root.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.45f, -saillie / 2); bc.size = new Vector3(largeur, 1f, saillie);
            return root.gameObject;
        }
    }
}

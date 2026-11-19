using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Génère les motifs de clous (msamer) des portes tunisiennes en DoorPatternData : chaque motif est un tracé
    /// (arcs, segments) échantillonné à pas régulier, comme un artisan aligne ses clous.
    /// Les assets existants sont conservés (textes éditables) ; seules les positions vides sont recalculées.
    /// </summary>
    public static class DoorPatternLibrary
    {
        public const string Folder = "Assets/_Project/ScriptableObjects/DoorPatterns";
        const float Spacing = 0.052f; // pas entre deux clous (m)

        public static DoorPatternData Get(DoorMotif motif)
        {
            MedinaAssetUtil.EnsureFolder(Folder);
            string file = $"DP_{motif}";
            string path = $"{Folder}/{file}.asset";
            var p = AssetDatabase.LoadAssetAtPath<DoorPatternData>(path);
            bool isNew = p == null;
            if (isNew) { p = ScriptableObject.CreateInstance<DoorPatternData>(); Fill(p, motif); AssetDatabase.CreateAsset(p, path); }
            if (p.studs.Count == 0) { p.studs = Studs(motif); EditorUtility.SetDirty(p); }
            return p;
        }

        static void Fill(DoorPatternData p, DoorMotif m)
        {
            p.motif = m; p.id = "door.pattern." + m.ToString().ToLowerInvariant();
            switch (m)
            {
                case DoorMotif.Croissant:
                    p.nameFr = "Le croissant"; p.nameAr = "الهلال"; p.placeOnDoor = new Vector2(0f, 2.35f);
                    p.meaning = "Le croissant de lune est l'un des motifs que l'on retrouve le plus souvent dessinés en clous sur les portes de Tunisie.";
                    break;
                case DoorMotif.Etoile:
                    p.nameFr = "L'étoile à huit branches"; p.nameAr = "النجمة الثمانية"; p.placeOnDoor = new Vector2(0f, 1.7f);
                    p.meaning = "Deux carrés croisés forment une étoile à huit branches, motif géométrique répandu dans l'art de l'Islam, des céramiques aux portes.";
                    break;
                case DoorMotif.Cypres:
                    p.nameFr = "Le cyprès"; p.nameAr = "السروة"; p.placeOnDoor = new Vector2(-0.42f, 1.05f);
                    p.meaning = "Silhouette élancée en forme de flamme, le cyprès est un motif végétal stylisé du décor tunisien.";
                    break;
                case DoorMotif.Poisson:
                    p.nameFr = "Le poisson"; p.nameAr = "الحوتة"; p.placeOnDoor = new Vector2(0.42f, 1.05f);
                    p.meaning = "En Tunisie, le poisson (el hout) est un symbole populaire de chance et de protection. Il annonce aussi la mer, vers laquelle s'ouvre Bab el Bhar.";
                    break;
                case DoorMotif.Khamsa:
                    p.nameFr = "La khamsa"; p.nameAr = "الخمسة"; p.placeOnDoor = new Vector2(0f, 0.55f);
                    p.meaning = "La main à cinq doigts, symbole populaire de protection dans tout le Maghreb.";
                    break;
                default:
                    p.nameFr = m.ToString(); break;
            }
        }

        // =================================================================== tracés
        public static List<Vector2> Studs(DoorMotif m)
        {
            var pts = new List<Vector2>();
            switch (m)
            {
                case DoorMotif.Croissant:
                    // arc extérieur (grand cercle) et arc intérieur (cercle décalé), qui se rejoignent aux pointes
                    Arc(pts, Vector2.zero, 0.22f, 52f, 308f);
                    Arc(pts, new Vector2(0.095f, 0f), 0.172f, 290f, 70f, true);
                    break;
                case DoorMotif.Etoile:
                    Polygon(pts, Square(0.17f, 0f));
                    Polygon(pts, Square(0.17f, 45f));
                    pts.Add(Vector2.zero);
                    break;
                case DoorMotif.Cypres:
                {
                    // flamme : deux courbes symétriques du pied à la pointe, puis le tronc
                    var left = new List<Vector2>(); var right = new List<Vector2>();
                    for (int i = 0; i <= 40; i++)
                    {
                        float t = i / 40f, y = -0.2f + t * 0.56f;
                        float w = 0.11f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.62f)) * (1f - t * 0.15f);
                        left.Add(new Vector2(-w, y)); right.Add(new Vector2(w, y));
                    }
                    right.Reverse();
                    left.AddRange(right);
                    Path(pts, left);
                    for (int i = 1; i <= 3; i++) pts.Add(new Vector2(0, -0.2f - i * Spacing));
                    break;
                }
                case DoorMotif.Poisson:
                {
                    // corps en amande (deux arcs), queue en V, un œil
                    Arc(pts, new Vector2(0f, -0.16f), 0.25f, 40f, 140f);
                    Arc(pts, new Vector2(0f, 0.16f), 0.25f, 220f, 320f);
                    Path(pts, new List<Vector2> { new(-0.19f, 0f), new(-0.3f, 0.09f), new(-0.3f, -0.09f), new(-0.19f, 0f) });
                    pts.Add(new Vector2(0.11f, 0.025f));
                    break;
                }
                case DoorMotif.Khamsa:
                {
                    var outline = new List<Vector2> { new(-0.13f, -0.2f), new(-0.13f, 0.02f) };
                    float[] fx = { -0.1f, -0.05f, 0f, 0.05f, 0.1f }; float[] fh = { 0.12f, 0.2f, 0.23f, 0.2f, 0.12f };
                    for (int i = 0; i < 5; i++) { outline.Add(new Vector2(fx[i] - 0.022f, 0.02f + fh[i] * 0.2f)); outline.Add(new Vector2(fx[i], 0.02f + fh[i])); outline.Add(new Vector2(fx[i] + 0.022f, 0.02f + fh[i] * 0.2f)); }
                    outline.Add(new Vector2(0.13f, 0.02f)); outline.Add(new Vector2(0.13f, -0.2f)); outline.Add(new Vector2(-0.13f, -0.2f));
                    Path(pts, outline);
                    pts.Add(new Vector2(0, -0.08f));
                    break;
                }
            }
            return Dedupe(pts);
        }

        static Vector2[] Square(float half, float rot)
        {
            var q = Quaternion.Euler(0, 0, rot);
            Vector2 R(float x, float y) => q * new Vector3(x, y, 0);
            return new[] { R(-half, -half), R(half, -half), R(half, half), R(-half, half) };
        }

        static void Arc(List<Vector2> pts, Vector2 c, float r, float a0, float a1, bool reverse = false)
        {
            float span = Mathf.Repeat(a1 - a0, 360f);
            if (reverse) span = Mathf.Repeat(a0 - a1, 360f);
            int n = Mathf.Max(2, Mathf.RoundToInt(span * Mathf.Deg2Rad * r / Spacing));
            for (int i = 0; i <= n; i++)
            {
                float a = (reverse ? a0 - span * i / n : a0 + span * i / n) * Mathf.Deg2Rad;
                pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }

        static void Polygon(List<Vector2> pts, Vector2[] v)
        {
            var l = new List<Vector2>(v) { v[0] };
            Path(pts, l);
        }

        /// <summary>Échantillonne une polyligne à pas constant.</summary>
        static void Path(List<Vector2> pts, List<Vector2> line)
        {
            float carry = 0f;
            pts.Add(line[0]);
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 a = line[i], b = line[i + 1];
                float len = (b - a).magnitude, d = Spacing - carry;
                while (d <= len) { pts.Add(Vector2.Lerp(a, b, d / len)); d += Spacing; }
                carry = len - (d - Spacing);
            }
        }

        /// <summary>Retire les clous trop proches (jonctions de tracés).</summary>
        static List<Vector2> Dedupe(List<Vector2> pts)
        {
            var o = new List<Vector2>();
            foreach (var p in pts)
            {
                bool close = false;
                foreach (var q in o) if ((p - q).sqrMagnitude < Spacing * Spacing * 0.36f) { close = true; break; }
                if (!close) o.Add(p);
            }
            return o;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Cut-stone surrounds built from individual blocks (with mortar joints, slight irregularity and bevels):
    /// voussoir arches (optionally alternating light/dark stones), toothed jambs, imposts, keystones,
    /// joggled flat lintels and rectangular alfiz frames. All coordinates: opening bottom-centre at origin,
    /// facade plane z = 0, street side = -Z.
    /// </summary>
    public static class MedinaMasonry
    {
        public const int SubA = 0, SubB = 1, SubMortar = 2;

        public struct ArchGeo
        {
            public float r, R, cy, spring, startA, endA;
            public static ArchGeo From(float width, float spring, float hs)
            {
                var g = new ArchGeo { r = width * 0.5f, spring = spring };
                float e = Mathf.Clamp(hs, 0f, 0.6f);
                if (e < 0.001f) { g.R = g.r; g.cy = spring; }
                else { g.R = g.r / Mathf.Cos(Mathf.Asin(e)); g.cy = spring + Mathf.Sqrt(g.R * g.R - g.r * g.r); }
                g.startA = Mathf.Atan2(spring - g.cy, g.r); g.endA = Mathf.PI - g.startA;
                return g;
            }
            public Vector2 At(float a, float radius) => new Vector2(Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius);
            public float Top => cy + R;
        }

        /// <summary>Voussoir arch around an arched opening.</summary>
        public static void Arch(MeshBuilder mb, float width, float spring, float hs, float band, float protrude, int count,
            bool alternate, bool keystone, int seed, float jitter = 0.012f)
        {
            var g = ArchGeo.From(width, spring, hs);
            var rng = new System.Random(seed);
            float J() => ((float)rng.NextDouble() - 0.5f) * 2f * jitter;
            float gap = 0.006f / g.R;
            if (count % 2 == 0) count++;
            for (int i = 0; i < count; i++)
            {
                float a0 = Mathf.Lerp(g.endA, g.startA, i / (float)count), a1 = Mathf.Lerp(g.endA, g.startA, (i + 1) / (float)count);
                bool isKey = keystone && i == count / 2;
                float outR = g.R + band + (isKey ? 0.06f : 0f) + J();
                float pz = protrude + (isKey ? 0.035f : 0f) + J() * 0.6f;
                int sub = alternate && i % 2 == 1 ? SubB : SubA;
                var poly = Block(g, a0 - gap, a1 + gap, g.R, outR);
                mb.Prism(sub, poly, -pz, 0.02f, Matrix4x4.identity);
                // mortar bed behind the joints
                mb.Prism(SubMortar, Block(g, a0, a1, g.R + 0.003f, outR - 0.01f), -0.004f, 0.02f, Matrix4x4.identity, true, false, false);
            }
            Jambs(mb, width, spring, band, protrude, alternate, seed + 11, jitter);
            // imposts at the springing line
            foreach (var sx in new[] { -1f, 1f })
                mb.BevelBox(SubA, new Vector3(sx * (g.r + band * 0.5f), spring - 0.05f, -(protrude + 0.02f) * 0.5f + 0.01f), new Vector3(band + 0.07f, 0.1f, protrude + 0.04f), 0.012f, Quaternion.identity);
        }

        static List<Vector2> Block(ArchGeo g, float a0, float a1, float rIn, float rOut)
        {
            float am = (a0 + a1) * 0.5f;
            return new List<Vector2> { g.At(a0, rIn), g.At(am, rIn), g.At(a1, rIn), g.At(a1, rOut), g.At(am, rOut), g.At(a0, rOut) };
        }

        /// <summary>Jamb courses on both sides of an opening (toothed: long and short blocks alternate).</summary>
        public static void Jambs(MeshBuilder mb, float width, float height, float band, float protrude, bool alternate, int seed, float jitter = 0.012f)
        {
            var rng = new System.Random(seed);
            float J() => ((float)rng.NextDouble() - 0.5f) * 2f * jitter;
            int courses = Mathf.Max(2, Mathf.RoundToInt(height / 0.42f));
            float ch = height / courses;
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < courses; k++)
                {
                    bool longB = (k + (side > 0 ? 1 : 0)) % 2 == 0;
                    float bw = longB ? band + 0.08f : band - 0.02f;
                    float pz = protrude + J() * 0.6f;
                    var c = new Vector3(side * (width * 0.5f + bw * 0.5f), k * ch + ch * 0.5f, -pz * 0.5f + 0.01f);
                    int sub = alternate && k % 2 == 1 ? SubB : SubA;
                    mb.BevelBox(sub, c, new Vector3(bw - 0.006f, ch - 0.006f, pz + 0.02f), 0.012f, Quaternion.Euler(0, 0, J() * 15f));
                    mb.BevelBox(SubMortar, c + new Vector3(0, 0, pz * 0.5f - 0.012f), new Vector3(bw, ch, 0.02f), 0f, Quaternion.identity);
                }
        }

        /// <summary>Flat lintel made of joggled voussoirs (a technique seen on Tunisian portals).</summary>
        public static void JoggledLintel(MeshBuilder mb, float width, float y, float height, float band, float protrude, int count, bool alternate, int seed)
        {
            var rng = new System.Random(seed);
            if (count % 2 == 0) count++;
            float span = width + band * 2f;
            for (int i = 0; i < count; i++)
            {
                float x0 = -span / 2 + span * i / count, x1 = -span / 2 + span * (i + 1) / count;
                // slanted joints radiating from a point below the opening (flat arch), with a small "joggle" step
                float fan = 0.35f;
                float s0 = (x0) * fan, s1 = (x1) * fan;
                var poly = new List<Vector2>
                {
                    new(x0 + 0.004f, y), new(x1 - 0.004f, y),
                    new(x1 - 0.004f + s1 * 0.5f, y + height * 0.5f), new(x1 - 0.004f + s1 * 0.5f + 0.03f, y + height * 0.5f),
                    new(x1 - 0.004f + s1, y + height), new(x0 + 0.004f + s0, y + height),
                    new(x0 + 0.004f + s0 * 0.5f + 0.03f, y + height * 0.5f), new(x0 + 0.004f + s0 * 0.5f, y + height * 0.5f),
                };
                // keep it simple-convex for robust fans: drop the joggle notch on the outer blocks
                if (i == 0 || i == count - 1) poly = new List<Vector2> { poly[0], poly[1], poly[4], poly[5] };
                float pz = protrude + ((float)rng.NextDouble() - 0.5f) * 0.012f + (i == count / 2 ? 0.02f : 0f);
                mb.Prism(alternate && i % 2 == 1 ? SubB : SubA, poly, -pz, 0.02f, Matrix4x4.identity);
            }
            mb.Prism(SubMortar, new List<Vector2> { new(-span / 2, y), new(span / 2, y), new(span / 2 + span * 0.18f, y + height), new(-span / 2 - span * 0.18f, y + height) }, -0.004f, 0.02f, Matrix4x4.identity, true, false, false);
        }

        /// <summary>Monolithic stone lintel with carved relief (rosette and lozenges).</summary>
        public static void CarvedLintel(MeshBuilder mb, float width, float y, float height, float band, float protrude, Mesh rosette)
        {
            float span = width + band * 2f + 0.1f;
            mb.BevelBox(SubA, new Vector3(0, y + height / 2, -protrude / 2 + 0.01f), new Vector3(span, height, protrude + 0.02f), 0.015f, Quaternion.identity);
            // carved field: recessed frame line and reliefs
            float fz = -protrude - 0.002f;
            mb.BevelBox(SubB, new Vector3(0, y + height / 2, fz - 0.004f), new Vector3(span - 0.16f, height - 0.1f, 0.012f), 0.004f, Quaternion.identity);
            mb.AddMesh(SubA, rosette, Matrix4x4.TRS(new Vector3(0, y + height / 2, fz - 0.01f), Quaternion.Euler(-90, 0, 0), new Vector3(height * 0.36f, 0.6f, height * 0.36f)));
            foreach (var sx in new[] { -1f, 1f })
            {
                mb.BevelBox(SubA, new Vector3(sx * span * 0.28f, y + height / 2, fz - 0.012f), new Vector3(height * 0.32f, height * 0.32f, 0.02f), 0.006f, Quaternion.Euler(0, 0, 45));
                mb.BevelBox(SubA, new Vector3(sx * span * 0.4f, y + height / 2, fz - 0.01f), new Vector3(0.04f, height * 0.5f, 0.016f), 0.004f, Quaternion.identity);
            }
        }

        /// <summary>Rectangular alfiz frame (blocks) enclosing an arch: two jambs and a top course.</summary>
        public static void Alfiz(MeshBuilder mb, float innerHalfWidth, float topY, float band, float protrude, int seed)
        {
            var rng = new System.Random(seed);
            foreach (var sx in new[] { -1f, 1f })
            {
                int courses = Mathf.Max(3, Mathf.RoundToInt(topY / 0.5f));
                float ch = topY / courses;
                for (int k = 0; k < courses; k++)
                {
                    var c = new Vector3(sx * (innerHalfWidth + band / 2), k * ch + ch / 2, -protrude / 2 + 0.01f);
                    mb.BevelBox(SubA, c, new Vector3(band - 0.006f, ch - 0.006f, protrude + 0.02f), 0.01f, Quaternion.identity);
                    mb.BevelBox(SubMortar, c + new Vector3(0, 0, protrude / 2 - 0.006f), new Vector3(band, ch, 0.02f), 0, Quaternion.identity);
                }
            }
            float span = innerHalfWidth * 2 + band * 2;
            int n = Mathf.Max(3, Mathf.RoundToInt(span / 0.55f));
            for (int i = 0; i < n; i++)
            {
                float x0 = -span / 2 + span * i / n, x1 = -span / 2 + span * (i + 1) / n;
                var c = new Vector3((x0 + x1) / 2, topY + band / 2, -protrude / 2 + 0.01f);
                mb.BevelBox(SubA, c, new Vector3(x1 - x0 - 0.006f, band - 0.006f, protrude + 0.02f + ((float)rng.NextDouble() - 0.5f) * 0.01f), 0.01f, Quaternion.identity);
                mb.BevelBox(SubMortar, c + new Vector3(0, 0, protrude / 2 - 0.006f), new Vector3(x1 - x0, band, 0.02f), 0, Quaternion.identity);
            }
        }

        /// <summary>Flat panel filling the space between an arch extrados and a rectangle (spandrels), facing -Z at z.</summary>
        public static void Spandrels(MeshBuilder mb, int sub, float width, float spring, float hs, float band, float halfW, float topY, float z)
        {
            var g = ArchGeo.From(width, spring, hs);
            float rr = g.R + band;
            // left and right spandrels, each fanned from its outer top corner
            foreach (var sx in new[] { -1f, 1f })
            {
                var ring = new List<Vector3>();
                Vector3 corner = new Vector3(sx * halfW, topY, z);
                ring.Add(new Vector3(sx * halfW, spring, z));
                int seg = 16;
                for (int i = 0; i <= seg; i++)
                {
                    float a = sx > 0 ? Mathf.Lerp(0, Mathf.PI / 2, i / (float)seg) : Mathf.Lerp(Mathf.PI, Mathf.PI / 2, i / (float)seg);
                    var p = g.At(a, rr);
                    if (p.y < spring) continue;
                    ring.Add(new Vector3(p.x, p.y, z));
                }
                ring.Add(new Vector3(0, topY, z));
                mb.Fan(sub, corner, ring, Vector3.back, false);
            }
        }
    }
}

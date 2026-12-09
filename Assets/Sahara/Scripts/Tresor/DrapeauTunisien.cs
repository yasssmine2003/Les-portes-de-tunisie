using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Le drapeau tunisien, en tissu : une grille légère (36 x 24) déformée sur le processeur, sans simulation physique.
    /// — <see cref="deplie"/> : 0 = plié en accordéon (six pans) et en deux, posé au fond du coffre ; 1 = grand ouvert.
    /// — <see cref="vent"/> : ondulation qui part de la hampe et grandit vers le battant, avec un léger affaissement.
    /// Proportions 2:3 (loi organique 99-56) ; la texture porte le dessin exact (disque, croissant, étoile).
    /// Deux faces : l'envers est éclairé correctement (normales inversées), et montre le dessin en miroir comme un vrai drapeau.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [ExecuteAlways]
    public class DrapeauTunisien : MonoBehaviour
    {
        [Tooltip("Longueur (m) ; la hauteur vaut les deux tiers.")] public float longueur = 1.5f;
        [Range(0, 1)] public float deplie = 1f;
        [Range(0, 1)] public float vent = 1f;
        [Tooltip("Force du vent : amplitude des vagues (m).")] public float amplitude = 0.09f;
        public float vitesse = 1.1f;
        const int NX = 36, NY = 24, PANS = 6;

        Mesh _mesh;
        Vector3[] _v, _n;
        float _phase;

        float Hauteur => longueur * 2f / 3f;

        void OnEnable() { Construire(); Deformer(0f); }

        /// <summary>Recalcule la forme tout de suite (pour placer le drapeau d'après ses bornes).</summary>
        public void Forcer() => Deformer(_phase);

        void Construire()
        {
            if (_mesh != null) return;
            _mesh = new Mesh { name = "Drapeau_Tissu" };
            _mesh.MarkDynamic();
            int n = (NX + 1) * (NY + 1);
            _v = new Vector3[n * 2]; _n = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            for (int j = 0; j <= NY; j++)
                for (int i = 0; i <= NX; i++)
                {
                    int k = j * (NX + 1) + i;
                    uv[k] = new Vector2(i / (float)NX, j / (float)NY);
                    uv[k + n] = new Vector2(i / (float)NX, j / (float)NY);
                }
            var tri = new int[NX * NY * 12];
            int t = 0;
            for (int j = 0; j < NY; j++)
                for (int i = 0; i < NX; i++)
                {
                    int a = j * (NX + 1) + i, b = a + 1, c = a + NX + 1, d = c + 1;
                    // endroit (face vers -Z local)
                    tri[t++] = a; tri[t++] = c; tri[t++] = b; tri[t++] = b; tri[t++] = c; tri[t++] = d;
                    // envers
                    tri[t++] = a + n; tri[t++] = b + n; tri[t++] = c + n; tri[t++] = b + n; tri[t++] = d + n; tri[t++] = c + n;
                }
            _mesh.vertices = _v; _mesh.uv = uv; _mesh.triangles = tri;
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void Update()
        {
            if (!Application.isPlaying) { Deformer(0f); return; }
            if (!GetComponent<MeshRenderer>().isVisible && deplie > 0.999f) return;
            _phase += Time.deltaTime * vitesse;
            Deformer(_phase);
        }

        /// <summary>Position d'un point du tissu (u le long de la longueur depuis la hampe, v de bas en haut).</summary>
        Vector3 Point(float u, float v, float ph)
        {
            float L = longueur, H = Hauteur;
            // pli en hauteur (en deux), qui se défait d'abord
            float b = Mathf.Clamp01(deplie * 2f);
            float thY = (1f - b) * 172f * Mathf.Deg2Rad;
            float y, zy;
            if (v <= 0.5f) { y = v * H; zy = 0f; }
            else { float d = (v - 0.5f) * H; y = H * 0.5f + d * Mathf.Cos(thY); zy = -d * Mathf.Sin(thY); }
            // accordéon en longueur, qui se défait ensuite
            float a = Mathf.Clamp01(deplie * 2f - 1f);
            float thX = (1f - a) * 86f * Mathf.Deg2Rad, w = L / PANS;
            float s = u * PANS; int p = Mathf.Min(PANS - 1, (int)s); float f = s - p;
            float x = (p + f) * w * Mathf.Cos(thX);
            float zx = ((p % 2 == 0) ? f : 1f - f) * w * Mathf.Sin(thX);
            float z = zx + zy;
            // vent : vague qui court vers le battant, amplitude nulle à la hampe
            float vv = vent * Mathf.SmoothStep(0f, 1f, a);
            if (vv > 0f)
            {
                float amp = amplitude * Mathf.Pow(u, 1.15f);
                z += vv * amp * (Mathf.Sin(6.2832f * (1.35f * u - ph) + 0.7f * v) + 0.35f * Mathf.Sin(6.2832f * (2.7f * u - 1.6f * ph) + 2.1f * v + 1.3f));
                y -= vv * 0.035f * L * u * u;
                x -= vv * 0.02f * L * u * (0.5f + 0.5f * Mathf.Sin(6.2832f * (u - ph)));
            }
            return new Vector3(x, y - H * 0.5f, z);
        }

        void Deformer(float ph)
        {
            Construire();
            int n = (NX + 1) * (NY + 1);
            for (int j = 0; j <= NY; j++)
                for (int i = 0; i <= NX; i++)
                    _v[j * (NX + 1) + i] = Point(i / (float)NX, j / (float)NY, ph);
            // normales : produit vectoriel des tangentes de la grille
            for (int j = 0; j <= NY; j++)
                for (int i = 0; i <= NX; i++)
                {
                    int k = j * (NX + 1) + i;
                    var du = _v[j * (NX + 1) + Mathf.Min(NX, i + 1)] - _v[j * (NX + 1) + Mathf.Max(0, i - 1)];
                    var dv = _v[Mathf.Min(NY, j + 1) * (NX + 1) + i] - _v[Mathf.Max(0, j - 1) * (NX + 1) + i];
                    var nn = Vector3.Cross(dv, du).normalized;
                    if (nn.sqrMagnitude < 0.5f) nn = Vector3.back;
                    _n[k] = nn; _v[k + n] = _v[k]; _n[k + n] = -nn;
                }
            _mesh.vertices = _v; _mesh.normals = _n;
            _mesh.RecalculateBounds();
            var bb = _mesh.bounds; bb.Expand(0.3f); _mesh.bounds = bb;
        }
    }
}

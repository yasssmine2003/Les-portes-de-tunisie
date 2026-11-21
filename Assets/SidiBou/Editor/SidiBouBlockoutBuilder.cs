using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PortesDeTunisie.EditorTools;
using L = PortesDeTunisie.SidiBou.EditorTools.SidiBouLayout;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// PHASE 1 : blockout de Sidi Bou Saïd, entièrement généré par le code (comme la Médina).
    /// Construit la scène « SidiBouSaid » : relief, rues en pente et marches, places, terrasses en cascade,
    /// volumes bâtis, monuments en formes simples, mer, port, côte et montagnes lointaines,
    /// marqueurs de défis, caméras de référence (RefCam_*), zones de caméra jouables et NavMesh.
    /// Relancer le menu reconstruit tout à l'identique (graine fixe).
    /// Ne touche à aucun fichier de la Médina.
    /// </summary>
    public static class SidiBouBlockoutBuilder
    {
        public const string ScenePath = "Assets/SidiBou/Scenes/SidiBouSaid.unity";
        const string DossierMat = "Assets/SidiBou/Materials/Blockout";
        const string DossierReglages = "Assets/SidiBou/Settings";
        const string DossierNavMesh = "Assets/SidiBou/Scenes/SidiBouSaid";
        const string Maillages = "Blockout";
        /// <summary>Échelle appliquée à la géographie lointaine (distance ET hauteur) : la taille apparente est exacte.</summary>
        const float EchelleLointaine = 0.3f;

        public static Transform Racine;
        static System.Random _rng;
        static float Alea(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        static readonly StringBuilder Rapport = new();
        public static string DernierRapport => Rapport.ToString();

        // ==================================================================== matériaux (blockout)
        static readonly Dictionary<string, Material> _mats = new();
        static Material Mat(string nom, string hex, float lisse = 0.15f)
        {
            if (_mats.TryGetValue(nom, out var m) && m != null) return m;
            MedinaAssetUtil.EnsureFolder(DossierMat);
            string chemin = $"{DossierMat}/{nom}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
            ColorUtility.TryParseHtmlString(hex, out var c);
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0);
            EditorUtility.SetDirty(m);
            return _mats[nom] = m;
        }
        // palette provisoire : la Phase 3 la remplacera par les vrais matériaux
        static Material Chaux => Mat("SB_BO_Chaux", "#EEEBE4", 0.1f);          // blanc cassé, jamais blanc pur
        static Material Sol => Mat("SB_BO_Sol", "#C9BEA7", 0.2f);
        static Material Marches => Mat("SB_BO_Marches", "#B5A88F", 0.2f);
        static Material Boutique => Mat("SB_BO_Boutique", "#5A4A3D", 0.1f);
        static Material BleuPorte => Mat("SB_BO_BleuPorte", "#1F5A9E", 0.3f);   // bleu profond (portes)
        static Material BleuClair => Mat("SB_BO_BleuClair", "#4A92CF", 0.3f);   // bleu ciel (grilles, parasols)
        static Material Pierre => Mat("SB_BO_PierreBeige", "#CDB089", 0.2f);
        static Material Relief => Mat("SB_BO_Relief", "#9E9873", 0.05f);
        static Material Verdure => Mat("SB_BO_Verdure", "#4E6638", 0.1f);
        static Material Magenta => Mat("SB_BO_Bougainvillier", "#C0206E", 0.1f);
        static Material Mer => Mat("SB_BO_Mer", "#1E7F95", 0.92f);
        static Material Montagne => Mat("SB_BO_Montagne", "#7D8790", 0.05f);
        static Material Muret_ => Mat("SB_BO_Muret", "#E3DED3", 0.1f);
        static Material Bois => Mat("SB_BO_Bois", "#77604A", 0.15f);
        static Material Marqueur => Mat("SB_BO_Marqueur", "#E8452C", 0.3f);
        static Material MarqueurPorte => Mat("SB_BO_MarqueurPorte", "#F2B632", 0.3f);

        // ==================================================================== point d'entrée
        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Construire le blockout (6 zones)", priority = 40)]
        public static void ConstruireMenu() => Construire();

        public static void Construire()
        {
            Rapport.Clear(); _mats.Clear(); _rng = new System.Random(2026); MedinaKit.ResetCaches();
            EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Nouvelle scène…", 0.05f);
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Racine = new GameObject("SIDIBOU_02_Village").transform;
                var eclairage = Groupe("_Eclairage", Racine);
                var cams = Groupe("_Cameras", Racine);
                var env = Groupe("Environnement", Racine);
                var jeu = Groupe("Gameplay", Racine);

                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Relief…", 0.15f);
                ConstruireRelief(Groupe("Relief", env));
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Rues, places et terrasses…", 0.3f);
                ConstruireSols(Groupe("Sols", env));
                ConstruireMurets(Groupe("Murets", env));
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Bâti…", 0.45f);
                ConstruireBati(Groupe("Bati", env));
                ConstruireMonuments(Groupe("Monuments", env));
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Arrière-plan…", 0.6f);
                ConstruireArrierePlan(Groupe("ArrierePlan", env));
                ConstruireEclairage(eclairage);
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Caméras et gameplay…", 0.75f);
                ConstruireCameras(cams);
                ConstruireGameplay(jeu, cams);
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "NavMesh…", 0.85f);
                ConstruireNavMesh(Groupe("NavMesh", Racine));

                MedinaAssetUtil.EnsureFolder("Assets/SidiBou/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
                AjouterAuxBuildSettings();
                AssetDatabase.SaveAssets();
                Rapport.AppendLine(VerifierNavMesh());
                Debug.Log("[SidiBou] Blockout construit.\n" + Rapport);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static Transform Groupe(string nom, Transform parent, Vector3? pos = null)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            if (pos.HasValue) go.transform.position = pos.Value;
            return go.transform;
        }

        // ==================================================================== relief
        static List<Vector3> _pointsRelief;

        /// <summary>
        /// Altitude du terrain naturel. Dans le village : interpolation (pondération inverse des distances)
        /// des hauteurs des rues, abaissée d'un mètre et toujours sous les surfaces praticables.
        /// Autour : points d'ancrage (collines vers l'ouest et le phare au nord), puis la côte :
        /// falaise abrupte à l'est, pente plus douce au sud vers le port.
        /// </summary>
        public static float AltitudeTerrain(float x, float z)
        {
            if (_pointsRelief == null) PreparerPointsRelief();
            double sw = 0, sh = 0;
            foreach (var p in _pointsRelief)
            {
                double d2 = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) + 4.0;
                double w = 1.0 / (d2 * d2); // puissance 4 : le relief suit de près les rues proches
                sw += w; sh += w * p.y;
            }
            float h = (float)(sh / sw) - 1f;
            // côte : x de la falaise selon z (droite au droit du village, puis la côte file vers le sud-ouest)
            float xc = CoteX(z);
            float largeur = z > -40f ? 18f : 18f + (-40f - z) * 0.6f; // continu : pas de crevasse au raccord
            float d = x - xc;
            if (d > 0) { float f = 1f - Mathf.Pow(1f - Mathf.Clamp01(d / largeur), 3f); h = Mathf.Lerp(h, L.NiveauMer - 6f, f); } // bord franc, puis à-pic
            var p2 = new Vector2(x, z);
            if (L.Praticable(p2, 1.5f, out float hp)) h = Mathf.Min(h, hp - 0.6f);
            float bas = SurfaceBasseProche(p2, 3f);
            if (bas < -50f) h = Mathf.Min(h, bas - 0.6f);
            return h;
        }

        /// <summary>Altitude de la plus basse surface praticable de la crique à moins de « marge » mètres (sinon +infini).</summary>
        static float SurfaceBasseProche(Vector2 p, float marge)
        {
            float bas = float.MaxValue;
            foreach (var t in L.Troncons)
                if (t.a.y < -50f && L.DansTroncon(t, p, marge, out float h)) bas = Mathf.Min(bas, h);
            foreach (var a in L.Aires)
            {
                if (a.centre.y > -50f) continue;
                var r = a.Rect;
                if (p.x >= r.xMin - marge && p.x <= r.xMax + marge && p.y >= r.yMin - marge && p.y <= r.yMax + marge) bas = Mathf.Min(bas, a.centre.y);
            }
            return bas;
        }

        /// <summary>Abscisse du haut de la côte : droite au droit du village, puis la côte file vers le sud-ouest (vers Carthage).</summary>
        public static float CoteX(float z) => z > -40f ? L.BordFalaiseX : L.BordFalaiseX + (z + 40f) * 0.75f;

        static void PreparerPointsRelief()
        {
            _pointsRelief = new List<Vector3>();
            foreach (var t in L.Troncons)
            {
                float len = Vector3.Distance(t.a, t.b);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 3f));
                if (t.a.y < -50f) continue; // la crique est sculptée par la falaise, pas par l'interpolation
                for (int i = 0; i <= n; i++) _pointsRelief.Add(Vector3.Lerp(t.a, t.b, i / (float)n));
            }
            foreach (var a in L.Aires)
            {
                if (a.horsVillage || a.centre.y < -50f) continue;
                var r = a.Rect;
                foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), r.center })
                    _pointsRelief.Add(new Vector3(p.x, a.centre.y, p.y));
            }
            // ancrages hors du village : collines de l'arrière-pays, sommet du phare au nord
            _pointsRelief.AddRange(new[]
            {
                new Vector3(-160f, -25f, -130f), new Vector3(-300f, -45f, -40f), new Vector3(-260f, -15f, 110f),
                new Vector3(-90f, 6f, 150f), new Vector3(45f, 24f, 110f), new Vector3(140f, 5f, 200f),
                new Vector3(-60f, -30f, -170f), new Vector3(-380f, -60f, -260f), new Vector3(-20f, 18f, 90f),
                new Vector3(-120f, -6f, -60f), new Vector3(-120f, 4f, 30f),
                // au sud-est du café, le village descend vers le port : la vue depuis les terrasses passe par-dessus les toits
                new Vector3(42f, -2f, -30f), new Vector3(30f, -3f, -52f), new Vector3(52f, -8f, -48f), new Vector3(15f, 1f, -66f),
                // zone 1 : la pente s'abaisse au sud-est de la placette d'arrivée (la trouée laisse voir la mer)
                new Vector3(-36f, -6f, -68f), new Vector3(-22f, -14f, -72f), new Vector3(-8f, -22f, -76f),
            });
        }

        static void ConstruireRelief(Transform parent)
        {
            _pointsRelief = null;
            const int N = 201; const float pas = 4f, x0 = -400f, z0 = -400f;
            var v = new Vector3[N * N]; var uv = new Vector2[N * N];
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float x = x0 + i * pas, z = z0 + j * pas;
                    v[j * N + i] = new Vector3(x, AltitudeTerrain(x, z), z);
                    uv[j * N + i] = new Vector2(x, z) * 0.25f;
                }
            var tri = new int[(N - 1) * (N - 1) * 6]; int k = 0;
            for (int j = 0; j < N - 1; j++)
                for (int i = 0; i < N - 1; i++)
                {
                    int a = j * N + i, b = a + 1, c = a + N, d = c + 1;
                    tri[k++] = a; tri[k++] = c; tri[k++] = b; tri[k++] = b; tri[k++] = c; tri[k++] = d;
                }
            var m = new Mesh { name = "SB_Relief", indexFormat = IndexFormat.UInt32 };
            m.vertices = v; m.uv = uv; m.triangles = tri; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            m = MaillageSB.Enregistrer(m, Maillages, "SB_Relief");
            var go = new GameObject("Relief_Colline"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = Relief;
            go.AddComponent<MeshCollider>().sharedMesh = m;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
        }

        // ==================================================================== sols praticables
        const float Contremarche = 0.16f; // hauteur de marche visée (16 cm)

        static void ConstruireSols(Transform parent)
        {
            var parZone = new SortedDictionary<int, (MaillageSB rampes, MaillageSB marches)>();
            (MaillageSB rampes, MaillageSB marches) Z(int z) { if (!parZone.TryGetValue(z, out var p)) parZone[z] = p = (new MaillageSB(), new MaillageSB()); return p; }
            var jetee = new MaillageSB();
            int nbMarches = 0;
            foreach (var t in L.Troncons)
            {
                var (rampes, marches) = Z(t.zone);
                if (t.jetee) rampes = jetee;
                Vector3 d = t.b - t.a; Vector3 dh = new Vector3(d.x, 0, d.z); float len = dh.magnitude; dh /= len;
                Vector3 droite = new Vector3(dh.z, 0, -dh.x) * (t.largeur * 0.5f);
                float yBas = Mathf.Min(t.a.y, t.b.y) - 2.5f;
                if (t.type == L.Type.Rampe)
                    rampes.Dalle(new[] { t.a - droite, t.a + droite, t.b + droite, t.b - droite }, yBas);
                else
                {
                    float dy = t.b.y - t.a.y;
                    int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(dy) / Contremarche));
                    nbMarches += n;
                    for (int i = 0; i < n; i++)
                    {
                        // demi-contremarche aux deux extrémités : le palier haut et le palier bas se raccordent sans ressaut
                        float y = t.a.y + dy * (i + 0.5f) / n;
                        Vector3 p0 = new Vector3(t.a.x, y, t.a.z) + dh * (len * i / n - 0.01f);
                        Vector3 p1 = new Vector3(t.a.x, y, t.a.z) + dh * (len * (i + 1) / n + 0.01f);
                        marches.Dalle(new[] { p0 - droite, p0 + droite, p1 + droite, p1 - droite }, yBas);
                    }
                }
                // raccords aux extrémités (pas de trou dans les virages). Jamais sur un escalier : le disque, posé à la
                // hauteur du noeud, formerait une marche haute par-dessus les dernières marches (bug relevé par le test en mode Play).
                if (t.type == L.Type.Rampe)
                    foreach (var nd in new[] { t.a, t.b })
                    {
                        bool escalierAuNoeud = L.Troncons.Any(o => o != t && o.type == L.Type.Marches && ((o.a - nd).sqrMagnitude < 0.01f || (o.b - nd).sqrMagnitude < 0.01f));
                        Vector3 versRampe = ((nd - t.a).sqrMagnitude < 0.01f ? t.b - t.a : t.a - t.b); versRampe.y = 0; versRampe.Normalize();
                        var oct = new List<Vector3>();
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = (i + 0.5f) * Mathf.PI / 4f;
                            Vector3 q = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (t.largeur * 0.5f);
                            if (escalierAuNoeud && Vector3.Dot(q, versRampe) < 0) q -= versRampe * Vector3.Dot(q, versRampe); // demi-disque, côté rampe
                            oct.Add(nd + q);
                        }
                        rampes.Dalle(oct, nd.y - 2.5f);
                    }
            }
            foreach (var a in L.Aires)
            {
                var r = a.Rect; float y = a.centre.y;
                Z(a.zone).rampes.Dalle(new[] { new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y, r.yMin), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMin, y, r.yMax) }, y - 3f);
            }
            if (jetee.NombreSommets > 0) jetee.VersObjet("Sol_Zone6_JeteeDePierre", parent, Maillages, Pierre, true);
            foreach (var kv in parZone)
            {
                kv.Value.rampes.VersObjet($"Sol_Zone{kv.Key}_Paves", parent, Maillages, Sol, true);
                if (kv.Value.marches.NombreSommets > 0) kv.Value.marches.VersObjet($"Sol_Zone{kv.Key}_Marches", parent, Maillages, Marches, true);
            }
            Rapport.AppendLine($"Sols : {L.Troncons.Count} tronçons, {L.Aires.Count} aires, {nbMarches} marches (contremarche ≈ {Contremarche * 100:0} cm).");
        }

        static void ConstruireMurets(Transform parent)
        {
            var mb = new MaillageSB(); var rochers = new MaillageSB();
            foreach (var m in L.Murets) Muret(mb, m.a, m.b, m.hauteur, 0.4f);
            int nbAuto = 0;
            // murets naturels : le long des bords marqués, par morceaux de 0,5 m, avec une ouverture
            // partout où une surface praticable (à la même altitude) continue de l'autre côté
            void Bord(Vector3 p0, Vector3 p1, Vector3 dehors, float h, MaillageSB cible, float tolerance = 0.45f)
            {
                Vector3 d = p1 - p0; float len = new Vector2(d.x, d.z).magnitude;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 q0 = Vector3.Lerp(p0, p1, i / (float)n), q1 = Vector3.Lerp(p0, p1, (i + 1) / (float)n);
                    Vector3 mid = (q0 + q1) * 0.5f, test = mid + dehors * 0.45f;
                    if (L.PraticableVers(new Vector2(test.x, test.z), mid.y, 0f, tolerance)) continue;
                    Muret(cible, q0 + dehors * 0.2f, q1 + dehors * 0.2f, h, 0.4f); nbAuto++;
                }
            }
            foreach (var t in L.Troncons)
            {
                Vector3 d = t.b - t.a; d.y = 0; d.Normalize();
                Vector3 droite = new Vector3(d.z, 0, -d.x);
                var cible = t.zone == 6 && t.a.y < -50f ? rochers : mb;
                float h = t.jetee ? 0.75f : 1f;
                if (t.murD) Bord(t.a + droite * t.largeur * 0.5f, t.b + droite * t.largeur * 0.5f, droite, h, cible);
                if (t.murG) Bord(t.a - droite * t.largeur * 0.5f, t.b - droite * t.largeur * 0.5f, -droite, h, cible);
            }
            foreach (var a in L.Aires)
            {
                var r = a.Rect; float y = a.centre.y;
                var coins = new[] { new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y, r.yMin), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMin, y, r.yMax) };
                var dehors = new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
                var cible = a.horsVillage ? rochers : mb;
                for (int i = 0; i < 4; i++) if (a.mur[i]) Bord(coins[i], coins[(i + 1) % 4], dehors[i], a.horsVillage ? 1.1f : 1f, cible, 1.0f);
            }
            mb.VersObjet("Murets", parent, Maillages, Muret_, true);
            if (rochers.NombreSommets > 0) rochers.VersObjet("Rochers_BordDeCrique", parent, Maillages, Pierre, true);
            Rapport.AppendLine($"Murets : {L.Murets.Count} explicites + {nbAuto} morceaux de muret naturel (1 m : la vue reste libre, le joueur ne passe pas).");
        }

        /// <summary>Muret de a à b. Sur une pente, il est découpé en gradins (comme les parapets d'escalier).</summary>
        static void Muret(MaillageSB mb, Vector3 a, Vector3 b, float h, float ep)
        {
            Vector3 d = b - a; d.y = 0; float len = d.magnitude; if (len < 0.01f) return; d /= len;
            float lacet = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            int n = Mathf.Abs(b.y - a.y) < 0.05f ? 1 : Mathf.CeilToInt(len / 0.5f);
            for (int i = 0; i < n; i++)
            {
                Vector3 c = Vector3.Lerp(a, b, (i + 0.5f) / n);
                float y = Mathf.Max(Mathf.Lerp(a.y, b.y, i / (float)n), Mathf.Lerp(a.y, b.y, (i + 1f) / n));
                mb.Boite(new Vector2(c.x, c.z), new Vector2(ep, len / n + 0.02f), lacet, Mathf.Min(a.y, b.y) - 2.5f, y + h);
            }
        }

        // ==================================================================== bâti
        static bool EmpriseLibre(Vector3 e0, Vector3 dir, Vector3 dehors, float front, float prof)
        {
            const float retrait = 0.25f, pas = 0.6f;
            for (float u = retrait; u <= front - retrait + 1e-3f; u += pas)
                for (float w = retrait; w <= prof - retrait + 1e-3f; w += pas)
                {
                    Vector3 p = e0 + dir * u + dehors * w;
                    var p2 = new Vector2(p.x, p.z);
                    if (L.Praticable(p2, 0f, out _) || L.Reserve_(p2)) return false;
                }
            return true;
        }

        struct Bord { public int zone; public string nom; public Vector3 debut, dir, dehors; public float longueur, yDebut, yFin, hauteurFixe; public bool souk; }

        static IEnumerable<Bord> Bords()
        {
            foreach (var t in L.Troncons)
            {
                Vector3 d = t.b - t.a; d.y = 0; float len = d.magnitude; d /= len;
                Vector3 droite = new Vector3(d.z, 0, -d.x);
                bool souk = t.commerce;
                if (t.batiD) yield return new Bord { zone = t.zone, nom = t.nom + "_D", debut = t.a + droite * t.largeur * 0.5f, dir = d, dehors = droite, longueur = len, yDebut = t.a.y, yFin = t.b.y, souk = souk };
                if (t.batiG) yield return new Bord { zone = t.zone, nom = t.nom + "_G", debut = t.a - droite * t.largeur * 0.5f, dir = d, dehors = -droite, longueur = len, yDebut = t.a.y, yFin = t.b.y, souk = souk };
            }
            foreach (var a in L.Aires)
            {
                if (a.horsVillage) continue;
                var r = a.Rect; float y = a.centre.y;
                var bords = new[]
                {
                    (new Vector3(r.xMin, y, r.yMin), Vector3.right, Vector3.back, r.width),
                    (new Vector3(r.xMax, y, r.yMin), Vector3.forward, Vector3.right, r.height),
                    (new Vector3(r.xMin, y, r.yMax), Vector3.right, Vector3.forward, r.width),
                    (new Vector3(r.xMin, y, r.yMin), Vector3.forward, Vector3.left, r.height),
                };
                for (int i = 0; i < 4; i++)
                    if (!a.ouvert[i])
                        yield return new Bord { zone = a.zone, nom = $"{a.nom}_{i}", debut = bords[i].Item1, dir = bords[i].Item2, dehors = bords[i].Item3, longueur = bords[i].Item4, yDebut = y, yFin = y, hauteurFixe = a.hauteurBatiFixe };
            }
        }

        static void ConstruireBati(Transform parent)
        {
            var parZone = new SortedDictionary<int, MaillageSB>();
            MaillageSB Z(int z) => parZone.TryGetValue(z, out var m) ? m : parZone[z] = new MaillageSB();
            var boutiques = new MaillageSB();
            // XVIIIe siècle : portes bleues, mais aussi vertes et en bois naturel (le bleu uniforme est plus tardif)
            var portes = new[] { new MaillageSB(), new MaillageSB(), new MaillageSB() };
            int nbMaisons = 0, nbPortes = 0;
            var boutiquesParCote = new Dictionary<string, int>();

            foreach (var b in Bords())
            {
                float s = 0f;
                while (s < b.longueur - 0.4f)
                {
                    float front = b.souk ? Alea(5f, 7f) : Alea(4f, 8f);
                    front = Mathf.Min(front, b.longueur - s);
                    float prof = Alea(5.5f, 9f);
                    Vector3 e0 = b.debut + b.dir * s;
                    bool ok = false;
                    foreach (var f in new[] { front, Mathf.Min(front, 3f), Mathf.Min(front, 1.6f) })
                        if (f > 0.5f && EmpriseLibre(e0, b.dir, b.dehors, f, prof)) { front = f; ok = true; break; }
                    if (!ok) { s += 0.6f; continue; }

                    float ya = Mathf.Lerp(b.yDebut, b.yFin, s / b.longueur), yb = Mathf.Lerp(b.yDebut, b.yFin, (s + front) / b.longueur);
                    float haut = b.hauteurFixe > 0 ? b.hauteurFixe : (_rng.NextDouble() < 0.5 ? 3.8f : 7.0f);
                    Vector3 c = e0 + b.dir * (front * 0.5f) + b.dehors * (prof * 0.5f);
                    float lacet = Mathf.Atan2(b.dir.x, b.dir.z) * Mathf.Rad2Deg;
                    Z(b.zone).Boite(new Vector2(c.x, c.z), new Vector2(prof, front), lacet, Mathf.Min(ya, yb) - 6f, Mathf.Max(ya, yb) + haut);
                    nbMaisons++;

                    // façade sur rue : boutique (souk) ou porte bleue (habitation)
                    Vector3 mf = e0 + b.dir * (front * 0.5f) - b.dehors * 0.04f;
                    float yMin = Mathf.Min(ya, yb);
                    if (b.souk && front >= 3f && _rng.NextDouble() < 0.8)
                    {
                        float l = Mathf.Min(front - 1f, 3.2f);
                        boutiques.Boite(new Vector2(mf.x, mf.z), new Vector2(0.08f, l), lacet, yMin, yMin + 2.5f);
                        string cote = (b.nom.StartsWith("Z3_RuelleDesArtisans") ? "ruelle des artisans" : "rue principale") + (b.nom.EndsWith("_D") ? ", côté droit" : ", côté gauche");
                        boutiquesParCote[cote] = boutiquesParCote.TryGetValue(cote, out var nb) ? nb + 1 : 1;
                    }
                    else if (front >= 2.5f && _rng.NextDouble() < 0.45)
                    {
                        double tirage = _rng.NextDouble();
                        portes[tirage < 0.6 ? 0 : tirage < 0.8 ? 1 : 2].Boite(new Vector2(mf.x, mf.z), new Vector2(0.08f, 1.25f), lacet, yMin, yMin + 2.2f);
                        nbPortes++;
                    }
                    s += front;
                }
            }
            foreach (var kv in parZone) kv.Value.VersObjet($"Bati_Zone{kv.Key}", parent, Maillages, Chaux, true);
            boutiques.VersObjet("Bati_OuverturesBoutiques", parent, Maillages, Boutique, false, false);
            portes[0].VersObjet("Bati_Portes_Bleues", parent, Maillages, BleuPorte, false, false);
            portes[1].VersObjet("Bati_Portes_Vertes", parent, Maillages, Mat("SB_BO_VertPorte", "#3F6B4A", 0.3f), false, false);
            portes[2].VersObjet("Bati_Portes_BoisNaturel", parent, Maillages, Bois, false, false);

            // remplissage : îlots derrière les façades, par cellules de 3 m regroupées en maisons de 9 m (hauteur commune)
            var remplissage = new MaillageSB(); int nbCellules = 0;
            var r = L.EmpriseVillage;
            for (float x = r.xMin; x < r.xMax; x += 3f)
                for (float z = r.yMin; z < r.yMax; z += 3f)
                {
                    if (!EmpriseLibre(new Vector3(x, 0, z), Vector3.right, Vector3.forward, 3f, 3f)) continue;
                    // une dizaine de centimètres de marge avec les rues
                    if (L.Praticable(new Vector2(x + 1.5f, z + 1.5f), 1.6f, out _)) continue;
                    if (x + 3f > CoteX(z) - 2f || x + 3f > CoteX(z + 3f) - 2f) continue; // rien dans la falaise
                    int ix = Mathf.FloorToInt(x / 9f), iz = Mathf.FloorToInt(z / 9f);
                    int hash = (ix * 73856093) ^ (iz * 19349663);
                    float haut = (hash & 3) == 0 ? 7.0f : 3.8f;
                    float sol = AltitudeTerrain(x + 1.5f, z + 1.5f) + 1f;
                    if (Mathf.Abs(AltitudeTerrain(x + 4.5f, z + 1.5f) - sol + 1f) > 2.2f || Mathf.Abs(AltitudeTerrain(x + 1.5f, z + 4.5f) - sol + 1f) > 2.2f) continue; // pente trop forte
                    remplissage.Boite(new Vector2(x + 1.5f, z + 1.5f), new Vector2(3.02f, 3.02f), 0f, sol - 8f, sol + haut);
                    nbCellules++;
                }
            remplissage.VersObjet("Bati_Remplissage", parent, Maillages, Chaux, true);
            Rapport.AppendLine($"Bâti : {nbMaisons} maisons sur rue, {nbCellules} cellules de remplissage, {nbPortes} portes provisoires (bleues, vertes, bois).");
            foreach (var kv in boutiquesParCote.OrderBy(k => k.Key)) Rapport.AppendLine($"Boutiques, {kv.Key} : {kv.Value}");
        }

        // ==================================================================== monuments (formes simples)
        static GameObject Cube(string nom, Transform p, Vector3 centre, Vector3 taille, Material m, float lacet = 0, bool collision = true)
        {
            var go = MedinaKit.Cube(nom, p, taille, m, centre, new Vector3(0, lacet, 0));
            if (collision) go.AddComponent<BoxCollider>();
            return go;
        }

        static void ConstruireMonuments(Transform parent)
        {
            // --- zone 1 : la porte bleue d'arrivée, dans le mur sud de la placette (le joueur en sort)
            var a = Groupe("Z1_PorteBleueArrivee", parent, new Vector3(-50f, 0f, -64f));
            Cube("Encadrement", a, new Vector3(0, 1.35f, -0.05f), new Vector3(1.9f, 2.7f, 0.12f), Pierre, 0, false);
            Cube("Porte", a, new Vector3(0, 1.1f, -0.13f), new Vector3(1.3f, 2.2f, 0.1f), BleuPorte, 0, false);

            // --- zone 4 : la place
            var c = Groupe("Z4_Place", parent);
            // mosquée et minaret de la zaouïa (non accessibles : on les regarde de la place, avec respect)
            Cube("Mosquee_Zaouia_Volume", c, new Vector3(-13.75f, 8f, 33f), new Vector3(6.5f, 12f, 10f), Chaux);
            Cube("Minaret_Fut", c, new Vector3(-13.5f, 8f + 8.5f, 30.5f), new Vector3(3.2f, 17f, 3.2f), Chaux);
            Cube("Minaret_Lanternon", c, new Vector3(-13.5f, 8f + 18.2f, 30.5f), new Vector3(2.1f, 2.4f, 2.1f), Chaux);
            Cube("Minaret_Balcon", c, new Vector3(-13.5f, 8f + 17.1f, 30.5f), new Vector3(3.6f, 0.25f, 3.6f), Chaux);
            Cube("Coupole_Socle", c, new Vector3(6.7f, 8f + 1.2f, 27f), new Vector3(5f, 6.4f, 5f), Chaux);
            MedinaKit.Sphere("Coupole_Dome", c, 2.3f, Chaux, new Vector3(6.7f, 8f + 5.2f, 27f), new Vector3(1f, 0.85f, 1f));
            MedinaKit.Cylinder("Palmier_Stipe", c, 0.22f, 11f, Bois, new Vector3(-1f, 8f + 5.5f, 16.5f), new Vector3(0, 0, 3f)).AddComponent<CapsuleCollider>();
            MedinaKit.Sphere("Palmier_Couronne", c, 2.6f, Verdure, new Vector3(-0.7f, 8f + 11.2f, 16.5f), new Vector3(1.6f, 0.55f, 1.6f));
            var pc = Groupe("Z4_PorteCloutee_ArcDePierre", c, new Vector3(-14f, 8f, 19f));
            pc.rotation = Quaternion.Euler(0, 90f, 0);
            Cube("Encadrement_Pierre", pc, new Vector3(0, 1.75f, 0.05f), new Vector3(2.6f, 3.5f, 0.2f), Pierre, 0, false);
            Cube("Arc_Pierre", pc, new Vector3(0, 3.35f, 0.02f), new Vector3(2.0f, 0.5f, 0.24f), Pierre, 0, false);
            Cube("Porte_Bleue_Cloutee", pc, new Vector3(0, 1.4f, -0.08f), new Vector3(1.6f, 2.8f, 0.1f), BleuPorte, 0, false);
            Cube("Z4_PorteDuCafeANattes", c, new Vector3(-6f, 11.2f + 1.2f, 38f - 0.05f), new Vector3(1.8f, 2.4f, 0.12f), Bois, 0, false);
            // bancs de pierre le long des murs de la place, deux arbres d'ombre
            Cube("Banc_Pierre_1", c, new Vector3(-12.9f, 8.25f, 15.5f), new Vector3(0.5f, 0.45f, 3f), Pierre);
            Cube("Banc_Pierre_2", c, new Vector3(2.9f, 8.25f, 15.2f), new Vector3(0.5f, 0.45f, 2.6f), Pierre); // hors du débouché de la montée
            Cube("Banc_Pierre_3", c, new Vector3(-3f, 8.25f, 26.3f), new Vector3(3f, 0.45f, 0.5f), Pierre);
            foreach (var (n, p) in new[] { ("Arbre_Place_1", new Vector3(-10f, 8f, 23f)), ("Arbre_Place_2", new Vector3(1f, 8f, 23.5f)) })
            {
                MedinaKit.Cylinder(n + "_Tronc", c, 0.2f, 3f, Bois, p + Vector3.up * 1.5f).AddComponent<CapsuleCollider>();
                MedinaKit.Sphere(n + "_Feuillage", c, 2f, Verdure, p + Vector3.up * 4f, new Vector3(1f, 0.8f, 1f));
            }
            MedinaKit.Sphere("Bougainvillier_Place", c, 1.6f, Magenta, new Vector3(3.8f, 8f + 3.6f, 15f), new Vector3(0.6f, 1.2f, 2.2f));

            // --- zone 5 : le belvédère. Reconstitution XVIIIe : pas de parasols ni de chaises bistrot,
            // mais des banquettes basses couvertes de nattes, à l'ombre de treilles (repères en blocs)
            var d = Groupe("Z5_Belvedere", parent);
            float[] xs = { 35f, 45f, 53f, 60f, L.BordFalaiseX }; float[] ys = { 14f, 12.6f, 11.2f, 9.8f };
            for (int i = 0; i < 4; i++)
            {
                float x0 = xs[i] + 1.2f, x1 = xs[i + 1] - 1.2f;
                foreach (var (px, pz) in new[] { (x0, 22f), (x1, 22f), (x0, 29.5f), (x1, 29.5f) })
                    MedinaKit.Cylinder($"Treille_{i}_Poteau", d, 0.07f, 2.6f, Bois, new Vector3(px, ys[i] + 1.3f, pz)).AddComponent<CapsuleCollider>();
                Cube($"Treille_{i}_Couvert", d, new Vector3((x0 + x1) / 2, ys[i] + 2.65f, 25.75f), new Vector3(x1 - x0 + 0.4f, 0.1f, 8f), Verdure, 0, false);
                if (i == 0)
                {   // la sortie nord vers la ruelle du phare reste libre (le test en mode Play butait sur la banquette)
                    Cube("Banquette_0_NordOuest", d, new Vector3((x0 + 38.2f) / 2, ys[i] + 0.22f, 30.4f), new Vector3(38.2f - x0, 0.45f, 0.8f), Chaux);
                    Cube("Banquette_0_NordEst", d, new Vector3((41.8f + x1) / 2, ys[i] + 0.22f, 30.4f), new Vector3(x1 - 41.8f, 0.45f, 0.8f), Chaux);
                }
                else Cube($"Banquette_{i}_Nord", d, new Vector3((x0 + x1) / 2, ys[i] + 0.22f, 30.4f), new Vector3(x1 - x0, 0.45f, 0.8f), Chaux);
                Cube($"TableBasse_{i}", d, new Vector3((x0 + x1) / 2, ys[i] + 0.18f, 27.5f), new Vector3(0.6f, 0.36f, 0.6f), Bois);
            }

            // --- zone 2 : la maison à cour
            var e = Groupe("Z2_MaisonACour", parent);
            var arc = Groupe("ArcEtGrille", e, new Vector3(-34f, 9.4f, 40f));
            arc.rotation = Quaternion.Euler(0, 90f, 0);
            Cube("Arc_Pierre", arc, new Vector3(0, 3.1f, 0), new Vector3(3.2f, 0.6f, 0.5f), Pierre, 0, false);
            Cube("Grille_FerForge", arc, new Vector3(0, 1.4f, 0.0f), new Vector3(2.4f, 2.8f, 0.03f), BleuClair, 0, false);
            MedinaKit.Sphere("Petite_Coupole", e, 1.8f, Chaux, new Vector3(-43f, 9.4f + 6.8f, 47.5f), new Vector3(1f, 0.8f, 1f));
            MedinaKit.Cylinder("Puits", e, 0.55f, 0.8f, Pierre, new Vector3(-41.5f, 9.4f + 0.4f, 40f)).AddComponent<CapsuleCollider>();
            MedinaKit.Sphere("Arbre_Cour", e, 2.2f, Verdure, new Vector3(-44.5f, 9.4f + 4.5f, 37.5f), new Vector3(1f, 0.9f, 1f));
            MedinaKit.Cylinder("Arbre_Cour_Tronc", e, 0.18f, 3.4f, Bois, new Vector3(-44.5f, 9.4f + 1.7f, 37.5f)).AddComponent<CapsuleCollider>();
            // placette du puits, au bout de la ruelle ouest
            MedinaKit.Cylinder("Puits_Placette", parent, 0.6f, 0.85f, Pierre, new Vector3(-66.5f, 2f + 0.42f, -27f)).AddComponent<CapsuleCollider>();

            // --- arcs et passages couverts (sabat) au-dessus de certaines ruelles
            var arcs = new MaillageSB();
            foreach (var ar in L.Arcs)
            {
                var t = L.TronconNomme(ar.troncon); if (t == null) continue;
                Vector3 p = Vector3.Lerp(t.a, t.b, ar.t); Vector3 dir = t.b - t.a; dir.y = 0; dir.Normalize();
                float lacet = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                // pièce haute (le sabat) posée sur les façades, à 2,9 m de hauteur libre
                arcs.Boite(new Vector2(p.x, p.z), new Vector2(t.largeur + 1.6f, ar.epaisseur), lacet, p.y + 2.9f, p.y + 5.2f);
            }
            arcs.VersObjet("Arcs_Et_Sabats", parent, Maillages, Chaux, true);

            // --- zone 6 : la crique des pêcheurs (reconstitution : barques, filets, cabane)
            var cq = Groupe("Z6_Crique", parent);
            float ym = L.NiveauMer;
            Cube("Cabane_DePecheurs", cq, new Vector3(74.5f, ym + 1f + 1.3f, -27.5f), new Vector3(3.5f, 2.6f, 3f), Chaux);
            Cube("Filets_Seches", cq, new Vector3(78f, ym + 1f + 0.9f, -28.9f), new Vector3(3.5f, 1.8f, 0.05f), Mat("SB_BO_Filet", "#8C7A5A", 0.1f), 0, false);
            for (int i = 0; i < 4; i++)
            {
                float bx = 88f + i * 3.2f;
                Cube($"Barque_{i}", cq, new Vector3(bx, ym + 0.35f, -26.2f + (i % 2) * 0.4f), new Vector3(1.6f, 0.7f, 4.6f), i % 2 == 0 ? BleuPorte : Mat("SB_BO_Coques", "#EEEAE0", 0.4f), Alea(-6f, 6f), false);
            }
            Cube("Barque_Echouee", cq, new Vector3(81.5f, ym + 1.35f, -28.3f), new Vector3(1.5f, 0.7f, 4.2f), BleuPorte, 80f); // à l'écart du chemin
            // passage visuel : un arc de pierre marque le départ du sentier qui descend la falaise
            Cube("Arc_DuSentierDeFalaise", parent, new Vector3(63.8f, 0.2f + 1.5f, -19.3f), new Vector3(2.2f, 3f, 0.4f), Pierre, 0, false);
        }

        // ==================================================================== arrière-plan non jouable
        static void ConstruireArrierePlan(Transform parent)
        {
            // --- la mer (plan unique, très grand)
            var mer = MedinaKit.Mesh("Mer_Golfe", parent, MedinaKit.CubeMesh, Mer, new Vector3(0, L.NiveauMer - 0.5f, 0), null, new Vector3(60000f, 1f, 60000f), false, false);
            mer.GetComponent<MeshRenderer>().receiveShadows = true;

            // --- les pentes autour du village : au XVIIIe siècle, surtout des jardins et des vergers,
            // avec quelques maisons de campagne isolées (reconstitution, densité volontairement faible)
            var village = new MaillageSB(); var jardins = new MaillageSB();
            for (float x = -230f; x < 95f; x += 11f)
                for (float z = -230f; z < 180f; z += 11f)
                {
                    float px = x + Alea(-3f, 3f), pz = z + Alea(-3f, 3f);
                    var r = L.EmpriseVillage;
                    if (px > r.xMin - 6 && px < r.xMax + 2 && pz > r.yMin - 6 && pz < r.yMax + 6) continue;
                    float h = AltitudeTerrain(px, pz);
                    if (h < L.NiveauMer + 4f) continue;
                    float pente = Mathf.Abs(AltitudeTerrain(px + 4f, pz) - h) + Mathf.Abs(AltitudeTerrain(px, pz + 4f) - h);
                    if (pente > 5f) continue; // falaise : rien
                    double tirage = _rng.NextDouble();
                    float dist = new Vector2(px - (-5f), pz - 0f).magnitude;
                    float pMaison = Mathf.Lerp(0.45f, 0.08f, Mathf.InverseLerp(80f, 200f, dist)); // plus on s'éloigne, plus c'est la campagne
                    if (tirage < pMaison)
                    {
                        float l = Alea(6f, 11f), p = Alea(6f, 11f), haut = _rng.NextDouble() < 0.7 ? 3.8f : 7f;
                        village.Boite(new Vector2(px, pz), new Vector2(l, p), Alea(-12f, 12f), h - 5f, h + haut);
                    }
                    else if (tirage < pMaison + 0.45)
                        jardins.Boite(new Vector2(px, pz), new Vector2(Alea(4f, 7f), Alea(4f, 7f)), Alea(0, 90f), h - 1f, h + Alea(3f, 6f));
                }
            village.VersObjet("Pentes_MaisonsIsolees", parent, Maillages, Chaux, false);
            jardins.VersObjet("Pentes_JardinsEtVergers", parent, Maillages, Verdure, false);

            // --- des barques de pêche à voile latine dans le golfe (visibles depuis les belvédères)
            var coques = new MaillageSB(); var voiles = new MaillageSB();
            foreach (var (bx, bz, cap) in new[] { (190f, -120f, 30f), (260f, 40f, 200f), (330f, -260f, 75f), (150f, -330f, 120f), (420f, -60f, 10f) })
            {
                coques.Boite(new Vector2(bx, bz), new Vector2(2.2f, 7f), cap, L.NiveauMer - 0.4f, L.NiveauMer + 0.9f);
                voiles.Boite(new Vector2(bx, bz), new Vector2(0.1f, 5f), cap, L.NiveauMer + 0.9f, L.NiveauMer + 7f);
            }
            coques.VersObjet("Golfe_Barques", parent, Maillages, Bois, false);
            voiles.VersObjet("Golfe_VoilesLatines", parent, Maillages, Mat("SB_BO_Voile", "#EFE6D2", 0.1f), false);

            // --- la côte et les montagnes du golfe de Tunis (taille apparente fidèle, distance et hauteur × 0,3)
            // azimut depuis le nord, dans le sens horaire ; altitudes arrondies, à vérifier sur carte topographique
            Massif(parent, "Montagne_BouKornine", 180f, 19000f, new[] { (-0.55f, 576f, 900f), (0.45f, 540f, 800f), (0f, 470f, 1300f) }); // les « deux cornes »
            Massif(parent, "Montagnes_DuGolfe_Sud", 200f, 30000f, new[] { (-6f, 380f, 4000f), (0f, 795f, 3000f), (5f, 420f, 4500f) });
            Massif(parent, "Presquile_CapBon", 120f, 45000f, new[] { (-14f, 300f, 7000f), (-5f, 637f, 6000f), (6f, 450f, 7000f), (15f, 250f, 8000f) });
            Massif(parent, "Cote_Carthage_LaGoulette", 235f, 6000f, new[] { (-3f, 25f, 2500f), (0f, 40f, 2000f), (3f, 20f, 2500f) });
        }

        /// <summary>
        /// Massif lointain : une grille déformée par des « bosses » gaussiennes. Chaque bosse = (décalage latéral en km,
        /// hauteur réelle en m, rayon réel en m). Distances et hauteurs réduites par <see cref="EchelleLointaine"/>.
        /// </summary>
        static void Massif(Transform parent, string nom, float azimut, float distanceReelle, (float km, float h, float r)[] bosses)
        {
            float k = EchelleLointaine;
            Vector3 dir = new Vector3(Mathf.Sin(azimut * Mathf.Deg2Rad), 0, Mathf.Cos(azimut * Mathf.Deg2Rad));
            Vector3 lat = new Vector3(dir.z, 0, -dir.x);
            Vector3 centre = dir * distanceReelle * k;
            float demiLargeur = bosses.Max(b => Mathf.Abs(b.km) * 1000f + b.r * 2.2f) * k;
            float demiProf = bosses.Max(b => b.r) * 2.2f * k;
            const int NU = 60, NV = 16;
            var v = new Vector3[(NU + 1) * (NV + 1)];
            for (int j = 0; j <= NV; j++)
                for (int i = 0; i <= NU; i++)
                {
                    float u = Mathf.Lerp(-demiLargeur, demiLargeur, i / (float)NU), w = Mathf.Lerp(-demiProf, demiProf, j / (float)NV);
                    Vector3 p = centre + lat * u + dir * w;
                    float h = 0;
                    foreach (var b in bosses)
                    {
                        float du = u - b.km * 1000f * k, r = b.r * k;
                        h = Mathf.Max(h, b.h * k * Mathf.Exp(-(du * du + w * w) / (r * r)));
                    }
                    h += Mathf.PerlinNoise(p.x * 0.004f, p.z * 0.004f) * 6f * k * (h > 1 ? 1 : 0);
                    v[j * (NU + 1) + i] = new Vector3(p.x, L.NiveauMer - 3f + h, p.z);
                }
            var tri = new List<int>();
            for (int j = 0; j < NV; j++)
                for (int i = 0; i < NU; i++)
                {
                    int a = j * (NU + 1) + i, b2 = a + 1, c = a + NU + 1, d = c + 1;
                    tri.AddRange(new[] { a, c, b2, b2, c, d });
                }
            var m = new Mesh { name = nom, vertices = v };
            m.SetTriangles(tri, 0);
            // orientation : les faces doivent regarder vers le haut
            if (Vector3.Dot(Vector3.Cross(v[NU + 1] - v[0], v[1] - v[0]), Vector3.up) < 0) { tri.Reverse(); m.SetTriangles(tri, 0); }
            m.RecalculateNormals(); m.RecalculateBounds();
            m = MaillageSB.Enregistrer(m, Maillages, nom);
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Montagne; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ==================================================================== lumière, ciel, post-traitement (provisoires)
        /// <summary>Soleil de fin de matinée : haut (55°) et au sud-est, comme vers 11 h au printemps.</summary>
        public static readonly Quaternion RotationSoleil = Quaternion.Euler(55f, -40f, 0f);

        static void ConstruireEclairage(Transform parent)
        {
            var soleilGo = Groupe("Soleil", parent, Vector3.up * 50f); soleilGo.rotation = RotationSoleil;
            var soleil = soleilGo.gameObject.AddComponent<Light>();
            soleil.type = LightType.Directional; soleil.color = new Color(1f, 0.96f, 0.9f); soleil.intensity = 2.6f;
            soleil.shadows = LightShadows.Soft; soleil.shadowStrength = 0.85f;
            soleilGo.gameObject.AddComponent<UniversalAdditionalLightData>();

            var ciel = new Material(Shader.Find("Skybox/Procedural")) { name = "SKY_SidiBou_FinDeMatinee" };
            ciel.SetFloat("_SunSize", 0.04f); ciel.SetFloat("_SunSizeConvergence", 5f);
            ciel.SetFloat("_AtmosphereThickness", 0.85f);
            ciel.SetColor("_SkyTint", new Color(0.42f, 0.6f, 0.88f));
            ciel.SetColor("_GroundColor", new Color(0.55f, 0.62f, 0.68f));
            ciel.SetFloat("_Exposure", 1.25f);
            MedinaAssetUtil.EnsureFolder(DossierReglages);
            string cheminCiel = $"{DossierReglages}/SKY_SidiBou_FinDeMatinee.mat";
            AssetDatabase.DeleteAsset(cheminCiel); AssetDatabase.CreateAsset(ciel, cheminCiel);

            RenderSettings.skybox = ciel; RenderSettings.sun = soleil;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // beaucoup de lumière renvoyée par les murs blancs : ambiance claire et légèrement bleutée (ciel)
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.78f, 0.76f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.58f, 0.52f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            // brume légère sur l'horizon (les montagnes s'estompent)
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00011f; RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.9f);

            var vol = Groupe("Volume_Global", parent).gameObject.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1;
            string chemin = $"{DossierReglages}/VP_SidiBou_Blockout.asset";
            AssetDatabase.DeleteAsset(chemin);
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, chemin);
            T Ajout<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            Ajout<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var ca = Ajout<ColorAdjustments>(); ca.postExposure.Override(-0.1f); ca.saturation.Override(8f); ca.contrast.Override(6f);
            var bl = Ajout<Bloom>(); bl.threshold.Override(1.1f); bl.intensity.Override(0.25f);
            EditorUtility.SetDirty(p);
            vol.sharedProfile = p;
        }

        // ==================================================================== caméras
        static CinemachineCamera CamFixe(Transform parent, string nom, Vector3 pos, Vector3 vise, float fov, int priorite)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vise - pos));
            var cam = go.AddComponent<CinemachineCamera>(); cam.Priority = priorite;
            var lens = cam.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.2f; lens.FarClipPlane = 16000f; cam.Lens = lens;
            return cam;
        }

        static void ConstruireCameras(Transform cams)
        {
            var main = new GameObject("Main Camera"); main.transform.SetParent(cams, false); main.tag = "MainCamera";
            main.transform.position = new Vector3(-48f, 3f, -56f);
            var cam = main.AddComponent<Camera>(); cam.nearClipPlane = 0.2f; cam.farClipPlane = 16000f; cam.fieldOfView = 50f;
            var data = main.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            main.AddComponent<AudioListener>();
            main.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.4f);

            // Caméras de référence : cadrages des vues classiques du vrai village, pour comparer à chaque phase.
            // Priorité -10 : elles ne prennent jamais la main en jeu.
            var refs = Groupe("_RefCams", cams);
            // la vue « carte postale » depuis les terrasses du belvédère : gradins, toits blancs, golfe et cap Bon
            CamFixe(refs, "RefCam_Panorama", new Vector3(50.5f, 15.4f, 30.4f), new Vector3(100f, -30f, -55f), 64f, -10);
            // la cour intérieure vue depuis l'arc d'entrée
            CamFixe(refs, "RefCam_Cour", new Vector3(-35.6f, 11.0f, 40.4f), new Vector3(-45f, 9.6f, 39.2f), 72f, -10);
            // la rue principale vue d'en bas, qui monte entre les boutiques
            CamFixe(refs, "RefCam_Souk", new Vector3(-48.6f, 1.75f, -51f), new Vector3(-40f, 3.6f, -28f), 55f, -10);
        }

        // ==================================================================== gameplay : joueur, zones de caméra, marqueurs
        static void ConstruireGameplay(Transform jeu, Transform cams)
        {
            var systemes = Groupe("Systemes", jeu);
            systemes.gameObject.AddComponent<InputReader>();
            var directeur = systemes.gameObject.AddComponent<CameraDirector>();

            var spawn = Groupe("PlayerSpawn", jeu, new Vector3(-50f, 0f, -62.2f));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Player_Voyageur.prefab") ?? TravellerCharacterBuilder.Prefab();
            var joueur = (GameObject)PrefabUtility.InstantiatePrefab(prefab, jeu);
            joueur.name = "Player_Voyageur";
            joueur.transform.SetPositionAndRotation(spawn.position, Quaternion.identity); // il sort de la porte en marchant vers le nord
            directeur.player = joueur.transform;
            directeur.lookTarget = joueur.transform.Find("CameraTarget");

            // zones de caméra fixes (une par tronçon et par aire) : cadrages provisoires, retravaillés en phase 7
            var zones = Groupe("Zones", cams);
            foreach (var t in L.Troncons)
            {
                Vector3 bas = t.a.y <= t.b.y ? t.a : t.b, haut = t.a.y <= t.b.y ? t.b : t.a;
                Vector3 d = haut - bas; d.y = 0; float len = d.magnitude; d /= len;
                Vector3 pos = bas - d * 2.5f + Vector3.up * 3.4f + new Vector3(d.z, 0, -d.x) * 0.6f;
                if (!L.Praticable(new Vector2(pos.x, pos.z), 0f, out _)) pos = bas + d * 0.4f + Vector3.up * 3.4f; // la caméra resterait dans une façade
                if (t.jetee) pos = t.a + new Vector3(-2f, 4f, -6f);
                Zone(zones, t.nom, (t.a + t.b) * 0.5f + Vector3.up * 2f, Quaternion.LookRotation(d), new Vector3(t.largeur + 1.5f, 7f, len + 1.5f), 0, pos, haut + Vector3.up * 1f, 55f);
            }
            foreach (var a in L.Aires)
            {
                var r = a.Rect;
                Vector3 coin = new Vector3(r.xMax - 0.8f, a.centre.y + 4.5f, r.yMax - 0.8f), vise = a.centre + Vector3.up; // en retrait des façades
                if (a.nom.StartsWith("Z5_Terrasse")) { coin = new Vector3(r.xMin + 0.5f, a.centre.y + 3.2f, r.yMax - 0.5f); vise = new Vector3(r.xMax + 40f, a.centre.y - 12f, r.yMin - 10f); }
                if (a.nom == "Z1_Arrivee") { coin = new Vector3(-48f, 3.4f, -57.5f); vise = new Vector3(-50f, 1.0f, -63f); }
                if (a.nom == "Z6_PalierDuRocher") { coin = new Vector3(78f, L.NiveauMer + 4.2f, -19.5f); vise = new Vector3(71.5f, L.NiveauMer + 4.5f, -10f); }
                if (a.nom == "Z6_Crique") { coin = new Vector3(70.5f, L.NiveauMer + 6f, -14.5f); vise = new Vector3(88f, L.NiveauMer + 0.5f, -26f); }
                Zone(zones, a.nom, a.centre + Vector3.up * 2f, Quaternion.identity, new Vector3(r.width + 1f, 7f, r.height + 1f), 1, coin, vise, 58f);
            }
            // moments de cinéma (priorité haute) : la première vue sur le golfe, et la crique vue d'en haut
            Zone(zones, "Cinema_PremiereVueSurLeGolfe", new Vector3(43f, 16f, 24f), Quaternion.identity, new Vector3(4f, 7f, 14f), 3,
                new Vector3(38f, 16.1f, 18.3f), new Vector3(140f, -40f, -45f), 62f); // sous la hauteur des treilles : rien ne masque le golfe
            Zone(zones, "Cinema_LaCriqueVueDEnHaut", new Vector3(64.2f, 2.2f, -16f), Quaternion.identity, new Vector3(4.6f, 7f, 6f), 3,
                new Vector3(60.6f, 4.8f, -11.5f), new Vector3(84f, L.NiveauMer, -25f), 60f);

            // passages avec fondu (escalier de la falaise)
            var passages = Groupe("Passages", jeu);
            foreach (var p in L.Passages)
            {
                var go = Groupe(p.nom, passages, p.depart);
                var arrivee = Groupe("Arrivee", go, p.arrivee); arrivee.rotation = Quaternion.Euler(0, p.capArrivee, 0);
                var pf = go.gameObject.AddComponent<PassageFondu>();
                pf.destination = arrivee; pf.promptText = p.invite; pf.range = 2.2f; pf.maxFacingAngle = 180f;
            }

            // marqueurs vides des futurs défis et de la future porte (repère visible dans l'éditeur seulement)
            var marqueurs = Groupe("Marqueurs", jeu);
            PoserMarqueur(marqueurs, "ChallengeSpot_01", new Vector3(-21f, 4.85f, -21f), 300f, "Zone 3 : ruelle des artisans, devant l'atelier du potier", Marqueur);
            PoserMarqueur(marqueurs, "ChallengeSpot_02", new Vector3(-8f, 8f, 18.5f), 0f, "Zone 4 : la place, au pied des marches du café", Marqueur);
            PoserMarqueur(marqueurs, "ChallengeSpot_03", new Vector3(49f, 12.6f, 26f), 90f, "Zone 5 : le belvédère, gradin 1, face au golfe", Marqueur);
            PoserMarqueur(marqueurs, "ChallengeSpot_04", new Vector3(-41.5f, 9.4f, 42f), 270f, "Zone 2 : la cour intérieure de la maison", Marqueur);
            PoserMarqueur(marqueurs, "NextDoorSpot", new Vector3(30f, 15.6f, 53.8f), 180f, "Future porte du niveau suivant, au fond de l'impasse du phare", MarqueurPorte);
            foreach (var v in L.PointsDeVue)
            {
                var go = Groupe(v.nom, marqueurs, v.pos);
                go.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(v.regard - v.pos, Vector3.up));
                Groupe("Regard", go, v.regard);
                Rapport.AppendLine($"Point de vue {v.nom} ({L.NomsZones[v.zone]})");
            }

            // parcours de test : les étapes, dans l'ordre, que le test automatique fait parcourir au personnage
            var route = Groupe("ParcoursDeTest", jeu);
            var etapes = new (string nom, Vector3 pos)[]
            {
                ("Etape_01_Z1_LaTrouee", new Vector3(-47.6f, 0f, -61f)),
                ("Etape_02_Z1_BasDeLaRue", new Vector3(-46.6f, 1.2f, -44f)),
                ("Etape_03_Z2_PlacetteDuPuits", new Vector3(-64.5f, 2f, -26.5f)),
                ("Etape_04_Z3_RuePrincipale", new Vector3(-38f, 3.3f, -25f)),
                ("Etape_05_Z3_RuelleDesArtisans", new Vector3(-16f, 5f, -17f)),
                ("Etape_06_Z4_LaPlace", new Vector3(-6f, 8f, 20f)),
                ("Etape_07_Z4_PalierDuCafe", new Vector3(-6f, 11.2f, 36.5f)),
                ("Etape_08_Z2_CourDeLaMaison", new Vector3(-42f, 9.4f, 41.5f)),
                ("Etape_09_Z2_ImpasseDeLaPlace", new Vector3(12f, 7.4f, 2.5f)),
                ("Etape_10_Z5_PremiereVue", new Vector3(44f, 14f, 24f)),
                ("Etape_11_Z5_DernierGradin", new Vector3(65.5f, 9.8f, 24f)),
                ("Etape_12_Z2_ImpasseDuPhare", new Vector3(30f, 15.6f, 52f)),
                ("Etape_13_Z6_PalierEnSurplomb", new Vector3(64f, 0.2f, -16.5f)),
                ("Etape_14_Passage_VersLaCrique", new Vector3(63.8f, 0.2f, -17.6f)),
                ("Etape_15_Z6_BoutDeLaJetee", new Vector3(97.5f, L.NiveauMer + 0.9f, -23f)),
                ("Etape_16_Z6_Cabane", new Vector3(77f, L.NiveauMer + 1f, -24f)),
                ("Etape_17_Passage_VersLeVillage", new Vector3(70.3f, L.NiveauMer + 3.5f, -8.9f)),
                ("Etape_18_Z4_RetourALaPlace", new Vector3(-2f, 8f, 16f)),
            };
            foreach (var (n, p) in etapes) Groupe(n, route, p);
        }

        static void Zone(Transform parent, string nom, Vector3 centre, Quaternion rot, Vector3 taille, int priorite, Vector3 posCam, Vector3 vise, float fov)
        {
            var z = new GameObject("Zone_" + nom, typeof(BoxCollider));
            z.transform.SetParent(parent, false); z.transform.SetPositionAndRotation(centre, rot); z.layer = 2;
            var box = z.GetComponent<BoxCollider>(); box.isTrigger = true; box.size = taille;
            var zone = z.AddComponent<CameraZone>(); zone.priority = priorite;
            var cam = CamFixe(z.transform, "CM_Zone_" + nom, posCam, vise, fov, 1);
            var comp = cam.gameObject.AddComponent<CinemachineRotationComposer>();
            comp.Damping = new Vector2(1.1f, 0.9f);
            var cs = comp.Composition; cs.DeadZone.Enabled = true; cs.DeadZone.Size = new Vector2(0.28f, 0.22f);
            cs.HardLimits.Enabled = true; cs.HardLimits.Size = new Vector2(0.75f, 0.7f); comp.Composition = cs;
            comp.CenterOnActivate = false;
            zone.zoneCamera = cam;
        }

        static void PoserMarqueur(Transform parent, string nom, Vector3 pos, float lacet, string note, Material m)
        {
            var go = Groupe(nom, parent, pos); go.rotation = Quaternion.Euler(0, lacet, 0);
            var repere = MedinaKit.Cylinder("Repere_EditeurSeulement", go, 0.18f, 2.4f, m, new Vector3(0, 1.2f, 0));
            repere.tag = "EditorOnly"; // retiré automatiquement des builds
            repere.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(repere, 0);
            var fleche = MedinaKit.Cube("Repere_Direction", go, new Vector3(0.12f, 0.12f, 0.9f), m, new Vector3(0, 0.15f, 0.45f));
            fleche.tag = "EditorOnly"; GameObjectUtility.SetStaticEditorFlags(fleche, 0);
            Rapport.AppendLine($"Marqueur {nom} {pos} : {note}");
        }

        // ==================================================================== NavMesh (futurs PNJ)
        static void ConstruireNavMesh(Transform parent)
        {
            var surface = parent.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << 2); // sans les volumes de caméra (Ignore Raycast)
            surface.BuildNavMesh();
            MedinaAssetUtil.EnsureFolder(DossierNavMesh);
            string chemin = $"{DossierNavMesh}/NavMesh_SidiBou.asset";
            AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(surface.navMeshData, chemin);
            EditorUtility.SetDirty(surface);
        }

        /// <summary>Vérifie sur le NavMesh que chaque étape du parcours est reliée à la précédente (les passages à fondu sont sautés).</summary>
        public static string VerifierNavMesh()
        {
            var sb = new StringBuilder("== NavMesh : parcours des six zones\n");
            var tri = NavMesh.CalculateTriangulation();
            sb.AppendLine($"   {tri.vertices.Length} sommets, {tri.indices.Length / 3} triangles");
            var route = GameObject.Find("ParcoursDeTest");
            var depart = GameObject.Find("PlayerSpawn");
            if (route == null || depart == null) return sb.AppendLine("   parcours ou PlayerSpawn introuvable").ToString();
            Vector3 prec = depart.transform.position; int ok = 0, total = 0; float totalM = 0;
            foreach (Transform e in route.transform)
            {
                total++;
                if (e.name.Contains("Passage"))
                {
                    var pf = Object.FindObjectsByType<PassageFondu>().OrderBy(p => Vector3.Distance(p.transform.position, e.position)).FirstOrDefault();
                    bool okP = pf != null && pf.destination != null && Vector3.Distance(pf.transform.position, e.position) < 1f && NavMesh.SamplePosition(pf.destination.position, out _, 1.5f, NavMesh.AllAreas);
                    sb.AppendLine($"   {e.name} : {(okP ? "OK (passage à fondu)" : "ÉCHEC passage")}");
                    if (okP) { ok++; prec = pf.destination.position; }
                    continue;
                }
                if (!NavMesh.SamplePosition(prec, out var h0, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(e.position, out var h1, 2f, NavMesh.AllAreas))
                { sb.AppendLine($"   {e.name} : hors NavMesh"); prec = e.position; continue; }
                var path = new NavMeshPath();
                NavMesh.CalculatePath(h0.position, h1.position, NavMesh.AllAreas, path);
                float len = 0; for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                bool complet = path.status == NavMeshPathStatus.PathComplete;
                if (complet) { ok++; totalM += len; }
                sb.AppendLine($"   {e.name} : {(complet ? "OK" : "ÉCHEC " + path.status)}, {len:0} m");
                prec = e.position;
            }
            sb.AppendLine($"   => {ok}/{total} étapes reliées, {totalM:0} m de marche au total");
            return sb.ToString();
        }

        static void AjouterAuxBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }
    }
}

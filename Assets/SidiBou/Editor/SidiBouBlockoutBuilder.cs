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
        static Material Muret => Mat("SB_BO_Muret", "#E3DED3", 0.1f);
        static Material Bois => Mat("SB_BO_Bois", "#77604A", 0.15f);
        static Material Marqueur => Mat("SB_BO_Marqueur", "#E8452C", 0.3f);
        static Material MarqueurPorte => Mat("SB_BO_MarqueurPorte", "#F2B632", 0.3f);

        // ==================================================================== point d'entrée
        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Construire le blockout (Phase 1)", priority = 40)]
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
            if (d > 0) h = Mathf.Lerp(h, L.NiveauMer - 6f, Mathf.SmoothStep(0, 1, d / largeur));
            if (L.Praticable(new Vector2(x, z), 1.5f, out float hp)) h = Mathf.Min(h, hp - 0.6f);
            return h;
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
                for (int i = 0; i <= n; i++) _pointsRelief.Add(Vector3.Lerp(t.a, t.b, i / (float)n));
            }
            foreach (var a in L.Aires)
            {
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
            var parZone = new Dictionary<string, (MaillageSB rampes, MaillageSB marches)>();
            (MaillageSB rampes, MaillageSB marches) Z(string z) { if (!parZone.TryGetValue(z, out var p)) parZone[z] = p = (new MaillageSB(), new MaillageSB()); return p; }
            int nbMarches = 0;
            foreach (var t in L.Troncons)
            {
                var (rampes, marches) = Z(t.zone);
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
                // disques (octogones) aux extrémités : pas de trou dans les virages
                foreach (var nd in new[] { t.a, t.b })
                {
                    var oct = new List<Vector3>();
                    for (int i = 0; i < 8; i++) { float ang = (i + 0.5f) * Mathf.PI / 4f; oct.Add(nd + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (t.largeur * 0.5f)); }
                    rampes.Dalle(oct, nd.y - 2.5f);
                }
            }
            foreach (var a in L.Aires)
            {
                var r = a.Rect; float y = a.centre.y;
                Z(a.zone).rampes.Dalle(new[] { new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y, r.yMin), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMin, y, r.yMax) }, y - 3f);
            }
            foreach (var kv in parZone)
            {
                kv.Value.rampes.VersObjet($"Sol_Zone{kv.Key}_Paves", parent, Maillages, Sol, true);
                if (kv.Value.marches.NombreSommets > 0) kv.Value.marches.VersObjet($"Sol_Zone{kv.Key}_Marches", parent, Maillages, Marches, true);
            }
            Rapport.AppendLine($"Sols : {L.Troncons.Count} tronçons, {L.Aires.Count} aires, {nbMarches} marches (contremarche ≈ {Contremarche * 100:0} cm).");
        }

        static void ConstruireMurets(Transform parent)
        {
            var mb = new MaillageSB();
            foreach (var m in L.Murets)
            {
                Vector3 d = (m.b - m.a); d.y = 0; float len = d.magnitude; d /= len;
                Vector3 c = (m.a + m.b) * 0.5f;
                float lacet = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                mb.Boite(new Vector2(c.x, c.z), new Vector2(0.4f, len), lacet, m.a.y - 2.5f, m.a.y + m.hauteur);
            }
            mb.VersObjet("Murets_Terrasses", parent, Maillages, Muret, true);
            Rapport.AppendLine($"Murets : {L.Murets.Count} (hauteur 1 m : la vue reste libre, le joueur ne passe pas).");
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

        struct Bord { public string zone, nom; public Vector3 debut, dir, dehors; public float longueur, yDebut, yFin, hauteurFixe; public bool souk; }

        static IEnumerable<Bord> Bords()
        {
            foreach (var t in L.Troncons)
            {
                Vector3 d = t.b - t.a; d.y = 0; float len = d.magnitude; d /= len;
                Vector3 droite = new Vector3(d.z, 0, -d.x);
                bool souk = t.nom.StartsWith("B_RueDuSouk");
                if (t.batiD) yield return new Bord { zone = t.zone, nom = t.nom + "_D", debut = t.a + droite * t.largeur * 0.5f, dir = d, dehors = droite, longueur = len, yDebut = t.a.y, yFin = t.b.y, souk = souk };
                if (t.batiG) yield return new Bord { zone = t.zone, nom = t.nom + "_G", debut = t.a - droite * t.largeur * 0.5f, dir = d, dehors = -droite, longueur = len, yDebut = t.a.y, yFin = t.b.y, souk = souk };
            }
            foreach (var a in L.Aires)
            {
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
            var parZone = new Dictionary<string, MaillageSB>();
            MaillageSB Z(string z) => parZone.TryGetValue(z, out var m) ? m : parZone[z] = new MaillageSB();
            var boutiques = new MaillageSB(); var portes = new MaillageSB();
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
                        string cote = b.nom.EndsWith("_D") ? "droite" : "gauche";
                        boutiquesParCote[cote] = boutiquesParCote.TryGetValue(cote, out var nb) ? nb + 1 : 1;
                    }
                    else if (front >= 2.5f && _rng.NextDouble() < 0.45)
                    {
                        portes.Boite(new Vector2(mf.x, mf.z), new Vector2(0.08f, 1.25f), lacet, yMin, yMin + 2.2f);
                        nbPortes++;
                    }
                    s += front;
                }
            }
            foreach (var kv in parZone) kv.Value.VersObjet($"Bati_Zone{kv.Key}", parent, Maillages, Chaux, true);
            boutiques.VersObjet("Bati_OuverturesBoutiques", parent, Maillages, Boutique, false, false);
            portes.VersObjet("Bati_PortesBleues", parent, Maillages, BleuPorte, false, false);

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
            Rapport.AppendLine($"Bâti : {nbMaisons} maisons sur rue, {nbCellules} cellules de remplissage, {nbPortes} portes bleues provisoires.");
            Rapport.AppendLine($"Souk : {boutiquesParCote.GetValueOrDefault("gauche")} boutiques côté gauche, {boutiquesParCote.GetValueOrDefault("droite")} côté droit (objectif 8 à 12).");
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
            // --- zone A : la porte bleue d'arrivée, dans le mur sud de la placette (le joueur en sort)
            var a = Groupe("A_PorteBleueArrivee", parent, new Vector3(-50f, 0f, -64f));
            Cube("Encadrement", a, new Vector3(0, 1.35f, -0.05f), new Vector3(1.9f, 2.7f, 0.12f), Pierre, 0, false);
            Cube("Porte", a, new Vector3(0, 1.1f, -0.13f), new Vector3(1.3f, 2.2f, 0.1f), BleuPorte, 0, false);

            // --- zone C : la place
            var c = Groupe("C_Place", parent);
            // mosquée et minaret de la zaouïa (non accessibles : on les regarde de la place, avec respect)
            Cube("Mosquee_Zaouia_Volume", c, new Vector3(-13.75f, 8f + 3f - 3f, 33f), new Vector3(6.5f, 12f, 10f), Chaux);
            Cube("Minaret_Fut", c, new Vector3(-13.5f, 8f + 8.5f, 30.5f), new Vector3(3.2f, 17f, 3.2f), Chaux);
            Cube("Minaret_Lanternon", c, new Vector3(-13.5f, 8f + 18.2f, 30.5f), new Vector3(2.1f, 2.4f, 2.1f), Chaux);
            Cube("Minaret_Balcon", c, new Vector3(-13.5f, 8f + 17.1f, 30.5f), new Vector3(3.6f, 0.25f, 3.6f), Chaux);
            // coupole blanche à l'angle nord-est de la place
            Cube("Coupole_Socle", c, new Vector3(6.7f, 8f + 2.2f - 1f, 27f), new Vector3(5f, 6.4f, 5f), Chaux);
            MedinaKit.Sphere("Coupole_Dome", c, 2.3f, Chaux, new Vector3(6.7f, 8f + 5.2f, 27f), new Vector3(1f, 0.85f, 1f));
            // grand palmier
            MedinaKit.Cylinder("Palmier_Stipe", c, 0.22f, 11f, Bois, new Vector3(-1f, 8f + 5.5f, 16.5f), new Vector3(0, 0, 3f)).AddComponent<CapsuleCollider>();
            MedinaKit.Sphere("Palmier_Couronne", c, 2.6f, Verdure, new Vector3(-0.7f, 8f + 11.2f, 16.5f), new Vector3(1.6f, 0.55f, 1.6f));
            // porte cloutée à arc dans un encadrement de pierre beige (mur ouest de la place)
            var pc = Groupe("C_PorteCloutee_ArcDePierre", c, new Vector3(-14f, 8f, 19f));
            pc.rotation = Quaternion.Euler(0, 90f, 0); // face à l'est, vers la place
            Cube("Encadrement_Pierre", pc, new Vector3(0, 1.75f, 0.05f), new Vector3(2.6f, 3.5f, 0.2f), Pierre, 0, false);
            Cube("Arc_Pierre", pc, new Vector3(0, 3.35f, 0.02f), new Vector3(2.0f, 0.5f, 0.24f), Pierre, 0, false);
            Cube("Porte_Bleue_Cloutee", pc, new Vector3(0, 1.4f, -0.08f), new Vector3(1.6f, 2.8f, 0.1f), BleuPorte, 0, false);
            // porte du café de la place, en haut des marches
            Cube("C_PorteDuCafeDeLaPlace", c, new Vector3(-6f, 11.2f + 1.2f, 38f - 0.05f), new Vector3(1.8f, 2.4f, 0.12f), Bois, 0, false);
            // un premier bougainvillier (masse magenta) au-dessus d'un mur de la place
            MedinaKit.Sphere("Bougainvillier_Place", c, 1.6f, Magenta, new Vector3(3.8f, 8f + 3.6f, 15f), new Vector3(0.6f, 1.2f, 2.2f));

            // --- zone D : repères du café (parasols et tables en blocs)
            var d = Groupe("D_Cafe", parent);
            float[] xs = { 35f, 45f, 53f, 60f, L.BordFalaiseX }; float[] ys = { 14f, 12.6f, 11.2f, 9.8f };
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 3; k++)
                {
                    float x = Mathf.Lerp(xs[i] + 2f, xs[i + 1] - 2f, 0.5f), z = 23f + k * 3.6f;
                    MedinaKit.Cylinder($"Parasol_{i}_{k}", d, 0.03f, 2.3f, Bois, new Vector3(x, ys[i] + 1.15f, z));
                    MedinaKit.Cylinder($"Parasol_{i}_{k}_Toile", d, 1.2f, 0.08f, BleuClair, new Vector3(x, ys[i] + 2.3f, z));
                    Cube($"Table_{i}_{k}", d, new Vector3(x, ys[i] + 0.35f, z), new Vector3(0.7f, 0.7f, 0.7f), Chaux);
                }

            // --- zone E : la maison traditionnelle
            var e = Groupe("E_Maison", parent);
            var arc = Groupe("E_ArcEtGrille", e, new Vector3(-34f, 9.4f, 40f));
            arc.rotation = Quaternion.Euler(0, 90f, 0);
            Cube("Arc_Pierre", arc, new Vector3(0, 3.1f, 0), new Vector3(3.2f, 0.6f, 0.5f), Pierre, 0, false);
            Cube("Grille_FerForge", arc, new Vector3(0, 1.4f, 0.0f), new Vector3(2.4f, 2.8f, 0.03f), BleuClair, 0, false);
            MedinaKit.Sphere("Petite_Coupole", e, 1.8f, Chaux, new Vector3(-43f, 9.4f + 6.8f, 47.5f), new Vector3(1f, 0.8f, 1f));
            MedinaKit.Cylinder("Puits", e, 0.55f, 0.8f, Pierre, new Vector3(-41.5f, 9.4f + 0.4f, 40f)).AddComponent<CapsuleCollider>();
            MedinaKit.Sphere("Arbre_Cour", e, 2.2f, Verdure, new Vector3(-44.5f, 9.4f + 4.5f, 37.5f), new Vector3(1f, 0.9f, 1f));
            MedinaKit.Cylinder("Arbre_Cour_Tronc", e, 0.18f, 3.4f, Bois, new Vector3(-44.5f, 9.4f + 1.7f, 37.5f)).AddComponent<CapsuleCollider>();
        }

        // ==================================================================== arrière-plan non jouable
        static void ConstruireArrierePlan(Transform parent)
        {
            // --- la mer (plan unique, très grand)
            var mer = MedinaKit.Mesh("Mer_Golfe", parent, MedinaKit.CubeMesh, Mer, new Vector3(0, L.NiveauMer - 0.5f, 0), null, new Vector3(60000f, 1f, 60000f), false, false);
            mer.GetComponent<MeshRenderer>().receiveShadows = true;

            // --- le reste du village sur les pentes (volumes simples, sans collision)
            var village = new MaillageSB(); var jardins = new MaillageSB(); int nb = 0;
            for (float x = -230f; x < 95f; x += 11f)
                for (float z = -230f; z < 180f; z += 11f)
                {
                    float px = x + Alea(-3f, 3f), pz = z + Alea(-3f, 3f);
                    var r = L.EmpriseVillage;
                    if (px > r.xMin - 6 && px < r.xMax + 2 && pz > r.yMin - 6 && pz < r.yMax + 6) continue;
                    float h = AltitudeTerrain(px, pz);
                    if (h < L.NiveauMer + 4f) continue;
                    float pente = Mathf.Abs(AltitudeTerrain(px + 4f, pz) - h) + Mathf.Abs(AltitudeTerrain(px, pz + 4f) - h);
                    if (pente > 5f) continue; // falaise : pas de maison
                    double tirage = _rng.NextDouble();
                    if (tirage < 0.62)
                    {
                        float l = Alea(6f, 11f), p = Alea(6f, 11f), haut = _rng.NextDouble() < 0.6 ? 3.8f : 7f;
                        village.Boite(new Vector2(px, pz), new Vector2(l, p), Alea(-12f, 12f), h - 5f, h + haut);
                        nb++;
                    }
                    else if (tirage < 0.85)
                        jardins.Boite(new Vector2(px, pz), new Vector2(Alea(4f, 7f), Alea(4f, 7f)), Alea(0, 90f), h - 1f, h + Alea(3f, 6f));
                }
            village.VersObjet("Village_Pentes", parent, Maillages, Chaux, false);
            jardins.VersObjet("Village_Jardins", parent, Maillages, Verdure, false);

            // --- le phare au sommet de la colline, au nord (repère lointain)
            float hp = AltitudeTerrain(45f, 110f);
            MedinaKit.Cylinder("Phare_Tour", parent, 2.2f, 18f, Chaux, new Vector3(45f, hp + 9f, 110f));
            MedinaKit.Cylinder("Phare_Lanterne", parent, 1.5f, 2.5f, BleuClair, new Vector3(45f, hp + 19.2f, 110f));

            // --- le port de plaisance, en contrebas au sud-est : digues, pontons, bateaux
            var port = new MaillageSB(); var coques = new MaillageSB();
            float y = L.NiveauMer;
            port.Boite(new Vector2(75f, -160f), new Vector2(110f, 8f), 0f, y - 4f, y + 2.2f);   // digue sud
            port.Boite(new Vector2(128f, -128f), new Vector2(8f, 70f), 0f, y - 4f, y + 2.2f);   // digue est
            port.Boite(new Vector2(40f, -105f), new Vector2(60f, 12f), -20f, y - 4f, y + 1.5f); // quai
            for (int i = 0; i < 4; i++)
            {
                float px = 55f + i * 16f;
                port.Boite(new Vector2(px, -132f), new Vector2(2.2f, 36f), 0f, y - 1f, y + 0.6f); // ponton
                for (int k = 0; k < 6; k++)
                    foreach (var cote in new[] { -1f, 1f })
                        if (_rng.NextDouble() < 0.75)
                            coques.Boite(new Vector2(px + cote * 3.4f, -147f + k * 5.5f), new Vector2(Alea(2.4f, 3.2f), Alea(7f, 11f)), 90f + Alea(-3f, 3f), y - 0.4f, y + Alea(1.0f, 1.8f));
            }
            port.VersObjet("Port_DiguesEtPontons", parent, Maillages, Pierre, false);
            coques.VersObjet("Port_Bateaux", parent, Maillages, Mat("SB_BO_Coques", "#F4F3EF", 0.5f), false);

            // --- la côte et les montagnes du golfe de Tunis (taille apparente fidèle, distance et hauteur × 0,3)
            // azimut depuis le nord, dans le sens horaire ; sources : cartes topographiques usuelles (valeurs arrondies)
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
            // la vue « carte postale » depuis le haut des terrasses : gradins, toits blancs, golfe, port et cap Bon
            CamFixe(refs, "RefCam_Panorama", new Vector3(50.5f, 15.4f, 30.4f), new Vector3(100f, -30f, -55f), 64f, -10);
            // la cour intérieure vue depuis l'arc d'entrée
            CamFixe(refs, "RefCam_Cour", new Vector3(-35.6f, 11.0f, 40.4f), new Vector3(-45f, 9.6f, 39.2f), 72f, -10);
            // la rue du souk vue d'en bas, qui monte entre les boutiques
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

            // zones de caméra fixes (provisoires, une par tronçon et par aire) : de quoi parcourir le blockout
            var zones = Groupe("Zones", cams);
            foreach (var t in L.Troncons)
            {
                Vector3 bas = t.a.y <= t.b.y ? t.a : t.b, haut = t.a.y <= t.b.y ? t.b : t.a;
                Vector3 d = haut - bas; d.y = 0; float len = d.magnitude; d /= len;
                Vector3 pos = bas - d * 2.5f + Vector3.up * 3.4f + new Vector3(d.z, 0, -d.x) * 0.6f;
                Zone(zones, t.nom, (t.a + t.b) * 0.5f + Vector3.up * 2f, Quaternion.LookRotation(d), new Vector3(t.largeur + 1.5f, 7f, len + 1.5f), 0, pos, haut + Vector3.up * 1f, 55f);
            }
            foreach (var a in L.Aires)
            {
                var r = a.Rect;
                Vector3 coin = new Vector3(r.xMax, a.centre.y + 4.5f, r.yMax), vise = a.centre + Vector3.up;
                if (a.zone == "D") { coin = new Vector3(r.xMin + 0.5f, a.centre.y + 3.2f, r.yMax - 0.5f); vise = new Vector3(r.xMax + 40f, a.centre.y - 12f, r.yMin - 10f); }
                if (a.nom == "A_Arrivee") { coin = new Vector3(-48f, 3.4f, -57.5f); vise = new Vector3(-50f, 1.0f, -63f); }
                Zone(zones, a.nom, a.centre + Vector3.up * 2f, Quaternion.identity, new Vector3(r.width + 1f, 7f, r.height + 1f), 1, coin, vise, 58f);
            }

            // marqueurs vides des futurs défis et de la future porte (avec un repère visible dans l'éditeur seulement)
            var marqueurs = Groupe("Marqueurs", jeu);
            PoserMarqueur(marqueurs, "ChallengeSpot_01", new Vector3(-44.4f, 1.75f, -38f), 0f, "Souk : devant une boutique d'artisan", Marqueur);
            PoserMarqueur(marqueurs, "ChallengeSpot_02", new Vector3(-8f, 8f, 18.5f), 0f, "Place : au pied des marches du café", Marqueur);
            PoserMarqueur(marqueurs, "ChallengeSpot_03", new Vector3(49f, 12.6f, 26f), 90f, "Café panoramique : gradin 1, face au golfe", Marqueur);
            PoserMarqueur(marqueurs, "ChallengeSpot_04", new Vector3(-41.5f, 9.4f, 42f), 270f, "Maison : la cour intérieure", Marqueur);
            PoserMarqueur(marqueurs, "NextDoorSpot", new Vector3(30f, 15.6f, 53.8f), 180f, "Future porte du niveau suivant, au fond de l'impasse du phare", MarqueurPorte);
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

        /// <summary>Vérifie que chaque lieu clé est relié à l'arrivée par le NavMesh, et donne la longueur du chemin.</summary>
        public static string VerifierNavMesh()
        {
            var sb = new StringBuilder("== NavMesh : chemins depuis l'arrivée\n");
            var tri = NavMesh.CalculateTriangulation();
            sb.AppendLine($"   {tri.vertices.Length} sommets, {tri.indices.Length / 3} triangles");
            var depart = GameObject.Find("PlayerSpawn");
            if (depart == null) return sb.AppendLine("   PlayerSpawn introuvable").ToString();
            var cibles = new[] { "ChallengeSpot_01", "ChallengeSpot_02", "ChallengeSpot_03", "ChallengeSpot_04", "NextDoorSpot" };
            int ok = 0;
            foreach (var n in cibles)
            {
                var c = GameObject.Find(n);
                if (c == null) { sb.AppendLine($"   {n} : introuvable"); continue; }
                if (!NavMesh.SamplePosition(depart.transform.position, out var h0, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(c.transform.position, out var h1, 2f, NavMesh.AllAreas))
                { sb.AppendLine($"   {n} : hors NavMesh"); continue; }
                var path = new NavMeshPath();
                NavMesh.CalculatePath(h0.position, h1.position, NavMesh.AllAreas, path);
                float len = 0; for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                bool complet = path.status == NavMeshPathStatus.PathComplete;
                if (complet) ok++;
                sb.AppendLine($"   {n} : {(complet ? "OK" : "ÉCHEC " + path.status)}, {len:0} m de marche");
            }
            sb.AppendLine($"   => {ok}/{cibles.Length} lieux atteignables");
            return sb.ToString();
        }

        static void AjouterAuxBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }
    }
}

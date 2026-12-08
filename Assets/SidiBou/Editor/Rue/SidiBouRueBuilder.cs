using System.Collections.Generic;
using System.IO;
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
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;
using P = PortesDeTunisie.SidiBou.EditorTools.PrefabSB;
using A = PortesDeTunisie.SidiBou.EditorTools.ArchiSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// SIDI BOU SAÏD — LA RUE DES ARTISANS (tranche finie, remplace l'approche « grand blockout »).
    /// Une seule petite rue jouable, construite objet par objet, entièrement générée par le code.
    ///
    /// Tracé (rue orientée sud → nord, le long de +Z ; l'est, côté mer, est en +X) :
    ///   z -5,5 → 7     bas de la rue, pavée, 3,4 m : à gauche la maison à la grande porte bleue et au moucharabieh
    ///                  (bâtiment phare), à droite la boutique du céramiste et ses assiettes au mur ;
    ///   z 7 → 9,4      six marches de pierre (+0,9 m) ;
    ///   z 9,4 → 20     la rue haute : à gauche la boutique des cages d'oiseaux puis celle du bois d'olivier et des tissages,
    ///                  à droite la maison à la porte verte, puis une trouée : la petite terrasse d'où l'on voit le golfe,
    ///                  puis la maison à la porte de bois ;
    ///   z 20 → 22,6    passage voûté (sabat) sous une pièce qui enjambe la rue ;
    ///   z 22,6 → 27    cinq marches (+0,8 m), palier ; la rue tourne à droite dans une courte impasse fermée par une porte bleue.
    /// Reconstitution du XVIIIᵉ siècle (chaux, portes bleues, vertes ou de bois nu, cages, céramique, bois d'olivier, tissages).
    /// Le blockout des six zones (SidiBouSaid.unity) n'est pas modifié : il reste le plan d'ensemble.
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        public const string ScenePath = "Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity";
        const string DossierReglages = "Assets/SidiBou/Settings";
        const string DossierScene = "Assets/SidiBou/Scenes/SidiBou_RueDesArtisans";

        // niveaux et largeurs (mètres)
        const float YA = 0f, YB = 0.9f, YC = 1.7f;
        const float HwA = 1.7f, HwB = 1.5f;
        const float ZDebut = -5.5f, ZEsc1 = 7f, ZEsc1Fin = 9.4f, ZTrou0 = 12f, ZTrou1 = 15.6f, ZSabat0 = 20f, ZSabat1 = 22.6f, ZEsc2Fin = 24.6f, ZFin = 27f;
        const float XParapet = 3.3f, XImpasse = 5f;

        static Transform _env, _objets, _jeu;
        static readonly StringBuilder Rapport = new();
        public static string DernierRapport => Rapport.ToString();
        static readonly Dictionary<string, Transform> Reperes = new();

        // ==================================================================== point d'entrée
        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Construire la rue des artisans (finie)", priority = 30)]
        public static void ConstruireMenu() => Construire(false);

        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Construire la rue des artisans (régénérer les textures)", priority = 31)]
        public static void ConstruireRegenMenu() => Construire(true);

        public static void Construire(bool regenererTextures)
        {
            Rapport.Clear(); Reperes.Clear();
            M.ViderCache(); P.ViderCache(); PortesSB.ViderCache(); MedinaKit.ResetCaches();
            try
            {
                if (regenererTextures || TexturesSB.Charger("T_SB_Chaux") == null)
                {
                    EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Textures (chaux, pavés, bois peint)…", 0.05f);
                    TexturesSB.ToutGenerer();
                }
                if (regenererTextures || AudioSB.Charger("SB_Ambiance_Vent") == null) AudioSB.ToutGenerer();
                else if (AudioSB.Charger("SB_Ambiance_Cafe") == null) { AudioSB.GenererCafeEtLarge(); AssetDatabase.Refresh(); }
                if (regenererTextures || AudioSB.Charger("SB_Croque_0") == null) { AudioSB.GenererVendeurs(); AssetDatabase.Refresh(); }
                if (TexturesSB.Charger("T_SB_Enseigne_Cafe") == null) TexturesSB.Enseigne("T_SB_Enseigne_Cafe", 2);
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Matériaux…", 0.15f);
                M.ToutCreer();

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var racine = new GameObject("SIDIBOU_RueDesArtisans").transform;
                var eclairage = Groupe("_Eclairage", racine);
                var cams = Groupe("_Cameras", racine);
                _env = Groupe("Environnement", racine);
                _objets = Groupe("Objets", _env);
                _jeu = Groupe("Gameplay", racine);

                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Sols et marches…", 0.25f);
                Sols();
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Maisons et boutiques…", 0.4f);
                MaisonPhare();
                BoutiqueCeramiste();
                MurEscalierGauche();
                MaisonPorteVerte();
                BoutiqueCages();
                BoutiqueOlivier();
                Belvedere();
                MaisonPorteBois();
                Sabat();
                HautDeLaRue();
                Cour();
                AtelierDuCagier();
                EscalierFleuri();
                TerrasseDuManar();
                PlaceDuCafe();
                LeCafe();
                RuellePanoramique();
                TerrassePanoramique();
                PorteDeLaCrique();
                VendeursDeJasmin();
                Panorama();
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Lointain : toits, golfe, cap Bon…", 0.6f);
                Lointain();
                Limites();
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Lumière…", 0.7f);
                Lumiere(eclairage);
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "Caméras et gameplay…", 0.8f);
                Cameras(cams);
                Gameplay(cams);
                EditorUtility.DisplayProgressBar("Sidi Bou Saïd", "NavMesh…", 0.88f);
                NavMeshRue(Groupe("NavMesh", racine));

                MedinaAssetUtil.EnsureFolder("Assets/SidiBou/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
                CuireSondes();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AjouterAuxBuildSettings();
                AssetDatabase.SaveAssets();
                Rapport.AppendLine(Statistiques());
                Debug.Log("[SidiBou] Rue des artisans construite.\n" + Rapport);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static Transform Groupe(string nom, Transform parent, Vector3? pos = null, Quaternion? rot = null)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            if (pos.HasValue) go.transform.localPosition = pos.Value;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            return go.transform;
        }

        static void Statique(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);

        static BoxCollider Bloqueur(string nom, Transform parent, Vector3 centre, Vector3 taille)
        {
            var go = Groupe(nom, parent, centre);
            var bc = go.gameObject.AddComponent<BoxCollider>(); bc.size = taille;
            return bc;
        }

        // ==================================================================== façades
        /// <summary>Repère d'une façade : origine au nu du mur, au milieu, à l'altitude yBase ; +Z local vers la maçonnerie.</summary>
        class Facade
        {
            public Transform t; public int cote; public float zc, L;
            /// <summary>Position locale x d'un point de la rue d'abscisse z (côté gauche : x croît vers le nord).</summary>
            public float X(float z) => cote < 0 ? z - zc : zc - z;
        }

        /// <summary>Façade longeant la rue (cote -1 = gauche/ouest, +1 = droite/est).</summary>
        static Facade FacadeRue(string nom, int cote, float z0, float z1, float hw, float yBase)
        {
            float zc = (z0 + z1) / 2;
            var t = Groupe(nom, _env, new Vector3(cote * hw, yBase, zc), Quaternion.LookRotation(new Vector3(cote, 0, 0)));
            return new Facade { t = t, cote = cote, zc = zc, L = z1 - z0 };
        }

        /// <summary>Façade quelconque : origine au milieu du nu du mur, « dedans » = direction de la maçonnerie.</summary>
        static Facade FacadeLibre(string nom, Vector3 origine, Vector3 dedans, float L)
        {
            var t = Groupe(nom, _env, origine, Quaternion.LookRotation(dedans));
            return new Facade { t = t, cote = 0, zc = 0, L = L };
        }

        class OptionsMur
        {
            public float y0 = -0.6f, H = 7f, prof = 3f;
            public string chaux = "M_SB_Chaux";
            public bool soubassement = true, couronnement = true, angleG, angleD, salissures = true;
            public float[] gargouilles = { };
            public float bandeau = -1f;   // hauteur du bandeau (par défaut H - 0,55)
            public bool collision = true;
            public bool dos;              // face arrière (maisons vues de dos depuis la terrasse haute)
        }

        /// <summary>Mur percé + modénature (soubassement, bandeau, acrotère arrondi, angles adoucis) + salissures.</summary>
        static void Batir(Facade f, string cle, List<A.Ouverture> ops, OptionsMur o)
        {
            float L = f.L + 0.02f;
            A.Mur(f.t, $"mur_{cle}", L, o.y0, o.H, o.prof, 0f, ops, M.Get(o.chaux), M.Get("M_SB_Tableau"), o.collision, true, o.dos);
            var g = new GeoSB(2);
            if (o.soubassement) A.Soubassement(g, 1, L, 0f, ops);
            if (o.couronnement)
            {
                float yb = o.bandeau > 0 ? o.bandeau : o.H - 0.55f;
                A.Boudin(g, 0, -L / 2, L / 2, yb, 0f, 0.06f, 0.05f, 0.11f, false);
                A.Acrotere(g, 0, -L / 2, L / 2, o.H, -0.03f, 0.34f);
            }
            if (o.angleG) A.AngleArrondi(g, 0, -L / 2, o.y0, o.H, 0f, 0.07f);
            if (o.angleD) A.AngleArrondi(g, 0, L / 2, o.y0, o.H, 0f, 0.07f);
            if (g.NombreSommets > 0) g.VersObjet("Modenature", f.t, $"modenature_{cle}", new[] { M.Get(o.chaux), M.Get("M_SB_ChauxSoubassement") });
            if (o.salissures) Salissures(f.t, cle, L, o.H, ops, o.soubassement);
            foreach (var x in o.gargouilles) Gargouille(f.t, cle, x, o.H);
        }

        /// <summary>Salissures en pied de mur (éclaboussures, remontées) et légère coulure sous l'acrotère, découpées autour des portes.</summary>
        static void Salissures(Transform t, string cle, float L, float H, List<A.Ouverture> ops, bool soubassement)
        {
            var g = new GeoSB(2);
            var xs = new List<float> { -L / 2, L / 2 };
            foreach (var o in ops.Where(o => o.bas < 1.2f)) { xs.Add(Mathf.Clamp(o.X0 - 0.04f, -L / 2, L / 2)); xs.Add(Mathf.Clamp(o.X1 + 0.04f, -L / 2, L / 2)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();
            var rng = new System.Random(cle.GetHashCode());
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float a = xs[i], b = xs[i + 1], m = (a + b) / 2;
                if (b - a < 0.05f || ops.Any(o => o.bas < 1.2f && m > o.X0 - 0.04f && m < o.X1 + 0.04f)) continue;
                float h = 0.8f + (float)rng.NextDouble() * 0.35f, ys = soubassement ? 0.47f : 0.02f, vs = (ys - 0.02f) / (h - 0.02f);
                float u0 = a * 0.5f, u1 = b * 0.5f;
                if (soubassement)
                    g.Poly(0, new[] { new Vector3(a, 0.02f, -0.04f), new Vector3(b, 0.02f, -0.04f), new Vector3(b, ys, -0.04f), new Vector3(a, ys, -0.04f) }, Vector3.back,
                        new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, vs), new Vector2(u0, vs) });
                g.Poly(0, new[] { new Vector3(a, ys, -0.005f), new Vector3(b, ys, -0.005f), new Vector3(b, h, -0.005f), new Vector3(a, h, -0.005f) }, Vector3.back,
                    new[] { new Vector2(u0, vs), new Vector2(u1, vs), new Vector2(u1, 1), new Vector2(u0, 1) });
            }
            float hc = 0.8f + (float)rng.NextDouble() * 0.5f, yt = H - 0.62f;
            g.Poly(1, new[] { new Vector3(-L / 2, yt - hc, -0.005f), new Vector3(L / 2, yt - hc, -0.005f), new Vector3(L / 2, yt, -0.005f), new Vector3(-L / 2, yt, -0.005f) }, Vector3.back,
                new[] { new Vector2(L * 0.35f, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(L * 0.35f, 0) });
            var go = g.VersObjet("Salissures", t, $"salissures_{cle}", new[] { M.Get("M_Grime"), M.Get("M_Grime") }, false, false);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Gargouille de terre cuite sous l'acrotère, et la traînée d'eau qu'elle laisse sur la chaux.</summary>
        static void Gargouille(Transform t, string cle, float x, float H)
        {
            var g = new GeoSB(1);
            g.Tour(0, new[] { new Vector2(0.055f, 0), new Vector2(0.05f, 0.25f), new Vector2(0.04f, 0.44f), new Vector2(0.034f, 0.48f) }, Matrix4x4.TRS(new Vector3(x, H - 0.4f, 0.04f), Quaternion.Euler(-100, 0, 0), Vector3.one), 12, true, false);
            g.VersObjet("Gargouille", t, $"gargouille_{cle}_{(int)(x * 100)}", new[] { M.Get("M_Terracotta") });
            var q = new GeoSB(1);
            float w = 0.5f, h = 2.6f, y = H - 0.45f - h;
            q.Poly(0, new[] { new Vector3(x - w / 2, y, -0.006f), new Vector3(x + w / 2, y, -0.006f), new Vector3(x + w / 2, y + h, -0.006f), new Vector3(x - w / 2, y + h, -0.006f) }, Vector3.back,
                new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            var go = q.VersObjet("Coulure", t, $"coulure_{cle}_{(int)(x * 100)}", new[] { M.Get("M_Streak") }, false, false);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ==================================================================== sols
        static void Sols()
        {
            var s = Groupe("Sols", _env);
            // dallages : pavés en rangs perpendiculaires à la rue
            Dalle(s, "Paves_BasDeLaRue", -HwA, HwA, ZDebut, ZEsc1, YA);
            Dalle(s, "Paves_RueHaute", -HwB, HwA, ZEsc1Fin, ZTrou0, YB);
            Dalle(s, "Paves_Terrasse", -HwB, XParapet, ZTrou0, ZTrou1, YB);
            Dalle(s, "Paves_RueHaute2", -HwB, HwB, ZTrou1, ZSabat1, YB);
            Dalle(s, "Paves_Palier", -HwB, XImpasse, ZEsc2Fin, ZFin, YC);
            // bordures de grandes dalles le long des murs (transition sol / mur)
            var b = new GeoSB(1);
            foreach (var (x0, x1, z0, z1, y) in new[] { (-HwA, -HwA + 0.26f, ZDebut, ZEsc1, YA), (HwA - 0.26f, HwA, ZDebut, ZEsc1, YA), (-HwB, -HwB + 0.24f, ZEsc1Fin, ZSabat0, YB), (HwB - 0.24f, HwB, ZTrou1, ZSabat0, YB) })
            {
                float pas = 0.55f;
                for (float z = z0; z < z1 - 0.05f; z += pas)
                {
                    float l = Mathf.Min(pas, z1 - z) - 0.012f;
                    b.Bloc(0, new Vector3((x0 + x1) / 2, y + 0.004f, z + l / 2 + 0.006f), new Vector3(x1 - x0 - 0.01f, 0.03f, l), 0.008f, Quaternion.identity);
                }
            }
            b.VersObjet("Bordures", s, "sol_bordures", new[] { M.Get("M_SB_PierreGrise") });
            // escaliers
            Escalier(s, "Escalier_Bas", ZEsc1, ZEsc1Fin, YA, YB, -HwA, HwA, 6);
            Escalier(s, "Escalier_Haut", ZSabat1, ZEsc2Fin, YB, YC, -HwB, HwB, 5);
            ContactSol(s);
        }

        static void Dalle(Transform parent, string nom, float x0, float x1, float z0, float z1, float y)
        {
            var g = new GeoSB(1);
            g.Poly(0, new[] { new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1) }, Vector3.up,
                new[] { new Vector2(z0, x0), new Vector2(z0, x1), new Vector2(z1, x1), new Vector2(z1, x0) }); // rangs perpendiculaires à la rue
            var go = g.VersObjet(nom, parent, $"sol_{nom}", new[] { M.Get("M_SB_Paves") });
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3((x0 + x1) / 2, y - 0.25f, (z0 + z1) / 2); bc.size = new Vector3(x1 - x0, 0.5f, z1 - z0);
        }

        /// <summary>Marches : giron pavé, nez de marche en pierre arrondi et usé au milieu, contremarche de pierre ; une bande de chaux sur les rives.</summary>
        static void Escalier(Transform parent, string nom, float z0, float z1, float y0, float y1, float x0, float x1, int n)
        {
            var pierre = new GeoSB(1); var giron = new GeoSB(1); var chaux = new GeoSB(1);
            float pz = (z1 - z0) / n, py = (y1 - y0) / n;
            var t = Groupe(nom, parent);
            for (int i = 0; i < n; i++)
            {
                float za = z0 + i * pz, yTop = y0 + (i + 1) * py;
                // contremarche + nez (bloc de pierre de 18 cm de profondeur), légèrement creusé au milieu par l'usure
                for (int k = 0; k < 4; k++)
                {
                    float xa = Mathf.Lerp(x0 + 0.12f, x1 - 0.12f, k / 4f), xb = Mathf.Lerp(x0 + 0.12f, x1 - 0.12f, (k + 1) / 4f);
                    float usure = (k == 1 || k == 2) ? 0.012f : 0f;
                    pierre.Bloc(0, new Vector3((xa + xb) / 2, yTop - py / 2 - usure / 2 - 0.005f, za + 0.09f), new Vector3(xb - xa - 0.008f, py + 0.01f - usure, 0.18f), 0.025f, Quaternion.Euler(0, 0, (k - 1.5f) * 0.4f));
                }
                // giron pavé derrière le nez
                // le giron passe sous le nez de la marche suivante : pas de jour sous le chanfrein
                float zg = i == n - 1 ? za + pz : za + pz + 0.06f;
                giron.Poly(0, new[] { new Vector3(x0, yTop - 0.004f, za + 0.18f), new Vector3(x1, yTop - 0.004f, za + 0.18f), new Vector3(x1, yTop - 0.004f, zg), new Vector3(x0, yTop - 0.004f, zg) }, Vector3.up,
                    new[] { new Vector2(za + 0.18f, x0), new Vector2(za + 0.18f, x1), new Vector2(zg, x1), new Vector2(zg, x0) });
                // massif plein sous le giron et le nez : aucune fente ne laisse voir le vide sous l'escalier
                giron.Bloc(0, new Vector3((x0 + x1) / 2, yTop - py / 2 - 0.02f, za + pz / 2 + 0.03f), new Vector3(x1 - x0, py + 0.02f, pz + 0.06f), 0f, Quaternion.identity);
                giron.Poly(0, new[] { new Vector3(x0, yTop - py, za + 0.17f), new Vector3(x1, yTop - py, za + 0.17f), new Vector3(x1, yTop, za + 0.17f), new Vector3(x0, yTop, za + 0.17f) }, Vector3.back);
                // rives chaulées (bande blanche le long des murs, comme dans les escaliers du village)
                foreach (var (xa, xb) in new[] { (x0, x0 + 0.12f), (x1 - 0.12f, x1) })
                    chaux.Bloc(0, new Vector3((xa + xb) / 2, yTop - py / 2, za + pz / 2), new Vector3(xb - xa, py + 0.02f, pz + 0.002f), 0.02f, Quaternion.identity);
                var bc = t.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3((x0 + x1) / 2, (yTop + y0 - 0.6f) / 2, za + pz / 2 + (i == n - 1 ? 0f : 0f)); bc.size = new Vector3(x1 - x0, yTop - y0 + 0.6f, pz);
            }
            pierre.VersObjet("NezDeMarche", t, $"esc_{nom}_pierre", new[] { M.Get("M_SB_PierreMarche") });
            giron.VersObjet("Giron", t, $"esc_{nom}_giron", new[] { M.Get("M_SB_Paves") });
            chaux.VersObjet("Rives", t, $"esc_{nom}_rives", new[] { M.Get("M_SB_ChauxSoubassement") });
        }

        /// <summary>Bande d'humidité et de poussière au pied des murs, sur le pavage.</summary>
        static void ContactSol(Transform s)
        {
            var g = new GeoSB(1);
            void Bande(Vector3 a, Vector3 b, Vector3 dedans)
            {
                Vector3 d = dedans.normalized; float l = Vector3.Distance(a, b);
                g.Poly(0, new[] { a + Vector3.up * 0.012f - d * 0.05f, b + Vector3.up * 0.012f - d * 0.05f, b + Vector3.up * 0.012f + d * 0.55f, a + Vector3.up * 0.012f + d * 0.55f }, Vector3.up,
                    new[] { new Vector2(0, 0), new Vector2(l * 0.5f, 0), new Vector2(l * 0.5f, 1), new Vector2(0, 1) });
            }
            Bande(new Vector3(-HwA, YA, ZDebut), new Vector3(-HwA, YA, ZEsc1), Vector3.right);
            Bande(new Vector3(HwA, YA, ZDebut), new Vector3(HwA, YA, ZEsc1), Vector3.left);
            Bande(new Vector3(-HwB, YB, ZEsc1Fin), new Vector3(-HwB, YB, ZSabat1), Vector3.right);
            Bande(new Vector3(HwA, YB, ZEsc1Fin), new Vector3(HwA, YB, ZTrou0), Vector3.left);
            Bande(new Vector3(HwB, YB, ZTrou1), new Vector3(HwB, YB, ZSabat1), Vector3.left);
            Bande(new Vector3(XParapet, YB, ZTrou0), new Vector3(XParapet, YB, ZTrou1), Vector3.left);
            Bande(new Vector3(-HwB, YC, ZFin), new Vector3(XImpasse, YC, ZFin), Vector3.back);
            var go = g.VersObjet("ContactSol", s, "sol_contact", new[] { M.Get("M_GroundGrime") }, false, false);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ==================================================================== 1. la maison phare (gauche, bas de la rue)
        static void MaisonPhare()
        {
            var f = FacadeRue("Maison_GrandePorteBleue", -1, ZDebut, ZEsc1, HwA, YA);
            var porte = new PorteSB { Id = "GrandeBleue", Largeur = 1.5f, Naissance = 2.3f, Outre = 0.12f, Cadre = CadrePorte.PierreColonnettes, Motif = MotifClous.Grande, Khoukha = true, HeurtoirMain = true, Tableau = 0.36f, RayonClou = 0.016f };
            float xp = f.X(1.4f);
            var ops = new List<A.Ouverture> { porte.Ouverture(xp) };
            float xg = f.X(-3.0f), xv = f.X(-3.0f), xl = f.X(5.3f), xpt = f.X(4.9f);
            ops.Add(A.OuvertureFenetre(A.TypeFenetre.Grille, xg, 1.05f));
            ops.Add(A.OuvertureFenetre(A.TypeFenetre.Petite, xpt, 1.75f));
            ops.Add(A.OuvertureFenetre(A.TypeFenetre.Volets, xv, 4.05f));
            ops.Add(A.OuvertureFenetre(A.TypeFenetre.Lucarne, xl, 5.4f));
            Batir(f, "phare", ops, new OptionsMur { H = 7.6f, chaux = "M_SB_Chaux", gargouilles = new[] { f.X(-0.9f), f.X(6.2f) } });
            var p = PortesSB.Construire(f.t, porte); p.transform.localPosition = new Vector3(xp, 0, 0); Reperes["PorteGrandeBleue"] = p.transform;
            Fen(f, A.TypeFenetre.Grille, xg, 1.05f, "phare_g");
            Fen(f, A.TypeFenetre.Petite, xpt, 1.75f, "phare_p");
            Fen(f, A.TypeFenetre.Volets, xv, 4.05f, "phare_v");
            Fen(f, A.TypeFenetre.Lucarne, xl, 5.4f, "phare_l");
            // le moucharabieh bleu, au-dessus de la porte : l'image de Sidi Bou Saïd
            var mo = A.Moucharabieh(f.t, "phare_moucharabieh", 1.55f, 1.6f, 0.6f); mo.transform.localPosition = new Vector3(xp, 4.1f, 0);
            Reperes["Moucharabieh"] = mo.transform;
            // bougainvillier qui grimpe à droite de la porte et retombe par-dessus l'acrotère
            P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_7"), f.t, new Vector3(f.X(5.75f), 0, -0.02f), null, 1.35f, "Bougainvillier_Grimpant");
            P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_3.0_99"), f.t, new Vector3(f.X(5.2f), 7.55f, -0.1f), null, 1f, "Bougainvillier_Retombant");
            P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_8"), f.t, new Vector3(f.X(2.6f), 7.55f, -0.08f), null, 0.8f, "Bougainvillier_Retombant2");
            // pied du bougainvillier dans une jarre maçonnée
            var bac = new GeoSB(1);
            bac.Bloc(0, new Vector3(f.X(5.75f), 0.22f, -0.28f), new Vector3(0.7f, 0.44f, 0.5f), 0.06f, Quaternion.identity);
            bac.VersObjet("Bac_Bougainvillier", f.t, "phare_bac", new[] { M.Get("M_SB_ChauxChaude") }, true);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.1_Terracotta"), f.t, new Vector3(f.X(-0.15f), 0, -0.42f), new Vector3(0, 40, 0), 1f, "Jasmin_Porte");
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_0.9_Terracotta"), f.t, new Vector3(f.X(2.95f), 0, -0.4f), new Vector3(0, 130, 0), 0.9f, "Pot_Porte");
            var lan = P.Poser(ObjetsSB.LanterneMurale(), f.t, new Vector3(f.X(3.25f), 2.85f, 0), null, 1f, "Lanterne_Porte");
            // un tabouret et une petite table basse devant la fenêtre grillée : quelqu'un s'assoit ici le soir
            P.Poser(P.Projet("Props/P_Stool"), f.t, new Vector3(f.X(-3.5f), 0, -0.45f), new Vector3(0, 12, 0), 1f, "Tabouret");
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_water_Terracotta"), f.t, new Vector3(f.X(-2.3f), 0, -0.3f), new Vector3(0, 60, 0), 1f, "Gargoulette");
        }

        static GameObject Fen(Facade f, A.TypeFenetre t, float x, float y, string cle, string peinture = "M_SB_BleuVolet")
        {
            var go = A.Fenetre(f.t, t, $"fen_{cle}", peinture); go.transform.localPosition = new Vector3(x, y, 0);
            return go;
        }

        // ==================================================================== 2. la boutique du céramiste (droite, bas de la rue)
        static void BoutiqueCeramiste()
        {
            var f = FacadeRue("Boutique_Ceramiste", 1, ZDebut, ZEsc1 - 0.5f, HwA, YA);
            float xo = f.X(1.3f);
            var baie = A.Ouverture.Arc(xo, 0, 2.3f, 2.15f, 0.08f, 0.32f);
            float xf1 = f.X(-3.2f), xf2 = f.X(4.6f);
            var ops = new List<A.Ouverture> { baie, A.OuvertureFenetre(A.TypeFenetre.Grille, xf1, 3.85f), A.OuvertureFenetre(A.TypeFenetre.Volets, xf2, 3.95f) };
            Batir(f, "ceramiste", ops, new OptionsMur { H = 6.9f, chaux = "M_SB_ChauxChaude", angleD = false, gargouilles = new[] { f.X(-1.2f) } });
            Fen(f, A.TypeFenetre.Grille, xf1, 3.85f, "cer_g");
            Fen(f, A.TypeFenetre.Volets, xf2, 3.95f, "cer_v");
            // encadrement de la devanture : bandeau de chaux et filet bleu
            var cadre = new GeoSB(1);
            A.EncadrementChaux(cadre, 0, baie, 0.14f, 0.04f, false);
            cadre.VersObjet("Encadrement_Devanture", f.t, "cer_cadre", new[] { M.Get("M_SB_Chaux") });
            var inter = Interieur(f, "cer", baie, 2.5f, "M_SB_Tomettes");
            Reperes["BoutiqueCeramiste"] = inter;
            // ---- assiettes accrochées au mur autour de la devanture (le mur sert de vitrine)
            var ass = Groupe("Assiettes_AuMur", f.t);
            var designs = new[] { "A", "B", "C", "D", "E", "F" };
            int k = 0;
            void Assiette(float x, float y, float echelle)
            {
                var pr = P.Projet($"Merchandise/Ceramics/P_Cer_Plate_{designs[k % 6]}");
                var go = P.Poser(pr, ass, new Vector3(x, y, -0.035f), null, echelle);
                if (go != null) go.transform.localRotation = Quaternion.Euler(-82f, 0, 0) * Quaternion.Euler(0, k * 47f, 0);
                k++;
            }
            float top = baie.Haut;
            // arc d'assiettes au-dessus de la devanture
            for (int i = 0; i < 5; i++) { float a = Mathf.Lerp(Mathf.PI * 0.82f, Mathf.PI * 0.18f, i / 4f); Assiette(xo + Mathf.Cos(a) * 1.55f, 0.15f + top - 0.6f + Mathf.Sin(a) * 0.85f, i == 2 ? 1.25f : 1f); }
            // deux colonnes de part et d'autre
            foreach (var sx in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++) Assiette(xo + sx * 1.62f, 0.75f + i * 0.5f, 0.85f + (i % 2) * 0.15f);
            // grande assiette décorative au-dessus de l'enseigne
            Assiette(f.X(-1.25f), 1.95f, 1.4f);
            // ---- enseigne
            P.Poser(ObjetsSB.Enseigne("M_SB_Enseigne_Ceramique"), f.t, new Vector3(f.X(-1.25f), 3.05f, 0), null, 1f, "Enseigne_Ceramiste");
            // ---- étal extérieur : gradins de bois, jarres et vases émaillés, piles d'assiettes
            var etal = Groupe("Etal", f.t);
            var gr = P.Poser(P.Projet("Shops/P_TieredStand_1.3"), etal, new Vector3(f.X(-1.2f), 0, -0.82f), null, 1f, "Gradins");
            string[] vases = { "Ceramics/P_Glazed_vase_Turquoise", "Ceramics/P_Cer_vase_A", "Ceramics/P_Glazed_jar_Cobalt", "Ceramics/P_Cer_albarello_B", "Ceramics/P_Glazed_bottle_White", "Ceramics/P_Cer_jar_B", "Ceramics/P_Glazed_vase_Yellow", "Ceramics/P_Cer_vase_C", "Ceramics/P_Glazed_albarello_Green" };
            for (int t2 = 0; t2 < 3; t2++)
                for (int i = 0; i < 3; i++)
                {
                    float x = f.X(-1.2f) + (i - 1) * 0.4f;
                    P.Poser(P.Projet($"Merchandise/{vases[t2 * 3 + i]}"), etal, new Vector3(x, 0.3f + t2 * 0.3f, -0.82f + 0.11f + t2 * 0.22f), new Vector3(0, i * 70f, 0), 0.8f + 0.1f * ((i + t2) % 2));
                }
            // table basse : piles d'assiettes et bols
            P.Poser(P.Projet("Shops/P_DisplayTable_1.1x0.5x0.55"), etal, new Vector3(f.X(3.55f), 0, -0.5f), null, 1f, "Table_Etal");
            P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_PlateStack_A_6"), etal, new Vector3(f.X(3.3f), 0.55f, -0.52f), new Vector3(0, 20, 0));
            P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_PlateStack_D_4"), etal, new Vector3(f.X(3.75f), 0.55f, -0.45f), new Vector3(0, 70, 0));
            P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_Bowl_C"), etal, new Vector3(f.X(3.95f), 0.55f, -0.62f), new Vector3(0, 10, 0));
            P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_Bowl_E"), etal, new Vector3(f.X(3.1f), 0.55f, -0.66f), new Vector3(0, 80, 0), 0.9f);
            // assiette présentée debout sur un petit chevalet de bois
            var chev = new GeoSB(1);
            float xc = f.X(3.55f);
            chev.Barre(0, new Vector3(xc - 0.12f, 0.55f, -0.36f), new Vector3(xc - 0.08f, 0.85f, -0.3f), 0.008f);
            chev.Barre(0, new Vector3(xc + 0.12f, 0.55f, -0.36f), new Vector3(xc + 0.08f, 0.85f, -0.3f), 0.008f);
            chev.Barre(0, new Vector3(xc - 0.13f, 0.6f, -0.4f), new Vector3(xc + 0.13f, 0.6f, -0.4f), 0.008f);
            chev.VersObjet("Chevalet", etal, "cer_chevalet", new[] { M.Get("M_SB_BoisSombre") });
            var pl = P.Poser(P.Projet("Merchandise/Ceramics/P_Cer_Plate_B"), etal, new Vector3(xc, 0.61f, -0.39f), null, 1.1f);
            if (pl != null) pl.transform.localRotation = Quaternion.Euler(-72, 0, 0);
            // grandes jarres de terre et bassins empilés au pied du mur
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta"), etal, new Vector3(f.X(-4.6f), 0, -0.42f), new Vector3(0, 30, 0), 1f);
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta_Pale"), etal, new Vector3(f.X(-3.85f), 0, -0.36f), new Vector3(0, 110, 0), 0.82f);
            P.Poser(P.Projet("Merchandise/Pottery/P_EarthStack_basin_Terracotta_5"), etal, new Vector3(f.X(5.6f), 0, -0.4f), new Vector3(0, 15, 0), 1f);
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_pitcher_Terracotta_Pale"), etal, new Vector3(f.X(5.15f), 0, -0.55f), new Vector3(0, 200, 0), 1f);
            // ---- intérieur : étagères chargées, plateaux, tabouret du potier
            Etagere(inter, 2.2f, 1.05f, 2.5f, new[] { "Ceramics/P_Cer_Bowl_B", "Ceramics/P_Cer_jar_A", "Ceramics/P_Glazed_bowl_Turquoise", "Ceramics/P_Cer_vase_B", "Ceramics/P_Glazed_jar_Green", "Ceramics/P_Cer_Bowl_F" });
            Etagere(inter, 2.2f, 1.55f, 2.5f, new[] { "Ceramics/P_Glazed_plate_Cobalt", "Ceramics/P_Cer_albarello_C", "Ceramics/P_Glazed_vase_White", "Ceramics/P_Cer_bottle_A", "Ceramics/P_Glazed_jar_Honey", "Ceramics/P_Cer_Bowl_D" });
            Etagere(inter, 2.2f, 2.0f, 2.5f, new[] { "Ceramics/P_Cer_jar_C", "Ceramics/P_Glazed_vase_Green", "Ceramics/P_Cer_vase_A", "Ceramics/P_Glazed_bottle_Turquoise", "Ceramics/P_Cer_jar_B" });
            P.Poser(P.Projet("Merchandise/Ceramics/P_TileStack_Qallaline_19"), inter, new Vector3(-0.75f, 0, 2.0f), new Vector3(0, 12, 0));
            P.Poser(P.Projet("Merchandise/Ceramics/P_TileStack_Star_10"), inter, new Vector3(-0.55f, 0, 2.15f), new Vector3(0, 40, 0));
            P.Poser(P.Projet("Props/P_Stool"), inter, new Vector3(0.6f, 0, 1.4f), new Vector3(0, 30, 0));
        }

        /// <summary>Intérieur d'une boutique derrière sa devanture : sol, murs chaulés, fond, plafond à rondins, lumière chaude. Retourne le repère de la boutique (z = nu du mur).</summary>
        static Transform Interieur(Facade f, string cle, A.Ouverture baie, float prof, string sol)
        {
            var t = Groupe($"Interieur_{cle}", f.t, new Vector3(baie.cx, baie.bas, 0));
            float w = baie.largeur + 0.9f, h = Mathf.Max(baie.Haut + 0.25f, 2.75f), z0 = baie.tableau;
            var g = new GeoSB(4); // sol, murs, plafond (rondins), fond sombre
            g.Poly(0, new[] { new Vector3(-w / 2, 0.005f, z0), new Vector3(w / 2, 0.005f, z0), new Vector3(w / 2, 0.005f, z0 + prof), new Vector3(-w / 2, 0.005f, z0 + prof) }, Vector3.up);
            g.Poly(1, new[] { new Vector3(-w / 2, 0, z0 + prof), new Vector3(w / 2, 0, z0 + prof), new Vector3(w / 2, h, z0 + prof), new Vector3(-w / 2, h, z0 + prof) }, Vector3.back);
            foreach (var sx in new[] { -1f, 1f })
                g.Poly(1, new[] { new Vector3(sx * w / 2, 0, z0), new Vector3(sx * w / 2, 0, z0 + prof), new Vector3(sx * w / 2, h, z0 + prof), new Vector3(sx * w / 2, h, z0) }, new Vector3(-sx, 0, 0));
            // face arrière du mur de façade (vue depuis l'intérieur) pour fermer l'espace autour de la baie
            // (percée à l'endroit de la baie : vu de l'intérieur, on voit la rue par l'ouverture)
            {
                float a0 = baie.X0 - baie.cx, a1 = baie.X1 - baie.cx, ht = Mathf.Min(h, baie.Haut - baie.bas);
                void Pan(float x0, float x1, float y0, float y1) { if (x1 > x0 + 0.001f && y1 > y0 + 0.001f) g.Poly(1, new[] { new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0) }, Vector3.forward); }
                Pan(-w / 2, a0, 0, h); Pan(a1, w / 2, 0, h); Pan(a0, a1, ht, h);
            }
            g.Poly(2, new[] { new Vector3(-w / 2, h, z0), new Vector3(w / 2, h, z0), new Vector3(w / 2, h, z0 + prof), new Vector3(-w / 2, h, z0 + prof) }, Vector3.down);
            for (int i = 0; i < 6; i++)
            {
                float z = z0 + 0.2f + i * (prof - 0.3f) / 5f;
                g.Barre(2, new Vector3(-w / 2, h - 0.07f, z), new Vector3(w / 2, h - 0.07f, z), 0.06f, 7);
            }
            g.Bloc(2, new Vector3(0, h - 0.17f, z0 + prof / 2), new Vector3(0.16f, 0.14f, prof), 0.02f, Quaternion.identity); // poutre maîtresse
            // seuil de pierre dans l'épaisseur du mur (sans lui, on verrait le vide sous le tableau)
            g.Bloc(3, new Vector3(0, -0.03f, z0 / 2f), new Vector3(baie.largeur + 0.02f, 0.07f, z0 + 0.02f), 0.012f, Quaternion.identity);
            g.VersObjet("Coque", t, $"interieur_{cle}", new[] { M.Get(sol), M.Get("M_SB_ChauxInterieur"), M.Get("M_SB_BoisSombre"), M.Get("M_SB_PierreMarche") });
            // lumière : une lampe à huile sur l'étagère, chaleur dans la pénombre
            var l = Groupe("Lumiere", t, new Vector3(0, h - 0.6f, z0 + prof * 0.55f)).gameObject.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.76f, 0.5f); l.intensity = 1.1f; l.range = 3.4f; l.shadows = LightShadows.None;
            // le joueur ne rentre pas dans la boutique
            Bloqueur("Bloqueur", t, new Vector3(0, 1.2f, z0 + 0.1f), new Vector3(baie.largeur, 2.4f, 0.2f));
            var tt = Groupe("Fond", t, new Vector3(0, 0, z0 + prof)); tt.localRotation = Quaternion.identity;
            return t;
        }

        /// <summary>Étagère sur le mur du fond d'une boutique (repère de boutique : z = nu de façade), garnie d'objets réguliers.</summary>
        static void Etagere(Transform boutique, float largeur, float y, float profBoutique, string[] objets, float echelle = 0.8f)
        {
            string forme = largeur > 2f ? "2.20x0.30" : "1.60x0.25";
            float zFond = 0.32f + profBoutique;
            // pivot de l'étagère : dessus, bord arrière en z = 0, étagère vers -Z : contre le fond, tournée vers la rue
            P.Poser(P.Projet($"Shops/P_Shelf_{forme}"), boutique, new Vector3(0, y, zFond - 0.01f), null, 1f, "Etagere");
            for (int i = 0; i < objets.Length; i++)
            {
                float x = Mathf.Lerp(-largeur / 2 + 0.2f, largeur / 2 - 0.2f, objets.Length == 1 ? 0.5f : i / (float)(objets.Length - 1));
                P.Poser(P.Projet($"Merchandise/{objets[i]}"), boutique, new Vector3(x, y, zFond - 0.15f), new Vector3(0, i * 53f, 0), echelle);
            }
        }

        // ==================================================================== 3. le mur de l'escalier (gauche)
        static void MurEscalierGauche()
        {
            var f = FacadeRue("Mur_Escalier", -1, ZEsc1, ZEsc1Fin, HwA, YA);
            float xn = f.X(8.2f);
            var ops = new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Lucarne, xn, 2.6f), A.OuvertureFenetre(A.TypeFenetre.Petite, f.X(8.4f), 4.6f) };
            Batir(f, "escalier_g", ops, new OptionsMur { H = 6.7f, chaux = "M_SB_ChauxBleutee", soubassement = false });
            Fen(f, A.TypeFenetre.Lucarne, xn, 2.6f, "escg_l");
            Fen(f, A.TypeFenetre.Petite, f.X(8.4f), 4.6f, "escg_p");
            // pots de géraniums et de basilic sur les marches, côté mur (laisse le passage)
            float pz = (ZEsc1Fin - ZEsc1) / 6f, py = (YB - YA) / 6f;
            string[] pots = { "Plants/P_Pot_Jasmine_0.9_Terracotta", "Plants/P_Pot_Bougainvillea_0.9_Terracotta", "Plants/P_Pot_Jasmine_1.0_Glaze_Green" };
            for (int i = 0; i < 3; i++)
            {
                int marche = 1 + i * 2;
                float z = ZEsc1 + marche * pz + pz * 0.6f, y = YA + (marche + 1) * py;
                P.Poser(P.Projet(pots[i]), _objets, new Vector3(-HwA + 0.24f, y, z), new Vector3(0, i * 80f, 0), 0.62f, $"Pot_Marche_{i}");
            }
        }

        // ==================================================================== 4. la maison à la porte verte (droite, escalier et rue haute)
        static void MaisonPorteVerte()
        {
            var f = FacadeRue("Maison_PorteVerte", 1, ZEsc1 - 0.5f, ZTrou0, HwA, YA);
            var porte = new PorteSB { Id = "Verte", Largeur = 1.2f, Naissance = 2.05f, Outre = 0.1f, Vantail = "M_SB_VertPorte", Cadre = CadrePorte.Chaux, Motif = MotifClous.Panneaux, DeuxAnneaux = false, Tableau = 0.3f };
            float xp = f.X(10.85f);
            var op = porte.Ouverture(xp); op.bas = YB;
            float xb = f.X(8.7f);
            var baieBalcon = A.Ouverture.Rect(xb, 3.95f, 0.9f, 1.95f, 0.3f);
            var ops = new List<A.Ouverture> { op, A.OuvertureFenetre(A.TypeFenetre.Grille, f.X(7.6f), 1.55f), baieBalcon, A.OuvertureFenetre(A.TypeFenetre.Petite, f.X(11.2f), 4.6f) };
            Batir(f, "porteverte", ops, new OptionsMur { H = 7.3f, chaux = "M_SB_Chaux", soubassement = false, angleG = true, gargouilles = new[] { f.X(10.0f) } });
            var p = PortesSB.Construire(f.t, porte); p.transform.localPosition = new Vector3(xp, YB, 0); Reperes["PorteVerte"] = p.transform;
            Fen(f, A.TypeFenetre.Grille, f.X(7.6f), 1.55f, "verte_g");
            Fen(f, A.TypeFenetre.Petite, f.X(11.2f), 4.6f, "verte_p");
            // porte-fenêtre à volets bleus derrière le balcon
            var pf = new GeoSB(3);
            float w = baieBalcon.largeur, h = baieBalcon.naissance, r = baieBalcon.tableau;
            pf.Poly(0, new[] { new Vector3(xb - w / 2, 3.95f, r - 0.01f), new Vector3(xb + w / 2, 3.95f, r - 0.01f), new Vector3(xb + w / 2, 3.95f + h, r - 0.01f), new Vector3(xb - w / 2, 3.95f + h, r - 0.01f) }, Vector3.back);
            foreach (var sx in new[] { -1f, 1f })
            {
                float xc = xb + sx * (w / 2 + 0.26f);
                pf.Bloc(1, new Vector3(xc, 3.95f + h / 2, -0.05f), new Vector3(w / 2 + 0.02f, h, 0.035f), 0.006f, Quaternion.identity);
                for (float y = 4.05f; y < 3.95f + h - 0.08f; y += 0.075f) pf.Bloc(1, new Vector3(xc, y, -0.075f), new Vector3(w / 2 - 0.08f, 0.02f, 0.012f), 0.002f, Quaternion.Euler(-28, 0, 0));
                pf.Bloc(1, new Vector3(xc, 3.95f + h * 0.5f, -0.07f), new Vector3(w / 2 - 0.04f, 0.06f, 0.016f), 0.003f, Quaternion.identity);
            }
            pf.Bloc(1, new Vector3(xb, 3.95f + h / 2, r - 0.06f), new Vector3(0.04f, h, 0.05f), 0.005f, Quaternion.identity);
            pf.VersObjet("PorteFenetre", f.t, "verte_portefenetre", new[] { M.Get("M_SB_Fond"), M.Get("M_SB_BleuVolet"), M.Get("M_SB_FerBleu") });
            var bal = A.Balcon(f.t, "verte_balcon", 1.35f, 0.46f); bal.transform.localPosition = new Vector3(xb, 3.95f, 0);
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), bal.transform, new Vector3(-0.42f, 0, -0.26f), null, 0.65f);
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_0.9_Terracotta"), bal.transform, new Vector3(0.45f, 0, -0.24f), new Vector3(0, 90, 0), 0.6f);
            P.Poser(P.Projet("Plants/P_Spill_Jasmine_2.6_45"), f.t, new Vector3(f.X(10.6f), 7.25f, -0.08f), null, 0.75f, "Jasmin_Retombant");
            P.Poser(ObjetsSB.LanterneMurale(), f.t, new Vector3(f.X(10.85f) + 1.0f, YB + 2.55f, 0), null, 1f, "Lanterne_PorteVerte");
            // la marche devant la porte et un paillasson de jonc
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.2_Glaze_Green"), f.t, new Vector3(xp + 0.95f, YB, -0.35f), new Vector3(0, 60, 0), 0.85f, "Pot_PorteVerte");
            var nat = new GeoSB(1);
            nat.Bloc(0, new Vector3(xp, YB + 0.008f, -0.35f), new Vector3(0.9f, 0.012f, 0.5f), 0.004f, Quaternion.identity);
            nat.VersObjet("Natte", f.t, "verte_natte", new[] { M.Get("M_SB_Natte") });
        }

        // ==================================================================== 5. la boutique des cages (gauche, rue haute)
        static void BoutiqueCages()
        {
            var f = FacadeRue("Boutique_Cages", -1, ZEsc1Fin, 15f, HwB, YB);
            float xo = f.X(12.1f);
            var baie = A.Ouverture.Arc(xo, 0, 2.0f, 2.0f, 0f, 0.32f);
            var ops = new List<A.Ouverture> { baie, A.OuvertureFenetre(A.TypeFenetre.Volets, xo, 3.55f), A.OuvertureFenetre(A.TypeFenetre.Petite, f.X(14.6f), 1.5f) };
            Batir(f, "cages", ops, new OptionsMur { H = 6.4f, chaux = "M_SB_ChauxChaude", y0 = -1.5f, angleG = false, gargouilles = new[] { f.X(10.2f) } });
            Fen(f, A.TypeFenetre.Volets, xo, 3.55f, "cages_v");
            Fen(f, A.TypeFenetre.Petite, f.X(14.6f), 1.5f, "cages_p");
            var cadre = new GeoSB(2);
            A.EncadrementChaux(cadre, 0, baie, 0.13f, 0.04f, false);
            cadre.VersObjet("Encadrement_Devanture", f.t, "cages_cadre", new[] { M.Get("M_SB_Chaux") });
            // volets de devanture bleus, rabattus contre la façade
            var vol = new GeoSB(1);
            foreach (var sx in new[] { -1f, 1f })
            {
                float xc = xo + sx * (1.0f + 0.15f + 0.5f);
                vol.Bloc(0, new Vector3(xc, 1.0f, -0.05f), new Vector3(0.96f, 1.95f, 0.04f), 0.006f, Quaternion.identity);
                for (int i = 0; i < 3; i++) vol.Bloc(0, new Vector3(xc, 0.35f + i * 0.65f, -0.08f), new Vector3(0.9f, 0.08f, 0.02f), 0.004f, Quaternion.identity);
            }
            vol.VersObjet("Volets_Devanture", f.t, "cages_volets", new[] { M.Get("M_SB_BleuVolet") });
            var inter = Interieur(f, "cages", baie, 2.3f, "M_SB_Tomettes");
            Reperes["BoutiqueCages"] = inter;
            // barre de fer forgé au-dessus de la devanture, avec ses crochets : les cages pendent devant la boutique
            var barre = new GeoSB(1);
            float yb = 2.72f, zb = -0.42f;
            barre.Barre(0, new Vector3(xo - 1.55f, yb, zb), new Vector3(xo + 1.55f, yb, zb), 0.014f);
            foreach (var sx in new[] { -1f, 1f }) { barre.Barre(0, new Vector3(xo + sx * 1.55f, yb, zb), new Vector3(xo + sx * 1.55f, yb + 0.05f, 0), 0.012f); barre.Bloc(0, new Vector3(xo + sx * 1.55f, yb + 0.05f, -0.01f), new Vector3(0.06f, 0.12f, 0.02f), 0.003f, Quaternion.identity); }
            var cages = new (ObjetsSB.FormeCage f, float r, float h, bool bleu, float x, float chute)[]
            {
                (ObjetsSB.FormeCage.Bulbe, 0.17f, 0.24f, false, -1.2f, 0.25f),
                (ObjetsSB.FormeCage.Coupole, 0.13f, 0.2f, true, -0.55f, 0.45f),
                (ObjetsSB.FormeCage.Minaret, 0.2f, 0.3f, false, 0.15f, 0.2f),
                (ObjetsSB.FormeCage.Coupole, 0.15f, 0.22f, false, 0.8f, 0.5f),
                (ObjetsSB.FormeCage.Bulbe, 0.12f, 0.18f, true, 1.35f, 0.3f),
            };
            foreach (var c in cages)
            {
                float hc = ObjetsSB.HauteurCage(c.f, c.r, c.h);
                float yHaut = yb - 0.03f - c.chute;
                barre.Barre(0, new Vector3(xo + c.x, yb, zb), new Vector3(xo + c.x, yHaut, zb), 0.003f, 4); // fil de suspension
                P.Poser(ObjetsSB.Cage(c.f, c.r, c.h, c.bleu, 0), f.t, new Vector3(xo + c.x, yHaut - hc, zb), new Vector3(0, c.x * 60f, 0), 1f, $"Cage_Suspendue_{c.f}");
            }
            barre.VersObjet("Barre_Cages", f.t, "cages_barre", new[] { M.Get("M_SB_FerNoir") });
            // cages posées : sur un tabouret et sur une caisse, de part et d'autre
            P.Poser(P.Projet("Props/P_Stool"), f.t, new Vector3(xo - 1.75f, 0, -0.45f), new Vector3(0, 8, 0), 1f);
            P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Minaret, 0.17f, 0.26f, true, 0), f.t, new Vector3(xo - 1.75f, 0.43f, -0.45f), new Vector3(0, 30, 0), 1f, "Cage_Tabouret");
            var caisse = new GeoSB(1);
            caisse.Bloc(0, new Vector3(xo + 1.8f, 0.2f, -0.42f), new Vector3(0.55f, 0.4f, 0.45f), 0.015f, Quaternion.Euler(0, 6, 0));
            caisse.VersObjet("Caisse", f.t, "cages_caisse", new[] { M.Get("M_SB_BoisNaturel") }, true);
            P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Coupole, 0.19f, 0.26f, false, 0), f.t, new Vector3(xo + 1.8f, 0.4f, -0.42f), new Vector3(0, -20, 0), 1f, "Cage_Caisse");
            P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Bulbe, 0.1f, 0.15f, true, 0), f.t, new Vector3(xo + 1.62f, 0.4f, -0.58f), new Vector3(0, 50, 0), 1f, "Cage_Petite");
            // intérieur : cages sur les étagères, d'autres pendues aux rondins, un atelier (fil et outils)
            P.Poser(P.Projet("Shops/P_Shelf_2.20x0.30"), inter, new Vector3(0, 1.15f, 0.32f + 2.3f - 0.01f), null, 1f, "Etagere");
            P.Poser(P.Projet("Shops/P_Shelf_2.20x0.30"), inter, new Vector3(0, 1.8f, 0.32f + 2.3f - 0.01f), null, 1f, "Etagere2");
            for (int i = 0; i < 4; i++)
            {
                var fo = (ObjetsSB.FormeCage)(i % 3);
                P.Poser(ObjetsSB.Cage(fo, 0.11f + (i % 2) * 0.02f, 0.17f, i % 2 == 0, 0), inter, new Vector3(-0.8f + i * 0.53f, 1.15f, 2.47f), new Vector3(0, i * 40f, 0), 1f);
            }
            for (int i = 0; i < 3; i++)
                P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Coupole, 0.1f, 0.14f, i == 1, 0), inter, new Vector3(-0.6f + i * 0.6f, 1.8f, 2.47f), new Vector3(0, i * 70f, 0), 1f);
            P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Bulbe, 0.16f, 0.22f, false, 0), inter, new Vector3(-0.55f, 2.0f - ObjetsSB.HauteurCage(ObjetsSB.FormeCage.Bulbe, 0.16f, 0.22f) + 0.55f, 1.2f), null, 1f, "Cage_Plafond");
            P.Poser(P.Projet("Shops/P_DisplayTable_0.9x0.5x0.34"), inter, new Vector3(0.55f, 0, 1.3f), new Vector3(0, -8, 0), 1f, "Etabli");
            P.Poser(ObjetsSB.Cage(ObjetsSB.FormeCage.Minaret, 0.14f, 0.2f, false, 0), inter, new Vector3(0.5f, 0.34f, 1.3f), new Vector3(0, 15, 0), 1f, "Cage_EnCours");
            P.Poser(ObjetsSB.Enseigne("M_SB_Enseigne_Cages"), f.t, new Vector3(f.X(14.4f) + 0.0f, 2.95f, 0), null, 1f, "Enseigne_Cages");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.0_Glaze_Green"), f.t, new Vector3(f.X(9.75f), 0, -0.36f), new Vector3(0, 20, 0), 0.9f);
        }

        // ==================================================================== 6. le bois d'olivier et les tissages (gauche, rue haute)
        static void BoutiqueOlivier()
        {
            var f = FacadeRue("Boutique_OlivierTissages", -1, 15f, ZSabat0, HwB, YB);
            float xo = f.X(17.3f);
            var baie = A.Ouverture.Rect(xo, 0, 1.75f, 2.15f, 0.3f);
            var ops = new List<A.Ouverture> { baie, A.OuvertureFenetre(A.TypeFenetre.Grille, f.X(17.3f), 3.5f), A.OuvertureFenetre(A.TypeFenetre.Lucarne, f.X(19.3f), 4.8f) };
            Batir(f, "olivier", ops, new OptionsMur { H = 6.1f, chaux = "M_SB_ChauxBleutee", y0 = -1.5f });
            Fen(f, A.TypeFenetre.Grille, f.X(17.3f), 3.5f, "oliv_g");
            Fen(f, A.TypeFenetre.Lucarne, f.X(19.3f), 4.8f, "oliv_l");
            // linteau de bois d'olivier et piédroits de pierre grise
            var cadre = new GeoSB(2);
            foreach (var sx in new[] { -1f, 1f }) cadre.Bloc(1, new Vector3(xo + sx * (baie.largeur / 2 + 0.09f), baie.naissance / 2, -0.03f), new Vector3(0.18f, baie.naissance, 0.08f), 0.015f, Quaternion.identity);
            cadre.Bloc(0, new Vector3(xo, baie.naissance + 0.11f, -0.05f), new Vector3(baie.largeur + 0.6f, 0.22f, 0.14f), 0.02f, Quaternion.Euler(0, 0, -0.6f));
            for (int i = 0; i < 3; i++) cadre.Bloc(0, new Vector3(xo - 0.5f + i * 0.5f, baie.naissance + 0.4f, -0.07f), new Vector3(0.12f, 0.12f, 0.16f), 0.02f, Quaternion.identity);
            cadre.VersObjet("Encadrement_Devanture", f.t, "oliv_cadre", new[] { M.Get("M_SB_BoisOlivierFonce"), M.Get("M_SB_PierreGrise") });
            var inter = Interieur(f, "olivier", baie, 2.2f, "M_SB_BoisSombre");
            Reperes["BoutiqueOlivier"] = inter;
            // tissages accrochés sur des tringles de part et d'autre de la devanture
            P.Poser(P.Projet("Merchandise/Textiles/P_Hanging_Kilim_Red_0.5x1.7"), f.t, new Vector3(xo - 1.35f, 2.35f, -0.06f), null, 1f, "Kilim_Gauche");
            P.Poser(P.Projet("Merchandise/Textiles/P_Hanging_Mergoum_Indigo_0.6x1.9"), f.t, new Vector3(xo + 1.4f, 2.4f, -0.06f), null, 1f, "Mergoum_Droite");
            P.Poser(P.Projet("Merchandise/Textiles/P_Hanging_Fouta_0.6x0.9"), f.t, new Vector3(xo + 2.1f, 2.15f, -0.06f), null, 1f, "Fouta");
            // tapis roulés debout contre le mur
            P.Poser(P.Projet("Merchandise/Textiles/P_Rolled_Kilim_Ochre_1.5"), f.t, new Vector3(xo - 1.95f, 0.75f, -0.18f), new Vector3(0, 0, 82), 1f, "TapisRoule_1");
            P.Poser(P.Projet("Merchandise/Textiles/P_Rolled_Mergoum_Red_1.3"), f.t, new Vector3(xo - 1.72f, 0.65f, -0.3f), new Vector3(0, 30, 78), 1f, "TapisRoule_2");
            // table d'étal : planches, cuillères, mortier, bols et plateaux en bois d'olivier
            var etal = Groupe("Etal_Olivier", f.t);
            P.Poser(P.Projet("Shops/P_DisplayTable_1.2x0.6x0.32"), etal, new Vector3(xo + 0.1f, 0, -0.55f), null, 1f, "Table");
            float yt = 0.32f;
            P.Poser(ObjetsSB.PlancheOlivier(0), etal, new Vector3(xo - 0.32f, yt, -0.55f), new Vector3(0, 12, 0));
            P.Poser(ObjetsSB.PlancheOlivier(1), etal, new Vector3(xo - 0.3f, yt + 0.022f, -0.6f), new Vector3(0, -8, 0));
            P.Poser(ObjetsSB.Mortier(), etal, new Vector3(xo + 0.12f, yt, -0.45f), new Vector3(0, 30, 0));
            P.Poser(P.Projet("Merchandise/Wood/P_WoodBowl"), etal, new Vector3(xo + 0.45f, yt, -0.6f), null, 1.1f);
            P.Poser(ObjetsSB.Plateau(0.17f), etal, new Vector3(xo + 0.4f, yt, -0.38f), null, 1f);
            for (int i = 0; i < 4; i++) P.Poser(ObjetsSB.Cuillere(0.26f + i * 0.03f), etal, new Vector3(xo + 0.05f + i * 0.02f, yt, -0.72f + i * 0.045f), new Vector3(0, 80 + i * 6, 0));
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Kilim_Red"), f.t, new Vector3(xo + 1.85f, 0, -0.35f), new Vector3(0, 10, 0), 1f);
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Mergoum_Indigo"), f.t, new Vector3(xo + 1.85f, 0.15f, -0.33f), new Vector3(0, 35, 0), 0.9f);
            // intérieur
            P.Poser(P.Projet("Shops/P_Shelf_1.60x0.25"), inter, new Vector3(0, 1.2f, 0.3f + 2.2f - 0.01f), null, 1f);
            P.Poser(P.Projet("Shops/P_Shelf_1.60x0.25"), inter, new Vector3(0, 1.75f, 0.3f + 2.2f - 0.01f), null, 1f);
            for (int i = 0; i < 4; i++) P.Poser(i % 2 == 0 ? P.Projet("Merchandise/Wood/P_WoodBowl") : ObjetsSB.Mortier(), inter, new Vector3(-0.55f + i * 0.37f, 1.2f, 2.38f), new Vector3(0, i * 50f, 0));
            for (int i = 0; i < 3; i++) P.Poser(ObjetsSB.Plateau(0.14f + i * 0.02f), inter, new Vector3(-0.45f + i * 0.45f, 1.75f + 0.16f, 2.44f), new Vector3(-80, 0, 0));
            P.Poser(P.Projet("Merchandise/Textiles/P_Hanging_Kilim_Indigo_1.1x1.6"), inter, new Vector3(-0.9f, 2.4f, 2.0f), new Vector3(0, 90, 0), 1f);
            P.Poser(P.Projet("Merchandise/Wood/P_Chest_PaintedGreen"), inter, new Vector3(0.55f, 0, 1.7f), new Vector3(0, -10, 0), 0.9f);
            P.Poser(ObjetsSB.LanterneMurale(), f.t, new Vector3(f.X(19.75f), 2.95f, 0), null, 1f, "Lanterne_Sabat");
        }

        // ==================================================================== 7. la terrasse sur le golfe (droite, trouée)
        static void Belvedere()
        {
            var t = Groupe("Terrasse_SurLeGolfe", _env);
            // parapet chaulé (95 cm), dessus arrondi, rives adoucies
            var g = new GeoSB(2);
            float x0 = XParapet, ep = 0.32f, h = 0.85f;
            g.Bloc(0, new Vector3(x0 + ep / 2, YB + (h - 0.08f) / 2 - 0.4f, (ZTrou0 + ZTrou1) / 2), new Vector3(ep, h - 0.08f + 0.8f, ZTrou1 - ZTrou0), 0.04f, Quaternion.identity);
            var t2 = Groupe("Parapet", t, new Vector3(x0, YB, (ZTrou0 + ZTrou1) / 2), Quaternion.LookRotation(Vector3.right));
            var cap = new GeoSB(1);
            A.Acrotere(cap, 0, -(ZTrou1 - ZTrou0) / 2, (ZTrou1 - ZTrou0) / 2, h - 0.1f, -0.01f, ep + 0.02f);
            cap.VersObjet("Chaperon", t2, "terrasse_chaperon", new[] { M.Get("M_SB_Chaux") });
            // bande de soubassement côté terrasse
            g.Bloc(1, new Vector3(x0 - 0.015f, YB + 0.22f, (ZTrou0 + ZTrou1) / 2), new Vector3(0.03f, 0.44f, ZTrou1 - ZTrou0 - 0.02f), 0.012f, Quaternion.identity);
            g.VersObjet("Parapet", t, "terrasse_parapet", new[] { M.Get("M_SB_Chaux"), M.Get("M_SB_ChauxSoubassement") }, true);
            Bloqueur("Bloqueur_Parapet", t, new Vector3(x0 + 0.2f, YB + 1.5f, (ZTrou0 + ZTrou1) / 2), new Vector3(0.5f, 3f, ZTrou1 - ZTrou0));
            // les deux pignons qui encadrent la vue : la maison à la porte verte (sud) et la maison à la porte de bois (nord)
            // (leurs faces latérales sont générées par les murs ; on adoucit les arêtes et on habille)
            var bq = P.Poser(ObjetsSB.Banquette(1.6f), t, new Vector3(2.45f, YB, ZTrou0 + 0.02f), new Vector3(0, 180, 0), 1f, "Banquette");
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Kilim_Ochre"), t, new Vector3(2.15f, YB + 0.42f, ZTrou0 + 0.25f), new Vector3(0, 15, 0), 0.9f);
            P.Poser(P.Projet("Merchandise/Textiles/P_Cushion_Mergoum_Red"), t, new Vector3(2.8f, YB + 0.42f, ZTrou0 + 0.24f), new Vector3(0, -10, 0), 0.9f);
            // plateau de thé posé sur la banquette, petit verre
            P.Poser(P.Projet("Merchandise/Copper/P_BrassTray_0.20"), t, new Vector3(2.5f, YB + 0.42f, ZTrou0 + 0.27f), null, 1f);
            P.Poser(P.Projet("Props/P_Jug_Brass"), t, new Vector3(2.5f, YB + 0.43f, ZTrou0 + 0.25f), new Vector3(0, 40, 0), 0.75f);
            // pots sur le chaperon et au pied du parapet
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_1.0_Terracotta"), t, new Vector3(x0 + 0.16f, YB + h - 0.03f, ZTrou0 + 0.6f), null, 0.7f, "Pot_Parapet_1");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_0.9_Terracotta"), t, new Vector3(x0 + 0.16f, YB + h - 0.03f, ZTrou1 - 0.5f), new Vector3(0, 70, 0), 0.65f, "Pot_Parapet_2");
            P.Poser(P.Projet("Merchandise/Pottery/P_Earth_storage_Terracotta"), t, new Vector3(x0 - 0.35f, YB, ZTrou1 - 0.45f), new Vector3(0, 200, 0), 0.9f, "Jarre_Terrasse");
            // bougainvillier qui déborde du pignon nord au-dessus de la terrasse
            var pignon = Groupe("Pignon_Nord", t, new Vector3(2.4f, YB, ZTrou1), Quaternion.LookRotation(Vector3.forward));
            P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_327"), pignon, new Vector3(0.2f, 0, -0.02f), null, 1.2f, "Bougainvillier_Pignon");
            Reperes["Terrasse"] = t;
        }

        // ==================================================================== 8. la maison à la porte de bois (droite, rue haute)
        static void MaisonPorteBois()
        {
            var f = FacadeRue("Maison_PorteDeBois", 1, ZTrou1, ZSabat0, HwB, YB);
            var porte = new PorteSB { Id = "BoisNaturel", Largeur = 1.1f, Naissance = 2.0f, Cintree = false, Vantail = "M_SB_BoisNaturel", Clous = "M_SB_FerNoir", Cadre = CadrePorte.Linteau, Motif = MotifClous.Planches, DeuxAnneaux = false, Tableau = 0.28f, RayonClou = 0.014f };
            float xp = f.X(17.9f);
            var ops = new List<A.Ouverture> { porte.Ouverture(xp), A.OuvertureFenetre(A.TypeFenetre.Petite, f.X(16.5f), 1.6f), A.OuvertureFenetre(A.TypeFenetre.Volets, f.X(18.0f), 3.45f) };
            Batir(f, "portebois", ops, new OptionsMur { H = 6.6f, chaux = "M_SB_ChauxChaude", y0 = -1.5f, angleD = true });
            var p = PortesSB.Construire(f.t, porte); p.transform.localPosition = new Vector3(xp, 0, 0); Reperes["PorteBois"] = p.transform;
            Fen(f, A.TypeFenetre.Petite, f.X(16.5f), 1.6f, "bois_p");
            Fen(f, A.TypeFenetre.Volets, f.X(18.0f), 3.45f, "bois_v", "M_SB_BleuVolet");
            P.Poser(P.Projet("Plants/P_Climber_Jasmine_1.8x3.6_322"), f.t, new Vector3(f.X(19.3f), 0, -0.02f), null, 1.05f, "Jasmin_PorteBois");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.3_Terracotta"), f.t, new Vector3(f.X(19.3f), 0, -0.3f), null, 0.9f);
            P.Poser(P.Projet("Plants/P_Pot_Bougainvillea_0.9_Terracotta"), f.t, new Vector3(f.X(16.3f), 0, -0.32f), new Vector3(0, 45, 0), 0.75f);
            // une chaise basse paillée et une corbeille : la vie de tous les jours
            P.Poser(P.Projet("Props/P_Basket_1.0"), f.t, new Vector3(f.X(16.95f), 0, -0.5f), null, 1f);
        }

        // ==================================================================== 9. le passage voûté (sabat)
        static void Sabat()
        {
            float hw = HwB, H = 6.6f;
            var f = FacadeLibre("Sabat", new Vector3(0, YB, ZSabat0), Vector3.forward, hw * 2 + 0.4f);
            var arc = A.Ouverture.Arc(0, 0, hw * 2, 2.35f, 0f, ZSabat1 - ZSabat0);
            var fen = A.OuvertureFenetre(A.TypeFenetre.Volets, 0.1f, 4.15f);
            A.Mur(f.t, "mur_sabat", f.L, -0.6f, H, ZSabat1 - ZSabat0, 0f, new List<A.Ouverture> { arc, fen }, M.Get("M_SB_Chaux"), M.Get("M_SB_ChauxBleutee"), false);
            var g = new GeoSB(2);
            A.Boudin(g, 0, -f.L / 2, f.L / 2, H - 0.55f, 0f, 0.06f, 0.05f, 0.11f, false);
            A.Acrotere(g, 0, -f.L / 2, f.L / 2, H, -0.03f, 0.34f);
            // arc souligné : bandeau de chaux en relief et filet bleu, comme sur les passages du village
            A.EncadrementChaux(g, 0, arc, 0.16f, 0.05f, false);
            g.VersObjet("Modenature", f.t, "sabat_modenature", new[] { M.Get("M_SB_Chaux"), M.Get("M_SB_ChauxSoubassement") });
            Fen(new Facade { t = f.t, L = f.L }, A.TypeFenetre.Volets, 0.1f, 4.15f, "sabat_v");
            Salissures(f.t, "sabat", f.L, H, new List<A.Ouverture> { arc }, false);
            // bancs de pierre le long des parois du passage, lanterne suspendue sous la voûte
            var t = Groupe("Sabat_Interieur", _env);
            var bancs = new GeoSB(1);
            foreach (var sx in new[] { -1f, 1f }) bancs.Bloc(0, new Vector3(sx * (hw - 0.2f), YB + 0.2f, (ZSabat0 + ZSabat1) / 2 + 0.2f), new Vector3(0.38f, 0.4f, 1.6f), 0.05f, Quaternion.identity);
            bancs.VersObjet("Bancs", t, "sabat_bancs", new[] { M.Get("M_SB_ChauxSoubassement") }, true);
            P.Poser(P.Projet("Lighting/P_Lantern_0.5"), t, new Vector3(0, YB + 2.35f + hw - 0.02f, (ZSabat0 + ZSabat1) / 2), null, 1f, "Lanterne_Voute");
            // parois du passage (collisions : les volumes bâtis de part et d'autre)
            Bloqueur("Masse_Ouest", t, new Vector3(-hw - 1.5f, YB + 3f, (ZSabat0 + ZSabat1) / 2), new Vector3(3f, 6f, ZSabat1 - ZSabat0));
            Bloqueur("Masse_Est", t, new Vector3(hw + 1.5f, YB + 3f, (ZSabat0 + ZSabat1) / 2), new Vector3(3f, 6f, ZSabat1 - ZSabat0));
            Bloqueur("Voute", t, new Vector3(0, YB + 2.35f + hw + 0.5f, (ZSabat0 + ZSabat1) / 2), new Vector3(hw * 2, 1f, ZSabat1 - ZSabat0));
            Reperes["Sabat"] = f.t;
        }

        // ==================================================================== 10. le haut de la rue : escalier, palier, impasse
        static void HautDeLaRue()
        {
            // mur gauche le long de l'escalier et du palier
            var fg = FacadeRue("Mur_HautGauche", -1, ZSabat1, ZFin, HwB, YB);
            var opsG = new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Grille, fg.X(25.6f), 2.0f) };
            Batir(fg, "haut_g", opsG, new OptionsMur { H = 6.4f, chaux = "M_SB_Chaux", soubassement = false });
            Fen(fg, A.TypeFenetre.Grille, fg.X(25.6f), 2.0f, "hautg_g");
            // mur droit le long de l'escalier
            var fd = FacadeRue("Mur_HautDroit", 1, ZSabat1, ZEsc2Fin, HwB, YB);
            Batir(fd, "haut_d", new List<A.Ouverture>(), new OptionsMur { H = 6.2f, chaux = "M_SB_ChauxChaude", soubassement = false, angleG = true });
            // mur du fond (au nord), éclairé par le soleil : niche à carreaux, bougainvillier, banquette
            var ff = FacadeLibre("Mur_DuFond", new Vector3((XImpasse - HwB) / 2, YC, ZFin), Vector3.forward, XImpasse + HwB);
            float xn = -(XImpasse - HwB) / 2;  // dans l'axe de la rue (x = 0)
            var niche = A.Ouverture.Arc(xn + 0.05f, 1.15f, 0.62f, 0.75f, 0.12f, 0.24f);
            Batir(ff, "fond", new List<A.Ouverture> { niche }, new OptionsMur { H = 5.2f, chaux = "M_SB_Chaux" });
            // fond de niche en carreaux, petite jarre bleue
            var fn = new GeoSB(1);
            var cont = GeoSB.ContourArc(0.62f, 0.75f, 0.12f, 18);
            fn.Prisme(0, cont, 0.23f, 0.24f, Matrix4x4.Translate(new Vector3(xn + 0.05f, 1.15f, 0)), true, false, false, new Vector2(0, 0.4f));
            fn.VersObjet("FondDeNiche", ff.t, "fond_niche", new[] { M.Get("M_Tile_Floral") });
            P.Poser(P.Projet("Merchandise/Ceramics/P_Glazed_vase_Cobalt"), ff.t, new Vector3(xn + 0.05f, 1.15f, 0.12f), null, 0.8f, "Vase_Niche");
            P.Poser(P.Projet("Plants/P_Climber_Bougainvillea_1.8x3.6_-93"), ff.t, new Vector3(xn - 1.2f, 0, -0.02f), null, 1.25f, "Bougainvillier_Fond");
            P.Poser(P.Projet("Plants/P_Spill_Bougainvillea_2.6_35"), ff.t, new Vector3(xn - 0.7f, 5.15f, -0.08f), null, 1f);
            P.Poser(ObjetsSB.Banquette(1.3f), ff.t, new Vector3(xn + 1.6f, 0, 0), null, 1f, "Banquette_Fond");
            P.Poser(ObjetsSB.LanterneMurale(), ff.t, new Vector3(xn + 0.75f, 2.4f, 0), null, 1f, "Lanterne_Fond");
            Reperes["MurDuFond"] = ff.t;
            // côté sud de l'impasse (face au nord, à l'ombre)
            var fs = FacadeLibre("Impasse_Sud", new Vector3((HwB + XImpasse) / 2, YC, ZEsc2Fin + 0.02f), Vector3.back, XImpasse - HwB);
            Batir(fs, "impasse_s", new List<A.Ouverture> { A.OuvertureFenetre(A.TypeFenetre.Petite, 0.3f, 1.7f) }, new OptionsMur { H = 5.4f, chaux = "M_SB_ChauxBleutee", angleD = true });
            Fen(fs, A.TypeFenetre.Petite, 0.3f, 1.7f, "imp_p");
            P.Poser(P.Projet("Plants/P_Pot_Jasmine_1.1_Terracotta"), fs.t, new Vector3(1.0f, 0, -0.35f), null, 0.8f);
            // fond de l'impasse : le passage couvert qui mène à la cour des artisans (voir SidiBouRueBuilder.Cour.cs)
            Passage();
        }

        // ==================================================================== lointain : toits du village en contrebas, golfe, cap Bon
        static void Lointain()
        {
            var t = Groupe("Lointain", _env);
            var rng = new System.Random(7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // toits en gradins qui descendent vers la mer (seulement à l'est de la terrasse : c'est la seule vue dégagée)
            var toits = new GeoSB(3); // chaux, verdure, bleu
            for (int i = 0; i < 110; i++)
            {
                float x = R(5f, 75f), z = R(-25f, 80f);
                if (x < 9f && (z < 10f || z > 18f)) continue;
                if (x < 25f && z > 15f && z < 49f) continue;   // emprise de la cour, de l'escalier et de la terrasse du Manar
                if (x < 41f && z > 40f && z < 66f) continue;   // emprise du café, de la ruelle et de la terrasse panoramique
                float y = -2.5f - (x - 5f) * 0.42f + R(-1f, 1f);
                float lx = R(4f, 8f), lz = R(4f, 9f), h = R(3f, 6f);
                toits.Bloc(0, new Vector3(x, y - h / 2, z), new Vector3(lx, h, lz), 0.12f, Quaternion.Euler(0, R(-8f, 8f), 0));
                // acrotère et petites coupoles
                if (rng.NextDouble() < 0.18) toits.Sphere(0, new Vector3(x + R(-1f, 1f), y, z + R(-1f, 1f)), new Vector3(1.4f, 1.1f, 1.4f), 10);
                if (rng.NextDouble() < 0.25) toits.Bloc(2, new Vector3(x - lx / 2 - 0.02f, y - h * 0.6f, z + R(-1.5f, 1.5f)), new Vector3(0.05f, 1.8f, 0.9f), 0.01f, Quaternion.identity);
                if (rng.NextDouble() < 0.35) toits.Sphere(1, new Vector3(x + lx / 2 + 0.8f, y - h + 1.6f, z + R(-2f, 2f)), new Vector3(R(1.2f, 2.2f), R(1.4f, 2.6f), R(1.2f, 2.2f)), 8);
            }
            var go = toits.VersObjet("ToitsEnContrebas", t, "lointain_toits", new[] { M.Get("M_SB_ToitsLointains"), M.Get("M_SB_VerdureLointaine"), M.Get("M_SB_BleuVolet") });
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            // pente sous les toits (terrain) jusqu'à la mer
            var pente = new GeoSB(1);
            pente.Poly(0, new[] { new Vector3(3.6f, -2f, -60f), new Vector3(3.6f, -2f, 90f), new Vector3(140f, -82f, 90f), new Vector3(140f, -82f, -60f) }, Vector3.up);
            pente.VersObjet("Pente", t, "lointain_pente", new[] { M.Get("M_SB_VerdureLointaine") }, false, false);
            // la mer (100 m sous le village) et la côte du golfe : le cap Bon et le Bou Kornine en silhouettes
            var mer = new GeoSB(1);
            float yMer = -80f;
            mer.Poly(0, new[] { new Vector3(-3000f, yMer, -3000f), new Vector3(4000f, yMer, -3000f), new Vector3(4000f, yMer, 4000f), new Vector3(-3000f, yMer, 4000f) }, Vector3.up);
            var gm = mer.VersObjet("Mer", t, "lointain_mer", new[] { M.Get("M_SB_Mer") }, false, false);
            NonStatique(gm); gm.AddComponent<EauAnimee>();
            var cote = new GeoSB(1);
            void Massif(float azimutDeg, float dist, float largeur, float haut, int seed)
            {
                var r2 = new System.Random(seed);
                float a = azimutDeg * Mathf.Deg2Rad;
                Vector3 c = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * dist, tang = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a));
                int n = 24; var hauts = new float[n + 1];
                for (int i = 0; i <= n; i++) { float u = i / (float)n; hauts[i] = haut * Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.7f) * (0.75f + 0.25f * (float)r2.NextDouble()); }
                for (int i = 0; i < n; i++)
                {
                    Vector3 p0 = c + tang * Mathf.Lerp(-largeur / 2, largeur / 2, i / (float)n), p1 = c + tang * Mathf.Lerp(-largeur / 2, largeur / 2, (i + 1) / (float)n);
                    cote.Poly(0, new[] { p0 + Vector3.up * yMer, p1 + Vector3.up * yMer, p1 + Vector3.up * (yMer + hauts[i + 1]), p0 + Vector3.up * (yMer + hauts[i]) }, -c);
                }
            }
            Massif(118f, 2600f, 2200f, 120f, 3);   // la presqu'île du cap Bon, au sud-est
            Massif(160f, 2400f, 900f, 170f, 5);    // le Bou Kornine (silhouette à deux bosses), au sud
            Massif(95f, 3200f, 1600f, 60f, 9);
            var gc = cote.VersObjet("CoteDuGolfe", t, "lointain_cote", new[] { M.Get("M_SB_CoteLointaine") }, false, false);
            // barques de pêche à voile latine au large (le golfe n'est jamais vide)
            var barques = new GeoSB(3); // coque, voile, bois
            foreach (var (bx, bz, cap, k) in new[] { (420f, 60f, 20f, 1.0f), (650f, -140f, -35f, 1.2f), (980f, 260f, 70f, 1.1f), (300f, -40f, 160f, 0.9f) })
            {
                var m = Matrix4x4.TRS(new Vector3(bx, yMer, bz), Quaternion.Euler(0, cap, 0), Vector3.one * k * 2.2f);
                // coque effilée (prisme à section en V, vue de loin)
                barques.Prisme(0, new List<Vector2> { new(-2.6f, 0.5f), new(2.9f, 0.6f), new(2.2f, 0f), new(-2.2f, -0.1f) }, -0.75f, 0.75f, m, true, true, true);
                // mât, antenne et grande voile triangulaire
                barques.Barre(2, m.MultiplyPoint3x4(new Vector3(0.3f, 0.5f, 0)), m.MultiplyPoint3x4(new Vector3(0.3f, 4.2f, 0)), 0.08f * k, 4);
                Vector3 a0 = m.MultiplyPoint3x4(new Vector3(-2.4f, 1.0f, 0)), a1 = m.MultiplyPoint3x4(new Vector3(2.8f, 6.2f, 0)), b0 = m.MultiplyPoint3x4(new Vector3(1.6f, 0.9f, 0));
                barques.Barre(2, a0, a1, 0.06f * k, 4);
                barques.Poly(1, new[] { a0, a1, b0 }, Vector3.Cross(a1 - a0, b0 - a0));
                barques.Poly(1, new[] { a0, b0, a1 }, -Vector3.Cross(a1 - a0, b0 - a0));
            }
            barques.VersObjet("Barques", t, "lointain_barques", new[] { M.Get("M_SB_BoisSombre"), M.Get("M_SB_ToitsLointains"), M.Get("M_SB_BoisSombre") }, false, false);
        }

        static void Limites()
        {
            var t = Groupe("Limites", _jeu);
            // la baie du mur sud est désormais la porte d'arrivée (on arrive de la médina par là) : la limite ne ferme plus que
            // les deux côtés de la baie ; la baie elle-même est fermée par les vantaux, puis par le fond du passage
            foreach (var sx in new[] { -1f, 1f })
                Bloqueur(sx < 0 ? "Limite_Sud_G" : "Limite_Sud_D", t, new Vector3(sx * (LargeurBaieSud / 2f + (HwA + 0.25f - LargeurBaieSud / 2f) / 2f), 1.5f, ZDebut - 0.25f), new Vector3(HwA + 0.25f - LargeurBaieSud / 2f, 3f, 0.5f));
            // fermeture visuelle au sud : façade qui ferme la rue derrière le point de départ, percée de la porte d'arrivée
            var f = FacadeLibre("Mur_Sud", new Vector3(0, YA, ZDebut - 0.2f), Vector3.back, HwA * 2 + 0.4f);
            Batir(f, "sud", new List<A.Ouverture> { A.Ouverture.Arc(0, 0, LargeurBaieSud, NaissanceBaieSud, OutreBaieSud, TableauBaieSud) }, new OptionsMur { H = 7f, chaux = "M_SB_ChauxBleutee", collision = false });
            PorteDArrivee(f.t);
        }

        // ==================================================================== lumière méditerranéenne
        /// <summary>Soleil de fin de matinée venant du sud-sud-est, haut dans le ciel : il remonte la rue, frise les façades ouest (à gauche) et éclaire le mur du fond.</summary>
        public static readonly Quaternion RotationSoleil = Quaternion.Euler(50f, -24f, 0f);

        static void Lumiere(Transform parent)
        {
            var sg = Groupe("Soleil", parent, Vector3.up * 30f, RotationSoleil);
            var soleil = sg.gameObject.AddComponent<Light>();
            soleil.type = LightType.Directional; soleil.color = new Color(1f, 0.95f, 0.86f); soleil.intensity = 2.25f;
            soleil.shadows = LightShadows.Soft; soleil.shadowStrength = 0.9f; soleil.shadowBias = 0.03f; soleil.shadowNormalBias = 0.3f;
            sg.gameObject.AddComponent<UniversalAdditionalLightData>();

            var ciel = new Material(Shader.Find("Skybox/Procedural")) { name = "SKY_SidiBou_Rue" };
            ciel.SetFloat("_SunSize", 0.035f); ciel.SetFloat("_SunSizeConvergence", 6f);
            ciel.SetFloat("_AtmosphereThickness", 0.75f);
            ciel.SetColor("_SkyTint", new Color(0.36f, 0.55f, 0.86f));
            ciel.SetColor("_GroundColor", new Color(0.5f, 0.6f, 0.68f));
            ciel.SetFloat("_Exposure", 1.2f);
            MedinaAssetUtil.EnsureFolder(DossierReglages);
            string cheminCiel = $"{DossierReglages}/SKY_SidiBou_Rue.mat";
            AssetDatabase.DeleteAsset(cheminCiel); AssetDatabase.CreateAsset(ciel, cheminCiel);
            RenderSettings.skybox = ciel; RenderSettings.sun = soleil;
            // lumière renvoyée : le ciel bleu d'en haut, les murs blancs en face, le pavé chaud en bas
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.68f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.64f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.5f, 0.44f, 0.36f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0006f; RenderSettings.fogColor = new Color(0.66f, 0.78f, 0.9f);

            // lumière de rebond : les façades ensoleillées (à gauche) renvoient une lumière chaude sur le côté à l'ombre
            var rebond = Groupe("Rebond_MursBlancs", parent, new Vector3(0, 8, 10), Quaternion.Euler(18, 95, 0)).gameObject.AddComponent<Light>();
            rebond.type = LightType.Directional; rebond.color = new Color(1f, 0.94f, 0.84f); rebond.intensity = 0.32f; rebond.shadows = LightShadows.None;

            foreach (var (n, p, s) in new[] { ("Sonde_BasDeLaRue", new Vector3(0, 2f, 1f), new Vector3(4f, 6f, 14f)), ("Sonde_RueHaute", new Vector3(0, 3f, 14.5f), new Vector3(4f, 6f, 12f)), ("Sonde_Terrasse", new Vector3(2.4f, 2.5f, 13.8f), new Vector3(2.4f, 4f, 3.8f)), ("Sonde_Haut", new Vector3(1.5f, 3.5f, 24f), new Vector3(8f, 6f, 8f)) })
            {
                var rp = Groupe(n, parent, p).gameObject.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Baked; rp.size = s; rp.boxProjection = true; rp.resolution = 256; rp.intensity = 1f;
            }

            var vol = Groupe("Volume_Global", parent).gameObject.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1;
            string chemin = $"{DossierReglages}/VP_SidiBou_Rue.asset";
            AssetDatabase.DeleteAsset(chemin);
            var pr = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(pr, chemin);
            T Ajout<T>() where T : VolumeComponent { var c = pr.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, pr); return c; }
            Ajout<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var ca = Ajout<ColorAdjustments>(); ca.postExposure.Override(0.15f); ca.contrast.Override(12f); ca.saturation.Override(8f);
            var wb = Ajout<WhiteBalance>(); wb.temperature.Override(3f);
            var smh = Ajout<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.94f, 0.98f, 1.08f, 0f));    // ombres bleutées (le ciel)
            smh.highlights.Override(new Vector4(1.03f, 1.0f, 0.96f, 0f));  // hautes lumières légèrement chaudes
            var bl = Ajout<Bloom>(); bl.threshold.Override(1.05f); bl.intensity.Override(0.3f); bl.scatter.Override(0.65f);
            var vig = Ajout<Vignette>(); vig.intensity.Override(0.18f); vig.smoothness.Override(0.45f);
            var gr = Ajout<FilmGrain>(); gr.type.Override(FilmGrainLookup.Thin1); gr.intensity.Override(0.08f);
            EditorUtility.SetDirty(pr);
            vol.sharedProfile = pr;
        }

        static void CuireSondes()
        {
            MedinaAssetUtil.EnsureFolder(DossierScene);
            foreach (var rp in Object.FindObjectsByType<ReflectionProbe>())
            {
                string chemin = $"{DossierScene}/{rp.name}.exr";
                Lightmapping.BakeReflectionProbe(rp, chemin);
                rp.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(chemin);
            }
        }

        // ==================================================================== caméras
        static CinemachineCamera CamFixe(Transform parent, string nom, Vector3 pos, Vector3 vise, float fov, int priorite)
        {
            var go = new GameObject(nom); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(vise - pos));
            var cam = go.AddComponent<CinemachineCamera>(); cam.Priority = priorite;
            var lens = cam.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 8000f; cam.Lens = lens;
            return cam;
        }

        static void Cameras(Transform cams)
        {
            var main = new GameObject("Main Camera"); main.transform.SetParent(cams, false); main.tag = "MainCamera";
            main.transform.position = new Vector3(0.8f, 3.4f, -5f);
            var cam = main.AddComponent<Camera>(); cam.nearClipPlane = 0.1f; cam.farClipPlane = 8000f; cam.fieldOfView = 50f;
            var data = main.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            main.AddComponent<AudioListener>();
            main.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.5f);

            // plans de contrôle qualité (priorité -10 : jamais actifs en jeu)
            var qc = Groupe("_QC", cams);
            CamFixe(qc, "QC_01_LaRue_DepuisLeBas", new Vector3(1.15f, 2.0f, -5.0f), new Vector3(-0.4f, 2.4f, 10f), 58f, -10);
            CamFixe(qc, "QC_02_Ceramiste", new Vector3(-1.1f, 1.55f, -1.1f), new Vector3(HwA, 1.3f, 1.6f), 55f, -10);
            CamFixe(qc, "QC_05_RueHaute", new Vector3(0.6f, 2.0f, 9.6f), new Vector3(-0.3f, 2.2f, 24f), 56f, -10);
            CamFixe(qc, "QC_06_Cages", new Vector3(0.9f, 1.6f, 10.4f), new Vector3(-HwB, 2.0f, 12.3f), 55f, -10);
            CamFixe(qc, "QC_07_Golfe", new Vector3(0.2f, YB + 1.75f, 13.0f), new Vector3(80f, -7f, 18f), 62f, -10);
            CamFixe(qc, "QC_08_Olivier", new Vector3(0.9f, 1.5f, 15.6f), new Vector3(-HwB, 1.0f, 17.4f), 55f, -10);
            CamFixe(qc, "QC_09_Sabat", new Vector3(0.4f, 1.8f, 16.2f), new Vector3(0.2f, 2.6f, 27f), 56f, -10);
        }

        /// <summary>Plan rapproché dans le repère d'un objet (porte, boutique) : face locale -Z.</summary>
        static void PlanSur(Transform parent, string nom, string repere, Vector3 posLocale, Vector3 viseLocale, float fov)
        {
            if (!Reperes.TryGetValue(repere, out var r)) { Rapport.AppendLine($"Repère {repere} absent pour {nom}"); return; }
            CamFixe(parent, nom, r.TransformPoint(posLocale), r.TransformPoint(viseLocale), fov, -10);
        }

        // ==================================================================== gameplay
        static void Gameplay(Transform cams)
        {
            var systemes = Groupe("Systemes", _jeu);
            systemes.gameObject.AddComponent<InputReader>();
            var directeur = systemes.gameObject.AddComponent<CameraDirector>();
            var spawn = Groupe("PlayerSpawn", _jeu, new Vector3(0.2f, YA, -3.6f));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Player_Voyageur.prefab");
            var joueur = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _jeu);
            joueur.name = "Player_Voyageur";
            joueur.transform.SetPositionAndRotation(spawn.position, Quaternion.identity);
            directeur.player = joueur.transform;
            directeur.lookTarget = joueur.transform.Find("CameraTarget");

            // plans rapprochés de contrôle qualité (portes, détails)
            var qc = cams.Find("_QC");
            PlanSur(qc, "QC_03_GrandePorte", "PorteGrandeBleue", new Vector3(0.35f, 1.55f, -2.9f), new Vector3(0, 1.6f, 0), 46f);
            PlanSur(qc, "QC_04_DetailClousHeurtoir", "PorteGrandeBleue", new Vector3(0.3f, 1.55f, -1.2f), new Vector3(0.05f, 1.45f, 0.3f), 34f);
            PlanSur(qc, "QC_10_Moucharabieh", "Moucharabieh", new Vector3(1.4f, -0.9f, -2.6f), new Vector3(0, 0.6f, -0.3f), 42f);
            PlanSur(qc, "QC_11_PorteVerte_Balcon", "PorteVerte", new Vector3(-0.2f, 1.3f, -2.4f), new Vector3(1.0f, 2.2f, 0), 56f);
            PlanSur(qc, "QC_12_PorteDeBois", "PorteBois", new Vector3(0.4f, 1.4f, -2.0f), new Vector3(0, 1.1f, 0), 50f);

            // zones de caméra fixes (cadrages composés à la main, la caméra pivote pour suivre le voyageur)
            var zones = Groupe("Zones", cams);
            // bas de la rue : de haut, depuis le passage sud ; la maison phare à gauche, le céramiste à droite, les marches au fond
            Zone(zones, "BasDeLaRue", new Vector3(0, YA + 2f, 1.25f), new Vector3(HwA * 2 + 0.6f, 5f, 13.6f), 0, new Vector3(0.75f, 3.5f, -5.15f), new Vector3(-0.1f, 1.6f, 6f), 54f);
            // escalier et début de la rue haute : la caméra au pied des marches, vers les cages
            Zone(zones, "Escalier", new Vector3(0, YB + 1.5f, 10.2f), new Vector3(HwA * 2 + 0.6f, 5f, 4.4f), 1, new Vector3(1.1f, 3.3f, 5.6f), new Vector3(-0.6f, 1.9f, 13f), 56f);
            // rue haute : vers le passage voûté
            Zone(zones, "RueHaute", new Vector3(0, YB + 2f, 16.4f), new Vector3(HwB * 2 + 0.4f, 5f, 8.0f), 1, new Vector3(0.9f, YB + 3.2f, 11.0f), new Vector3(-0.2f, YB + 1.4f, 21f), 56f);
            // terrasse : la caméra derrière le voyageur, de l'autre côté de la rue, le golfe en grand
            Zone(zones, "Terrasse", new Vector3((HwB + XParapet) / 2 + 0.3f, YB + 2f, (ZTrou0 + ZTrou1) / 2), new Vector3(XParapet - HwB + 0.6f, 5f, ZTrou1 - ZTrou0 - 0.2f), 3, new Vector3(-0.65f, YB + 1.9f, 14.55f), new Vector3(20f, YB - 3f, 13.4f), 60f);
            // passage voûté et escalier du haut : la caméra dans la rue haute, cadrée par l'arc
            Zone(zones, "Sabat", new Vector3(0, YB + 2f, 22.6f), new Vector3(HwB * 2 + 0.4f, 6f, 4.4f), 2, new Vector3(-0.45f, YB + 2.0f, 17.0f), new Vector3(0.2f, YC + 1.2f, 26f), 52f);
            // palier et impasse : depuis le haut des marches, vers la porte bleue de l'impasse
            Zone(zones, "Palier", new Vector3((XImpasse - HwB) / 2, YC + 2f, (ZEsc2Fin + ZFin) / 2 + 0.2f), new Vector3(XImpasse + HwB, 5f, ZFin - ZEsc2Fin), 2, new Vector3(-1.05f, YC + 2.6f, 23.0f), new Vector3(3.2f, YC + 1.0f, 26f), 58f);

            // parcours de test (le test en mode Play y fait marcher le voyageur et capture depuis la caméra du jeu)
            var route = Groupe("ParcoursDeTest", _jeu);
            var etapes = new (string, Vector3)[]
            {
                ("Etape_01_DevantLaGrandePorte", new Vector3(-0.7f, YA, 1.3f)),
                ("Etape_02_DevantLeCeramiste", new Vector3(0.75f, YA, 3.3f)),
                ("Etape_03_HautDesMarches", new Vector3(0.1f, YB, 10.2f)),
                ("Etape_04_DevantLesCages", new Vector3(-0.5f, YB, 12.4f)),
                ("Etape_05_SurLaTerrasse", new Vector3(2.55f, YB, 13.9f)),
                ("Etape_06_DevantLOlivier", new Vector3(-0.3f, YB, 17.6f)),
                ("Etape_07_SousLeSabat", new Vector3(0f, YB, 21.4f)),
                ("Etape_08_LePalier", new Vector3(0.2f, YC, 25.6f)),
                ("Etape_09_LImpasse", new Vector3(3.9f, YC, 25.8f)),
            };
            foreach (var (n, p) in etapes) Groupe(n, route, p);
            CourGameplay(cams, systemes);
            LanterneDuGuetteur(cams, systemes);
            MarquesDuCloutier(cams, systemes);
            CafeGameplay(cams);
            ArriveeGameplay(cams);
            PorteDeLaCriqueGameplay(cams);
        }

        static void Zone(Transform parent, string nom, Vector3 centre, Vector3 taille, int priorite, Vector3 posCam, Vector3 vise, float fov)
        {
            var z = new GameObject("Zone_" + nom, typeof(BoxCollider));
            z.transform.SetParent(parent, false); z.transform.position = centre; z.layer = 2;
            var box = z.GetComponent<BoxCollider>(); box.isTrigger = true; box.size = taille;
            var zone = z.AddComponent<CameraZone>(); zone.priority = priorite;
            var cam = CamFixe(z.transform, "CM_Zone_" + nom, posCam, vise, fov, 1);
            var comp = cam.gameObject.AddComponent<CinemachineRotationComposer>();
            comp.Damping = new Vector2(1.2f, 1.0f);
            var cs = comp.Composition; cs.DeadZone.Enabled = true; cs.DeadZone.Size = new Vector2(0.3f, 0.24f);
            cs.HardLimits.Enabled = true; cs.HardLimits.Size = new Vector2(0.75f, 0.7f); comp.Composition = cs;
            comp.CenterOnActivate = false;
            zone.zoneCamera = cam;
        }

        // ==================================================================== NavMesh
        static void NavMeshRue(Transform parent)
        {
            var surface = parent.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << 2);
            surface.BuildNavMesh();
            MedinaAssetUtil.EnsureFolder(DossierScene);
            string chemin = $"{DossierScene}/NavMesh_Rue.asset";
            AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(surface.navMeshData, chemin);
            EditorUtility.SetDirty(surface);
        }

        public static string VerifierNavMesh()
        {
            var sb = new StringBuilder("== NavMesh de la rue\n");
            var route = GameObject.Find("ParcoursDeTest"); var depart = GameObject.Find("PlayerSpawn");
            if (route == null || depart == null) return sb.AppendLine("   parcours introuvable").ToString();
            Vector3 prec = depart.transform.position; int ok = 0, total = 0;
            foreach (Transform e in route.transform)
            {
                total++;
                if (!NavMesh.SamplePosition(prec, out var a, 1.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(e.position, out var b, 1.5f, NavMesh.AllAreas)) { sb.AppendLine($"   {e.name} : hors NavMesh"); prec = e.position; continue; }
                var path = new NavMeshPath(); NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                bool c = path.status == NavMeshPathStatus.PathComplete; if (c) ok++;
                sb.AppendLine($"   {e.name} : {(c ? "OK" : "ÉCHEC " + path.status)}");
                prec = e.position;
            }
            return sb.AppendLine($"   => {ok}/{total}").ToString();
        }

        static void AjouterAuxBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }

        public static string Statistiques()
        {
            var rs = Object.FindObjectsByType<MeshRenderer>();
            long tris = 0;
            foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) tris += mf.sharedMesh.GetIndexCount(i) / 3; }
            return $"Rendus : {rs.Length}, triangles : {tris:N0}, lumières : {Object.FindObjectsByType<Light>().Length}";
        }

        // ==================================================================== revue : captures et test en jeu
        public static string DossierCaptures(string phase) => Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Screenshots", "SidiBou", phase);

        /// <summary>Rend chaque plan QC_* (caméras de contrôle) en 1600 x 900 avec le post-traitement.</summary>
        public static string CapturerQC(string phase)
        {
            string dossier = DossierCaptures(phase); Directory.CreateDirectory(dossier);
            var sb = new StringBuilder($"Captures dans {dossier}\n");
            foreach (var c in Object.FindObjectsByType<CinemachineCamera>().Where(c => c.name.StartsWith("QC_")).OrderBy(c => c.name))
            {
                Rendre(Path.Combine(dossier, c.name + ".png"), c.transform.position, c.transform.rotation, c.Lens.FieldOfView);
                sb.AppendLine("   " + c.name);
            }
            return sb.ToString();
        }

        public static void Rendre(string fichier, Vector3 pos, Quaternion rot, float fov, int w = 1600, int h = 900)
        {
            var go = new GameObject("_CameraCapture") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var cam = go.AddComponent<Camera>();
                go.transform.SetPositionAndRotation(pos, rot);
                cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 8000f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(fichier, tex.EncodeToPNG());
                cam.targetTexture = null;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Lance le test en mode Play : le voyageur parcourt la rue, une capture depuis la caméra du jeu à chaque étape.</summary>
        [MenuItem("Tools/Portes de Tunisie/Sidi Bou Saïd/Tester la rue des artisans (mode Play)", priority = 32)]
        public static void LancerTest() => LancerTest("Rue_Jeu");

        public static void LancerTest(string phase)
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var rapport = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Temp", "SidiBouParcours", "report.txt");
            if (File.Exists(rapport)) File.Delete(rapport);
            ChallengeTestTools.UseEphemeralSave();
            SessionState.SetString(PortesDeTunisie.SidiBou.DevTools.SidiBouParcoursTest.FlagCaptures, phase);
            SessionState.SetBool(PortesDeTunisie.SidiBou.DevTools.SidiBouParcoursTest.Flag, true);
            EditorApplication.EnterPlaymode();
        }
    }
}

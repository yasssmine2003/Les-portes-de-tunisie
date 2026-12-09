using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Quelques dromadaires autour de l'oasis : deux couchés près de la palmeraie (l'un sous sa couverture tissée, à la halte),
    /// un debout au bord de l'oasis, tête basse, et un petit groupe (un debout, un couché) au nord du bassin.
    /// Modèles sculptés dans Blender (Assets/Sahara/Art/Oasis/Dromadaire), deux niveaux de détail, cou et tête animés légèrement.
    /// </summary>
    public static partial class SaharaBuilder
    {
        const string DossierDromadaire = "Assets/Sahara/Art/Oasis/Dromadaire";

        /// <summary>Commande « dromadaires » : (re)place les dromadaires dans l'oasis déjà construite.</summary>
        public static string InstallerDromadaires()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            if (racine == null) return "ÉCHEC : racine introuvable";
            _env = racine.Find("Environnement"); _jeu = racine.Find("Gameplay");
            var terrain = _env.Find("Erg")?.GetComponentsInChildren<Terrain>().FirstOrDefault(t => t.name == "Erg_0_0");
            var oasis = _env.Find(NomOasis);
            if (terrain == null || oasis == null) return "ÉCHEC : terrain ou oasis introuvable";
            float ty = terrain.transform.position.y;
            string r = PlacerDromadaires(oasis, (x, z) => terrain.SampleHeight(new Vector3(x, 0, z)) + ty);
            EditorSceneManager.MarkSceneDirty(oasis.gameObject.scene);
            EditorSceneManager.SaveScene(oasis.gameObject.scene);
            AssetDatabase.SaveAssets();
            return r;
        }

        static void ImporterDromadaires()
        {
            foreach (var nom in new[] { "Debout", "Couche", "Couche_Couverture" })
            {
                var imp = AssetImporter.GetAtPath($"{DossierDromadaire}/SM_Dromadaire_{nom}.fbx") as ModelImporter;
                if (imp == null) continue;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.animationType = nom == "Couche_Couverture" ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
                imp.importAnimation = false; imp.importCameras = false; imp.importLights = false;
                imp.isReadable = false; imp.meshCompression = ModelImporterMeshCompression.Low;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
            }
            foreach (var chemin in TexturesDe($"{DossierDromadaire}/Textures"))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(chemin);
                bool normale = chemin.EndsWith("_Normal.png");
                ti.textureType = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !normale; ti.maxTextureSize = chemin.Contains("Couverture") ? 512 : 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
        }

        static IEnumerable<string> TexturesDe(string dossier) =>
            System.IO.Directory.GetFiles(dossier, "*.png").Select(p => p.Replace('\\', '/'));

        static Material MatDromadaire(string nom, string baseTex, string normTex, Color teinte, float lisse)
        {
            string chemin = $"{DossierDromadaire}/M_DR_{nom}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, chemin); }
            m.shader = sh;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierDromadaire}/Textures/{baseTex}.png"));
            m.SetColor("_BaseColor", teinte); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", 0f);
            var n = normTex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierDromadaire}/Textures/{normTex}.png");
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static string PlacerDromadaires(Transform oasis, System.Func<float, float, float> sol)
        {
            ImporterDromadaires();
            var debout = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierDromadaire}/SM_Dromadaire_Debout.fbx");
            var couche = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierDromadaire}/SM_Dromadaire_Couche.fbx");
            var tapis = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierDromadaire}/SM_Dromadaire_Couche_Couverture.fbx");
            if (debout == null || couche == null) return "dromadaires : modèles introuvables";
            // trois robes : sable, fauve, plus claire (mêmes textures, teinte différente)
            var robesD = new[] { MatDromadaire("Debout_Sable", "T_DR_Debout_Base", "T_DR_Debout_Normal", Color.white, 0.08f),
                                 MatDromadaire("Debout_Fauve", "T_DR_Debout_Base", "T_DR_Debout_Normal", new Color(0.88f, 0.80f, 0.72f), 0.08f) };
            var robesC = new[] { MatDromadaire("Couche_Sable", "T_DR_Couche_Base", "T_DR_Couche_Normal", Color.white, 0.08f),
                                 MatDromadaire("Couche_Clair", "T_DR_Couche_Base", "T_DR_Couche_Normal", new Color(1.08f, 1.06f, 1.02f), 0.08f),
                                 MatDromadaire("Couche_Fauve", "T_DR_Couche_Base", "T_DR_Couche_Normal", new Color(0.90f, 0.80f, 0.70f), 0.08f) };
            var matTapis = MatDromadaire("Couverture", "T_DR_Couverture", null, Color.white, 0.12f);

            var ancien = oasis.Find("Dromadaires"); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            var groupe = new GameObject("Dromadaires").transform; groupe.SetParent(oasis, false);
            groupe.position = oasis.position;

            // stipes des dattiers : on ne pose pas un dromadaire dans un tronc
            var stipes = new List<Vector2>();
            var col = oasis.Find("Collisions_Stipes");
            if (col != null) foreach (var cc in col.GetComponents<CapsuleCollider>()) { var c = col.TransformPoint(cc.center); stipes.Add(new Vector2(c.x, c.z)); }
            var halte = oasis.Find("Halte_Abri")?.GetComponent<MeshRenderer>();

            // (position relative au centre, cap, debout ?, robe, tête : baissée / tournée, couverture)
            var plan = new (Vector2 p, float cap, bool debout, int robe, Vector2 tete, bool couverture, string nom)[]
            {
                (new Vector2(15f, -23f), 205f, false, 0, new Vector2(-6f, 25f), false, "Couche_Palmeraie"),
                (new Vector2(-18.5f, -1.5f), 70f, false, 2, new Vector2(4f, -15f), true, "Couche_Halte_Couverture"),
                (new Vector2(47f, 9f), 245f, true, 0, new Vector2(70f, 10f), false, "Debout_Lisiere_TeteBasse"),
                (new Vector2(7f, 39f), 165f, true, 1, new Vector2(8f, -12f), false, "Debout_Groupe"),
                (new Vector2(11.5f, 42.5f), 115f, false, 1, new Vector2(-4f, 30f), false, "Couche_Groupe"),
            };
            var rnd = new System.Random(17);
            var poses = new List<string>();
            foreach (var d in plan)
            {
                var c = OasisSA.Centre + d.p;
                // à l'écart de l'eau, des stipes et de l'abri : petite recherche en spirale
                for (int k = 0; k < 40; k++)
                {
                    bool ok = OasisSA.DistanceRive(c - OasisSA.Centre) > 4f && stipes.All(s => (s - c).magnitude > 2.4f)
                              && (halte == null || !halte.bounds.Intersects(new Bounds(new Vector3(c.x, halte.bounds.center.y, c.y), new Vector3(3f, 10f, 3.5f))));
                    if (ok) break;
                    float a = k * 2.4f, r = 0.8f + k * 0.25f;
                    c = OasisSA.Centre + d.p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                }
                var fwd = new Vector3(Mathf.Sin(d.cap * Mathf.Deg2Rad), 0, Mathf.Cos(d.cap * Mathf.Deg2Rad));
                var droite = Vector3.Cross(Vector3.up, fwd);
                // posé sur la pente : quatre appuis (pieds ou genoux), le corps suit la pente à moitié
                float L = d.debout ? 0.7f : 0.8f, W = 0.3f;
                Vector3 P(float f, float s) { var q = new Vector3(c.x, 0, c.y) + fwd * f + droite * s; q.y = sol(q.x, q.z); return q; }
                var av = (P(L, -W) + P(L, W)) * 0.5f; var ar = (P(-L, -W) + P(-L, W)) * 0.5f;
                var ga = (P(L, -W) + P(-L, -W)) * 0.5f; var dr = (P(L, W) + P(-L, W)) * 0.5f;
                var n = Vector3.Cross(av - ar, dr - ga).normalized; if (n.y < 0) n = -n;
                n = Vector3.Slerp(Vector3.up, n, d.debout ? 0.35f : 0.7f);
                float y = Mathf.Min(av.y, ar.y, ga.y, dr.y) + (d.debout ? 0.0f : 0.02f);
                var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, n), n);

                var go = (GameObject)PrefabUtility.InstantiatePrefab(d.debout ? debout : couche, groupe);
                go.name = "Dromadaire_" + d.nom;
                go.transform.SetPositionAndRotation(new Vector3(c.x, y - 0.03f, c.y), rot);
                go.transform.localScale = Vector3.one * (0.95f + 0.09f * (float)rnd.NextDouble());
                var robe = d.debout ? robesD[d.robe % robesD.Length] : robesC[d.robe % robesC.Length];
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    smr.sharedMaterial = robe; smr.updateWhenOffscreen = false;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    smr.skinnedMotionVectors = false;
                }
                var vie = go.AddComponent<DromadaireVivant>();
                var anim = go.GetComponent<Animator>(); if (anim != null) Object.DestroyImmediate(anim);   // pas de clip : les os sont menés par DromadaireVivant
                vie.pose = d.tete; vie.amplitude = d.tete.x > 40f ? 0.6f : 1f; vie.graine = (float)rnd.NextDouble() * 100f;
                var bc = go.AddComponent<BoxCollider>();
                bc.center = d.debout ? new Vector3(0, 1.1f, 0) : new Vector3(0, 0.6f, 0);
                bc.size = d.debout ? new Vector3(0.8f, 2.2f, 2.3f) : new Vector3(1.0f, 1.2f, 2.3f);
                if (d.couverture && tapis != null)
                {
                    var t = (GameObject)PrefabUtility.InstantiatePrefab(tapis, go.transform);
                    t.name = "Couverture_Tissee";
                    t.transform.localPosition = tapis.transform.localPosition; t.transform.localRotation = tapis.transform.localRotation; t.transform.localScale = Vector3.one;
                    foreach (var mr in t.GetComponentsInChildren<MeshRenderer>()) mr.sharedMaterial = matTapis;
                }
                poses.Add($"{d.nom} ({c.x:0},{c.y:0})");
            }
            return $"dromadaires : {plan.Length} placés — " + string.Join(", ", poses);
        }
    }
}

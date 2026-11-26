using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// La clé de Sidi Bou Saïd, objet 3D construit par le code : anneau ajouré (couronne de perles, étoile à huit branches de deux
    /// carrés entrelacés, rosace centrale), fleuron au croissant, collet mouluré, tige gravée de chevrons et cerclée, panneton à
    /// dents. Bronze doré gravé (texture procédurale) et patine sombre. Taille réelle : environ 20 cm.
    /// Repère : pivot au collet, tige vers +X, faces de l'anneau dans le plan XY, épaisseur selon Z.
    /// Produit : le prefab, ses matériaux, la gravure, l'illustration du carnet et l'objet (Resources/Items/ITEM_CleSidiBou).
    /// </summary>
    public static class CleSidiBouBuilder
    {
        public const string ItemPath = "Assets/_Project/Resources/Items/ITEM_CleSidiBou.asset";
        const string PrefabFolder = "Assets/_Project/Prefabs/Items", ArtFolder = "Assets/_Project/Art/Items";
        public const string ItemId = "item.cle.sidibou";

        public static KeyItemData Build()
        {
            MedinaAssetUtil.EnsureFolder(PrefabFolder); MedinaAssetUtil.EnsureFolder(ArtFolder); MedinaAssetUtil.EnsureFolder("Assets/_Project/Resources/Items");
            var gravure = Engraving();
            var bronze = Mat("M_Cle_Bronze", m =>
            {
                m.SetColor("_BaseColor", new Color(0.93f, 0.7f, 0.36f)); m.SetTexture("_BaseMap", gravure);
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 0.74f);
            });
            var patine = Mat("M_Cle_Patine", m =>
            {
                m.SetColor("_BaseColor", new Color(0.36f, 0.24f, 0.11f)); m.SetTexture("_BaseMap", null);
                m.SetFloat("_Metallic", 0.85f); m.SetFloat("_Smoothness", 0.42f);
            });

            var mb = new MeshBuilder(2);
            var temp = new List<Mesh>();
            Mesh T(Mesh m) { temp.Add(m); return m; }
            Vector3 c = new(-0.052f, 0f, 0f); // centre de l'anneau

            // ---- l'anneau ajouré
            mb.AddMesh(0, T(Torus(0.036f, 0.0055f, 64, 12, 360f, 3f)), Matrix4x4.Translate(c));
            mb.AddMesh(0, T(Torus(0.0165f, 0.0026f, 40, 8, 360f, 2f)), Matrix4x4.Translate(c));
            mb.AddMesh(1, T(Torus(0.0295f, 0.0012f, 56, 6, 360f, 1f)), Matrix4x4.Translate(c + new Vector3(0, 0, -0.0045f))); // filet sombre gravé
            mb.AddMesh(1, T(Torus(0.0295f, 0.0012f, 56, 6, 360f, 1f)), Matrix4x4.Translate(c + new Vector3(0, 0, 0.0045f)));
            // étoile à huit branches : deux carrés entrelacés, sommets sur l'anneau
            for (int sq = 0; sq < 2; sq++)
                for (int k = 0; k < 4; k++)
                {
                    float a0 = (sq * 45f + 45f + k * 90f) * Mathf.Deg2Rad, a1 = a0 + Mathf.PI / 2f;
                    Vector3 p = c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.031f, q = c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.031f;
                    Bar(mb, 0, p, q, 0.0034f, 0.0052f);
                }
            // rosace centrale : bouton, huit pétales
            mb.AddMesh(0, MedinaKit.SphereMesh, Matrix4x4.TRS(c, Quaternion.identity, new Vector3(0.0125f, 0.0125f, 0.0095f)));
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                mb.AddMesh(0, MedinaKit.SphereMesh, Matrix4x4.TRS(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.0105f, Quaternion.Euler(0, 0, k * 45f + 22.5f), new Vector3(0.0075f, 0.0042f, 0.0055f)));
            }
            // couronne de perles autour de l'anneau
            for (int k = 0; k < 20; k++)
            {
                float a = k / 20f * Mathf.PI * 2f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0f)) < 14f) continue; // place du collet
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180f)) < 14f) continue; // place du fleuron
                mb.AddMesh(0, MedinaKit.SphereMesh, Matrix4x4.TRS(c + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.0435f, Quaternion.identity, Vector3.one * 0.0068f));
            }
            // fleuron : bulbe tourné et croissant
            mb.AddMesh(0, T(Lathe(new[] { new Vector2(0, 0.0058f), new Vector2(0.004f, 0.0068f), new Vector2(0.008f, 0.0045f), new Vector2(0.011f, 0.0062f), new Vector2(0.0145f, 0.0028f), new Vector2(0.017f, 0f) }, 20, 1f, 40f)),
                Matrix4x4.TRS(c + new Vector3(-0.0405f, 0, 0), Quaternion.Euler(0, 180, 0), Vector3.one));
            var cr = c + new Vector3(-0.0665f, 0, 0);
            mb.AddMesh(0, T(Torus(0.0095f, 0.0024f, 36, 8, 250f, 1f)), Matrix4x4.TRS(cr, Quaternion.Euler(0, 0, 55f), Vector3.one));
            mb.AddMesh(0, MedinaKit.SphereMesh, Matrix4x4.TRS(cr + new Vector3(-0.0035f, 0, 0), Quaternion.identity, Vector3.one * 0.0042f));

            // ---- collet mouluré
            mb.AddMesh(0, T(Lathe(new[] { new Vector2(-0.0135f, 0.0035f), new Vector2(-0.012f, 0.0076f), new Vector2(-0.0092f, 0.0098f), new Vector2(-0.0062f, 0.0074f), new Vector2(-0.0032f, 0.0089f),
                                         new Vector2(0.0008f, 0.0063f), new Vector2(0.004f, 0.0076f), new Vector2(0.0082f, 0.0052f) }, 28, 2f, 60f)), Matrix4x4.identity);
            mb.AddMesh(1, T(Torus(0.0064f, 0.0009f, 28, 5, 360f, 1f)), Matrix4x4.TRS(new Vector3(-0.0048f, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one));

            // ---- tige gravée, cerclée de bagues, bout arrondi
            mb.AddMesh(0, T(Lathe(new[] { new Vector2(0.008f, 0.0049f), new Vector2(0.136f, 0.0049f) }, 28, 2f, 7.5f)), Matrix4x4.identity);
            foreach (var x in new[] { 0.032f, 0.068f })
            {
                mb.AddMesh(0, T(Torus(0.0058f, 0.0014f, 28, 6, 360f, 1f)), Matrix4x4.TRS(new Vector3(x, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one));
                mb.AddMesh(0, T(Torus(0.0057f, 0.0011f, 28, 6, 360f, 1f)), Matrix4x4.TRS(new Vector3(x + 0.004f, 0, 0), Quaternion.Euler(0, 90, 0), Vector3.one));
            }
            mb.AddMesh(0, T(Lathe(new[] { new Vector2(0.136f, 0.0049f), new Vector2(0.139f, 0.0056f), new Vector2(0.143f, 0.0043f), new Vector2(0.1465f, 0f) }, 28, 1f, 40f)), Matrix4x4.identity);

            // ---- panneton : traverse et dents de longueurs différentes (les gardes de la serrure)
            const float z = 0.0044f;
            void B(float x0, float x1, float y0, float y1, int sub = 0) => mb.BevelBox(sub, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0), new Vector3(x1 - x0, y1 - y0, z), 0.0006f, Quaternion.identity);
            B(0.099f, 0.133f, -0.0135f, -0.0035f);
            B(0.099f, 0.105f, -0.034f, -0.0135f);
            B(0.1095f, 0.1145f, -0.0265f, -0.0135f);
            B(0.1185f, 0.1235f, -0.031f, -0.0135f);
            B(0.128f, 0.133f, -0.0365f, -0.0135f);
            B(0.1185f, 0.133f, -0.0365f, -0.0325f);
            B(0.1005f, 0.1315f, -0.0094f, -0.0084f, 1); // filet gravé sur la traverse

            var go = mb.ToObject("Cle", null, "cle_sidibou", new[] { bronze, patine });
            foreach (var m in temp) Object.DestroyImmediate(m);
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var root = new GameObject("P_Cle_SidiBou");
            go.transform.SetParent(root.transform, false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/P_Cle_SidiBou.prefab");
            Object.DestroyImmediate(root);

            var item = AssetDatabase.LoadAssetAtPath<KeyItemData>(ItemPath);
            if (item == null) { item = ScriptableObject.CreateInstance<KeyItemData>(); AssetDatabase.CreateAsset(item, ItemPath); }
            item.id = ItemId; item.nameFr = "La clé de Sidi Bou Saïd"; item.nameAr = "مفتاح سيدي بو سعيد"; item.category = "Objet précieux";
            item.obtainedMessage = "Vous avez obtenu la clé de Sidi Bou Saïd !";
            item.description = "Bronze doré gravé de chevrons ; dans l'anneau ajouré, une étoile à huit branches et une rosace ; au sommet, un croissant. Apparue quand les quatre motifs de la médina ont été réunis, elle ouvre Bab el Bhar et le chemin de Sidi Bou Saïd.";
            item.historyNote = "Reconstitution : clé imaginée pour le jeu, d'après les grandes clés de fer forgé et des motifs répandus au Maghreb (étoile à huit branches, croissant), sans copier un objet connu.";
            item.prefab = prefab;
            item.illustration = RenderIllustration(prefab);
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssets();
            Debug.Log("[Clé] Clé de Sidi Bou Saïd construite.");
            return item;
        }

        // ---------------------------------------------------------------- matériaux et gravure
        static Material Mat(string name, System.Action<Material> fill)
        {
            string path = $"{ArtFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, path); }
            fill(m);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Gravure : rangées de chevrons et de points, comme on en burinait sur le métal (texture 256², en tuile).</summary>
        static Texture2D Engraving()
        {
            string path = $"{ArtFolder}/T_Cle_Gravure.png";
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
            var rng = new System.Random(7);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N, g = 1f;
                    // trois bandes de chevrons, séparées de rangées de points
                    float band = Mathf.Repeat(v * 3f, 1f);
                    if (band < 0.62f)
                    {
                        float cv = Mathf.Abs(Mathf.Repeat(u * 8f, 1f) - 0.5f) * 0.62f; // zigzag
                        float d = Mathf.Abs(Mathf.Repeat(band - cv, 0.2f) - 0.1f);
                        if (d < 0.022f) g = 0.36f;
                    }
                    else if (band > 0.72f && band < 0.9f)
                    {
                        float du = Mathf.Repeat(u * 16f, 1f) - 0.5f, dv = (band - 0.81f) / 0.18f;
                        if (du * du + dv * dv < 0.06f) g = 0.42f;
                    }
                    else if (Mathf.Abs(band - 0.67f) < 0.012f || Mathf.Abs(band - 0.95f) < 0.012f) g = 0.5f;
                    g *= 0.94f + 0.06f * (float)rng.NextDouble();
                    tex.SetPixel(x, y, new Color(g, g, g));
                }
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat; imp.sRGBTexture = true; imp.mipmapEnabled = true; imp.anisoLevel = 4;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------------------------------------------------------- illustration du carnet (fond transparent)
        static Sprite RenderIllustration(GameObject prefab)
        {
            string path = $"{ArtFolder}/UI_Cle_SidiBou.png";
            const int W = 768, H = 768;
            var stage = new GameObject("_CleStage") { hideFlags = HideFlags.HideAndDontSave };
            stage.transform.position = new Vector3(0, -500f, 0);
            try
            {
                var key = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                key.hideFlags = HideFlags.HideAndDontSave;
                key.transform.SetParent(stage.transform, false);
                key.transform.localRotation = Quaternion.Euler(0, 0, -55f) * Quaternion.Euler(18f, 0, 0);
                key.transform.localPosition = new Vector3(-0.021f, 0.03f, 0); // centre de la clé (x ≈ 0,034) ramené au centre de l'image
                void L(Vector3 dir, Color col, float i)
                {
                    var l = new GameObject("L").AddComponent<Light>(); l.transform.SetParent(stage.transform, false);
                    l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(dir); l.color = col; l.intensity = i;
                }
                L(new Vector3(-0.4f, -0.6f, 1f), new Color(1f, 0.93f, 0.8f), 1.6f);
                L(new Vector3(0.8f, 0.2f, 0.6f), new Color(0.75f, 0.82f, 1f), 0.7f);
                L(new Vector3(0f, 0.5f, -1f), new Color(1f, 0.8f, 0.5f), 0.6f);
                var camGo = new GameObject("Cam"); camGo.transform.SetParent(stage.transform, false);
                camGo.transform.localPosition = new Vector3(0, 0, -0.6f);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = 0.128f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 2f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
                cam.cullingMask = ~0;
                var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None;
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
                File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally { Object.DestroyImmediate(stage); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------------------------------------------------------- géométrie
        /// <summary>Barre rectangulaire de p à q (plan XY), largeur w, épaisseur t.</summary>
        static void Bar(MeshBuilder mb, int sub, Vector3 p, Vector3 q, float w, float t)
        {
            var d = q - p;
            mb.BevelBox(sub, (p + q) / 2f, new Vector3(d.magnitude + w * 0.6f, w, t), 0.0008f, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
        }

        /// <summary>Tore dans le plan XY (axe Z), éventuellement partiel (arc en degrés, centré sur +X). UV : u le long de l'anneau.</summary>
        static Mesh Torus(float R, float r, int seg, int tubeSeg, float arcDeg, float uRepeat)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            bool full = arcDeg >= 359.9f; float arc = arcDeg * Mathf.Deg2Rad, a0 = full ? 0f : -arc / 2f;
            int rows = full ? seg : seg + 1;
            for (int i = 0; i <= seg; i++)
            {
                float a = a0 + arc * i / seg; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int j = 0; j <= tubeSeg; j++)
                {
                    float b = j / (float)tubeSeg * Mathf.PI * 2f;
                    var nn = dir * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v.Add(dir * R + nn * r); n.Add(nn); uv.Add(new Vector2(i / (float)seg * uRepeat * 4f, j / (float)tubeSeg));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < tubeSeg; j++)
                {
                    int a = i * (tubeSeg + 1) + j, b = a + tubeSeg + 1;
                    t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                }
            if (!full) // bouts arrondis
                foreach (var (idx, s) in new[] { (0, -1f), (seg, 1f) })
                {
                    float a = a0 + arc * idx / seg; var p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * R;
                    var tan = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * s;
                    int ci = v.Count; v.Add(p + tan * r * 0.6f); n.Add(tan); uv.Add(Vector2.zero);
                    for (int j = 0; j < tubeSeg; j++)
                    {
                        int q0 = idx * (tubeSeg + 1) + j;
                        t.AddRange(new[] { q0, ci, q0 + 1, q0, q0 + 1, ci }); // bout fermé des deux côtés
                    }
                }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            return m; // les normales explicites (vers l'extérieur du tube) suivent l'ordre des triangles ci-dessus
        }

        /// <summary>Tour le long de l'axe X : profil (x, rayon). UV : u autour (répété), v = x × échelle.</summary>
        static Mesh Lathe(Vector2[] profile, int sides, float uRepeat, float vScale)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < profile.Length; i++)
                for (int j = 0; j <= sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    v.Add(new Vector3(profile[i].x, Mathf.Cos(a) * profile[i].y, Mathf.Sin(a) * profile[i].y));
                    uv.Add(new Vector2(j / (float)sides * uRepeat, profile[i].x * vScale));
                }
            for (int i = 0; i < profile.Length - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * (sides + 1) + j, b = a + sides + 1;
                    t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals();
            return m;
        }
    }
}

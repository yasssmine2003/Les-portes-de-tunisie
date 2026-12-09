using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Retire toute écriture arabe de Sidi Bou Saïd et du Sahara : textes 3D et d'interface des deux scènes, champs de texte
    /// des composants (titres, phrases du voile, répliques…) et des données (défis, découvertes, objets) propres à ces deux
    /// chapitres. Les données partagées avec la Médina ne sont pas touchées. Commande « sansarabe ».
    /// </summary>
    public static class SansArabe
    {
        static readonly string[] Scenes = { "Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity", "Assets/Sahara/Scenes/Sahara_GrandErg_Douz.unity" };

        public static bool Arabe(char c) => (c >= '؀' && c <= 'ۿ') || (c >= 'ݐ' && c <= 'ݿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');
        public static bool Contient(string s) => !string.IsNullOrEmpty(s) && s.Any(Arabe);

        /// <summary>Le texte sans ses lettres arabes, ni les séparateurs qui ne séparent plus rien.</summary>
        public static string Nettoyer(string s)
        {
            if (!Contient(s)) return s;
            var lignes = s.Split('\n').Select(l =>
            {
                if (!l.Any(Arabe)) return l;
                var sb = new StringBuilder(); foreach (var c in l) if (!Arabe(c) && c != '‏' && c != '‎') sb.Append(c);
                var r = sb.ToString().Trim();
                r = r.Trim('·', '—', '-', '–', '|', '/', '(', ')', '«', '»', ',', ':', ' ').Trim();
                r = r.Replace("()", "").Replace("( )", "").Replace("« »", "").Replace("«»", "").Trim();
                return r;
            }).ToList();
            // lignes vidées : on retire aussi les lignes vides en trop
            var outl = new List<string>();
            foreach (var l in lignes) { if (l.Length == 0 && (outl.Count == 0 || outl[^1].Length == 0)) continue; outl.Add(l); }
            while (outl.Count > 0 && outl[^1].Length == 0) outl.RemoveAt(outl.Count - 1);
            return string.Join("\n", outl);
        }

        static int NettoyerObjet(Object o)
        {
            if (o == null) return 0;
            var so = new SerializedObject(o);
            var it = so.GetIterator(); int n = 0;
            while (it.Next(true))
                if (it.propertyType == SerializedPropertyType.String && Contient(it.stringValue)) { it.stringValue = Nettoyer(it.stringValue); n++; }
            if (n > 0) so.ApplyModifiedPropertiesWithoutUndo();
            return n;
        }

        public static string Executer()
        {
            var rapport = new StringBuilder();
            // données propres à Sidi Bou / Sahara : celles des deux dossiers, plus les dépendances des deux scènes que la Médina n'utilise pas
            var medina = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project", "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.Contains("SidiBou") && !p.Contains("Sahara")).SelectMany(p => AssetDatabase.GetDependencies(p, true)).ToHashSet();
            var chemins = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/SidiBou", "Assets/Sahara" }).Select(AssetDatabase.GUIDToAssetPath).ToHashSet();
            foreach (var sc in Scenes)
                foreach (var d in AssetDatabase.GetDependencies(sc, true))
                    if (d.EndsWith(".asset") && !medina.Contains(d)) chemins.Add(d);
            int champsDonnees = 0, donnees = 0;
            foreach (var p in chemins)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p).Where(o => o is ScriptableObject))
                {
                    int k = NettoyerObjet(o);
                    if (k > 0) { champsDonnees += k; donnees++; EditorUtility.SetDirty(o); }
                }
            AssetDatabase.SaveAssets();
            rapport.AppendLine($"données : {champsDonnees} texte(s) dans {donnees} fichier(s)");

            foreach (var chemin in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(chemin);
                int textes3D = 0, ui = 0, champs = 0;
                var tous = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).Where(c => c != null).ToList();
                foreach (var c in tous)
                {
                    if (c is TextMesh tm && Contient(tm.text))
                    {
                        tm.text = Nettoyer(tm.text); textes3D++;
                        var nom = tm.gameObject.name;
                        if (tm.text.Trim().Length == 0 && nom.StartsWith("Vent_") && !nom.EndsWith("_Latin"))
                        {
                            // l'incrustation du vent (repère du puzzle) : le nom latin à la place
                            tm.text = nom.Substring(5).ToUpperInvariant();
                            var corm = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/UI/Fonts/CormorantGaramond-Italic.ttf");
                            if (corm != null) { tm.font = corm; tm.GetComponent<MeshRenderer>().sharedMaterial = corm.material; }
                            tm.fontSize = 70; tm.characterSize = 0.0034f;
                        }
                        else if (tm.text.Trim().Length == 0)
                        {
                            tm.gameObject.SetActive(false);
                            // planche du cloutier : le chiffre latin se recentre sur sa case
                            if (nom.StartsWith("Numero_") && nom.EndsWith("_Ar"))
                            {
                                var lat = tm.transform.parent != null ? tm.transform.parent.Find(nom.Substring(0, nom.Length - 3)) : null;
                                if (lat != null && Mathf.Abs(lat.localPosition.x - (tm.transform.localPosition.x - 0.065f)) < 0.01f)
                                { var lp = lat.localPosition; lp.x += 0.03f; lat.localPosition = lp; }
                            }
                        }
                        EditorUtility.SetDirty(tm); continue;
                    }
                    if (c is UnityEngine.UI.Text tx && Contient(tx.text))
                    {
                        tx.text = Nettoyer(tx.text); ui++;
                        if (tx.text.Trim().Length == 0) tx.gameObject.SetActive(false);
                        EditorUtility.SetDirty(tx); continue;
                    }
                    if (c is MonoBehaviour mb) { int k = NettoyerObjet(mb); if (k > 0) { champs += k; EditorUtility.SetDirty(mb); } }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                rapport.AppendLine($"{System.IO.Path.GetFileNameWithoutExtension(chemin)} : {textes3D} texte(s) 3D, {ui} texte(s) d'interface, {champs} champ(s) de composants");
            }
            return rapport.ToString();
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Matériaux URP de la rue de Sidi Bou Saïd (Assets/SidiBou/Materials/Rue). Ils utilisent les textures de
    /// Sidi Bou (TexturesSB) et, en lecture seule, quelques textures de la Médina (bois, calcaire, fer).
    /// Les matériaux de la Médina réutilisés tels quels (céramiques, feuillages, salissures) sont chargés sans être modifiés.
    /// Palette : chaux blanc cassé (jamais blanc pur), bleu de Sidi Bou profond pour les portes, bleu plus clair
    /// pour les volets et les grilles, pierre beige, bois d'olivier chaud, terre cuite.
    /// </summary>
    public static class MateriauxSB
    {
        public const string Dossier = "Assets/SidiBou/Materials/Rue";
        const string TexMedina = "Assets/_Project/Art/Textures/Generated";
        static readonly Dictionary<string, Material> Cache = new();
        public static void ViderCache() => Cache.Clear();
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static Texture2D Tex(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            return nom.StartsWith("T_SB_") ? TexturesSB.Charger(nom) : MedinaAssetUtil.Load(TexMedina, nom);
        }

        static Material Creer(string nom)
        {
            MedinaAssetUtil.EnsureFolder(Dossier);
            string chemin = $"{Dossier}/{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { m = new Material(Lit); AssetDatabase.CreateAsset(m, chemin); }
            else m.shader = Lit;
            return Cache[nom] = m;
        }

        /// <summary>Matériau opaque. repet = répétitions de la texture par mètre (les maillages ont des UV en mètres).</summary>
        public static Material Opaque(string nom, string albedo, Color teinte, float lisse, float metal = 0f, float repet = 1f, float normale = 1f, string carteNormale = "auto")
        {
            var m = Creer(nom);
            m.SetFloat("_Surface", 0); m.SetFloat("_AlphaClip", 0); m.SetOverrideTag("RenderType", "Opaque");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.Zero); m.SetInt("_ZWrite", 1);
            m.renderQueue = -1;
            m.SetTexture("_BaseMap", Tex(albedo)); m.SetColor("_BaseColor", teinte);
            m.SetTextureScale("_BaseMap", Vector2.one * repet);
            m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
            string nn = carteNormale == "auto" ? (albedo != null ? albedo + "_N" : null) : carteNormale;
            var n = Tex(nn);
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", normale); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetFloat("_EnvironmentReflections", 1); m.SetFloat("_SpecularHighlights", 1);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Pâte du bambalouni fraîchement frit : doré clair, voile d'huile léger (pas de vernis), texture de mie à bulles.</summary>
        public static Material Bambalouni()
        {
            if (Tex("T_SB_Bambalouni") == null) TexturesSB.Bambalouni();
            // pas de carte de normales : le maillage de l'anneau n'a pas de tangentes, le relief y faisait des traînées sombres
            // (aspect « brûlé ») ; la mie et les bulles sont dans l'albédo
            return Opaque("M_SB_Pate", "T_SB_Bambalouni", Hex("#f7d48e"), 0.32f, 0, 1f, 0f, null);
        }

        public static Material Emissif(string nom, Color baseC, Color emission, float intensite)
        {
            var m = Opaque(nom, null, baseC, 0.6f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission * intensite);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Transparent(string nom, Color teinte, float lisse)
        {
            var m = Creer(nom);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_AlphaClip", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", teinte); m.SetFloat("_Smoothness", lisse);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Couleurs de référence (relevées sur des photographies du village, adaptées à l'éclairage du jeu).</summary>
        public static class Palette
        {
            public static readonly Color BleuPorte = Hex("#1d5c9f");    // bleu profond des grandes portes
            public static readonly Color BleuVolet = Hex("#2d77b7");    // bleu plus clair des volets et moucharabiehs
            public static readonly Color BleuGrille = Hex("#2a6cab");   // fer forgé peint
            public static readonly Color VertPorte = Hex("#3d6b52");    // porte verte (plus rare, plus ancienne)
            public static readonly Color Chaux = Hex("#ffffff");        // la texture porte déjà le blanc cassé
            public static readonly Color ChauxChaude = Hex("#fbf4e8");
            public static readonly Color ChauxBleutee = Hex("#f0f3f8");
        }

        public static void ToutCreer()
        {
            // ---- chaux (tuile de 2 m)
            Opaque("M_SB_Chaux", "T_SB_Chaux", Palette.Chaux, 0.1f, 0, 0.5f, 0.9f);
            Opaque("M_SB_ChauxChaude", "T_SB_Chaux", Palette.ChauxChaude, 0.1f, 0, 0.5f, 0.9f);
            Opaque("M_SB_ChauxBleutee", "T_SB_Chaux", Palette.ChauxBleutee, 0.1f, 0, 0.5f, 0.9f);
            Opaque("M_SB_ChauxSoubassement", "T_SB_Chaux", Hex("#e2ddd2"), 0.12f, 0, 0.5f, 1.1f);   // bas de mur plus exposé, plus gris
            Opaque("M_SB_ChauxInterieur", "T_SB_Chaux", Hex("#e9dcc6"), 0.06f, 0, 0.5f, 0.7f);
            Opaque("M_SB_Tableau", "T_SB_Chaux", Hex("#ece8df"), 0.08f, 0, 0.5f, 0.9f);           // tableaux des baies (ombrés)
            // ---- sols
            Opaque("M_SB_Paves", "T_SB_Paves", Color.white, 0.22f, 0, 0.5f, 1.2f);
            Opaque("M_SB_PierreMarche", "T_SB_PierreMarche", Color.white, 0.2f, 0, 1f, 1f);
            Opaque("M_SB_PierreTaille", "T_SB_PierreMarche", Hex("#e6dcc8"), 0.18f, 0, 1.4f, 0.9f);  // encadrements, appuis
            Opaque("M_SB_PierreGrise", "T_Limestone", Hex("#b3ada2"), 0.2f, 0, 1f, 1f);                // kadhal gris
            Opaque("M_SB_Marbre", "T_Marble", Hex("#f2efe8"), 0.65f, 0, 1f, 0.3f);                     // colonnettes
            Opaque("M_SB_GaletsSombres", "T_Cobble", Hex("#8e8a84"), 0.25f, 0, 2.2f, 1.1f);           // rosace de galets
            Opaque("M_SB_GaletsClairs", "T_Cobble", Hex("#e8e0cf"), 0.25f, 0, 2.2f, 1.1f);
            Opaque("M_SB_Tomettes", "T_SB_Tomettes", Color.white, 0.25f, 0, 1f / 0.6f, 1f);
            // ---- bois peint et bois nu
            Opaque("M_SB_BleuPorte", "T_SB_PlanchesPeintes", Palette.BleuPorte, 0.34f, 0, 1f, 1f);
            Opaque("M_SB_BleuVolet", "T_SB_PlanchesPeintes", Palette.BleuVolet, 0.32f, 0, 1.5f, 0.8f);
            Opaque("M_SB_VertPorte", "T_SB_PlanchesPeintes", Palette.VertPorte, 0.3f, 0, 1f, 1f);
            Opaque("M_SB_BoisBlanc", null, Hex("#eeebe4"), 0.35f);        // cages, étagères peintes
            Opaque("M_SB_BoisNaturel", "T_WoodAged", Hex("#c9b49a"), 0.25f, 0, 1f, 1f);
            Opaque("M_SB_BoisSombre", "T_Wood", Hex("#7d6550"), 0.25f, 0, 1f, 1f);
            Opaque("M_SB_BoisOlivier", "T_Wood", Hex("#d9a874"), 0.55f, 0, 3f, 0.6f);                  // bois d'olivier huilé
            Opaque("M_SB_BoisOlivierFonce", "T_Wood", Hex("#a8784c"), 0.5f, 0, 3f, 0.6f);
            // ---- métaux
            Opaque("M_SB_FerNoir", null, Hex("#141312"), 0.42f, 0.55f);                                  // clous des portes
            Opaque("M_SB_FerBleu", null, Palette.BleuGrille, 0.38f, 0.25f);                              // grilles peintes
            Opaque("M_SB_FerBlanc", null, Hex("#eceae4"), 0.4f, 0.2f);                                   // fil des cages
            Opaque("M_SB_Laiton", "T_Hammered", Hex("#c49a4f"), 0.7f, 1f, 1f, 0.4f);
            Opaque("M_SB_FerNu", null, Hex("#b4b8bc"), 0.6f, 0.75f);                       // fil de fer avant peinture
            // ---- oiseaux de cage et habitants
            Opaque("M_SB_PlumeJaune", "T_Grain", Hex("#f0c632"), 0.25f, 0, 8f, 0.3f);
            Opaque("M_SB_PlumeBrune", "T_Grain", Hex("#a3825e"), 0.25f, 0, 8f, 0.3f);
            Opaque("M_SB_PlumeRouge", null, Hex("#b8262a"), 0.3f);
            Opaque("M_SB_PlumeAile", "T_Grain", Hex("#2b2622"), 0.3f, 0, 8f, 0.3f);
            Opaque("M_SB_Bec", null, Hex("#e2c9a3"), 0.4f);
            Opaque("M_SB_Robe_Artisan", "T_Grain", Hex("#5e6f85"), 0.12f, 0, 3f, 0.4f);     // jebba de laine bleu-gris
            Opaque("M_SB_Tablier", "T_Grain", Hex("#6e4a2f"), 0.3f, 0, 3f, 0.5f);           // tablier de cuir
            Opaque("M_SB_Robe_Voisin", "T_Grain", Hex("#8b7a62"), 0.1f, 0, 3f, 0.5f);       // burnous de laine écrue
            // ---- divers
            Opaque("M_SB_Fond", "T_SB_Chaux", Hex("#3a312a"), 0.05f, 0, 0.5f, 0.4f);                     // intérieur sombre derrière les baies
            Transparent("M_SB_Vitre", new Color(0.12f, 0.16f, 0.2f, 0.82f), 0.95f);
            Emissif("M_SB_VerreLanterne", Hex("#efe2c4"), Hex("#ffc27a"), 0.5f);   // verre de lanterne, à peine allumé de jour
            Opaque("M_SB_Enseigne_Ceramique", "T_SB_Enseigne_Ceramique", Color.white, 0.25f, 0, 1f, 1f, null);
            Opaque("M_SB_Enseigne_Cages", "T_SB_Enseigne_Cages", Color.white, 0.25f, 0, 1f, 1f, null);
            Opaque("M_SB_Coussin", "T_SB_PlanchesPeintes", Hex("#b84d3a"), 0.05f, 0, 4f, 0.3f);
            Opaque("M_SB_Natte", "T_ReedMat", Hex("#d8bd86"), 0.1f, 0, 1.5f, 0.8f, null);
            // ---- étape 3 : le café et le panorama
            Opaque("M_SB_Etain", "T_Hammered", Hex("#c7cacd"), 0.78f, 0.9f, 3f, 0.25f);                 // théières et sucriers d'étain
            Transparent("M_SB_Verre", new Color(0.92f, 0.95f, 0.93f, 0.28f), 0.97f);
            Transparent("M_SB_The", new Color(0.55f, 0.27f, 0.08f, 0.82f), 0.9f);                       // thé ambré
            Opaque("M_SB_Menthe", "T_Grain", Hex("#3c8a3d"), 0.35f, 0, 6f, 0.3f);
            Opaque("M_SB_Pignon", null, Hex("#eadbb4"), 0.35f);
            Opaque("M_SB_Patisserie", "T_Grain", Hex("#c47f3a"), 0.55f, 0, 6f, 0.6f);                   // makroudh au miel
            Opaque("M_SB_PeintVert", "T_Grain", Hex("#2f6b48"), 0.38f, 0, 3f, 0.2f);
            Opaque("M_SB_PeintRouge", "T_Grain", Hex("#9c2b22"), 0.38f, 0, 3f, 0.2f);
            Emissif("M_SB_Braise", Hex("#3a1206"), Hex("#ff5a14"), 2.2f);
            Opaque("M_SB_Dallage", "T_Flagstone", Hex("#ded2bd"), 0.24f, 0, 1f / 1.3f, 1.3f);            // grandes dalles de la terrasse
            Opaque("M_SB_Sable", "T_Grain", Hex("#dccaa3"), 0.15f, 0, 2f, 0.6f);
            Opaque("M_SB_Rocher", "T_Limestone", Hex("#8c7a64"), 0.15f, 0, 0.25f, 1.2f);
            Transparent("M_SB_Ecume", new Color(0.97f, 0.98f, 0.97f, 0.55f), 0.6f);
            Transparent("M_SB_HautFond", new Color(0.25f, 0.62f, 0.66f, 0.3f), 0.96f);
            Transparent("M_SB_HautFondClair", new Color(0.45f, 0.82f, 0.78f, 0.35f), 0.96f);                // eaux turquoise près de la côte
            Opaque("M_SB_PinVert", "T_Grain", Hex("#47603a"), 0.08f, 0, 1f, 0.8f);
            Opaque("M_SB_Palme", "T_Grain", Hex("#5c7a36"), 0.12f, 0, 1f, 0.6f);
            Opaque("M_SB_FeuillageOlivier", "T_Grain", Hex("#8a9670"), 0.1f, 0, 1f, 0.8f);
            Opaque("M_SB_Tronc", "T_WoodAged", Hex("#6e5a46"), 0.1f, 0, 1f, 1f);
            Opaque("M_SB_GoelandBlanc", null, Hex("#f2f1ec"), 0.3f);
            Opaque("M_SB_GoelandGris", null, Hex("#9aa1a7"), 0.3f);
            Opaque("M_SB_Robe_Cafetier", "T_Grain", Hex("#ebe5d6"), 0.12f, 0, 3f, 0.4f);   // jebba blanche du cafetier
            Opaque("M_SB_Robe_Pecheur", "T_Grain", Hex("#3c4e63"), 0.12f, 0, 3f, 0.5f);    // vareuse de pêcheur
            Opaque("M_SB_Robe_Causeur1", "T_Grain", Hex("#7b6a50"), 0.1f, 0, 3f, 0.5f);
            Opaque("M_SB_Robe_Causeur2", "T_Grain", Hex("#54684f"), 0.1f, 0, 3f, 0.5f);
            Opaque("M_SB_Robe_Visiteur", "T_Grain", Hex("#6a5a76"), 0.1f, 0, 3f, 0.5f);
            Opaque("M_SB_Enseigne_Cafe", "T_SB_Enseigne_Cafe", Color.white, 0.25f, 0, 1f, 1f, null);
            // ---- marchands de rue : bambalouni et mechmoum
            Bambalouni();                                                                                // pâte frite (teinte de cuisson par bloc de propriétés)
            Opaque("M_SB_PateCrue", "T_Grain", Hex("#eadbb5"), 0.3f, 0, 10f, 0.5f);                 // pâte levée dans la jatte
            Opaque("M_SB_Argent", null, Hex("#c9c4b8"), 0.7f, 1f);
            Opaque("M_SB_Sucre", "T_Grain", Hex("#f7f4ec"), 0.62f, 0, 14f, 1.2f);
            Transparent("M_SB_Huile", new Color(0.62f, 0.41f, 0.09f, 0.48f), 0.98f);
            Opaque("M_SB_FerPoele", "T_Hammered", Hex("#2b2826"), 0.42f, 0.75f, 2f, 0.6f);          // grande poêle de fer noirci
            Opaque("M_SB_Farine", "T_Grain", Hex("#efe9dc"), 0.08f, 0, 6f, 0.4f);
            Opaque("M_SB_ToileSac", "T_ReedMat", Hex("#b8a37f"), 0.1f, 0, 3f, 0.7f, null);         // sac de semoule en toile
            Opaque("M_SB_PapierBleu", "T_Grain", Hex("#2c4f86"), 0.25f, 0, 4f, 0.3f);               // papier bleu du pain de sucre
            Opaque("M_SB_Jasmin", "T_Grain", Hex("#fbfaf3"), 0.32f, 0, 12f, 0.3f);                  // fleurs ouvertes
            Opaque("M_SB_BoutonJasmin", "T_Grain", Hex("#f2e4df"), 0.35f, 0, 12f, 0.3f);            // boutons encore fermés, rosés
            Opaque("M_SB_TigeAlfa", "T_Grain", Hex("#9a9561"), 0.2f, 0, 8f, 0.4f);                   // tiges d'alfa séchées
            Opaque("M_SB_Fil", null, Hex("#9b2a26"), 0.3f);                                          // fil qui serre le bouquet
            Opaque("M_SB_Robe_Friturier", "T_Grain", Hex("#d8cfbd"), 0.12f, 0, 3f, 0.4f);           // chemise de coton écru
            Opaque("M_SB_Tablier_Blanc", "T_Grain", Hex("#efe9dc"), 0.15f, 0, 3f, 0.4f);
            Opaque("M_SB_Robe_Jasmin", "T_Grain", Hex("#6a5c4a"), 0.1f, 0, 3f, 0.5f);              // jebba brune du vendeur de jasmin
            Opaque("M_SB_Robe_Jasmin2", "T_Grain", Hex("#4e5d6b"), 0.1f, 0, 3f, 0.5f);
            Opaque("M_SB_Robe_Client", "T_Grain", Hex("#84553c"), 0.1f, 0, 3f, 0.5f);
            // ---- lointain : la mer et la côte du golfe
            var mer = Opaque("M_SB_Mer", "T_SB_Houle", Hex("#1d6189"), 0.94f, 0, 1f / 8f, 0.7f);
            Opaque("M_SB_CoteLointaine", null, Hex("#8d9aa6"), 0.05f);
            Opaque("M_SB_ToitsLointains", "T_SB_Chaux", Hex("#f2efe9"), 0.08f, 0, 0.25f, 0.4f);
            Opaque("M_SB_VerdureLointaine", "T_Limestone", Hex("#7f7f55"), 0.05f, 0, 0.12f, 1.4f);   // garrigue : terre, pierre et broussailles
            AssetDatabase.SaveAssets();
        }

        public static Material Get(string nom)
        {
            if (Cache.TryGetValue(nom, out var m) && m != null) return m;
            if (nom.StartsWith("M_SB_")) m = AssetDatabase.LoadAssetAtPath<Material>($"{Dossier}/{nom}.mat");
            else
            {
                // matériaux de la Médina et de la Zitouna, réutilisés en lecture seule
                m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Materials/Medina/{nom}.mat")
                    ?? AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Art/Materials/Zitouna/{nom}.mat");
            }
            if (m == null) Debug.LogError($"[SidiBou] Matériau introuvable : {nom}");
            return Cache[nom] = m;
        }
    }
}

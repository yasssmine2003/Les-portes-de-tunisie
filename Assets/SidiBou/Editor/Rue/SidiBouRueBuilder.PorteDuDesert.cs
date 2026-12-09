using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PortesDeTunisie.EditorTools;
using Unity.Cinemachine;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// La porte du désert : le portail de la crique (même objet, même géométrie) devient une porte de voyage (TravelDoor)
    /// fermée par la barre et le cadenas tant que le voyageur n'a pas la clé du désert, remise par le défi des quatre poinçons
    /// (le dernier défi de Sidi Bou Saïd). Ouverte, elle mène à la scène du Sahara (point d'arrivée « sahara.arrivee »).
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        public const string CleDuDesertPath = "Assets/SidiBou/Resources/Items/ITEM_CleDuDesert.asset";
        public const string SceneSahara = "Sahara_GrandErg_Douz";
        public const string ArriveeSahara = "sahara.arrivee";
        public const string PorteSaharaFranchie = "porte.sahara.franchie";

        static T Composant<T>(GameObject g) where T : Component { var c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }

        public static KeyItemData CleDuDesert()
        {
            var item = AssetDatabase.LoadAssetAtPath<KeyItemData>(CleDuDesertPath);
            if (item == null) { item = ScriptableObject.CreateInstance<KeyItemData>(); AssetDatabase.CreateAsset(item, CleDuDesertPath); }
            var cleSB = AssetDatabase.LoadAssetAtPath<KeyItemData>(CleSidiBouBuilder.ItemPath);
            item.id = "item.cle.desert";
            item.nameFr = "La clé du désert";
            item.nameAr = "";
            item.category = "Clé";
            item.description = "Une clé de fer forgé, longue comme la main, cachée derrière le volet de la planche du cloutier. Elle ouvre le cadenas de la porte de la crique, au bout de la terrasse : le chemin du Sud.";
            item.historyNote = "Fiction du jeu. Les serrures à clé de fer des portes tunisiennes, en revanche, sont bien réelles : clés longues, pannes découpées, forgées par les ferronniers des souks.";
            item.obtainedMessage = "Derrière le volet, une clé de fer : la clé du désert. Elle ouvre la porte de la crique, au bout de la terrasse.";
            if (cleSB != null) { item.illustration = cleSB.illustration; item.prefab = cleSB.prefab; }
            EditorUtility.SetDirty(item);
            return item;
        }

        /// <summary>Pose la porte de voyage sur l'objet d'interaction de la porte de la crique (remplace la porte scellée).</summary>
        public static TravelDoor ConfigurerPorteDuDesert(GameObject go, Transform portail, DiscoveryData decouverte, Transform cams = null)
        {
            foreach (var sd in go.GetComponents<SealedDoor>()) Object.DestroyImmediate(sd);
            var door = Composant<TravelDoor>(go.gameObject);
            Vector3 W(float x, float y, float z) => portail.TransformPoint(new Vector3(x, y, z));
            var dehors = portail.TransformDirection(Vector3.forward);   // de la terrasse vers l'escalier de la falaise
            door.doorName = "La porte du désert";
            door.destinationScene = SceneSahara;
            door.arrivalId = ArriveeSahara;
            door.crossedFlag = PorteSaharaFranchie;
            door.phraseFr = "Au bout de l'escalier, le chemin du Sud : le sable commence.";
            door.phraseAr = "";
            door.discovery = decouverte;
            door.requiredKey = CleDuDesert();
            door.alwaysOpen = false;
            door.promptLocked = "Examiner la porte de la crique";
            door.promptWithKey = "Ouvrir la porte avec la clé du désert";
            door.lockedKeyMessage = "La barre de fer ne bouge pas, le cadenas tient bon. Il faut une clé particulière pour l'ouvrir : la clé du désert.";
            door.medallions = new System.Collections.Generic.List<TravelDoor.Medallion>();
            door.medallionRenderers = new Renderer[0];
            door.range = 2.0f; door.maxFacingAngle = 75f;
            var invite = go.transform.Find("Invite"); if (invite != null) door.promptAnchor = invite;

            // le vantail (pivot au gond) : il s'ouvre vers l'escalier, côté opposé à la terrasse
            var leaf = portail.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Contains("vantail") || t.name.StartsWith("Vantail"));
            if (leaf != null && leaf.parent != null && leaf.parent.name == "Gond_Vantail") leaf = leaf.parent;
            else if (leaf != null)
            {
                // le vantail a son pivot au milieu : on l'accroche à un gond posé sur son bord gauche
                var rv = leaf.GetComponentInChildren<Renderer>();
                if (rv != null && Vector3.ProjectOnPlane(rv.bounds.center - leaf.position, Vector3.up).magnitude < 0.2f)
                {
                    var droite = portail.TransformDirection(Vector3.right);
                    float demi = Mathf.Abs(Vector3.Dot(rv.bounds.extents, new Vector3(Mathf.Abs(droite.x), Mathf.Abs(droite.y), Mathf.Abs(droite.z))));
                    var gond = new GameObject("Gond_Vantail").transform;
                    gond.SetParent(leaf.parent, false);
                    gond.SetPositionAndRotation(new Vector3(rv.bounds.center.x, leaf.position.y, rv.bounds.center.z) - droite * demi, leaf.rotation);
                    leaf.SetParent(gond, true);
                    leaf = gond;
                }
            }
            door.leafLeft = leaf; door.leafRight = null;
            // un vantail qui pivote ne peut pas être fusionné au décor (batching statique) : il resterait figé en jeu
            if (leaf != null) foreach (var t in leaf.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            door.openAngle = 92f;
            if (leaf != null)
            {
                var r = leaf.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    var c = leaf.InverseTransformPoint(r.bounds.center); c.y = 0;
                    var apres = leaf.parent.TransformPoint(leaf.localPosition + leaf.localRotation * (Quaternion.Euler(0, -door.openAngle, 0) * c));
                    if (Vector3.Dot(apres - leaf.position, dehors) < 0) door.openAngle = -92f;
                }
            }
            var barre = portail.Find("Barre_Cadenas");
            door.removeOnOpen = barre != null ? new[] { barre.gameObject } : new GameObject[0];
            if (barre != null) GameObjectUtility.SetStaticEditorFlags(barre.gameObject, 0);   // elle tombe à l'ouverture

            // la serrure : l'entrée de clé du cadenas (face au voyageur), axe +Z vers l'intérieur du cadenas
            var kh = portail.Find("SerrureCadenas") ?? new GameObject("SerrureCadenas").transform;
            kh.SetParent(barre != null ? barre : portail, false);
            kh.SetPositionAndRotation(W(0.04f, 0.99f, 0.12f), Quaternion.LookRotation(dehors));
            door.keyhole = kh;
            // réparation : le défi des poinçons rend la clé si la réussite est plus ancienne que la récompense
            door.keyFromChallenge = AssetDatabase.FindAssets("t:ChallengeData").Select(g => AssetDatabase.LoadAssetAtPath<ChallengeData>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(c => c != null && c.id == "sidibou.clous");

            // les plans de la cinématique (mêmes cadrages que Bab el Bhar, rapportés à cette porte)
            if (cams == null) cams = Object.FindAnyObjectByType<CameraDirector>()?.transform.parent ?? go.transform;
            var cote = Vector3.Cross(Vector3.up, dehors).normalized;
            foreach (var n in new[] { "PorteDesert_TroisQuarts", "PorteDesert_Seuil", "PorteDesert_Serrure" }) { var o = cams.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
            door.camWide = MedinaGameplayInstaller.CloseUp(cams, "PorteDesert_TroisQuarts", W(-1.85f, 1.55f, -3.4f), W(0.25f, 1.6f, 0.4f), 50f);
            door.camThreshold = MedinaGameplayInstaller.CloseUp(cams, "PorteDesert_Seuil", W(0.45f, 1.8f, -2.6f), W(-0.1f, 1.2f, 3.2f), 46f);
            var k = kh.position;
            door.camKey = MedinaGameplayInstaller.CloseUp(cams, "PorteDesert_Serrure", k + cote * 0.5f - dehors * 0.22f + Vector3.up * 0.24f, k - dehors * 0.03f, 40f);

            // la lumière du dehors : le soleil du Sud qui entre par la porte ouverte
            var lum = portail.Find("Lumiere_Desert") ?? new GameObject("Lumiere_Desert").transform;
            lum.SetParent(portail, false); lum.SetPositionAndRotation(W(0f, 1.6f, 1.2f), Quaternion.LookRotation(-dehors));
            var l = Composant<Light>(lum.gameObject);
            l.type = LightType.Spot; l.spotAngle = 95f; l.range = 9f; l.color = new Color(1f, 0.78f, 0.52f); l.intensity = 0f; l.enabled = false; l.shadows = LightShadows.None;
            door.seaLight = l; door.seaLightIntensity = 9f;

            Transform Point(string nom, Vector3 p)
            {
                var t = go.transform.Find(nom) ?? new GameObject(nom).transform;
                t.SetParent(go.transform, false); t.SetPositionAndRotation(p, Quaternion.LookRotation(dehors));
                return t;
            }
            // un peu à gauche du cadenas : la main droite du voyageur arrive à la serrure (même placement que Bab el Bhar)
            door.standPoint = Point("PointDePoussee", W(-0.26f, 0f, -0.42f));
            door.crossPoint = Point("AuDelaDuSeuil", W(0f, 0f, 1.1f));

            var src = Composant<AudioSource>(go.gameObject);
            src.playOnAwake = false; src.spatialBlend = 0.8f; src.minDistance = 2f; src.maxDistance = 20f; src.rolloffMode = AudioRolloffMode.Linear;
            door.source = src;
            AudioPortes.Ensure();
            door.latch = AudioPortes.Load("DOOR_Loquet"); door.creak = AudioPortes.Load("DOOR_Grincement"); door.thud = AudioPortes.Load("DOOR_Choc");
            door.rattle = AudioPortes.Load("DOOR_Cliquetis"); door.swell = AudioPortes.Load("DOOR_Souffle"); door.chime = AudioPortes.Load("DOOR_Tintement");
            door.keyTurn = AudioPortes.Load("CLE_Serrure");
            EditorUtility.SetDirty(door);
            return door;
        }

        /// <summary>
        /// Sur la scène déjà construite (sans la reconstruire) : la porte de la crique devient la porte du désert,
        /// la planche du cloutier remet la clé du désert. Commande « portedesert ».
        /// </summary>
        public static string InstallerPorteDuDesert()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
            var go = all.FirstOrDefault(t => t.name == "PorteSuivante_DeLaCrique");
            var portail = all.FirstOrDefault(t => t.name == "Portail_DeLaCrique");
            if (go == null || portail == null) return "ÉCHEC : porte de la crique introuvable";
            var ancienne = go.GetComponent<SealedDoor>();
            var decouverte = ancienne != null ? ancienne.discovery : go.GetComponent<TravelDoor>()?.discovery;
            var cams = all.FirstOrDefault(t => t.name == "CM_Defi_Planche")?.parent;
            var door = ConfigurerPorteDuDesert(go.gameObject, portail, decouverte, cams);
            var retour = DeuxSens(portail, door, door.camWide.transform.parent);
            var cle = door.requiredKey;
            var planches = Object.FindObjectsByType<NailBoardChallenge>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var p in planches) { p.reward = cle; EditorUtility.SetDirty(p); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"porte du désert : TravelDoor sur {go.name} (vantail {door.leafLeft?.name}, angle {door.openAngle:0}, barre {(door.removeOnOpen.Length > 0 ? "oui" : "non")}), vers {SceneSahara}/{ArriveeSahara} ; clé {cle.id} remise par {planches.Length} planche(s) ; {retour}";
        }
    }
}

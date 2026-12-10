using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie
{
    /// <summary>
    /// Habille le voyageur selon le chapitre de la scène où il se trouve (Médina, Sidi Bou Saïd, Sahara).
    ///
    /// Posé sur le modèle réaliste (« Modele », celui qui porte l'Animator). Chaque scène a son propre voyageur : la tenue
    /// est choisie dans Awake, avant la première image — donc juste à l'arrivée par une porte, au retour dans un chapitre
    /// précédent, après une cinématique ou au chargement d'une sauvegarde (qui recharge la scène), sans jamais montrer la
    /// tenue du chapitre précédent. Si le voyageur survit à un changement de scène, la tenue suit la nouvelle scène active.
    ///
    /// Le corps, le visage, le squelette, l'Animator et les animations ne changent pas : seules les pièces de vêtement sont
    /// échangées. Les pièces d'une tenue sont créées une seule fois puis simplement affichées ou masquées (aucun doublon).
    /// </summary>
    [DisallowMultipleComponent]
    public class TravellerOutfit : MonoBehaviour
    {
        public TravellerOutfitLibrary library;

        [Tooltip("Force une tenue (tests) ; sinon la tenue suit le chapitre de la scène.")]
        public bool overrideOutfit;
        public TravellerOutfitId overrideId = TravellerOutfitId.SidiBou;

        public TravellerOutfitId Current { get; private set; } = TravellerOutfitId.SidiBou;

        // pièces d'origine (tenue de Sidi Bou, corps compris) ; yeux, sourcils, cils et dents restent toujours affichés
        readonly List<Renderer> _original = new();
        readonly Dictionary<TravellerOutfitId, GameObject> _built = new();
        Dictionary<string, Transform> _bones;
        bool _cached, _applied;

        static readonly string[] SharedParts = { "high-poly", "low-poly", "eyebrow", "eyelash", "teeth", "tongue" };

        void Awake()
        {
            ApplyForScene(gameObject.scene.name);
        }

        void OnEnable() => SceneManager.activeSceneChanged += OnActiveSceneChanged;
        void OnDisable() => SceneManager.activeSceneChanged -= OnActiveSceneChanged;

        void OnActiveSceneChanged(Scene from, Scene to)
        {
            // seul un voyageur conservé d'une scène à l'autre (DontDestroyOnLoad) change de chapitre ainsi
            if (gameObject.scene.name == "DontDestroyOnLoad") ApplyForScene(to.name);
        }

        /// <summary>Tenue du chapitre de la scène donnée.</summary>
        public void ApplyForScene(string sceneName)
        {
            var id = overrideOutfit ? overrideId : library != null ? library.ForScene(sceneName) : TravellerOutfitId.SidiBou;
            Apply(id);
        }

        /// <summary>Équipe une tenue (sans effet si elle est déjà portée).</summary>
        public void Apply(TravellerOutfitId id)
        {
            CacheOriginal();
            if (_applied && id == Current) return;
            var outfit = id == TravellerOutfitId.SidiBou || library == null ? null : library.Get(id);
            if (id != TravellerOutfitId.SidiBou && (outfit == null || outfit.parts == null || outfit.parts.Length == 0))
            {
                Debug.LogWarning($"[TravellerOutfit] Tenue {id} absente de la bibliothèque : tenue d'origine conservée.");
                id = TravellerOutfitId.SidiBou; outfit = null;
            }
            GameObject set = outfit != null ? GetOrBuild(outfit) : null;
            bool original = set == null;
            foreach (var r in _original) if (r) r.enabled = original;
            foreach (var kv in _built) if (kv.Value) kv.Value.SetActive(kv.Value == set);
            Current = id;
            _applied = true;
        }

        void CacheOriginal()
        {
            if (_cached) return;
            _cached = true;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool inOutfit = false;
                for (var t = r.transform; t != null && t != transform; t = t.parent)
                    if (t.name.StartsWith("Tenue_")) { inOutfit = true; break; }
                if (inOutfit) continue;
                string n = r.name.ToLowerInvariant();
                bool shared = false;
                foreach (var s in SharedParts) if (n.Contains(s)) { shared = true; break; }
                if (!shared) _original.Add(r);
            }
            _bones = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (!_bones.ContainsKey(t.name)) _bones.Add(t.name, t);
        }

        GameObject GetOrBuild(TravellerOutfitLibrary.Outfit outfit)
        {
            if (_built.TryGetValue(outfit.id, out var existing) && existing) return existing;
            // une tenue laissée par une version précédente (préfab, scène) est réutilisée, pas dupliquée
            var root = transform.Find("Tenue_" + outfit.id)?.gameObject;
            if (root == null)
            {
                root = new GameObject("Tenue_" + outfit.id);
                root.transform.SetParent(transform, false);
                foreach (var p in outfit.parts)
                {
                    if (p == null || p.mesh == null) continue;
                    var go = new GameObject(p.name);
                    go.transform.SetParent(root.transform, false);
                    var smr = go.AddComponent<SkinnedMeshRenderer>();
                    var bones = new Transform[p.bones.Length];
                    for (int i = 0; i < bones.Length; i++)
                        if (!_bones.TryGetValue(p.bones[i], out bones[i]))
                        {
                            Debug.LogWarning($"[TravellerOutfit] Os « {p.bones[i]} » introuvable pour {p.name}");
                            bones[i] = transform;
                        }
                    smr.bones = bones;
                    smr.rootBone = !string.IsNullOrEmpty(p.rootBone) && _bones.TryGetValue(p.rootBone, out var rb) ? rb : transform;
                    smr.sharedMesh = p.mesh;
                    smr.sharedMaterials = p.materials;
                    smr.localBounds = p.localBounds;
                    smr.updateWhenOffscreen = false;
                    smr.skinnedMotionVectors = true;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            _built[outfit.id] = root;
            return root;
        }
    }
}

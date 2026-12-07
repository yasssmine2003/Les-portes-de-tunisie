using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// « Regarder la boutique » : le voyageur s'accoude au comptoir et promène son regard dans la boutique
    /// (la poêle, le plateau, la jatte, les étagères, les pains de sucre…) pendant que le marchand continue son travail.
    /// Déplacement (clavier / stick) ou souris : tourner le regard, dans des limites ; molette ou Maj : s'approcher un peu.
    /// Interagir ou Annuler : se redresser.
    /// </summary>
    public class RegarderAutour : Interactable
    {
        [Tooltip("Caméra du regard (prioritaire pendant l'observation) ; son orientation de départ est le centre du regard.")]
        public CinemachineCamera regard;
        [Tooltip("Où le voyageur se tient pendant qu'il regarde (il s'y tourne vers la boutique).")] public Transform poste;
        public float lacetMax = 65f, tangageHaut = 22f, tangageBas = 45f;
        [Tooltip("Degrés par seconde au clavier / stick.")] public float vitesse = 70f;
        public float sensibiliteSouris = 0.12f;
        [Tooltip("Champ de vision normal / rapproché.")] public float champ = 58f, champProche = 36f;
        public string aide = "Promène ton regard dans la boutique (déplacement ou souris). Interagir pour te redresser.";

        /// <summary>Entrée simulée (tests automatiques) : remplace le clavier tant qu'elle n'est pas nulle.</summary>
        [System.NonSerialized] public Vector2 entreeTest;
        public bool Actif { get; private set; }

        Quaternion _base;
        float _lacet, _tangage, _zoom;
        float _ouvertA;
        PlayerMotor _motor;
        readonly System.Collections.Generic.List<Renderer> _caches = new();

        void Awake() { if (regard != null) _base = regard.transform.rotation; }

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !Actif && regard != null;

        public override void Interact(PlayerInteractor interactor)
        {
            if (Actif || regard == null) return;
            Actif = true; _ouvertA = Time.unscaledTime;
            _lacet = 0; _tangage = 0; _zoom = 0;
            regard.transform.rotation = _base;
            regard.Lens.FieldOfView = champ;
            GameState.Lock();
            _motor = interactor != null ? interactor.Motor : FindAnyObjectByType<PlayerMotor>();
            if (_motor != null) _motor.FaceTowards(transform.position + _base * Vector3.forward * 3f);
            // vue subjective : le voyageur s'efface le temps de regarder (sa tête ne bouche pas la vue)
            _caches.Clear();
            if (_motor != null) foreach (var r in _motor.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; _caches.Add(r); }
            if (CameraDirector.Instance != null) CameraDirector.Instance.PushOverride(regard);
            if (DialogueView.Instance != null && !string.IsNullOrEmpty(aide)) DialogueView.Instance.Say("", aide, 5f);
        }

        void Update()
        {
            if (!Actif) return;
            var input = InputReader.Instance;
            Vector2 m = entreeTest != Vector2.zero ? entreeTest : input != null ? input.Move : Vector2.zero;
            float dt = Time.unscaledDeltaTime;
            _lacet += m.x * vitesse * dt;
            _tangage += m.y * vitesse * 0.7f * dt;
            if (Mouse.current != null && entreeTest == Vector2.zero)
            {
                Vector2 d = Mouse.current.delta.ReadValue();
                _lacet += d.x * sensibiliteSouris; _tangage += d.y * sensibiliteSouris;
                float molette = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(molette) > 0.01f) _zoom = Mathf.Clamp01(_zoom + Mathf.Sign(molette) * 0.25f);
            }
            if (input != null && input.Sprint) _zoom = Mathf.MoveTowards(_zoom, 1f, dt * 2f);
            _lacet = Mathf.Clamp(_lacet, -lacetMax, lacetMax);
            _tangage = Mathf.Clamp(_tangage, -tangageBas, tangageHaut);
            var cible = Quaternion.Euler(0, _lacet, 0) * _base * Quaternion.Euler(-_tangage, 0, 0);
            float k = 1f - Mathf.Exp(-10f * dt);
            regard.transform.rotation = Quaternion.Slerp(regard.transform.rotation, cible, k);
            regard.Lens.FieldOfView = Mathf.Lerp(regard.Lens.FieldOfView, Mathf.Lerp(champ, champProche, _zoom), k);

            // se redresser (une courte attente évite que la touche qui a ouvert le regard le referme aussitôt)
            if (input != null && Time.unscaledTime - _ouvertA > 0.3f && (input.InteractPressed || input.CancelPressed)) Fermer();
        }

        /// <summary>Oriente le regard directement (tests) : lacet / tangage en degrés.</summary>
        public void Viser(float lacet, float tangage) { _lacet = lacet; _tangage = tangage; }

        public void Fermer()
        {
            if (!Actif) return;
            Actif = false;
            if (CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(regard);
            foreach (var r in _caches) if (r != null) r.enabled = true;
            _caches.Clear();
            GameState.Unlock();
        }

        protected override void OnDisable()
        {
            if (Actif) Fermer();
            base.OnDisable();
        }
    }
}

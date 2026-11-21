using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Passage avec fondu entre deux points d'une même scène, pour les trajets trop longs pour être joués en entier
    /// (l'escalier de la falaise de Sidi Bou Saïd : environ 80 m de dénivelé jusqu'à la crique).
    /// S'utilise avec le système d'interaction existant (invite « [E] Descendre vers la crique »).
    /// Pendant le fondu, le jeu est verrouillé (GameState.Lock), le personnage est déplacé, puis la caméra se pose.
    /// </summary>
    public class PassageFondu : Interactable
    {
        [Tooltip("Point d'arrivée (position et orientation du personnage).")]
        public Transform destination;
        [Tooltip("Couleur du voile (le même parchemin clair que les autres transitions du jeu).")]
        public Color voile = new Color(0.93f, 0.87f, 0.74f, 1f);
        public float dureeFonduEntrant = 0.45f, dureeFonduSortant = 0.6f;

        public static bool EnCours { get; private set; }
        /// <summary>Nombre de passages effectués depuis le lancement (utile aux tests automatiques).</summary>
        public static int Compteur { get; private set; }

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && destination != null && !EnCours;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            var joueur = interactor != null ? interactor.transform : FindAnyObjectByType<PlayerMotor>()?.transform;
            if (joueur != null) StartCoroutine(Traverser(joueur));
        }

        /// <summary>Lance le passage pour ce personnage (sans passer par l'invite : tests, scripts).</summary>
        public void Traverser(Component joueur) { if (!EnCours && destination != null) StartCoroutine(Traverser(joueur.transform)); }

        IEnumerator Traverser(Transform joueur)
        {
            EnCours = true;
            GameState.Lock();
            var (canvas, image) = CreerVoile();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / dureeFonduEntrant) { image.color = new Color(voile.r, voile.g, voile.b, t); yield return null; }
            image.color = voile;

            // déplacement : le CharacterController doit être coupé pendant la téléportation
            var cc = joueur.GetComponent<CharacterController>();
            var motor = joueur.GetComponent<PlayerMotor>();
            if (motor != null) motor.enabled = false;
            if (cc != null) cc.enabled = false;
            joueur.SetPositionAndRotation(destination.position + Vector3.up * 0.05f, destination.rotation);
            if (cc != null) cc.enabled = true;
            if (motor != null) motor.enabled = true;
            yield return null; yield return null;
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) yield return null; // la caméra fixe de la zone d'arrivée se pose

            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / dureeFonduSortant) { image.color = new Color(voile.r, voile.g, voile.b, t); yield return null; }
            Destroy(canvas);
            GameState.Unlock();
            Compteur++;
            EnCours = false;
        }

        static (GameObject, Image) CreerVoile()
        {
            var go = new GameObject("~VoilePassage");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 900;
            var img = new GameObject("Voile").AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.color = Color.clear; img.raycastTarget = false;
            return (go, img);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (EnCours) { EnCours = false; GameState.Unlock(); }
        }
    }
}

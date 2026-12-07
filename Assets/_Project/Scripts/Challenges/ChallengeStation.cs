using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Point d'entrée d'un défi dans le monde : l'artisan (ou le lieu) auquel on parle avec [E].
    /// Déroulé : plan rapproché → dialogue d'introduction → mécanique (ChallengeRunner) → récompense → dialogue de fin.
    /// Défi verrouillé : l'artisan renvoie gentiment vers le Bey. Défi réussi : on peut le rejouer pour améliorer ses étoiles.
    /// </summary>
    public class ChallengeStation : Interactable
    {
        static readonly List<ChallengeStation> _stations = new();
        public static IReadOnlyList<ChallengeStation> Stations => _stations;

        public ChallengeRunner runner;
        [Tooltip("Personnage à regarder pendant le dialogue (facultatif).")]
        public Transform host;
        [Tooltip("Où se place le joueur pendant le défi (pour qu'il ne masque pas le plan rapproché). Facultatif.")]
        public Transform standPoint;
        [Tooltip("Où le chat s'assoit quand il conduit le joueur à ce défi.")]
        public Transform catSpot;
        [TextArea(1, 3)] public string lockedLine = "Marhba bik ! Tu cherches du travail ? Va d'abord saluer le Bey, à l'entrée de la rue : c'est lui qui t'envoie, non ?";
        [TextArea(1, 3)] public string replayLine = "Tu reviens ? Yaatik saha ! Allez, montre-moi encore une fois.";
        [TextArea(1, 3)] public string abortLine = "Pas de souci, reviens quand tu veux. La laine ne s'envole pas.";

        [Tooltip("Faux : une fois réussi, le défi ne se relance plus (l'objet reste dans son état final).")]
        public bool replayable = true;

        bool _busy;
        public ChallengeData Data => runner != null ? runner.data : null;

        protected override void OnEnable() { base.OnEnable(); _stations.Add(this); }
        protected override void OnDisable()
        {
            if (_busy) { GameState.Unlock(); _busy = false; }
            _stations.Remove(this);
            base.OnDisable();
        }

        public static ChallengeStation For(ChallengeData c) => _stations.Find(s => s.Data == c);

        public override string PromptText
        {
            get
            {
                var cm = ChallengeManager.Instance;
                if (cm == null || Data == null) return promptText;
                return cm.State(Data) == ChallengeState.Completed ? $"Rejouer  ·  {cm.Stars(Data)}/3 étoiles" : promptText;
            }
        }

        public override bool CanInteract(PlayerInteractor interactor) =>
            base.CanInteract(interactor) && !_busy && runner != null && ChallengeManager.Instance != null && ChallengeManager.Instance.Active == null
            && (replayable || ChallengeManager.Instance.State(Data) != ChallengeState.Completed);

        public override void Interact(PlayerInteractor interactor)
        {
            if (!_busy) StartCoroutine(Sequence(interactor));
        }

        IEnumerator Sequence(PlayerInteractor interactor)
        {
            _busy = true;
            GameState.Lock();
            var cm = ChallengeManager.Instance;
            var data = Data;
            if (interactor != null && standPoint != null) yield return Glide(interactor.transform, standPoint.position);
            if (interactor != null && interactor.Motor != null) interactor.Motor.FaceTowards(host != null ? host.position : PromptPosition);
            var cam = runner.closeUp;
            if (cam != null && CameraDirector.Instance != null) CameraDirector.Instance.PushOverride(cam);
            yield return Wait(cam != null ? 0.9f : 0.2f);

            var state = cm.State(data);
            if (state == ChallengeState.Locked)
            {
                yield return Talk(new List<DialogueLine> { new(data.hostName, lockedLine) });
                End(cam); yield break;
            }

            yield return Talk(state == ChallengeState.Completed ? new List<DialogueLine> { new(data.hostName, replayLine) } : data.intro);

            if (!cm.Begin(data)) { End(cam); yield break; }
            bool? result = null;
            bool free = runner.PlayerMovesDuringChallenge;
            if (free)
            {
                // le joueur reprend la main (poursuite) : plan d'exploration et déplacements libres
                if (cam != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(cam);
                GameState.Unlock();
            }
            runner.Run(ok => result = ok);
            while (result == null) yield return null;
            if (free)
            {
                GameState.Lock();
                if (interactor != null && interactor.Motor != null && host != null) interactor.Motor.FaceTowards(host.position);
                if (cam != null && CameraDirector.Instance != null) CameraDirector.Instance.PushOverride(cam);
            }

            if (result.Value)
            {
                cm.Complete();
                yield return null;
                while (RewardFX.Instance != null && RewardFX.Instance.Busy) yield return null;
                yield return Talk(data.outro);
            }
            else
            {
                cm.Abort();
                yield return Talk(new List<DialogueLine> { new(data.hostName, abortLine) });
            }
            End(cam);
        }

        /// <summary>Le joueur glisse en douceur jusqu'à sa place (le contrôleur est coupé le temps du déplacement).</summary>
        static IEnumerator Glide(Transform player, Vector3 to)
        {
            var cc = player.GetComponent<CharacterController>();
            var motor = player.GetComponent<PlayerMotor>();
            if (motor != null) motor.enabled = false; // le moteur n'appelle pas Move sur un contrôleur coupé
            if (cc != null) cc.enabled = false;
            Vector3 from = player.position; to.y = from.y;
            float d = Vector3.Distance(from, to);
            if (d > 0.05f)
            {
                var face = Quaternion.LookRotation(new Vector3(to.x - from.x, 0, to.z - from.z));
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / Mathf.Clamp(d / 1.6f, 0.2f, 0.9f))
                {
                    player.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                    player.rotation = Quaternion.RotateTowards(player.rotation, face, 720f * Time.unscaledDeltaTime);
                    yield return null;
                }
                player.position = to;
            }
            if (cc != null) cc.enabled = true;
            if (motor != null) motor.enabled = true;
        }

        IEnumerator Talk(List<DialogueLine> lines)
        {
            if (lines == null || lines.Count == 0 || DialogueView.Instance == null) yield break;
            bool done = false;
            DialogueView.Instance.Play(lines, () => done = true, false);
            while (!done) yield return null;
        }

        void End(Unity.Cinemachine.CinemachineCamera cam)
        {
            if (cam != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(cam);
            StartCoroutine(Release());
        }

        IEnumerator Release()
        {
            yield return Wait(0.35f); // la touche qui ferme le dialogue ne relance pas l'interaction
            GameState.Unlock();
            _busy = false;
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _stations.Clear();
    }
}

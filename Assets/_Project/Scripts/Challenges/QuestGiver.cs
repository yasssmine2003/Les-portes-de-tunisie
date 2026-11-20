using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Le Bey, donneur de quêtes. Au premier échange, il confie les défis de la médina (drapeau « bey.intro ») et
    /// présente Qattous, le chat. Ensuite, il commente la progression et oriente vers le prochain défi.
    /// Il salue le voyageur de lui-même la première fois qu'il s'approche.
    /// </summary>
    public class QuestGiver : Interactable
    {
        public const string IntroFlag = "bey.intro";
        public string speakerName = "Le Bey";
        public Transform lookTarget;
        public List<DialogueLine> introLines = new();
        [Tooltip("Répliques quand tous les fragments de la médina sont réunis.")]
        public List<DialogueLine> allDoneLines = new();
        [Tooltip("Distance à laquelle il salue spontanément (une fois).")]
        public float greetDistance = 4.2f;
        public float turnSpeed = 140f;

        bool _busy, _greeted;
        Transform _player;
        Quaternion _rest;

        void Start()
        {
            _rest = transform.rotation;
            var m = FindAnyObjectByType<PlayerMotor>(); if (m != null) _player = m.transform;
            _greeted = SaveSystem.HasFlag(IntroFlag);
        }

        public override string PromptText => SaveSystem.HasFlag(IntroFlag) ? "Parler au Bey" : promptText;
        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !_busy && (ChallengeManager.Instance == null || ChallengeManager.Instance.Active == null);

        void Update()
        {
            if (_player == null) return;
            Vector3 d = _player.position - transform.position; d.y = 0;
            // il tourne doucement la tête (tout le corps) vers le voyageur quand il est proche
            var want = d.magnitude < 6f && d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : _rest;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            if (!_greeted && d.magnitude < greetDistance && !GameState.GameplayLocked && DialogueView.Instance != null)
            {
                _greeted = true;
                DialogueView.Instance.Say(speakerName, "Marhba bik, ya wlidi ! Approche, approche… [E]", 4f);
            }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!_busy) StartCoroutine(Talk(interactor));
        }

        IEnumerator Talk(PlayerInteractor interactor)
        {
            _busy = true;
            if (interactor != null && interactor.Motor != null) interactor.Motor.FaceTowards(transform.position);
            var lines = Lines();
            bool done = false;
            if (DialogueView.Instance != null) DialogueView.Instance.Play(lines, () => done = true);
            else done = true;
            while (!done) yield return null;
            var cm = ChallengeManager.Instance;
            if (!SaveSystem.HasFlag(IntroFlag))
            {
                if (cm != null) cm.SetFlag(IntroFlag);
                else SaveSystem.AddUnique(SaveSystem.Data.flags, IntroFlag);
                var toast = FindAnyObjectByType<ToastView>();
                if (toast != null) toast.Enqueue("NOUVEAUX DÉFIS  ·  [J] CARNET  ·  [H] QATTOUS", "Les défis de la médina");
            }
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) yield return null;
            _busy = false;
        }

        List<DialogueLine> Lines()
        {
            var cm = ChallengeManager.Instance;
            if (!SaveSystem.HasFlag(IntroFlag)) return introLines;
            if (cm != null && cm.AllFragmentsCollected && allDoneLines.Count > 0) return allDoneLines;

            var l = new List<DialogueLine>();
            int done = cm != null ? cm.CompletedCount : 0, total = cm != null ? cm.challenges.Count : 0;
            var next = cm != null ? cm.NextAvailable : null;
            if (done == 0) l.Add(new DialogueLine(speakerName, "Chbik ? Tu hésites ? Les artisans du souk t'attendent."));
            else l.Add(new DialogueLine(speakerName, $"Yaatik saha ! {done} défi{(done > 1 ? "s" : "")} sur {total} : la médina commence à te reconnaître."));
            if (next != null) l.Add(new DialogueLine(speakerName, $"Va voir {next.hostName} ({next.location}) : « {next.titleFr} ». Il compte sur toi."));
            else if (cm != null && cm.challenges.Any(c => cm.State(c) == ChallengeState.Locked))
                l.Add(new DialogueLine(speakerName, "Quand tu auras aidé les artisans du souk, Slah, mon messager, te conduira plus loin. Il attend ici, devant la maison d'en face."));
            l.Add(new DialogueLine(speakerName, "Et si tu te perds, suis Qattous. [H]"));
            return l;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Défi 4, ruelles : « Le messager du Bey ». Le messager part vers une maison cachée, au fond d'une impasse, et
    /// il ne faut pas le perdre de vue. Il laisse tomber des pétales de jasmin de son mechmoum.
    /// S'il disparaît trop longtemps (hors de vue ou trop loin), il file jusqu'à la maison et ses pétales restent au sol :
    /// on retrouve sa trace (pétales, porte entrouverte). Jamais bloquant : le défi réussit en atteignant la porte.
    /// Le joueur se déplace librement (la station lui rend la main pendant la poursuite).
    /// </summary>
    public class MessengerChallenge : ChallengeRunner
    {
        public override bool PlayerMovesDuringChallenge => true;

        [Tooltip("Le messager (déplacé le long du trajet).")]
        public Transform messenger;
        [Tooltip("Poste du messager (départ de chaque tentative).")]
        public Transform home;
        public PlayerProceduralAnimator messengerAnimator;
        [Tooltip("Points du trajet, dans l'ordre ; le dernier est devant la porte entrouverte.")]
        public List<Transform> route = new();
        [Tooltip("Point d'arrivée du joueur (la porte entrouverte).")]
        public Transform destination;
        public float arriveRadius = 1.8f;
        public GameObject petalPrefab;
        public float walkSpeed = 2.5f, fleeSpeed = 4.2f;
        [Tooltip("Distance au-delà de laquelle le messager attend le joueur (s'il le voit encore).")]
        public float waitDistance = 9f;
        [Tooltip("Hors de vue pendant ce temps (s) : perdu.")]
        public float loseAfter = 3.0f;
        public float maxSightDistance = 24f;
        public string messengerName = "Slah";

        Transform _player;
        int _next;
        float _unseen, _sinceLastPetal, _speed;
        bool _lost, _arrived, _done;
        int _losses;
        Vector3 _startPos; Quaternion _startRot;
        readonly List<(GameObject go, float t)> _petals = new();

        protected override void OnBegin()
        {
            var m = FindAnyObjectByType<PlayerMotor>(); _player = m != null ? m.transform : null;
            _next = 0; _unseen = 0; _lost = false; _arrived = false; _done = false; _losses = 0; _speed = 0;
            if (home != null) messenger.SetPositionAndRotation(home.position, home.rotation);
            _startPos = messenger.position; _startRot = messenger.rotation;
            DialogueView.Instance?.Say(messengerName, "Yalla, suis-moi ! Et ne traîne pas : je ne t'attendrai pas longtemps.", 3.5f);
        }

        protected override void OnEnd()
        {
            foreach (var p in _petals) if (p.go != null) Destroy(p.go);
            _petals.Clear();
            if (messengerAnimator != null) messengerAnimator.externalSpeed = 0f;
            if (!_done) { messenger.SetPositionAndRotation(_startPos, _startRot); } // abandon : il revient à son poste
        }

        bool Sees()
        {
            if (_player == null) return false;
            Vector3 a = _player.position + Vector3.up * 1.5f, b = messenger.position + Vector3.up * 1.5f;
            if ((b - a).magnitude > maxSightDistance) return false;
            foreach (var h in Physics.RaycastAll(a, (b - a).normalized, (b - a).magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(messenger) && !h.transform.IsChildOf(_player)) return false;
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsRunning || messenger == null || _player == null) return;
            float dt = Time.deltaTime;
            float dist = Vector3.Distance(Flat(_player.position), Flat(messenger.position));
            bool sees = Sees();

            // ---- perdu de vue ?
            if (!_arrived && !_lost)
            {
                _unseen = sees ? 0f : _unseen + dt;
                if (_unseen > loseAfter)
                {
                    _lost = true; _losses++;
                    DialogueView.Instance?.Say("", "Vous l'avez perdu de vue… Cherchez sa trace : il sème des pétales de jasmin.", 4.5f);
                    ReportFailure();
                }
            }
            else if (_lost && sees && !_arrived && dist < 12f)
            {
                _lost = false; _unseen = 0f; // retrouvé en chemin
                DialogueView.Instance?.Say(messengerName, "Ah, te revoilà ! Allez, on y va.", 2.5f);
            }

            // ---- déplacement du messager
            float want = 0f;
            if (_next < route.Count)
            {
                if (_lost) want = fleeSpeed;
                else if (dist > waitDistance) want = 0f;          // il attend en se retournant
                else want = dist < 3.5f ? walkSpeed * 1.15f : walkSpeed;
            }
            _speed = Mathf.MoveTowards(_speed, want, 5f * dt);
            if (_next < route.Count && _speed > 0.01f)
            {
                Vector3 to = route[_next].position; to.y = messenger.position.y;
                Vector3 d = to - messenger.position;
                float step = _speed * dt;
                if (d.magnitude <= step) { messenger.position = to; _next++; }
                else messenger.position += d.normalized * step;
                if (d.sqrMagnitude > 1e-4f) messenger.rotation = Quaternion.RotateTowards(messenger.rotation, Quaternion.LookRotation(d), 400f * dt);
                // pétales tous les ~1,3 m
                _sinceLastPetal += step;
                if (_sinceLastPetal > 1.3f && petalPrefab != null)
                {
                    _sinceLastPetal = 0f;
                    var p = Instantiate(petalPrefab, messenger.position + messenger.right * Random.Range(-0.25f, 0.25f) + Vector3.up * 0.012f, Quaternion.Euler(0, Random.Range(0, 360f), 0));
                    _petals.Add((p, Time.time));
                }
            }
            else
            {
                // à l'arrêt : il se tourne vers le joueur (sauf arrivé, où il regarde la porte)
                Vector3 look = _player.position - messenger.position; look.y = 0;
                if (look.sqrMagnitude > 0.01f && !_arrived)
                    messenger.rotation = Quaternion.RotateTowards(messenger.rotation, Quaternion.LookRotation(look), 220f * dt);
            }
            if (messengerAnimator != null) messengerAnimator.externalSpeed = _speed;
            if (_next >= route.Count && !_arrived)
            {
                _arrived = true;
                if (_lost) DialogueView.Instance?.Say("", "Une porte grince quelque part dans l'impasse…", 3f);
            }

            // ---- pétales : ils fanent lentement, sauf si le joueur a perdu la trace (ils restent pour le guider)
            for (int i = _petals.Count - 1; i >= 0; i--)
            {
                var (go, t) = _petals[i];
                if (go == null) { _petals.RemoveAt(i); continue; }
                if (!_lost && Time.time - t > 40f) { Destroy(go); _petals.RemoveAt(i); }
            }

            // ---- arrivée du joueur à la porte
            if (destination != null && Vector3.Distance(Flat(_player.position), Flat(destination.position)) < arriveRadius && _arrived)
            {
                _done = true;
                Succeed();
            }
        }

        public int Losses => _losses;
        public bool Lost => _lost;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}

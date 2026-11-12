using System;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Finds the best interactable near the player (distance + facing), exposes it as the current
    /// focus (the UI shows a contextual prompt for it) and triggers it when Interact is pressed.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public static event Action<Interactable> FocusChanged;

        public PlayerMotor Motor { get; private set; }
        public Interactable Focus { get; private set; }

        void Awake() => Motor = GetComponent<PlayerMotor>();

        void Update()
        {
            Interactable best = null;
            if (!GameState.GameplayLocked)
            {
                float bestScore = float.MaxValue;
                Vector3 pos = transform.position, fwd = transform.forward;
                foreach (var it in Interactable.All)
                {
                    if (it == null || !it.CanInteract(this)) continue;
                    Vector3 d = it.InteractionPosition - pos; d.y = 0;
                    float dist = d.magnitude;
                    if (dist > it.range) continue;
                    float angle = dist < 0.6f ? 0f : Vector3.Angle(fwd, d);
                    if (angle > it.maxFacingAngle) continue;
                    float score = dist + angle * 0.01f;
                    if (score < bestScore) { bestScore = score; best = it; }
                }
            }
            if (best != Focus) { Focus = best; FocusChanged?.Invoke(Focus); }

            var input = InputReader.Instance;
            if (Focus != null && input != null && input.InteractPressed && !GameState.GameplayLocked)
                Focus.Interact(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => FocusChanged = null;
    }
}

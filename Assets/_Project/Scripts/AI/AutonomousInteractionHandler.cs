using System.Collections;
using UnityEngine;

namespace PortesDeTunisie.AI
{
    /// <summary>
    /// Uses the existing interaction system the way a player does: waits until the PlayerInteractor focuses the target
    /// (its own range and facing rules), presses the Interact action through the InputReader, waits for the discovery card,
    /// reads it for a time proportional to its text, then presses Interact again to close it.
    /// Nothing is bypassed: if the system refuses (out of range, wrong facing), the interaction fails and is reported.
    /// </summary>
    public class AutonomousInteractionHandler : MonoBehaviour
    {
        [Tooltip("Reading time = base + characters / speed, clamped.")]
        public float readBaseSeconds = 3.5f, readCharsPerSecond = 70f, readMinSeconds = 5f, readMaxSeconds = 12f;
        [Tooltip("Max time to get the interaction prompt (focus) once in front of the object.")]
        public float focusTimeout = 4f;

        public struct Result { public bool focused, opened, isNew; public string note; }

        public string Status { get; private set; } = "";

        /// <summary>Runs the interaction. <paramref name="nudge"/> moves the character a few centimetres when the focus is not obtained.</summary>
        public IEnumerator Run(PlayerInteractor interactor, Interactable target, System.Action<Vector3, float> nudge, System.Action<Result> done)
        {
            var r = new Result();
            var input = InputReader.Instance;
            if (interactor == null || target == null || input == null) { r.note = "interactor, target or input missing"; done(r); yield break; }

            // 1. obtain the focus (the prompt appears on screen)
            float t = 0;
            Status = $"S'approche : {target.PromptText}";
            while (interactor.Focus != target && t < focusTimeout)
            {
                Vector3 to = target.InteractionPosition - interactor.transform.position; to.y = 0;
                float dist = to.magnitude;
                if (interactor.Focus != null && interactor.Focus != target)
                {
                    r.note = $"another interactable has the focus ({interactor.Focus.name})";
                }
                // facing first, then a small step closer when still out of range
                interactor.Motor.FaceTowards(target.PromptPosition, 220f);
                while (interactor.Motor.IsTurning && t < focusTimeout) { t += Time.deltaTime; yield return null; }
                if (interactor.Focus == target) break;
                if (dist > target.range * 0.8f) nudge(to.normalized, 0.6f);
                yield return new WaitForSeconds(0.35f); t += 0.35f;
            }
            nudge(Vector3.zero, 0f);
            r.focused = interactor.Focus == target;
            if (!r.focused) { r.note = $"no interaction prompt after {focusTimeout:0}s ({r.note}; distance {HDist(interactor.transform.position, target.InteractionPosition):0.00} m, range {target.range})"; done(r); yield break; }

            // 2. a beat with the prompt visible, then press Interact
            Status = $"[E] {target.PromptText}";
            yield return new WaitForSeconds(0.9f);
            bool knewIt = target is DiscoveryInteractable di0 && DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Has(di0.discovery);
            input.PressVirtual(InputReader.VirtualButton.Interact);

            // 3. the card must open (DiscoveryInteractable waits for its close-up camera first)
            t = 0;
            while ((InscriptionView.Instance == null || !InscriptionView.Instance.IsOpen) && t < 5f) { t += Time.deltaTime; yield return null; }
            r.opened = InscriptionView.Instance != null && InscriptionView.Instance.IsOpen;
            if (!r.opened) { r.note = "Interact was pressed but no discovery card opened within 5 s"; done(r); yield break; }
            r.isNew = !knewIt;

            // 4. read
            int chars = 0;
            if (target is DiscoveryInteractable di && di.discovery != null)
                chars = (di.discovery.narrative?.Length ?? 0) + (di.discovery.historicalNote?.Length ?? 0) + (di.discovery.inscription?.Length ?? 0);
            float read = Mathf.Clamp(readBaseSeconds + chars / readCharsPerSecond, readMinSeconds, readMaxSeconds);
            Status = "Lit la découverte";
            yield return new WaitForSecondsRealtime(read);

            // 5. close with the same action, wait until gameplay is unlocked (the camera returns to the zone shot)
            Status = "Referme le carnet";
            for (int attempt = 0; attempt < 3 && InscriptionView.Instance.IsOpen; attempt++)
            {
                input.PressVirtual(InputReader.VirtualButton.Interact);
                yield return new WaitForSecondsRealtime(0.8f);
            }
            t = 0;
            while (GameState.GameplayLocked && t < 4f) { t += Time.deltaTime; yield return null; }
            if (InscriptionView.Instance.IsOpen || GameState.GameplayLocked) r.note = "card did not close / gameplay still locked";
            yield return new WaitForSeconds(0.6f); // let the camera settle back on the exploration shot
            Status = "";
            done(r);
        }

        static float HDist(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }
}

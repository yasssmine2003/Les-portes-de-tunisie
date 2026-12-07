using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Lightweight procedural animation for the placeholder character (no rig needed):
    /// walking bob, arm swing, alternating feet under the jebba, robe sway and idle breathing.
    /// Will be replaced by an Animator when the final rigged character is imported.
    /// </summary>
    public class PlayerProceduralAnimator : MonoBehaviour
    {
        public PlayerMotor motor;
        [Tooltip("Vitesse imposée (m/s) pour un personnage non joueur sans PlayerMotor (messager…). Négatif = inutilisé.")]
        public float externalSpeed = -1f;
        public Transform body, robe, head, armLeft, armRight, footLeft, footRight;
        [Tooltip("Steps per metre walked.")] public float stepsPerMetre = 1.35f;
        public float armSwing = 28f, bobHeight = 0.025f;
        [Tooltip("Pose « pousser une porte » (0 = bras libres, 1 = deux mains tendues à hauteur d'épaule). Pilotée par les cinématiques.")]
        [Range(0, 1)] public float pushPose;
        [Tooltip("Main posée sur un heurtoir ou une poignée (0..1) : bras droit levé seul.")]
        [Range(0, 1)] public float reachPose;
        [Tooltip("Main droite portée à la bouche (goûter) (0..1).")]
        [Range(0, 1)] public float mouthPose;
        [Tooltip("Main droite portée derrière l'oreille droite (y glisser une fleur) (0..1).")]
        [Range(0, 1)] public float earPose;
        [Tooltip("Main droite guidée vers un point précis du monde (prendre, donner, porter à la bouche) : poids 0..1.")]
        [Range(0, 1)] public float handTargetWeight;
        [Tooltip("Point visé par le poignet droit quand handTargetWeight > 0.")] public Vector3 handTarget;
        [Tooltip("Doigts de la main droite refermés (tenir un petit objet) (0..1).")]
        [Range(0, 1)] public float gripPose;

        float _phase, _speedSmoothed;
        Vector3 _bodyRest, _footLRest, _footRRest;
        Quaternion _robeRest, _headRest, _armLRest, _armRRest;

        void Start()
        {
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (body) _bodyRest = body.localPosition;
            if (footLeft) _footLRest = footLeft.localPosition;
            if (footRight) _footRRest = footRight.localPosition;
            if (robe) _robeRest = robe.localRotation;
            if (head) _headRest = head.localRotation;
            if (armLeft) _armLRest = armLeft.localRotation;
            if (armRight) _armRRest = armRight.localRotation;
        }

        void LateUpdate()
        {
            float speed = motor != null ? motor.CurrentSpeed : Mathf.Max(0f, externalSpeed);
            _speedSmoothed = Mathf.Lerp(_speedSmoothed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
            float s01 = Mathf.Clamp01(_speedSmoothed / 3.4f);
            _phase += _speedSmoothed * stepsPerMetre * Mathf.PI * Time.deltaTime;
            float step = Mathf.Sin(_phase);
            float breathe = Mathf.Sin(Time.time * 1.7f);
            float moving = Mathf.Clamp01(_speedSmoothed / 0.5f);

            if (body) body.localPosition = _bodyRest + Vector3.up * (Mathf.Abs(Mathf.Cos(_phase)) * bobHeight * moving + breathe * 0.004f * (1 - moving));
            if (robe) robe.localRotation = _robeRest * Quaternion.Euler(-4f * s01, 0, step * 2.2f * moving);
            if (head) head.localRotation = _headRest * Quaternion.Euler(2f * s01 + breathe * 0.6f, step * 2f * moving, 0);
            float swing = armSwing * Mathf.Lerp(0.5f, 1.2f, s01) * moving;
            if (armLeft) armLeft.localRotation = _armLRest * Quaternion.Euler(step * swing, 0, 0);
            if (armRight) armRight.localRotation = _armRRest * Quaternion.Euler(-step * swing, 0, 0);
            // poses de cinématique : les bras se lèvent vers l'avant (rotation négative autour de X), légèrement rentrés
            float push = Mathf.SmoothStep(0, 1, pushPose), reach = Mathf.SmoothStep(0, 1, Mathf.Max(reachPose, pushPose));
            if (armLeft && push > 0.001f) armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, _armLRest * Quaternion.Euler(-78f, 0, -10f), push);
            if (armRight && reach > 0.001f) armRight.localRotation = Quaternion.Slerp(armRight.localRotation, _armRRest * Quaternion.Euler(-78f, 0, 10f), reach);
            if (body && push > 0.001f) body.localPosition += Vector3.forward * 0.035f * push;
            float mouth = Mathf.SmoothStep(0, 1, mouthPose), ear = Mathf.SmoothStep(0, 1, earPose);
            if (armRight && mouth > 0.001f) armRight.localRotation = Quaternion.Slerp(armRight.localRotation, _armRRest * Quaternion.Euler(-128f, 0, 32f), mouth);
            if (armRight && ear > 0.001f) armRight.localRotation = Quaternion.Slerp(armRight.localRotation, _armRRest * Quaternion.Euler(-150f, 0, -8f), ear);
            if (head && ear > 0.001f) head.localRotation = Quaternion.Slerp(head.localRotation, _headRest * Quaternion.Euler(0, 0, -10f), ear);
            float stride = 0.14f * moving;
            if (footLeft) footLeft.localPosition = _footLRest + new Vector3(0, Mathf.Max(0, Mathf.Cos(_phase)) * 0.03f * moving, -step * stride);
            if (footRight) footRight.localPosition = _footRRest + new Vector3(0, Mathf.Max(0, -Mathf.Cos(_phase)) * 0.03f * moving, step * stride);
        }
    }
}

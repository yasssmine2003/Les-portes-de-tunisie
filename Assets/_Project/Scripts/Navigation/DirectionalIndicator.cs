using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.Navigation
{
    /// <summary>
    /// Floating world-space arrow (engraved brass, soft glow) with an optional French label, guiding the Bey towards a
    /// <see cref="DestinationMarker"/>. Contextual: it appears only while the player stands in one of its activation areas
    /// (a decision point: a square, a crossroads), fades out as he nears the entrance, and retires for good once the
    /// destination is complete (entered, or its discovery already in the journal). Built by the navigation installer;
    /// the visuals are plain children so artists can restyle them.
    /// </summary>
    public class DirectionalIndicator : MonoBehaviour
    {
        public enum State { Hidden, Shown, Retired }

        [Header("Target")]
        public DestinationMarker destination;
        [Tooltip("World-space boxes where the indicator is relevant (decision points).")]
        public List<Bounds> activationAreas = new();

        [Header("Fading near the entrance")]
        [Tooltip("Below this distance to the entrance the arrow is fully hidden.")]
        public float hideDistance = 1.6f;
        [Tooltip("Distance over which it fades in again beyond hideDistance.")]
        public float fadeRange = 2.4f;
        public float fadeSpeed = 2.5f;

        [Header("Animation")]
        public float bobAmplitude = 0.05f;
        public float bobFrequency = 0.55f;
        [Tooltip("Small glide in the pointing direction, then back.")]
        public float nudgeDistance = 0.09f;
        public float pulseFrequency = 0.45f;

        [Header("Visual parts (children)")]
        public Transform arrow;
        public Renderer[] glowRenderers;
        public Transform label;
        public CanvasGroup labelGroup;

        public State Current { get; private set; } = State.Hidden;
        /// <summary>0 = invisible, 1 = fully visible.</summary>
        public float Visibility { get; private set; }
        public bool IsShown => Visibility > 0.5f;
        /// <summary>Horizontal pointing direction in world space.</summary>
        public Vector3 Direction => _dir.sqrMagnitude > 0.5f ? _dir : (arrow != null ? Vector3.ProjectOnPlane(arrow.forward, Vector3.up).normalized : transform.forward);

        static readonly List<DirectionalIndicator> _all = new();
        public static IReadOnlyList<DirectionalIndicator> All => _all;

        Transform _player;
        Vector3 _arrowRest, _dir;
        MaterialPropertyBlock _mpb;
        Color[] _baseColors, _emission;
        Renderer[] _renderers;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        void OnEnable() { if (!_all.Contains(this)) _all.Add(this); }
        void OnDisable() => _all.Remove(this);

        void Awake()
        {
            if (arrow != null)
            {
                _arrowRest = arrow.localPosition;
                _dir = Vector3.ProjectOnPlane(arrow.forward, Vector3.up).normalized;
            }
            var list = new List<Renderer>();
            if (arrow != null) list.AddRange(arrow.GetComponentsInChildren<Renderer>(true));
            if (glowRenderers != null) list.AddRange(glowRenderers);
            _renderers = list.ToArray();
            _baseColors = new Color[_renderers.Length]; _emission = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                var m = _renderers[i].sharedMaterial;
                _baseColors[i] = m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
                _emission[i] = m != null && m.HasProperty(Emission) ? m.GetColor(Emission) : Color.black;
            }
            _mpb = new MaterialPropertyBlock();
            Apply(0f, 0f);
        }

        bool InArea(Vector3 p)
        {
            foreach (var b in activationAreas) if (b.Contains(p)) return true;
            return false;
        }

        void Update()
        {
            if (_player == null) { var m = FindAnyObjectByType<PlayerMotor>(); if (m != null) _player = m.transform; }
            float target = 0f;
            if (destination != null && destination.IsComplete) Current = State.Retired;
            if (Current != State.Retired && _player != null)
            {
                var p = _player.position + Vector3.up * 0.9f;
                if (InArea(p))
                {
                    Vector3 d = destination != null ? destination.AimPoint - _player.position : Vector3.one * 99f; d.y = 0;
                    target = Mathf.Clamp01((d.magnitude - hideDistance) / Mathf.Max(0.01f, fadeRange));
                }
            }
            Visibility = Mathf.MoveTowards(Visibility, target, fadeSpeed * Time.deltaTime);
            if (Current != State.Retired) Current = Visibility > 0.01f ? State.Shown : State.Hidden;

            float t = Time.time;
            var cam = Camera.main;
            if (arrow != null)
            {
                float nudge = (Mathf.Sin(t * Mathf.PI * 2f * bobFrequency * 0.8f) * 0.5f + 0.5f) * nudgeDistance;
                arrow.localPosition = _arrowRest + Vector3.up * Mathf.Sin(t * Mathf.PI * 2f * bobFrequency) * bobAmplitude + _dir * nudge;
                // keep the pointing direction exact, but roll the arrow around it so its face turns towards the active camera
                // (high shots see it from above, low shots from the side): it reads in every fixed shot
                Vector3 up = Vector3.up;
                if (cam != null)
                {
                    Vector3 v = cam.transform.position - arrow.position;
                    v -= _dir * Vector3.Dot(v, _dir);
                    if (v.sqrMagnitude > 1e-4f) up = Vector3.Slerp(Vector3.up, v.normalized, 0.85f);
                }
                arrow.rotation = Quaternion.Slerp(arrow.rotation, Quaternion.LookRotation(_dir, up), 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
            float pulse = 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI * 2f * pulseFrequency);
            Apply(Visibility, pulse);

            // the label always faces the active camera (yaw only), so it reads in every fixed shot
            if (label != null && cam != null)
            {
                Vector3 f = label.position - cam.transform.position; f.y = 0;
                if (f.sqrMagnitude > 1e-4f) label.rotation = Quaternion.LookRotation(f);
            }
        }

        void Apply(float alpha, float pulse)
        {
            bool visible = alpha > 0.005f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i]; if (r == null) continue;
                r.enabled = visible;
                if (!visible) continue;
                r.GetPropertyBlock(_mpb);
                var c = _baseColors[i]; c.a *= alpha; _mpb.SetColor(BaseColor, c);
                _mpb.SetColor(Emission, _emission[i] * (alpha * pulse));
                r.SetPropertyBlock(_mpb);
            }
            if (labelGroup != null) { labelGroup.alpha = alpha; labelGroup.gameObject.SetActive(visible); }
        }

        /// <summary>Back to the initial state (tests replay routes).</summary>
        public void ResetProgress() { Current = State.Hidden; Visibility = 0f; }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.5f);
            foreach (var b in activationAreas) Gizmos.DrawWireCube(b.center, b.size);
            if (destination != null) { Gizmos.color = new Color(1f, 0.8f, 0.3f); Gizmos.DrawLine(transform.position, destination.AimPoint); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _all.Clear();
    }
}

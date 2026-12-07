using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Chooses which fixed cinematic camera films the player, from the CameraZones of the scene,
    /// by raising Cinemachine priorities (the CinemachineBrain performs the smooth blends).
    /// Interactions can push an "override" camera (close-ups) and pop it when they end.
    /// Raises <see cref="CameraChanged"/> so movement can keep a stable direction across cuts.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CameraDirector : MonoBehaviour
    {
        public static CameraDirector Instance { get; private set; }
        public static event Action CameraChanged;

        [Tooltip("Point the zone cameras look at (usually a child of the player at chest height).")]
        public Transform lookTarget;
        [Tooltip("Position tested against the zones (usually the player root).")]
        public Transform player;
        public int activePriority = 20, inactivePriority = 1, overridePriority = 50;

        readonly List<CameraZone> _zones = new();
        readonly List<CinemachineCamera> _overrides = new();
        public CameraZone CurrentZone { get; private set; }

        /// <summary>The camera that films the player now (latest override, else the current zone's camera) — its own
        /// final orientation, independent of the brain's blend. Movement input is read relative to it.</summary>
        public CinemachineCamera ActiveCamera =>
            _overrides.Count > 0 ? _overrides[_overrides.Count - 1] : (CurrentZone != null ? CurrentZone.zoneCamera : null);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _zones.AddRange(FindObjectsByType<CameraZone>());
            foreach (var z in _zones)
            {
                if (z.zoneCamera == null) { Debug.LogWarning($"[CameraDirector] Zone '{z.name}' has no camera.", z); continue; }
                z.zoneCamera.Priority = inactivePriority;
                if (z.trackPlayer && lookTarget != null) z.zoneCamera.LookAt = lookTarget;
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start() => Evaluate(true);
        void LateUpdate() => Evaluate(false);

        [Tooltip("Durée (s) pendant laquelle une autre zone doit l'emporter avant de couper : évite les allers-retours de caméra " +
                 "quand on marche le long de la frontière de deux zones qui se chevauchent.")]
        public float switchDelay = 0.3f;
        [Tooltip("Profondeur (m) à laquelle il faut entrer dans une zone qui chevauche la zone actuelle pour changer de caméra.")]
        public float switchMargin = 0.4f;
        CameraZone _candidate;
        float _candidateTime;

        void Evaluate(bool force)
        {
            if (player == null || _overrides.Count > 0) return;
            Vector3 p = player.position + Vector3.up * 0.9f;
            // hystérésis symétrique : on ne quitte la zone actuelle qu'à 40 cm au-delà de son bord (sinon un pas en arrière
            // à la frontière recoupait aussitôt vers l'ancienne caméra : deux coupes en 0,2 s mesurées au piétinement)
            bool inCurrent = CurrentZone != null && CurrentZone.Contains(p, force ? 0f : -switchMargin);
            CameraZone best = inCurrent ? CurrentZone : null;
            // encore dans la zone actuelle : une autre zone ne prend la main que si l'on y est entré franchement
            float margin = inCurrent && !force ? switchMargin : 0f;
            foreach (var z in _zones)
                if (z.zoneCamera != null && z != CurrentZone && z.Contains(p, margin) && (best == null || z.priority > best.priority)) best = z;
            if (best == null || (best == CurrentZone && !force)) { _candidate = null; return; }
            // tant que le joueur est encore dans la zone actuelle, la nouvelle zone doit s'imposer un moment
            if (!force && inCurrent)
            {
                if (best != _candidate) { _candidate = best; _candidateTime = 0f; return; }
                _candidateTime += Time.deltaTime;
                if (_candidateTime < switchDelay) return;
            }
            _candidate = null;
            if (CurrentZone != null && CurrentZone.zoneCamera != null) CurrentZone.zoneCamera.Priority = inactivePriority;
            CurrentZone = best;
            CurrentZone.zoneCamera.Priority = activePriority;
            CameraChanged?.Invoke();
        }

        /// <summary>Temporarily film with a specific camera (e.g. an inscription close-up).</summary>
        public void PushOverride(CinemachineCamera cam)
        {
            if (cam == null || _overrides.Contains(cam)) return;
            _overrides.Add(cam);
            cam.Priority = overridePriority + _overrides.Count;
            CameraChanged?.Invoke();
        }

        public void PopOverride(CinemachineCamera cam)
        {
            if (cam == null || !_overrides.Remove(cam)) return;
            cam.Priority = 0;
            CameraChanged?.Invoke();
            Evaluate(true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { CameraChanged = null; Instance = null; }
    }
}

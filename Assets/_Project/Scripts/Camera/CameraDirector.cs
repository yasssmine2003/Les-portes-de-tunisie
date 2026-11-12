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

        void Evaluate(bool force)
        {
            if (player == null || _overrides.Count > 0) return;
            Vector3 p = player.position + Vector3.up * 0.9f;
            CameraZone best = (CurrentZone != null && CurrentZone.Contains(p)) ? CurrentZone : null;
            foreach (var z in _zones)
                if (z.zoneCamera != null && z.Contains(p) && (best == null || z.priority > best.priority)) best = z;
            if (best == null || (best == CurrentZone && !force)) return;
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

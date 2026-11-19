using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.Navigation
{
    /// <summary>
    /// A volume of the level the Bey can pass through (box in local space, no physics trigger: tested against the
    /// player's position each frame, like CameraZone, so it never interferes with the NavMesh or the CharacterController).
    /// Records when it is first reached. Base class of <see cref="DestinationMarker"/> and <see cref="EntranceMarker"/>.
    /// </summary>
    public class NavigationCheckpoint : MonoBehaviour
    {
        static readonly List<NavigationCheckpoint> _all = new();
        public static IReadOnlyList<NavigationCheckpoint> All => _all;
        /// <summary>Raised the first time the player enters a checkpoint.</summary>
        public static event Action<NavigationCheckpoint> Reached;

        [Tooltip("Identifier used by indicators, tests and the exploration report, e.g. \"souk.entrance\".")]
        public string id = "checkpoint";
        [Tooltip("Size of the volume (local space, centred on the transform, base on the ground).")]
        public Vector3 size = new(2f, 2.5f, 2f);

        public bool HasBeenReached { get; private set; }
        public float ReachedTime { get; private set; } = -1f;

        protected static Transform Player;

        protected virtual void OnEnable() { if (!_all.Contains(this)) _all.Add(this); }
        protected virtual void OnDisable() => _all.Remove(this);

        public bool Contains(Vector3 worldPoint)
        {
            var local = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(local.x) <= size.x * 0.5f && local.y >= -0.3f && local.y <= size.y && Mathf.Abs(local.z) <= size.z * 0.5f;
        }

        /// <summary>World position of the volume's ground centre.</summary>
        public Vector3 Centre => transform.position;

        protected virtual void Update()
        {
            if (HasBeenReached) return;
            if (Player == null) { var m = FindAnyObjectByType<PlayerMotor>(); if (m == null) return; Player = m.transform; }
            if (Contains(Player.position + Vector3.up * 0.2f)) MarkReached();
        }

        public void MarkReached()
        {
            if (HasBeenReached) return;
            HasBeenReached = true; ReachedTime = Time.time;
            Reached?.Invoke(this);
        }

        /// <summary>Forgets the progress (tests replay routes from a fresh state).</summary>
        public virtual void ResetProgress() { HasBeenReached = false; ReachedTime = -1f; }

        public static NavigationCheckpoint Find(string id)
        {
            foreach (var c in _all) if (c != null && c.id == id) return c;
            return null;
        }

        protected virtual Color GizmoColor => new(0.3f, 0.9f, 0.5f, 0.9f);

        protected virtual void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * size.y * 0.5f, size);
            Gizmos.matrix = Matrix4x4.identity;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Reached = null; Player = null; _all.Clear(); }
    }
}

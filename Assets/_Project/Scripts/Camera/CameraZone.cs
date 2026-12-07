using Unity.Cinemachine;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// A volume of the level that is filmed by one fixed cinematic camera.
    /// Drop a CameraZone (box) anywhere, assign a CinemachineCamera, and the CameraDirector
    /// switches to it while the player is inside. Overlap zones slightly: the current zone is
    /// kept until the player leaves it, which prevents flickering cuts at boundaries.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CameraZone : MonoBehaviour
    {
        [Tooltip("Fixed camera used while the player is inside this zone.")]
        public CinemachineCamera zoneCamera;
        [Tooltip("When zones overlap, the highest priority wins.")]
        public int priority;
        [Tooltip("Let the camera pan to keep the player framed (position stays fixed).")]
        public bool trackPlayer = true;
        public Color gizmoColor = new Color(1f, 0.75f, 0.2f, 0.9f);

        BoxCollider _box;
        BoxCollider Box => _box != null ? _box : (_box = GetComponent<BoxCollider>());

        void Reset()
        {
            Box.isTrigger = true;
            gameObject.layer = 2; // Ignore Raycast
        }

        public bool Contains(Vector3 worldPoint) => Contains(worldPoint, 0f);

        /// <summary>Le point est-il dans la zone, à au moins <paramref name="margin"/> mètres des bords horizontaux ?</summary>
        public bool Contains(Vector3 worldPoint, float margin)
        {
            var b = Box;
            if (b == null) return false;
            Vector3 local = transform.InverseTransformPoint(worldPoint) - b.center;
            Vector3 h = b.size * 0.5f;
            Vector3 s = transform.lossyScale;
            float mx = margin / Mathf.Max(Mathf.Abs(s.x), 1e-4f), mz = margin / Mathf.Max(Mathf.Abs(s.z), 1e-4f);
            return Mathf.Abs(local.x) <= Mathf.Max(0.05f, h.x - mx) && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= Mathf.Max(0.05f, h.z - mz);
        }

        void OnDrawGizmos()
        {
            var b = Box;
            if (b == null) return;
            Gizmos.color = gizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(b.center, b.size);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.06f);
            Gizmos.DrawCube(b.center, b.size);
            Gizmos.matrix = Matrix4x4.identity;
            if (zoneCamera != null)
            {
                Gizmos.color = gizmoColor;
                Gizmos.DrawLine(transform.TransformPoint(b.center), zoneCamera.transform.position);
                Gizmos.DrawWireSphere(zoneCamera.transform.position, 0.25f);
            }
        }
    }
}

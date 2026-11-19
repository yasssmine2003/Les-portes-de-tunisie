using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.AI
{
    /// <summary>Ordered exploration route: the waypoints are the children of this object, in hierarchy order.</summary>
    public class ExplorationRoute : MonoBehaviour
    {
        public List<ExplorationWaypoint> Waypoints()
        {
            var list = new List<ExplorationWaypoint>();
            foreach (Transform c in transform)
                if (c.gameObject.activeInHierarchy && c.TryGetComponent(out ExplorationWaypoint w)) list.Add(w);
            return list;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.7f);
            ExplorationWaypoint prev = null;
            foreach (Transform c in transform)
            {
                if (!c.TryGetComponent(out ExplorationWaypoint w)) continue;
                if (prev != null) Gizmos.DrawLine(prev.transform.position + Vector3.up * 0.15f, w.transform.position + Vector3.up * 0.15f);
                prev = w;
            }
        }
    }
}

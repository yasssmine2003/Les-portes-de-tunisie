using UnityEngine;

namespace PortesDeTunisie.Navigation
{
    /// <summary>
    /// The threshold of an important entrance (gateway, monumental door). Its local +Z points inwards; <see cref="NavigationCheckpoint.size"/>.x is the
    /// clear width the level guarantees. <see cref="ClearanceReport"/> checks that no solid collider narrows it below the Bey's capsule
    /// (used by the accessibility tests, so a prop placed later in a doorway is caught).
    /// </summary>
    public class EntranceMarker : NavigationCheckpoint
    {
        [Tooltip("Player capsule radius plus a comfort margin on each side.")]
        public float requiredHalfWidth = 0.28f + 0.25f;

        /// <summary>Sweeps a capsule across the threshold, centre and ± offsets; returns a description and whether it is clear.</summary>
        public bool ClearanceReport(out string report, int layerMask = ~(1 << 2))
        {
            report = "";
            bool ok = true;
            float r = requiredHalfWidth;
            foreach (var off in new[] { 0f, -0.35f, 0.35f })
            {
                var a = transform.TransformPoint(new Vector3(off, 0.35f + r * 0.5f, -size.z * 0.5f));
                var b = a + Vector3.up * 1.0f;
                var dir = transform.forward;
                if (Physics.CapsuleCast(a, b, r * 0.5f, dir, out var hit, size.z, layerMask, QueryTriggerInteraction.Ignore))
                {
                    if (Mathf.Abs(off) < 0.01f) ok = false;
                    report += $"[offset {off:+0.00;-0.00}] blocked by '{hit.collider.name}' after {hit.distance:0.00} m; ";
                }
            }
            // the full width at shoulder height must be free
            var centre = transform.TransformPoint(new Vector3(0, 1.1f, 0));
            var half = new Vector3(r, 0.6f, size.z * 0.45f);
            var cols = Physics.OverlapBox(centre, half, transform.rotation, layerMask, QueryTriggerInteraction.Ignore);
            foreach (var c in cols) { ok = false; report += $"'{c.name}' inside the clear passage; "; }
            if (report.Length == 0) report = $"a {2 * r:0.00} m wide capsule (Bey radius 0.28 m + 0.25 m margin each side) passes freely through the whole threshold";
            report += $"; measured clear width {MeasureClearWidth(layerMask):0.00} m";
            return ok;
        }

        /// <summary>Narrowest free width across the threshold (rays to the left and right at knee, hip and shoulder height, front, middle and back).</summary>
        public float MeasureClearWidth(int layerMask = ~(1 << 2))
        {
            float best = float.MaxValue;
            foreach (var z in new[] { -0.45f, 0f, 0.45f })
                foreach (var y in new[] { 0.4f, 1.0f, 1.6f })
                {
                    var o = transform.TransformPoint(new Vector3(0, y, z * size.z));
                    float l = Physics.Raycast(o, -transform.right, out var a, 5f, layerMask, QueryTriggerInteraction.Ignore) ? a.distance : 5f;
                    float rr = Physics.Raycast(o, transform.right, out var b, 5f, layerMask, QueryTriggerInteraction.Ignore) ? b.distance : 5f;
                    best = Mathf.Min(best, l + rr);
                }
            return best;
        }

        protected override Color GizmoColor => new(0.4f, 0.7f, 1f, 0.9f);
    }
}

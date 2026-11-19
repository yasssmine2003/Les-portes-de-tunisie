using PortesDeTunisie.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static PortesDeTunisie.EditorTools.MedinaKit;
using static PortesDeTunisie.EditorTools.ZitounaLayout;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Milestone 6 - wayfinding towards the two major destinations of the quarter (installed by ZitounaGameplay, under
    /// Gameplay/Runtime/Navigation, so it is rebuilt with the gameplay layer):
    ///   - destination markers (the souk lane, the mosque's east gallery) and entrance markers (gateway, loggia bay, main door);
    ///   - two floating brass arrows with a French label, one per decision point:
    ///       the fountain square → "SOUK TRADITIONNEL" (into the gateway),
    ///       the lane mouth / forecourt → "GRANDE MOSQUÉE ZITOUNA" (up the steps to the main door).
    /// Every arrow aims at an entrance in direct, open line of sight from where it floats (checked by the accessibility test).
    /// </summary>
    public static class ZitounaNavigation
    {
        public const string GroupName = "Navigation";

        public static void Install(Transform runtime, DiscoveryData souks, DiscoveryData mosque)
        {
            var g = Group(GroupName, runtime).transform;
            float py = PlatformY;

            // ---- checkpoints and entrances (quarter-local coordinates, rotated with the quarter)
            Entrance(g, "souk.gateway", W(0, 0, GateLen / 2), new Vector3(2 * GateHalf, 2.6f, GateLen));
            Entrance(g, "mosque.loggia_bay", W(0, py, LoggiaZ0 + 0.35f), new Vector3(1.9f, 2.6f, 0.9f));
            Entrance(g, "mosque.main_door", W(0, py, (EastWallZ0 + EastWallZ1) / 2), new Vector3(2.0f, 2.8f, EastWallZ1 - EastWallZ0 + 0.2f));
            Checkpoint(g, "medina.square", new Vector3(0, 0, 39.5f), Quaternion.identity, new Vector3(9f, 3f, 15f));
            Checkpoint(g, "souk.textiles", W(0, 0, 12f), new Vector3(2 * LaneHalf, 2.6f, 3.5f));
            Checkpoint(g, "souk.lane_end", W(0, 0, 22.5f), new Vector3(2 * LaneHalf, 2.6f, 3f));
            Checkpoint(g, "mosque.courtyard", W(0, py, DomeZ), new Vector3(2 * CourtHalfX - 1f, 3f, CourtZ1 - CourtZ0 - 1f));

            var soukAim = Group("Aim_Souk", g, W(0, 1.2f, 0.2f)).transform;
            var souk = Destination(g, "souk", "SOUK TRADITIONNEL", W(0, 0, 5.5f), new Vector3(2 * LaneHalf, 2.6f, 4f), souks, soukAim);
            var mosqueAim = Group("Aim_Mosque", g, W(0, py + 1.2f, EastWallZ0)).transform;
            var mos = Destination(g, "mosque", "GRANDE MOSQUÉE ZITOUNA", W(0, py, (EastWallZ1 + CourtZ0) / 2 + 0.2f), new Vector3(6f, 3f, CourtZ0 - EastWallZ1), mosque, mosqueAim);

            // ---- arrows
            // 1. the fountain square: floats just in front of the gateway, pointing into the passage
            Indicator(g, "Indicator_Souk", souk, W(0, 2.1f, -2.4f), W(0, 2.1f, 3f), "SOUK TRADITIONNEL", "et Grande Mosquée Zitouna",
                new[] { new Bounds(new Vector3(0, 2, 39.6f), new Vector3(9.2f, 4f, 15.8f)) }, 1.3f, 2.6f);
            // 2. the lane mouth: the forecourt opens, the mosque steps ahead
            Indicator(g, "Indicator_Mosque", mos, W(0, 2.35f, 26.4f), W(0, py + 1.2f, EastWallZ0), "GRANDE MOSQUÉE ZITOUNA", null,
                new[]
                {
                    new Bounds(W(0, 2, 20.5f), WSize(new Vector3(2 * LaneHalf + 0.4f, 4f, 7f))),
                    new Bounds(W(0, 2, (ForeStart + StepsZ1) / 2), WSize(new Vector3(2 * ForeHalf, 5f, StepsZ1 - ForeStart))),
                }, 4.2f, 3.0f);
        }

        static void Checkpoint(Transform g, string id, Vector3 pos, Quaternion rot, Vector3 size)
        {
            var go = Group("Checkpoint_" + id, g, pos, rot);
            var c = go.AddComponent<NavigationCheckpoint>(); c.id = id; c.size = size;
        }
        static void Checkpoint(Transform g, string id, Vector3 pos, Vector3 size) => Checkpoint(g, id, pos, Rotation, size);

        static void Entrance(Transform g, string id, Vector3 pos, Vector3 size)
        {
            var go = Group("Entrance_" + id, g, pos, Rotation);
            var c = go.AddComponent<EntranceMarker>(); c.id = id; c.size = size;
        }

        static DestinationMarker Destination(Transform g, string id, string label, Vector3 pos, Vector3 size, DiscoveryData data, Transform aim)
        {
            var go = Group("Destination_" + id, g, pos, Rotation);
            var d = go.AddComponent<DestinationMarker>();
            d.id = id; d.displayName = label; d.size = size; d.discovery = data; d.entrancePoint = aim;
            return d;
        }

        // ================================================================== the arrow
        static void Indicator(Transform g, string name, DestinationMarker dest, Vector3 pos, Vector3 aim, string title, string sub, Bounds[] areas, float hide, float fade)
        {
            var root = Group(name, g, pos).transform;
            Vector3 d = aim - pos; d.y = 0;
            var arrow = Group("Arrow", root, Vector3.zero, Quaternion.LookRotation(d.normalized)).transform;
            arrow.localScale = Vector3.one * 1.55f; // about 1.1 m long: readable from the wide shots, smaller than a doorway
            var mr = new MeshBuilder(2);
            // pointing +Z, face up (+Y): a chevron head, a slender shaft and a lozenge tail, all convex pieces
            var flat = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one); // outline XY (+Y = tip) → XZ, extruded downwards
            void Piece(int sub, Vector2[] o, float t) => mr.Prism(sub, o, -t / 2, t / 2, flat, true, true, true);
            Piece(0, new[] { new Vector2(0, 0.36f), new Vector2(0.21f, 0.07f), new Vector2(0.13f, 0.05f), new Vector2(-0.13f, 0.05f), new Vector2(-0.21f, 0.07f) }, 0.05f);
            Piece(0, new[] { new Vector2(-0.035f, 0.07f), new Vector2(0.035f, 0.07f), new Vector2(0.035f, -0.2f), new Vector2(-0.035f, -0.2f) }, 0.04f);
            Piece(0, new[] { new Vector2(0, -0.17f), new Vector2(0.075f, -0.25f), new Vector2(0, -0.33f), new Vector2(-0.075f, -0.25f) }, 0.045f);
            // a fine inlaid line on the head (darker brass), like engraved metalwork
            Piece(1, new[] { new Vector2(0, 0.29f), new Vector2(0.12f, 0.12f), new Vector2(0, 0.17f), new Vector2(-0.12f, 0.12f) }, 0.056f);
            var body = mr.ToObject("Body", arrow, "nav_arrow", new[] { Brass(), BrassInlay() });
            GameObjectUtility.SetStaticEditorFlags(body, 0);
            var r = body.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;

            var ind = root.gameObject.AddComponent<DirectionalIndicator>();
            ind.destination = dest; ind.arrow = arrow; ind.hideDistance = hide; ind.fadeRange = fade;
            ind.activationAreas.AddRange(areas);
            ind.label = BuildLabel(root, title, sub, out var group);
            ind.labelGroup = group;
        }

        static Transform BuildLabel(Transform parent, string title, string sub, out CanvasGroup group)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/_Project/UI/UITheme_Medina.asset");
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.localPosition = new Vector3(0, 0.5f, 0);
            rt.sizeDelta = new Vector2(620, sub != null ? 150 : 110);
            rt.localScale = Vector3.one * 0.0027f;
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 5;
            group = go.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
            var bg = UIFactory.Image(go.transform, "Parchment", theme ? theme.parchmentSmall : null, new Color(1f, 0.97f, 0.9f, 0.93f));
            UIFactory.Stretch(bg.rectTransform);
            bg.type = Image.Type.Sliced;
            var ink = theme ? theme.ink : new Color(0.14f, 0.085f, 0.05f);
            var t = Label(go.transform, "Title", title, 50, ink, theme ? theme.serif : null, FontStyle.Bold);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(600, 62));
            if (sub != null)
            {
                var s = Label(go.transform, "Subtitle", sub, 36, theme ? theme.inkSoft : ink, theme ? theme.serifItalic : null, FontStyle.Normal);
                UIFactory.Place(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(600, 50));
            }
            var rule = UIFactory.Image(go.transform, "Rule", null, new Color(0.62f, 0.45f, 0.2f, 0.8f));
            rule.color = new Color(0.62f, 0.45f, 0.2f, 0.8f);
            UIFactory.Place(rule.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 12), new Vector2(380, 3));
            return rt;
        }

        static Text Label(Transform parent, string name, string text, int size, Color color, Font font, FontStyle style)
        {
            var t = UIFactory.Label(parent, name, text, size, color, TextAnchor.MiddleCenter, false, style);
            if (font != null) t.font = font;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        static Material Brass()
        {
            var m = MedinaMaterials.Transparent("M_Indicator_Brass", new Color(0.86f, 0.66f, 0.3f, 1f), 0.75f);
            m.SetFloat("_Metallic", 0.85f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(1f, 0.68f, 0.3f) * 1.35f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material BrassInlay()
        {
            var m = MedinaMaterials.Transparent("M_Indicator_BrassInlay", new Color(0.42f, 0.24f, 0.1f, 1f), 0.6f);
            m.SetFloat("_Metallic", 0.7f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.9f, 0.45f, 0.15f) * 0.5f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}

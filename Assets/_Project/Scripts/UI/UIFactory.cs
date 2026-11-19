using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>Small helpers to build uGUI hierarchies from code with the current theme.</summary>
    public static class UIFactory
    {
        public static UITheme Theme;
        static Font _fallback;
        static Font Fallback => _fallback != null ? _fallback : (_fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Font Serif => Theme != null && Theme.serif != null ? Theme.serif : Fallback;
        public static Font Arabic => Theme != null && Theme.arabic != null ? Theme.arabic : Serif;
        public static Sprite Dot => Theme != null ? Theme.dot : null;
        public static Font Italic => Theme != null && Theme.serifItalic != null ? Theme.serifItalic : Serif;
        public static Color Ink => Theme != null ? Theme.ink : new Color(0.2f, 0.13f, 0.08f);
        public static Color InkSoft => Theme != null ? Theme.inkSoft : new Color(0.36f, 0.27f, 0.18f);
        public static Color Accent => Theme != null ? Theme.accent : new Color(0.5f, 0.17f, 0.1f);
        public static Color Gold => Theme != null ? Theme.gold : new Color(0.78f, 0.6f, 0.28f);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.one * inset; rt.offsetMax = -Vector2.one * inset;
            return rt;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft, bool italic = false, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = italic ? Italic : Serif;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f; t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            if (sprite == null && color.a > 0.99f) img.color = new Color(0.93f, 0.87f, 0.74f, 0.97f); // parchment-coloured fallback
            return img;
        }

        public static LayoutElement Layout(Component c, float prefW = -1, float prefH = -1, float minH = -1)
        {
            if (!c.TryGetComponent(out LayoutElement le)) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = prefW; le.preferredHeight = prefH; le.minHeight = minH;
            return le;
        }

        public static VerticalLayoutGroup VStack(RectTransform rt, int padH, int padTop, int padBottom, float spacing, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(padH, padH, padTop, padBottom); v.spacing = spacing; v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        /// <summary>Ornamental divider (image if available, otherwise a thin ink rule).</summary>
        public static Image Divider(Transform parent, float width = 360)
        {
            var img = Image(parent, "Divider", Theme != null ? Theme.divider : null, Theme != null && Theme.divider != null ? Color.white : new Color(0.4f, 0.28f, 0.15f, 0.6f));
            img.preserveAspect = true;
            Layout(img, width, Theme != null && Theme.divider != null ? 30 : 2);
            return img;
        }
    }
}

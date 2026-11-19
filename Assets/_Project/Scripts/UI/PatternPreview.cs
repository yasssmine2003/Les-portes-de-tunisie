using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Aperçu d'un motif de clous dans l'interface, construit à partir des mêmes données que la porte (DoorPatternData) :
    /// un disque par clou, mis à l'échelle pour tenir dans le cadre. Sert au carnet, à la jauge et à l'effet de récompense.
    /// </summary>
    public class PatternPreview
    {
        public RectTransform Root;
        public readonly List<Image> Studs = new();

        public static PatternPreview Build(Transform parent, DoorPatternData pattern, float size, Color color, string name = "Pattern")
        {
            var p = new PatternPreview { Root = UIFactory.Rect(name, parent) };
            p.Root.sizeDelta = new Vector2(size, size);
            if (pattern == null || pattern.studs.Count == 0) return p;
            var b = pattern.Bounds();
            float extent = Mathf.Max(b.width, b.height, 0.05f);
            float scale = size * 0.86f / extent;
            float dot = Mathf.Clamp(pattern.studDiameter * scale * 1.15f, 3f, size * 0.12f);
            foreach (var s in pattern.studs)
            {
                var img = UIFactory.Image(p.Root, "Stud", UIFactory.Dot, color);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(dot, dot);
                img.rectTransform.anchoredPosition = (s - b.center) * scale;
                p.Studs.Add(img);
            }
            return p;
        }

        public void SetColor(Color c) { foreach (var s in Studs) s.color = c; }
    }
}

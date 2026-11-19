using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>Visual identity of the interface (parchment, ink, fonts). One asset per region if needed.</summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/UI Theme", fileName = "UITheme")]
    public class UITheme : ScriptableObject
    {
        [Header("Fonts")]
        public Font serif;
        public Font serifItalic;
        [Tooltip("Police arabe contenant les formes de présentation (Amiri, OFL).")]
        public Font arabic;

        [Header("Sprites")]
        public Sprite parchment;
        public Sprite parchmentSmall;
        public Sprite divider;
        public Sprite keyBadge;
        public Sprite vignette;
        public Sprite star;
        [Tooltip("Petit disque doux (clous des motifs, étincelles).")]
        public Sprite dot;
        [Tooltip("Étoile vide (barème des défis).")]
        public Sprite starEmpty;
        [Tooltip("Sceau / médaillon de la jauge Mémoire.")]
        public Sprite medallion;

        [Header("Effets")]
        [Tooltip("Matériau additif des étincelles dorées dans le monde.")]
        public Material sparkMaterial;

        [Header("Colours")]
        public Color ink = new Color(0.20f, 0.13f, 0.08f);
        public Color inkSoft = new Color(0.36f, 0.27f, 0.18f, 0.9f);
        public Color accent = new Color(0.50f, 0.17f, 0.10f);     // madder red
        public Color gold = new Color(0.78f, 0.60f, 0.28f);
        public Color highlight = new Color(0.62f, 0.42f, 0.18f, 0.18f);
    }
}

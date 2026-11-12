using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>The typographic block presenting a discovery (shared by the inscription card and the journal).</summary>
    public class DiscoveryCard
    {
        public RectTransform Root;
        Text _category, _title, _inscription, _fiction, _narrative, _noteTitle, _note;
        GameObject _noteBlock, _inscriptionBlock;

        public static DiscoveryCard Build(RectTransform parent, float textWidth, float scale = 1f)
        {
            var c = new DiscoveryCard { Root = parent };
            int S(float v) => Mathf.RoundToInt(v * scale);
            c._category = UIFactory.Label(parent, "Category", "", S(24), UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            c._title = UIFactory.Label(parent, "Title", "", S(56), UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Divider(parent, 380 * scale);

            var ib = UIFactory.Rect("InscriptionBlock", parent);
            UIFactory.VStack(ib, 0, S(6), S(4), S(6));
            c._inscriptionBlock = ib.gameObject;
            c._inscription = UIFactory.Label(ib, "Inscription", "", S(43), UIFactory.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            c._inscription.lineSpacing = 1.12f;
            c._fiction = UIFactory.Label(ib, "FictionLabel", "Inscription imaginée pour le jeu", S(23), UIFactory.InkSoft, TextAnchor.MiddleCenter, true, FontStyle.Bold);

            c._narrative = UIFactory.Label(parent, "Narrative", "", S(30), UIFactory.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);

            var nb = UIFactory.Rect("HistoricalNote", parent);
            var v = UIFactory.VStack(nb, S(26), S(16), S(18), S(6));
            var bg = nb.gameObject.AddComponent<Image>();
            bg.color = new Color(0.45f, 0.30f, 0.15f, 0.12f); bg.raycastTarget = false;
            c._noteBlock = nb.gameObject;
            c._noteTitle = UIFactory.Label(nb, "NoteTitle", "Note historique", S(24), UIFactory.Accent, TextAnchor.UpperLeft, false, FontStyle.Bold);
            c._note = UIFactory.Label(nb, "Note", "", S(26), UIFactory.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
            return c;
        }

        public void Fill(DiscoveryData d)
        {
            if (d == null) return;
            _category.text = $"{d.region}  ·  {d.category}".ToUpperInvariant();
            _title.text = d.title;
            bool hasInscription = !string.IsNullOrWhiteSpace(d.inscription);
            _inscriptionBlock.SetActive(hasInscription);
            _inscription.text = hasInscription ? $"« {d.inscription.Trim()} »" : "";
            _fiction.gameObject.SetActive(hasInscription && d.inscriptionIsFictional);
            _narrative.gameObject.SetActive(!string.IsNullOrWhiteSpace(d.narrative));
            _narrative.text = d.narrative;
            _noteBlock.SetActive(!string.IsNullOrWhiteSpace(d.historicalNote));
            _note.text = d.historicalNote;
        }
    }
}

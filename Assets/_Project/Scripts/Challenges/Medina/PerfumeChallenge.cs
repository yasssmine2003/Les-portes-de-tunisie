using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Défi 2, Souk el Attarine : « Le parfum de la mariée ».
    /// Le parfumeur dit une énigme ; on verse des mesures d'essences (jasmin, fleur d'oranger, rose, ambre) dans une fiole.
    /// Le liquide prend la couleur du mélange et une fumée parfumée s'élève : un beau retour visuel, jamais punitif.
    /// « Présenter » compare à la recette et le parfumeur commente ce qui manque ou déborde. « Vider » recommence.
    /// Clavier / manette : [←][→] choisir, [E] verser / activer. Souris : clic sur les boutons.
    /// </summary>
    public class PerfumeChallenge : ChallengeRunner
    {
        [Serializable]
        public class Essence
        {
            public string name;
            public Color color = Color.white;
            [Tooltip("Mesures attendues dans la recette.")] public int target;
            public Transform vial;
            [TextArea(1, 2)] public string tooMuch, tooLittle;
        }

        public List<Essence> essences = new();
        [Tooltip("Le liquide de la fiole (mis à l'échelle en hauteur et recoloré).")]
        public Transform liquid;
        public Renderer liquidRenderer;
        [Tooltip("Où s'élève la fumée.")]
        public Transform smokePoint;
        public Transform selector;
        public string hostName = "Si Tahar";
        [TextArea(3, 8)] public string riddle;
        public int maxDoses = 8;

        int[] _doses;
        int _cursor;   // 0..n-1 : essences ; n : Vider ; n+1 : Présenter
        float _lastNav;
        bool _busy;
        RectTransform _panel;
        readonly List<(Image bg, Text label, Text dots)> _buttons = new();
        ParticleSystem _smoke;
        MaterialPropertyBlock _mpb;
        Vector3 _liquidRest;
        Color _shown = new(0.9f, 0.88f, 0.8f, 0.5f);

        protected override void OnBegin()
        {
            _doses = new int[essences.Count];
            _cursor = 0; _busy = false;
            _mpb ??= new MaterialPropertyBlock();
            if (liquid != null) { _liquidRest = liquid.localScale; liquid.gameObject.SetActive(false); }
            BuildSmoke();
            BuildPanel();
            if (selector != null) selector.gameObject.SetActive(true);
        }

        protected override void OnEnd()
        {
            if (_panel != null) Destroy(_panel.gameObject);
            _buttons.Clear();
            if (_smoke != null) Destroy(_smoke.gameObject);
            if (selector != null) selector.gameObject.SetActive(false);
            if (liquid != null) { liquid.localScale = _liquidRest; liquid.gameObject.SetActive(false); }
            StopAllCoroutines();
        }

        // ------------------------------------------------------------------ interface
        void BuildPanel()
        {
            _panel = UIFactory.Place(UIFactory.Rect("PerfumePanel", GameUI.CanvasRoot), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1760, 330));
            var bg = UIFactory.Image(_panel, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -16);
            var rid = UIFactory.Label(_panel, "Riddle", riddle, 24, UIFactory.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UIFactory.Place(rid.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(60, 6), new Vector2(720, 290));
            rid.lineSpacing = 1.1f;
            var rule = UIFactory.Image(_panel, "Rule", null, new Color(0.35f, 0.24f, 0.13f, 0.35f));
            UIFactory.Place(rule.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(810, 0), new Vector2(2, 250));

            int n = essences.Count + 2;
            for (int i = 0; i < n; i++)
            {
                int index = i;
                bool action = i >= essences.Count;
                var r = UIFactory.Place(UIFactory.Rect("Btn_" + i, _panel), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(850 + i * 148, 10), new Vector2(136, action ? 120 : 190));
                var img = r.gameObject.AddComponent<Image>();
                img.color = new Color(1, 1, 1, 0.01f);
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
                b.onClick.AddListener(() => { _cursor = index; Activate(); });
                if (!action)
                {
                    var drop = UIFactory.Image(r, "Drop", UIFactory.Dot, new Color(essences[i].color.r, essences[i].color.g, essences[i].color.b, 0.97f));
                    UIFactory.Place(drop.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(62, 62));
                }
                string name = action ? (i == essences.Count ? "Vider\nla fiole" : "Présenter\nau parfumeur") : essences[i].name;
                var label = UIFactory.Label(r, "Label", name, action ? 24 : 23, action ? new Color(1f, 0.94f, 0.82f) : UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, action ? 0 : -16), new Vector2(136, 60));
                var dots = UIFactory.Label(r, "Dots", "", 24, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Place(dots.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(136, 30));
                _buttons.Add((img, label, dots));
            }
            var keys = UIFactory.Label(_panel, "Keys", "[←] [→] Choisir   ·   [E] Verser une mesure   ·   ou cliquez", 19, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(keys.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(1300, 8), new Vector2(900, 26));
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                bool action = i >= essences.Count, focus = i == _cursor;
                _buttons[i].bg.color = action
                    ? (focus ? new Color(0.66f, 0.22f, 0.12f, 1f) : new Color(0.5f, 0.17f, 0.1f, 0.85f))
                    : (focus ? new Color(0.62f, 0.42f, 0.18f, 0.25f) : new Color(1, 1, 1, 0.01f));
                if (!action) _buttons[i].dots.text = new string('●', _doses[i]) + new string('○', Mathf.Max(0, 4 - _doses[i]));
            }
        }

        // ------------------------------------------------------------------ mélange
        int Total { get { int t = 0; foreach (var d in _doses) t += d; return t; } }

        Color MixColor()
        {
            if (Total == 0) return new Color(0.9f, 0.88f, 0.8f, 0.4f);
            Color c = Color.clear;
            for (int i = 0; i < essences.Count; i++) c += essences[i].color * _doses[i];
            c /= Total; c.a = 0.85f;
            return c;
        }

        void Activate()
        {
            if (_busy) return;
            if (_cursor < essences.Count) { StartCoroutine(Pour(_cursor)); return; }
            if (_cursor == essences.Count) { Empty(); return; }
            Present();
        }

        IEnumerator Pour(int i)
        {
            if (Total >= maxDoses) { DialogueView.Instance?.Say(hostName, "Doucement ! La fiole est pleine. Vide-la si tu veux recommencer.", 3f); UIAudio.Play(UIAudio.Cue.SoftError, 1.2f); yield break; }
            _busy = true;
            var v = essences[i].vial;
            Vector3 rest = v != null ? v.localPosition : Vector3.zero; Quaternion rr = v != null ? v.localRotation : Quaternion.identity;
            // le flacon se soulève et s'incline au-dessus de la fiole
            for (float t = 0; t < 1 && v != null; t += Time.unscaledDeltaTime / 0.25f) { v.localPosition = rest + Vector3.up * 0.06f * t; v.localRotation = rr * Quaternion.Euler(0, 0, -40f * t); yield return null; }
            UIAudio.Play(UIAudio.Cue.Pour, 0.9f + i * 0.08f);
            _doses[i]++;
            Refresh();
            Puff(essences[i].color, 12);
            for (float t = 0; t < 1 && v != null; t += Time.unscaledDeltaTime / 0.25f) { v.localPosition = rest + Vector3.up * 0.06f * (1 - t); v.localRotation = rr * Quaternion.Euler(0, 0, -40f * (1 - t)); yield return null; }
            if (v != null) { v.localPosition = rest; v.localRotation = rr; }
            _busy = false;
        }

        void Empty()
        {
            if (Total == 0) return;
            for (int i = 0; i < _doses.Length; i++) _doses[i] = 0;
            UIAudio.Play(UIAudio.Cue.Pour, 0.7f);
            Refresh();
        }

        void Present()
        {
            if (Total == 0) { DialogueView.Instance?.Say(hostName, "Une fiole vide ? La mariée sentira… le courant d'air.", 3f); return; }
            bool ok = true;
            string remark = null;
            for (int i = 0; i < essences.Count; i++)
            {
                if (_doses[i] == essences[i].target) continue;
                ok = false;
                remark ??= _doses[i] > essences[i].target ? essences[i].tooMuch : essences[i].tooLittle;
            }
            if (ok) { StartCoroutine(Success()); return; }
            Puff(new Color(0.75f, 0.7f, 0.85f), 40); // une volute un peu étrange, jamais méchante
            DialogueView.Instance?.Say(hostName, remark ?? "Pas tout à fait… Relis bien ma devinette.", 4.5f);
            ReportFailure();
        }

        IEnumerator Success()
        {
            _busy = true;
            UIAudio.Play(UIAudio.Cue.Star, 1.1f);
            for (int k = 0; k < 4; k++) { Puff(new Color(1f, 0.85f, 0.55f), 30); yield return Wait(0.25f); }
            DialogueView.Instance?.Say(hostName, "Hmmm… Voilà ! Le jasmin du soir, la douceur des orangers, et l'ambre pour s'en souvenir longtemps.", 4f);
            yield return Wait(2.2f);
            Succeed();
        }

        // ------------------------------------------------------------------ fumée
        void BuildSmoke()
        {
            if (smokePoint == null) return;
            var go = new GameObject("FX_PerfumeSmoke");
            go.transform.SetParent(smokePoint, false);
            _smoke = go.AddComponent<ParticleSystem>();
            _smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _smoke.main;
            main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.03f;
            main.maxParticles = 400;
            var em = _smoke.emission; em.rateOverTime = 4f;
            var sh = _smoke.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.02f; sh.rotation = new Vector3(-90, 0, 0);
            var sz = _smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 2.6f));
            var col = _smoke.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var noise = _smoke.noise; noise.enabled = true; noise.strength = 0.12f; noise.frequency = 0.6f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (UIFactory.Theme != null && UIFactory.Theme.sparkMaterial != null) r.sharedMaterial = UIFactory.Theme.sparkMaterial;
            _smoke.Play();
        }

        void Puff(Color c, int count)
        {
            if (_smoke == null) return;
            var p = new ParticleSystem.EmitParams { startColor = new Color(c.r, c.g, c.b, 0.6f), applyShapeToPosition = true };
            _smoke.Emit(p, count);
        }

        // ------------------------------------------------------------------ indices
        protected override void OnHint(int level, ChallengeHint hint)
        {
            if (level < 3) return;
            // niveau 3 : la recette se verse d'elle-même, il ne reste qu'à présenter
            for (int i = 0; i < essences.Count; i++) _doses[i] = essences[i].target;
            _cursor = essences.Count + 1;
            Refresh();
        }

        // ------------------------------------------------------------------ boucle
        protected override void Update()
        {
            base.Update();
            if (!IsRunning || _panel == null) return;
            var input = InputReader.Instance;
            if (input == null) return;
            bool dialogue = DialogueView.Instance != null && DialogueView.Instance.IsOpen;
            float x = dialogue ? 0f : input.Move.x;
            if (Mathf.Abs(x) < 0.2f) _lastNav = 0f;
            if (Mathf.Abs(x) > 0.5f && Time.unscaledTime - _lastNav > 0.2f)
            {
                _lastNav = Time.unscaledTime;
                _cursor = Mathf.Clamp(_cursor + (x > 0 ? 1 : -1), 0, essences.Count + 1);
                UIAudio.Play(UIAudio.Cue.Select);
                Refresh();
            }
            if (!dialogue && input.InteractPressed) Activate();

            // couleur et niveau du liquide
            _shown = Color.Lerp(_shown, MixColor(), 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            if (liquid != null)
            {
                float fill = Total / (float)maxDoses;
                liquid.gameObject.SetActive(Total > 0);
                var s = _liquidRest; s.y = Mathf.Lerp(liquid.localScale.y, _liquidRest.y * Mathf.Max(0.05f, fill), 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
                liquid.localScale = s;
            }
            if (liquidRenderer != null)
            {
                liquidRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", _shown);
                _mpb.SetColor("_EmissionColor", _shown * 0.35f);
                liquidRenderer.SetPropertyBlock(_mpb);
            }
            if (_smoke != null)
            {
                var main = _smoke.main;
                main.startColor = new Color(_shown.r, _shown.g, _shown.b, 0.45f);
                var em = _smoke.emission; em.rateOverTime = 2f + Total * 1.5f;
            }
            if (selector != null && _cursor < essences.Count && essences[_cursor].vial != null)
            {
                selector.gameObject.SetActive(true);
                var t = essences[_cursor].vial;
                selector.position = Vector3.Lerp(selector.position, t.position + Vector3.up * (0.3f + Mathf.Sin(Time.unscaledTime * 3f) * 0.012f), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                selector.Rotate(0, 90f * Time.unscaledDeltaTime, 0, Space.World);
            }
            else if (selector != null) selector.gameObject.SetActive(false);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        /// <summary>Pour les tests : verse directement une mesure (sans animation) et renvoie le total.</summary>
        internal int TestPour(int i) { if (i >= 0 && i < _doses.Length && Total < maxDoses) { _doses[i]++; Refresh(); } return Total; }
        internal void TestPresent() => Present();
        internal void TestEmpty() => Empty();
    }
}

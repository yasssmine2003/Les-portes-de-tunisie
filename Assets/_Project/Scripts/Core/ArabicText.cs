using System.Collections.Generic;
using System.Text;

namespace PortesDeTunisie
{
    /// <summary>
    /// Mise en forme de l'arabe pour le Text uGUI (qui ne sait ni lier les lettres ni écrire de droite à gauche).
    /// 1) chaque lettre est remplacée par sa forme contextuelle (isolée, finale, initiale, médiane) du bloc
    ///    Unicode « Arabic Presentation Forms-B », avec les ligatures lam-alif ;
    /// 2) l'ordre visuel est inversé, en gardant les nombres et le texte latin dans leur sens.
    /// La police doit contenir ces formes (Amiri, licence OFL, les contient toutes).
    /// Le texte est traité ligne par ligne : écrire les retours à la ligne explicitement (\n).
    /// </summary>
    public static class ArabicText
    {
        // forme isolée de chaque lettre (0 = lettre non gérée) et nombre de formes : 1 (sans liaison), 2 (liaison à droite seulement), 4 (double liaison)
        static readonly Dictionary<char, (int iso, int forms)> Table = new()
        {
            ['ء'] = (0xFE80, 1), ['آ'] = (0xFE81, 2), ['أ'] = (0xFE83, 2), ['ؤ'] = (0xFE85, 2),
            ['إ'] = (0xFE87, 2), ['ئ'] = (0xFE89, 4), ['ا'] = (0xFE8D, 2), ['ب'] = (0xFE8F, 4),
            ['ة'] = (0xFE93, 2), ['ت'] = (0xFE95, 4), ['ث'] = (0xFE99, 4), ['ج'] = (0xFE9D, 4),
            ['ح'] = (0xFEA1, 4), ['خ'] = (0xFEA5, 4), ['د'] = (0xFEA9, 2), ['ذ'] = (0xFEAB, 2),
            ['ر'] = (0xFEAD, 2), ['ز'] = (0xFEAF, 2), ['س'] = (0xFEB1, 4), ['ش'] = (0xFEB5, 4),
            ['ص'] = (0xFEB9, 4), ['ض'] = (0xFEBD, 4), ['ط'] = (0xFEC1, 4), ['ظ'] = (0xFEC5, 4),
            ['ع'] = (0xFEC9, 4), ['غ'] = (0xFECD, 4), ['ف'] = (0xFED1, 4), ['ق'] = (0xFED5, 4),
            ['ك'] = (0xFED9, 4), ['ل'] = (0xFEDD, 4), ['م'] = (0xFEE1, 4), ['ن'] = (0xFEE5, 4),
            ['ه'] = (0xFEE9, 4), ['و'] = (0xFEED, 2), ['ى'] = (0xFEEF, 2), ['ي'] = (0xFEF1, 4),
        };
        const char Lam = 'ل', Tatweel = 'ـ';

        static bool IsDiacritic(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        static bool IsArabic(char c) => (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');
        static int Forms(char c) => c == Tatweel ? 4 : Table.TryGetValue(c, out var e) ? e.forms : 0;

        /// <summary>Lam + variante d'alif → (ligature isolée) ; la forme finale est la suivante.</summary>
        static int LamAlef(char alef) => alef switch { 'آ' => 0xFEF5, 'أ' => 0xFEF7, 'إ' => 0xFEF9, 'ا' => 0xFEFB, _ => 0 };

        /// <summary>Prépare une chaîne arabe (ou mixte) pour l'affichage dans un Text uGUI.</summary>
        public static string Fix(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            bool any = false;
            foreach (char c in s) if (IsArabic(c)) { any = true; break; }
            if (!any) return s;
            var lines = s.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = Visual(Shape(lines[i]));
            return string.Join("\n", lines);
        }

        // ---------------------------------------------------------------- 1. formes contextuelles
        static string Shape(string s)
        {
            var sb = new StringBuilder(s.Length);
            int Next(int i) { for (int k = i + 1; k < s.Length; k++) if (!IsDiacritic(s[k])) return k; return -1; }
            int Prev(int i) { for (int k = i - 1; k >= 0; k--) if (!IsDiacritic(s[k])) return k; return -1; }

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (IsDiacritic(c)) continue; // les voyelles brèves ne sont pas placées correctement par uGUI : on les omet
                int forms = Forms(c);
                if (forms == 0 || c == Tatweel) { sb.Append(c); continue; }
                int p = Prev(i), n = Next(i);
                bool joinPrev = p >= 0 && Forms(s[p]) == 4;                  // la lettre précédente se lie vers l'avant
                bool joinNext = forms == 4 && n >= 0 && Forms(s[n]) >= 2;     // cette lettre se lie à la suivante

                if (c == Lam && n >= 0 && LamAlef(s[n]) != 0)
                {
                    sb.Append((char)(LamAlef(s[n]) + (joinPrev ? 1 : 0)));
                    i = n;
                    continue;
                }
                int iso = Table[c].iso;
                int form = forms == 1 ? 0 : joinPrev && joinNext ? 3 : joinPrev ? 1 : joinNext ? 2 : 0;
                if (forms == 2 && form > 1) form = joinPrev ? 1 : 0;
                sb.Append((char)(iso + form));
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- 2. ordre visuel (droite à gauche)
        static bool IsLtr(char c) => char.IsDigit(c) || (c < '֐' && char.IsLetter(c));

        static char Mirror(char c) => c switch { '(' => ')', ')' => '(', '[' => ']', ']' => '[', '«' => '»', '»' => '«', '<' => '>', '>' => '<', _ => c };

        static string Visual(string s)
        {
            // découpe en segments : LTR (chiffres, latin) et le reste (arabe + neutres), puis inversion globale
            var runs = new List<string>();
            var cur = new StringBuilder(); bool? curLtr = null;
            foreach (char c in s)
            {
                bool ltr = IsLtr(c);
                bool neutral = !ltr && !IsArabic(c) && !char.IsLetter(c);
                if (neutral && curLtr == true && (c == '.' || c == ',' || c == ':' || c == '-' || c == '/')) { cur.Append(c); continue; }
                bool kind = ltr;
                if (curLtr != null && kind != curLtr) { runs.Add((curLtr.Value ? "L" : "R") + cur); cur.Clear(); }
                curLtr = kind; cur.Append(c);
            }
            if (cur.Length > 0) runs.Add((curLtr == true ? "L" : "R") + cur);

            var sb = new StringBuilder(s.Length);
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                string run = runs[r].Substring(1);
                if (runs[r][0] == 'L') sb.Append(run);
                else for (int k = run.Length - 1; k >= 0; k--) sb.Append(Mirror(run[k]));
            }
            return sb.ToString();
        }
    }
}

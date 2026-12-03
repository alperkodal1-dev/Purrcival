using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Basit çeviri: oyun metinleri İngilizce yazılır ve anahtar olarak kullanılır.
    /// Resources/Lang/{kod}.txt → "İngilizce<TAB>Çeviri" satırları. Bulunamayan metin İngilizce kalır.
    /// Yeni dil eklemek: Lang klasörüne {kod}.txt koy ve Languages dizisine ekle.
    /// </summary>
    public static class Loc
    {
        public static readonly (string code, string name)[] Languages = { ("en", "English"), ("tr", "Türkçe") };
        static Dictionary<string, string> table;
        static string loaded;

        public static string Code
        {
            get
            {
                var c = PlayerPrefs.GetString("lang", "");
                if (c == "") c = Application.systemLanguage == SystemLanguage.Turkish ? "tr" : "en";
                return c;
            }
            set { PlayerPrefs.SetString("lang", value); PlayerPrefs.Save(); table = null; }
        }

        public static string LanguageName { get { foreach (var l in Languages) if (l.code == Code) return l.name; return "English"; } }

        public static void Next()
        {
            int i = 0;
            for (; i < Languages.Length; i++) if (Languages[i].code == Code) break;
            Code = Languages[(i + 1) % Languages.Length].code;
        }

        static void Load()
        {
            string c = Code;
            if (table != null && loaded == c) return;
            loaded = c;
            table = new Dictionary<string, string>();
            if (c == "en") return;
            var ta = Resources.Load<TextAsset>("Lang/" + c);
            if (ta == null) return;
            foreach (var raw in ta.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                table[Unescape(line.Substring(0, tab))] = Unescape(line.Substring(tab + 1));
            }
        }

        static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\\"", "\"");

        /// <summary>Metni seçili dile çevirir. "Metin (3/10)" ve "Önek: değer" biçimlerini de tanır.</summary>
        /// <summary>Arena (PvP) modu WoW gibi tamamen İngilizce: karışık TR/EN etiket olmasın. GameManager açar/kapatır.</summary>
        public static bool EnglishOnly;

        public static string T(string en)
        {
            if (string.IsNullOrEmpty(en) || EnglishOnly) return en;
            Load();
            if (table.Count == 0) return en;
            if (table.TryGetValue(en, out var tr)) return tr;
            // Sayılı kalıplar: "LEVEL 14!", "+90 GOLD"
            if (en.StartsWith("LEVEL ") && table.TryGetValue("LEVEL {0}!", out var lv)) return string.Format(lv, en.Substring(6).TrimEnd('!'));
            if (en.StartsWith("+") && en.EndsWith(" gold") && table.TryGetValue("+{0} gold", out var gd)) return string.Format(gd, en.Substring(1, en.Length - 6));
            // "Clear the rats (3/10)" → kökü çevir
            int p = en.LastIndexOf(" (");
            if (p > 0 && en.EndsWith(")") && table.TryGetValue(en.Substring(0, p), out var b)) return b + en.Substring(p);
            // "Sound: On", "Elite Brute Rat", "Locked: Chapter II", "Continue · Chapter I"
            foreach (var sep in new[] { ": ", " · ", " - ", " — " })
            {
                int k = en.IndexOf(sep);
                if (k > 0) { var head = en.Substring(0, k + sep.Length); var tail = en.Substring(k + sep.Length); if (table.ContainsKey(head) || table.ContainsKey(tail)) return T1(head) + T(tail); }
            }
            if (en.StartsWith("Elite ") && table.TryGetValue(en.Substring(6), out var e)) return T1("Elite ") + e;
            // "Take the Pawhaven Seal" → "{eşya} al" (tabloda "Take the {0}" kalıbı varsa)
            if (en.StartsWith("Take the ") && table.TryGetValue("Take the {0}", out var tk)) return string.Format(tk, T(en.Substring(9)));
            return en;
        }

        static string T1(string s) => table.TryGetValue(s, out var v) ? v : s;
    }
}

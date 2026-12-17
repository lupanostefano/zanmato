// I testi nascono in italiano. Chi ha Windows in un'altra lingua li vede in inglese, con lo stesso dizionario della pagina (ui\en.js).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Zanmato
{
    static class Lingua
    {
        static Dictionary<string, object> parole; static List<KeyValuePair<Regex, string>> forme;
        public static string Ora = "it";

        public static void Scegli(string lingua)
        {
            Ora = lingua == "it" || lingua == "en" ? lingua : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it" ? "it" : "en";
            if (Ora == "it" || parole != null) return;
            parole = new Dictionary<string, object>(); forme = new List<KeyValuePair<Regex, string>>();
            string f = Path.Combine(Profilo.Radice, @"ui\en.js"); if (!File.Exists(f)) return;
            string t = File.ReadAllText(f); int a = t.IndexOf('{'), b = t.LastIndexOf('}');
            parole = Json.Ogg(Json.Leggi(t.Substring(a, b - a + 1)));
            foreach (var k in parole.Keys.Where(k => k.Contains("{0}")).OrderByDescending(k => Regex.Replace(k, @"\{\d\}", "").Length))
                forme.Add(new KeyValuePair<Regex, string>(new Regex("^" + Regex.Replace(Regex.Escape(k), @"\\\{(\d)}", "(?<n$1>.+?)") + "$", RegexOptions.Singleline), (string)parole[k]));
        }

        public static string T(string s)
        {
            if (Ora == "it" || string.IsNullOrEmpty(s)) return s;
            object v; if (parole.TryGetValue(s, out v)) return (string)v;
            foreach (var f in forme)
            {
                var m = f.Key.Match(s); if (!m.Success) continue;
                return Regex.Replace(f.Value, @"\{(\d)\}", x => T(m.Groups["n" + x.Groups[1].Value].Value));
            }
            return s;
        }
    }
}

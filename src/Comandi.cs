// Le frasi che la voce sa eseguire, in italiano e in inglese. Solo testo: niente microfono, niente tastiera (si prova da solo).
// Le frasi qui sono quelle che si dicono, non testi della pagina: prova/frasi.mjs non le cerca in en.js.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Zanmato
{
    class Comando
    {
        public string Cosa = "";           // apri, scorri, tasti, scrivi
        public string Bersaglio = "";      // apri: programma o indirizzo https; scrivi: il testo
        public ushort[] Tasti = new ushort[0];
        public int Scatti;                 // scorri: positivo verso il basso
        public bool Sicuro;                // non cancella né invia: con il microfono sempre aperto parte senza aspettare la fine della frase
        public string Descrizione = "";    // la frase capita, per il registro e la pagina (resta nella lingua detta)
        public string Sentito = "";        // la frase capita, se diversa da quella detta
    }

    static class Comandi
    {
        const ushort CTRL = 0x11, SHIFT = 0x10, ALT = 0x12, WIN = 0x5B;
        static readonly Dictionary<string, ushort> Tasti = new Dictionary<string, ushort> {
            { "invio", 0x0D }, { "enter", 0x0D }, { "return", 0x0D }, { "esc", 0x1B }, { "escape", 0x1B }, { "tab", 0x09 },
            { "spazio", 0x20 }, { "space", 0x20 }, { "backspace", 0x08 }, { "cancella", 0x08 }, { "canc", 0x2E }, { "elimina", 0x2E }, { "delete", 0x2E },
            { "su", 0x26 }, { "up", 0x26 }, { "giu", 0x28 }, { "down", 0x28 }, { "sinistra", 0x25 }, { "left", 0x25 }, { "destra", 0x27 }, { "right", 0x27 },
            { "inizio", 0x24 }, { "home", 0x24 }, { "fine", 0x23 }, { "end", 0x23 }, { "f5", 0x74 }, { "f11", 0x7A } };

        // frase -> tasti; il segno + vuol dire "si può eseguire anche con il microfono sempre aperto"
        static readonly Dictionary<string, string> Scorciatoie = new Dictionary<string, string> {
            { "nuova scheda", "+ctrl t" }, { "new tab", "+ctrl t" }, { "chiudi scheda", "ctrl w" }, { "close tab", "ctrl w" },
            { "scheda successiva", "+ctrl tab" }, { "next tab", "+ctrl tab" }, { "scheda precedente", "+ctrl shift tab" }, { "previous tab", "+ctrl shift tab" },
            { "copia", "+ctrl c" }, { "copy", "+ctrl c" }, { "incolla", "ctrl v" }, { "paste", "ctrl v" }, { "taglia", "ctrl x" }, { "cut", "ctrl x" },
            { "annulla", "ctrl z" }, { "undo", "ctrl z" }, { "ripeti", "ctrl y" }, { "redo", "ctrl y" }, { "salva", "ctrl s" }, { "save", "ctrl s" },
            { "seleziona tutto", "ctrl a" }, { "select all", "ctrl a" }, { "cerca", "+ctrl f" }, { "trova", "+ctrl f" }, { "find", "+ctrl f" },
            { "aggiorna", "+f5" }, { "ricarica", "+f5" }, { "refresh", "+f5" }, { "reload", "+f5" },
            { "indietro", "+alt left" }, { "torna indietro", "+alt left" }, { "go back", "+alt left" }, { "back", "+alt left" },
            { "avanti", "+alt right" }, { "go forward", "+alt right" }, { "forward", "+alt right" },
            { "ingrandisci", "+ctrl plus" }, { "zoom avanti", "+ctrl plus" }, { "zoom in", "+ctrl plus" },
            { "rimpicciolisci", "+ctrl minus" }, { "zoom indietro", "+ctrl minus" }, { "zoom out", "+ctrl minus" },
            { "volume su", "+volsu" }, { "alza il volume", "+volsu" }, { "volume up", "+volsu" }, { "turn up the volume", "+volsu" },
            { "volume giu", "+volgiu" }, { "abbassa il volume", "+volgiu" }, { "volume down", "+volgiu" }, { "turn down the volume", "+volgiu" },
            { "muto", "+muto" }, { "togli l'audio", "+muto" }, { "mute", "+muto" },
            { "mostra il desktop", "+win d" }, { "show desktop", "+win d" }, { "show the desktop", "+win d" },
            { "cambia finestra", "alt tab" }, { "switch window", "alt tab" }, { "chiudi finestra", "alt f4" }, { "close window", "alt f4" },
            { "invia", "enter" }, { "send", "enter" }, { "a capo", "shift enter" }, { "new line", "shift enter" },
            { "pagina giu", "+pgdn" }, { "page down", "+pgdn" }, { "pagina su", "+pgup" }, { "page up", "+pgup" } };
        static readonly Dictionary<string, ushort> Nomi = new Dictionary<string, ushort> {
            { "ctrl", CTRL }, { "shift", SHIFT }, { "alt", ALT }, { "win", WIN }, { "tab", 0x09 }, { "enter", 0x0D }, { "left", 0x25 }, { "right", 0x27 },
            { "plus", 0xBB }, { "minus", 0xBD }, { "f4", 0x73 }, { "f5", 0x74 }, { "pgdn", 0x22 }, { "pgup", 0x21 },
            { "volsu", 0xAF }, { "volgiu", 0xAE }, { "muto", 0xAD } };

        static readonly Dictionary<string, string> Programmi = new Dictionary<string, string> {
            { "blocco note", "notepad.exe" }, { "blocco notes", "notepad.exe" }, { "notepad", "notepad.exe" },
            { "calcolatrice", "calc.exe" }, { "calculator", "calc.exe" }, { "paint", "mspaint.exe" },
            { "esplora risorse", "explorer.exe" }, { "esplora file", "explorer.exe" }, { "file explorer", "explorer.exe" }, { "explorer", "explorer.exe" },
            { "impostazioni", "ms-settings:" }, { "settings", "ms-settings:" }, { "terminale", "wt.exe" }, { "terminal", "wt.exe" },
            { "gestione attivita", "taskmgr.exe" }, { "task manager", "taskmgr.exe" },
            { "browser", "https://www.google.com" }, { "edge", "microsoft-edge:" },
            { "youtube", "https://www.youtube.com" }, { "google", "https://www.google.com" }, { "gmail", "https://mail.google.com" },
            { "github", "https://github.com" }, { "wikipedia", "https://www.wikipedia.org" }, { "hugging face", "https://huggingface.co" },
            { "opencode", "opencode" }, { "open code", "opencode" } };

        static readonly Regex Cortesia = new Regex(@"^(?:(?:ehi|hey|ok|okay)\s+)?(?:zanmato[\s,]+)?(?:per favore\s+|puoi\s+|potresti\s+|please\s+|can you\s+|could you\s+)?");
        const string Articoli = @"(?:il |lo |la |l'|i |gli |le |un |una |uno |the |a |an )?";

        /// Minuscole, senza accenti né punteggiatura, senza cortesie.
        public static string Pulisci(string t)
        {
            var b = new StringBuilder();
            foreach (char c in (t ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c == '’' ? '\'' : c);
            string s = Regex.Replace(b.ToString(), @"[.,!?;:""¡¿]+", " ");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            s = Cortesia.Replace(s, "");
            s = Regex.Replace(s, @"\s+(?:per favore|grazie|please|thanks|thank you)$", "");
            return s.Trim();
        }

        /// Il comando che la frase chiede, oppure null (allora è testo da scrivere).
        public static Comando Trova(string frase) { return Trova(frase, true); }
        static Comando Trova(string frase, bool vicino)
        {
            string grezza = (frase ?? "").Trim(), t = Pulisci(grezza);
            if (t == "") return null;

            string senza = Regex.Replace(grezza, @"^(?:(?:ehi|hey|ok|okay)[\s,]+)?(?:zanmato[\s,]+)?(?:per favore[\s,]+|puoi\s+|potresti\s+|please[\s,]+|can you\s+|could you\s+)?", "", RegexOptions.IgnoreCase);
            var m = Regex.Match(senza, @"^(?:scrivi|digita|type|write)\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (m.Success)
            {
                string testo = m.Groups[1].Value.Trim().TrimEnd('.');
                return new Comando { Cosa = "scrivi", Bersaglio = testo, Descrizione = grezza.TrimEnd('.') };
            }
            m = Regex.Match(t, @"^(?:apri|avvia|lancia|vai su|vai a|mostrami|open|launch|start|go to)\s+" + Articoli + "(.+)$");
            if (m.Success)
            {
                string nome = m.Groups[1].Value.Trim(), dove;
                if (!Programmi.TryGetValue(nome, out dove))
                {
                    var sito = Regex.Match(nome, @"^([a-z0-9-]{1,63}) (?:punto |dot )?(com|it|org|net|dev|ai|io|eu|co\.uk)$");
                    dove = sito.Success ? "https://" + sito.Groups[1].Value + "." + sito.Groups[2].Value : null;
                }
                if (dove == "opencode") dove = OpenCodeExe();
                if (dove == null) return vicino ? Vicino(t) : null;
                return new Comando { Cosa = "apri", Bersaglio = dove, Sicuro = true, Descrizione = t };
            }
            // modi più corti di dire "scorri": il modello voce li capisce meglio
            t = Regex.Replace(t, @"^(?:scendi|vai giu|piu giu|vai in basso)(?=$| di | tanto| poco| un po)", "scorri giu");
            t = Regex.Replace(t, @"^(?:sali|vai su|piu su|vai in alto)(?=$| di | tanto| poco| un po)", "scorri su");
            m = Regex.Match(t, @"^(?:scorri|scroll)(?: in)? (giu|su|basso|alto|down|up)(?: (?:di|by) (\w+))?(?: (tanto|poco|un po'?|a lot|a little))?$");
            if (m.Success)
            {
                bool giu = Regex.IsMatch(m.Groups[1].Value, "giu|basso|down");
                int n = 5;
                if (m.Groups[2].Success) n = Numero(m.Groups[2].Value, 5);
                if (m.Groups[3].Success) n = Regex.IsMatch(m.Groups[3].Value, "tanto|lot") ? 15 : 2;
                n = Math.Max(1, Math.Min(n, 30));
                return new Comando { Cosa = "scorri", Scatti = giu ? n : -n, Sicuro = true, Descrizione = t };
            }
            m = Regex.Match(t, @"^(?:premi|press)\s+" + Articoli + @"(?:tasto |key )?(?:freccia |arrow )?(.+?)(?: key)?$");
            if (m.Success)
            {
                ushort k;
                if (Tasti.TryGetValue(m.Groups[1].Value, out k)) return new Comando { Cosa = "tasti", Tasti = new[] { k }, Descrizione = t };
                return vicino ? Vicino(t) : null;
            }
            string s;
            if (Scorciatoie.TryGetValue(t, out s))
                return new Comando { Cosa = "tasti", Tasti = s.TrimStart('+').Split(' ').Select(x => Nomi.ContainsKey(x) ? Nomi[x] : (ushort)char.ToUpperInvariant(x[0])).ToArray(), Sicuro = s[0] == '+', Descrizione = t };
            return vicino ? Vicino(t) : null;
        }

        static int Numero(string w, int altrimenti)
        {
            var n = new[] { "zero", "uno", "due", "tre", "quattro", "cinque", "sei", "sette", "otto", "nove", "dieci" };
            var e = new[] { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
            int i = Array.IndexOf(n, w); if (i < 0) i = Array.IndexOf(e, w); if (i < 0 && (w == "un" || w == "una")) i = 1;
            int v; return i >= 0 ? i : int.TryParse(w, out v) ? v : altrimenti;
        }

        static List<string> frasi;
        /// Un comando breve trascritto male ("premiumvio" -> "premi invio"): solo frasi corte e molto simili.
        static Comando Vicino(string t)
        {
            string piatta = t.Replace(" ", "");
            if (t.Split(' ').Length > 4 || piatta.Length < 7) return null;
            if (frasi == null)
            {
                var f = new List<string>(Scorciatoie.Keys);
                foreach (var k in Tasti.Keys) f.Add("premi " + k);
                foreach (var k in Programmi.Keys) f.Add("apri " + k);
                f.AddRange(new[] { "scorri giu", "scorri su", "scroll down", "scroll up", "scendi", "sali" });
                frasi = f;
            }
            string meglio = null; double punti = 0;
            foreach (var f in frasi)
            {
                double r = Somiglianza(piatta, f.Replace(" ", ""));
                if (r > punti) { punti = r; meglio = f; }
            }
            if (meglio == null || punti < 0.8) return null;
            var c = Trova(meglio, false);
            if (c != null) c.Sentito = t;
            return c;
        }
        /// 1 = uguali. Distanza di modifica rapportata alla lunghezza.
        public static double Somiglianza(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return 1 - (double)d[a.Length, b.Length] / Math.Max(1, Math.Max(a.Length, b.Length));
        }

        static string OpenCodeExe()
        {
            string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\ai.opencode.desktop\OpenCode.exe");
            return File.Exists(f) ? f : null;
        }
    }
}

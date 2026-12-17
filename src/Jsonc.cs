// File JSON con commenti: si legge tenendo la posizione di ogni voce, così se ne cambia una sola
// e commenti, ordine e spazi restano identici.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Zanmato
{
    class Nodo
    {
        public char Tipo;                                        // o = oggetto, a = elenco, s = testo, n = numero, b = vero/falso, z = null
        public int Da, A;                                        // posizione nel testo
        public string Testo = "";                                // testo, numero così com'è scritto, "true", "false"
        public List<Membro> Membri = new List<Membro>();         // per gli oggetti, nell'ordine del file
        public List<Nodo> Voci = new List<Nodo>();               // per gli elenchi

        /// Una voce scritta due volte vale per l'ultima, come per i programmi che leggono questi file.
        public Nodo this[string nome] { get { var m = Membri.LastOrDefault(x => x.Nome == nome); return m == null ? null : m.Val; } }
        public Nodo Vai(params string[] via)
        {
            var n = this;
            foreach (var k in via)
            {
                int i;
                if (n.Tipo == 'o') n = n[k]; else if (n.Tipo == 'a' && int.TryParse(k, out i) && i < n.Voci.Count) n = n.Voci[i]; else return null;
                if (n == null) return null;
            }
            return n;
        }
        public string T(params string[] via) { var n = Vai(via); return n != null && n.Tipo == 's' ? n.Testo : ""; }
        public double N(params string[] via) { var n = Vai(via); double d; return n != null && n.Tipo == 'n' && double.TryParse(n.Testo, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0; }
        public bool? B(params string[] via) { var n = Vai(via); return n != null && n.Tipo == 'b' ? n.Testo == "true" : (bool?)null; }
        /// Nome e valore validi, senza i doppioni superati.
        public IEnumerable<Membro> Validi { get { return Membri.Where(m => Membri.Last(x => x.Nome == m.Nome) == m); } }
    }
    class Membro { public string Nome; public int Da; public Nodo Val; }

    /// Un documento e le sue modifiche. Ogni modifica si rilegge e si confronta: se è cambiato altro, si annulla tutto.
    class Jsonc
    {
        public string Testo { get; private set; }
        public Nodo Radice { get; private set; }
        int p;

        public Jsonc(string testo) { Testo = testo; Leggi(); }

        // ---------- lettura ----------

        void Leggi()
        {
            p = 0; Salta();
            Radice = Valore(0); Salta();
            if (p < Testo.Length) throw Errore("testo in più");
        }
        Exception Errore(string perche)
        {
            int qui = Math.Min(p, Testo.Length);
            return new InvalidDataException("riga " + (Testo.Take(qui).Count(c => c == '\n') + 1) + ": " + perche);
        }
        void Salta()
        {
            while (p < Testo.Length)
            {
                char c = Testo[p];
                if (char.IsWhiteSpace(c) || c == '﻿') p++;
                else if (c == '/' && p + 1 < Testo.Length && Testo[p + 1] == '/') { int f = Testo.IndexOf('\n', p); p = f < 0 ? Testo.Length : f; }
                else if (c == '/' && p + 1 < Testo.Length && Testo[p + 1] == '*') { int f = Testo.IndexOf("*/", p + 2, StringComparison.Ordinal); if (f < 0) throw Errore("commento non chiuso"); p = f + 2; }
                else return;
            }
        }
        Nodo Valore(int livello)
        {
            if (livello > 60) throw Errore("troppi livelli");
            if (p >= Testo.Length) throw Errore("il file finisce prima del previsto");
            var n = new Nodo { Da = p }; char c = Testo[p];
            if (c == '{' || c == '[')
            {
                char fine = c == '{' ? '}' : ']'; n.Tipo = c == '{' ? 'o' : 'a'; p++; bool virgola = true;
                while (true)
                {
                    Salta();
                    if (p >= Testo.Length) throw Errore("manca " + fine);
                    if (Testo[p] == fine) { p++; break; }
                    if (!virgola) throw Errore("manca una virgola");
                    if (n.Tipo == 'o')
                    {
                        if (Testo[p] != '"') throw Errore("manca il nome di una voce");
                        var m = new Membro { Da = p, Nome = Stringa() };
                        Salta(); if (p >= Testo.Length || Testo[p] != ':') throw Errore("mancano i due punti"); p++;
                        Salta(); m.Val = Valore(livello + 1); n.Membri.Add(m);
                    }
                    else n.Voci.Add(Valore(livello + 1));
                    Salta(); virgola = p < Testo.Length && Testo[p] == ','; if (virgola) p++;
                }
            }
            else if (c == '"') { n.Tipo = 's'; n.Testo = Stringa(); }
            else
            {
                while (p < Testo.Length && (char.IsLetterOrDigit(Testo[p]) || "+-.".IndexOf(Testo[p]) >= 0)) p++;
                n.Testo = Testo.Substring(n.Da, p - n.Da); double d;
                if (n.Testo == "true" || n.Testo == "false") n.Tipo = 'b';
                else if (n.Testo == "null") n.Tipo = 'z';
                else if (n.Testo != "" && double.TryParse(n.Testo, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) n.Tipo = 'n';
                else throw Errore("valore non riconosciuto");
            }
            n.A = p; return n;
        }
        string Stringa()
        {
            var t = new StringBuilder(); p++;
            while (true)
            {
                if (p >= Testo.Length || Testo[p] == '\n') throw Errore("virgolette non chiuse");
                char c = Testo[p++];
                if (c == '"') return t.ToString();
                if (c != '\\') { t.Append(c); continue; }
                if (p >= Testo.Length) throw Errore("virgolette non chiuse");
                c = Testo[p++];
                if (c == 'u')
                {
                    int v; if (p + 4 > Testo.Length || !int.TryParse(Testo.Substring(p, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) throw Errore("carattere non valido");
                    t.Append((char)v); p += 4;
                }
                else { int i = "nrtbf\"\\/".IndexOf(c); if (i < 0) throw Errore("carattere non valido"); t.Append("\n\r\t\b\f\"\\/"[i]); }
            }
        }

        // ---------- confronto ----------

        /// Il contenuto senza commenti e spazi. La via esclusa diventa un segnaposto: così si vede se è cambiato qualcos'altro.
        static void Canone(Nodo n, int passo, string[] esclusa, StringBuilder t)
        {
            bool dentro = esclusa != null && passo < esclusa.Length;
            if (n.Tipo == 'o')
            {
                t.Append('{');
                // ordine della prima comparsa, valore dell'ultima: è quello che vede chi legge il file
                foreach (var nome in n.Membri.Select(m => m.Nome).Distinct())
                {
                    bool sua = dentro && esclusa[passo] == nome;
                    if (sua && passo == esclusa.Length - 1) continue;
                    t.Append(Json.Scrivi(nome)).Append(':'); Canone(n[nome], passo + 1, sua ? esclusa : null, t); t.Append(',');
                }
                t.Append('}');
            }
            else if (n.Tipo == 'a')
            {
                t.Append('[');
                for (int i = 0; i < n.Voci.Count; i++)
                {
                    bool sua = dentro && esclusa[passo] == i.ToString();
                    if (sua && passo == esclusa.Length - 1) continue;
                    Canone(n.Voci[i], passo + 1, sua ? esclusa : null, t); t.Append(',');
                }
                t.Append(']');
            }
            else t.Append(n.Tipo == 's' ? Json.Scrivi(n.Testo) : n.Testo);
        }
        static string Canone(Nodo n, string[] esclusa) { var t = new StringBuilder(); Canone(n, 0, esclusa, t); return t.ToString(); }

        void Cambia(string nuovo, string[] prima, string[] dopo, string[] dove, string atteso)
        {
            string vecchio = Testo; var radice = Radice; string resto = Canone(Radice, prima);
            try
            {
                Testo = nuovo; Leggi();
                var n = dove == null ? null : Radice.Vai(dove);
                if (Canone(Radice, dopo) != resto || dove != null && (n == null || Canone(n, null) != atteso)) throw new InvalidDataException("la modifica avrebbe toccato altre voci");
            }
            catch { Testo = vecchio; Radice = radice; throw; }
        }

        // ---------- modifiche ----------

        string ACapo { get { return Testo.Contains("\r\n") ? "\r\n" : "\n"; } }
        string Rientro(int pos)
        {
            int i = pos == 0 ? 0 : Testo.LastIndexOf('\n', pos - 1) + 1, f = i;
            while (f < Testo.Length && (Testo[f] == ' ' || Testo[f] == '\t')) f++;
            return Testo.Substring(i, f - i);
        }
        /// Valori ammessi: testo, numero intero, vero/falso, oggetti ed elenchi fatti di questi.
        static string Scritto(object v, string rientro, string capo)
        {
            var d = v as Dictionary<string, object>; var e = v as object[];
            if (d != null) return d.Count == 0 ? "{}" : "{" + capo + string.Join("," + capo, d.Select(x => rientro + "  " + Virgolette(x.Key) + ": " + Scritto(x.Value, rientro + "  ", capo)).ToArray()) + capo + rientro + "}";
            if (e != null) return "[" + string.Join(", ", e.Select(x => Scritto(x, rientro + "  ", capo)).ToArray()) + "]";
            if (v is string) return Virgolette((string)v);
            return v is bool ? (bool)v ? "true" : "false" : Convert.ToString(v, CultureInfo.InvariantCulture);
        }
        static string Virgolette(string t)
        {
            var s = new StringBuilder("\"");
            foreach (char c in t) { if (c == '"' || c == '\\') s.Append('\\').Append(c); else if (c < ' ') s.Append("\\u" + ((int)c).ToString("x4")); else s.Append(c); }
            return s.Append('"').ToString();
        }
        static string Atteso(object v) { return Canone(new Jsonc(Scritto(v, "", "\n")).Radice, null); }

        /// Scrive un valore. Se la voce o i livelli sopra mancano, li aggiunge in fondo.
        public void Metti(object v, params string[] via)
        {
            var n = Radice.Vai(via);
            if (n != null) { Cambia(Testo.Substring(0, n.Da) + Scritto(v, Rientro(n.Da), ACapo) + Testo.Substring(n.A), via, via, via, Atteso(v)); return; }
            int c = via.Length - 1;
            while (c > 0 && Radice.Vai(via.Take(c).ToArray()) == null) c--;
            for (int i = via.Length - 1; i > c; i--) v = new Dictionary<string, object> { { via[i], v } };
            Aggiungi(via.Take(c).ToArray(), via[c], v, false);
        }

        /// Aggiunge una voce a un oggetto, in cima o in fondo.
        public void Aggiungi(string[] dove, string nome, object v, bool inCima)
        {
            var o = Radice.Vai(dove);
            if (o == null || o.Tipo != 'o') throw new InvalidDataException("«" + string.Join(".", dove) + "» ha una forma che non conosco");
            var via = dove.Concat(new[] { nome }).ToArray();
            Cambia(Inserisci(o, o.Membri.Select(m => new[] { m.Da, m.Val.A }).ToList(), r => Virgolette(nome) + ": " + Scritto(v, r, ACapo), inCima ? 0 : o.Membri.Count), via, via, via, Atteso(v));
        }
        /// Aggiunge un elemento a un elenco, nella posizione indicata.
        public void Aggiungi(string[] dove, int posto, object v)
        {
            var e = Radice.Vai(dove);
            if (e == null || e.Tipo != 'a') throw new InvalidDataException("«" + string.Join(".", dove) + "» ha una forma che non conosco");
            var via = dove.Concat(new[] { posto.ToString() }).ToArray();
            Cambia(Inserisci(e, e.Voci.Select(x => new[] { x.Da, x.A }).ToList(), r => Json.Scrivi(v).Replace("\":", "\": ").Replace(",\"", ", \""), posto), null, via, via, Atteso(v));
        }
        string Inserisci(Nodo c, List<int[]> parti, Func<string, string> scrivi, int posto)
        {
            string dentro = Testo.Substring(c.Da, c.A - c.Da), capo = ACapo;
            bool piatto = parti.Count > 0 && dentro.IndexOf('\n') < 0;
            string rientro = parti.Count > 0 && Solo(parti[0][0]) ? Rientro(parti[0][0]) : Rientro(c.Da) + "  ";
            string nuovo = scrivi(piatto ? Rientro(c.Da) : rientro);
            if (parti.Count == 0)                                    // vuoto: eventuali commenti restano in cima
            {
                int f = c.A - 1; string prima = Testo.Substring(0, f).TrimEnd(' ', '\t', '\r', '\n');
                return prima + capo + rientro + nuovo + capo + Rientro(c.Da) + Testo.Substring(f);
            }
            if (posto < parti.Count)
            {
                int qui = parti[posto][0];
                return Testo.Substring(0, qui) + nuovo + "," + (piatto || !Solo(qui) ? " " : capo + rientro) + Testo.Substring(qui);
            }
            int a = parti[parti.Count - 1][1], v = VirgolaDopo(a), i = v < 0 ? a : v + 1; bool virgola = v >= 0;
            if (piatto) return Testo.Substring(0, a) + (virgola ? Testo.Substring(a, i - a) : ",") + " " + nuovo + Testo.Substring(i);
            // un commento sulla stessa riga resta accanto alla voce che descrive
            int r = i; while (r < Testo.Length && (Testo[r] == ' ' || Testo[r] == '\t')) r++;
            if (r + 1 < Testo.Length && Testo[r] == '/' && Testo[r + 1] == '/') { i = Testo.IndexOf('\n', r); if (Testo[i - 1] == '\r') i--; }
            return Testo.Substring(0, a) + (virgola ? "" : ",") + Testo.Substring(a, i - a) + capo + rientro + nuovo + Testo.Substring(i);
        }
        /// Vero se prima di questa posizione, sulla riga, ci sono solo spazi.
        bool Solo(int pos) { int i = pos - 1; while (i >= 0 && (Testo[i] == ' ' || Testo[i] == '\t')) i--; return i < 0 || Testo[i] == '\n'; }

        int VirgolaDopo(int pos) { p = pos; Salta(); return p < Testo.Length && Testo[p] == ',' ? p : -1; }

        /// Toglie una voce. Con doppione = vero toglie solo la prima copia di una voce scritta più volte: il valore che conta, l'ultimo, non cambia.
        public void Togli(bool doppione, params string[] via)
        {
            var o = Radice.Vai(via.Take(via.Length - 1).ToArray()); string nome = via[via.Length - 1];
            int copie = o == null ? 0 : o.Membri.Count(x => x.Nome == nome);
            if (copie < (doppione ? 2 : 1)) return;
            if (!doppione && copie > 1) { Togli(true, via); Togli(false, via); return; }
            var m = o.Membri.First(x => x.Nome == nome); int i = o.Membri.IndexOf(m);
            int da = m.Da, a = m.Val.A, dopo = VirgolaDopo(a), prima = -1;
            if (dopo >= 0) a = dopo + 1; else if (i > 0) prima = VirgolaDopo(o.Membri[i - 1].Val.A);
            if (Solo(da))                                            // la voce ha una riga tutta sua: via anche la riga, con il suo commento
            {
                int f = a; while (f < Testo.Length && (Testo[f] == ' ' || Testo[f] == '\t' || Testo[f] == '\r')) f++;
                if (f + 1 < Testo.Length && Testo[f] == '/' && Testo[f + 1] == '/') { f = Testo.IndexOf('\n', f); if (f < 0) f = Testo.Length; }
                if (f < Testo.Length && Testo[f] == '\n') { a = f + 1; da = Testo.LastIndexOf('\n', da) + 1; }
            }
            string nuovo = Testo.Substring(0, da) + Testo.Substring(a);
            if (prima >= 0) nuovo = nuovo.Remove(prima, 1);
            // tolta la prima copia, la voce si trova al posto della seconda: il valore deve restare quello
            if (doppione) Cambia(nuovo, via, via, via, Canone(o[nome], null)); else Cambia(nuovo, via, null, null, null);
        }
    }
}

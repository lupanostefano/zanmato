// Legge i log di llama.cpp mentre crescono e li racconta in italiano semplice.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Zanmato
{
    class Voce
    {
        public int Id;
        public DateTime Quando;
        public string Cat, Liv, Testo;          // cat: sistema, modelli, risposte. liv: info, ok, corso, avviso, errore
        public StringBuilder Dettaglio = new StringBuilder();
        public Dictionary<string, object> Pacco()
        {
            return new Dictionary<string, object> { { "id", Id }, { "t", Tempo.Ms(Quando) }, { "cat", Cat }, { "liv", Liv }, { "testo", Testo }, { "dettaglio", Registro.Pulisci(Dettaglio.ToString()) } };
        }
    }

    static class Tempo
    {
        static readonly DateTime Zero = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public static double Ms(DateTime d) { return Math.Round((d.ToUniversalTime() - Zero).TotalMilliseconds); }
    }

    class Registro
    {
        class Coda
        {
            public string File; public long Letto; public string Resto = "";
            public Coda(string f) { File = f; }
        }
        class Figlio { public string Modello; public DateTime Avvio; public Voce Carico; public bool Pronto, Finito; public string Causa; public Queue<string> Ultime = new Queue<string>(); }
        class Lavoro { public Voce V; public double Ms, Token, Velocita; public bool Interrotto; }

        readonly object chiave = new object();
        readonly List<Voce> voci = new List<Voce>();
        readonly Dictionary<int, Voce> cambiate = new Dictionary<int, Voce>();
        readonly Coda err, fuori;
        readonly Dictionary<string, Figlio> figli = new Dictionary<string, Figlio>();      // porta -> istanza
        readonly Dictionary<string, Lavoro> lavori = new Dictionary<string, Lavoro>();      // porta:lavoro
        readonly Dictionary<string, Voce> uscite = new Dictionary<string, Voce>();          // modello -> riga "scarico"
        int prossimo = 1;
        DateTime inizio = DateTime.MinValue;
        Figlio ultimoFiglio;
        Voce ignota;
        public string UltimaCausa = "";
        public volatile bool AccesoDaQui;             // il pannello racconta già l'accensione: niente riga doppia

        public DateTime Taci;
        public volatile bool InMisura;                // le richieste della prova di velocità le racconta il pannello, in una riga sola

        public Registro(string logErr, string logOut) { err = new Coda(logErr); fuori = new Coda(logOut); }

        // ---------- righe scritte dal pannello ----------
        public Voce Scrivi(string cat, string liv, string testo, string dettaglio = "", DateTime? quando = null)
        {
            lock (chiave)
            {
                var v = new Voce { Id = prossimo++, Quando = quando ?? DateTime.Now, Cat = cat, Liv = liv, Testo = testo };
                if (dettaglio != "") v.Dettaglio.AppendLine(dettaglio);
                voci.Add(v); cambiate[v.Id] = v;
                if (voci.Count > 500) voci.RemoveRange(0, 100);
                return v;
            }
        }
        public void Cambia(Voce v, string liv, string testo, string dettaglio = "")
        {
            lock (chiave)
            {
                v.Liv = liv; v.Testo = testo;
                if (dettaglio != "") v.Dettaglio.AppendLine(dettaglio);
                cambiate[v.Id] = v;
            }
        }
        public List<object> Tutte() { lock (chiave) { cambiate.Clear(); return voci.ConvertAll(v => (object)v.Pacco()); } }
        public List<object> Nuove()
        {
            lock (chiave)
            {
                var r = new List<object>();
                foreach (var v in cambiate.Values) r.Add(v.Pacco());
                cambiate.Clear();
                return r;
            }
        }

        static readonly Regex Segreti = new Regex(@"(?i)(--(?:api-key|hf-token)(?:-file)?[\s=]+|(?:api[-_]?key|token|secret|password)\s*[=:]\s*|bearer\s+)(""[^""]*""|\S+)");
        /// Nessuna chiave deve arrivare sullo schermo o negli appunti.
        public static string Pulisci(string t) { return Segreti.Replace(t, "$1<nascosta>"); }

        // ---------- lettura dei file ----------
        /// avvio = quando è partito il processo principale. Se cambia, i file sono ricominciati da capo.
        public void Leggi(DateTime? avvio)
        {
            lock (chiave)
            {
                if (avvio.HasValue && Math.Abs((avvio.Value - inizio).TotalSeconds) > 2)
                {
                    inizio = avvio.Value;
                    err.Letto = fuori.Letto = 0; err.Resto = fuori.Resto = "";
                    figli.Clear(); lavori.Clear(); uscite.Clear(); ultimoFiglio = null; UltimaCausa = "";
                }
                // le uscite si raccontano per ultime: la spiegazione sta nell'altro file
                var uscitePoi = new List<string>();
                foreach (var r in Prendi(err)) if (Esce.IsMatch(r)) uscitePoi.Add(r); else Riga(r);
                foreach (var r in Prendi(fuori)) Riga(r);
                foreach (var r in uscitePoi) Riga(r);
            }
        }
        /// Storia di una sessione già finita: l'ora di inizio si ricava dall'ultima scrittura.
        public void LeggiVecchia()
        {
            var f = new FileInfo(err.File);
            if (!f.Exists || f.Length == 0) return;
            TimeSpan ultima = TimeSpan.Zero;
            foreach (var r in Prendi(new Coda(err.File))) { var m = Forma.Match(r); if (m.Success && m.Groups["porta"].Value == "") ultima = Durata(m); }
            Leggi(f.LastWriteTime - ultima);
        }

        static IEnumerable<string> Prendi(Coda c)
        {
            string testo;
            try
            {
                using (var s = new FileStream(c.File, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (s.Length < c.Letto) { c.Letto = 0; c.Resto = ""; }
                    if (s.Length == c.Letto) return new string[0];
                    const long massimo = 4 * 1024 * 1024;
                    if (s.Length - c.Letto > massimo) { c.Letto = s.Length - massimo; c.Resto = ""; }
                    s.Position = c.Letto;
                    var b = new byte[s.Length - c.Letto];
                    int n = 0, k;
                    while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k;
                    c.Letto += n;
                    testo = c.Resto + Encoding.UTF8.GetString(b, 0, n);
                }
            }
            catch (IOException) { return new string[0]; }
            catch (UnauthorizedAccessException) { return new string[0]; }
            int fine = testo.LastIndexOf('\n');
            c.Resto = testo.Substring(fine + 1);
            return fine < 0 ? new string[0] : testo.Substring(0, fine).Split('\n');
        }

        // [porta] minuti.secondi.millesimi.milionesimi LIVELLO parte funzione: messaggio
        static readonly Regex Forma = new Regex(@"^(?:\[(?<porta>\d+)\]\s)?(?<m>\d+)\.(?<s>\d\d)\.(?<k>\d{3})\.\d{3}\s(?<liv>[IWEDT])\s(?<testo>.*)$");
        static TimeSpan Durata(Match m)
        {
            return new TimeSpan(0, 0, int.Parse(m.Groups["m"].Value), int.Parse(m.Groups["s"].Value), int.Parse(m.Groups["k"].Value));
        }
        static double Num(string s) { double d; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0; }
        static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
        static string Intero(double d) { return Math.Round(d).ToString("N0", It); }
        public static string Secondi(double s) { return s < 1.5 ? "un secondo" : s < 90 ? Intero(s) + " secondi" : Intero(s / 60) + " minuti"; }

        void Riga(string grezza)
        {
            grezza = grezza.TrimEnd('\r');
            var f = Forma.Match(grezza);
            if (!f.Success)
            {
                if (ignota != null && grezza.Trim().Length > 0 && !Regex.IsMatch(grezza, @"^\[\d+\]\s*$")) ignota.Dettaglio.AppendLine(grezza);
                return;
            }
            string porta = f.Groups["porta"].Value, t = f.Groups["testo"].Value, liv = f.Groups["liv"].Value;
            if (porta == "") DalRouter(inizio + Durata(f), t, liv, grezza);
            else DalModello(porta, Durata(f), t, liv, grezza);
        }

        static readonly Regex Nasce = new Regex(@"spawning server instance with name=(\S+) on port (\d+)");
        static readonly Regex Esce = new Regex(@"instance name=(\S+) exited with status (-?\d+)");
        static readonly Regex Toglie = new Regex(@"evicting idle LRU name=(\S+)");
        static readonly Regex Ferma = new Regex(@"stopping model instance name=(\S+)");
        static readonly Regex Chiede = new Regex(@"request for name=(\S+) queued");

        void DalRouter(DateTime q, string t, string liv, string grezza)
        {
            Match m;
            if (Regex.IsMatch(t, @"\bload:\s{2,}\S")) { if (ultimoFiglio != null) ultimoFiglio.Carico.Dettaglio.Append(Regex.Replace(t, @"^.*?\bload:\s+", "")).Append(' '); return; }
            if ((m = Nasce.Match(t)).Success)
            {
                string id = m.Groups[1].Value;
                var v = Nuova("modelli", "corso", "Carico " + Configurazione.Bello(id) + ".", q, grezza);
                figli[m.Groups[2].Value] = ultimoFiglio = new Figlio { Modello = id, Avvio = q, Carico = v };
            }
            else if ((m = Esce.Match(t)).Success) Uscito(m.Groups[1].Value, m.Groups[2].Value, q, grezza);
            else if ((m = Toglie.Match(t)).Success) uscite[m.Groups[1].Value] = Nuova("modelli", "corso", "Tolgo " + Configurazione.Bello(m.Groups[1].Value) + " per far posto a un altro modello.", q, grezza);
            else if ((m = Ferma.Match(t)).Success) uscite[m.Groups[1].Value] = Nuova("modelli", "corso", "Scarico " + Configurazione.Bello(m.Groups[1].Value) + ".", q, grezza);
            else if ((m = Chiede.Match(t)).Success) Nuova("modelli", "info", "Un programma ha chiesto " + Configurazione.Bello(m.Groups[1].Value) + ".", q, grezza);
            else if (t.Contains("listening on http")) { if (AccesoDaQui) AccesoDaQui = false; else Nuova("sistema", "ok", "llama.cpp è acceso.", q, grezza); }
            else if (t.Contains("http client error")) { if (DateTime.Now > Taci) Nuova("risposte", "info", "Un programma ha chiuso il collegamento prima della fine.", q, grezza); }
            else if (liv == "E") { Causa(t); ignota = Nuova("sistema", "avviso", UltimaCausa != "" && Riconosci(t) != "" ? "Problema: " + UltimaCausa + "." : "llama.cpp segnala un problema tecnico.", q, grezza); return; }
            ignota = null;
        }

        void Uscito(string id, string codice, DateTime q, string grezza)
        {
            Figlio f = null;
            foreach (var x in figli.Values) if (x.Modello == id && !x.Finito && (f == null || x.Avvio < f.Avvio)) f = x;   // la più vecchia ancora aperta: la nuova può essere già partita
            if (f != null) f.Finito = true;
            Voce v; uscite.TryGetValue(id, out v); uscite.Remove(id);
            string nome = Configurazione.Bello(id);
            bool voluta = v != null;
            if (f != null && !f.Pronto && !voluta)
            {
                string causa = f.Causa ?? "il programma si è chiuso durante il caricamento";
                UltimaCausa = causa;
                f.Carico.Dettaglio.AppendLine().AppendLine(string.Join(Environment.NewLine, f.Ultime.ToArray()));
                Cambia(f.Carico, "errore", nome + " non si è caricato: " + causa + ".", grezza);
            }
            else if (codice != "0" && !voluta) Nuova("modelli", "errore", nome + " si è chiuso per un errore" + (f != null && f.Causa != null ? ": " + f.Causa : "") + ".", q, (f == null ? "" : string.Join(Environment.NewLine, f.Ultime.ToArray()) + Environment.NewLine) + grezza);
            else if (voluta)
            {
                if (f != null && !f.Pronto) Cambia(f.Carico, "info", "Caricamento di " + nome + " annullato.");
                Cambia(v, "ok", v.Testo.Contains("far posto") ? nome + " tolto per far posto a un altro modello." : nome + " scaricato dalla memoria.", grezza);
            }
            else Nuova("modelli", "ok", nome + " scaricato dalla memoria.", q, grezza);
        }

        static readonly Regex Parte = new Regex(@"task\s+(\d+)\s*\|\s*processing task");
        static readonly Regex Legge = new Regex(@"task\s+(\d+)\s*\|\s*prompt processing.*progress\s*=\s*([\d.]+)");
        static readonly Regex Scrive = new Regex(@"task\s+(\d+)\s*\|\s*n_gen\s*=\s*(\d+),\s*tg\s*=\s*([\d.]+)");
        static readonly Regex Conto = new Regex(@"task\s+(\d+)\s*\|\s+eval time\s*=\s*([\d.]+)\s*ms\s*/\s*(\d+)\s*tokens.*?([\d.]+)\s*tokens per second");
        static readonly Regex Lascia = new Regex(@"release:.*task\s+(\d+)\s*\|\s*stop processing");
        static readonly Regex Annulla = new Regex(@"cancel task, id_task\s*=\s*(\d+)");
        static readonly Regex DiLavoro = new Regex(@"task\s+(\d+)\s*\|");

        void DalModello(string porta, TimeSpan da, string t, string liv, string grezza)
        {
            Figlio f;
            if (!figli.TryGetValue(porta, out f)) return;          // istanza nata prima di ciò che ho letto
            DateTime q = f.Avvio + da;
            f.Ultime.Enqueue(grezza); if (f.Ultime.Count > 14) f.Ultime.Dequeue();
            if (liv == "E" || liv == "W") { var c = Riconosci(t); if (c != "" && f.Causa == null) f.Causa = c; }   // la prima causa è quella vera, le altre sono conseguenze

            if (!f.Pronto && t.Contains("model loaded"))
            {
                f.Pronto = true; f.Causa = null;
                f.Carico.Dettaglio.AppendLine();
                Cambia(f.Carico, "ok", Configurazione.Bello(f.Modello) + " è pronto, caricato in " + Secondi(da.TotalSeconds) + ".", grezza);
                return;
            }
            Match m; Lavoro l;
            if ((m = Parte.Match(t)).Success)
            {
                if (InMisura) return;
                lavori[porta + ":" + m.Groups[1].Value] = new Lavoro { V = Nuova("risposte", "corso", "Sta rispondendo a una richiesta.", q, grezza) };
                return;
            }
            if ((m = Annulla.Match(t)).Success)
            {
                if (lavori.TryGetValue(porta + ":" + m.Groups[1].Value, out l)) { l.Interrotto = true; l.V.Dettaglio.AppendLine(grezza); }
                return;
            }
            m = DiLavoro.Match(t);
            if (m.Success && lavori.TryGetValue(porta + ":" + m.Groups[1].Value, out l))
            {
                string k = porta + ":" + m.Groups[1].Value;
                l.V.Dettaglio.AppendLine(grezza);
                if ((m = Legge.Match(t)).Success) Cambia(l.V, "corso", "Sta leggendo la richiesta: " + Intero(Num(m.Groups[2].Value) * 100) + "%.");
                else if ((m = Scrive.Match(t)).Success) Cambia(l.V, "corso", "Sta scrivendo: " + Intero(Num(m.Groups[2].Value)) + " token, " + Intero(Num(m.Groups[3].Value)) + " al secondo.");
                else if ((m = Conto.Match(t)).Success) { l.Ms = Num(m.Groups[2].Value); l.Token = Num(m.Groups[3].Value); l.Velocita = Num(m.Groups[4].Value); }
                else if (Lascia.IsMatch(t))
                {
                    if (l.Interrotto) Cambia(l.V, "info", "Risposta interrotta da chi l'aveva chiesta.");
                    else if (l.Token > 0) Cambia(l.V, "ok", "Risposta finita: " + Intero(l.Token) + " token in " + Secondi(l.Ms / 1000) + " (" + Intero(l.Velocita) + " al secondo).");
                    else Cambia(l.V, "ok", "Richiesta conclusa.");
                    lavori.Remove(k);
                }
                return;
            }
            if (liv == "E" && f.Pronto) Nuova("modelli", "avviso", f.Causa != null ? "Problema: " + f.Causa + "." : "Il modello segnala un problema tecnico.", q, grezza);
        }

        Voce Nuova(string cat, string liv, string testo, DateTime q, string grezza) { return Scrivi(cat, liv, testo, grezza, q); }

        void Causa(string t) { var c = Riconosci(t); if (c != "") UltimaCausa = c; }
        static string Riconosci(string t)
        {
            t = t.ToLowerInvariant();
            if (t.Contains("cudamalloc failed") || t.Contains("out of memory") || t.Contains("unable to allocate cuda") || t.Contains("failed to allocate cuda") || t.Contains("cuda") && t.Contains("failed to allocate")) return "la scheda video non ha abbastanza memoria libera";
            if (t.Contains("bad allocation") || t.Contains("failed to allocate") || t.Contains("unable to allocate")) return "la memoria del PC non basta";
            if (t.Contains("failed to parse server config")) return "il file di configurazione dei modelli contiene un errore";
            if (t.Contains("no such file") || t.Contains("failed to open gguf")) return "manca il file del modello";
            if (t.Contains("unknown model architecture")) return "questa versione di llama.cpp non conosce il modello";
            if (t.Contains("failed to load model") || t.Contains("error loading model")) return "il file del modello non si riesce a caricare";
            if (t.Contains("couldn't bind") || t.Contains("address already in use")) return "la porta è già occupata da un altro programma";
            return "";
        }
        /// Chiude le righe rimaste "in corso" quando il server non c'è più.
        public void ServerFinito()
        {
            lock (chiave)
            {
                foreach (var l in lavori.Values) Cambia(l.V, "info", "Risposta interrotta: llama.cpp è stato chiuso.");
                foreach (var f in figli.Values) if (!f.Pronto && f.Carico.Liv == "corso") Cambia(f.Carico, "info", "Caricamento di " + Configurazione.Bello(f.Modello) + " interrotto.");
                foreach (var u in uscite) Cambia(u.Value, "ok", Configurazione.Bello(u.Key) + " scaricato dalla memoria.");
                lavori.Clear(); figli.Clear(); uscite.Clear(); ultimoFiglio = null;
            }
        }
    }
}

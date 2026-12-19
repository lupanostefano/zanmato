// Scheda OpenCode: le impostazioni del suo file di configurazione diventano voci da toccare.
// Per aggiungere un altro programma basta una classe che prepari lo stesso pacco: la pagina non sa chi ha davanti.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace Zanmato
{
    partial class OpenCode
    {
        readonly string cartella, casaProva; int porta; public int Porta { set { lock (chiave) { porta = value; firma = ""; } } }
        readonly object chiave = new object();
        class Fatta { public string Cosa; public List<string[]> File = new List<string[]>(); }   // percorso, prima (null = non c'era), dopo
        readonly Stack<Fatta> fatte = new Stack<Fatta>();             // per tornare indietro
        string versione = "", eseguibile = "", firma = ""; DateTime cercatoAlle;
        Dictionary<string, object> pronto; string guasto = "";

        // validi solo mentre si prepara il pacco o si applica una modifica
        Jsonc doc; List<Modello> modelli; bool due;

        public OpenCode(Profilo p)
        {
            porta = p.Porta; cartella = p.OpenCode; casaProva = p.HarnessCasa; cartellaBrowser = Path.Combine(p.Dati, "browser");
            if (cartella != "") return;
            string casa = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrEmpty(casa)) casa = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            cartella = Path.Combine(casa, "opencode");
        }

        /// Se ci sono tutti e due, OpenCode dà ragione al .jsonc.
        public string FileConf
        {
            get
            {
                string c = Path.Combine(cartella, "opencode.jsonc"), j = Path.Combine(cartella, "opencode.json");
                return File.Exists(c) || !File.Exists(j) ? c : j;
            }
        }

        internal static string Casa(Environment.SpecialFolder dove, string resto) { return Path.Combine(Environment.GetFolderPath(dove), resto); }
        /// L'app da scrivania: fino alla 2.5 si chiama OpenCode.exe, dalla 2.6 opencode-desktop.exe. La cartella può averla scelta l'utente: sta nel registro.
        internal static string App(string prova) { string v; return App(prova, out v); }
        static string App(string prova, out string versione)
        {
            var cartelle = new List<string>(); string scritta = ""; const string via = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\", vecchia = "d074f30d-5f88-5885-b075-be1348cc7676";
            if (prova != "") cartelle.Add(Path.Combine(prova, "opencode-app"));
            else
            {
                foreach (var radice in new[] { Registry.CurrentUser, Registry.LocalMachine })
                    foreach (var nome in new[] { via + "ai.opencode.desktop", via + vecchia, @"Software\" + vecchia })
                        using (var k = radice.OpenSubKey(nome)) if (k != null) { cartelle.Add(Convert.ToString(k.GetValue("InstallLocation")).Trim().Trim('"')); if (scritta == "" && nome.EndsWith("ai.opencode.desktop")) scritta = Convert.ToString(k.GetValue("DisplayVersion")); }
                cartelle.Add(Casa(Environment.SpecialFolder.LocalApplicationData, @"Programs\ai.opencode.desktop"));
            }
            string f = cartelle.Where(d => d != "" && d.IndexOfAny(Path.GetInvalidPathChars()) < 0).SelectMany(d => new[] { Path.Combine(d, AppNuova), Path.Combine(d, "OpenCode.exe") }).FirstOrDefault(File.Exists) ?? "";
            // il programma nuovo dichiara una versione che non è la sua: quella giusta la scrive il suo installatore
            versione = f == "" ? "" : f.EndsWith(AppNuova) ? scritta : FileVersionInfo.GetVersionInfo(f).FileVersion ?? "";
            return f;
        }
        const string AppNuova = "opencode-desktop.exe";
        static readonly string[] Terminale = { @"%APPDATA%\npm\opencode.cmd", @"%USERPROFILE%\.opencode\bin\opencode.exe", @"%LOCALAPPDATA%\Microsoft\WinGet\Links\opencode.exe", @"%LOCALAPPDATA%\Microsoft\WinGet\Packages\Anomaly.OpenCode_*\opencode.exe",
            @"%USERPROFILE%\.bun\bin\opencode.exe", @"%USERPROFILE%\scoop\shims\opencode.exe", @"%ProgramData%\chocolatey\bin\opencode.exe", "PATH:opencode" };
        string segno = ""; bool chiede;
        void Cerca()
        {
            if (chiede || (DateTime.Now - cercatoAlle).TotalSeconds < (eseguibile == "" ? 10 : 60)) return;
            cercatoAlle = DateTime.Now; string f = "", v = "";
            try
            {
                f = App(casaProva, out v);
                if (f == "")
                {
                    f = (casaProva != "" ? new[] { "exe", "cmd" }.Select(e => Path.Combine(casaProva, @"bin\opencode." + e)).Where(File.Exists) : Terminale.SelectMany(Altri.Trova)).FirstOrDefault() ?? "";
                    // quello di npm scrive la versione nel suo pacchetto, che dalla 2 ha un altro nome
                    var pacco = f.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ? Regex.Match(File.ReadAllText(f), @"node_modules\\(@opencode\\cli|opencode-ai)\\") : Match.Empty;
                    if (pacco.Success) { string j = Path.Combine(Path.GetDirectoryName(f), "node_modules", pacco.Groups[1].Value, "package.json"); if (File.Exists(j)) v = Json.Testo(Json.Leggi(File.ReadAllText(j)), "version"); }
                    string ora = f == "" ? "" : f + File.GetLastWriteTimeUtc(f).Ticks;
                    if (f != "" && v == "")
                    {
                        if (ora == segno) return;
                        chiede = true;                                   // gli altri la dicono solo se glielo si chiede: in disparte, può servire qualche secondo
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            string n = ""; try { n = Regex.Match(Altri.Uscita(f, "--version", null, 30000), @"\d+\.\d+\.\d+").Value; } catch (System.ComponentModel.Win32Exception) { } catch (InvalidOperationException) { } catch (IOException) { }
                            lock (chiave) { eseguibile = f; versione = n; segno = ora; chiede = false; }
                        });
                        return;
                    }
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            eseguibile = f; versione = v; segno = "";
        }

        static string Firma(string f) { var i = new FileInfo(f); return i.Exists ? i.LastWriteTimeUtc.Ticks + "/" + i.Length : "-"; }
        static string Testo(string f) { Encoding c; return string.Join("\n", Configurazione.Righe(f, out c).ToArray()); }

        /// Tutto quello che serve alla pagina. null = OpenCode non c'è su questo PC.
        public Dictionary<string, object> Pacco(List<Modello> elenco)
        {
            lock (chiave)
            {
                Cerca(); string f = FileConf; bool esiste = File.Exists(f);
                if (!esiste && eseguibile == "") return null;
                string ora = string.Join("|", new[] { f, Firma(f), Firma(FileFunzioni), versione, guasto, fatte.Count.ToString(), Nodo(), BrowserPronto().ToString() }.Concat(elenco.Select(m => m.Id + "=" + m.Contesto + m.Vista)).ToArray());
                if (ora == firma && pronto != null) return pronto;
                var r = new Dictionary<string, object> { { "nome", "OpenCode" }, { "versione", versione }, { "guasto", guasto }, { "annulla", fatte.Count > 0 ? fatte.Peek().Cosa : "" } };
                try
                {
                    Apri(esiste ? Testo(f) : "{}", elenco);
                    r["subito"] = due; r["modelli"] = due ? Squadra() : new object[0]; r["browserPronto"] = BrowserPronto(); r["gruppi"] = Gruppi(); r["visti"] = DiQui().Count(x => !x.Spento);
                    r["controlli"] = Controlli().Select(c => new Dictionary<string, object> { { "k", c.K }, { "testo", c.Testo }, { "tasto", c.Tasto } }).ToArray();
                }
                catch (InvalidDataException e) { r["illeggibile"] = "Il file di OpenCode ha un errore alla " + e.Message + ". Finché c'è, non lo tocco."; }
                catch (DecoderFallbackException) { r["illeggibile"] = "Il file di OpenCode non è in formato UTF-8: non lo tocco."; }
                catch (UnauthorizedAccessException) { r["illeggibile"] = "Windows non mi lascia leggere il file di OpenCode."; }
                catch (IOException) { return pronto; }                // lo sta scrivendo un altro programma: riprovo al prossimo giro
                firma = ora; return pronto = r;
            }
        }

        void Apri(string testo, List<Modello> elenco)
        {
            doc = new Jsonc(testo); modelli = elenco; ApriFunzioni();
            if (doc.Radice.Tipo != 'o') throw new InvalidDataException("riga 1: manca la parentesi { iniziale");
            int v; int.TryParse(versione.Split('.')[0], out v);
            // se la versione non si sa, si scrive nella forma vecchia: la capiscono tutte
            due = v >= 2 || eseguibile.EndsWith(AppNuova, StringComparison.OrdinalIgnoreCase) || v == 0 && new[] { "providers", "permissions", "agents", "commands", "plugins", "snapshots", "update", "media" }.Any(k => doc.Radice[k] != null);
        }

        // ---------- modelli di questo llama.cpp dentro OpenCode ----------

        /// Un modello scritto nel file: sezione, collegamento, nome della voce e contenuto.
        class Scritto
        {
            public string[] Via; public Nodo N;
            public string[] Sotto(params string[] altro) { return Via.Concat(altro).ToArray(); }
            public string Nome { get { string n = N.T("name"); return n == "" ? Configurazione.Bello(Via[3]) : n; } }
            public string Id { get { string n = N.T("modelID"); if (n == "") n = N.T("id"); return n == "" ? Via[3] : n; } }
            public bool Spento { get { return N.B("disabled") == true; } }
        }
        List<Scritto> Tutti()
        {
            var r = new List<Scritto>();
            foreach (var s in new[] { "providers", "provider" })
                if (doc.Radice[s] != null) foreach (var f in doc.Radice[s].Validi)
                    if (f.Val["models"] != null) foreach (var m in f.Val["models"].Validi)
                        if (m.Val.Tipo == 'o') r.Add(new Scritto { Via = new[] { s, f.Nome, "models", m.Nome }, N = m.Val });
            return r;
        }
        /// I collegamenti che portano a questo llama.cpp: sezione e nome.
        List<string[]> Collegati()
        {
            var r = new List<string[]>();
            foreach (var s in new[] { "providers", "provider" })
                if (doc.Radice[s] != null) foreach (var f in doc.Radice[s].Validi)
                {
                    Uri u; string via = new[] { f.Val.T("settings", "baseURL"), f.Val.T("options", "baseURL"), f.Val.T("api") }.FirstOrDefault(x => x != "");
                    if (Uri.TryCreate(via, UriKind.Absolute, out u) && u.Port == porta && (u.IsLoopback || u.Host == "0.0.0.0")) r.Add(new[] { s, f.Nome });
                }
            return r;
        }
        List<Scritto> DiQui() { var c = Collegati(); return Tutti().Where(m => c.Any(x => x[0] == m.Via[0] && x[1] == m.Via[1])).ToList(); }

        internal static long Contesto(Modello m) { return m.Contesto > 0 ? m.Contesto : Gguf.Leggi(m.File).Contesto; }
        internal static long Uscita(long contesto) { return Math.Max(1024, Math.Min(32768, contesto / 4)); }

        static Dictionary<string, object> Nuovo(Modello m, bool nativa, bool strumenti = true, bool immagini = true)
        {
            var entra = m.Vista && immagini ? new object[] { "text", "image" } : new object[] { "text" }; var esce = new object[] { "text" };
            var r = new Dictionary<string, object> { { "name", m.Nome } };
            if (nativa) r["capabilities"] = new Dictionary<string, object> { { "tools", strumenti }, { "input", entra }, { "output", esce } };
            else { r["tool_call"] = strumenti; r["modalities"] = new Dictionary<string, object> { { "input", entra }, { "output", esce } }; }
            long c = Contesto(m);
            if (c > 0) r["limit"] = new Dictionary<string, object> { { "context", c }, { "output", Uscita(c) } };
            return r;
        }

        public string ChiaveDi(string id, List<Modello> elenco, bool soloAttivo = false)
        {
            lock (chiave) { Cerca(); Apri(File.Exists(FileConf) ? Testo(FileConf) : "{}", elenco); var x = DiQui().FirstOrDefault(y => y.Id == id && (!soloAttivo || !y.Spento)); return x == null ? "" : Chiave(x) + ":"; }
        }

        // ---------- controlli: cose che non tornano, con il rimedio ----------

        class Controllo { public string K, Testo, Tasto, Fatto; public Action Rimedio; }

        List<Controllo> Controlli()
        {
            var r = new List<Controllo>(); var qui = DiQui(); var collegati = Collegati();
            if (collegati.Count == 0 && modelli.Count > 0)
                r.Add(new Controllo { K = "collega", Tasto = "Collega", Fatto = "collegato a llama.cpp", Rimedio = Collega,
                    Testo = "OpenCode non è collegato a questo llama.cpp. Posso aggiungerlo con " + (modelli.Count == 1 ? "il suo modello." : "i suoi " + modelli.Count + " modelli.") });
            var mancano = modelli.Where(m => !qui.Any(x => x.Id == m.Id)).ToList();
            if (collegati.Count > 0 && mancano.Count > 0)
            {
                var c = collegati[0];
                r.Add(new Controllo { K = "mancano", Tasto = "Aggiungi", Fatto = mancano.Count == 1 ? "aggiunto " + mancano[0].Nome : "aggiunti " + mancano.Count + " modelli",
                    Testo = (mancano.Count == 1 ? "OpenCode non conosce questo modello: " : "OpenCode non conosce questi modelli: ") + string.Join(", ", mancano.Select(m => m.Nome).ToArray()) + ".",
                    Rimedio = () => { foreach (var m in mancano) doc.Metti(Nuovo(m, c[0] == "providers"), c[0], c[1], "models", m.Id); } });
            }
            foreach (var y in qui.Where(y => !y.Spento))
            {
                var x = y; var m = modelli.FirstOrDefault(z => z.Id == x.Id);
                if (m == null)
                {
                    if (modelli.Count > 0 && x.Via[0] == "providers")
                        r.Add(new Controllo { K = "sparito:" + x.Via[3], Tasto = "Nascondi", Fatto = "nascosto " + x.Nome, Rimedio = () => doc.Metti(true, x.Sotto("disabled")),
                            Testo = x.Nome + " non è più fra i modelli di llama.cpp: se lo scegli, OpenCode dà errore." });
                    continue;
                }
                long vero = Contesto(m), detto = (long)x.N.N("limit", "context");
                if (vero == 0 || detto == vero) continue;
                r.Add(new Controllo { K = "contesto:" + x.Via[3], Tasto = "Allinea", Fatto = "allineato " + x.Nome + " a " + Cifra(vero) + " token",
                    Testo = x.Nome + ". " + (detto == 0 ? "OpenCode non sa quanto può tenere a mente (" + Cifra(vero) + " token), quindi non riassume in tempo le chat lunghe."
                        : detto > vero ? "OpenCode crede che tenga a mente " + Cifra(detto) + " token, ma llama.cpp gliene dà " + Cifra(vero) + ". Le chat lunghe si bloccherebbero."
                        : "OpenCode ne usa solo una parte: " + Cifra(detto) + " token su " + Cifra(vero) + "."),
                    Rimedio = () =>
                    {
                        doc.Metti(vero, x.Sotto("limit", "context"));
                        double esce = doc.Radice.Vai(x.Via).N("limit", "output");
                        if (esce == 0 || esce > vero / 2) doc.Metti(Uscita(vero), x.Sotto("limit", "output"));      // una risposta non può occupare tutta la memoria
                    } });
            }
            Doppioni(doc.Radice, new string[0], r);
            if (!due) return r;
            foreach (var v in new[] { "compaction.prune", "compaction.tail_turns", "logLevel", "server", "subagent_depth" })
            {
                var via = v.Split('.'); if (doc.Radice.Vai(via) == null) continue;
                string nome = "la voce «" + via[via.Length - 1] + "»";
                r.Add(new Controllo { K = "vecchia:" + v, Tasto = "Togli", Fatto = "tolta " + nome, Testo = "L" + nome.Substring(1) + " non ha più effetto da OpenCode 2 in poi.", Rimedio = () =>
                {
                    doc.Togli(false, via);
                    if (via.Length > 1 && doc.Radice[via[0]].Membri.Count == 0) doc.Togli(false, via[0]);
                } });
            }
            if (!Regole().Any(x => x.Riguarda("external_directory")))
                r.Add(new Controllo { K = "fuori", Tasto = "Fai chiedere", Fatto = "chiede prima di uscire dal progetto", Rimedio = () => Permesso("external_directory", "ask"),
                    Testo = "OpenCode può leggere e modificare anche fuori dalla cartella del progetto, senza chiedere. Prima della versione 2 chiedeva." });
            return r;
        }
        internal static string Cifra(double n) { return n.ToString("#,0", CultureInfo.GetCultureInfo("it-IT")); }

        void Doppioni(Nodo n, string[] via, List<Controllo> r)
        {
            foreach (var g in n.Membri.GroupBy(m => m.Nome).Where(g => g.Count() > 1))
            {
                var qui = via.Concat(new[] { g.Key }).ToArray(); int volte = g.Count();
                bool ordine = qui.Contains("permission");                // qui conta anche l'ordine delle voci: meglio non toccarle
                r.Add(new Controllo { K = "doppio:" + string.Join("/", qui), Tasto = ordine ? "" : volte == 2 ? "Togli la prima" : "Togli le altre", Fatto = "tolto il doppione di «" + g.Key + "»",
                    Testo = "«" + g.Key + "» è scritto " + (volte == 2 ? "due" : volte.ToString()) + " volte: vale solo l'ultima.",
                    Rimedio = ordine ? (Action)null : () => { for (int i = 1; i < volte; i++) doc.Togli(true, qui); } });
            }
            foreach (var m in n.Validi) Doppioni(m.Val, via.Concat(new[] { m.Nome }).ToArray(), r);
            for (int i = 0; i < n.Voci.Count; i++) Doppioni(n.Voci[i], via.Concat(new[] { i.ToString() }).ToArray(), r);
        }

        void Collega() { CollegaElenco(modelli, true, true); }
        void CollegaElenco(IEnumerable<Modello> scelti, bool strumenti, bool immagini)
        {
            string via = "http://127.0.0.1:" + porta + "/v1", dove = due ? "providers" : "provider", nome = "llamacpp";
            while (doc.Radice.Vai(dove, nome) != null) nome += "-locale";
            var dati = new Dictionary<string, object> { { "name", "llama.cpp" }, { due ? "package" : "npm", (due ? "aisdk:" : "") + "@ai-sdk/openai-compatible" },
                { due ? "settings" : "options", new Dictionary<string, object> { { "baseURL", via } } }, { "models", scelti.ToDictionary(m => m.Id, m => (object)Nuovo(m, due, strumenti, immagini)) } };
            if (doc.Radice["$schema"] == null) doc.Aggiungi(new string[0], "$schema", "https://opencode.ai/config.json", true);
            doc.Metti(dati, dove, nome);
        }

        // ---------- permessi ----------

        class Regola
        {
            public string Azione, Risorsa, Effetto; public string[] Via;      // Via = dove si cambia l'effetto
            public bool Riguarda(string k) { return Regex.IsMatch(k, "^" + Regex.Escape(Azione).Replace(@"\*", ".*").Replace(@"\?", ".") + "$"); }
            public bool Generale { get { return Risorsa == "*" || Risorsa == "**"; } }
        }
        static string Attuale(string azione) { return azione == "bash" ? "shell" : azione == "task" ? "subagent" : azione == "write" || azione == "patch" ? "edit" : azione; }

        /// Tutte le regole nell'ordine in cui OpenCode le legge. Vince l'ultima che corrisponde.
        List<Regola> Regole()
        {
            var r = new List<Regola>(); Nodo t = doc.Radice["tools"], p = doc.Radice["permission"], e = doc.Radice["permissions"];
            if (t != null) foreach (var m in t.Validi) if (m.Val.Tipo == 'b') r.Add(new Regola { Azione = Attuale(m.Nome), Risorsa = "*", Effetto = m.Val.Testo == "true" ? "allow" : "deny" });
            if (p != null && p.Tipo == 's') r.Add(new Regola { Azione = "*", Risorsa = "*", Effetto = p.Testo, Via = new[] { "permission" } });
            else if (p != null) foreach (var m in p.Validi)
            {
                if (m.Val.Tipo == 's') r.Add(new Regola { Azione = Attuale(m.Nome), Risorsa = "*", Effetto = m.Val.Testo, Via = new[] { "permission", m.Nome } });
                else foreach (var x in m.Val.Validi) r.Add(new Regola { Azione = Attuale(m.Nome), Risorsa = x.Nome, Effetto = x.Val.Testo, Via = new[] { "permission", m.Nome, x.Nome } });
            }
            if (e != null) for (int i = 0; i < e.Voci.Count; i++) r.Add(new Regola { Azione = e.Voci[i].T("action"), Risorsa = e.Voci[i].T("resource"), Effetto = e.Voci[i].T("effect"), Via = new[] { "permissions", i.ToString(), "effect" } });
            return r;
        }
        /// La regola generale per un'azione (può mancare) e le eccezioni che la seguono.
        Regola Generale(string k, out List<Regola> eccezioni)
        {
            var tutte = Regole(); int i = tutte.FindLastIndex(x => x.Generale && x.Riguarda(k));
            eccezioni = tutte.Skip(i + 1).Where(x => x.Riguarda(k)).ToList();
            return i < 0 ? null : tutte[i];
        }
        string Effetto(Regola g, string k) { return g != null ? g.Effetto : !due && k == "external_directory" ? "ask" : "allow"; }

        /// Cambia la regola generale. Le eccezioni già scritte continuano a valere.
        void Permesso(string k, string effetto)
        {
            if (!new[] { "allow", "ask", "deny" }.Contains(effetto)) throw new InvalidDataException("scelta non valida");
            List<Regola> prima, dopo; var g = Generale(k, out prima);
            Nodo p = doc.Radice["permission"], e = doc.Radice["permissions"]; string vecchia = k == "shell" ? "bash" : k;
            if (g != null && g.Azione == k && g.Via != null) doc.Metti(effetto, g.Via);
            else if (e != null || p == null && due)
            {
                var regola = new Dictionary<string, object> { { "action", k }, { "resource", "*" }, { "effect", effetto } };
                if (e == null) doc.Metti(new object[0], "permissions");
                doc.Aggiungi(new[] { "permissions" }, g != null && g.Via != null && g.Via[0] == "permissions" ? int.Parse(g.Via[1]) + 1 : 0, regola);
            }
            else if (p == null) doc.Metti(effetto, "permission", vecchia);
            else if (p.Tipo == 's') doc.Metti(new Dictionary<string, object> { { "*", p.Testo }, { vecchia, effetto } }, "permission");
            else if (p[vecchia] != null && p[vecchia].Tipo == 'o') doc.Aggiungi(new[] { "permission", vecchia }, "*", effetto, true);
            else doc.Aggiungi(new[] { "permission" }, vecchia, effetto, false);

            // controprova: la regola generale è quella chiesta e le eccezioni sono le stesse di prima
            g = Generale(k, out dopo); Func<Regola, string> firma = x => x.Azione + " " + x.Risorsa + " " + x.Effetto;
            if (Effetto(g, k) != effetto || !dopo.Select(firma).SequenceEqual(prima.Select(firma))) throw new InvalidDataException("le regole di questo file sono intrecciate, questa va cambiata a mano");
        }

        // ---------- strumenti MCP ----------

        class Strumento { public string Nome, Cosa; public bool Acceso, Nativo; }
        List<Strumento> Strumenti()
        {
            var r = new List<Strumento>(); var mcp = doc.Radice["mcp"]; if (mcp == null) return r;
            var tutti = mcp.Validi.Where(x => x.Nome != "servers" && x.Nome != "timeout").Select(x => new { M = x, Nativo = false });
            if (mcp["servers"] != null) tutti = mcp["servers"].Validi.Select(x => new { M = x, Nativo = true }).Concat(tutti);
            foreach (var x in tutti.Where(x => x.M.Val["type"] != null))
            {
                // si mostra solo il nome del programma: negli altri argomenti può esserci una chiave
                var n = x.M.Val; Uri u; string cosa = "";
                if (n["command"] != null) cosa = string.Join(" ", n["command"].Voci.Select(y => y.Testo).Where(y => y != "-y").TakeWhile(y => !y.StartsWith("-") && !y.Contains("=") && !y.Contains("://") && y.Length < 120).Select(y => y.Contains(":") ? Path.GetFileName(y.Replace('/', '\\')) : y).Take(2).ToArray());
                else if (Uri.TryCreate(n.T("url"), UriKind.Absolute, out u)) cosa = u.Host;
                r.Add(new Strumento { Nome = x.M.Nome, Cosa = cosa, Nativo = x.Nativo, Acceso = x.Nativo ? n.B("disabled") != true : n.B("enabled") != false });
            }
            return r;
        }

        // ---------- voci della pagina ----------

        internal static Dictionary<string, object> Voce(string k, string tipo, string nome, string sotto, object valore, string spiega, params string[] scelte)
        {
            return new Dictionary<string, object> { { "k", k }, { "tipo", tipo }, { "nome", nome }, { "sotto", sotto }, { "valore", valore }, { "spiega", spiega },
                { "scelte", Enumerable.Range(0, scelte.Length / 2).Select(i => new[] { scelte[2 * i], scelte[2 * i + 1] }).ToArray() } };
        }
        internal static Dictionary<string, object> Gruppo(string titolo, string spiega, IEnumerable<object> voci) { return new Dictionary<string, object> { { "titolo", titolo }, { "spiega", spiega }, { "voci", voci.ToArray() } }; }
        internal static object Extra(Dictionary<string, object> g) { g["extra"] = true; return g; }            // sta sotto "Altre impostazioni"
        internal static string Innocuo(string t) { return Registro.Pulisci(t).Replace("&", "&amp;").Replace("<", "&lt;"); }

        internal static readonly string[][] Permessi = {
            new[] { "edit", "Modifica i file", "Creare, cambiare e cancellare file del progetto." },
            new[] { "shell", "Esegue comandi", "Lanciare programmi dal terminale: prove, installazioni, git. È il permesso più potente: un comando può fare tutto quello che puoi fare tu." },
            new[] { "external_directory", "Esce dal progetto", "Leggere e scrivere file in altre cartelle del PC." },
            new[] { "webfetch", "Apre pagine web", "Scaricare il testo di una pagina. Quello che c'è scritto entra nella chat e può influenzare il modello." },
            new[] { "websearch", "Cerca sul web", "Usare un motore di ricerca. Le parole cercate escono dal tuo PC." } };
        static readonly string[] Tagli = { "200/8192", "Corto", "400/16384", "Medio", "1000/32768", "Lungo", "2000/51200", "Tutto" };

        object[] Gruppi()
        {
            var r = new List<object>(); var radice = doc.Radice; var vuoto = new string[0];

            // modello iniziale
            string ora = radice.T("model", "providerID") != "" ? radice.T("model", "providerID") + "/" + radice.T("model", "model") : radice.T("model");
            var scelte = Tutti().Where(m => !m.Spento || m.Via[1] + "/" + m.Via[3] == ora).SelectMany(m => new[] { m.Via[1] + "/" + m.Via[3], m.Nome }).ToList();
            if (!scelte.Where((x, i) => i % 2 == 0).Contains(ora)) scelte.InsertRange(0, new[] { ora, ora == "" ? "Decide OpenCode" : ora });
            var voci = new List<object> { Voce("modello", "elenco", "Modello iniziale", "", ora, "<b>Il modello con cui si apre una sessione nuova.</b> Le sessioni già aperte tengono il loro. llama.cpp lo carica da solo alla prima richiesta.", scelte.ToArray()) };
            r.Add(Extra(Gruppo("", "", voci)));

            // strumenti
            var mcp = Strumenti();
            if (mcp.Count > 0) r.Add(Gruppo("I tuoi strumenti (MCP)", "<b>Quelli che hai aggiunto tu, per tutti i modelli insieme.</b><br><b>Cosa cambia:</b> quelli accesi occupano un po' di memoria della chat, anche se non li usi. Con un modello locale conviene tenere solo quelli che servono.",
                mcp.Select(x => (object)Voce("mcp:" + x.Nome, "leva", x.Nome, x.Cosa, x.Acceso, ""))));

            // permessi
            bool proprie = new[] { "agents", "agent", "mode" }.Any(s => radice[s] != null && radice[s].Validi.Any(a => a.Val["permissions"] != null || a.Val["permission"] != null));
            r.Add(Gruppo("Cosa può fare da solo", "<b>Sì:</b> lo fa subito. <b>Chiede:</b> si ferma e aspetta il tuo ok. <b>No:</b> non può farlo.<br>Lo fa rispettare OpenCode, non il modello: vale anche se il modello ignora le istruzioni." + (proprie ? "<br>Alcuni agenti hanno regole proprie, che vincono su queste." : ""), Permessi.Select(x =>
            {
                List<Regola> ecc; var g = Generale(x[0], out ecc);
                Func<string, string, string> lista = (titolo, eff) => { var l = ecc.Where(y => y.Effetto == eff).Select(y => Innocuo(y.Risorsa)).ToArray(); return l.Length == 0 ? "" : "<br><b>" + titolo + ":</b> " + string.Join(", ", l); };
                return (object)Voce("permesso:" + x[0], "tre", x[1], ecc.Count == 0 ? "" : ecc.Count == 1 ? "con un'eccezione" : "con " + ecc.Count + " eccezioni", Effetto(g, x[0]),
                    x[2] + (ecc.Count == 0 ? "" : "<br>Nel file ci sono eccezioni, che continuano a valere." + lista("Sempre sì", "allow") + lista("Chiede", "ask") + lista("Mai", "deny")), "allow", "Sì", "ask", "Chiede", "deny", "No");
            })));

            // chat lunghe
            double righe = radice.N("tool_output", "max_lines"), byt = radice.N("tool_output", "max_bytes"), tieni = radice.N("compaction", "keep", "tokens");
            if (tieni == 0) tieni = radice.N("compaction", "preserve_recent_tokens"); if (tieni == 0) tieni = 15000;
            string taglio = (righe > 0 ? righe : 2000) + "/" + (byt > 0 ? byt : 51200);
            voci = new List<object> { Voce("riassunto", "leva", "Riassume quando la memoria è quasi piena", "", radice.B("compaction", "auto") != false, "<b>Sostituisce la parte vecchia della chat con un riassunto</b> e continua.<br><b>Cosa cambia:</b> se lo spegni, una chat lunga si ferma quando il contesto è pieno.") };
            if (due) voci.Add(Voce("tieni", "elenco", "Parte recente tenuta intera", "", tieni.ToString(CultureInfo.InvariantCulture), "<b>Quando riassume, gli ultimi token restano parola per parola.</b><br><b>Cosa cambia:</b> tenerne di più conserva meglio i dettagli, ma lascia meno posto per continuare. Con un contesto piccolo conviene tenerne pochi.",
                new[] { 5000, 10000, 15000, 25000, 40000, tieni }.Distinct().OrderBy(x => x).SelectMany(x => new[] { x.ToString(CultureInfo.InvariantCulture), Cifra(x) + " token" }).ToArray()));
            voci.Add(Voce("taglio", "elenco", "Testo tenuto da ogni comando", "", taglio, "<b>Quanto testo entra nella chat quando OpenCode lancia un comando.</b> Il resto va in un file.<br><b>Cosa cambia:</b> più corto lascia spazio al lavoro vero e fa rispondere prima un modello locale. Troppo corto può nascondergli un errore.<br>Corto: 200 righe. Medio: 400. Lungo: 1.000. Tutto: 2.000, il valore normale di OpenCode.",
                (Tagli.Contains(taglio) ? vuoto : new[] { taglio, "Tuo, " + Cifra(righe > 0 ? righe : 2000) + " righe" }).Concat(Tagli).ToArray()));
            r.Add(Extra(Gruppo("Conversazioni lunghe", "", voci)));

            // modelli in elenco
            voci = DiQui().Where(m => m.Via[0] == "providers").Select(m => (object)Voce("mostra:" + m.Via[1] + "/" + m.Via[3], "leva", m.Nome, m.N.N("limit", "context") > 0 ? "Contesto " + Cifra(m.N.N("limit", "context")) : "", !m.Spento, "")).ToList();
            if (voci.Count > 0) r.Add(Extra(Gruppo("Modelli in elenco", "<b>I modelli che OpenCode ti fa scegliere.</b> Spegnerne uno lo toglie solo dall'elenco: il file del modello e llama.cpp non cambiano.", voci)));

            // altro
            voci = new List<object> { Voce("annullabile", "leva", "Permette di annullare le modifiche", "", (radice.B("snapshots") ?? radice.B("snapshot")) != false, "<b>Fotografa i file prima di cambiarli</b>, così da OpenCode puoi tornare indietro.<br><b>Cosa cambia:</b> se lo spegni risparmi un po' di disco, ma le modifiche non si annullano più.") };
            var formato = radice["formatter"];
            if (due && (formato == null || formato.Tipo == 'b')) voci.Add(Voce("formato", "leva", "Riordina il codice dopo ogni modifica", "", radice.B("formatter") == true, "<b>Passa i file modificati dal programma che sistema spazi e rientri</b>, se il progetto ne ha uno."));
            string cond = radice.T("share"); if (cond == "") cond = radice.B("autoshare") == true ? "auto" : "manual";
            voci.Add(Voce("condivide", "elenco", "Chat pubblicate su internet", "", cond, "<b>OpenCode può mettere una chat su una pagina web</b>, visibile a chi ha il link.<br>Solo se lo chiedo: serve un tuo comando. Mai: non si può nemmeno chiedere.", "disabled", "Mai", "manual", "Solo se lo chiedo", "auto", "Sempre"));
            string agg = radice.T("update"); var v1 = radice["autoupdate"];
            if (agg == "") agg = v1 == null || v1.Tipo == 's' ? "notify" : v1.Testo == "false" ? "disable" : "auto";
            if (due) voci.Add(Voce("aggiorna", "elenco", "Aggiornamenti di OpenCode", "", agg, "Cosa fa quando esce una versione nuova.", "notify", "Avvisa", "auto", "Da solo", "disable", "Non controlla"));
            r.Add(Extra(Gruppo("Altro", "", voci)));
            return r.ToArray();
        }

        // ---------- modifiche ----------

        /// Applica una voce della pagina. Restituisce cosa è cambiato, vuoto se niente.
        public string Cambia(string k, object valore, List<Modello> elenco, out string copia)
        {
            lock (chiave)
            {
                guasto = copia = "";
                try
                {
                    Cerca(); string f = FileConf; bool esiste = File.Exists(f);
                    if (k == "annulla") return Annulla(f);
                    string prima = esiste ? Testo(f) : "{}";
                    Apri(prima, elenco);
                    string funz = Json.Scrivi(funzioni), cosa = Applica(k, valore), nuove = Json.Scrivi(funzioni); var fatta = new Fatta { Cosa = cosa };
                    try
                    {
                        if (nuove != funz)
                        {
                            Directory.CreateDirectory(CartellaAggancio);
                            string js = Path.Combine(CartellaAggancio, "index.js"), plugin = Testo(Aggancio);
                            string vecchio = File.Exists(js) ? Testo(js) : null;
                            if (vecchio != null && vecchio != plugin)
                                throw new InvalidDataException("index.js appartiene a un altro programma");
                            if (vecchio != plugin)
                            {
                                Sostituisci(js, plugin, vecchio);
                                fatta.File.Add(new[] { js, vecchio, plugin });
                            }
                            Sostituisci(FileFunzioni, nuove, testoFunzioni);
                            fatta.File.Add(new[] { FileFunzioni, testoFunzioni, nuove });
                        }
                        if (doc.Testo != prima)
                        {
                            if (!esiste) { Directory.CreateDirectory(cartella); Sostituisci(f, doc.Testo, null); }
                            else copia = Scrivi(f, doc.Testo, prima);
                            fatta.File.Add(new[] { f, esiste ? prima : null, doc.Testo });
                        }
                    }
                    catch
                    {
                        Ripristina(fatta);
                        throw;
                    }
                    if (fatta.File.Count == 0) return "";
                    fatte.Push(fatta); return cosa;
                }
                catch (Exception e)
                {
                    if (!(e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is DecoderFallbackException)) throw;
                    guasto = "Modifica non riuscita: " + e.Message.TrimEnd('.') + ".";
                    return "";
                }
            }
        }
        static string Scrivi(string f, string testo, string atteso) { Encoding c; Configurazione.Righe(f, out c); return Configurazione.Scrivi(f, new List<string> { testo }, c, false, atteso); }

        string Annulla(string f)
        {
            if (fatte.Count == 0) return "";
            var u = fatte.Peek();
            if (u.File.Any(x => !File.Exists(x[0]) || Testo(x[0]) != x[2])) { fatte.Clear(); throw new InvalidDataException("il file è stato cambiato anche da un altro programma, quindi non torno indietro"); }
            Ripristina(u);
            fatte.Pop(); return "annullato «" + u.Cosa + "»";
        }
        void Ripristina(Fatta u)
        {
            foreach (var x in u.File.AsEnumerable().Reverse())
            {
                if (!File.Exists(x[0]) || Testo(x[0]) != x[2]) throw new InvalidDataException("il file è stato cambiato anche da un altro programma, quindi non torno indietro");
                if (x[1] == null) File.Delete(x[0]);
                else if (Path.GetDirectoryName(x[0]) == CartellaAggancio) Sostituisci(x[0], x[1], x[2]);
                else Scrivi(x[0], x[1], x[2]);
            }
        }
        internal static void Sostituisci(string f, string testo, string atteso)
        {
            string nuovo = f + "." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(nuovo, testo, new UTF8Encoding(false));
                if (atteso == null) File.Move(nuovo, f);
                else
                {
                    if (Testo(f) != atteso) throw new InvalidDataException("il file è stato cambiato anche da un altro programma");
                    File.Replace(nuovo, f, null);
                }
            }
            finally { if (File.Exists(nuovo)) File.Delete(nuovo); }
        }

        string Applica(string k, object v)
        {
            string t = Convert.ToString(v, CultureInfo.InvariantCulture); bool si = v is bool && (bool)v; string sn = si ? " acceso" : " spento";
            int punti = k.IndexOf(':'); string cosa = punti < 0 ? k : k.Substring(0, punti), chi = punti < 0 ? "" : k.Substring(punti + 1);
            switch (cosa)
            {
                case "immagini": case "video": case "browser": case "ricerca": case "manuali": case "ragiona": case "aiutanti": return Funzione(cosa, chi, si);
                case "daHub":
                    var scelto = modelli.FirstOrDefault(z => z.Id == chi);
                    if ((eseguibile == "" && !File.Exists(FileConf)) || scelto == null || DiQui().Any(x => x.Id == chi)) return "";
                    bool strumenti = Json.Si(v, "strumenti"), immagini = Json.Si(v, "immagini");
                    var link = Collegati().FirstOrDefault();
                    if (link == null) CollegaElenco(new[] { scelto }, strumenti, immagini);
                    else
                    {
                        if (doc.Radice.Vai(link[0], link[1], "models", chi) != null) return "";
                        doc.Metti(Nuovo(scelto, link[0] == "providers", strumenti, immagini), link[0], link[1], "models", chi);
                    }
                    return "aggiunto " + scelto.Nome;
                case "copia": return Copia(chi);
                case "rimedio":
                    var c = Controlli().FirstOrDefault(x => x.K == chi);
                    if (c == null || c.Rimedio == null) return "";
                    c.Rimedio(); return c.Fatto;
                case "tutto":
                    int n = 0; Controllo primo;                           // uno alla volta, rileggendo: un rimedio può rendere inutile il successivo
                    while (n < 60 && (primo = Controlli().FirstOrDefault(x => x.Rimedio != null)) != null) { string prima = doc.Testo; primo.Rimedio(); if (doc.Testo == prima) break; n++; }
                    return n == 1 ? "sistemata una cosa" : "sistemate " + n + " cose";
                case "modello":
                    if (t == "") return "";
                    doc.Metti(t, "model"); return "modello iniziale " + t.Substring(t.IndexOf('/') + 1);
                case "mostra":
                    var m = Tutti().FirstOrDefault(x => x.Via[0] == "providers" && x.Via[1] + "/" + x.Via[3] == chi);
                    if (m == null) return "";
                    if (si) doc.Togli(false, m.Sotto("disabled")); else doc.Metti(true, m.Sotto("disabled"));
                    return m.Nome + (si ? " di nuovo in elenco" : " tolto dall'elenco");
                case "mcp":
                    var s = Strumenti().FirstOrDefault(x => x.Nome == chi); if (s == null) return "";
                    if (s.Nativo) doc.Metti(!si, "mcp", "servers", chi, "disabled"); else doc.Metti(si, "mcp", chi, "enabled");
                    foreach (var f in Json.Ogg(Json.Val(funzioni, "server")).Keys.ToList()) MettiServer(f);       // se era lo strumento del browser, le scelte per modello lo seguono
                    return chi + sn;
                case "permesso":
                    var p = Permessi.FirstOrDefault(x => x[0] == chi); if (p == null) return "";
                    Permesso(chi, t); return char.ToLower(p[1][0]) + p[1].Substring(1) + ": " + (t == "allow" ? "sì" : t == "ask" ? "chiede" : "no");
                case "riassunto": doc.Metti(si, "compaction", "auto"); return "riassunto automatico" + sn;
                case "tieni":
                    long q; if (!long.TryParse(t, out q) || q <= 0) return "";
                    doc.Metti(q, "compaction", "keep", "tokens"); return "parte recente di " + Cifra(q) + " token";
                case "taglio":
                    int i = Array.IndexOf(Tagli, t); if (i < 0 || i % 2 == 1) return "";
                    doc.Metti(long.Parse(t.Split('/')[0]), "tool_output", "max_lines"); doc.Metti(long.Parse(t.Split('/')[1]), "tool_output", "max_bytes");
                    return "testo dei comandi " + Tagli[i + 1].ToLowerInvariant();
                case "annullabile": doc.Metti(si, !due || doc.Radice["snapshot"] != null && doc.Radice["snapshots"] == null ? "snapshot" : "snapshots"); return "annullare le modifiche" + sn;
                case "formato": doc.Metti(si, "formatter"); return "riordino del codice" + sn;
                case "condivide":
                    if (!new[] { "disabled", "manual", "auto" }.Contains(t)) return "";
                    doc.Metti(t, "share"); return "chat pubblicate " + (t == "disabled" ? "mai" : t == "auto" ? "sempre" : "solo se lo chiedi");
                case "aggiorna":
                    if (!new[] { "disable", "notify", "auto" }.Contains(t)) return "";
                    doc.Metti(t, "update"); return "aggiornamenti: " + (t == "disable" ? "non controlla" : t == "auto" ? "da solo" : "avvisa");
            }
            return "";
        }
    }
}

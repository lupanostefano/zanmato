// Gli altri harness: Claude Code, Codex, GitHub Copilot CLI e Pi. Ognuno ha una ricetta fissa, niente da indovinare.
// Zanmato scrive solo file suoi e li passa al programma quando lo apre: l'uso normale di ognuno resta com'è.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Zanmato
{
    class Altri
    {
        class Ricetta
        {
            public string K, Nome, Pacco, Minima, Provata; public string[] Dove;        // Dove: percorsi con %VARIABILI% e *, il primo che c'è vince
            public int Spazio;                                                          // token occupati prima della prima domanda, misurati
            public string Esegui = "", Versione = ""; public DateTime Firma;
        }
        readonly Ricetta[] tutte = {
            new Ricetta { K = "claude", Nome = "Claude Code", Pacco = "@anthropic-ai/claude-code", Minima = "2.1.257", Provata = "2.1.352", Spazio = 15000, Dove = new[] { @"%USERPROFILE%\.local\bin\claude.exe", @"%APPDATA%\npm\claude.cmd", @"%LOCALAPPDATA%\Microsoft\WinGet\Links\claude.exe", "PATH:claude", @"%APPDATA%\Claude\claude-code\*\claude.exe", @"%LOCALAPPDATA%\Claude-Data\*\claude-code\*\*\claude.exe" } },
            new Ricetta { K = "codex", Nome = "Codex", Pacco = "@openai/codex", Minima = "0.134.0", Provata = "0.179.0", Spazio = 9000, Dove = new[] { @"%APPDATA%\npm\codex.cmd", @"%LOCALAPPDATA%\Microsoft\WinGet\Links\codex.exe", @"%LOCALAPPDATA%\Programs\OpenAI\Codex\bin\codex.exe", "PATH:codex", @"%LOCALAPPDATA%\OpenAI\Codex\bin\*\codex.exe", @"%USERPROFILE%\.vscode\extensions\openai.chatgpt-*\bin\windows-x86_64\codex.exe" } },
            new Ricetta { K = "copilot", Nome = "GitHub Copilot CLI", Pacco = "@github/copilot", Minima = "1.0.100", Provata = "1.0.128", Spazio = 12000, Dove = new[] { @"%APPDATA%\npm\copilot.cmd", @"%LOCALAPPDATA%\Microsoft\WinGet\Links\copilot.exe", "PATH:copilot" } },
            new Ricetta { K = "pi", Nome = "Pi", Pacco = "@earendil-works/pi-coding-agent", Minima = "1.3.0", Provata = "1.10.0", Spazio = 2000, Dove = new[] { @"%APPDATA%\npm\pi.cmd", "PATH:pi" } } };

        readonly Profilo p; readonly Func<List<Modello>> elenco; readonly Action<Exception> guasto; readonly string cartella, fileStato; readonly object chiave = new object();
        Dictionary<string, object> stato; readonly Dictionary<string, Stack<string[]>> fatte = new Dictionary<string, Stack<string[]>>(); readonly Dictionary<string, string> guasti = new Dictionary<string, string>(), firme = new Dictionary<string, string>();
        Ponte ponte; DateTime cercato; int cerca;

        public Altri(Profilo p, Func<List<Modello>> elenco, Action<Exception> guasto)
        {
            this.p = p; this.elenco = elenco; this.guasto = guasto; cartella = Path.Combine(p.Dati, "harness"); fileStato = Path.Combine(cartella, "scelte.json");
            stato = File.Exists(fileStato) ? Json.Ogg(Json.Leggi(File.ReadAllText(fileStato))) : new Dictionary<string, object>();
        }
        public void Ferma() { var x = ponte; if (x != null) x.Ferma(); }
        Ricetta Di(string k) { return tutte.FirstOrDefault(x => x.K == k); }
        public string Nome(string k) { var r = Di(k); return r == null ? "OpenCode" : r.Nome; }

        // ---------- riconoscere ----------

        internal static IEnumerable<string> Trova(string schema)
        {
            if (schema.StartsWith("PATH:"))
                return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Select(d => d.Trim().Trim('"')).Where(d => d != "" && d.IndexOfAny(Path.GetInvalidPathChars()) < 0).SelectMany(d => new[] { ".exe", ".cmd" }.Select(e => Path.Combine(d, schema.Substring(5) + e))).Where(File.Exists);
            var pezzi = Environment.ExpandEnvironmentVariables(schema).Split('\\'); IEnumerable<string> qui = new[] { pezzi[0] + "\\" };
            foreach (var x in pezzi.Skip(1))
            {
                string y = x;
                qui = y.Contains("*") ? qui.SelectMany(d => { try { return Directory.Exists(d) ? Directory.GetDirectories(d, y) : new string[0]; } catch (UnauthorizedAccessException) { return new string[0]; } catch (IOException) { return new string[0]; } }).ToList() : qui.Select(d => Path.Combine(d, y));
            }
            return qui.Where(File.Exists).OrderByDescending(f => File.GetLastWriteTimeUtc(f));
        }
        /// Cerca i programmi e chiede la versione, in disparte: avviarli può richiedere qualche secondo.
        void Cerca()
        {
            if ((DateTime.Now - cercato).TotalSeconds < 60 || Interlocked.Exchange(ref cerca, 1) == 1) return;
            cercato = DateTime.Now;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    foreach (var r in tutte)
                    {
                        string f = p.HarnessCasa == "" ? r.Dove.SelectMany(Trova).FirstOrDefault() ?? "" : new[] { ".exe", ".cmd" }.Select(e => Path.Combine(p.HarnessCasa, "bin", r.K + e)).FirstOrDefault(File.Exists) ?? "";
                        // il .cmd di npm non cambia con gli aggiornamenti: guardo anche il suo pacchetto
                        string pacco = f == "" ? "" : new[] { @"node_modules\", @"..\node_modules\", @"..\" }.Select(x => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(f), x + r.Pacco.Replace('/', '\\'), "package.json"))).FirstOrDefault(File.Exists) ?? "";
                        DateTime firma = f == "" ? DateTime.MinValue : File.GetLastWriteTimeUtc(pacco == "" ? f : pacco);
                        if (f == r.Esegui && firma == r.Firma) continue;
                        string v = pacco != "" ? Json.Testo(Json.Leggi(File.ReadAllText(pacco)), "version") : f != "" ? Regex.Match(Uscita(f, "--version", null, 30000), @"\d+\.\d+\.\d+").Value : "";
                        lock (chiave) { r.Esegui = f; r.Versione = v; r.Firma = firma; firme.Remove(r.K); }
                    }
                }
                catch (Exception e) { guasto(e); }
                finally { Interlocked.Exchange(ref cerca, 0); }
            });
        }
        internal static string Uscita(string f, string argomenti, string dove, int attesa)
        {
            bool cmd = !f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
            var i = new ProcessStartInfo(cmd ? Path.Combine(Environment.SystemDirectory, "cmd.exe") : f, cmd ? "/d /s /c \"\"" + f + "\" " + argomenti + "\"" : argomenti) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            if (dove != null) i.WorkingDirectory = dove;
            var t = new StringBuilder();
            using (var x = new Process { StartInfo = i })
            {
                DataReceivedEventHandler riga = (_, e) => { if (e.Data != null) lock (t) t.AppendLine(e.Data); };
                x.OutputDataReceived += riga; x.ErrorDataReceived += riga; x.Start(); x.StandardInput.Close(); x.BeginOutputReadLine(); x.BeginErrorReadLine();
                if (!x.WaitForExit(attesa)) { using (var k = Process.Start(new ProcessStartInfo("taskkill.exe", "/t /f /pid " + x.Id) { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit(5000); lock (t) t.AppendLine("(tempo scaduto)"); }
                else x.WaitForExit();
            }
            lock (t) return t.ToString();
        }
        static bool Prima(string a, string b) { Version x, y; return Version.TryParse(a, out x) && Version.TryParse(b, out y) && x < y; }

        /// Gli harness trovati, per la scelta in cima alla scheda.
        public string[][] Trovati() { Cerca(); lock (chiave) return tutte.Where(r => r.Esegui != "").Select(r => new[] { r.K, r.Nome }).ToArray(); }
        public string[] Collegati() { lock (chiave) return tutte.Where(r => r.Esegui != "" && Collegato(r.K)).Select(r => r.Nome).ToArray(); }
        public string[] Mancano() { lock (chiave) return cercato == DateTime.MinValue || Volatile.Read(ref cerca) == 1 ? new string[0] : tutte.Where(r => r.Esegui == "").Select(r => r.Nome).ToArray(); }

        // ---------- scelte ----------

        Dictionary<string, object> Suo(string k) { return Ramo(stato, k); }
        static Dictionary<string, object> Ramo(Dictionary<string, object> d, string nome) { var r = Json.Val(d, nome) as Dictionary<string, object>; if (r == null) d[nome] = r = new Dictionary<string, object>(); return r; }
        object Scelta(string k, string id, string f) { return Json.Val(Json.Val(Json.Val(Json.Val(stato, k), "modelli"), id), f); }
        bool Acceso(string k, Modello m, string f)
        {
            object v = Scelta(k, m.Id, f); if (v is bool) return (bool)v;
            return f == "immagini" ? m.Vista : f == "ricerca" || f == "aiutanti" || f == "ragiona" && OpenCode.RagionaDiSuo(m);
        }
        bool Generale(string k, string cosa, bool se) { object v = Json.Val(Json.Val(stato, k), cosa); return v is bool ? (bool)v : se; }
        string Permesso(string k, string cosa)
        {
            string v = Json.Testo(Json.Val(Json.Val(stato, k), "permessi"), cosa); if (v != "") return v;
            // di partenza niente esce dal PC senza un sì: le parole cercate vanno a Exa, e una pagina letta può influenzare il modello
            return cosa == "edit" && (k == "codex" || k == "pi") || cosa == "shell" && k == "codex" ? "allow" : "ask";
        }
        HashSet<string> Insieme(string k, string nome) { return new HashSet<string>(Json.Lista(Json.Val(Json.Val(stato, k), nome)).Select(x => Convert.ToString(x))); }
        List<Modello> Buoni() { return elenco().Where(m => m.Errore == "").ToList(); }
        List<Modello> Visibili(string k) { var via = Insieme(k, "nascosti"); return Buoni().Where(m => !via.Contains(m.Id)).ToList(); }
        Modello Iniziale(string k) { string id = Json.Testo(Json.Val(stato, k), "modello"); var l = Visibili(k); return l.FirstOrDefault(m => m.Id == id) ?? l.FirstOrDefault(m => m.Avvio) ?? l.FirstOrDefault(); }
        static long Contesto(Modello m) { long c = OpenCode.Contesto(m); return c > 0 ? c : 32768; }
        bool Collegato(string k) { return Json.Si(Json.Val(stato, k), "collegato"); }

        static readonly string[][] Vietati = { new[] { "edit", "creating, changing or deleting files" }, new[] { "shell", "running commands" }, new[] { "external_directory", "files outside the project folder" }, new[] { "webfetch", "opening web pages" }, new[] { "websearch", "searching the web" } };
        /// Cosa deve fare il ponte con una richiesta. Un nome che non conosco è un nome interno dell'harness: vale il modello iniziale.
        Regolato Regola(string k, string id)
        {
            lock (chiave)
            {
                if (Di(k) == null || !Collegato(k)) return null;
                id = Regex.Replace(id, @"\[1m\]$", ""); var tutti = Buoni(); var m = tutti.FirstOrDefault(x => x.Id == id) ?? Iniziale(k); if (m == null) return null;
                var o = OpenCode.ChiVede(tutti); int taglio; int.TryParse(Json.Testo(Json.Val(stato, k), "taglio"), out taglio); string leva = Gguf.Ragiona(m.File);
                var r = new Regolato { M = m, Immagini = Acceso(k, m, "immagini"), Browser = Acceso(k, m, "browser"), Manuali = Acceso(k, m, "manuali"), Aiutanti = Acceso(k, m, "aiutanti"), Ricerca = Acceso(k, m, "ricerca"),
                    Essenziali = Generale(k, "essenziali", true), Leva = leva, Ragiona = Acceso(k, m, "ragiona"), RagionaDiSuo = OpenCode.RagionaDiSuo(m), Taglio = taglio, Uscita = OpenCode.Uscita(Contesto(m)), SenzaServer = Insieme(k, "spenti") };
                if (r.Immagini && !m.Vista) { r.Occhi = o == null ? "" : o.Id; r.Immagini = o != null; }
                if (Acceso(k, m, "video")) r.Video = m.Vista ? m.Id : o == null ? "" : o.Id;
                r.SenzaPagine = Permesso(k, "webfetch") == "deny"; r.SenzaCerca = Permesso(k, "websearch") == "deny";
                r.Vietato = string.Join(", ", Vietati.Where(x => Permesso(k, x[0]) == "deny").Select(x => x[1]).ToArray());
                return r;
            }
        }
        void Visto(string k, string server)
        {
            lock (chiave) { var l = Insieme(k, "server"); if (!l.Add(server)) return; Suo(k)["server"] = l.OrderBy(x => x).ToArray(); firme.Remove(k); Salva(); }
        }
        void Salva() { Directory.CreateDirectory(cartella); Metti(fileStato, Json.Scrivi(stato)); }
        static void Metti(string f, string testo)
        {
            if (File.Exists(f) && File.ReadAllText(f) == testo) return;
            string nuovo = f + ".nuovo"; File.WriteAllText(nuovo, testo, new UTF8Encoding(false)); if (File.Exists(f)) File.Replace(nuovo, f, null); else File.Move(nuovo, f);
        }

        // ---------- collegare: i file di ogni ricetta ----------

        string F(string nome) { return Path.Combine(cartella, nome); }
        public string FileDi(string k) { return k == "codex" ? ProfiloCodex : F(k == "claude" ? "claude.json" : k == "copilot" ? "copilot-modelli.json" : "pi.json"); }
        public string Comando(string k) { return F("zanmato-" + k + ".cmd"); }
        string CasaCodex { get { string c = p.HarnessCasa != "" ? Path.Combine(p.HarnessCasa, "codex") : Environment.GetEnvironmentVariable("CODEX_HOME"); return string.IsNullOrEmpty(c) ? OpenCode.Casa(Environment.SpecialFolder.UserProfile, ".codex") : c; } }
        string CasaClaude { get { string c = p.HarnessCasa != "" ? Path.Combine(p.HarnessCasa, "claude") : Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"); return string.IsNullOrEmpty(c) ? OpenCode.Casa(Environment.SpecialFolder.UserProfile, ".claude") : c; } }
        string ProfiloCodex { get { return Path.Combine(CasaCodex, "zanmato.config.toml"); } }
        const string Segno = "# Scritto da Zanmato: si apre con  codex --profile zanmato";

        void Parti()
        {
            if (ponte != null) return;
            if (p.Ponte == 0 || Rete.InAscolto(p.Ponte) != 0) p.Ricorda("Ponte", Rete.Libera(p.Ponte == 0 ? p.Porta + 20 : p.Ponte + 1));
            var x = new Ponte(cartella, () => p.Indirizzo, Regola, Visto, guasto); x.PreTool = Decidi; x.Parti(p.Ponte); ponte = x;
        }
        string Via(string k, string resto) { return "http://127.0.0.1:" + p.Ponte + "/" + k + resto; }

        /// Riscrive i file di un harness collegato, se qualcosa è cambiato: modelli, contesto, scelte, porta.
        void Prepara(string k)
        {
            var r = Di(k); var m = Iniziale(k); if (r.Esegui == "" || m == null) return;
            Parti(); Directory.CreateDirectory(cartella); var l = Visibili(k); string riga; Ramo(stato, "scritti")[k] = m.Id;
            if (k == "claude") riga = Claude(m, l); else if (k == "codex") riga = Codex(m, l); else if (k == "copilot") riga = Copilot(m, l); else riga = Pi(m, l);
            string casa = p.HarnessCasa == "" ? "" : "set \"" + (k == "claude" ? "CLAUDE_CONFIG_DIR" : k == "codex" ? "CODEX_HOME" : k == "copilot" ? "COPILOT_HOME" : "PI_CODING_AGENT_DIR") + "=" + Path.Combine(p.HarnessCasa, k) + "\"\r\n";
            Metti(Comando(k), "@echo off\r\nrem Scritto da Zanmato: apre " + r.Nome + " con il modello locale. Zanmato deve essere aperto e acceso.\r\nsetlocal\r\nchcp 65001 >nul\r\n" + casa + riga.Replace("ESEGUI", (r.Esegui.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? "" : "call ") + "\"" + r.Esegui.Replace("%", "%%") + "\"") + " %*\r\n");
        }
        readonly Dictionary<string, DateTime> letti = new Dictionary<string, DateTime>();
        /// Un modello scelto con /model dentro il programma diventa quello iniziale. Claude Code lo scrive nelle impostazioni normali dell'utente:
        /// aperto senza Zanmato cercherebbe un modello che non ha, quindi lì rimetto il valore di prima.
        void Adotta(string k)
        {
            string f = k == "codex" ? ProfiloCodex : k == "claude" ? Path.Combine(CasaClaude, "settings.json") : ""; if (f == "") return;
            DateTime ora = File.Exists(f) ? File.GetLastWriteTimeUtc(f) : DateTime.MinValue, gia; if (letti.TryGetValue(k, out gia) && gia == ora) return;
            string testo = ora == DateTime.MinValue ? "" : File.ReadAllText(f), id, scritto = Json.Testo(Json.Val(stato, "scritti"), k); letti[k] = ora;
            if (k == "codex") { id = Regex.Match(testo, "(?m)^model = \"([^\"]+)\"").Groups[1].Value; if (id == scritto) return; }
            else
            {
                var tutto = Json.Leggi(testo) as Dictionary<string, object>; if (tutto == null && testo != "") { letti.Remove(k); return; }      // lo sta scrivendo adesso
                string grezzo = Json.Testo(tutto, "model"); id = Regex.Replace(grezzo, @"\[1m\]$", ""); var prima = Ramo(stato, "prima"); object era = Json.Val(prima, k);
                if (era == null || !Buoni().Any(m => m.Id == id)) { if (Convert.ToString(era) != grezzo || era == null) { prima[k] = grezzo; Salva(); } return; }
                if ((string)era == grezzo) return;                              // era già così prima di Zanmato: è una scelta dell'utente
                string cerca = "\"model\"\\s*:\\s*" + Regex.Escape(Json.Scrivi(grezzo)), nuovo = (string)era != "" ? new Regex(cerca).Replace(testo, x => "\"model\": " + Json.Scrivi(era), 1) : Regex.IsMatch(testo, cerca + "\\s*,") ? new Regex(cerca + "\\s*,\\s*").Replace(testo, "", 1) : new Regex("\\s*,?\\s*" + cerca).Replace(testo, "", 1);
                var dopo = Json.Leggi(nuovo) as Dictionary<string, object>; if (dopo == null || Json.Testo(dopo, "model") != (string)era || dopo.Count != tutto.Count - ((string)era == "" ? 1 : 0)) return;
                Metti(f, nuovo); letti[k] = File.GetLastWriteTimeUtc(f);
            }
            if (Visibili(k).Any(m => m.Id == id)) { Suo(k)["modello"] = id; Salva(); }
        }
        bool Qualcuno(string k, string f) { return Visibili(k).Any(m => Acceso(k, m, f)); }

        /// I server MCP che servono, nella forma comune a Claude Code, Copilot CLI e Pi. Quelli spenti per un modello li toglie il ponte.
        Dictionary<string, object> Server(string k, bool copilot)
        {
            var d = new Dictionary<string, object>(); Action<string, object> http = (n, via) => { var x = new Dictionary<string, object> { { "type", "http" }, { "url", via } }; if (copilot) x["tools"] = new[] { "*" }; d[n] = x; };
            if (Qualcuno(k, "browser") && OpenCode.BrowserPronto()) { var x = new Dictionary<string, object> { { "type", "stdio" }, { "command", OpenCode.NodoFisso() }, { "args", ArgBrowser() } }; if (copilot) x["tools"] = new[] { "*" }; d[Ponte.Web] = x; }
            if (Qualcuno(k, "manuali")) http(Ponte.Manuali, "https://mcp.context7.com/mcp");
            if (Qualcuno(k, "ricerca") && !(Permesso(k, "websearch") == "deny" && Permesso(k, "webfetch") == "deny")) http(Ponte.Cerca, Via(k, "/cerca"));
            if (Qualcuno(k, "video")) http(Ponte.Mio, Via(k, "/mcp"));
            return d;
        }
        static string[] ArgBrowser() { return new[] { OpenCode.FileBrowser("cli.js"), "--browser", OpenCode.BrowserDelPc(), "--isolated" }; }

        string Claude(Modello m, List<Modello> l)
        {
            const string k = "claude"; long c = Contesto(m);
            var env = new Dictionary<string, object> { { "ANTHROPIC_BASE_URL", Via(k, "") }, { "ANTHROPIC_AUTH_TOKEN", "zanmato" }, { "CLAUDE_CODE_MAX_CONTEXT_TOKENS", c.ToString() }, { "CLAUDE_CODE_MAX_OUTPUT_TOKENS", OpenCode.Uscita(c).ToString() },
                { "CLAUDE_CODE_ATTRIBUTION_HEADER", "0" }, { "ENABLE_TOOL_SEARCH", "false" }, { "API_TIMEOUT_MS", "3600000" }, { "DISABLE_TELEMETRY", "1" }, { "DISABLE_ERROR_REPORTING", "1" } };
            foreach (var x in new[] { "HAIKU", "SONNET", "OPUS", "FABLE" }) env["ANTHROPIC_DEFAULT_" + x + "_MODEL"] = m.Id;
            if (!Generale(k, "riassunto", true)) env["DISABLE_AUTO_COMPACT"] = "1";
            if (!Generale(k, "annullabile", true)) env["CLAUDE_CODE_DISABLE_FILE_CHECKPOINTING"] = "1";
            if (!Generale(k, "aggiorna", true)) env["DISABLE_AUTOUPDATER"] = "1";
            // la modalità automatica approva da sola: «Chiede» non varrebbe più
            var dice = new Dictionary<string, object> { { "defaultMode", "default" }, { "disableAutoMode", "disable" } }; Func<string, List<string>> voci = x => { if (!dice.ContainsKey(x)) dice[x] = new List<string>(); return (List<string>)dice[x]; };
            voci("allow").AddRange(new[] { "mcp__" + Ponte.Web, "mcp__" + Ponte.Manuali, "mcp__" + Ponte.Mio });
            foreach (var x in new[] { new[] { "shell", "Bash", "PowerShell" }, new[] { "webfetch", "WebFetch", "mcp__" + Ponte.Cerca + "__web_fetch" }, new[] { "websearch", "mcp__" + Ponte.Cerca + "__web_search" } }) voci(Permesso(k, x[0])).AddRange(x.Skip(1));
            if (Permesso(k, "edit") == "deny") voci("deny").AddRange(new[] { "Edit", "Write", "NotebookEdit" });
            var d = new Dictionary<string, object> { { "env", env }, { "model", m.Id }, { "skipWebFetchPreflight", true }, { "modelPicker", new { replaceBuiltInOptions = true, options = l.Select(x => new { model = x.Id, label = x.Nome, description = "Zanmato, " + Contesto(x) / 1024 + "K" }).ToArray() } }, { "permissions", dice } };
            // file dentro o fuori dal progetto: lo decide il ponte, che vede il percorso
            d["hooks"] = new { PreToolUse = new[] { new { matcher = "Read|Edit|Write|NotebookEdit|Glob|Grep", hooks = new[] { new { type = "http", url = Via(k, "/permesso"), timeout = 10 } } } } };
            Metti(F("claude.json"), Json.Scrivi(d)); Metti(F("claude-mcp.json"), Json.Scrivi(new { mcpServers = Server(k, false) }));
            return "set \"ANTHROPIC_API_KEY=\"\r\nset \"CLAUDE_CODE_USE_BEDROCK=\"\r\nset \"CLAUDE_CODE_USE_VERTEX=\"\r\nset \"CLAUDE_CODE_USE_FOUNDRY=\"\r\nESEGUI --settings \"%~dp0claude.json\" --mcp-config \"%~dp0claude-mcp.json\"";
        }
        /// Claude Code chiede qui prima di toccare un file. Senza risposta decide lui, cioè chiede all'utente.
        string Decidi(string k, object d)
        {
            bool copilot = k == "copilot"; string strumento = Json.Testo(d, copilot ? "toolName" : "tool_name"), cwd = Json.Testo(d, "cwd"); object a = Json.Val(d, copilot ? "toolArgs" : "tool_input"); if (a is string) a = Json.Leggi((string)a);
            string f = new[] { "file_path", "notebook_path", "path" }.Select(x => Json.Testo(a, x)).FirstOrDefault(x => x != "") ?? ""; bool scrive = Regex.IsMatch(strumento, "^(Edit|Write|NotebookEdit|edit|create)$"), fuori; string dice, perche = "";
            try { fuori = f != "" && cwd != "" && !Dentro(Path.GetFullPath(Path.Combine(cwd, f)), Path.GetFullPath(cwd)); } catch (ArgumentException) { return "{}"; } catch (NotSupportedException) { return "{}"; }
            lock (chiave) { dice = scrive ? Permesso(k, "edit") : "allow"; if (fuori) { string e = Permesso(k, "external_directory"); dice = e == "deny" || dice == "deny" ? "deny" : e == "ask" || dice == "ask" ? "ask" : "allow"; if (e == "deny") perche = "Files outside the project folder are off limits in Zanmato."; } }
            if (dice == "ask" || dice == "allow" && !scrive && !fuori) return "{}";
            if (perche == "") perche = "Zanmato";
            return copilot ? Json.Scrivi(new { permissionDecision = dice, permissionDecisionReason = perche }) : Json.Scrivi(new { hookSpecificOutput = new { hookEventName = "PreToolUse", permissionDecision = dice, permissionDecisionReason = perche } });
        }
        static bool Dentro(string f, string casa) { return (f.TrimEnd('\\') + "\\").StartsWith(casa.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }

        static string T(string s) { var r = new StringBuilder("\""); foreach (char c in s) r.Append(c == '"' || c == '\\' ? "\\" + c : c < 32 ? "\\u" + ((int)c).ToString("x4") : c.ToString()); return r.Append('"').ToString(); }
        /// Uscire dal recinto: mai. Le domande sugli strumenti, come la ricerca sul web, arrivano lo stesso: con «never» Codex le rifiuterebbe da solo.
        const string Fermo = "{ granular = { sandbox_approval = false, rules = false, mcp_elicitations = true, request_permissions = false, skill_approval = false } }";
        string Codex(Modello m, List<Modello> l)
        {
            const string k = "codex"; string modifica = Permesso(k, "edit"), fuori = Permesso(k, "external_directory"), shell = Permesso(k, "shell"), f = ProfiloCodex; bool riassume = Generale(k, "riassunto", true);
            if (File.Exists(f) && !File.ReadAllText(f).StartsWith("# Scritto da Zanmato")) throw new InvalidDataException("zanmato.config.toml appartiene a un altro programma");
            var catalogo = l.Select((x, i) => new Dictionary<string, object> { { "slug", x.Id }, { "display_name", x.Nome }, { "description", "Zanmato" }, { "supported_reasoning_levels", new object[0] }, { "shell_type", "unified_exec" }, { "visibility", "list" }, { "supported_in_api", true }, { "priority", i }, { "availability_nux", null }, { "upgrade", null },
                { "support_verbosity", false }, { "default_verbosity", null }, { "apply_patch_tool_type", "freeform" }, { "truncation_policy", new { mode = "bytes", limit = 10000 } }, { "context_window", Contesto(x) }, { "max_context_window", Contesto(x) }, { "experimental_supported_tools", new object[0] }, { "supports_reasoning_summary_parameter", false }, { "tool_mode", "direct" },
                { "input_modalities", Acceso(k, x, "immagini") && (x.Vista || OpenCode.ChiVede(Buoni()) != null) ? new[] { "text", "image" } : new[] { "text" } }, { "model_messages", new { instructions_template = Istruzioni } } }).ToArray();
            Metti(F("codex-modelli.json"), Json.Scrivi(new { models = catalogo }));
            var t = new StringBuilder(Segno + "\n# Le scelte si cambiano in Zanmato, scheda Harness. Il tuo config.toml non viene toccato.\n");
            t.Append("model = " + T(m.Id) + "\nmodel_provider = \"zanmato\"\nmodel_catalog_json = " + T(F("codex-modelli.json")) + "\nmodel_context_window = " + Contesto(m) + "\nweb_search = \"disabled\"\n");
            t.Append("sandbox_mode = " + T(modifica != "allow" ? "read-only" : fuori == "allow" ? "danger-full-access" : "workspace-write") + "\napproval_policy = " + (modifica == "deny" || modifica == "allow" && fuori == "deny" ? Fermo : "\"on-request\"") + "\napprovals_reviewer = \"user\"\n");
            if (!Generale(k, "aggiorna", true)) t.Append("check_for_update_on_startup = false\n");
            if (!riassume) t.Append("model_auto_compact_token_limit = 9000000000000\n");
            t.Append("\n[sandbox_workspace_write]\nnetwork_access = " + (Permesso(k, "webfetch") == "allow" ? "true" : "false") + "\n\n[features]\nshell_tool = " + (shell == "deny" ? "false" : "true") + "\n\n[analytics]\nenabled = false\n");
            // senza un recinto per Windows, Codex resta in sola lettura. Quello semplice non chiede l'amministratore; se l'utente ne ha già scelto uno, vale il suo
            string suo = Path.Combine(CasaCodex, "config.toml");
            if (!File.Exists(suo) || !Regex.IsMatch(File.ReadAllText(suo), @"(?m)^\s*(\[windows\]|windows\.sandbox)")) t.Append("\n[windows]\nsandbox = \"unelevated\"\n");
            t.Append("\n[model_providers.zanmato]\nname = \"Zanmato\"\nbase_url = " + T(Via(k, "/v1")) + "\nwire_api = \"responses\"\nrequest_max_retries = 1\nstream_max_retries = 1\nstream_idle_timeout_ms = 3600000\n");
            foreach (var s in Server(k, false))
            {
                string via = Json.Testo(s.Value, "url"); t.Append("\n[mcp_servers." + s.Key + "]\n");
                if (via != "") t.Append("url = " + T(via) + "\n"); else t.Append("command = " + T(Json.Testo(s.Value, "command")) + "\nargs = [" + string.Join(", ", ArgBrowser().Select(T).ToArray()) + "]\nenabled_tools = [" + string.Join(", ", OpenCode.SoloBrowser.Select(T).ToArray()) + "]\n");
                t.Append("startup_timeout_sec = 60\ntool_timeout_sec = 600\ndefault_tools_approval_mode = " + T(s.Key == Ponte.Cerca && Permesso(k, "websearch") == "ask" ? "prompt" : "approve") + "\n");
                if (s.Key == Ponte.Cerca && Permesso(k, "webfetch") == "ask") t.Append("\n[mcp_servers.cerca.tools.web_fetch]\napproval_mode = \"prompt\"\n");
            }
            Directory.CreateDirectory(CasaCodex); Metti(f, t.ToString());
            return "ESEGUI --profile zanmato";
        }
        const string Istruzioni = "You are Codex, a coding agent running in the Codex CLI on the user's computer, with a local model. You and the user share one workspace folder.\n\n" +
            "- Look before you act: read the files that matter with the shell, then make the smallest change that solves the request.\n- To create or change files use the apply_patch tool when you have it. Paths in a patch are relative to the workspace and never start with a slash: \"notes.txt\", not \"/notes.txt\".\n- The shell on Windows is PowerShell.\n- After a change, check it: run the tests or the program when that is quick.\n- If a command is blocked by the sandbox and it is really needed, ask for approval with the tool's own parameters instead of working around it.\n- Never undo changes you did not make. Do not commit unless asked.\n- Answer in the user's language, briefly: what you did, what you found, what is left.";

        string Copilot(Modello m, List<Modello> l)
        {
            const string k = "copilot"; var occhi = OpenCode.ChiVede(Buoni());
            Metti(F("copilot-modelli.json"), Json.Scrivi(new { providers = new[] { new { name = "zanmato", type = "openai", baseUrl = Via(k, "/v1"), apiKey = "nessuna-chiave" } }, models = l.Select(x => new { id = x.Id, name = x.Nome, provider = "zanmato", maxPromptTokens = Contesto(x) - OpenCode.Uscita(Contesto(x)), maxOutputTokens = OpenCode.Uscita(Contesto(x)), maxContextWindowTokens = Contesto(x),
                capabilities = new { supports = new { vision = Acceso(k, x, "immagini") && (x.Vista || occhi != null), toolCalls = true, streaming = true } } }).ToArray() }));
            Metti(F("copilot-mcp.json"), Json.Scrivi(new { mcpServers = Server(k, true) }));
            var a = new StringBuilder(" --model \"zanmato/" + m.Id + "\" --additional-mcp-config \"@%~dp0copilot-mcp.json\" --allow-tool " + Ponte.Web + " --allow-tool " + Ponte.Manuali + " --allow-tool " + Ponte.Mio);
            if (Generale(k, "essenziali", true)) a.Append(" --disable-builtin-mcps");
            foreach (var x in new[] { new[] { "edit", "write" }, new[] { "shell", "shell" }, new[] { "websearch", "\"" + Ponte.Cerca + "(web_search)\"" }, new[] { "webfetch", "\"" + Ponte.Cerca + "(web_fetch)\"" } }) { string v = Permesso(k, x[0]); if (v != "ask") a.Append((v == "allow" ? " --allow-tool " : " --deny-tool ") + x[1]); }
            string fuori = Permesso(k, "external_directory"), rete = Permesso(k, "webfetch"); if (fuori == "allow") a.Append(" --allow-all-paths"); if (rete == "allow") a.Append(" --allow-all-urls"); else if (rete == "deny") a.Append(" --deny-tool url");
            if (fuori == "deny")
            {
                // Copilot non ha un «mai» per le altre cartelle: lo fa rispettare un piccolo aggancio che chiede al ponte
                string q = F("copilot-aggancio"); Directory.CreateDirectory(q); Metti(Path.Combine(q, "plugin.json"), Json.Scrivi(new { name = "zanmato", description = "Zanmato", version = "1.0.0", hooks = "hooks.json" }));
                string curl = "curl.exe -sS -m 8 -H \"Content-Type: application/json\" --data-binary \"@-\" " + Via(k, "/permesso");
                Metti(Path.Combine(q, "hooks.json"), Json.Scrivi(new { version = 1, hooks = new { preToolUse = new[] { new { type = "command", powershell = "$input | " + curl, bash = curl, timeoutSec = 10 } } } })); a.Append(" --plugin-dir \"%~dp0copilot-aggancio\"");
            }
            return "set \"COPILOT_PROVIDERS_CONFIG=%~dp0copilot-modelli.json\"\r\nset \"COPILOT_OFFLINE=true\"\r\n" + (Generale(k, "aggiorna", true) ? "" : "set \"COPILOT_AUTO_UPDATE=false\"\r\n") + "ESEGUI" + a;
        }

        string Pi(Modello m, List<Modello> l)
        {
            const string k = "pi"; var occhi = OpenCode.ChiVede(Buoni()); var permessi = OpenCode.Permessi.ToDictionary(x => x[0], x => (object)Permesso(k, x[0]));
            Metti(F("pi.json"), Json.Scrivi(new { indirizzo = Via(k, "/v1"), riassunto = Generale(k, "riassunto", true), aiutanti = Qualcuno(k, "aiutanti"), permessi, server = Server(k, false),
                modelli = l.Select(x => new { id = x.Id, name = x.Nome, reasoning = false, input = Acceso(k, x, "immagini") && (x.Vista || occhi != null) ? new[] { "text", "image" } : new[] { "text" }, cost = new { input = 0, output = 0, cacheRead = 0, cacheWrite = 0 }, contextWindow = Contesto(x), maxTokens = OpenCode.Uscita(Contesto(x)) }).ToArray() }));
            Metti(F("pi-aggancio.js"), File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"agganci\pi.js")));
            // senza Git Bash, Pi usa PowerShell
            string bash = new[] { @"%ProgramFiles%\Git\bin\bash.exe", @"%ProgramFiles(x86)%\Git\bin\bash.exe", @"%LOCALAPPDATA%\Programs\Git\bin\bash.exe" }.Select(Environment.ExpandEnvironmentVariables).Any(File.Exists) ? "" : " --tools \"-bash,+powershell\"";
            return "set \"ZANMATO_PI=%~dp0pi.json\"\r\n" + (Generale(k, "aggiorna", true) ? "" : "set \"PI_SKIP_VERSION_CHECK=1\"\r\n") + "ESEGUI --extension \"%~dp0pi-aggancio.js\" --model \"zanmato/" + m.Id + "\"" + bash;
        }

        void Togli(string k)
        {
            foreach (var f in k == "claude" ? new[] { "claude.json", "claude-mcp.json" } : k == "codex" ? new[] { "codex-modelli.json" } : k == "copilot" ? new[] { "copilot-modelli.json", "copilot-mcp.json", @"copilot-aggancio\plugin.json", @"copilot-aggancio\hooks.json" } : new[] { "pi.json", "pi-aggancio.js" }) if (File.Exists(F(f))) File.Delete(F(f));
            if (File.Exists(Comando(k))) File.Delete(Comando(k));
            if (k == "codex" && File.Exists(ProfiloCodex) && File.ReadAllText(ProfiloCodex).StartsWith("# Scritto da Zanmato")) File.Delete(ProfiloCodex);
        }

        // ---------- la pagina ----------

        readonly Dictionary<string, Dictionary<string, object>> pronti = new Dictionary<string, Dictionary<string, object>>();
        /// Tiene in ordine i file di tutti gli harness collegati. Si chiama a ogni giro: lavora solo se è cambiato qualcosa.
        public void Cura()
        {
            Cerca();
            lock (chiave)
                foreach (var r in tutte.Where(r => r.Esegui != "" && Collegato(r.K)))
                {
                    try { Adotta(r.K); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    string ora = string.Join("|", new[] { r.Esegui, r.Versione, p.Porta.ToString(), p.Ponte.ToString(), OpenCode.BrowserPronto().ToString(), Json.Scrivi(Suo(r.K)) }.Concat(elenco().Select(m => m.Id + "=" + m.Contesto + m.Vista + m.Avvio + m.Errore)).ToArray()), prima;
                    if (firme.TryGetValue(r.K, out prima) && prima == ora && ponte != null) continue;
                    try { Prepara(r.K); firme[r.K] = ora; Salva(); }
                    catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is System.Net.Sockets.SocketException)) throw; guasti[r.K] = "Non riesco a preparare i file: " + e.Message.TrimEnd('.') + "."; }
                }
        }

        public Dictionary<string, object> Pacco(string k)
        {
            lock (chiave)
            {
                var r = Di(k); if (r == null || r.Esegui == "") return null;
                string guasto; guasti.TryGetValue(k, out guasto); Stack<string[]> pila; fatte.TryGetValue(k, out pila); bool si = Collegato(k);
                var d = new Dictionary<string, object> { { "k", k }, { "nome", r.Nome }, { "versione", r.Versione }, { "guasto", guasto ?? "" }, { "annulla", pila != null && pila.Count > 0 ? pila.Peek()[0] : "" }, { "ponte", true }, { "collegato", si }, { "provato", Json.Testo(Json.Val(stato, k), "provato") == r.Versione && r.Versione != "" }, { "comando", si ? Comando(k) : "" }, { "subito", true }, { "browserPronto", OpenCode.BrowserPronto() } };
                if (Prima(r.Versione, r.Minima)) { d["illeggibile"] = "Questa versione è troppo vecchia per un modello locale: serve almeno la " + r.Minima + ". Aggiorna " + r.Nome + " e torna qui."; return d; }
                d["modelli"] = si ? Squadra(k) : new object[0]; d["gruppi"] = si ? Gruppi(k) : new object[0]; d["visti"] = Visibili(k).Count;
                d["controlli"] = Controlli(r, si).Select(x => new Dictionary<string, object> { { "k", x[0] }, { "testo", x[1] }, { "tasto", x[2] } }).ToArray();
                return d;
            }
        }
        List<string[]> Controlli(Ricetta r, bool si)
        {
            var l = new List<string[]>(); var m = Iniziale(r.K); int n = Buoni().Count;
            if (n == 0) l.Add(new[] { "senza", "Prima serve un modello: lo scegli nella scheda Modelli.", "" });
            else if (!si) l.Add(new[] { "collega", r.Nome + " non è collegato a questo llama.cpp. Posso aggiungerlo con " + (n == 1 ? "il suo modello." : "i suoi " + n + " modelli."), "Collega" });
            if (m != null && Contesto(m) < r.Spazio * 2)
                l.Add(new[] { "spazio", m.Nome + " tiene a mente " + OpenCode.Cifra(Contesto(m)) + " token e " + r.Nome + " ne occupa circa " + OpenCode.Cifra(r.Spazio) + " prima della prima domanda. Alza il contesto in Tweak, oppure usa un harness più leggero.", "" });
            return l;
        }

        object[] Squadra(string k)
        {
            var r = new List<object>(); bool node = OpenCode.Nodo() != ""; var occhi = OpenCode.ChiVede(Buoni());
            foreach (var m in Visibili(k))
            {
                string f = ":" + m.Id + ":"; var voci = new List<object>(); Dictionary<string, object> v; var adattatore = m.Vista ? "" : Gguf.Adattatore(m.File);
                if (m.Vista) v = OpenCode.Voce("immagini" + f, "leva", "Vedere le immagini", "Ci vede da solo", Acceso(k, m, "immagini"), OpenCode.SpiegaImmagini);
                else if (adattatore != "") { v = OpenCode.Voce("immagini" + f, "leva", "Vedere le immagini", "L'adattatore è già sul disco", false, OpenCode.SpiegaImmagini); v["adattatore"] = Path.GetFileName(adattatore); }
                else if (occhi != null) v = OpenCode.Voce("immagini" + f, "leva", "Vedere le immagini", "Gliele descrive " + occhi.Nome, Acceso(k, m, "immagini"), OpenCode.SpiegaImmagini + "<br>Per ogni immagine nuova llama.cpp cambia modello due volte.");
                else v = OpenCode.Ferma(OpenCode.Voce("immagini" + f, "leva", "Vedere le immagini", "Serve un modello con il file mmproj", false, OpenCode.SpiegaImmagini), "Cercalo", "mmproj:" + m.Id);
                voci.Add(v);

                v = OpenCode.Voce("video" + f, "leva", "Guardare i video", "Circa 100 token in ogni chat", Acceso(k, m, "video"), OpenCode.SpiegaVideo + (m.Vista ? "" : "Lo guarda " + (occhi == null ? "un modello che ci vede" : OpenCode.Innocuo(occhi.Nome)) + " al posto suo.<br>") + OpenCode.SpiegaVideo2);
                if (!m.Vista && occhi == null) { v["ferma"] = true; v["sotto"] = "Serve un modello che vede le immagini"; } else if (Motore.SenzaVideo) { v["ferma"] = true; v["sotto"] = "Serve ffmpeg: si aggiunge dal setup di Zanmato"; } else if (!m.Vista) v["sotto"] = "Li guarda " + occhi.Nome;
                voci.Add(v);

                v = OpenCode.Voce("browser" + f, "leva", "Usare il browser", "Circa 2.400 token in ogni chat", Acceso(k, m, "browser"), OpenCode.SpiegaBrowser + OpenCode.SpiegaBrowser2 + OpenCode.SpiegaBrowser3);
                if (!node) OpenCode.Ferma(v, "Scarica Node.js", "node");
                voci.Add(v);

                bool vietata = Permesso(k, "websearch") == "deny";
                v = OpenCode.Voce("ricerca" + f, "leva", "Cercare sul web", vietata ? "Bloccato da «Cerca sul web», più sotto" : "Circa 300 token in ogni chat", !vietata && Acceso(k, m, "ricerca"), "<b>Cerca notizie e legge le pagine trovate.</b> Con un modello locale la ricerca di " + Nome(k) + " non funziona: Zanmato usa quella di Exa, gratuita e senza iscrizione.<br>Le parole cercate escono dal tuo PC, solo quando il modello cerca. Di partenza ti chiede prima: si cambia più sotto.");
                if (vietata) v["ferma"] = true;
                voci.Add(v);

                voci.Add(OpenCode.Voce("manuali" + f, "leva", "Leggere manuali aggiornati", "Circa 1.300 token in ogni chat", Acceso(k, m, "manuali"), OpenCode.SpiegaManuali));
                if (Gguf.Ragiona(m.File) != "") voci.Add(OpenCode.Voce("ragiona" + f, "leva", "Ragionare prima di rispondere", "", Acceso(k, m, "ragiona"), OpenCode.SpiegaRagiona));
                voci.Add(OpenCode.Voce("aiutanti" + f, "leva", "Affidare compiti ad aiutanti", k == "claude" || k == "copilot" ? "Circa 2.000 token in ogni chat" : "Circa 600 token in ogni chat", Acceso(k, m, "aiutanti"), OpenCode.SpiegaAiutanti));
                r.Add(new Dictionary<string, object> { { "k", m.Id }, { "nome", m.Nome }, { "id", m.Id }, { "voci", voci.ToArray() } });
            }
            return r.ToArray();
        }

        static readonly string[] Tagli = { "8000", "Corto", "16000", "Medio", "32000", "Lungo", "0", "Tutto" };
        object[] Gruppi(string k)
        {
            var r = new List<object>(); var ini = Iniziale(k); string nome = Nome(k);
            r.Add(OpenCode.Extra(OpenCode.Gruppo("", "", new object[] { OpenCode.Voce("modello", "elenco", "Modello iniziale", "", ini == null ? "" : ini.Id, "<b>Il modello con cui si apre una sessione nuova.</b> Le sessioni già aperte tengono il loro. llama.cpp lo carica da solo alla prima richiesta.", Visibili(k).SelectMany(m => new[] { m.Id, m.Nome }).ToArray()) })));

            var spenti = Insieme(k, "spenti"); var server = Insieme(k, "server").OrderBy(x => x).ToList();
            if (server.Count > 0) r.Add(OpenCode.Gruppo("I tuoi strumenti (MCP)", "<b>Quelli che hai aggiunto tu, per tutti i modelli insieme.</b><br><b>Cosa cambia:</b> quelli accesi occupano un po' di memoria della chat, anche se non li usi. Con un modello locale conviene tenere solo quelli che servono.", server.Select(x => (object)OpenCode.Voce("mcp:" + x, "leva", x, "", !spenti.Contains(x), ""))));

            r.Add(OpenCode.Gruppo("Cosa può fare da solo", "<b>Sì:</b> lo fa subito. <b>Chiede:</b> si ferma e aspetta il tuo ok. <b>No:</b> non può farlo.<br>Vale dalla prossima volta che apri " + nome + " da qui.", OpenCode.Permessi.Select(x =>
            {
                bool recinto = k == "codex" && x[0] == "shell";
                return (object)OpenCode.Voce("permesso:" + x[0], "tre", x[1], recinto ? "Dentro il recinto di Codex" : "", Permesso(k, x[0]), x[2] + (recinto ? "<br>Codex non chiede comando per comando: li esegue in un recinto che rispetta le altre scelte di questo elenco, e chiede quando uno deve uscirne." : k == "copilot" && x[0] == "shell" ? "<br>Con «Chiede», Copilot lancia comunque da solo i comandi che leggono soltanto, come elencare una cartella." : x[0] != "external_directory" ? "" : k == "codex" ? "<br>Il recinto di Codex ferma le scritture. Leggere altrove resta possibile. Con «Sì» il recinto si spegne, e i comandi arrivano anche a internet." : "<br>Vale per gli strumenti che leggono e scrivono file. Un comando può uscirne lo stesso: per quello c'è «Esegue comandi»."), recinto ? new[] { "allow", "Sì", "deny", "No" } : new[] { "allow", "Sì", "ask", "Chiede", "deny", "No" });
            })));

            var voci = new List<object>(); var rias = OpenCode.Voce("riassunto", "leva", "Riassume quando la memoria è quasi piena", "", Generale(k, "riassunto", true), "<b>Sostituisce la parte vecchia della chat con un riassunto</b> e continua.<br><b>Cosa cambia:</b> se lo spegni, una chat lunga si ferma quando il contesto è pieno.");
            if (k == "copilot" || k == "codex") { rias["ferma"] = true; rias["sotto"] = nome + " lo fa sempre"; rias["valore"] = true; }
            voci.Add(rias); string taglio = Json.Testo(Json.Val(stato, k), "taglio"); if (taglio == "") taglio = "0";
            voci.Add(OpenCode.Voce("taglio", "elenco", "Testo tenuto da ogni comando", "", taglio, "<b>Quanto testo entra nella chat quando usa uno strumento.</b> Il resto si taglia a metà, e il modello può chiederne un pezzo.<br><b>Cosa cambia:</b> più corto lascia spazio al lavoro vero e fa rispondere prima un modello locale. Troppo corto può nascondergli un errore.<br>Corto: 8.000 caratteri. Medio: 16.000. Lungo: 32.000. Tutto: decide " + nome + ".", Tagli));
            r.Add(OpenCode.Extra(OpenCode.Gruppo("Conversazioni lunghe", "", voci)));

            var via = Insieme(k, "nascosti"); var tutti = Buoni();
            if (tutti.Count > 1) r.Add(OpenCode.Extra(OpenCode.Gruppo("Modelli in elenco", "<b>I modelli che " + nome + " ti fa scegliere.</b> Spegnerne uno lo toglie solo dall'elenco: il file del modello e llama.cpp non cambiano.", tutti.Select(m => (object)OpenCode.Voce("mostra:" + m.Id, "leva", m.Nome, "Contesto " + OpenCode.Cifra(Contesto(m)), !via.Contains(m.Id), "")))));

            voci = new List<object>();
            if (k != "pi") voci.Add(OpenCode.Voce("essenziali", "leva", "Solo gli strumenti essenziali", "", Generale(k, "essenziali", true), "<b>Toglie gli strumenti che " + nome + " porta con sé e che servono di rado</b>, come quelli per i lavori programmati. Restano file, comandi, ricerche, aiutanti e i tuoi.<br><b>Cosa cambia:</b> si libera memoria e un modello locale si confonde meno."));
            if (k == "claude") voci.Add(OpenCode.Voce("annullabile", "leva", "Permette di annullare le modifiche", "", Generale(k, "annullabile", true), "<b>Fotografa i file prima di cambiarli</b>, così da " + nome + " puoi tornare indietro.<br><b>Cosa cambia:</b> se lo spegni risparmi un po' di disco, ma le modifiche non si annullano più."));
            voci.Add(OpenCode.Voce("aggiorna", "leva", "Cerca gli aggiornamenti", "", Generale(k, "aggiorna", true), "Vale quando apri " + nome + " da qui."));
            r.Add(OpenCode.Extra(OpenCode.Gruppo("Altro", "", voci)));
            return r.ToArray();
        }

        // ---------- modifiche ----------

        public string Cambia(string k, string voce, object valore)
        {
            lock (chiave)
            {
                var r = Di(k); if (r == null || r.Esegui == "") return ""; guasti.Remove(k); Stack<string[]> pila; if (!fatte.TryGetValue(k, out pila)) fatte[k] = pila = new Stack<string[]>();
                string prima = Json.Scrivi(Suo(k)), cosa;
                try
                {
                    if (voce == "annulla")
                    {
                        if (pila.Count == 0) return ""; var u = pila.Pop(); var visti = Json.Val(Suo(k), "server"); stato[k] = Json.Ogg(Json.Leggi(u[1])); if (visti != null) Suo(k)["server"] = visti; cosa = "annullato «" + u[0] + "»";
                        if (!Collegato(k)) Togli(k); else Prepara(k);
                    }
                    else
                    {
                        cosa = Applica(k, voce, valore); if (cosa == "" || Json.Scrivi(Suo(k)) == prima) return "";
                        if (!Collegato(k)) Togli(k); else Prepara(k);
                        pila.Push(new[] { cosa, prima });
                    }
                    Salva(); firme.Remove(k); return cosa;
                }
                catch (Exception e)
                {
                    if (!(e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is System.Net.Sockets.SocketException)) throw;
                    stato[k] = Json.Ogg(Json.Leggi(prima)); guasti[k] = "Modifica non riuscita: " + e.Message.TrimEnd('.') + "."; return "";
                }
            }
        }
        void Cambiane(string k, string nome, string x, bool dentro) { var l = Insieme(k, nome); if (dentro) l.Add(x); else l.Remove(x); Suo(k)[nome] = l.OrderBy(y => y).ToArray(); }

        string Applica(string k, string voce, object v)
        {
            string t = Convert.ToString(v, CultureInfo.InvariantCulture); bool si = v is bool && (bool)v; string sn = si ? " acceso" : " spento"; int punti = voce.IndexOf(':'); string cosa = punti < 0 ? voce : voce.Substring(0, punti), chi = punti < 0 ? "" : voce.Substring(punti + 1); var suo = Suo(k);
            switch (cosa)
            {
                case "rimedio": case "tutto": if (Collegato(k) || cosa == "rimedio" && chi != "collega") return ""; suo["collegato"] = true; return "collegato a llama.cpp";
                case "scollega": suo["collegato"] = false; return "scollegato";
                case "immagini": case "video": case "browser": case "ricerca": case "manuali": case "ragiona": case "aiutanti":
                    var m = Buoni().FirstOrDefault(x => x.Id + ":" == chi); if (m == null) return "";
                    Ramo(Ramo(suo, "modelli"), m.Id)[cosa] = si; return m.Nome + ": " + OpenCode.Nomi.First(n => n[0] == cosa)[1] + sn;
                case "copia":
                    var da = Buoni().FirstOrDefault(x => x.Id == chi); if (da == null) return ""; var occhi = OpenCode.ChiVede(Buoni());
                    foreach (var a in Buoni().Where(x => x.Id != chi)) foreach (var f in OpenCode.Nomi.Select(n => n[0])) if (f != "ragiona" || Gguf.Ragiona(a.File) != "") { bool acceso = Acceso(k, da, f); if ((f == "immagini" || f == "video") && !a.Vista && occhi == null) continue; Ramo(Ramo(suo, "modelli"), a.Id)[f] = acceso; }
                    return "funzioni di " + da.Nome + " date a tutti i modelli";
                case "modello": var i = Visibili(k).FirstOrDefault(x => x.Id == t); if (i == null) return ""; suo["modello"] = t; return "modello iniziale " + i.Nome;
                case "mostra":
                    var q = Buoni().FirstOrDefault(x => x.Id == chi); if (q == null) return ""; if (!si && Visibili(k).Count < 2) throw new InvalidDataException("almeno un modello deve restare in elenco");
                    Cambiane(k, "nascosti", chi, !si); return q.Nome + (si ? " di nuovo in elenco" : " tolto dall'elenco");
                case "mcp": if (!Insieme(k, "server").Contains(chi)) return ""; Cambiane(k, "spenti", chi, !si); return chi + sn;
                case "permesso":
                    var p = OpenCode.Permessi.FirstOrDefault(x => x[0] == chi); if (p == null || !new[] { "allow", "ask", "deny" }.Contains(t) || k == "codex" && chi == "shell" && t == "ask") return "";
                    Ramo(suo, "permessi")[chi] = t; return char.ToLower(p[1][0]) + p[1].Substring(1) + ": " + (t == "allow" ? "sì" : t == "ask" ? "chiede" : "no");
                case "riassunto": if (k == "copilot" || k == "codex") return ""; suo[cosa] = si; return "riassunto automatico" + sn;
                case "taglio": int n1 = Array.IndexOf(Tagli, t); if (n1 < 0 || n1 % 2 == 1) return ""; suo[cosa] = t; return "testo dei comandi " + Tagli[n1 + 1].ToLowerInvariant();
                case "essenziali": suo[cosa] = si; return "solo gli strumenti essenziali:" + sn;
                case "annullabile": suo[cosa] = si; return "annullare le modifiche" + sn;
                case "aggiorna": suo[cosa] = si; return "ricerca degli aggiornamenti:" + sn;
            }
            return "";
        }

        // ---------- aprire e provare ----------

        /// Ricorda se l'ultima prova vera è riuscita, e con quale versione.
        public void Esito(string k, bool si) { lock (chiave) { var r = Di(k); if (r == null) return; Suo(k)["provato"] = si ? r.Versione : ""; Salva(); } }

        public void Apri(string k, string dove)
        {
            lock (chiave) { if (!Collegato(k)) return; Prepara(k); }
            if (Negozio.Dentro)
            {
                // lo apre Esplora file: aperto da qui starebbe dentro il pacchetto, e un aggiornamento dello Store chiuderebbe anche lui
                Metti(F("apri.cmd"), "@echo off\r\nchcp 65001 >nul\r\ncd /d \"" + dove.Replace("%", "%%") + "\"\r\ncmd /k \"\"" + Comando(k).Replace("%", "%%") + "\"\"\r\n");
                Process.Start("explorer.exe", "\"" + F("apri.cmd") + "\""); return;
            }
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/k \"\"" + Comando(k) + "\"\"") { WorkingDirectory = dove, UseShellExecute = true });
        }
        /// La prova vera: apre il programma senza finestra e gli fa leggere una parola da un file. Vuoto = riuscita.
        public string Prova(string k)
        {
            lock (chiave) { if (!Collegato(k)) return "non è collegato"; Prepara(k); }
            string d = Path.Combine(Path.GetTempPath(), "zanmato-prova-" + Guid.NewGuid().ToString("N").Substring(0, 8)), parola = "zan" + new Random().Next(10000, 99999), chiede = "\"Read the file word.txt in this folder and reply with only the word written inside.\"";
            Directory.CreateDirectory(d);
            try
            {
                File.WriteAllText(Path.Combine(d, "word.txt"), parola);
                string t = Uscita(Comando(k), k == "codex" ? "exec --skip-git-repo-check " + chiede : "-p " + chiede, d, 600000);
                return t.Contains(parola) ? "" : t.Trim() == "" ? "nessuna risposta" : t.Trim();
            }
            finally { try { Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }
    }
}

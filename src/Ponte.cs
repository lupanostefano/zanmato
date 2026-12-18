// Il ponte fra gli altri harness (Claude Code, Codex, Copilot CLI, Pi) e llama.cpp, solo su questo PC.
// Ognuno parla a modo suo e manda cose che un modello locale rifiuta: qui si sistemano, e ogni modello riceve solo le funzioni accese in Zanmato.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Zanmato
{
    /// Cosa deve sapere il ponte di un modello dentro un harness.
    class Regolato
    {
        public Modello M; public string Occhi = "", Video = ""; public bool Immagini, Browser, Ricerca, Manuali, Aiutanti, Essenziali, SenzaPagine, SenzaCerca;
        public string Leva = "", Vietato = ""; public bool Ragiona, RagionaDiSuo; public int Taglio; public long Uscita; public HashSet<string> SenzaServer = new HashSet<string>();
    }

    class Ponte
    {
        public const string Web = "web", Manuali = "manuali", Cerca = "cerca", Mio = "zanmato";      // i server MCP che aggiunge Zanmato
        readonly Func<string> motore; readonly Func<string, string, Regolato> regola; readonly Action<string, string> visto; readonly Action<Exception> guasto; readonly string cartella;
        TcpListener ascolto; volatile bool fine;
        readonly Dictionary<string, string> guarda = new Dictionary<string, string>();                  // harness -> ultimo modello che guarda i video
        public int Porta { get; private set; }

        public Ponte(string cartella, Func<string> motore, Func<string, string, Regolato> regola, Action<string, string> visto, Action<Exception> guasto) { this.cartella = cartella; this.motore = motore; this.regola = regola; this.visto = visto; this.guasto = guasto; }

        public void Parti(int porta)
        {
            ascolto = new TcpListener(IPAddress.Loopback, porta) { ExclusiveAddressUse = true }; ascolto.Start(); Porta = porta;
            new Thread(() =>
            {
                while (!fine)
                {
                    TcpClient c; try { c = ascolto.AcceptTcpClient(); } catch (SocketException) { if (fine) return; continue; } catch (ObjectDisposedException) { return; } catch (InvalidOperationException) { return; }
                    new Thread(() => { try { c.NoDelay = true; Servi(c); } catch (IOException) { } catch (SocketException) { } catch (ObjectDisposedException) { } catch (Exception e) { guasto(e); } finally { c.Close(); } }) { IsBackground = true, Name = "ponte" }.Start();
                }
            }) { IsBackground = true, Name = "ponte" }.Start();
        }
        public void Ferma() { fine = true; if (ascolto != null) ascolto.Stop(); }

        // ---------- HTTP ----------

        class Richiesta { public string Metodo, Via; public Dictionary<string, string> Testa = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); public byte[] Corpo = new byte[0]; public string T(string k) { string v; return Testa.TryGetValue(k, out v) ? v : ""; } }

        static string Riga(Stream s)
        {
            var t = new StringBuilder(); int b;
            while ((b = s.ReadByte()) >= 0 && b != '\n') { if (t.Length > 32768) throw new IOException("riga troppo lunga"); if (b != '\r') t.Append((char)b); }
            return b < 0 && t.Length == 0 ? null : t.ToString();
        }
        static void Pieno(Stream s, byte[] b) { for (int i = 0; i < b.Length;) { int k = s.Read(b, i, b.Length - i); if (k <= 0) throw new IOException("richiesta a metà"); i += k; } }
        static Richiesta Leggi(Stream legge, Stream scrive)
        {
            string r = Riga(legge); if (string.IsNullOrEmpty(r)) return null;
            var p = r.Split(' '); if (p.Length < 3) return null;
            var q = new Richiesta { Metodo = p[0], Via = p[1] };
            while (!string.IsNullOrEmpty(r = Riga(legge))) { int d = r.IndexOf(':'); if (d > 0) q.Testa[r.Substring(0, d).Trim()] = r.Substring(d + 1).Trim(); }
            if (q.T("Expect").StartsWith("100", StringComparison.Ordinal)) { var c = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n"); scrive.Write(c, 0, c.Length); }
            if (q.T("Transfer-Encoding").IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var m = new MemoryStream();
                while (true)
                {
                    int n = Convert.ToInt32((Riga(legge) ?? "0").Split(';')[0].Trim(), 16); if (n == 0) { while (!string.IsNullOrEmpty(Riga(legge))) { } break; }
                    if (m.Length + n > 512L << 20) throw new IOException("richiesta troppo grande");
                    var b = new byte[n]; Pieno(legge, b); m.Write(b, 0, n); Riga(legge);
                }
                q.Corpo = m.ToArray();
            }
            else { long n; if (long.TryParse(q.T("Content-Length"), out n) && n > 0) { if (n > 512L << 20) throw new IOException("richiesta troppo grande"); q.Corpo = new byte[n]; Pieno(legge, q.Corpo); } }
            return q;
        }
        static void Rispondi(Stream s, int codice, string corpo, string tipo = "application/json")
        {
            var b = Encoding.UTF8.GetBytes(corpo); var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + codice + " OK\r\nContent-Type: " + tipo + "\r\nContent-Length: " + b.Length + "\r\nConnection: close\r\n\r\n");
            s.Write(h, 0, h.Length); s.Write(b, 0, b.Length); s.Flush();
        }
        static string Errore(string forma, string testo, string codice)
        {
            return forma == "messages" ? Scrivi(new { type = "error", error = new { type = "invalid_request_error", message = testo } }) : Scrivi(new { error = new { message = testo, type = "invalid_request_error", code = codice } });
        }

        static JavaScriptSerializer Grande() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 400 }; }
        static string Scrivi(object o) { return Grande().Serialize(o); }
        static object LeggiJson(string t) { try { return Grande().DeserializeObject(t); } catch (ArgumentException) { return null; } catch (InvalidOperationException) { return null; } }

        void Servi(TcpClient c)
        {
            var s = c.GetStream(); s.ReadTimeout = 60000; var q = Leggi(new BufferedStream(s, 65536), s); if (q == null) return;
            // una pagina web aperta nel browser non deve poter usare il ponte
            if (q.T("Origin") != "" || !Regex.IsMatch(q.T("Host"), @"^(127\.0\.0\.1|localhost)(:\d+)?$", RegexOptions.IgnoreCase)) { Rispondi(s, 403, "{}"); return; }
            string via = q.Via.Split('?')[0]; var pezzi = via.Split(new[] { '/' }, 3); string chi = pezzi.Length > 1 ? pezzi[1] : "", resto = "/" + (pezzi.Length > 2 ? pezzi[2] : "");
            if (q.Metodo == "HEAD" || q.Metodo == "GET" && resto == "/") { Rispondi(s, 200, ""); return; }
            if (resto == "/mcp" || resto == "/cerca") { if (q.Metodo != "POST") Rispondi(s, 405, ""); else Mcp(s, chi, q, resto == "/cerca"); return; }
            if (resto == "/permesso") { var d = PreTool; Rispondi(s, 200, d == null ? "{}" : d(chi, LeggiJson(Encoding.UTF8.GetString(q.Corpo)))); return; }
            string forma = resto.EndsWith("/messages") || resto.EndsWith("/count_tokens") ? "messages" : resto.EndsWith("/responses") ? "responses" : resto.EndsWith("/chat/completions") ? "chat" : "";
            if (forma == "" || q.Metodo != "POST") { Rispondi(s, 404, Errore(forma, "Zanmato non conosce questa richiesta: " + resto, "not_found")); return; }
            var corpo = LeggiJson(Encoding.UTF8.GetString(q.Corpo)) as Dictionary<string, object>;
            if (corpo == null) { Rispondi(s, 400, Errore(forma, "The request is not valid JSON.", "invalid_request")); return; }
            var r = regola(chi, Json.Testo(corpo, "model"));
            if (r == null) { Rispondi(s, 400, Errore(forma, "This model is not in Zanmato. Pick one of the models listed in Zanmato.", "model_not_found")); return; }
            var nomi = new Nomi(); Prepara(chi, forma, corpo, r, nomi, resto.EndsWith("/count_tokens"));
            Passa(c, s, forma, resto, Encoding.UTF8.GetBytes(Scrivi(corpo)), nomi, r);
        }
        /// Chi decide i permessi prima che Claude Code usi uno strumento.
        public Func<string, object, string> PreTool;

        HttpWebRequest Verso(string via, long lungo)
        {
            var q = (HttpWebRequest)WebRequest.Create(motore() + via); q.Method = "POST"; q.Proxy = null; q.ContentType = "application/json"; q.ContentLength = lungo; q.UserAgent = "zanmato";
            q.Timeout = Timeout.Infinite; q.ReadWriteTimeout = Timeout.Infinite; q.AllowWriteStreamBuffering = false; q.AllowAutoRedirect = false; q.KeepAlive = false; q.ServicePoint.Expect100Continue = false; q.ServicePoint.ConnectionLimit = 64;
            return q;
        }

        void Passa(TcpClient c, Stream s, string forma, string via, byte[] corpo, Nomi nomi, Regolato r)
        {
            HttpWebResponse x = null; HttpWebRequest q = Verso(via, corpo.Length); int finito = 0;
            // se l'utente interrompe, llama.cpp smette di lavorare
            var guardia = new Thread(() => { try { while (Volatile.Read(ref finito) == 0) { if (c.Client.Poll(200000, SelectMode.SelectRead) && c.Client.Available == 0) { q.Abort(); return; } Thread.Sleep(100); } } catch (SocketException) { q.Abort(); } catch (ObjectDisposedException) { } catch (NullReferenceException) { } }) { IsBackground = true };
            guardia.Start();
            try
            {
                try { using (var g = q.GetRequestStream()) g.Write(corpo, 0, corpo.Length); x = (HttpWebResponse)q.GetResponse(); }
                catch (WebException e)
                {
                    if (e.Status == WebExceptionStatus.RequestCanceled) return;
                    x = e.Response as HttpWebResponse;
                    if (x == null) { Rispondi(s, 400, Errore(forma, "The local model is off. Open Zanmato and press ON, then try again.", "engine_off")); return; }
                    string t; using (var l = new StreamReader(x.GetResponseStream(), Encoding.UTF8)) t = l.ReadToEnd();
                    var err = Json.Val(LeggiJson(t), "error"); string dice = Json.Testo(err, "message"); double usati = Json.Num(err, "n_prompt_tokens"), posto = Json.Num(err, "n_ctx");
                    // ognuno riconosce la memoria piena da parole sue: così riassume la chat invece di fermarsi
                    if (Json.Testo(err, "type") == "exceed_context_size_error") { Rispondi(s, 400, Errore(forma, forma == "messages" ? "prompt is too long: " + usati + " tokens > " + posto + " maximum" : "Your input exceeds the context window of this model: maximum context length is " + posto + " tokens, the request has " + usati + ".", "context_length_exceeded")); return; }
                    Rispondi(s, (int)x.StatusCode, Errore(forma, dice == "" ? "llama.cpp answered " + (int)x.StatusCode : dice, Json.Testo(err, "code"))); return;
                }
                string tipo = x.ContentType; bool righe = nomi.Servono;
                var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + (int)x.StatusCode + " OK\r\nContent-Type: " + tipo + "\r\nCache-Control: no-cache\r\nTransfer-Encoding: chunked\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length);
                using (var da = x.GetResponseStream())
                {
                    if (!righe) { var b = new byte[16384]; int n; while ((n = da.Read(b, 0, b.Length)) > 0) Pezzo(s, b, n); }
                    else using (var l = new StreamReader(da, Encoding.UTF8)) { string t; while ((t = l.ReadLine()) != null) { var b = Encoding.UTF8.GetBytes(nomi.Indietro(t) + "\n"); Pezzo(s, b, b.Length); } }
                }
                var z = Encoding.ASCII.GetBytes("0\r\n\r\n"); s.Write(z, 0, z.Length); s.Flush();
            }
            catch (WebException) { }                                   // interrotto a metà: la connessione si chiude e l'harness lo capisce
            finally { Volatile.Write(ref finito, 1); if (x != null) x.Close(); q.Abort(); }
        }
        static void Pezzo(Stream s, byte[] b, int n) { var h = Encoding.ASCII.GetBytes(n.ToString("x") + "\r\n"); s.Write(h, 0, h.Length); s.Write(b, 0, n); s.Write(new byte[] { 13, 10 }, 0, 2); s.Flush(); }

        // ---------- nomi degli strumenti di Codex ----------

        /// llama.cpp conosce solo funzioni semplici. Codex ne manda anche a gruppi e di testo libero: si traducono all'andata e al ritorno.
        class Nomi
        {
            public readonly Dictionary<string, string[]> Gruppi = new Dictionary<string, string[]>(); public readonly HashSet<string> Liberi = new HashSet<string>();
            public bool Servono { get { return Gruppi.Count > 0 || Liberi.Count > 0; } }
            public string Indietro(string riga)
            {
                string inizio = riga.StartsWith("data: ", StringComparison.Ordinal) ? "data: " : "";
                if (riga.Length < inizio.Length + 2 || riga[inizio.Length] != '{' || riga.IndexOf("\"function_call\"", StringComparison.Ordinal) < 0) return riga;
                var o = LeggiJson(riga.Substring(inizio.Length)); if (o == null) return riga;
                Gira(Json.Val(o, "item")); foreach (var x in Json.Lista(Json.Val(o, "output")).Concat(Json.Lista(Json.Val(Json.Val(o, "response"), "output")))) Gira(x);
                return inizio + Scrivi(o);
            }
            void Gira(object x)
            {
                var d = x as Dictionary<string, object>; if (Json.Testo(d, "type") != "function_call") return;
                string n = Json.Testo(d, "name"); string[] g;
                if (Gruppi.TryGetValue(n, out g)) { d["namespace"] = g[0]; d["name"] = g[1]; }
                else if (Liberi.Contains(n))
                {
                    string a = Json.Testo(d, "arguments"); var dentro = LeggiJson(a);
                    d["type"] = "custom_tool_call"; d["input"] = Json.Val(dentro, "input") is string ? Json.Testo(dentro, "input") : a; d.Remove("arguments");
                }
            }
        }

        // ---------- la richiesta ----------

        static readonly Dictionary<string, string[]> Aiuto = new Dictionary<string, string[]> {
            { "claude", new[] { "Agent", "Task", "SendMessage", "ListAgents", "Workflow" } }, { "codex", new[] { "multi_agent_*", "collaboration*", "list_agent_models", "spawn_agent", "send_input", "resume_agent", "wait_agent", "close_agent" } },
            { "copilot", new[] { "task", "read_agent", "list_agents", "write_agent", "run_dynamic_workflow", "dynamic_workflows_manage" } }, { "pi", new[] { "helper" } } };
        static readonly Dictionary<string, string[]> Rete_ = new Dictionary<string, string[]> { { "claude", new[] { "WebFetch" } }, { "copilot", new[] { "web_fetch" } } };
        /// Strumenti che con un modello locale non funzionano: la ricerca la fanno i server di chi ha fatto l'harness.
        static readonly Dictionary<string, string[]> Mai = new Dictionary<string, string[]> { { "claude", new[] { "WebSearch" } }, { "codex", new[] { "web_search" } }, { "copilot", new[] { "web_search", "semantic_code_search", "fetch_copilot_cli_documentation" } } };
        /// Con «Solo gli strumenti essenziali» restano questi, più quelli MCP.
        static readonly Dictionary<string, string[]> Base = new Dictionary<string, string[]> {
            { "claude", new[] { "Bash", "BashOutput", "KillShell", "PowerShell", "Read", "Edit", "Write", "Glob", "Grep", "WebFetch", "Agent", "Task", "TaskStop", "Skill", "TodoWrite", "TaskCreate", "TaskUpdate", "TaskList", "TaskGet", "AskUserQuestion", "EnterPlanMode", "ExitPlanMode", "NotebookEdit", "ToolSearch", "StructuredOutput" } },
            { "codex", new[] { "exec_command", "write_stdin", "shell*", "apply_patch", "view_image", "update_plan", "request_user_input", "multi_agent_*", "collaboration*" } },
            { "copilot", new[] { "powershell", "*_powershell", "bash", "*_bash", "view", "create", "edit", "apply_patch", "grep", "glob", "web_fetch", "ask_user", "task", "read_agent", "list_agents", "write_agent", "skill", "report_intent", "exit_plan_mode", "task_complete" } } };
        static bool Fra(Dictionary<string, string[]> d, string chi, string nome) { string[] l; return d.TryGetValue(chi, out l) && l.Any(x => x.Contains("*") ? Regex.IsMatch(nome, "^" + Regex.Escape(x).Replace(@"\*", ".*") + "$") : x == nome); }

        /// Da quale server MCP arriva uno strumento, e come si chiama lì. Vuoto = è dell'harness.
        static string Server(string chi, string nome, out string suo)
        {
            suo = nome;
            if (nome.StartsWith("mcp__", StringComparison.Ordinal)) { int i = nome.IndexOf("__", 5, StringComparison.Ordinal); if (i < 0) return nome.Substring(5); suo = nome.Substring(i + 2); return nome.Substring(5, i - 5); }
            if (chi == "copilot")
                foreach (var s in new[] { Web, Manuali, Cerca, Mio, "github-mcp-server" }) if (nome.StartsWith(s + "-", StringComparison.Ordinal)) { suo = nome.Substring(s.Length + 1); return s; }
            return "";
        }
        bool Tieni(string chi, string nome, Regolato r)
        {
            string suo, server = Server(chi, nome, out suo);
            if (server == Web) return r.Browser && OpenCode.SoloBrowser.Contains(suo);
            if (server == Manuali) return r.Manuali;
            if (server == Cerca) return r.Ricerca && !(suo == "web_search" ? r.SenzaCerca : r.SenzaPagine);
            if (server == Mio) return r.Video != "";
            if (server != "") { visto(chi, server); return !r.SenzaServer.Contains(server) && !(r.Essenziali && server == "github-mcp-server"); }
            if (Fra(Mai, chi, nome) || !r.Aiutanti && Fra(Aiuto, chi, nome) || (!r.Ricerca || r.SenzaPagine) && Fra(Rete_, chi, nome)) return false;
            return !r.Essenziali || !Base.ContainsKey(chi) || Fra(Base, chi, nome) || chi == "pi";
        }

        void Prepara(string chi, string forma, Dictionary<string, object> d, Regolato r, Nomi nomi, bool conta)
        {
            d["model"] = r.M.Id; if (r.Video != "") lock (guarda) guarda[chi] = r.Video;
            Strumenti(chi, forma, d, r, nomi); Ragionamento(d, r); Sistema(forma, d); if (r.Vietato != "") Avverti(forma, d, r.Vietato);
            // un modello che si incanta non deve scrivere finché finisce la memoria
            if (r.Uscita > 0 && forma == "responses" && Json.Num(d, "max_output_tokens") <= 0) d["max_output_tokens"] = r.Uscita;
            if (r.Uscita > 0 && forma == "chat" && Json.Num(d, "max_tokens") <= 0 && Json.Num(d, "max_completion_tokens") <= 0) d["max_tokens"] = r.Uscita;
            var lista = Json.Lista(Json.Val(d, forma == "responses" ? "input" : "messages"));
            if (r.Taglio > 0) foreach (var m in lista) Taglia(forma, m as Dictionary<string, object>, r.Taglio);
            if (!r.Immagini || r.Occhi != "") Presta(lista, r, conta);
        }

        void Strumenti(string chi, string forma, Dictionary<string, object> d, Regolato r, Nomi nomi)
        {
            var dentro = Json.Lista(Json.Val(d, "tools")); var fuori = new List<object>();
            foreach (var x in dentro)
            {
                var t = x as Dictionary<string, object>; if (t == null) continue; string tipo = Json.Testo(t, "type"), nome = Json.Testo(forma == "chat" ? Json.Val(t, "function") : t, "name");
                if (forma == "responses" && tipo == "namespace")
                {
                    foreach (var y in Json.Lista(Json.Val(t, "tools")).OfType<Dictionary<string, object>>())
                    {
                        string breve = Json.Testo(y, "name"), intero = nome.TrimEnd('_') + "__" + breve; if (Json.Testo(y, "type") != "function" || !(nome.StartsWith("mcp__", StringComparison.Ordinal) ? Tieni(chi, intero, r) : Tieni(chi, nome, r))) continue;
                        if (intero.Length > 64) intero = intero.Substring(0, 55) + "_" + Impronta(intero).Substring(0, 8);
                        nomi.Gruppi[intero] = new[] { nome, breve }; y["name"] = intero; y.Remove("strict"); y.Remove("defer_loading"); fuori.Add(y);
                    }
                    continue;
                }
                if (forma == "responses" && tipo == "custom" && Tieni(chi, nome, r))
                {
                    nomi.Liberi.Add(nome); string come = Json.Testo(Json.Val(t, "format"), "definition");
                    fuori.Add(new Dictionary<string, object> { { "type", "function" }, { "name", nome }, { "description", Json.Testo(t, "description") + (come == "" ? "" : "\nPut the whole text in \"input\". It must follow this grammar:\n" + come) },
                        { "parameters", new { type = "object", properties = new { input = new { type = "string" } }, required = new[] { "input" } } } });
                    continue;
                }
                if (forma == "responses" && tipo != "function" || forma == "messages" && tipo != "" && tipo != "custom") continue;      // strumenti che girano sui server di altri
                if (Tieni(chi, nome, r)) fuori.Add(t);
            }
            if (fuori.Count > 0) d["tools"] = fuori.ToArray(); else { d.Remove("tools"); d.Remove("tool_choice"); d.Remove("parallel_tool_calls"); }
            if (forma != "responses") return;
            // le chiamate già fatte tornano con lo stesso nome tradotto
            foreach (var m in Json.Lista(Json.Val(d, "input")).OfType<Dictionary<string, object>>())
            {
                string tipo = Json.Testo(m, "type"), gruppo = Json.Testo(m, "namespace");
                if (tipo == "function_call" && gruppo != "") { string n = Json.Testo(m, "name"), intero = gruppo.TrimEnd('_') + "__" + n; m["name"] = intero.Length > 64 ? intero.Substring(0, 55) + "_" + Impronta(intero).Substring(0, 8) : intero; m.Remove("namespace"); }
                else if (tipo == "custom_tool_call") { m["type"] = "function_call"; m["arguments"] = Scrivi(new { input = Json.Testo(m, "input") }); m.Remove("input"); }
                else if (tipo == "custom_tool_call_output") m["type"] = "function_call_output";
            }
        }

        /// Quanto pensare lo decide la leva di Zanmato: i livelli degli harness sono quelli dei loro modelli e qui darebbero errore.
        static void Ragionamento(Dictionary<string, object> d, Regolato r)
        {
            foreach (var k in new[] { "thinking", "output_config", "context_management", "reasoning_effort", "reasoning", "include", "client_metadata", "prompt_cache_key", "service_tier" }) d.Remove(k);
            if (r.Leva == "") return;
            var v = Json.Ogg(Json.Val(d, "chat_template_kwargs"));
            if (!r.Ragiona) v[r.Leva] = r.Leva == "enable_thinking" ? (object)false : "none"; else if (!r.RagionaDiSuo) v[r.Leva] = r.Leva == "enable_thinking" ? (object)true : "high";
            if (v.Count > 0) d["chat_template_kwargs"] = v;
        }

        /// Molti modelli accettano le istruzioni solo in cima. Quelle iniziali si uniscono, quelle che arrivano dopo diventano un promemoria dell'utente.
        static void Sistema(string forma, Dictionary<string, object> d)
        {
            string campo = forma == "responses" ? "input" : "messages"; var l = Json.Lista(Json.Val(d, campo)); if (l.Length == 0) return;
            var cima = new List<string>(); var fuori = new List<object>(); bool inizio = true;
            foreach (var x in l)
            {
                var m = x as Dictionary<string, object>; string ruolo = Json.Testo(m, "role");
                if (ruolo != "system" && ruolo != "developer") { if (m != null) inizio = false; fuori.Add(x); continue; }
                string t = SoloTesto(Json.Val(m, "content")); if (t == "") continue;
                if (inizio && forma != "messages") { cima.Add(t); continue; }
                object parte = new Dictionary<string, object> { { "type", forma == "responses" ? "input_text" : "text" }, { "text", "<system-reminder>\n" + t + "\n</system-reminder>" } };
                var prima = fuori.Count > 0 ? fuori[fuori.Count - 1] as Dictionary<string, object> : null;
                if (Json.Testo(prima, "role") == "user") prima["content"] = (Json.Val(prima, "content") is string ? new object[] { new Dictionary<string, object> { { "type", forma == "responses" ? "input_text" : "text" }, { "text", Json.Testo(prima, "content") } } } : Json.Lista(Json.Val(prima, "content"))).Concat(new[] { parte }).ToArray();
                else { var nuovo = new Dictionary<string, object> { { "role", "user" }, { "content", new[] { parte } } }; if (forma == "responses") nuovo["type"] = "message"; fuori.Add(nuovo); }
            }
            if (cima.Count > 0)
            {
                string tutto = string.Join("\n\n", cima.ToArray());
                if (forma == "responses") d["instructions"] = (Json.Testo(d, "instructions") + "\n\n" + tutto).Trim(); else fuori.Insert(0, new Dictionary<string, object> { { "role", "system" }, { "content", tutto } });
            }
            d[campo] = fuori.ToArray();
        }
        /// Senza saperlo, un modello a cui manca uno strumento continua a cercarne un altro, anche attraverso gli aiutanti.
        static void Avverti(string forma, Dictionary<string, object> d, string cosa)
        {
            string t = "The user has turned these off in Zanmato: " + cosa + ". They do not work for you or for any helper. If a request needs one of them, do not look for another way: say at once that it is turned off in Zanmato.";
            if (forma == "responses") { d["instructions"] = (Json.Testo(d, "instructions") + "\n\n" + t).Trim(); return; }
            if (forma == "messages") { object s = Json.Val(d, "system"); d["system"] = s is object[] ? (object)((object[])s).Concat(new object[] { new { type = "text", text = t } }).ToArray() : (Convert.ToString(s) + "\n\n" + t).Trim(); return; }
            var l = Json.Lista(Json.Val(d, "messages")); var primo = l.FirstOrDefault() as Dictionary<string, object>;
            if (Json.Testo(primo, "role") == "system") primo["content"] = (SoloTesto(Json.Val(primo, "content")) + "\n\n" + t).Trim(); else d["messages"] = new object[] { new Dictionary<string, object> { { "role", "system" }, { "content", t } } }.Concat(l).ToArray();
        }
        static string SoloTesto(object c) { return c is string ? (string)c : string.Join("\n", Json.Lista(c).Select(x => Json.Testo(x, "text")).Where(x => x != "").ToArray()); }

        // ---------- testo lungo degli strumenti ----------

        static string Corto(string t, int max) { return t.Length <= max ? t : t.Substring(0, max * 2 / 3) + "\n[... " + (t.Length - max) + " characters cut here: ask for a smaller part ...]\n" + t.Substring(t.Length - max / 3); }
        static void Taglia(string forma, Dictionary<string, object> m, int max)
        {
            if (m == null) return;
            if (forma == "chat" && Json.Testo(m, "role") == "tool") TagliaIn(m, "content", max);
            else if (forma == "responses" && Json.Testo(m, "type") == "function_call_output") TagliaIn(m, "output", max);
            else if (forma == "messages") foreach (var x in Json.Lista(Json.Val(m, "content")).OfType<Dictionary<string, object>>()) if (Json.Testo(x, "type") == "tool_result") TagliaIn(x, "content", max);
        }
        static void TagliaIn(Dictionary<string, object> d, string k, int max)
        {
            var v = Json.Val(d, k); if (v is string) { d[k] = Corto((string)v, max); return; }
            foreach (var x in Json.Lista(v).OfType<Dictionary<string, object>>()) if (Json.Val(x, "text") is string) x["text"] = Corto((string)x["text"], max);
        }

        // ---------- immagini per chi non le vede ----------

        static string Impronta(string t) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(t))).Replace("-", "").ToLowerInvariant(); }
        /// L'indirizzo data: di un'immagine, in una qualunque delle tre forme.
        static string Immagine(object p)
        {
            string tipo = Json.Testo(p, "type"); object s = Json.Val(p, "source"), u = Json.Val(p, "image_url");
            if (tipo == "image" && Json.Testo(s, "type") == "base64") return "data:" + Json.Testo(s, "media_type") + ";base64," + Json.Testo(s, "data");
            if (tipo == "image_url" || tipo == "input_image") return u is string ? (string)u : Json.Testo(u, "url");
            return "";
        }
        void Presta(object[] messaggi, Regolato r, bool conta)
        {
            string domanda = "";
            foreach (var m in messaggi)
            {
                if (Json.Testo(m, "role") == "user") { string t = Regex.Replace(SoloTesto(Json.Val(m, "content")), @"<(system[-_]reminder|environment_context|current_datetime)>.*?</\1>", "", RegexOptions.Singleline).Trim(); if (t != "") domanda = t.Length > 600 ? t.Substring(0, 600) : t; }
                foreach (var k in new[] { "content", "output" }) GiraImmagini(Json.Lista(Json.Val(m, k)), domanda, r, conta);
            }
        }
        void GiraImmagini(object[] l, string domanda, Regolato r, bool conta)
        {
            var qui = Enumerable.Range(0, l.Length).Where(i => Immagine(l[i]) != "").ToList();
            if (qui.Count > 0)
            {
                string t = "images are turned off for you. Tell the user they can turn them on in Zanmato";
                if (r.Occhi != "" && !conta) try { t = Descrivi(qui.Select(i => Immagine(l[i])).ToArray(), domanda, r.Occhi); } catch (Exception e) { if (!(e is WebException || e is IOException || e is InvalidDataException)) throw; t = "the description failed: " + e.Message + ". Tell the user."; }
                for (int n = 0; n < qui.Count; n++) l[qui[n]] = new Dictionary<string, object> { { "type", Json.Testo(l[qui[n]], "type") == "input_image" ? "input_text" : "text" }, { "text", "[Image: " + (n > 0 ? "described above" : t) + "]" } };
            }
            foreach (var x in l) if (Json.Val(x, "content") is object[]) GiraImmagini((object[])Json.Val(x, "content"), domanda, r, conta);
        }
        string Descrivi(string[] foto, string domanda, string occhi)
        {
            string f = Path.Combine(cartella, "immagini", Impronta(occhi + "|" + domanda + "|" + string.Join("|", foto)) + ".txt"), testo;
            lock (guarda) testo = File.Exists(f) ? File.ReadAllText(f) : "";
            if (testo == "")
            {
                bool piu = foto.Length > 1; var parti = new List<object> { new { type = "text", text = "Another assistant cannot see " + (piu ? "these " + foto.Length + " images, given in order," : "this image") + " and relies on your words. Describe " + (piu ? "each one, then what changes from one to the next and how they relate" : "it precisely") +
                    ": subjects, shapes, positions, actions, colors, setting. If there is text, copy it exactly. Say when something is unclear instead of guessing." + (domanda == "" ? "" : "\nThe user asked: " + domanda) } };
                parti.AddRange(foto.Select(x => (object)new { type = "image_url", image_url = new { url = x } }));
                testo = Chiedi(occhi, Scrivi(parti.ToArray()));
                lock (guarda) { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, testo); }
            }
            return "you cannot see images, so " + occhi + " described " + (foto.Length > 1 ? "all " + foto.Length + " of them" : "it") + " for you:\n" + testo;
        }
        /// Una domanda a un modello che vede. «parti» è già JSON, perché un video non sta in memoria due volte.
        string Chiedi(string occhi, string parti)
        {
            var b = Encoding.UTF8.GetBytes("{\"model\":" + Scrivi(occhi) + ",\"max_tokens\":2000,\"temperature\":0.2,\"chat_template_kwargs\":{\"enable_thinking\":false},\"messages\":[{\"role\":\"user\",\"content\":" + parti + "}]}");
            var q = Verso("/v1/chat/completions", b.Length); q.Timeout = 600000; string t;
            try { using (var g = q.GetRequestStream()) g.Write(b, 0, b.Length); using (var x = q.GetResponse()) using (var l = new StreamReader(x.GetResponseStream(), Encoding.UTF8)) t = l.ReadToEnd(); }
            catch (WebException e) { if (e.Response == null) throw; using (var l = new StreamReader(e.Response.GetResponseStream(), Encoding.UTF8)) t = l.ReadToEnd(); }
            var o = LeggiJson(t); string dice = Json.Testo(Json.Val(Json.Lista(Json.Val(o, "choices")).FirstOrDefault(), "message"), "content").Trim();
            if (dice == "") { string e = Json.Testo(Json.Val(o, "error"), "message"); throw new InvalidDataException(e == "" ? "llama.cpp gave no answer" : e); }
            return dice;
        }

        // ---------- strumenti di Zanmato: video e ricerca ----------

        static object Strumento(string nome, string spiega, object campi, params string[] servono) { return new { name = nome, description = spiega, annotations = new { readOnlyHint = true }, inputSchema = new { type = "object", properties = campi, required = servono } }; }
        static object Testo_(string spiega) { return new { type = "string", description = spiega }; }
        static readonly object[] PerVideo = { Strumento("watch_video", "Watch a local video file and answer a question about what happens in it, in order and with the seconds. No sound.", new { path = Testo_("Absolute path of the video file"), question = Testo_("What to look for") }, "path", "question") };
        static readonly object[] PerCerca = { Strumento("web_search", "Search the web. Returns titles, addresses and the relevant parts of the pages.", new { query = Testo_("What to look for, in plain words") }, "query"), Strumento("web_fetch", "Read a web page as text.", new { url = Testo_("Full address of the page") }, "url") };

        void Mcp(Stream s, string chi, Richiesta q, bool cerca)
        {
            var m = LeggiJson(Encoding.UTF8.GetString(q.Corpo)); string cosa = Json.Testo(m, "method"); object id = Json.Val(m, "id"), p = Json.Val(m, "params"), r;
            if (id == null) { Rispondi(s, 202, ""); return; }
            if (cosa == "initialize") r = new { protocolVersion = Json.Testo(p, "protocolVersion") == "" ? "2025-06-18" : Json.Testo(p, "protocolVersion"), capabilities = new { tools = new { listChanged = false } }, serverInfo = new { name = "zanmato", version = "1" } };
            else if (cosa == "ping") r = new Dictionary<string, object>();
            else if (cosa == "tools/list") r = new { tools = cerca ? PerCerca : PerVideo };
            else if (cosa == "tools/call") { bool no; string t = cerca ? Web_(Json.Testo(p, "name"), Json.Val(p, "arguments"), out no) : Video(chi, Json.Val(p, "arguments"), out no); r = new { content = new[] { new { type = "text", text = t } }, isError = no }; }
            else { Rispondi(s, 200, Scrivi(new { jsonrpc = "2.0", id, error = new { code = -32601, message = "Method not found" } })); return; }
            Rispondi(s, 200, Scrivi(new { jsonrpc = "2.0", id, result = r }));
        }
        /// La ricerca di Exa, gratuita e senza iscrizione: la stessa che usa OpenCode.
        static string Web_(string nome, object a, out bool no)
        {
            no = true; bool legge = nome == "web_fetch"; string cosa = Json.Testo(a, legge ? "url" : "query"); if (cosa == "") return legge ? "Give the address of the page." : "Give something to search for.";
            object chiede = legge ? (object)new { urls = new[] { cosa }, maxCharacters = 12000 } : new { query = cosa, objective = cosa, numResults = 5 };
            var b = Encoding.UTF8.GetBytes(Scrivi(new { jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name = legge ? "web_fetch_exa" : "web_search_exa", arguments = chiede } }));
            try
            {
                var q = (HttpWebRequest)WebRequest.Create("https://mcp.exa.ai/mcp"); q.Method = "POST"; q.ContentType = "application/json"; q.Accept = "application/json, text/event-stream"; q.UserAgent = "zanmato"; q.Timeout = 45000; q.ReadWriteTimeout = 45000;
                using (var g = q.GetRequestStream()) g.Write(b, 0, b.Length); string t; using (var x = q.GetResponse()) using (var l = new StreamReader(x.GetResponseStream(), Encoding.UTF8)) t = l.ReadToEnd();
                var o = t.StartsWith("{") ? LeggiJson(t) : t.Split('\n').Where(x => x.StartsWith("data:")).Select(x => LeggiJson(x.Substring(5))).FirstOrDefault(x => Json.Val(x, "result") != null || Json.Val(x, "error") != null);
                string dice = SoloTesto(Json.Val(Json.Val(o, "result"), "content")); no = dice == "" || Json.Si(Json.Val(o, "result"), "isError");
                return dice != "" ? dice : "The search gave no answer. " + Json.Testo(Json.Val(o, "error"), "message");
            }
            catch (Exception e) { if (!(e is WebException || e is IOException)) throw; return "The web search did not work: " + e.Message + " Tell the user."; }
        }
        string Video(string chi, object a, out bool no)
        {
            no = true; string f = Json.Testo(a, "path"), occhi; lock (guarda) if (!guarda.TryGetValue(chi, out occhi)) occhi = "";
            if (occhi == "") return "Watching videos is off for this model. The user can turn it on in Zanmato.";
            try
            {
                if (!Path.IsPathRooted(f)) return "Give the absolute path of the video.";
                var i = new FileInfo(f); if (!i.Exists) return "There is no file at " + f;
                if (!Regex.IsMatch(i.Extension, @"^\.(mp4|mov|mkv|webm|avi|m4v|mpe?g|wmv|gif|ts|3gp)$", RegexOptions.IgnoreCase)) return "This is not a video file.";
                if (i.Length > 200000000) return "The video is too big (" + i.Length / 1000000 + " MB, limit 200). Ask the user for a shorter one.";
                string t = Chiedi(occhi, "[{\"type\":\"text\",\"text\":" + Scrivi("Watch the video in order and answer. Give the seconds. Report only what is visible and say when you are not sure.\n" + Json.Testo(a, "question")) + "},{\"type\":\"input_video\",\"input_video\":{\"data\":\"" + Convert.ToBase64String(File.ReadAllBytes(f)) + "\"}}]");
                no = false; return t;
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is WebException || e is InvalidDataException || e is ArgumentException || e is UnauthorizedAccessException || e is NotSupportedException)) throw;
                return "The video could not be watched: " + e.Message + (Regex.IsMatch(e.Message, "load image|audio file", RegexOptions.IgnoreCase) ? ". llama.cpp needs ffmpeg and ffprobe to read videos." : "") + " Tell the user.";
            }
        }
    }
}

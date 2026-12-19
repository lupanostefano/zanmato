// Il ponte e le ricette degli altri harness, con un llama.cpp finto e programmi finti. Niente rete, niente scheda video, niente modelli.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Zanmato;

class ProvaPonte
{
    static int rossi; static string dati; static Profilo p; static Altri h; static List<Modello> elenco;
    static void Vero(bool si, string cosa) { if (!si) rossi++; Console.WriteLine((si ? "  ok   " : "  NO   ") + cosa); }
    static bool Attendi(Func<bool> f) { for (int i = 0; i < 600; i++) { if (f()) return true; Thread.Sleep(50); } return false; }

    // ---------- il llama.cpp finto: ricorda l'ultima richiesta e risponde quello che gli si dice ----------
    static readonly List<object> chiesti = new List<object>(); static string risponde = "{}", tipo = "application/json"; static int codice = 200; static TcpListener motore;
    static void Motore_()
    {
        motore = new TcpListener(IPAddress.Loopback, p.Porta); motore.Start();
        new Thread(() =>
        {
            while (true)
            {
                TcpClient c; try { c = motore.AcceptTcpClient(); } catch (SocketException) { return; }
                try
                {
                    var s = c.GetStream(); var t = new StringBuilder(); int b; while ((b = s.ReadByte()) >= 0) { t.Append((char)b); if (t.Length > 3 && t.ToString(t.Length - 4, 4) == "\r\n\r\n") break; }
                    var m = System.Text.RegularExpressions.Regex.Match(t.ToString(), @"Content-Length: (\d+)"); var corpo = new byte[m.Success ? int.Parse(m.Groups[1].Value) : 0];
                    for (int i = 0; i < corpo.Length;) i += s.Read(corpo, i, corpo.Length - i);
                    var o = Json.Leggi(Encoding.UTF8.GetString(corpo)); string r = risponde; int k = codice, tanti; lock (chiesti) { chiesti.Add(o); tanti = chiesti.Count; }
                    if (Json.Num(o, "max_tokens") == 2000) { r = "{\"choices\":[{\"message\":{\"content\":\"A red square.\"}}]}"; k = 200; }      // la domanda a chi vede
                    var f = Encoding.UTF8.GetBytes(r); var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + k + " X\r\nContent-Type: " + tipo + "\r\nContent-Length: " + f.Length + "\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(f, 0, f.Length);
                }
                catch (IOException) { } finally { c.Close(); }
            }
        }) { IsBackground = true }.Start();
    }
    static object Ultimo { get { lock (chiesti) return chiesti.LastOrDefault(); } }
    static int Quanti { get { lock (chiesti) return chiesti.Count; } }

    static string Manda(string via, object corpo, out int stato, string origine = null)
    {
        var q = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + p.Ponte + via); q.Method = "POST"; q.Proxy = null; q.ContentType = "application/json"; q.Timeout = 20000; if (origine != null) q.Headers["Origin"] = origine;
        var b = Encoding.UTF8.GetBytes(corpo as string ?? Json.Scrivi(corpo)); using (var g = q.GetRequestStream()) g.Write(b, 0, b.Length);
        HttpWebResponse r; try { r = (HttpWebResponse)q.GetResponse(); } catch (WebException e) { r = (HttpWebResponse)e.Response; }
        using (r) using (var l = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) { stato = (int)r.StatusCode; return l.ReadToEnd(); }
    }
    static string Manda(string via, object corpo) { int s; return Manda(via, corpo, out s); }
    static string[] Nomi(object corpo) { return Json.Lista(Json.Val(corpo, "tools")).Select(x => Json.Testo(x, "name") != "" ? Json.Testo(x, "name") : Json.Testo(Json.Val(x, "function"), "name")).ToArray(); }
    static object Uno(object o, string k, int i) { return Json.Lista(Json.Val(o, k)).ElementAtOrDefault(i); }
    static object F(string nome) { return new { type = "function", function = new { name = nome, parameters = new { type = "object" } } }; }

    static void Finto(string k, string versione) { string f = Path.Combine(p.HarnessCasa, "bin", k + ".cmd"); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, "@echo " + versione + " (finto)\r\n"); }

    static int Main(string[] a)
    {
        dati = a[0]; Directory.CreateDirectory(dati); string foto = "iVBORw0KGgo=", gguf = Path.Combine(dati, "m.gguf"); File.WriteAllText(gguf, "");
        File.WriteAllText(Path.Combine(dati, "p.json"), Json.Scrivi(new { Nome = "ponte", Dati = dati, HarnessCasa = Path.Combine(dati, "casa"), OpenCode = Path.Combine(dati, "oc"), Porta = Rete.Libera(26100) }));
        p = Profilo.Carica(Path.Combine(dati, "p.json")); new OpenCode(p); Motore_();
        foreach (var x in new[] { "claude 2.1.352", "codex 0.179.0", "copilot 1.0.128", "pi 0.9.0" }) Finto(x.Split(' ')[0], x.Split(' ')[1]);
        Func<string, bool, long, Modello> nuovo = (id, vista, c) => new Modello { Id = id, Nome = id.ToUpperInvariant(), File = gguf, Vista = vista, Contesto = c, Avvio = id == "cieco", Proprie = new Dictionary<string, string>(), Comuni = new Dictionary<string, string>() };
        elenco = new List<Modello> { nuovo("cieco", false, 65536), nuovo("occhi", true, 16384) };
        h = new Altri(p, () => elenco, e => { rossi++; Console.WriteLine("  NO   guasto: " + e); });

        Console.WriteLine("Riconoscere OpenCode");
        Func<OpenCode, string> vede = o => { var x = o.Pacco(elenco); return x == null ? "" : Json.Testo(x, "versione") + (Json.Si(x, "subito") ? " due" : ""); };
        Vero(vede(new OpenCode(p)) == "", "se non c'è, non c'è la scheda");
        Finto("opencode", "2.6.4"); var oc = new OpenCode(p); Vero(Attendi(() => vede(oc) == "2.6.4 due"), "quello da terminale, con la versione chiesta a lui: " + vede(oc));
        string app = Path.Combine(p.HarnessCasa, "opencode-app"); Directory.CreateDirectory(app); File.Copy(Path.Combine(Environment.SystemDirectory, "where.exe"), Path.Combine(app, "OpenCode.exe")); Vero(vede(new OpenCode(p)).StartsWith("10.") && OpenCode.App(p.HarnessCasa).EndsWith("OpenCode.exe"), "l'app fino alla 2.5");
        File.Move(Path.Combine(app, "OpenCode.exe"), Path.Combine(app, "opencode-desktop.exe")); Vero(vede(new OpenCode(p)).StartsWith("10.") && OpenCode.App(p.HarnessCasa).EndsWith("opencode-desktop.exe"), "l'app dalla 2.6, che ha cambiato nome");

        Console.WriteLine("Riconoscere e collegare");
        Vero(Attendi(() => h.Trovati().Length == 4 && h.Mancano().Length == 0 && Json.Testo(h.Pacco("codex"), "versione") == "0.179.0" && Json.Testo(h.Pacco("pi"), "versione") != ""), "trova i quattro programmi con la versione");
        Vero(Json.Testo(h.Pacco("pi"), "illeggibile").Contains("0.9.0") == false && h.Pacco("pi").ContainsKey("illeggibile"), "una versione troppo vecchia chiede di aggiornare");
        Finto("pi", "1.10.0");
        Directory.CreateDirectory(Path.Combine(p.HarnessCasa, "codex")); string profilo = Path.Combine(p.HarnessCasa, "codex", "zanmato.config.toml"); File.WriteAllText(profilo, "model = \"mio\"");
        Vero(h.Cambia("codex", "rimedio:collega", true) == "" && File.ReadAllText(profilo) == "model = \"mio\"" && Json.Testo(h.Pacco("codex"), "guasto") != "", "non tocca un profilo di Codex scritto da altri");
        File.Delete(profilo);
        foreach (var k in new[] { "claude", "codex", "copilot", "pi" }) Vero(h.Cambia(k, "rimedio:collega", true) != "" && File.Exists(h.Comando(k)) && File.Exists(h.FileDi(k)), "collega " + k);
        Vero(Directory.GetFiles(Path.Combine(p.HarnessCasa, "codex")).Length == 1 && !Directory.Exists(Path.Combine(p.HarnessCasa, "claude")), "fuori dai dati di Zanmato c'è solo il profilo di Codex");

        string cl = File.ReadAllText(h.FileDi("claude")), co = File.ReadAllText(profilo), cp = File.ReadAllText(h.Comando("copilot")), pi = File.ReadAllText(h.FileDi("pi")); var dice = Json.Val(Json.Leggi(cl), "permissions");
        Vero(new[] { "WebFetch", "mcp__cerca__web_fetch", "mcp__cerca__web_search" }.All(x => Json.Lista(Json.Val(dice, "ask")).Contains(x) && !Json.Lista(Json.Val(dice, "allow")).Contains(x)), "internet: di partenza Claude Code chiede");
        Vero(co.Contains("network_access = false") && co.Contains("[mcp_servers.cerca]") && co.Contains("default_tools_approval_mode = \"prompt\"\n\n[mcp_servers.cerca.tools.web_fetch]\napproval_mode = \"prompt\""), "e anche Codex, con i comandi senza rete");
        Vero(cp.Contains("--additional-mcp-config") && !cp.Contains("cerca(") && !cp.Contains("--allow-all-urls"), "e Copilot CLI"); Vero(Json.Testo(Json.Val(Json.Leggi(pi), "permessi"), "websearch") == "ask" && Json.Testo(Json.Val(Json.Leggi(pi), "permessi"), "webfetch") == "ask", "e Pi");
        h.Cambia("codex", "permesso:websearch", "allow"); h.Cambia("codex", "permesso:webfetch", "allow"); Vero(File.ReadAllText(profilo).Contains("network_access = true") && !File.ReadAllText(profilo).Contains("\"prompt\""), "chi sceglie «Sì» non viene più interrotto");

        Console.WriteLine("Claude Code");
        int s; risponde = "{\"ok\":1}"; string r = Manda("/claude/v1/messages?beta=true", new { model = "cieco", max_tokens = 10, thinking = new { type = "adaptive" }, output_config = new { effort = "high" }, system = "S", tools = new object[] { new { name = "Read" }, new { name = "Agent" }, new { name = "WebSearch", type = "web_search_20250305" }, new { name = "CronCreate" }, new { name = "mcp__web__browser_click" }, new { name = "mcp__mio__x" } },
            messages = new object[] { new { role = "user", content = "ciao" }, new { role = "system", content = "nota" } } }, out s);
        Vero(s == 200 && r == risponde, "la risposta torna uguale");
        Vero(Json.Val(Ultimo, "thinking") == null && Json.Val(Ultimo, "output_config") == null, "toglie i livelli di ragionamento degli altri modelli");
        Vero(string.Join(" ", Nomi(Ultimo)) == "Read Agent mcp__mio__x", "passano solo gli strumenti accesi: " + string.Join(" ", Nomi(Ultimo)));
        Vero(Json.Lista(Json.Val(Ultimo, "messages")).Length == 1 && Json.Scrivi(Uno(Ultimo, "messages", 0)).Contains("nota"), "le istruzioni a metà diventano un promemoria");
        h.Cambia("claude", "aiutanti:cieco:", false); h.Cambia("claude", "essenziali", false); Manda("/claude/v1/messages", new { model = "cieco", tools = new object[] { new { name = "Agent" }, new { name = "CronCreate" } }, messages = new object[0] });
        Vero(string.Join(" ", Nomi(Ultimo)) == "CronCreate", "spegnere gli aiutanti vale subito");
        Vero(Json.Lista(h.Pacco("claude")["gruppi"]).Any(g => Json.Testo(g, "titolo").StartsWith("I tuoi strumenti")), "mostra gli strumenti MCP dell'utente");
        h.Cambia("claude", "mcp:mio", false); Manda("/claude/v1/messages", new { model = "cieco", tools = new object[] { new { name = "mcp__mio__x" } }, messages = new object[0] }); Vero(Json.Val(Ultimo, "tools") == null, "e li spegne");
        Manda("/claude/v1/messages", new { model = "claude-haiku-4-5", messages = new object[0] }); Vero(Json.Testo(Ultimo, "model") == "cieco", "un nome interno dell'harness usa il modello iniziale");
        codice = 400; risponde = "{\"error\":{\"type\":\"exceed_context_size_error\",\"message\":\"x\",\"n_prompt_tokens\":9000,\"n_ctx\":8192}}"; r = Manda("/claude/v1/messages", new { model = "cieco", messages = new object[0] }, out s);
        Vero(s == 400 && r.Contains("prompt is too long: 9000 tokens") && r.Contains("8192 maximum"), "la memoria piena si dice come se l'aspetta Claude Code");
        r = Manda("/codex/v1/responses", new { model = "cieco", input = new object[0] }); Vero(r.Contains("context_length_exceeded"), "e come se l'aspetta Codex"); codice = 200;
        string qui = Path.Combine(dati, "progetto"); Func<string, string, string> chiede = (t, f) => Json.Testo(Json.Val(Json.Leggi(Manda("/claude/permesso", new { tool_name = t, cwd = qui, tool_input = new { file_path = f } })), "hookSpecificOutput"), "permissionDecision");
        Vero(File.ReadAllText(h.FileDi("claude")).Contains("\"defaultMode\":\"default\""), "permessi: niente modalità che approva da sola");
        Vero(chiede("Read", Path.Combine(qui, "a.txt")) == "" && chiede("Read", Path.Combine(dati, "a.txt")) == "", "permessi: senza scelte decide Claude Code, che chiede");
        h.Cambia("claude", "permesso:external_directory", "deny"); Vero(chiede("Read", Path.Combine(qui, @"..\a.txt")) == "deny" && chiede("Read", qui + "2\\a.txt") == "deny" && chiede("Read", Path.Combine(qui, "a.txt")) == "", "permessi: «No» fuori dal progetto");
        Manda("/claude/v1/messages", new { model = "cieco", system = "S", messages = new object[0] }); Vero(Json.Testo(Ultimo, "system").StartsWith("S") && Json.Testo(Ultimo, "system").Contains("files outside the project folder"), "il modello sa che cosa è vietato");
        h.Cambia("claude", "permesso:edit", "allow"); Vero(chiede("Edit", Path.Combine(qui, "a.txt")) == "allow" && chiede("Edit", @"C:\a.txt") == "deny", "permessi: modifiche libere solo dentro");

        Console.WriteLine("Codex");
        tipo = "text/event-stream"; risponde = "event: x\ndata: {\"type\":\"response.output_item.done\",\"item\":{\"type\":\"function_call\",\"name\":\"multi_agent_v1__spawn_agent\",\"arguments\":\"{}\"}}\n\ndata: {\"type\":\"response.output_item.done\",\"item\":{\"type\":\"function_call\",\"name\":\"apply_patch\",\"arguments\":\"{\\\"input\\\":\\\"*** Begin\\\"}\"}}\n\n";
        r = Manda("/codex/v1/responses", new { model = "cieco", instructions = "I", reasoning = new { effort = "high" }, tools = new object[] { new { type = "function", name = "exec_command" }, new { type = "namespace", name = "multi_agent_v1", tools = new[] { new { type = "function", name = "spawn_agent" } } }, new { type = "custom", name = "apply_patch", description = "d", format = new { definition = "start: x" } }, new { type = "web_search" } },
            input = new object[] { new { type = "message", role = "developer", content = new[] { new { type = "input_text", text = "D" } } }, new { type = "message", role = "user", content = new[] { new { type = "input_text", text = "ciao" } } }, new { type = "function_call", @namespace = "multi_agent_v1", name = "spawn_agent", arguments = "{}", call_id = "1" }, new { type = "custom_tool_call", name = "apply_patch", input = "P", call_id = "2" } } });
        Vero(string.Join(" ", Nomi(Ultimo)) == "exec_command multi_agent_v1__spawn_agent apply_patch", "gli strumenti a gruppi diventano semplici");
        Vero(Json.Testo(Ultimo, "instructions") == "I\n\nD" && Json.Lista(Json.Val(Ultimo, "input")).Length == 3 && Json.Testo(Uno(Ultimo, "input", 1), "name") == "multi_agent_v1__spawn_agent" && Json.Testo(Uno(Ultimo, "input", 2), "type") == "function_call", "istruzioni e chiamate passate si traducono"); Vero(Json.Num(Ultimo, "max_output_tokens") == 16384, "una risposta senza limite ne riceve uno");
        Vero(r.Contains("\"namespace\":\"multi_agent_v1\"") && r.Contains("\"name\":\"spawn_agent\"") && r.Contains("\"custom_tool_call\"") && r.Contains("\"input\":\"*** Begin\""), "la risposta torna con i nomi di Codex"); tipo = "application/json"; risponde = "{}";
        h.Cambia("codex", "permesso:edit", "ask"); string toml = File.ReadAllText(profilo); Vero(toml.Contains("sandbox_mode = \"read-only\"") && toml.Contains("approval_policy = \"on-request\""), "permessi nel profilo di Codex");
        h.Cambia("codex", "permesso:edit", "deny"); Vero(File.ReadAllText(profilo).Contains("sandbox_approval = false, rules = false, mcp_elicitations = true"), "modifiche vietate: non si esce dal recinto, ma la domanda per il web arriva"); h.Cambia("codex", "permesso:edit", "ask");
        Vero(h.Cambia("codex", "permesso:shell", "ask") == "", "una scelta che Codex non ha viene rifiutata");

        Console.WriteLine("Immagini, testo lungo, ragionamento");
        var conFoto = new { model = "cieco", messages = new object[] { new { role = "user", content = new object[] { new { type = "text", text = "che colore?" }, new { type = "image_url", image_url = new { url = "data:image/png;base64," + foto } } } } } };
        Manda("/copilot/v1/chat/completions", conFoto); Vero(!Json.Scrivi(Ultimo).Contains(foto) && Json.Scrivi(Ultimo).Contains("turned off"), "immagini spente: il modello lo sa");
        h.Cambia("copilot", "immagini:cieco:", true); int prima = Quanti; Manda("/copilot/v1/chat/completions", conFoto); Vero(Quanti == prima + 2 && Json.Scrivi(Ultimo).Contains("A red square.") && !Json.Scrivi(Ultimo).Contains(foto), "un modello che ci vede le descrive");
        Manda("/copilot/v1/chat/completions", conFoto); Vero(Quanti == prima + 3, "la seconda volta la descrizione è già pronta");
        Manda("/copilot/v1/chat/completions", new { model = "occhi", messages = conFoto.messages }); Vero(Json.Scrivi(Ultimo).Contains(foto), "a chi ci vede arriva l'immagine vera");
        h.Cambia("copilot", "taglio", "8000"); Manda("/copilot/v1/chat/completions", new { model = "cieco", messages = new object[] { new { role = "tool", content = new string('x', 20000) } } }); int lungo = Json.Testo(Uno(Ultimo, "messages", 0), "content").Length; Vero(lungo > 7900 && lungo < 8200, "il testo lungo si taglia a metà");
        Vero(File.ReadAllText(h.FileDi("copilot")).Contains("\"maxContextWindowTokens\":65536"), "il contesto è quello di llama.cpp");

        Console.WriteLine("Strumenti di Zanmato e difese");
        r = Manda("/pi/mcp", new { jsonrpc = "2.0", id = 1, method = "tools/list" }); Vero(r.Contains("watch_video"), "offre lo strumento per i video");
        r = Manda("/pi/mcp", new { jsonrpc = "2.0", id = 2, method = "tools/call", @params = new { name = "watch_video", arguments = new { path = @"C:\a.mp4", question = "x" } } }); Vero(r.Contains("is off for this model") && r.Contains("\"isError\":true"), "video spenti: lo dice");
        Manda("/claude/v1/messages", conFoto, out s, "https://example.com"); Vero(s == 403, "una pagina web non può usarlo");
        Manda("/altro/v1/messages", conFoto, out s); Vero(s == 400, "un harness sconosciuto non passa"); Manda("/claude/v1/messages", "{rotto", out s); Vero(s == 400, "una richiesta rotta non lo ferma");

        Console.WriteLine("Scelte, ritorno, scollegare");
        Vero(h.Cambia("claude", "copia:occhi", true) != "" && h.Cambia("claude", "annulla", true).Contains("funzioni di"), "copia le funzioni e torna indietro");
        h.Cambia("claude", "mostra:occhi", false); Vero(!File.ReadAllText(h.FileDi("claude")).Contains("\"model\":\"occhi\"") && h.Cambia("claude", "mostra:cieco", false) == "" && Json.Testo(h.Pacco("claude"), "guasto") != "", "toglie un modello dall'elenco, ma non l'ultimo");
        elenco = new List<Modello> { nuovo("cieco", false, 32768), nuovo("occhi", true, 16384) }; h.Cura(); Vero(File.ReadAllText(h.FileDi("claude")).Contains("\"CLAUDE_CODE_MAX_CONTEXT_TOKENS\":\"32768\""), "se cambia il contesto, i file si aggiornano da soli");
        string suo = Path.Combine(p.HarnessCasa, "claude", "settings.json"); Directory.CreateDirectory(Path.GetDirectoryName(suo)); Action<string> scrivi = t => { Thread.Sleep(30); File.WriteAllText(suo, t); h.Cura(); };
        scrivi("{\n  \"theme\": \"auto\"\n}"); h.Cambia("claude", "mostra:occhi", true); scrivi("{\n  \"theme\": \"auto\",\n  \"model\": \"occhi\"\n}");
        Vero(File.ReadAllText(suo) == "{\n  \"theme\": \"auto\"\n}" && File.ReadAllText(h.FileDi("claude")).Contains("\"model\":\"occhi\",\"skip"), "/model in Claude Code: lo ricorda Zanmato e le impostazioni dell'utente tornano come prima");
        scrivi("{ \"model\": \"opus\", \"a\": 1 }"); scrivi("{ \"model\": \"cieco\", \"a\": 1 }"); Vero(File.ReadAllText(suo) == "{ \"model\": \"opus\", \"a\": 1 }", "e rimette il modello che c'era");
        Thread.Sleep(30); File.WriteAllText(profilo, File.ReadAllText(profilo).Replace("model = \"cieco\"", "model = \"occhi\"")); h.Cura(); Vero(Json.Scrivi(h.Pacco("codex")["gruppi"]).Contains("\"nome\":\"Modello iniziale\",\"sotto\":\"\",\"valore\":\"occhi\""), "/model in Codex: lo ricorda Zanmato");
        motore.Stop(); r = Manda("/claude/v1/messages", new { model = "cieco", messages = new object[0] }, out s); Vero(s == 400 && r.Contains("press ON"), "motore spento: dice di accenderlo");
        foreach (var k in new[] { "claude", "codex", "copilot", "pi" }) Vero(h.Cambia(k, "scollega", true) != "" && !File.Exists(h.Comando(k)) && !File.Exists(h.FileDi(k)), "scollega " + k + " senza lasciare file");
        Manda("/claude/v1/messages", new { model = "cieco", messages = new object[0] }, out s); Vero(s == 400, "da scollegato non passa più niente");
        h.Ferma(); Console.WriteLine(rossi == 0 ? "Tutto a posto." : rossi + " prove non riuscite."); return rossi == 0 ? 0 : 1;
    }
}

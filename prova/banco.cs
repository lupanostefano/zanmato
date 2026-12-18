// Il gestore vero con un llama.cpp finto: un programma con lo stesso nome che risponde come il router e sbaglia a comando.
// Così si provano i guasti che col motore vero capitano una volta su mille. Niente rete, niente scheda video, niente modelli.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Zanmato;

class Banco
{
    static readonly string Qui = Path.GetDirectoryName(typeof(Banco).Assembly.Location);

    // ---------- il llama.cpp finto ----------
    static string caricato = "demo"; static int scritti = 8;
    static string Ordine(string k) { string f = Path.Combine(Qui, "ordine-" + k); try { return File.Exists(f) ? File.ReadAllText(f) : ""; } catch (IOException) { return ""; } }
    static void Finto(string[] a)
    {
        var l = new TcpListener(IPAddress.Loopback, int.Parse(a[Array.IndexOf(a, "--port") + 1])); l.Start();
        while (true) { var c = l.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(_ => { try { Servi(c); } catch (IOException) { } finally { c.Close(); } }); }
    }
    static void Servi(TcpClient c)
    {
        var s = c.GetStream(); s.ReadTimeout = 5000;
        while (true)
        {
            var t = new StringBuilder(); int b; while ((b = s.ReadByte()) >= 0) { t.Append((char)b); if (t.Length > 3 && t.ToString(t.Length - 4, 4) == "\r\n\r\n") break; }
            if (b < 0) return;
            string testa = t.ToString(), via = testa.Split(' ')[1]; var m = Regex.Match(testa, @"Content-Length: (\d+)", RegexOptions.IgnoreCase); var corpo = new byte[m.Success ? int.Parse(m.Groups[1].Value) : 0];
            for (int i = 0; i < corpo.Length;) { int k = s.Read(corpo, i, corpo.Length - i); if (k <= 0) return; i += k; }
            int codice = 200; string chiesto = Encoding.UTF8.GetString(corpo), dice = "{}", id = Json.Testo(Json.Leggi(chiesto), "model");
            if (via == "/models") dice = Json.Scrivi(new { data = new[] { "demo", "altro" }.Select(x => new { id = x, status = new { value = x == caricato ? "loaded" : "unloaded" } }) });
            else if (via == "/models/load") caricato = id;
            else if (via == "/models/unload") caricato = "";
            else if (via == "/models?reload=1") { if (Ordine("rilettura") == "no") codice = 500; }
            else if (via.StartsWith("/slots"))
            {
                if (Ordine("posti") == "muto") codice = 503; else dice = Json.Scrivi(new[] { new { id_task = 1, n_ctx = 8192, n_prompt_tokens = 10, is_processing = Ordine("posti") == "scrive", next_token = new[] { new { n_decoded = scritti++ } } } });
            }
            else if (via == "/v1/chat/completions")
            {
                int n = (int)Json.Num(Json.Leggi(chiesto), "max_tokens"); lock (Qui) File.AppendAllText(Path.Combine(Qui, "richieste"), n + "\n");
                if (Ordine("misura") == "no" && n > 24) codice = 500;
                dice = Json.Scrivi(new { timings = new { prompt_per_second = 1000, predicted_per_second = double.Parse("0" + Ordine("velocita")) + 50, prompt_n = 4000, predicted_n = n } });
            }
            var r = Encoding.UTF8.GetBytes(dice); var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + codice + " X\r\nContent-Type: application/json\r\nContent-Length: " + r.Length + "\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(r, 0, r.Length);
        }
    }

    // ---------- le prove ----------
    static int rossi; static Gestore g; static Profilo p; static string dati;
    static void Vero(bool si, string cosa) { if (!si) rossi++; Console.WriteLine((si ? "  ok   " : "  NO   ") + cosa); }
    static void Ordina(string k, string v) { File.WriteAllText(Path.Combine(dati, "motore", "ordine-" + k), v); }
    static object S { get { return Json.Leggi(Json.Scrivi(g.Pacco())); } }
    static object M { get { return Json.Lista(Json.Val(S, "modelli")).FirstOrDefault(); } }
    static object Ora(string k) { return Json.Val(Json.Val(Json.Val(M, "tweak"), "ora"), k); }
    static object[] Prove { get { return Json.Lista(Json.Val(Json.Val(M, "tweak"), "prove")); } }
    static bool Attendi(Func<bool> f, int s = 30) { var t = Stopwatch.StartNew(); while (t.Elapsed.TotalSeconds < s) { try { if (f()) return true; } catch (IOException) { } Thread.Sleep(40); } return false; }
    static bool Quieto() { return Attendi(() => g.Quieto); }
    static void Provo(double c) { g.Prova("demo", new Dictionary<string, object> { { "c", c } }); Thread.Sleep(100); if (!Quieto()) throw new Exception("La prova non finisce."); }
    static void Gguf_(string f, int contesto)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(f));
        using (var w = new BinaryWriter(File.Create(f)))
        {
            w.Write(0x46554747u); w.Write(3u); w.Write(0UL); w.Write(2UL);
            foreach (var k in new[] { "llama.context_length", "llama.block_count" }) { var b = Encoding.UTF8.GetBytes(k); w.Write((ulong)b.Length); w.Write(b); w.Write(4u); w.Write(k.EndsWith("length") ? contesto : 32); }
        }
    }
    static int Richieste { get { string f = Path.Combine(dati, "motore", "richieste"); return File.Exists(f) ? File.ReadAllLines(f).Length : 0; } }

    static int Main(string[] a)
    {
        if (Path.GetFileName(typeof(Banco).Assembly.Location) == "llama-server.exe") { Finto(a); return 0; }
        dati = a[0]; string motore = Path.Combine(dati, "motore"); Directory.CreateDirectory(motore);
        File.Copy(typeof(Banco).Assembly.Location, Path.Combine(motore, "llama-server.exe"));
        string profilo = Path.Combine(dati, "profilo.json"), q4 = Path.Combine(dati, "uno", "demo-Q4_K_M.gguf"), q8 = Path.Combine(dati, "due", "demo-Q8_0.gguf"); Gguf_(q4, 8192); Gguf_(q8, 4096);
        File.WriteAllText(profilo, Json.Scrivi(new { Dati = dati, Porta = Rete.Libera(24900), Motore = motore, OpenCode = Path.Combine(dati, "oc"), CartellaGguf = Path.Combine(dati, "gguf"), Aggiorna = "mai", Nome = "Banco" }));
        p = Profilo.Carica(profilo); g = new Gestore(p); g.Visibile = true; g.Parti();
        try
        {
            g.AggiungiCartella(Path.GetDirectoryName(q4)); Attendi(() => M != null); Quieto(); g.Accendi("demo");
            Vero(Attendi(() => Json.Testo(Json.Val(S, "modello"), "stato") == "pronto"), "il motore finto si accende e carica"); Quieto();

            Console.WriteLine("Una lettura saltata non è la fine della risposta");
            Ordina("posti", "scrive"); Vero(Attendi(() => Json.Testo(S, "attivita") == "scrive"), "sta scrivendo");
            Ordina("posti", "muto"); bool mai = true; var t = Stopwatch.StartNew(); while (t.Elapsed.TotalSeconds < 2.5) { g.Sveglia(); if (Json.Testo(S, "attivita") != "scrive") mai = false; Thread.Sleep(30); }
            Vero(mai, "senza notizie resta «scrive»"); Vero(g.StaRispondendo(), "anche il menu dell'icona chiede conferma");
            Ordina("posti", ""); Vero(Attendi(() => Json.Testo(S, "attivita") == "ferma"), "con la notizia vera si ferma"); Vero(!g.StaRispondendo(), "e il menu non chiede più");

            Console.WriteLine("Misura");
            Provo(8192); Vero(Prove.Length == 1 && Json.Testo(Prove[0], "errore") == "", "la prima misura riesce");
            Ordina("misura", "no"); Provo(8192);
            Vero(Json.Testo(Json.Val(S, "prova"), "errore") != "" && Json.Testo(Json.Val(S, "prova"), "errore").Contains("non è riuscita"), "una rimisura fallita lo dice alla pagina");
            Vero(Prove.Length == 1 && Json.Num(Prove[0], "scrive") > 0, "e la misura buona di prima resta");
            Ordina("misura", ""); Provo(8192); Vero(Json.Testo(Json.Val(S, "prova"), "errore") == "", "la misura dopo cancella l'errore");

            Console.WriteLine("Interrompi vale da subito");
            // il caso vero: si preme Interrompi un attimo prima che la richiesta lunga parta, quando non c'è ancora niente da troncare
            var privati = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var annullato = typeof(Gestore).GetField("annullato", privati);
            int prima = Richieste; annullato.SetValue(g, true); typeof(Gestore).GetMethod("Sonda", privati).Invoke(g, new object[] { new Modello { Id = "demo" }, 0.0, 0.0 }); annullato.SetValue(g, false);
            Vero(Richieste == prima, "nessuna richiesta parte dopo l'annullamento (partite: " + (Richieste - prima) + ")");

            Console.WriteLine("Se llama.cpp non rilegge, restano i valori di prima");
            Ordina("rilettura", "no"); Provo(4096); Ordina("rilettura", "");
            Vero(Json.Num(Json.Val(Json.Val(M, "tweak"), "ora"), "c") == 8192, "nel file il contesto è ancora 8192 (è " + Ora("c") + ")");
            Vero(Json.Testo(Json.Val(S, "prova"), "errore").Contains("Ho rimesso"), "e Tweak lo dice");
            Vero(Attendi(() => Json.Testo(Json.Val(S, "modello"), "stato") == "pronto", 8), "il modello torna in memoria");
            Provo(4096); Vero(Json.Num(Json.Val(Json.Val(M, "tweak"), "ora"), "c") == 4096, "riprovando funziona");

            Console.WriteLine("Un altro file con lo stesso nome parte da zero");
            g.TogliModello("demo"); Attendi(() => M == null); Quieto();
            g.AggiungiCartella(Path.GetDirectoryName(q8)); Attendi(() => M != null); Quieto();
            Vero(Json.Testo(M, "id") == "demo" && Json.Testo(M, "file") == q8, "la Q8 prende il nome della Q4");
            Vero(Prove.Length == 0, "niente misure ereditate (sono " + Prove.Length + ")");
            Vero(Json.Testo(Json.Val(Json.Val(M, "tweak"), "iniziali"), "c") == Convert.ToString(Ora("c")), "i valori iniziali sono i suoi");
        }
        finally { g.Spegni(); Attendi(() => g.Quieto && g.Stato == "spento"); g.Ferma(); }
        Console.WriteLine(rossi == 0 ? "Tutto bene." : rossi + " prove non passate."); return rossi == 0 ? 0 : 1;
    }
}

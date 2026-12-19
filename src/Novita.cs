// Versioni nuove di Zanmato: le cerca sulla pagina GitHub del progetto, avvisa e, se l'utente vuole, le installa da solo. Preso dallo Store, le chiede allo Store e le installa sempre da solo.
// A GitHub chiede solo qual è l'ultima versione: non manda altro.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;

namespace Zanmato
{
    class Novita
    {
        const string Casa = "https://github.com/lupanostefano/zanmato/releases", Fonte = "https://api.github.com/repos/lupanostefano/zanmato/releases/latest";
        readonly Profilo p; readonly Gestore g; readonly Action cambia;
        readonly Dictionary<string, object> ricordi; readonly Scarico scarico = new Scarico(); readonly Timer orologio;
        string nuova = "", pagina = Casa, fase = "", errore = "", url = "", impronta = ""; long misura; bool controllata; object daStore; int occupato; DateTime prossimo = DateTime.UtcNow.AddSeconds(15);
        public Action<string> Avvisa = v => { };                   // una volta sola per versione
        public Func<bool> Guardato = () => false;                  // la finestra è aperta: da solo non installo

        public static string Ora { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; } }
        static bool Installato { get { return File.Exists(Path.Combine(Profilo.Radice, "unins000.exe")); } }
        string FileRicordi { get { return Path.Combine(p.Dati, "aggiornamenti.json"); } }
        string FileRiprendi { get { return Path.Combine(p.Dati, "riprendi.txt"); } }

        public Novita(Profilo profilo, Gestore gestore, Action cambiato)
        {
            p = profilo; g = gestore; cambia = cambiato;
            ricordi = File.Exists(FileRicordi) ? Json.Ogg(Json.Leggi(File.ReadAllText(FileRicordi))) : new Dictionary<string, object>();
            string prima = Json.Testo(ricordi, "versione"); if (prima != "" && Piu(Ora, prima)) g.Log.Scrivi("sistema", "ok", "Zanmato è aggiornato alla versione " + Ora + ".", Negozio.Dentro ? "https://github.com/lupanostefano/zanmato/blob/main/CHANGELOG.md" : Casa + "/tag/v" + Ora);
            if (prima != Ora) Segna("versione", Ora);
            string vecchi = Path.Combine(p.Dati, "aggiornamento");         // il setup già usato non serve più
            if (Directory.Exists(vecchi)) foreach (var f in Directory.GetFiles(vecchi, "Zanmato-Setup-*.exe")) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            orologio = new Timer(_ => Giro(), null, 20000, 60000);
        }
        void Segna(string k, object v) { lock (ricordi) { ricordi[k] = v; try { File.WriteAllText(FileRicordi, Json.Scrivi(ricordi)); } catch (IOException) { } } }

        /// Dopo un aggiornamento llama.cpp torna com'era. null = niente da riprendere.
        public string Riprendi()
        {
            if (!File.Exists(FileRiprendi)) return null;
            bool fresco = (DateTime.Now - File.GetLastWriteTime(FileRiprendi)).TotalMinutes < 60; string id = File.ReadAllText(FileRiprendi).Trim();
            File.Delete(FileRiprendi); return fresco ? id : null;
        }

        public Dictionary<string, object> Pacco()
        {
            string f = fase == "scarica" && scarico.Fase != "" ? scarico.Fase : fase;
            return new Dictionary<string, object> { { "ora", Ora }, { "nuova", nuova }, { "fase", f }, { "errore", errore }, { "controllata", controllata }, { "come", p.Aggiorna }, { "installato", Installato }, { "negozio", Negozio.Dentro },
                { "fatti", scarico.Fatti }, { "totale", scarico.Totale } };
        }

        static bool Piu(string a, string b) { Version x, y; return Version.TryParse(a, out x) && Version.TryParse(b, out y) && x > y; }

        /// Ogni minuto: è ora di controllare (all'avvio, poi una volta al giorno)? C'è una versione da installare da solo?
        void Giro()
        {
            try
            {
                if (Negozio.Dentro) { GiroStore(); return; }
                if (p.Aggiorna == "mai") return;
                if (DateTime.UtcNow >= prossimo) Cerca(false);
                if (nuova == "" || p.Aggiorna != "solo" || !Installato || Guardato()) return;
                // mai mentre llama.cpp lavora, e non più di due volte la stessa versione
                if (g.LiberoPerAggiornare) FaiInstalla(true);
            }
            catch (Exception e) { Gestore.Guasto(p, e); }
        }

        // ---------- dallo Store ----------

        bool Adesso { get { return g.LiberoPerAggiornare && !Guardato(); } }
        /// Ogni ora chiede allo Store. Installa appena llama.cpp è spento e la finestra è chiusa; se non va, riprova dopo un'ora.
        void GiroStore()
        {
            if (DateTime.UtcNow >= prossimo) CercaStore(false);
            DateTime ultima; DateTime.TryParse(Json.Testo(ricordi, "provataIl"), null, System.Globalization.DateTimeStyles.RoundtripKind, out ultima);
            if (daStore != null && Adesso && Math.Abs((DateTime.UtcNow - ultima).TotalMinutes) >= 60 && Negozio.DaSolo) InstallaStore(true);
        }
        void CercaStore(bool mano)
        {
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return;
            fase = mano ? "cerca" : ""; prossimo = DateTime.UtcNow.AddHours(1); if (mano) errore = ""; cambia();
            try
            {
                string v; daStore = Negozio.Cerca(out v); controllata = true; errore = ""; nuova = daStore == null ? "" : Piu(v, Ora) ? v : "?";
                if (nuova == "" || Json.Testo(ricordi, "avvisata") == nuova + Ora || (Adesso && Negozio.DaSolo)) return;
                Segna("avvisata", nuova + Ora); g.Log.Scrivi("sistema", "ok", Pronta(nuova), ""); Avvisa(nuova);
            }
            catch (Exception e) { if (mano) { errore = "Non riesco a controllare: serve internet. Riprova tra poco."; Gestore.Guasto(p, e.InnerException ?? e); } }      // senza rete, o Zanmato non viene dallo Store
            finally { fase = ""; occupato = 0; cambia(); }
        }
        void InstallaStore(bool daSolo)
        {
            if (!daSolo && !Negozio.DaSolo) { Apri(); return; }      // ci pensa l'utente, dalla pagina dello Store
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return;
            bool fatto = false;
            try
            {
                if (daStore == null || (daSolo && !Adesso)) return;
                Segna("provataIl", DateTime.UtcNow.ToString("o")); fase = "installa"; errore = ""; cambia();
                // llama.cpp sta fuori dal pacchetto: Windows non lo chiuderebbe
                if (g.AvviatoDaQui) { if (g.Stato == "acceso") File.WriteAllText(FileRiprendi, g.IdOra); g.Spegni(); for (int i = 0; i < 150 && g.Stato != "spento"; i++) Thread.Sleep(300); }
                fatto = Negozio.Prendi(daStore, p.Dati, daSolo);
            }
            finally
            {
                if (!fatto) { string id = Riprendi(); if (id != null) g.Accendi(id); }
                if (!fatto && !daSolo) errore = "L'aggiornamento non è riuscito. Riprova tra poco, oppure apri lo Store.";
                fase = ""; occupato = 0; cambia();
            }
        }
        public static string Pronta(string v) { return v == "?" ? "È pronta una versione nuova di Zanmato." : "È pronta la versione " + v + " di Zanmato."; }

        // ---------- dal setup ----------

        public void Controlla() { ThreadPool.QueueUserWorkItem(_ => { if (Negozio.Dentro) CercaStore(true); else Cerca(true); }); }
        void Cerca(bool mano)
        {
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return;
            nuova = url = impronta = ""; pagina = Casa; misura = 0;
            fase = mano ? "cerca" : ""; prossimo = DateTime.UtcNow.AddHours(1); if (mano) errore = ""; cambia();
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
                string finta = Environment.GetEnvironmentVariable("ZANMATO_PROVA_NOVITA") ?? ""; Uri locale; bool prova = Uri.TryCreate(finta, UriKind.Absolute, out locale) && locale.Scheme == "http" && locale.Host == "127.0.0.1" && locale.UserInfo == "";      // solo per il collaudo, solo da questo PC
                var q = (HttpWebRequest)WebRequest.Create(prova ? finta : Fonte); q.UserAgent = "Zanmato"; q.Accept = "application/vnd.github+json"; q.Timeout = 20000;
                object d; using (var r = q.GetResponse()) using (var s = new StreamReader(r.GetResponseStream())) d = Json.Leggi(s.ReadToEnd());
                prossimo = DateTime.UtcNow.AddHours(24); controllata = true; errore = "";
                string tag = Json.Testo(d, "tag_name");
                if (!Regex.IsMatch(tag, @"\Av[0-9]+\.[0-9]+\.[0-9]+\z")) return;
                string v = tag.Substring(1); if (!Piu(v, Ora)) return;
                string nome = "Zanmato-Setup-" + v + ".exe";
                string atteso = (prova ? locale.GetLeftPart(UriPartial.Authority) : Casa + "/download/" + tag) + "/" + nome;
                foreach (var a in Json.Lista(Json.Val(d, "assets")))
                {
                    string hash = Json.Testo(a, "digest"); long byteAttesi = (long)Json.Num(a, "size");
                    if (Json.Testo(a, "name") != nome || !Regex.IsMatch(hash, @"\Asha256:[0-9a-f]{64}\z") || Json.Testo(a, "browser_download_url") != atteso || byteAttesi <= 0) continue;
                    url = atteso; impronta = hash.Substring(7); misura = byteAttesi; pagina = prova ? Casa : Casa + "/tag/" + tag; nuova = v;
                    if (Json.Testo(ricordi, "avvisata") != v) { Segna("avvisata", v); g.Log.Scrivi("sistema", "ok", "È pronta la versione " + v + " di Zanmato.", pagina); Avvisa(v); }
                }
            }
            catch (WebException) { if (mano) errore = "Non riesco a controllare: serve internet. Riprova tra poco."; }
            catch (IOException) { if (mano) errore = "Non riesco a controllare: serve internet. Riprova tra poco."; }
            finally { fase = ""; occupato = 0; cambia(); }
        }

        public void Apri() { Process.Start(Negozio.Dentro ? "ms-windows-store://pdp/?ProductId=" + Negozio.Id : pagina); }
        public void Installa() { if (nuova == "") return; if (!Installato && !Negozio.Dentro) Apri(); else ThreadPool.QueueUserWorkItem(_ => { try { if (Negozio.Dentro) InstallaStore(false); else FaiInstalla(false); } catch (Exception e) { Gestore.Guasto(p, e); } }); }

        /// Scarica il setup, controlla che sia quello pubblicato e lo avvia: è lui a chiudere e riaprire Zanmato.
        void FaiInstalla(bool daSolo)
        {
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return;
            try
            {
                if (nuova == "") return;
                if (daSolo)
                {
                    int volte = Json.Testo(ricordi, "provata") == nuova ? (int)Json.Num(ricordi, "volte") : 0;
                    if (volte >= 2 || !g.LiberoPerAggiornare || Guardato() || p.Aggiorna != "solo") return;
                    Segna("provata", nuova); Segna("volte", volte + 1);
                }
                fase = "scarica"; errore = ""; cambia();
                var uno = new Dictionary<string, object> { { "url", url }, { "misura", misura }, { "sha256", impronta } };
                string d = Path.Combine(p.Dati, "aggiornamento"); if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "Zanmato-Setup-*.exe")) if (Path.GetFileName(f) != "Zanmato-Setup-" + nuova + ".exe") File.Delete(f);
                // Riparto dal file parziale o scarico di nuovo, senza fidarmi di un vecchio eseguibile.
                string gia = Path.Combine(d, "Zanmato-Setup-" + nuova + ".exe"); if (File.Exists(gia)) File.Delete(gia);
                var r = scarico.Prendi(new Dictionary<string, object> { { "id", "zanmato" }, { "file", new object[] { uno } } }, d);
                if (r == null) { errore = scarico.Errore.Replace("nella cartella dei modelli", "nella cartella dei dati"); return; }
                if (daSolo && (!g.LiberoPerAggiornare || Guardato() || p.Aggiorna != "solo")) return;                       // nel frattempo è cambiato qualcosa: riprovo più tardi
                if (g.AvviatoDaQui && g.Stato == "acceso") File.WriteAllText(FileRiprendi, g.IdOra);
                fase = "installa"; cambia();
                using (var x = Process.Start(new ProcessStartInfo(r[0], (daSolo ? "/VERYSILENT" : "/SILENT") + " /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /RIAPRI=" + (daSolo ? "muto" : "si") + " /DIR=\"" + Profilo.Radice + "\" /LOG=\"" + Path.Combine(d, "setup.log") + "\"") { UseShellExecute = false }))
                    if (x.WaitForExit(600000)) errore = "L'aggiornamento non è riuscito. Riprova, oppure scaricalo dalla pagina del progetto.";   // se va bene il setup mi ha già chiuso
            }
            finally { fase = ""; occupato = 0; cambia(); }
        }
        public void Ferma() { orologio.Dispose(); scarico.Ferma(); }
    }
}

// Versioni nuove di Zanmato: le cerca sulla pagina GitHub del progetto, avvisa e, se l'utente vuole, le installa da solo.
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
        string nuova = "", pagina = Casa, fase = "", errore = "", url = "", impronta = ""; long misura; bool controllata; int occupato; DateTime prossimo = DateTime.UtcNow.AddSeconds(15);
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
            string prima = Json.Testo(ricordi, "versione"); if (prima != "" && Piu(Ora, prima)) g.Log.Scrivi("sistema", "ok", "Zanmato è aggiornato alla versione " + Ora + ".", Casa + "/tag/v" + Ora);
            if (prima != Ora) Segna("versione", Ora);
            string vecchi = Path.Combine(p.Dati, "aggiornamento");         // il setup già usato non serve più
            if (Directory.Exists(vecchi)) foreach (var f in Directory.GetFiles(vecchi, "*.exe")) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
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
            return new Dictionary<string, object> { { "ora", Ora }, { "nuova", nuova }, { "fase", f }, { "errore", errore }, { "controllata", controllata }, { "come", p.Aggiorna }, { "installato", Installato },
                { "fatti", scarico.Fatti }, { "totale", scarico.Totale } };
        }

        static bool Piu(string a, string b) { Version x, y; return Version.TryParse(a, out x) && Version.TryParse(b, out y) && x > y; }

        /// Ogni minuto: è ora di controllare (all'avvio, poi una volta al giorno)? C'è una versione da installare da solo?
        void Giro()
        {
            try
            {
                if (p.Aggiorna == "mai") return;
                if (DateTime.UtcNow >= prossimo) Cerca(false);
                if (nuova == "" || p.Aggiorna != "solo" || !Installato || Guardato()) return;
                // mai mentre llama.cpp lavora, e non più di due volte la stessa versione
                int volte = Json.Testo(ricordi, "provata") == nuova ? (int)Json.Num(ricordi, "volte") : 0;
                if (volte < 2 && g.Stato == "spento") { Segna("provata", nuova); Segna("volte", volte + 1); FaiInstalla(true); }
            }
            catch (Exception e) { Gestore.Guasto(p, e); }
        }

        public void Controlla() { ThreadPool.QueueUserWorkItem(_ => Cerca(true)); }
        void Cerca(bool mano)
        {
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return;
            fase = mano ? "cerca" : ""; prossimo = DateTime.UtcNow.AddHours(1); if (mano) errore = ""; cambia();
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
                string finta = Environment.GetEnvironmentVariable("ZANMATO_PROVA_NOVITA") ?? ""; bool prova = finta.StartsWith("http://127.0.0.1:");      // solo per il collaudo, solo da questo PC
                var q = (HttpWebRequest)WebRequest.Create(prova ? finta : Fonte); q.UserAgent = "Zanmato"; q.Accept = "application/vnd.github+json"; q.Timeout = 20000;
                object d; using (var r = q.GetResponse()) using (var s = new StreamReader(r.GetResponseStream())) d = Json.Leggi(s.ReadToEnd());
                prossimo = DateTime.UtcNow.AddHours(24); controllata = true; errore = "";
                string v = Json.Testo(d, "tag_name").TrimStart('v'); if (!Piu(v, Ora)) { nuova = ""; return; }
                foreach (var a in Json.Lista(Json.Val(d, "assets")))
                {
                    string link = Json.Testo(a, "browser_download_url"), hash = Json.Testo(a, "digest");
                    if (Json.Testo(a, "name") != "Zanmato-Setup-" + v + ".exe" || !Regex.IsMatch(hash, "^sha256:[0-9a-f]{64}$") || !link.StartsWith(prova ? "http://127.0.0.1:" : Casa + "/download/")) continue;
                    url = link; impronta = hash.Substring(7); misura = (long)Json.Num(a, "size"); pagina = prova ? Casa : Casa + "/tag/v" + v; nuova = v;
                    if (Json.Testo(ricordi, "avvisata") != v) { Segna("avvisata", v); g.Log.Scrivi("sistema", "ok", "È pronta la versione " + v + " di Zanmato.", pagina); Avvisa(v); }
                }
            }
            catch (WebException) { if (mano) errore = "Non riesco a controllare: serve internet. Riprova tra poco."; }
            catch (IOException) { if (mano) errore = "Non riesco a controllare: serve internet. Riprova tra poco."; }
            finally { fase = ""; occupato = 0; cambia(); }
        }

        public void Apri() { Process.Start(pagina); }
        public void Installa() { if (nuova == "") return; if (!Installato) Apri(); else ThreadPool.QueueUserWorkItem(_ => { try { FaiInstalla(false); } catch (Exception e) { Gestore.Guasto(p, e); } }); }

        /// Scarica il setup, controlla che sia quello pubblicato e lo avvia: è lui a chiudere e riaprire Zanmato.
        void FaiInstalla(bool daSolo)
        {
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return;
            try
            {
                fase = "scarica"; errore = ""; cambia();
                var uno = new Dictionary<string, object> { { "url", url }, { "misura", misura }, { "sha256", impronta } };
                string d = Path.Combine(p.Dati, "aggiornamento"); if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*.exe")) if (Path.GetFileName(f) != "Zanmato-Setup-" + nuova + ".exe") File.Delete(f);
                // un setup già scaricato si ricontrolla: la misura da sola non basta per un programma
                string gia = Path.Combine(d, "Zanmato-Setup-" + nuova + ".exe"); if (File.Exists(gia)) File.Delete(gia);
                var r = scarico.Prendi(new Dictionary<string, object> { { "id", "zanmato" }, { "file", new object[] { uno } } }, d);
                if (r == null) { errore = scarico.Errore.Replace("nella cartella dei modelli", "nella cartella dei dati"); return; }
                if (daSolo && (g.Stato != "spento" || Guardato())) return;                       // nel frattempo è cambiato qualcosa: riprovo più tardi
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

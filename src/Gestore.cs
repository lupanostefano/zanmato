// Il cuore dell'app: guarda com'è davvero llama.cpp, lo accende, lo spegne, cambia modello.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

namespace Zanmato
{
    partial class Gestore
    {
        public readonly Profilo P;
        public readonly Registro Log;
        readonly Ricordi ricordi;
        readonly Tweak tweak;
        readonly OpenCode opencode;
        readonly Altri altri;
        readonly UsoVideo video = new UsoVideo();
        readonly AutoResetEvent sveglia = new AutoResetEvent(false);
        readonly object chiaveStato = new object();
        Thread giro;
        volatile bool fine;
        public volatile bool Visibile;
        public event Action Cambiato;

        // stato mostrato
        public string Stato = "";                    // spento, avvio, acceso, arresto, errore
        DateTime da = DateTime.Now;
        string errore = "";
        double liberati;
        string attivita = "ferma"; double velocita;
        Dictionary<string, object> modello;          // modello in uso, pronto per la pagina
        public string NomeModello = "", StatoModello = "";
        public double RiservataLlama;
        List<Modello> elenco = new List<Modello>(); DateTime elencoDel;
        readonly Dictionary<string, string> errori = new Dictionary<string, string>();
        object[] schede = new object[0]; object ram, riservata;

        // intenzioni
        volatile bool inArresto; DateTime? vuoleAcceso; string inScarico = "";
        int occupato;                                // 1 mentre un comando è in corso
        volatile bool annullato, inSpegnimento;      // OFF e Interrompi valgono anche durante un comando lungo
        volatile HttpWebRequest lunga;               // la richiesta della misura, per poterla troncare
        string fase = "", faseId = "", guastoProva = ""; DateTime faseDa;   // prova in corso: carica, misura
        string cartellaServer = "";
        Process lanciato;
        int scaricamento;
        public bool LiberoPerAggiornare { get { return Stato == "spento" && Volatile.Read(ref scaricamento) == 0 && Volatile.Read(ref occupato) == 0; } }
        internal bool Quieto { get { return Volatile.Read(ref occupato) == 0 && !inSpegnimento; } }      // serve alle prove
        readonly Scarico scarico = new Scarico();
        List<Dictionary<string, object>> posti = new List<Dictionary<string, object>>(); volatile bool cerca; object[] catalogo = new object[0];
        int mancate; DateTime modelloDa; string modelloPrima = "";
        long ultimoToken; double ultimoLavoro; DateTime ultimoQuando;

        public Gestore(Profilo p)
        {
            P = p; Hub = new HuggingFace(Sveglia);
            Log = new Registro(p.LogErr, p.LogOut);
            ricordi = new Ricordi(p.Dati);
            tweak = new Tweak(p);
            opencode = new OpenCode(p); altri = new Altri(p, () => elenco, e => Guasto(p, e));
            Motore.SenzaVideo = Diretto && !Motore.LeggeVideo();
            if (File.Exists(p.Catalogo)) catalogo = Json.Lista(Json.Leggi(File.ReadAllText(p.Catalogo)));
        }

        public void Parti() { GuardaPosti(); giro = new Thread(Ciclo) { IsBackground = true, Name = "osservatore" }; giro.Start(); }
        public void Ferma() { fine = true; altri.Ferma(); Hub.Ferma(); scarico.Ferma(); sveglia.Set(); if (giro != null) giro.Join(3000); }
        public void Sveglia() { sveglia.Set(); }

        void Ciclo()
        {
            bool primo = true;
            while (!fine)
            {
                try { Osserva(primo); primo = false; altri.Cura(); }
                catch (Exception e) { Guasto(P, e); }
                var c = Cambiato; if (c != null) c();
                bool mosso = scarico.InCorso || Stato == "avvio" || inArresto || StatoModello == "carica" || StatoModello == "scarica";
                sveglia.WaitOne(mosso ? 600 : Visibile ? 1000 : 4000);
            }
            video.Chiudi();
        }

        public static void Guasto(Profilo p, Exception e)
        {
            try
            {
                string f = Path.Combine(p.Dati, "errori.txt");
                if (File.Exists(f) && new FileInfo(f).Length > 500000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("s") + "  " + Registro.Pulisci(e.ToString()) + Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }

        // ---------- chi è chi ----------

        bool Mio(Proc x)
        {
            // In modalità diretta anche dopo la riapertura riconosco il comando e il preset di questo profilo.
            return !Diretto || (x.Riga ?? "").EndsWith(" " + Motore.Argomenti(P), StringComparison.OrdinalIgnoreCase);
        }
        /// Il processo principale è quello in ascolto sulla porta, o quello avviato per quella porta.
        Proc Principale(List<Proc> tutti, out int estraneo)
        {
            estraneo = 0;
            int pid = Rete.InAscolto(P.Porta);
            if (pid != 0)
            {
                var p = tutti.FirstOrDefault(x => x.Pid == pid);
                if (p != null && Mio(p)) return p;
                estraneo = pid;
                return null;
            }
            string porta = "--port " + P.Porta;
            return tutti.FirstOrDefault(x => Mio(x) && (x.Riga + " ").Contains(porta + " ") && !tutti.Any(y => y.Pid == x.Padre));
        }
        static List<Proc> Famiglia(List<Proc> tutti, Proc capo)
        {
            var r = new List<Proc>();
            if (capo == null) return r;
            r.Add(capo);
            for (int i = 0; i < r.Count; i++)
                foreach (var x in tutti) if (x.Padre == r[i].Pid && x.Avvio >= r[i].Avvio && !r.Contains(x)) r.Add(x);
            return r;
        }
        List<Proc> FamigliaOra() { int e; var t = Processi.ConNome("llama-server.exe"); return Famiglia(t, Principale(t, out e)); }

        // ---------- osservazione ----------

        void Osserva(bool primo)
        {
            int estraneo;
            var tutti = Processi.ConNome("llama-server.exe");
            var capo = Principale(tutti, out estraneo);
            var famiglia = Famiglia(tutti, capo);
            RiservataLlama = famiglia.Sum(x => x.Riservata) / Memoria.GB;

            LeggiElenco();
            if (capo != null) { tweak.LeggiFissi(capo.Riga); if (!string.IsNullOrEmpty(capo.Percorso)) cartellaServer = Path.GetDirectoryName(capo.Percorso); }
            if (capo != null) Log.Leggi(capo.Avvio);
            else if (primo) Log.LeggiVecchia();

            bool sano = false;
            if (capo != null)
            {
                int codice; Chiama("GET", "/health", null, 3000, out codice);
                sano = codice == 200;
                mancate = sano ? 0 : mancate + 1;
            }
            Decidi(capo, sano, estraneo);

            if (sano && !inArresto) LeggiModelli(famiglia);
            else if (!inArresto) { Azzera(); }

            if (Visibile || primo) LeggiMemoria(famiglia);
        }

        void Azzera()
        {
            modello = null; NomeModello = StatoModello = ""; modelloPrima = ""; attivita = "ferma"; velocita = 0;
        }

        void Imposta(string nuovo, string perche = "")
        {
            lock (chiaveStato)
            {
                if (Stato == nuovo && errore == perche) return;
                if (Stato != nuovo) da = DateTime.Now;
                Stato = nuovo; errore = perche;
                if (nuovo == "avvio" || nuovo == "acceso") liberati = 0;
            }
        }

        void Decidi(Proc capo, bool sano, int estraneo)
        {
            if (inArresto || inSpegnimento) { Imposta("arresto"); return; }
            if (capo != null && sano) { vuoleAcceso = null; Imposta("acceso"); return; }
            if (capo != null)
            {
                if (Stato == "acceso" && mancate < 5) return;                         // un controllo saltato non è un guasto
                if (Stato == "acceso" || (Stato == "errore" && vuoleAcceso == null))
                {
                    if (Stato == "acceso") Log.Scrivi("sistema", "errore", "llama.cpp è aperto ma non risponde più.", "Nessuna risposta da " + P.Indirizzo + "/health");
                    Imposta("errore", "È aperto ma non risponde."); return;
                }
                Imposta("avvio"); return;
            }
            if (vuoleAcceso.HasValue) { Imposta("avvio"); return; }                   // Accendi() decide se è fallito
            if (Stato == "acceso" || Stato == "avvio")
            {
                Log.ServerFinito();
                if (File.Exists(P.Pausa)) { Log.Scrivi("sistema", "ok", "llama.cpp è stato spento da fuori del pannello."); Imposta("spento"); }
                else { Log.Scrivi("sistema", "errore", "llama.cpp si è chiuso senza che glielo chiedessi.", UltimeRighe()); Imposta("errore", "Si è chiuso da solo."); }
                return;
            }
            if (Stato != "errore") Imposta("spento");
        }

        void LeggiElenco()
        {
            DateTime del = File.Exists(P.Modelli) ? File.GetLastWriteTimeUtc(P.Modelli) : DateTime.MinValue;
            if (del == elencoDel) return;
            try { elenco = Configurazione.Leggi(P.Modelli); elencoDel = del; } catch (IOException) { }
        }

        void LeggiModelli(List<Proc> famiglia)
        {
            int codice;
            var r = Json.Leggi(Chiama("GET", "/models", null, 4000, out codice));
            if (codice != 200) return;
            object scelto = null; string stato = "", valore = "";
            foreach (var m in Json.Lista(Json.Val(r, "data")))
            {
                var s = Json.Val(m, "status"); string id = Json.Testo(m, "id"), v = Json.Testo(s, "value");
                if (s == null) v = "loaded";                                           // server senza modalità router: un solo modello fisso
                if (v == "loading" || v == "loaded" || v == "sleeping")
                {
                    if (scelto == null || v == "loading") { scelto = m; valore = v; stato = v == "loading" ? "carica" : "pronto"; }
                    errori.Remove(id);
                }
            }
            if (scelto == null) { Azzera(); return; }

            string nome = Json.Testo(scelto, "id");
            if (inScarico == nome) stato = "scarica";
            bool stesso = modelloPrima == nome + "pronto"; if (modelloPrima != nome + stato) { modelloPrima = nome + stato; modelloDa = DateTime.Now; }
            var noto = elenco.FirstOrDefault(x => x.Id == nome);
            long contesto = noto != null ? noto.Contesto : 0, usato = 0;
            var figli = famiglia.Skip(1).ToList();
            if (figli.Count == 0) figli = famiglia;

            // senza notizie (lettura scaduta) vale quello che si sapeva: «non so» non vuol dire che ha finito. Un modello addormentato invece è fermo
            string lavora = "ferma"; double v2 = 0;
            if (stato == "pronto" && Visibile && !LeggiLavoro(nome, ref contesto, ref usato, out v2, out lavora) && stesso && valore == "loaded") lavora = attivita;
            attivita = lavora; velocita = v2;

            // dove sta davvero la memoria del modello
            var dove = new List<object>(); double fuori = 0;
            if ((Visibile || fase != "") && stato != "scarica")
            {
                usoPerScheda.Clear(); double massimo = 0;
                foreach (var f in figli.Take(1))
                    foreach (var u in video.Leggi(f.Pid).OrderByDescending(x => x.Impegnata))
                    {
                        if (u.Nome == "" || u.Impegnata < 0.3) continue;
                        double dentro = u.Dentro + (Schede.SoloIntegrata ? u.Condivisa : 0);       // la grafica del processore usa la RAM
                        usoPerScheda[u.Nome] = dentro; massimo = Math.Max(massimo, u.Impegnata);
                        dove.Add(new Dictionary<string, object> { { "nome", u.Nome }, { "gb", Math.Round(dentro, 1) } });
                        fuori += Math.Max(0, u.Impegnata - u.Dentro - u.Condivisa);
                    }
                impegnata = massimo;
            }
            double occupa = figli.Sum(x => x.Riservata) / Memoria.GB;
            if (stato == "pronto" && (DateTime.Now - modelloDa).TotalSeconds > 6) ricordi.Segna(nome, occupa);

            NomeModello = noto != null ? noto.Nome : Configurazione.Bello(nome); StatoModello = stato;
            modello = new Dictionary<string, object> {
                { "id", nome }, { "nome", NomeModello }, { "stato", stato }, { "da", Tempo.Ms(modelloDa) },
                { "contesto", contesto }, { "usato", usato }, { "schede", dove }, { "fuori", Math.Round(fuori, 1) } };
        }
        readonly Dictionary<string, double> usoPerScheda = new Dictionary<string, double>();
        double impegnata;                            // memoria video del modello sulla scheda principale, anche se Windows ne ha spostata una parte

        bool LeggiLavoro(string nome, ref long contesto, ref long usato, out double v, out string lavora)
        {
            v = 0; lavora = "ferma"; int codice;
            // autoload=false: guardare non deve mai far caricare un modello
            var posti = Json.Lista(Json.Leggi(Chiama("GET", "/slots?autoload=false&model=" + Uri.EscapeDataString(nome), null, 2500, out codice)));
            if (codice != 200) return false;
            foreach (var s in posti)
            {
                contesto = Math.Max(contesto, (long)Json.Num(s, "n_ctx"));
                var prossimi = Json.Val(s, "next_token");
                var t = prossimi is object[] ? Json.Lista(prossimi).FirstOrDefault() : prossimi;
                long scritti = (long)Json.Num(t, "n_decoded");
                usato = Math.Max(usato, (long)Json.Num(s, "n_prompt_tokens"));
                if (!Json.Si(s, "is_processing")) continue;
                double lavoro = Json.Num(s, "id_task"); DateTime ora = DateTime.Now;
                lavora = scritti > 0 ? "scrive" : "legge";
                if (lavoro == ultimoLavoro && scritti > ultimoToken && (ora - ultimoQuando).TotalSeconds > 0.2)
                    v = (scritti - ultimoToken) / (ora - ultimoQuando).TotalSeconds;
                ultimoLavoro = lavoro; ultimoToken = scritti; ultimoQuando = ora;
            }
            return true;
        }

        void LeggiMemoria(List<Proc> famiglia)
        {
            if (famiglia.Count == 0) usoPerScheda.Clear();
            schede = Schede.Leggi().Select(s =>
            {
                double l; usoPerScheda.TryGetValue(s.Nome, out l);
                return (object)new Dictionary<string, object> { { "nome", s.Nome }, { "usata", Math.Round(Math.Max(s.Usata, l), 2) }, { "totale", Math.Round(s.Totale, 1) }, { "llama", Math.Round(l, 2) }, { "temp", s.Temp }, { "carico", s.Carico } };
            }).ToArray();
            var m = Memoria.Leggi();
            if (m == null) return;
            ram = Barra(m.RamUsata, m.RamTotale, famiglia.Sum(x => x.Fisica) / Memoria.GB);
            riservata = Barra(m.RiservataUsata, m.RiservataTotale, RiservataLlama);
        }
        static object Barra(double usata, double totale, double llama)
        {
            return new Dictionary<string, object> { { "usata", Math.Round(usata, 2) }, { "totale", Math.Round(totale, 1) }, { "llama", Math.Round(llama, 2) } };
        }

        public Dictionary<string, object> Pacco()
        {
            lock (chiaveStato)
            {
                var avvio = elenco.FirstOrDefault(x => x.Avvio);
                return new Dictionary<string, object> {
                    { "tipo", "stato" }, { "stato", Stato }, { "da", Tempo.Ms(da) },
                    { "porta", P.Porta }, { "errore", Stato == "errore" ? new Dictionary<string, object> { { "testo", errore }, { "porta", errore.StartsWith("La porta") && Diretto } } : null },
                    { "attivita", attivita }, { "velocita", velocita }, { "modello", modello },
                    { "schede", schede }, { "ram", ram }, { "riservata", riservata }, { "liberati", liberati },
                    { "avvioNome", avvio == null ? "" : avvio.Nome },
                    { "harness", PaccoHarness() }, { "aggiungi", Aggiunte() }, { "motore", MotorePacco() },
                    { "prova", new Dictionary<string, object> { { "fase", fase }, { "id", faseId }, { "da", Tempo.Ms(faseDa) }, { "errore", guastoProva } } },
                    { "modelli", elenco.Select(m => {
                        string guasto; errori.TryGetValue(m.Id, out guasto);
                        return new Dictionary<string, object> { { "id", m.Id }, { "file", m.File }, { "nome", m.Nome }, { "gb", Math.Round(m.Gb, 1) }, { "contesto", m.Contesto }, { "vista", m.Vista }, { "avvio", m.Avvio }, { "occupa", ricordi.Occupa(m.Id) }, { "errore", guasto ?? m.Errore }, { "tweak", tweak.Pacco(m) } };
                    }).ToArray() } };
            }
        }

        // ---------- chiamate a llama.cpp (solo su questo PC) ----------

        string Chiama(string metodo, string via, string corpo, int attesa, out int codice)
        {
            codice = 0;
            try
            {
                if (Diretto && FamigliaOra().Count == 0) return "";
                var q = (HttpWebRequest)WebRequest.Create(P.Indirizzo + via);
                q.AllowAutoRedirect = false;
                q.Method = metodo; q.Proxy = null; q.Timeout = attesa; q.ReadWriteTimeout = attesa; q.UserAgent = "zanmato";
                q.ServicePoint.Expect100Continue = false;
                if (attesa > 60000) { lunga = q; if (annullato) return ""; }      // Interrompi premuto un attimo prima che partisse
                if (corpo != null)
                {
                    var b = Encoding.UTF8.GetBytes(corpo);
                    q.ContentType = "application/json"; q.ContentLength = b.Length;
                    using (var s = q.GetRequestStream()) s.Write(b, 0, b.Length);
                }
                using (var r = (HttpWebResponse)q.GetResponse()) { codice = (int)r.StatusCode; return Testo(r); }
            }
            catch (WebException e)
            {
                var r = e.Response as HttpWebResponse;
                if (r == null) return "";
                using (r) { codice = (int)r.StatusCode; return Testo(r); }
            }
            catch (IOException) { return ""; }
        }
        static string Testo(HttpWebResponse r) { using (var s = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd(); }
        static string Spiega(string risposta) { var t = Json.Testo(Json.Val(Json.Leggi(risposta), "error"), "message"); return t == "" ? risposta : t; }

        // ---------- attività pianificata di Windows ----------

        dynamic Attivita()
        {
            if (P.Script != "" || P.Attivita == "") return null;
            try
            {
                dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                s.Connect();
                return s.GetFolder("\\").GetTask(P.Attivita);
            }
            catch (FileNotFoundException) { return null; }
            catch (System.Runtime.InteropServices.COMException) { return null; }
        }

        // ---------- comandi ----------

        /// Un comando alla volta, fuori dal ciclo di osservazione.
        bool Esegui(string cosa, Action fai)
        {
            if (Interlocked.CompareExchange(ref occupato, 1, 0) != 0) return false;
            annullato = false;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { fai(); }
                catch (Exception e)
                {
                    Guasto(P, e);
                    Log.Scrivi("sistema", "errore", cosa + (cosa.StartsWith("La ") || cosa.StartsWith("L'aggiunta") ? " non è riuscita." : " non è riuscito."), e.Message);
                    if (vuoleAcceso.HasValue) { vuoleAcceso = null; Imposta("errore", "Non è partito."); }
                }
                finally { inArresto = false; inScarico = ""; Interlocked.Exchange(ref occupato, 0); sveglia.Set(); }
            });
            sveglia.Set();
            return true;
        }

        bool Aspetta(int secondi, Func<bool> pronto)
        {
            var t = Stopwatch.StartNew();
            while (t.Elapsed.TotalSeconds < secondi && !fine && !annullato) { if (pronto()) return true; Thread.Sleep(300); }
            return pronto();
        }

        public void Accendi(string id) { Esegui("L'avvio", () => FaiAccendi(id)); }
        public void Spegni()
        {
            // OFF deve funzionare anche durante un avvio, un caricamento o una prova: prima li interrompo
            Interlocked.Increment(ref stopHub);
            inSpegnimento = true; Tronca();
            ThreadPool.QueueUserWorkItem(_ =>
            {
                for (int i = 0; i < 300 && occupato != 0; i++) Thread.Sleep(100);
                if (!Esegui("Lo spegnimento", () => { try { FaiSpegni(); } finally { inSpegnimento = false; } }))
                {
                    inSpegnimento = false;
                    Log.Scrivi("sistema", "errore", "Non sono riuscito a spegnere: un'altra operazione non si ferma. Riprova tra poco.");
                }
            });
            sveglia.Set();
        }
        void Tronca()
        {
            annullato = true;
            var q = lunga; if (q != null) Log.Taci = DateTime.Now.AddSeconds(6);      // la chiusura che segue è nostra
            if (q != null) try { q.Abort(); } catch (WebException) { }
        }

        /// Controllo al momento, per chiedere conferma anche dal menu dell'icona.
        public bool StaRispondendo()
        {
            if (StatoModello != "pronto" || modello == null) return false;
            int codice;
            var posti = Json.Lista(Json.Leggi(Chiama("GET", "/slots?autoload=false&model=" + Uri.EscapeDataString(Json.Testo(modello, "id")), null, 1500, out codice)));
            return codice == 200 ? posti.Any(s => Json.Si(s, "is_processing")) : attivita != "ferma";
        }

        public void Riavvia()
        {
            string id = modello == null ? "" : Json.Testo(modello, "id");
            Esegui("Il riavvio", () => { if (FaiSpegni_()) { inArresto = false; FaiAccendi(id); } });
        }

        void FaiAccendi(string id)
        {
            int estraneo;
            var t = Processi.ConNome("llama-server.exe");
            if (Principale(t, out estraneo) != null) { if (id != "") FaiCarica(id); return; }
            if (estraneo != 0)
            {
                Log.Scrivi("sistema", "errore", "Non posso accendere: la porta è occupata da " + Processi.NomeDi(estraneo) + ".", "Porta " + P.Porta + ", processo " + estraneo);
                Imposta("errore", "La porta è occupata da un altro programma."); return;
            }
            vuoleAcceso = DateTime.Now; Imposta("avvio"); Log.AccesoDaQui = true;
            var v = Log.Scrivi("sistema", "corso", "Accendo llama.cpp.");
            sveglia.Set();
            if (File.Exists(P.Pausa)) File.Delete(P.Pausa);

            dynamic att = null;
            if (P.Script != "")
                lanciato = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + P.Script + "\"") { UseShellExecute = false, CreateNoWindow = true });
            else if (Diretto)
            {
                string d = Motore.Cartella(P);
                if (d == "")
                {
                    vuoleAcceso = null;
                    Log.Cambia(v, "errore", "Manca llama.cpp.", "Apri di nuovo il setup di Zanmato e scegli il motore, oppure indica la cartella con llama-server.exe nelle Opzioni.");
                    Imposta("errore", "Manca llama.cpp: sceglilo nelle Opzioni."); return;
                }
                lanciato = Motore.Avvia(P, d);
            }
            else
            {
                att = Attivita();
                if (att == null)
                {
                    vuoleAcceso = null;
                    Log.Cambia(v, "errore", "Non trovo l'attività pianificata che avvia llama.cpp.", "Nome cercato: " + P.Attivita);
                    Imposta("errore", "Manca l'attività che lo avvia."); return;
                }
                if ((int)att.State == 4) { att.Stop(0); Thread.Sleep(1500); }        // rimasta appesa senza server
                att.Run(null);
            }

            var orologio = Stopwatch.StartNew(); bool visto = false;
            while (orologio.Elapsed.TotalSeconds < 330 && !fine && !annullato)
            {
                Thread.Sleep(400);
                if (FamigliaOra().Count > 0)
                {
                    visto = true; int codice;
                    Chiama("GET", "/health", null, 3000, out codice);
                    if (codice == 200)
                    {
                        Log.Cambia(v, "ok", "llama.cpp è acceso, pronto in " + Registro.Secondi(orologio.Elapsed.TotalSeconds) + ".");
                        vuoleAcceso = null; Imposta("acceso");
                        var avvio = elenco.FirstOrDefault(x => x.Avvio);
                        if (id != "" && (avvio == null || avvio.Id != id)) FaiCarica(id);
                        return;
                    }
                    continue;
                }
                bool vivo = att == null ? !lanciato.HasExited : (int)att.State == 4;
                if (!vivo && orologio.Elapsed.TotalSeconds > 4 || visto && orologio.Elapsed.TotalSeconds > 10 && !vivo) break;
            }
            if (annullato) { Log.AccesoDaQui = false; Log.Cambia(v, "info", "Accensione annullata."); vuoleAcceso = null; return; }
            int esito = att == null ? (lanciato.HasExited ? lanciato.ExitCode : -1) : (int)att.LastTaskResult;
            Log.Leggi(null); Log.AccesoDaQui = false;
            string causa = Log.UltimaCausa != "" ? Log.UltimaCausa : Diretto ? Motore.Spiega(esito) : "il tuo script di avvio si è fermato";
            Log.Cambia(v, "errore", "llama.cpp non è partito: " + causa + ".", "Codice di uscita: " + esito + Environment.NewLine + UltimeRighe());
            vuoleAcceso = null; Imposta("errore", "Non è partito: " + causa + ".");
        }

        void FaiSpegni() { FaiSpegni_(); }
        bool FaiSpegni_()
        {
            inArresto = true; vuoleAcceso = null; Imposta("arresto");
            var famiglia = FamigliaOra();
            double teneva = famiglia.Sum(x => x.Riservata) / Memoria.GB;
            var prima = Memoria.Leggi();
            var v = Log.Scrivi("sistema", "corso", "Spengo llama.cpp.");
            sveglia.Set();

            // stesso segnale usato da stop.bat: nessuno deve riaccenderlo da solo
            File.WriteAllText(P.Pausa, "");

            // prima con le buone: il modello si scarica da sé
            string id = IdCaricato();
            if (id != "")
            {
                int codice; Chiama("POST", "/models/unload", Json.Scrivi(new Dictionary<string, object> { { "model", id } }), 5000, out codice);
                if (codice == 200) Aspetta(25, () => IdCaricato() == "");
            }
            if (famiglia.Count > 0) Log.Leggi(famiglia[0].Avvio);

            if (P.Attivita != "") { var att = Attivita(); if (att != null && (int)att.State == 4) { att.Stop(0); Thread.Sleep(700); } }
            var resti = FamigliaOra();
            foreach (var x in famiglia) if (!resti.Any(y => y.Pid == x.Pid)) resti.Add(x);
            string problema = "";
            foreach (var x in resti)
                try { Processi.Chiudi(x); }
                catch (System.ComponentModel.Win32Exception e) { problema = e.Message; }
            bool chiuso = Aspetta(12, () => FamigliaOra().Count == 0 && Processi.ConNome("llama-server.exe").All(x => !resti.Any(y => y.Pid == x.Pid && y.Avvio == x.Avvio)));
            if (lanciato != null) lanciato.WaitForExit(3000);

            if (!chiuso)
            {
                Log.Cambia(v, "errore", "llama.cpp è ancora aperto: Windows non mi permette di chiuderlo.", problema);
                Imposta("errore", "Non riesco a chiuderlo."); return false;
            }
            Thread.Sleep(500);
            var dopo = Memoria.Leggi();
            Log.ServerFinito();
            Azzera(); usoPerScheda.Clear(); RiservataLlama = 0;
            lock (chiaveStato) liberati = Math.Round(teneva, 1);
            string misura = prima == null || dopo == null ? "" : "Memoria riservata del PC: prima " + prima.RiservataUsata.ToString("0.0") + " GB, dopo " + dopo.RiservataUsata.ToString("0.0") + " GB.";
            Log.Cambia(v, "ok", "llama.cpp è spento." + (teneva > 0.1 ? " Liberati " + teneva.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("it-IT")) + " GB." : ""), misura);
            Imposta("spento");
            return true;
        }

        string IdCaricato()
        {
            int codice; string id, stato;
            return Caricato(out id, out stato, out codice) ? id : "";
        }
        bool Caricato(out string id, out string stato, out int codice)
        {
            id = stato = "";
            var r = Json.Leggi(Chiama("GET", "/models", null, 4000, out codice));
            foreach (var m in Json.Lista(Json.Val(r, "data")))
            {
                string v = Json.Testo(Json.Val(m, "status"), "value");
                if (v == "loaded" || v == "loading" || v == "sleeping") { id = Json.Testo(m, "id"); stato = v; return true; }
            }
            return false;
        }

        public void Carica(string id) { Esegui("Il caricamento", () => FaiCarica(id)); }
        public void Scarica() { Esegui("Lo scaricamento", () => { string id = IdCaricato(); if (id != "") FaiScarica(id); }); }

        bool FaiScarica(string id)
        {
            inScarico = id; sveglia.Set();
            int codice;
            string r = Chiama("POST", "/models/unload", Json.Scrivi(new Dictionary<string, object> { { "model", id } }), 10000, out codice);
            if (codice != 200)
            {
                Log.Scrivi("modelli", "errore", Configurazione.Bello(id) + " non si è lasciato scaricare.", "Risposta " + codice + ": " + Spiega(r));
                inScarico = ""; return false;
            }
            bool ok = Aspetta(40, () => IdCaricato() != id);
            inScarico = "";
            if (!ok) Log.Scrivi("modelli", "errore", Configurazione.Bello(id) + " è ancora in memoria dopo 40 secondi.");
            return ok;
        }

        bool FaiCarica(string id)
        {
            string ora, stato; int codice;
            // se un altro modello si sta ancora caricando, lo lascio finire: interromperlo a metà è meno sicuro
            Aspetta(180, () => !Caricato(out ora, out stato, out codice) || stato != "loading");
            string c = IdCaricato();
            if (annullato) return false;
            if (c == id) return true;
            if (c != "" && !FaiScarica(c)) return false;
            lock (chiaveStato) errori.Remove(id);
            Log.UltimaCausa = "";
            string r = Chiama("POST", "/models/load", Json.Scrivi(new Dictionary<string, object> { { "model", id } }), 15000, out codice);
            if (codice != 200) { Fallito(id, "llama.cpp ha rifiutato la richiesta", "Risposta " + codice + ": " + Spiega(r), true); return false; }
            sveglia.Set();
            string esito = ""; DateTime via = DateTime.Now;
            Aspetta(330, () =>
            {
                int k; var d = Json.Leggi(Chiama("GET", "/models", null, 4000, out k));
                if (k == 0) { esito = FamigliaOra().Count == 0 ? "chiuso" : ""; return esito != ""; }
                foreach (var m in Json.Lista(Json.Val(d, "data")))
                {
                    if (Json.Testo(m, "id") != id) continue;
                    var s = Json.Val(m, "status"); string v = Json.Testo(s, "value");
                    if (v == "loaded" || v == "sleeping") esito = "ok";
                    else if (v != "loading" && (Json.Si(s, "failed") || (DateTime.Now - via).TotalSeconds > 5)) esito = "fallito";
                }
                return esito != "";
            });
            if (esito == "ok") return true;
            if (esito == "chiuso" || annullato) return false;
            Thread.Sleep(400);
            var f = FamigliaOra(); if (f.Count > 0) Log.Leggi(f[0].Avvio);
            Fallito(id, esito == "fallito" ? (Log.UltimaCausa != "" ? Log.UltimaCausa : "si è chiuso durante il caricamento") : "non è pronto dopo cinque minuti", "", esito != "fallito");
            return false;
        }
        void Fallito(string id, string causa, string dettaglio, bool scrivi)
        {
            lock (chiaveStato) errori[id] = "Non caricato: " + causa + ".";
            if (scrivi) Log.Scrivi("modelli", "errore", Configurazione.Bello(id) + " non si è caricato: " + causa + ".", dettaglio);
        }

        public void ModelloAvvio(string id)
        {
            Esegui("Il cambio di configurazione", () =>
            {
                string copia = Configurazione.ScegliAvvio(P.Modelli, id);
                Log.Scrivi("sistema", "ok", id == "" ? "Alla prossima accensione non si carica nessun modello." : "Alla prossima accensione si carica " + Configurazione.Bello(id) + ".", "Copia della configurazione di prima: " + copia);
            });
        }

        // ---------- motore e modelli nuovi ----------

        /// Vero quando llama.cpp lo avvia Zanmato, senza uno script o un'attività dell'utente.
        public string IdOra { get { lock (chiaveStato) return modello == null ? "" : Json.Testo(modello, "id"); } }
        public bool AvviatoDaQui { get { return Diretto && (Stato == "acceso" || Stato == "avvio"); } }
        bool Diretto { get { return P.Script == "" && P.Attivita == ""; } }

        object MotorePacco()
        {
            if (!Diretto) return null;
            string d = Motore.Cartella(P);
            return new Dictionary<string, object> { { "ora", d == Motore.Di("cuda") ? "cuda" : d == Motore.Di("vulkan") ? "vulkan" : d }, { "cuda", Motore.CEgia("cuda") }, { "vulkan", Motore.CEgia("vulkan") } };
        }
        public void CambiaMotore(string quale)
        {
            if (quale != "cuda" && quale != "vulkan" && !File.Exists(Path.Combine(quale, "llama-server.exe"))) { Log.Scrivi("sistema", "errore", "In quella cartella non c'è llama-server.exe.", quale); return; }
            P.Ricorda("Motore", quale); cartellaServer = ""; bool acceso = FamigliaOra().Count > 0;
            Log.Scrivi("sistema", "ok", acceso ? "Motore cambiato: vale dalla prossima accensione." : "Motore cambiato.", Motore.Cartella(P));
        }
        /// La porta è presa da un altro programma: ne scelgo una libera.
        public void CambiaPorta()
        {
            int n = Rete.Libera(P.Porta + 1);
            P.Ricorda("Porta", n); opencode.Porta = n;
            Log.Scrivi("sistema", "ok", "Da adesso llama.cpp usa la porta " + n + ".", "Se altri programmi usano llama.cpp, il nuovo indirizzo è " + P.Indirizzo + "/v1");
            Imposta("spento"); sveglia.Set();
        }

        object Aggiunte()
        {
            double grande = Schede.Maggiore;
            return new Dictionary<string, object> { { "hub", Hub.Pacco() }, { "esitoHub", esitoHub }, { "impegnato", Volatile.Read(ref scaricamento) != 0 }, { "cerca", cerca }, { "posti", posti.ToArray() }, { "scarico", scarico.Pacco() }, { "cartella", P.CartellaGguf },
                { "catalogo", catalogo.Where(x => !elenco.Any(m => Path.GetFileName(m.File).Equals(Path.GetFileName(Json.Testo(Json.Lista(Json.Val(x, "file"))[0], "url")), StringComparison.OrdinalIgnoreCase) && m.Errore == "")).ToArray() }, { "scheda", Math.Round(grande, 1) } };
        }
        /// Cerca modelli che altri programmi hanno già scaricato.
        public void GuardaPosti()
        {
            if (cerca) return; cerca = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var r = new List<Dictionary<string, object>>();
                try
                {
                    LeggiElenco();
                    foreach (var x in Modelli.Posti(P))
                    {
                        var nuovi = Nuovi(Modelli.Cerca(x.Value)); if (nuovi.Count == 0) continue;
                        r.Add(new Dictionary<string, object> { { "nome", x.Key }, { "cartella", x.Value }, { "quanti", nuovi.Count }, { "gb", Math.Round(nuovi.Sum(m => m.Gb), 1) } });
                    }
                }
                catch (Exception e) { Guasto(P, e); }
                posti = r; cerca = false; sveglia.Set();
            });
        }
        List<Modelli.Trovato> Nuovi(List<Modelli.Trovato> tutti) { return tutti.Where(t => !elenco.Any(m => string.Equals(m.File.Replace('/', '\\'), t.File, StringComparison.OrdinalIgnoreCase))).ToList(); }

        public void AggiungiCartella(string d)
        {
            Esegui("L'aggiunta dei modelli", () =>
            {
                var v = Log.Scrivi("modelli", "corso", "Cerco modelli in " + d + ".");
                var tutti = Modelli.Cerca(d); elencoDel = DateTime.MinValue; LeggiElenco(); var nuovi = Nuovi(tutti);
                if (nuovi.Count == 0) { Log.Cambia(v, tutti.Count > 0 ? "ok" : "avviso", tutti.Count > 0 ? "I modelli di quella cartella ci sono già tutti." : "In quella cartella non ci sono modelli GGUF che sanno conversare.", d); return; }
                Aggiungi(nuovi, v);
            });
        }
        void Aggiungi(List<Modelli.Trovato> nuovi, Voce v)
        {
            var righe = new List<KeyValuePair<string, Dictionary<string, string>>>(); var presi = new HashSet<string>(elenco.Select(m => m.Id), StringComparer.OrdinalIgnoreCase); string motore = Cartella();
            foreach (var t in nuovi)
            {
                string id = t.Id; for (int i = 2; !presi.Add(id); i++) id = t.Id + "-" + i;
                var d = new Dictionary<string, string> { { "model", t.File } }; if (t.Occhi != "") d["mmproj"] = t.Occhi;
                var m = new Modello { Id = id, Nome = Configurazione.Bello(id), File = t.File, Vista = t.Occhi != "", Proprie = d, Comuni = new Dictionary<string, string>() };
                if (nuovi.Count > 1) Log.Cambia(v, "corso", "Preparo " + m.Nome + ".");
                d["c"] = tweak.ContestoAdatto(m, motore).ToString(); righe.Add(new KeyValuePair<string, Dictionary<string, string>>(id, d));
            }
            foreach (var x in righe) { tweak.Dimentica(x.Key); ricordi.Dimentica(x.Key); }      // un modello tolto può aver lasciato misure sotto lo stesso nome: non sono sue
            bool primi = elenco.Count == 0; string copia = Configurazione.Aggiungi(P.Modelli, righe);
            if (primi) Configurazione.ScegliAvvio(P.Modelli, righe[0].Key);
            Rileggi(); GuardaPosti();
            Log.Cambia(v, "ok", righe.Count == 1 ? "Aggiunto " + Configurazione.Bello(righe[0].Key) + "." : "Aggiunti " + righe.Count + " modelli.", string.Join(Environment.NewLine, righe.Select(x => x.Value["model"] + "  (contesto " + x.Value["c"] + ")").ToArray()) + (copia == "" ? "" : Environment.NewLine + "Copia della configurazione di prima: " + copia));
        }
        void Rileggi()
        {
            elencoDel = DateTime.MinValue; LeggiElenco(); int codice;
            if (FamigliaOra().Count > 0) Chiama("GET", "/models?reload=1", null, 10000, out codice);
        }
        public void TogliModello(string id)
        {
            Esegui("La modifica dell'elenco", () =>
            {
                if (IdCaricato() == id && !FaiScarica(id)) return;
                string copia = Configurazione.Togli(P.Modelli, id); Rileggi(); GuardaPosti();
                Log.Scrivi("modelli", "ok", Configurazione.Bello(id) + " tolto dall'elenco. Il file resta sul disco.", copia == "" ? "" : "Copia della configurazione di prima: " + copia);
            });
        }
        /// Scarica un modello del catalogo. Non blocca gli altri comandi.
        public void ScaricaModello(string id)
        {
            var voce = catalogo.FirstOrDefault(x => Json.Testo(x, "id") == id); if (voce == null || Interlocked.CompareExchange(ref scaricamento, 1, 0) != 0) return;
            string nome = Json.Testo(voce, "nome");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var v = Log.Scrivi("modelli", "corso", "Scarico " + nome + " da Hugging Face.", Json.Testo(voce, "pagina"));
                try
                {
                    var file = scarico.Prendi(voce, P.CartellaGguf);
                    if (file == null) { if (scarico.Errore == "") Log.Cambia(v, "info", "Scaricamento di " + nome + " fermato. Se lo riprendi, riparte da lì."); else Log.Cambia(v, "errore", nome + " non è stato scaricato.", scarico.Errore); return; }
                    for (int i = 0; i < 3000 && occupato != 0 && !fine; i++) Thread.Sleep(100);
                    var t = new Modelli.Trovato { File = file[0], Id = Json.Testo(voce, "nome").Replace(' ', '-'), Occhi = file.Length > 1 ? file[1] : "" };
                    Esegui("L'aggiunta del modello", () => Aggiungi(new List<Modelli.Trovato> { t }, v));
                }
                catch (Exception e) { Guasto(P, e); Log.Cambia(v, "errore", nome + " non è stato scaricato.", e.Message); }
                finally { Interlocked.Exchange(ref scaricamento, 0); sveglia.Set(); }
            });
            sveglia.Set();
        }
        public void FermaScarico() { scarico.Ferma(); }

        // ---------- scheda Harness ----------

        string harness = "";                         // quello mostrato ora
        Dictionary<string, object> PaccoHarness()
        {
            var suo = opencode.Pacco(elenco); var l = altri.Trovati().ToList(); if (suo != null) l.Insert(0, new[] { "opencode", "OpenCode" });
            harness = l.Count == 0 ? "" : l.Any(x => x[0] == P.Harness) ? P.Harness : l[0][0]; if (harness == "") return null;
            var r = harness == "opencode" ? suo : altri.Pacco(harness); if (r == null) return suo;
            r["k"] = harness; r["programmi"] = l.ToArray(); r["opencode"] = suo != null && Json.Testo(suo, "guasto") == "" && !suo.ContainsKey("illeggibile"); r["collegati"] = altri.Collegati(); r["inProva"] = Volatile.Read(ref inProva) != 0; return r;
        }
        public string FileHarness { get { return harness == "opencode" ? opencode.FileConf : altri.FileDi(harness); } }
        public string ComandoHarness { get { return harness == "opencode" ? "" : altri.Comando(harness); } }
        public void ScegliHarness(string k) { P.Ricorda("Harness", k); }
        public void ApriHarness(string dove)
        {
            string k = harness; if (k == "opencode") return;
            altri.Apri(k, dove); Log.Scrivi("sistema", "ok", altri.Nome(k) + " aperto.", dove);
        }
        /// Apre davvero il programma, senza finestra, e controlla che sappia usare uno strumento con il modello locale.
        public void ProvaHarness()
        {
            string k = harness; if (k == "opencode" || Interlocked.Exchange(ref inProva, 1) == 1) return;
            var voce = Log.Scrivi("sistema", "corso", "Provo " + altri.Nome(k) + " con il modello locale."); sveglia.Set();
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { string no = altri.Prova(k); if (no == "") Log.Cambia(voce, "ok", altri.Nome(k) + " funziona: ha letto un file con il modello locale."); else Log.Cambia(voce, "errore", altri.Nome(k) + " non ha superato la prova.", no); altri.Esito(k, no == ""); }
                catch (Exception e) { Guasto(P, e); Log.Cambia(voce, "errore", altri.Nome(k) + " non si è aperto.", e.Message); altri.Esito(k, false); }
                finally { Interlocked.Exchange(ref inProva, 0); sveglia.Set(); }
            });
        }
        int inProva;
        public void CambiaHarness(string k, object v)
        {
            string parte = k.Split(':')[0], chi = harness;
            if (parte == "daHub") return;
            if (parte == "adattatore") { string id = k.Substring(11); Esegui("L'adattatore per le immagini", () => MettiAdattatore(id, chi)); return; }
            string copia = "", fatto = chi == "opencode" ? opencode.Cambia(k, v, elenco, out copia) : altri.Cambia(chi, k, v);
            if (fatto != "" && parte == "browser" && v is bool && (bool)v && !OpenCode.BrowserPronto()) PreparaBrowser();
            if (fatto != "") Log.Scrivi("sistema", "ok", altri.Nome(chi) + ": " + fatto + ".", chi != "opencode" ? "" : opencode.FileConf + (copia == "" ? "" : "\nCopia del file di prima: " + copia));
        }

        /// Scarica subito il componente del browser: altrimenti la prima chat partirebbe senza.
        void PreparaBrowser()
        {
            string nodo = OpenCode.Nodo(); if (nodo == "") return;
            var voce = Log.Scrivi("sistema", "corso", "Scarico il componente per usare il browser.");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Directory.CreateDirectory(OpenCode.CartellaBrowser); string fisso = OpenCode.NodoFisso(); if (!File.Exists(fisso)) { File.Copy(nodo, fisso + ".nuovo", true); File.Move(fisso + ".nuovo", fisso); }
                    var i = new ProcessStartInfo(nodo, "\"" + OpenCode.Npm(nodo) + "\" install --no-audit --no-fund --ignore-scripts --prefix \"" + OpenCode.CartellaBrowser + "\" @playwright/mcp@" + OpenCode.VersioneBrowser) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = OpenCode.CartellaBrowser };
                    using (var x = Process.Start(i))
                    {
                        bool finito = x.WaitForExit(300000); if (!finito) x.Kill();
                        if (finito && x.ExitCode == 0 && OpenCode.BrowserPronto()) Log.Cambia(voce, "ok", "Il browser per i modelli è pronto."); else Log.Cambia(voce, "errore", "Non sono riuscito a scaricare il componente del browser. Controlla la connessione e riaccendi la funzione.");
                    }
                }
                catch (Exception e) { Log.Cambia(voce, "errore", "Il componente del browser non si è avviato.", e.Message); }
                sveglia.Set();
            });
        }

        /// Scrive mmproj in models.ini e prova a caricare il modello. Se non parte, rimette tutto com'era.
        void MettiAdattatore(string id, string chi)
        {
            var m = Trova(id); if (m == null || m.Vista) return;
            string f = Gguf.Adattatore(m.File), copia; if (f == "") return;
            bool acceso = FamigliaOra().Count > 0; Func<string, Func<string>> scrivi = x => () => Configurazione.Cambia(P.Modelli, id, new Dictionary<string, string> { { "mmproj", x } });
            if (!acceso) copia = scrivi(f)(); else if (!Metti(m, scrivi(f), out copia)) return;
            if (acceso && !FaiCarica(id))
            {
                string dopo; annullato = false; Metti(m, scrivi(null), out dopo, true);
                Log.Scrivi("modelli", "errore", m.Nome + " non parte con l'adattatore per le immagini: ho rimesso tutto com'era."); return;
            }
            Trova(id); string altra; if (chi == "opencode") opencode.Cambia("immagini:" + opencode.ChiaveDi(id, elenco), true, elenco, out altra); else altri.Cambia(chi, "immagini:" + id + ":", true);
            Log.Scrivi("modelli", "ok", m.Nome + " ora vede le immagini.", copia == "" ? "" : "Copia della configurazione di prima: " + copia);
        }

        // ---------- scheda Tweak ----------

        public void Prova(string id, Dictionary<string, object> chiesti)
        {
            Esegui("La prova", () => { try { FaiProva(id, chiesti); } finally { Fase("", ""); Log.InMisura = false; } });
        }
        /// Ferma la prova in corso, ma lascia acceso llama.cpp.
        public void Interrompi() { if (fase != "") Tronca(); }
        void Fase(string f, string id) { if (fase != f) faseDa = DateTime.Now; fase = f; faseId = id; sveglia.Set(); }

        Modello Trova(string id) { elencoDel = DateTime.MinValue; LeggiElenco(); return elenco.FirstOrDefault(x => x.Id == id); }

        /// Scarica il modello, scrive i valori e li fa rileggere a llama.cpp, che resta acceso. Se non li rilegge, il file torna com'era.
        bool Metti(Modello m, Func<string> scrivi, out string copia, bool tieni = false)
        {
            copia = "";
            if (IdCaricato() == m.Id && !FaiScarica(m.Id)) return false;
            var prima = File.ReadAllBytes(P.Modelli); copia = scrivi();
            int codice, poi; Chiama("GET", "/models?reload=1", null, 10000, out codice);
            if (codice != 200 && !tieni) { File.WriteAllBytes(P.Modelli, prima); elencoDel = DateTime.MinValue; Chiama("GET", "/models?reload=1", null, 10000, out poi); }
            if (codice != 200) throw new InvalidOperationException("llama.cpp non ha riletto la configurazione (risposta " + codice + ").");
            return true;
        }

        void FaiProva(string id, Dictionary<string, object> chiesti)
        {
            var m = Trova(id); if (m == null) return;
            guastoProva = ""; Fase("carica", id);
            if (FamigliaOra().Count == 0) { FaiAccendi(id); if (annullato || Stato == "errore") return; }
            var prima = tweak.Valori(m); var righe = tweak.Scritte(m); var nuovi = tweak.Controlla(m, chiesti);
            bool cambia = !Tweak.Uguali(prima, nuovi);

            // senza una misura di partenza non c'è niente con cui confrontare
            var gia = cambia ? tweak.Misura(id, prima) : null;
            if (cambia && (gia == null || Json.Num(gia, "righe") <= 0) && FaiCarica(id)) { Misura(m, prima, "base"); Fase("carica", id); }
            if (annullato) return;

            string copia = "";
            if (cambia)
            {
                try { if (!Metti(m, () => tweak.Applica(m, nuovi), out copia)) return; }
                catch (InvalidOperationException)
                {
                    guastoProva = "llama.cpp non ha riletto la configurazione. Ho rimesso i valori di prima.";
                    if (!annullato) FaiCarica(id);
                    throw;
                }
                Log.Scrivi("modelli", "info", m.Nome + ": provo " + Racconta(prima, nuovi) + ".", copia == "" ? "" : "Copia della configurazione di prima: " + copia);
                m = Trova(id);
            }
            // "ngram" riusa le frasi già scritte: rimisurando lo stesso testo sembrerebbe più veloce. Si riparte da zero
            if (!cambia && IdCaricato() == id && Tweak.Riga(m, "spec-type", null).Contains("ngram") && !FaiScarica(id)) return;
            bool ok = FaiCarica(id);
            if (ok) { Misura(m, nuovi); return; }                      // una misura interrotta non toglie i valori: il modello funziona
            string causa = ""; lock (chiaveStato) errori.TryGetValue(id, out causa);
            if (!annullato) tweak.Segna(id, nuovi, new Dictionary<string, object> { { "errore", causa ?? "Non caricato." } });
            if (!cambia) return;

            // valori che non funzionano: rimetto quelli di prima
            annullato = false;
            if (!Metti(m, () => tweak.Rimetti(m, righe), out copia, true)) return;
            lock (chiaveStato) errori.Remove(id);
            Log.Scrivi("modelli", "ok", m.Nome + ": ho rimesso i valori di prima.");
            if (!inSpegnimento) FaiCarica(id);
        }

        static string Racconta(Dictionary<string, object> a, Dictionary<string, object> b)
        {
            var nomi = new Dictionary<string, string> { { "c", "contesto" }, { "kv", "memoria della chat" }, { "strati", "strati sulla scheda" }, { "anticipo", "token anticipati" }, { "blocco", "blocco di lettura" } };
            return string.Join(", ", nomi.Where(n => Json.Testo(a, n.Key) != Json.Testo(b, n.Key)).Select(n =>
            {
                string kv = Json.Val(b, n.Key) as string;
                string t = kv != null ? kv == "f16" ? "piena" : kv == "q8_0" ? "media" : "compatta" : Json.Num(b, n.Key) < 0 ? "automatici" : n.Key == "anticipo" && Json.Num(b, n.Key) == 0 ? "spenti" : Json.Num(b, n.Key).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("it-IT"));
                return n.Value + " " + t;
            }).ToArray());
        }

        /// Una richiesta di codice e una di prosa: dalla prima si ricava la lettura, dalla media delle due la scrittura.
        void Misura(Modello m, Dictionary<string, object> valori, string passo = "misura")
        {
            guastoProva = ""; Fase(passo, m.Id); Log.InMisura = true;
            var v = Log.Scrivi("risposte", "corso", "Misuro la velocità di " + m.Nome + ".");
            double contesto = Json.Num(valori, "c"), legge = 0, secondi = 0; int fatte = 0, scritti = 0, letti = 0; string guasto = "";
            int righe = Tweak.Righe(contesto > 0 ? contesto : 8192), risposta = 300;
            string posto = PostoOra(m.Id); bool giaMisurato = tweak.HaMisure(m.Id);
            var confronti = tweak.Riferimenti(m, valori, posto);

            // Una piccola sonda dice quanto durerebbe la misura. Se supera circa 4 minuti (per esempio col solo processore) la accorcio
            double sondaLegge, sondaScrive, budget; bool due = false;
            double.TryParse(Environment.GetEnvironmentVariable("ZANMATO_BUDGET_MISURA"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out budget); if (budget <= 0) budget = 240;   // la variabile serve solo alle prove
            if (Sonda(m, out sondaLegge, out sondaScrive) && !annullato)
            {
                Func<double, double, double> durata = (r, n) => r * 38 / sondaLegge + 2 * n / sondaScrive;
                double intera = durata(righe, risposta);
                // due velocità si confrontano solo a parità di lunghezza: se si può, uso quella della misura di confronto
                var pari = confronti.FirstOrDefault(x => Json.Num(x, "righe") <= righe && durata(Json.Num(x, "righe"), Json.Num(x, "risposta")) <= budget * 1.5);
                if (pari != null) { righe = (int)Json.Num(pari, "righe"); risposta = (int)Json.Num(pari, "risposta"); }
                else if (intera > budget)
                {
                    risposta = (int)Math.Max(48, Math.Min(300, 50 * sondaScrive));
                    righe = (int)Math.Max(5, Math.Min(righe, (budget - 2.0 * risposta / sondaScrive) * sondaLegge / 38));
                    Log.Scrivi("risposte", "info", "Questo PC è lento: accorcio la misura (testo più corto, circa " + Math.Round(durata(righe, risposta)) + " secondi invece di " + Math.Round(intera) + ").");
                }
                // il secondo giro serve a vedere quanto la velocità oscilla da sola. Con "ngram" no: il testo già scritto sembrerebbe più veloce
                due = durata(righe, risposta) * 2 <= budget && !Tweak.Riga(m, "spec-type", null).Contains("ngram");
            }
            var giri = new List<double>();
            for (int i = 0; i < (due ? 4 : 2) && !annullato; i++)
            {
                int codice;
                string r = Chiama("POST", "/v1/chat/completions", Json.Scrivi(new Dictionary<string, object> {
                    { "model", m.Id }, { "messages", new[] { new Dictionary<string, object> { { "role", "user" }, { "content", Tweak.Domanda(righe, i % 2 == 1) } } } },
                    { "max_tokens", risposta }, { "ignore_eos", true }, { "temperature", 0 }, { "seed", 1 }, { "cache_prompt", i > 0 } }), 600000, out codice);
                var t = Json.Val(Json.Leggi(r), "timings"); double v1 = Json.Num(t, "predicted_per_second");
                if (codice != 200 || v1 <= 0) { guasto = codice == 0 ? "nessuna risposta" : "risposta " + codice + ": " + Spiega(r); break; }
                if (i == 0) { legge = Json.Num(t, "prompt_per_second"); letti = (int)Json.Num(t, "prompt_n"); }
                if (i < 2) scritti += (int)Json.Num(t, "predicted_n");
                secondi += 1 / v1; fatte++;
                if (i % 2 == 1) giri.Add(fatte == 2 ? secondi : secondi - giri[0]);
            }
            lunga = null;
            Thread.Sleep(300); Log.Leggi(null); Log.InMisura = false;
            if (annullato) { Log.Cambia(v, "info", "Misura interrotta."); return; }
            if (fatte < 2) { guastoProva = "La misura non è riuscita. Il motivo è nel Registro."; Log.Cambia(v, "errore", "La misura di " + m.Nome + " non è riuscita.", guasto); return; }
            if (fatte == 3) { secondi = giri[0]; fatte = 2; }          // secondo giro a metà: non conta
            double scrive = fatte / secondi;                           // media sui tempi, non sulle velocità
            double oscilla = giri.Count < 2 ? 0 : 100 * Math.Abs(giri[0] - giri[1]) / Math.Min(giri[0], giri[1]);
            if (posto != PostoOra(m.Id)) posto = "";                   // scheda cambiata durante la misura: niente confronti
            var rif = posto == "" ? null : confronti.FirstOrDefault(x => Json.Num(x, "righe") == righe && Json.Num(x, "risposta") == risposta && Json.Num(x, "letti") == letti && Json.Num(x, "scritti") == scritti);
            object confronto = rif == null ? null : new Dictionary<string, object> { { "con", Tweak.Uguali(valori, Json.Val(rif, "valori")) ? "stessi" : Tweak.Uguali(tweak.DiPartenza(m), Json.Val(rif, "valori")) ? "iniziali" : "precedente" },
                { "scrive", Json.Num(rif, "scrive") }, { "legge", Json.Num(rif, "legge") }, { "oscilla", Json.Num(rif, "oscilla") }, { "valori", Json.Val(rif, "valori") } };
            double scarto = 0; var stima = tweak.Stima(m, valori, Cartella());
            if (stima != null && stima.Count > 0 && impegnata > 0) scarto = Math.Max(0.01, Math.Min(8, impegnata - stima.Values.Max()));
            tweak.Segna(m.Id, valori, new Dictionary<string, object> { { "scrive", Math.Round(scrive, 3) }, { "legge", Math.Round(legge) }, { "righe", righe }, { "risposta", risposta }, { "letti", letti }, { "scritti", scritti }, { "posto", posto }, { "oscilla", Math.Round(oscilla, 1) }, { "confronto", confronto }, { "altre", giaMisurato }, { "video", Math.Round(impegnata, 2) }, { "scarto", Math.Round(scarto, 2) } }, tweak.DiPartenza(m));
            Log.Cambia(v, "ok", m.Nome + ": scrive " + Math.Round(scrive) + " token al secondo, ne legge " + Math.Round(legge) + ".", Json.Scrivi(valori));
        }

        /// Motore e scheda su cui gira adesso questo modello. "" se non si sa.
        string PostoOra(string id)
        {
            string dir = Cartella(); var vecchio = modello; Dictionary<string, object> ora = null;
            if (tweak.QuanteSchede(dir) < 2) return tweak.Posto(dir, "");
            // con più schede guardo su quale sta davvero, in un'osservazione fatta da adesso in poi
            sveglia.Set();
            for (int i = 0; i < 50 && !annullato; i++)
            {
                ora = modello; if (ora != vecchio && ora != null && Json.Testo(ora, "id") == id && Json.Testo(ora, "stato") == "pronto") break;
                ora = null; Thread.Sleep(100);
            }
            var dove = ora == null ? null : Json.Val(ora, "schede") as List<object>;
            return dove == null || dove.Count == 0 ? "" : tweak.Posto(dir, Json.Testo(dove[0], "nome"));
        }

        /// Una richiesta breve e diversa dalla misura vera: dice quanto è veloce questo PC a leggere e a scrivere.
        bool Sonda(Modello m, out double legge, out double scrive)
        {
            legge = 0; scrive = 0; int codice;
            var t0 = new StringBuilder(); for (int i = 0; i < 40; i++) t0.Append("grano orzo ") ;
            string r = Chiama("POST", "/v1/chat/completions", Json.Scrivi(new Dictionary<string, object> {
                { "model", m.Id }, { "messages", new[] { new Dictionary<string, object> { { "role", "user" }, { "content", t0 + "\nDimmi tre colori." } } } },
                { "max_tokens", 24 }, { "temperature", 0 }, { "seed", 1 }, { "cache_prompt", false } }), 300000, out codice);
            if (codice != 200) return false;
            var t = Json.Val(Json.Leggi(r), "timings");
            legge = Json.Num(t, "prompt_per_second"); scrive = Json.Num(t, "predicted_per_second");
            return legge > 0 && scrive > 0;
        }

        string Cartella() { return cartellaServer != "" ? cartellaServer : Motore.Cartella(P); }

        /// Memoria video prevista con questi valori, scheda per scheda.
        public object Stima(string id, Dictionary<string, object> chiesti)
        {
            var m = elenco.FirstOrDefault(x => x.Id == id); if (m == null || !File.Exists(m.File)) return null;
            var v = tweak.Controlla(m, chiesti); var r = tweak.Stima(m, v, Cartella());
            if (r == null || r.Count == 0 || r.Values.Max() <= 0) return null;
            string grande = r.OrderByDescending(x => x.Value).First().Key;
            double scarto = tweak.Scarto(m, v); var ora = tweak.Valori(m); var usato = modello;
            if (usato != null && Json.Testo(usato, "id") == id && Json.Testo(usato, "stato") == "pronto" && impegnata > 0 && Json.Num(ora, "anticipo") > 0 == Json.Num(v, "anticipo") > 0)
            {
                // il modello è già caricato: la differenza fra stima e realtà si vede adesso
                var o = tweak.Stima(m, ora, Cartella());
                if (o != null && o.Count > 0) scarto = Math.Max(0, Math.Min(8, impegnata - o.Values.Max()));
            }
            return r.Where(x => x.Value > 0.05).Select(x => (object)new Dictionary<string, object> { { "nome", x.Key }, { "gb", Math.Round(x.Value + (x.Key == grande ? scarto : 0), 2) } }).ToArray();
        }

        string UltimeRighe()
        {
            try
            {
                using (var s = new FileStream(P.LogErr, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    s.Position = Math.Max(0, s.Length - 3000);
                    using (var l = new StreamReader(s, Encoding.UTF8)) return Registro.Pulisci(l.ReadToEnd());
                }
            }
            catch (IOException) { return ""; }
        }
    }
}

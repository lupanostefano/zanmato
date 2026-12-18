// Icona vicino all'orologio e pannello che si apre sopra la barra.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Zanmato")]
[assembly: AssemblyProduct("Zanmato")]
[assembly: AssemblyCompany("Stefano Lupano")]
[assembly: AssemblyCopyright("Copyright (C) 2026 Stefano Lupano. GNU GPL v3")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Zanmato
{
    static class Programma
    {
        public static string Radice = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        [STAThread]
        static void Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                string f = Path.Combine(Radice, "lib", new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(f) ? Assembly.LoadFrom(f) : null;
            };
            Avvia(args);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Avvia(string[] args)
        {
            string profilo = null, elenco = null; bool silenzioso = false, esci = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--silenzioso") silenzioso = true;
                else if (args[i] == "--esci") esci = true;
                else if (args[i] == "--profilo" && i + 1 < args.Length) profilo = args[++i];
                else if (args[i] == "--schede" && i + 1 < args.Length) elenco = args[++i];
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Profilo p;
            Lingua.Scegli("");
            if (elenco != null) { Schede4Setup(elenco); return; }
            try { p = Profilo.Carica(profilo); }
            catch (Exception e) { MessageBox.Show(Lingua.T("Non riesco a partire.") + "\n\n" + e.Message, "Zanmato", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }

            Lingua.Scegli(p.Lingua); Motore.PreparaPercorsi(); Negozio.RiapriDopoAggiornamento(); silenzioso |= Negozio.ApertoDaWindows();

            // una sola copia alla volta: la seconda apre il pannello della prima e si chiude
            string nome = "Local\\Zanmato" + p.Nome;
            bool prima;
            using (var unico = new Mutex(true, nome, out prima))
            using (var segnale = new EventWaitHandle(false, EventResetMode.AutoReset, nome + ".apri"))
            using (var basta = new EventWaitHandle(false, EventResetMode.AutoReset, nome + ".esci"))
            {
                if (esci) { if (!prima) basta.Set(); else Motore.ChiudiMiei(); return; }         // lo chiede il setup prima di aggiornare o togliere il programma
                if (!prima) { segnale.Set(); return; }
                Application.ThreadException += (s, e) => Gestore.Guasto(p, e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => { var x = e.ExceptionObject as Exception; if (x != null) Gestore.Guasto(p, x); };
                var f = new Pannello(p);
                var h = f.Handle;                                  // crea la finestra senza mostrarla
                var attesa = ThreadPool.RegisterWaitForSingleObject(segnale, (s, scaduto) => { try { f.BeginInvoke(new Action(f.Apri)); } catch (InvalidOperationException) { } }, null, -1, false);
                var fine = ThreadPool.RegisterWaitForSingleObject(basta, (s, scaduto) => { try { f.BeginInvoke(new Action(f.SpegniEdEsci)); } catch (InvalidOperationException) { } }, null, -1, true);
                f.Comincia();
                if (!silenzioso) f.Apri();
                Application.Run();
                attesa.Unregister(null); fine.Unregister(null);
                GC.KeepAlive(unico);
            }
        }

        /// Per il setup: che schede ci sono e se il motore CUDA va bene. Un file ini semplice.
        static void Schede4Setup(string file)
        {
            var t = new System.Text.StringBuilder("[pc]\r\n");
            try
            {
                var s = Schede.Leggi(); t.Append("cuda=" + (Nvidia.VaConCuda() ? 1 : 0) + "\r\nquante=" + s.Count + "\r\nintegrata=" + (Schede.SoloIntegrata ? 1 : 0) + "\r\n");
                for (int i = 0; i < s.Count; i++) t.Append("scheda" + i + "=" + s[i].Nome + "\r\ngb" + i + "=" + Math.Round(s[i].Totale) + "\r\n");
            }
            catch (Exception e) { t.Append("errore=" + e.Message.Replace('\n', ' ') + "\r\n"); }
            File.WriteAllText(file, t.ToString(), System.Text.Encoding.Unicode);
        }
    }

    class Pannello : Form
    {
        const int Larghezza = 400, Altezza = 600, Margine = 12;
        static readonly Color Nero = Color.FromArgb(11, 13, 14);
        readonly Profilo p;
        readonly Gestore g; Novita novita; Ascolto ascolto;
        readonly NotifyIcon icona = new NotifyIcon();
        readonly System.Windows.Forms.Timer riposo = new System.Windows.Forms.Timer { Interval = 90000 };
        readonly ToolStripMenuItem voceLeva = new ToolStripMenuItem(Lingua.T("Accendi llama.cpp"));
        static bool caricatore;
        WebView2 web; bool paginaPronta, creo, fissato, esco, alto, dialogo;
        DateTime chiusoAlle = DateTime.MinValue;
        string disegnata = "";

        [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);

        public Pannello(Profilo profilo)
        {
            p = profilo;
            g = new Gestore(p);
            alto = File.Exists(FileAlto);
            Text = "Zanmato";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false; TopMost = true; BackColor = Nero;
            riposo.Tick += (s, e) => { riposo.Stop(); if (!Visible) ButtaPagina(); };

            voceLeva.Click += (s, e) => { if (g.Stato == "acceso" || g.Stato == "avvio") SpegniDalMenu(); else g.Accendi(""); };
            ScriviMenu();
            icona.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Alterna(); };
            icona.Text = "Zanmato";
        }
        void ScriviMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(Lingua.T("Apri Zanmato"), null, (s, e) => Apri());
            menu.Items.Add(voceLeva);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Lingua.T("Esci (llama.cpp resta com'è)"), null, (s, e) => Esci());
            icona.ContextMenuStrip = menu;
        }

        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }   // non compare in Alt+Tab
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int tondo = 2, bordo = 0x2C2B25;
            DwmSetWindowAttribute(Handle, 33, ref tondo, 4);
            DwmSetWindowAttribute(Handle, 34, ref bordo, 4);
        }

        public void Comincia()
        {
            DisegnaIcona(); icona.Visible = true;
            g.Cambiato += () => { try { BeginInvoke(new Action(Aggiorna)); } catch (InvalidOperationException) { } };
            g.Parti();
            novita = new Novita(p, g, () => { try { BeginInvoke(new Action(Aggiorna)); } catch (InvalidOperationException) { } });
            ascolto = new Ascolto(p, g.Log, () => g.Sveglia(), a => { try { BeginInvoke(a); } catch (InvalidOperationException) { } });
            ascolto.Accendi();
            novita.Guardato = () => Visible;
            novita.Avvisa = v => { try { BeginInvoke(new Action(() => { if (!Visible) icona.ShowBalloonTip(8000, "Zanmato", Lingua.T("È pronta la versione " + v + " di Zanmato."), ToolTipIcon.None); })); } catch (InvalidOperationException) { } };
            icona.BalloonTipClicked += (s, e) => Apri();
            string id = novita.Riprendi(); if (id != null) g.Accendi(id);
        }

        void SpegniDalMenu()
        {
            if (g.StaRispondendo() && MessageBox.Show(Lingua.T("Sta ancora rispondendo. Se spegni adesso, la risposta in corso si perde.") + "\n\n" + Lingua.T("Spengo lo stesso?"), "Zanmato", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            g.Spegni();
        }

        // ---------- apertura e chiusura ----------

        void Alterna()
        {
            if (Visible) { Nascondi(); return; }
            // il clic sull'icona toglie prima il fuoco al pannello, che si chiude: non va riaperto subito
            if ((DateTime.Now - chiusoAlle).TotalMilliseconds < 350) return;
            Apri();
        }

        public void Apri()
        {
            riposo.Stop();
            if (!Visible)
            {
                Posiziona();
                g.Visibile = true; g.Sveglia();
                if (web == null) CreaPagina(); else { web.Visible = true; if (paginaPronta) { MandaStato(); MandaLog(true); Manda(new Dictionary<string, object> { { "tipo", "apri" } }); } }
                Show();
            }
            TopMost = true;
            Activate(); SetForegroundWindow(Handle);
            if (web != null && paginaPronta) web.Focus();
        }

        string FileAlto { get { return Path.Combine(p.Dati, "a-tutta-altezza"); } }        // c'è = il pannello si apre alto quanto lo schermo
        void Allunga(bool si)
        {
            alto = si; Posiziona(); MandaStato();
            try { if (si) File.WriteAllText(FileAlto, ""); else File.Delete(FileAlto); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        void Posiziona()
        {
            var area = Screen.PrimaryScreen.WorkingArea;
            if (!Visible) Location = new Point(area.Right - 10, area.Bottom - 10);       // prima sullo schermo giusto, poi la scala è quella sua
            double k = GetDpiForWindow(Handle) / 96.0;
            int l = (int)(Larghezza * k), m = (int)(Margine * k), a = area.Height - 2 * m; if (!alto) a = Math.Min((int)(Altezza * k), a);
            Bounds = new Rectangle(area.Right - l - m, area.Bottom - a - m, l, a);
        }

        void Nascondi()
        {
            if (!Visible) return;
            chiusoAlle = DateTime.Now;
            g.Visibile = false;
            Hide();
            if (web != null)
            {
                Manda(new Dictionary<string, object> { { "tipo", "nascosto" } });
                web.Visible = false;
                if (web.CoreWebView2 != null) try { var t = web.CoreWebView2.TrySuspendAsync(); } catch (Exception) { }
            }
            riposo.Start();                                                 // dopo un po' butto via la pagina: meno RAM
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!fissato && !esco && !dialogo) Nascondi();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !esco) { e.Cancel = true; Nascondi(); return; }
            base.OnFormClosing(e);
        }

        void Esci()
        {
            esco = true; icona.Visible = false; novita.Ferma(); ascolto.Chiudi(); g.Ferma(); ButtaPagina(); icona.Dispose(); Application.Exit();
        }

        /// Prima di un aggiornamento: chiude anche il llama.cpp avviato da qui, altrimenti i suoi file restano bloccati.
        public void SpegniEdEsci()
        {
            if (!g.AvviatoDaQui) { Esci(); return; }
            g.Spegni(); var t = new System.Windows.Forms.Timer { Interval = 300 }; int giri = 0;
            t.Tick += (s, e) => { if (g.Stato == "spento" || ++giri > 150) { t.Stop(); Esci(); } }; t.Start();
        }
        string ScegliCartella(string titolo)
        {
            dialogo = true;
            try { TopMost = false; return Cartelle.Chiedi(Handle, Lingua.T(titolo)); } catch (COMException e) { Gestore.Guasto(p, e); return ""; }
            finally { dialogo = false; TopMost = true; Activate(); }
        }

        // ---------- pagina ----------

        async void CreaPagina()
        {
            if (creo) return;
            creo = true; paginaPronta = false;
            try
            {
                if (!caricatore) { CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(Programma.Radice, "lib")); caricatore = true; }   // ammesso una volta sola per avvio
                // disegno via processore: nessuna memoria video occupata, su nessuna scheda
                string argomenti = "--disable-gpu --in-process-gpu --disable-background-networking --disable-component-update --no-first-run --renderer-process-limit=1 --js-flags=--max-old-space-size=64";
                // Le prove automatiche aprono la porta di controllo con questa variabile, che WebView2 legge già da solo.
                // Alcune versioni (158 su Windows Server 2025) la ignorano quando il programma passa i suoi argomenti: la uniamo noi.
                string extra = Environment.GetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS");
                if (!string.IsNullOrEmpty(extra)) argomenti += " " + extra;
                var ambiente = await CoreWebView2Environment.CreateAsync(null, Path.Combine(p.Dati, "pagina"), new CoreWebView2EnvironmentOptions(argomenti) { IsCustomCrashReportingEnabled = true });
                var w = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Nero };
                Controls.Add(w); web = w;
                await w.EnsureCoreWebView2Async(ambiente);
                var c = w.CoreWebView2; var s = c.Settings;
                s.AreDevToolsEnabled = false; s.IsStatusBarEnabled = false; s.IsZoomControlEnabled = false; s.IsPinchZoomEnabled = false;
                s.AreBrowserAcceleratorKeysEnabled = false; s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = false;
                s.IsReputationCheckingRequired = false; s.IsSwipeNavigationEnabled = false;
                c.SetVirtualHostNameToFolderMapping("pannello.locale", Path.Combine(Programma.Radice, "ui"), CoreWebView2HostResourceAccessKind.DenyCors);
                c.NavigationStarting += (o, e) => { if (!e.Uri.StartsWith("https://pannello.locale/", StringComparison.OrdinalIgnoreCase)) e.Cancel = true; };
                c.NewWindowRequested += (o, e) => { e.Handled = true; };
                c.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; };
                c.ProcessFailed += (o, e) => { BeginInvoke(new Action(() => { ButtaPagina(); if (Visible) CreaPagina(); })); };
                c.WebMessageReceived += (o, e) => { string t; try { t = e.TryGetWebMessageAsString(); } catch (ArgumentException) { return; } Comando(Json.Ogg(Json.Leggi(t))); };
                c.Navigate("https://pannello.locale/index.html?l=" + Lingua.Ora);
            }
            catch (Exception e)
            {
                Gestore.Guasto(p, e);
                ButtaPagina(); Nascondi();
                MessageBox.Show(Lingua.T("Zanmato non riesce a disegnarsi. Serve Microsoft Edge WebView2, di solito già presente in Windows 11.") + "\n\n" + e.Message, "Zanmato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { creo = false; }
        }

        void ButtaPagina()
        {
            paginaPronta = false;
            if (web == null) return;
            var w = web; web = null;
            Controls.Remove(w); w.Dispose();
            GC.Collect();
        }

        void Manda(object o)
        {
            if (web == null || web.CoreWebView2 == null) return;
            try { web.CoreWebView2.PostWebMessageAsJson(Json.Scrivi(o)); } catch (InvalidOperationException) { } catch (COMException) { }
        }
        void MandaStato()
        {
            var s = g.Pacco();
            s["fissato"] = fissato; s["alto"] = alto; s["autostart"] = AvvioConWindows; s["lingua"] = p.Lingua; s["novita"] = novita.Pacco(); s["voce"] = ascolto.Pacco(); s["giro"] = p.Giro;
            Manda(s);
        }
        void MandaLog(bool tutto)
        {
            var v = tutto ? g.Log.Tutte() : g.Log.Nuove();
            if (tutto || v.Count > 0) Manda(new Dictionary<string, object> { { "tipo", "log" }, { "azzera", tutto }, { "voci", v } });
        }

        void Aggiorna()
        {
            if (esco) return;
            DisegnaIcona();
            if (Visible && paginaPronta) { MandaStato(); MandaLog(false); }
        }

        void Comando(Dictionary<string, object> m)
        {
            switch (Json.Testo(m, "cmd"))
            {
                case "pronta": paginaPronta = true; MandaStato(); MandaLog(true); Manda(new Dictionary<string, object> { { "tipo", "apri" } }); if (Visible) web.Focus(); g.Sveglia(); break;
                case "accendi": g.Accendi(Json.Testo(m, "id")); break;
                case "spegni": g.Spegni(); break;
                case "riavvia": g.Riavvia(); break;
                case "carica": g.Carica(Json.Testo(m, "id")); break;
                case "scarica": g.Scarica(); break;
                case "modelloAvvio": g.ModelloAvvio(Json.Testo(m, "id")); break;
                case "prova": g.Prova(Json.Testo(m, "id"), Json.Ogg(Json.Val(m, "valori"))); break;
                case "interrompi": g.Interrompi(); break;
                case "stima":
                    string chi = Json.Testo(m, "id"), chiave = Json.Testo(m, "chiave"); var chiesti = Json.Ogg(Json.Val(m, "valori"));
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        object r = null;
                        try { r = g.Stima(chi, chiesti); } catch (Exception e) { Gestore.Guasto(p, e); }
                        try { BeginInvoke(new Action(() => Manda(new Dictionary<string, object> { { "tipo", "stima" }, { "chiave", chiave }, { "schede", r } }))); } catch (InvalidOperationException) { }
                    });
                    break;
                case "harness": g.CambiaHarness(Json.Testo(m, "k"), Json.Val(m, "v")); MandaStato(); MandaLog(false); break;
                case "harnessQuale": g.ScegliHarness(Json.Testo(m, "k")); MandaStato(); break;
                case "harnessApri": { string d = ScegliCartella("Scegli la cartella del progetto"); if (d != "") g.ApriHarness(d); break; }
                case "harnessProva": g.ProvaHarness(); break;
                case "harnessLink":
                    string dove = Json.Testo(m, "k");
                    Process.Start(dove == "node" ? "https://nodejs.org/" : "https://huggingface.co/models?library=gguf&search=" + Uri.EscapeDataString(dove.Substring(dove.IndexOf(':') + 1) + " mmproj")); break;
                case "harnessFile": if (File.Exists(g.FileHarness)) Process.Start("explorer.exe", "/select,\"" + g.FileHarness + "\""); break;
                case "scegliModelli": { string d = ScegliCartella("Scegli la cartella con i tuoi modelli GGUF"); if (d != "") g.AggiungiCartella(d); break; }
                case "aggiungiModelli": g.AggiungiCartella(Json.Testo(m, "cartella")); break;
                case "togliModello": g.TogliModello(Json.Testo(m, "id")); break;
                case "hfCerca": g.CercaHub(Json.Testo(m, "q"), Json.Testo(m, "repo"), Json.Testo(m, "ordine")); break;
                case "hfFerma": g.Hub.Ferma(); g.Sveglia(); break;
                case "hfScarica": g.DaHub(m); break;
                case "scaricaModello": g.ScaricaModello(Json.Testo(m, "id")); break;
                case "fermaScarico": g.FermaScarico(); break;
                case "motore": { string d = Json.Testo(m, "v"); if (d == "?") d = ScegliCartella("Scegli la cartella con llama-server.exe"); if (d != "") g.CambiaMotore(d); MandaStato(); break; }
                case "porta": g.CambiaPorta(); break;
                case "lingua": p.Ricorda("Lingua", Json.Testo(m, "v")); Lingua.Scegli(p.Lingua); ScriviMenu(); if (web != null) web.CoreWebView2.Navigate("https://pannello.locale/index.html?l=" + Lingua.Ora); break;
                case "giro": { string d = Json.Testo(m, "v"); if (d == "visto" || d == "fatto") p.Ricorda("Giro", d); break; }
                case "cercaNovita": novita.Controlla(); break;
                case "installaNovita": novita.Installa(); break;
                case "apriNovita": novita.Apri(); break;
                case "segnala": Process.Start("https://github.com/lupanostefano/zanmato/issues/new"); break;
                case "aggiorna": p.Ricorda("Aggiorna", Json.Testo(m, "v")); MandaStato(); break;
                case "voce": ascolto.Imposta(Json.Testo(m, "modo"), Json.Testo(m, "scheda")); MandaStato(); break;
                case "voceModello": ascolto.ScegliModello(Json.Testo(m, "file")); MandaStato(); break;
                case "voceScarica": ascolto.Scarica(); MandaStato(); break;
                case "voceFerma": ascolto.FermaScarico(); break;
                case "fissa": fissato = Json.Si(m, "v"); MandaStato(); break;
                case "alto": Allunga(Json.Si(m, "v")); break;
                case "autostart": AvvioConWindows = Json.Si(m, "v"); MandaStato(); break;
                case "copia": var t = Json.Testo(m, "testo"); if (t != "") try { Clipboard.SetDataObject(t, true, 5, 60); } catch (ExternalException) { } break;
                case "chat": Process.Start(p.Indirizzo + "/"); break;
                case "cartella": Process.Start("explorer.exe", "\"" + p.Cartella + "\""); break;
                case "chiudi": Nascondi(); break;
                case "esci": BeginInvoke(new Action(Esci)); break;
            }
        }

        // ---------- apertura con Windows ----------

        const string Corsa = @"Software\Microsoft\Windows\CurrentVersion\Run";
        string NomeAvvio { get { return "Zanmato" + p.Nome; } }
        bool AvvioConWindows
        {
            get
            {
                if (Negozio.Dentro) return Negozio.AvvioAcceso;
                using (var k = Registry.CurrentUser.OpenSubKey(Corsa)) return k != null && k.GetValue(NomeAvvio) != null;
            }
            set
            {
                if (Negozio.Dentro)
                {
                    if (!Negozio.MettiAvvio(value)) { g.Log.Cambia(g.Log.Scrivi("sistema", "corso", "Apertura con Windows"), "errore", "Windows non lo permette.", "Apri Impostazioni di Windows > App > Avvio e accendi Zanmato."); g.Sveglia(); return; }
                }
                else using (var k = Registry.CurrentUser.CreateSubKey(Corsa))
                    if (value) k.SetValue(NomeAvvio, "\"" + Assembly.GetExecutingAssembly().Location + "\" --silenzioso"); else k.DeleteValue(NomeAvvio, false);
                g.Log.Scrivi("sistema", "ok", value ? "Zanmato si aprirà insieme a Windows." : "Zanmato non si aprirà più insieme a Windows.");
                g.Sveglia();
            }
        }

        // ---------- icona ----------

        void DisegnaIcona()
        {
            string stato = g.Stato, m = g.StatoModello;
            string forma = stato == "errore" ? "errore" : stato == "avvio" || stato == "arresto" || m == "carica" || m == "scarica" ? "cambia" : stato == "acceso" ? (m == "pronto" ? "pieno" : "acceso") : "spento";
            string t = stato == "errore" ? "errore" : stato == "avvio" ? "in avvio" : stato == "arresto" ? "in arresto" : stato == "acceso" ? (m == "pronto" ? g.NomeModello : m == "carica" ? "carico " + g.NomeModello : "acceso, nessun modello") : "spento";
            t = "Zanmato: " + Lingua.T(t);
            if (stato == "acceso" && g.RiservataLlama > 1) t += ", " + g.RiservataLlama.ToString("0") + " GB";
            if (t.Length > 63) t = t.Substring(0, 62) + "…";
            if (icona.Text != t) icona.Text = t;
            voceLeva.Text = Lingua.T(stato == "acceso" || stato == "avvio" ? "Spegni llama.cpp" : "Accendi llama.cpp");
            voceLeva.Enabled = stato != "arresto" && stato != "";
            bool chiaro = false;
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) if (k != null) chiaro = Convert.ToInt32(k.GetValue("SystemUsesLightTheme", 0)) == 1;
            if (disegnata == forma + chiaro) return;
            disegnata = forma + chiaro;
            int n = SystemInformation.SmallIconSize.Width;
            using (var b = Simbolo(Math.Max(16, n), forma, chiaro))
            {
                IntPtr h = b.GetHicon();
                var vecchia = icona.Icon;
                using (var i = Icon.FromHandle(h)) icona.Icon = (Icon)i.Clone();
                DestroyIcon(h);
                if (vecchia != null) vecchia.Dispose();
            }
        }

        /// Un anello di tacche, come l'impronta nel pannello. Pieno al centro = modello in memoria.
        public static Bitmap Simbolo(int n, string forma, bool chiaro)
        {
            Color luce = chiaro ? Color.FromArgb(20, 24, 25) : Color.FromArgb(245, 241, 231);
            Color c = forma == "errore" ? Color.FromArgb(240, 112, 90) : forma == "cambia" ? Color.FromArgb(229, 170, 79) : forma == "spento" ? (chiaro ? Color.FromArgb(120, 126, 126) : Color.FromArgb(178, 186, 184)) : luce;
            var b = new Bitmap(n, n);
            using (var d = Graphics.FromImage(b))
            {
                d.SmoothingMode = SmoothingMode.AntiAlias;
                int tacche = n < 24 ? 10 : n < 64 ? 14 : 24;
                float r0 = n * (forma == "spento" ? .34f : .30f), r1 = n * .47f, cx = n / 2f;
                using (var m = new Pen(c, Math.Max(1.5f, n * (n < 64 ? .085f : .045f))))
                    for (int i = 0; i < tacche; i++)
                    {
                        double a = Math.PI * 2 * i / tacche - Math.PI / 2;
                        d.DrawLine(m, cx + (float)Math.Cos(a) * r0, cx + (float)Math.Sin(a) * r0, cx + (float)Math.Cos(a) * r1, cx + (float)Math.Sin(a) * r1);
                    }
                if (forma != "spento" && forma != "acceso") using (var s = new SolidBrush(c)) { float r = n * .16f; d.FillEllipse(s, cx - r, cx - r, 2 * r, 2 * r); }
            }
            return b;
        }
    }
}

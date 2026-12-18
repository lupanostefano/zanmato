// Funzioni da accendere modello per modello: vedere le immagini, usare il browser, cercare sul web...
// OpenCode accende gli strumenti per tutti i modelli insieme. Un piccolo aggancio (agganci\opencode.js) li dà solo a chi li ha accesi qui.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Zanmato
{
    partial class OpenCode
    {
        public const string VersioneBrowser = "0.0.80";                // la versione provata: un aggiornamento non può cambiare le cose da solo
        internal static readonly string[] SoloBrowser = { "browser_navigate", "browser_navigate_back", "browser_snapshot", "browser_click", "browser_type", "browser_fill_form",
            "browser_select_option", "browser_press_key", "browser_wait_for", "browser_tabs", "browser_handle_dialog", "browser_take_screenshot", "browser_console_messages" };

        string CartellaAggancio { get { return Path.Combine(cartella, @"plugins\zanmato"); } }
        string FileFunzioni { get { return Path.Combine(CartellaAggancio, "funzioni.json"); } }
        static string Aggancio { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"agganci\opencode.js"); } }

        Dictionary<string, object> funzioni;                           // quello che c'è in funzioni.json, valido come doc
        string testoFunzioni;
        void ApriFunzioni()
        {
            testoFunzioni = File.Exists(FileFunzioni) ? Testo(FileFunzioni) : null;
            funzioni = testoFunzioni == null ? new Dictionary<string, object>() : Json.Leggi(testoFunzioni) as Dictionary<string, object>;
            if (funzioni == null) throw new InvalidDataException("riga 1 di funzioni.json");
        }
        Dictionary<string, object> Ramo(string nome)
        {
            var r = Json.Val(funzioni, nome) as Dictionary<string, object>;
            if (r == null) funzioni[nome] = r = new Dictionary<string, object>();
            return r;
        }
        static string Chiave(Scritto x) { return x.Via[1] + "/" + x.Via[3]; }
        object Scelta(Scritto x, string funzione) { return Json.Val(Json.Val(Json.Val(funzioni, "modelli"), Chiave(x)), funzione); }
        void Scegli(Scritto x, string funzione, object v)
        {
            var modelli = Ramo("modelli"); var suo = Json.Val(modelli, Chiave(x)) as Dictionary<string, object>;
            if (suo == null) modelli[Chiave(x)] = suo = new Dictionary<string, object>();
            if (v == null) suo.Remove(funzione); else suo[funzione] = v;
            if (suo.Count == 0) modelli.Remove(Chiave(x));
            funzioni["indirizzo"] = "http://127.0.0.1:" + porta;
        }

        // ---------- strumenti che arrivano da un server MCP ----------

        /// Uno strumento uguale già messo dall'utente: si usa il suo, con le sue impostazioni.
        string GiaSuo(string funzione)
        {
            var mcp = doc.Radice["mcp"]; if (mcp == null) return "";
            string segno = funzione == "browser" ? "playwright" : "context7";
            foreach (var s in Strumenti().Where(s => s.Acceso))
            {
                var n = s.Nativo ? mcp.Vai("servers", s.Nome) : mcp[s.Nome];
                if (n.T("url").Contains(segno) || n["command"] != null && n["command"].Voci.Any(v => v.Testo.Contains(segno))) return s.Nome;
            }
            return "";
        }
        bool DaServer(Scritto x, string funzione) { object v = Scelta(x, funzione); bool suo = GiaSuo(funzione) != ""; return v is bool ? (bool)v && (suo || Json.Val(Json.Val(Json.Val(funzioni, "server"), funzione), "mio") != null) : suo; }
        void MettiServer(string funzione)
        {
            string suo = GiaSuo(funzione); var server = Ramo("server");
            if (suo != "") server[funzione] = new Dictionary<string, object> { { "nome", suo } };
            else if (funzione == "browser") server[funzione] = new Dictionary<string, object> { { "nome", "web" }, { "solo", SoloBrowser },
                { "mio", new Dictionary<string, object> { { "type", "local" }, { "command", new[] { NodoFisso(), FileBrowser("cli.js"), "--browser", BrowserDelPc(), "--isolated" } } } } };
            else server[funzione] = new Dictionary<string, object> { { "nome", "manuali" }, { "mio", new Dictionary<string, object> { { "type", "remote" }, { "url", "https://mcp.context7.com/mcp" }, { "oauth", false } } } };
        }
        internal static string BrowserDelPc()
        {
            // Edge c'è in ogni Windows: così non si scarica un altro browser
            var dove = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles };
            return dove.Any(d => File.Exists(Casa(d, @"Microsoft\Edge\Application\msedge.exe"))) ? "msedge" : "chrome";
        }
        /// node.exe, quello di Zanmato o quello del PC. Vuoto se manca.
        public static string Nodo()
        {
            var dove = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Concat(new[] { Casa(Environment.SpecialFolder.ProgramFiles, "nodejs") });
            foreach (var d in dove) try { string f = Path.Combine(d.Trim().Trim('"'), "node.exe"); if (d.Trim() != "" && File.Exists(f) && File.Exists(Npm(f))) return f; } catch (ArgumentException) { }
            return "";
        }
        public static string Npm(string nodo) { return Path.Combine(Path.GetDirectoryName(nodo), @"node_modules\npm\bin\npm-cli.js"); }
        /// Il componente del browser sta fra i dati di Zanmato: parte senza internet e senza cercare Node.js nel PC.
        static string cartellaBrowser = "";
        public static string CartellaBrowser { get { return cartellaBrowser; } }
        /// Il node.exe da scrivere in OpenCode. La cartella di un programma dello Store cambia nome a ogni versione: lì se ne usa una copia accanto al componente.
        public static string NodoFisso() { string n = Nodo(); return Negozio.Dentro && n.StartsWith(Profilo.Radice + "\\", StringComparison.OrdinalIgnoreCase) ? Path.Combine(cartellaBrowser, "node.exe") : n; }
        internal static string FileBrowser(string f) { return Path.Combine(cartellaBrowser, @"node_modules\@playwright\mcp\" + f); }
        public static bool BrowserPronto() { string f = FileBrowser("package.json"), n = NodoFisso(); return (n == "" || File.Exists(n)) && File.Exists(f) && File.Exists(FileBrowser("cli.js")) && File.ReadAllText(f).Contains("\"version\": \"" + VersioneBrowser + "\""); }

        // ---------- immagini ----------

        internal static Modello ChiVede(IEnumerable<Modello> modelli) { return modelli.Where(m => m.Vista && m.Errore == "").OrderBy(m => m.Gb).FirstOrDefault(); }
        string[] Entrate(Scritto x) { return x.N["capabilities"] != null ? x.Sotto("capabilities", "input") : x.N["modalities"] != null ? x.Sotto("modalities", "input") : x.Sotto(x.Via[0] == "providers" ? "capabilities" : "modalities", "input"); }
        bool RiceveImmagini(Scritto x) { var n = doc.Radice.Vai(Entrate(x)); return n != null && n.Voci.Any(v => v.Testo == "image"); }
        void Immagini(Scritto x, bool si)
        {
            var n = doc.Radice.Vai(Entrate(x)); var ora = n == null ? new List<string> { "text" } : n.Voci.Select(v => v.Testo).ToList();
            ora.RemoveAll(v => v == "image"); if (si) ora.Insert(Math.Min(1, ora.Count), "image");
            var via = Entrate(x); doc.Metti(ora.Cast<object>().ToArray(), via);
            var uscite = via.Take(via.Length - 1).Concat(new[] { "output" }).ToArray();
            if (n == null && doc.Radice.Vai(uscite) == null) doc.Metti(new object[] { "text" }, uscite);
        }

        // ---------- ragionamento ----------

        /// Dove OpenCode mette i valori che passano a llama.cpp così come sono.
        static string[] Corpo(Scritto x, params string[] resto) { return x.Sotto(new[] { x.Via[0] == "providers" ? "body" : "options", "chat_template_kwargs" }.Concat(resto).ToArray()); }
        static string Riga(Modello m, string nome) { string t; return m.Proprie.TryGetValue(nome, out t) || m.Comuni.TryGetValue(nome, out t) ? t : ""; }
        internal static bool RagionaDiSuo(Modello m) { return !(Regex.IsMatch(Riga(m, "chat-template-kwargs"), @"enable_thinking""\s*:\s*false") || Riga(m, "reasoning") == "off" || Riga(m, "reasoning-budget") == "0"); }
        static string Spento(string leva) { return leva == "enable_thinking" ? "" : "none"; }
        bool Ragiona(Scritto x, Modello m, string leva)
        {
            var n = doc.Radice.Vai(Corpo(x, leva)); if (n == null) return RagionaDiSuo(m);
            return leva == "enable_thinking" ? n.Testo != "false" : n.Testo != "none" && n.Testo != "0" && n.Testo != "0.0";
        }
        void Ragiona(Scritto x, Modello m, string leva, bool si)
        {
            if (!si) { doc.Metti(leva == "enable_thinking" ? (object)false : "none", Corpo(x, leva)); return; }
            if (!RagionaDiSuo(m)) { doc.Metti(leva == "enable_thinking" ? (object)true : "high", Corpo(x, leva)); return; }
            // basta togliere la riga, e le parentesi rimaste vuote
            for (var via = Corpo(x, leva); via.Length > 4 && doc.Radice.Vai(via) != null; via = via.Take(via.Length - 1).ToArray())
                if (via.Length == Corpo(x, leva).Length || doc.Radice.Vai(via).Membri.Count == 0) doc.Togli(false, via); else break;
        }

        // ---------- voci della pagina ----------

        // spiegazioni uguali per tutti gli harness
        internal const string SpiegaImmagini = "<b>Puoi allegare una foto o una schermata.</b><br>I modelli che ci vedono hanno un adattatore, il file <b>mmproj</b>. Agli altri le immagini le descrive a parole un modello che ci vede: funziona, ma è più lento e qualche dettaglio si perde.<br>Vale per foto, disegni e schermate. Più immagini insieme vengono confrontate fra loro. Le descrizioni possono contenere errori.",
            SpiegaVideo = "<b>Gli indichi un file video e racconta cosa succede, in ordine e con i secondi.</b> Non sente l’audio.<br>",
            SpiegaVideo2 = "Usa clip brevi: ogni secondo occupa circa 230 token, di più se il video è grande. A llama.cpp serve ffmpeg, gratuito: se manca, te lo dice il modello in chat.",
            SpiegaBrowser = "<b>Apre siti, clicca, compila e guarda le pagine</b>, anche quelle che stai costruendo.<br>",
            SpiegaBrowser2 = "Apre una finestra di Edge separata, senza i tuoi accessi. Il componente è Playwright MCP di Microsoft, gratuito.",
            SpiegaBrowser3 = "<br><b>Attenzione:</b> quello che c'è scritto in una pagina entra nella chat e può influenzare il modello.",
            SpiegaManuali = "<b>Per chi programma:</b> consulta la documentazione di oggi invece di andare a memoria. Un modello locale conosce solo quello che c'era quando è stato addestrato.<br>Usa Context7, gratuito: riceve il nome della libreria e la domanda.",
            SpiegaRagiona = "<b>Pensa per conto suo, poi risponde.</b><br><b>Acceso:</b> meglio sui problemi difficili, ma aspetti di più. <b>Spento:</b> risponde subito, adatto alle cose semplici.",
            SpiegaAiutanti = "<b>Apre una seconda chat per un compito a parte</b>, così la principale resta leggera.<br>Con llama.cpp che risponde a uno alla volta, i compiti si mettono in fila: spegnerlo rende un modello piccolo più diretto.";

        internal static Dictionary<string, object> Ferma(Dictionary<string, object> voce, string tasto, string azione) { voce["ferma"] = true; voce["tasto"] = tasto; voce["azione"] = azione; return voce; }

        /// Un modello e quello che sa fare dentro OpenCode.
        object[] Squadra()
        {
            var r = new List<object>(); bool node = Nodo() != ""; var occhi = ChiVede(modelli);
            foreach (var x in DiQui())
            {
                var m = modelli.FirstOrDefault(z => z.Id == x.Id); if (m == null) continue;
                string k = Chiave(x) + ":"; var voci = new List<object>(); Dictionary<string, object> v;

                string presta = Scelta(x, "occhi") as string; var adattatore = m.Vista ? "" : Gguf.Adattatore(m.File);
                string spiega = SpiegaImmagini;
                if (m.Vista) v = Voce("immagini:" + k, "leva", "Vedere le immagini", "Ci vede da solo", RiceveImmagini(x), spiega);
                else if (adattatore != "") { v = Voce("immagini:" + k, "leva", "Vedere le immagini", "L'adattatore è già sul disco", false, spiega); v["adattatore"] = Path.GetFileName(adattatore); }
                else if (occhi != null) v = Voce("immagini:" + k, "leva", "Vedere le immagini", "Gliele descrive " + occhi.Nome, presta != null, spiega + "<br>Per ogni immagine nuova llama.cpp cambia modello due volte.");
                else v = Ferma(Voce("immagini:" + k, "leva", "Vedere le immagini", "Serve un modello con il file mmproj", false, spiega), "Cercalo", "mmproj:" + m.Id);
                voci.Add(v);

                var guarda = m.Vista ? m : occhi;
                v = Voce("video:" + k, "leva", "Guardare i video", "Circa 100 token in ogni chat", Scelta(x, "video") != null, SpiegaVideo + (m.Vista ? "" : "Lo guarda " + (occhi == null ? "un modello che ci vede" : Innocuo(occhi.Nome)) + " al posto suo.<br>") +
                    SpiegaVideo2);
                if (guarda == null) { v["ferma"] = true; v["sotto"] = "Serve un modello che vede le immagini"; } else if (Motore.SenzaVideo) { v["ferma"] = true; v["sotto"] = "Serve ffmpeg: si aggiunge dal setup di Zanmato"; } else if (!m.Vista) v["sotto"] = "Li guarda " + occhi.Nome;
                voci.Add(v);

                string suo = GiaSuo("browser");
                v = Voce("browser:" + k, "leva", "Usare il browser", "Circa 2.400 token in ogni chat", DaServer(x, "browser"), SpiegaBrowser +
                    (suo != "" ? "Usa il tuo strumento «" + Innocuo(suo) + "», con le tue impostazioni." : SpiegaBrowser2) +
                    SpiegaBrowser3);
                if (suo == "" && !node) Ferma(v, "Scarica Node.js", "node"); else if (suo != "") v["sotto"] = "Con il tuo strumento «" + suo + "»";
                voci.Add(v);

                List<Regola> ecc; var g = Generale("websearch", out ecc); bool vietata = Effetto(g, "websearch") == "deny" || doc.Radice.B("websearch") == false;
                v = Voce("ricerca:" + k, "leva", "Cercare sul web", vietata ? "Bloccato da «Cerca sul web», più sotto" : "Circa 300 token in ogni chat", !vietata && !(Scelta(x, "ricerca") is bool), "<b>Cerca notizie e legge le pagine trovate.</b> È già dentro OpenCode: la prima volta ti chiede quale motore usare.<br>Le parole cercate escono dal tuo PC.");
                if (vietata) v["ferma"] = true;
                voci.Add(v);

                suo = GiaSuo("manuali");
                voci.Add(Voce("manuali:" + k, "leva", "Leggere manuali aggiornati", suo != "" ? "Con il tuo strumento «" + suo + "»" : "Circa 1.300 token in ogni chat", DaServer(x, "manuali"), SpiegaManuali));

                string leva = Gguf.Ragiona(m.File);
                if (leva != "") voci.Add(Voce("ragiona:" + k, "leva", "Ragionare prima di rispondere", "", Ragiona(x, m, leva), SpiegaRagiona));
                voci.Add(Voce("aiutanti:" + k, "leva", "Affidare compiti ad aiutanti", "Circa 600 token in ogni chat", !(Scelta(x, "aiutanti") is bool), SpiegaAiutanti));

                r.Add(new Dictionary<string, object> { { "k", Chiave(x) }, { "nome", x.Nome }, { "id", x.Id }, { "voci", voci.ToArray() } });
            }
            return r.ToArray();
        }

        // ---------- modifiche ----------

        internal static readonly string[][] Nomi = { new[] { "immagini", "vedere le immagini" }, new[] { "video", "guardare i video" }, new[] { "browser", "usare il browser" }, new[] { "ricerca", "cercare sul web" }, new[] { "manuali", "leggere manuali aggiornati" }, new[] { "ragiona", "ragionare" }, new[] { "aiutanti", "affidare compiti" } };

        string Funzione(string cosa, string chi, bool si)
        {
            var x = DiQui().FirstOrDefault(y => Chiave(y) + ":" == chi); if (x == null) return "";
            var m = modelli.FirstOrDefault(z => z.Id == x.Id); if (m == null) return "";
            switch (cosa)
            {
                case "immagini":
                    if (m.Vista) { Immagini(x, si); Scegli(x, "occhi", null); }
                    else { var o = ChiVede(modelli); Scegli(x, "occhi", si && o != null ? o.Id : null); }
                    break;
                case "video": var g = m.Vista ? m : ChiVede(modelli); Scegli(x, "video", si && g != null ? g.Id : null); break;
                case "browser":
                case "manuali":
                    // se lo strumento era già dell'utente, finora l'avevano tutti: gli altri modelli lo tengono
                    Scegli(x, cosa, si); MettiServer(cosa); break;
                case "ricerca":
                case "aiutanti": Scegli(x, cosa, si ? null : (object)false); break;
                case "ragiona": string leva = Gguf.Ragiona(m.File); if (leva != "") Ragiona(x, m, leva, si); break;
            }
            return x.Nome + ": " + Nomi.First(n => n[0] == cosa)[1] + (si ? " acceso" : " spento");
        }

        /// Le scelte di un modello, uguali per tutti gli altri.
        string Copia(string chi)
        {
            Func<Scritto, List<KeyValuePair<string, bool>>> stato = x => Json.Lista(Json.Val(Squadra().First(s => Json.Testo(s, "k") == Chiave(x)), "voci"))
                .Where(v => !Json.Si(v, "ferma") && Json.Val(v, "adattatore") == null).Select(v => new KeyValuePair<string, bool>(Json.Testo(v, "k").Split(':')[0], Json.Si(v, "valore"))).ToList();
            var da = DiQui().FirstOrDefault(y => Chiave(y) == chi); if (da == null || !modelli.Any(m => m.Id == da.Id)) return "";
            var voluto = stato(da); var altri = DiQui().Where(y => Chiave(y) != chi && modelli.Any(m => m.Id == y.Id)).Select(Chiave).ToList();
            foreach (var a in altri)
                foreach (var v in voluto)
                {
                    var suo = stato(DiQui().First(y => Chiave(y) == a));
                    if (suo.Any(s => s.Key == v.Key && s.Value != v.Value)) Funzione(v.Key, a + ":", v.Value);
                }
            return "funzioni di " + da.Nome + " date a tutti i modelli";
        }
    }
}

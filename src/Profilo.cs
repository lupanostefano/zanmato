// Dove si trova llama.cpp, quali modelli sono configurati, cosa ricorda il pannello.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Zanmato
{
    static class Json
    {
        static JavaScriptSerializer Nuovo() { return new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024, RecursionLimit = 64 }; }
        public static string Scrivi(object o) { return Nuovo().Serialize(o); }
        public static object Leggi(string s) { try { return Nuovo().DeserializeObject(s); } catch { return null; } }
        public static Dictionary<string, object> Ogg(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        public static object[] Lista(object o) { return o as object[] ?? new object[0]; }
        public static object Val(object o, string k) { object v; var d = o as Dictionary<string, object>; return d != null && d.TryGetValue(k, out v) ? v : null; }
        public static string Testo(object o, string k) { var v = Val(o, k); return v == null ? "" : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture); }
        public static double Num(object o, string k)
        {
            var v = Val(o, k);
            try { return v == null || v is string || v is bool ? 0 : Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture); } catch { return 0; }
        }
        public static bool Si(object o, string k) { var v = Val(o, k); return v is bool && (bool)v; }
    }

    /// Dove stanno le cose su questo PC. Le scelte dell'utente sono in impostazioni.json; un file passato con --profilo le sostituisce (serve per le prove).
    class Profilo
    {
        public string Nome = "", Lingua = "";                  // Lingua: it, en, vuota = quella di Windows
        public int Porta;                                      // 0 = la prima libera, scelta una volta sola
        public string Motore = "";                             // cuda, vulkan, una cartella con llama-server.exe, vuoto = il più adatto
        public string Modelli, CartellaGguf, LogOut, LogErr, Pausa, Dati, Cartella, Catalogo;
        public string Attivita = "", Script = "";              // per chi avvia già llama.cpp con un'attività pianificata o uno script suo
        public string Schede = "";                             // pezzi di nome nell'ordine di quello script; vuoto = tutte le schede
        public string Aggiorna = "";                           // vuoto = avvisa, solo = si aggiorna da solo, mai = controlla solo se richiesto
        public string OpenCode = "";                           // cartella della configurazione di OpenCode; vuota = quella dell'utente
        public string Harness = "";                            // harness mostrato nella scheda: opencode, claude, codex, copilot, pi; vuoto = il primo trovato
        public int Ponte = 0;                                    // porta del ponte per gli altri harness; 0 = la prima libera, scelta una volta sola
        public string HarnessCasa = "";                        // per le prove: cartella con i programmi (bin) e le loro configurazioni, al posto di quelle dell'utente
        public string VoceModo = "";                           // vuoto = spenta, tasto = Ctrl destro tenuto premuto, sempre = microfono aperto per tutti i comandi
        public string VoceModello = "", VoceScheda = "";       // file del modello voce; CUDA0, Vulkan1... o cpu, vuoto = la scheda più libera

        public string Giro = "";                               // giro guidato: vuoto = mai visto, visto = aspetta il primo modello, fatto = non torna da solo

        public static readonly string Radice = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
        public string Indirizzo { get { return "http://127.0.0.1:" + Porta; } }
        string FileScelte { get { return Path.Combine(Dati, "impostazioni.json"); } }
        Dictionary<string, object> scelte = new Dictionary<string, object>();

        public static Profilo Carica(string file)
        {
            var p = new Profilo();
            if (file != null)
            {
                var d = Json.Leggi(File.ReadAllText(file));
                if (d == null) throw new InvalidDataException("Il profilo " + file + " non si legge.");
                p.Prendi(d);
            }
            if (p.Dati == null)
            {
                // versione senza installazione: i dati restano accanto al programma. Dallo Store: nella cartella del pacchetto
                string vicini = Path.Combine(Radice, "dati"), utente = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Zanmato");
                p.Dati = Negozio.Dentro ? Path.Combine(Negozio.Dati, p.Nome) : (Directory.Exists(vicini) ? vicini : utente) + (p.Nome == "" ? "" : "-" + p.Nome);
            }
            Directory.CreateDirectory(p.Dati);
            if (File.Exists(p.FileScelte))
            {
                p.scelte = Json.Ogg(Json.Leggi(File.ReadAllText(p.FileScelte)));
                if (file == null) p.Prendi(p.scelte); else { var q = Json.Leggi(File.ReadAllText(file)); p.Prendi(p.scelte); p.Prendi(q); }
            }
            if (p.Modelli == null) p.Modelli = Path.Combine(p.Dati, "models.ini");
            if (p.LogOut == null) p.LogOut = Path.Combine(p.Dati, "server.out.log");
            if (p.LogErr == null) p.LogErr = Path.Combine(p.Dati, "server.err.log");
            if (p.Pausa == null) p.Pausa = Path.Combine(p.Dati, "spento.flag");
            if (p.Cartella == null) p.Cartella = p.Dati;
            if (p.CartellaGguf == null) p.CartellaGguf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"Zanmato\modelli");
            if (p.Catalogo == null) p.Catalogo = Path.Combine(Radice, @"ui\catalogo.json");
            if (p.Porta == 0) { p.Porta = Rete.Libera(8080); p.Ricorda("Porta", p.Porta); }
            return p;
        }
        void Prendi(object d)
        {
            foreach (var c in typeof(Profilo).GetFields())
            {
                var v = c.IsStatic ? null : Json.Val(d, c.Name);
                if (v != null) c.SetValue(this, c.FieldType == typeof(int) ? (object)Convert.ToInt32(v) : Convert.ToString(v));
            }
        }
        /// Salva una scelta dell'utente, senza toccare le altre.
        public void Ricorda(string campo, object v)
        {
            typeof(Profilo).GetField(campo).SetValue(this, v);
            lock (scelte) { scelte[campo] = v; File.WriteAllText(FileScelte, Json.Scrivi(scelte)); }
        }
    }

    class Modello
    {
        public string Id, Nome, File = "", Errore = "";
        public double Gb;
        public long Contesto;
        public bool Vista, Avvio;
        public Dictionary<string, string> Proprie, Comuni;       // righe della sua sezione e di quella comune [*]
    }

    /// Lettura di models.ini e le sole modifiche permesse: modello all'accensione e valori della scheda Tweak.
    static class Configurazione
    {
        public static List<Modello> Leggi(string file)
        {
            var r = new List<Modello>();
            if (!System.IO.File.Exists(file)) return r;
            var sezioni = new List<KeyValuePair<string, Dictionary<string, string>>>();
            Dictionary<string, string> ora = null, comuni = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var grezza in System.IO.File.ReadAllLines(file))
            {
                string riga = grezza.Trim();
                if (riga == "" || riga[0] == ';' || riga[0] == '#') continue;
                if (riga[0] == '[' && riga.EndsWith("]"))
                {
                    string nome = riga.Substring(1, riga.Length - 2).Trim();
                    if (nome == "*") { ora = comuni; continue; }
                    ora = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    sezioni.Add(new KeyValuePair<string, Dictionary<string, string>>(nome, ora));
                    continue;
                }
                int u = riga.IndexOf('=');
                if (u > 0 && ora != null) ora[riga.Substring(0, u).Trim()] = riga.Substring(u + 1).Trim();
            }
            foreach (var s in sezioni)
            {
                Func<string[], string> v = nomi =>
                {
                    foreach (var n in nomi) { string t; if (s.Value.TryGetValue(n, out t) || comuni.TryGetValue(n, out t)) return t; }
                    return "";
                };
                var m = new Modello { Id = s.Key, Nome = Bello(s.Key), File = v(new[] { "model", "m" }), Proprie = s.Value, Comuni = comuni };
                long c; if (long.TryParse(v(new[] { "c", "ctx-size" }), out c)) m.Contesto = c;
                m.Avvio = Vero(v(new[] { "load-on-startup" }));
                string occhi = v(new[] { "mmproj" });
                m.Vista = occhi != "";
                foreach (var f in new[] { m.File, occhi, v(new[] { "model-draft", "md" }) })
                {
                    if (f == "") continue;
                    var i = new FileInfo(f);
                    if (i.Exists) m.Gb += i.Length / Memoria.GB; else m.Errore = "Manca il file " + i.Name;
                }
                r.Add(m);
            }
            return r;
        }

        static bool Vero(string t) { t = t.ToLowerInvariant(); return t == "true" || t == "1" || t == "on" || t == "yes"; }

        public static string Bello(string id)
        {
            var parti = id.Split('-');
            for (int i = 0; i < parti.Length; i++)
            {
                string p = parti[i];
                if (p == "") continue;
                parti[i] = Regex.IsMatch(p, @"^\d+(\.\d+)?b$") || p == "mtp" ? p.ToUpperInvariant() : char.ToUpperInvariant(p[0]) + p.Substring(1);
            }
            return string.Join(" ", parti);
        }

        /// Il file diviso in righe, ognuna con la sua fine originale. Se non è UTF-8 si ferma, senza toccare nulla.
        public static List<string> Righe(string file, out Encoding codifica)
        {
            byte[] b = System.IO.File.ReadAllBytes(file);
            bool bom = b.Length > 2 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF;
            codifica = new UTF8Encoding(bom, true);
            return new List<string>(codifica.GetString(b, bom ? 3 : 0, b.Length - (bom ? 3 : 0)).Split('\n'));
        }
        static readonly Dictionary<string, string> scritti = new Dictionary<string, string>();   // come ho lasciato ogni file
        /// Salva una copia, poi scrive. Durante le prove una copia sola: ne serve un'altra solo se il file è cambiato da fuori.
        public static string Scrivi(string file, List<string> righe, Encoding codifica, bool sempre, string atteso = null)
        {
            string copia = "", vecchio = System.IO.File.ReadAllText(file), testo = string.Join("\n", righe.ToArray()), mio;
            if (atteso != null && atteso != vecchio) throw new InvalidDataException("il file è stato cambiato anche da un altro programma");
            if (vecchio == testo) return "";
            if (sempre || !scritti.TryGetValue(file, out mio) || vecchio != mio)
            {
                copia = file + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-zanmato";
                if (System.IO.File.Exists(copia)) copia += "-" + Guid.NewGuid().ToString("N");
                System.IO.File.Copy(file, copia, false);
            }
            // un collegamento verso un altro file si riscrive sul posto, altrimenti si spezza
            if ((System.IO.File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) { System.IO.File.WriteAllText(file, testo, codifica); scritti[file] = testo; return copia; }
            string nuovo = file + "." + Guid.NewGuid().ToString("N");
            System.IO.File.WriteAllText(nuovo, testo, codifica);
            try
            {
                if (System.IO.File.ReadAllText(file) != vecchio) throw new InvalidDataException("il file è stato cambiato anche da un altro programma");
                System.IO.File.Replace(nuovo, file, null);
            }
            finally { if (System.IO.File.Exists(nuovo)) System.IO.File.Delete(nuovo); }
            scritti[file] = testo;
            return copia;
        }
        static string Titolo(string riga) { string t = riga.Trim(); return t.StartsWith("[") && t.EndsWith("]") ? t.Substring(1, t.Length - 2).Trim() : null; }

        /// Cambia alcune righe di un modello. Valore null: la riga si toglie. Commenti, ordine e altri modelli restano come sono.
        public static string Cambia(string file, string id, Dictionary<string, string> valori)
        {
            Encoding codifica; var righe = Righe(file, out codifica);
            int da = righe.FindIndex(x => Titolo(x) == id);
            if (da < 0) throw new InvalidOperationException("Modello non presente nella configurazione.");
            int a = righe.FindIndex(da + 1, x => Titolo(x) != null); if (a < 0) a = righe.Count;
            foreach (var v in valori)
            {
                bool scritta = false; int ultima = da;
                for (int i = da + 1; i < a; i++)
                {
                    string t = righe[i].Trim();
                    if (t == "" || t[0] == ';' || t[0] == '#') continue;
                    int u = t.IndexOf('='); if (u < 1) continue;
                    string nome = t.Substring(0, u).Trim();
                    if (Array.IndexOf(Tweak.NomiDi(v.Key), nome.ToLowerInvariant()) < 0) { ultima = i; continue; }
                    if (v.Value == null) { righe.RemoveAt(i); a--; i--; continue; }
                    if (t.Substring(u + 1).Trim() != v.Value) righe[i] = nome + " = " + v.Value + (righe[i].EndsWith("\r") ? "\r" : "");
                    scritta = true; ultima = i;
                }
                if (scritta || v.Value == null) continue;
                if (ultima == righe.Count - 1) righe.Add("");         // il file finiva senza andare a capo
                righe.Insert(ultima + 1, v.Key + " = " + v.Value + (righe[ultima].EndsWith("\r") ? "\r" : "")); a++;
            }
            return Scrivi(file, righe, codifica, false);
        }

        /// Aggiunge modelli in fondo al file. Quelli già presenti (stesso file) si saltano.
        public static string Aggiungi(string file, List<KeyValuePair<string, Dictionary<string, string>>> nuovi)
        {
            if (!System.IO.File.Exists(file)) Modelli.CreaFile(file);
            Encoding codifica; var righe = Righe(file, out codifica); string fine = righe.Exists(x => x.EndsWith("\r")) ? "\r" : "";
            while (righe.Count > 0 && righe[righe.Count - 1].Trim() == "") righe.RemoveAt(righe.Count - 1);
            if (righe.Count > 0 && fine != "" && !righe[righe.Count - 1].EndsWith("\r")) righe[righe.Count - 1] += fine;
            foreach (var m in nuovi)
            {
                righe.Add(fine); righe.Add("[" + m.Key + "]" + fine);
                foreach (var v in m.Value) righe.Add(v.Key + " = " + v.Value + fine);
            }
            righe.Add("");
            return Scrivi(file, righe, codifica, false);
        }
        /// Toglie un modello dall'elenco. Il suo file resta sul disco.
        public static string Togli(string file, string id)
        {
            Encoding codifica; var righe = Righe(file, out codifica);
            int da = righe.FindIndex(x => Titolo(x) == id); if (da < 0) return "";
            int a = righe.FindIndex(da + 1, x => Titolo(x) != null); if (a < 0) a = righe.Count;
            righe.RemoveRange(da, a - da); if (righe.Count == 0 || righe[righe.Count - 1] != "") righe.Add("");
            return Scrivi(file, righe, codifica, true);
        }

        /// Cambia solo le righe load-on-startup. Restituisce il percorso della copia salvata prima.
        public static string ScegliAvvio(string file, string id)
        {
            Encoding codifica; var righe = Righe(file, out codifica);
            string sezione = null; int intesta = -1; bool scritta = false, trovata = id == "";
            Action<int> chiudi = fine =>
            {
                // sezione scelta senza la riga: la aggiungo subito sotto il titolo
                if (sezione != null && sezione == id && !scritta) righe.Insert(intesta + 1, "load-on-startup = true" + (righe[intesta].EndsWith("\r") ? "\r" : ""));
            };
            for (int i = 0; i < righe.Count; i++)
            {
                string titolo = Titolo(righe[i]);
                if (titolo != null)
                {
                    int prima = righe.Count; chiudi(i); i += righe.Count - prima;
                    sezione = titolo; intesta = i; scritta = false;
                    if (sezione == id) trovata = true;
                }
                else if (sezione != null && Regex.IsMatch(righe[i].Trim(), @"^load-on-startup\s*="))
                {
                    righe[i] = "load-on-startup = " + (sezione != "*" && sezione == id ? "true" : "false") + (righe[i].EndsWith("\r") ? "\r" : "");
                    scritta = true;
                }
            }
            chiudi(righe.Count);
            if (!trovata) throw new InvalidOperationException("Modello non presente nella configurazione.");
            return Scrivi(file, righe, codifica, true);
        }
    }

    /// Cose che il pannello ricorda tra un'apertura e l'altra: per ora, quanta memoria ha occupato davvero ogni modello.
    class Ricordi
    {
        readonly string file;
        readonly Dictionary<string, object> misure;
        public Ricordi(string cartella)
        {
            file = Path.Combine(cartella, "misure.json");
            misure = System.IO.File.Exists(file) ? Json.Ogg(Json.Leggi(System.IO.File.ReadAllText(file))) : new Dictionary<string, object>();
        }
        public double Occupa(string id) { return Json.Num(misure, id); }
        public void Dimentica(string id) { if (misure.Remove(id)) try { System.IO.File.WriteAllText(file, Json.Scrivi(misure)); } catch (IOException) { } }
        public void Segna(string id, double gb)
        {
            double prima = Occupa(id);
            if (Math.Abs(prima - gb) < 0.5) return;
            misure[id] = Math.Round(gb, 1);
            try { System.IO.File.WriteAllText(file, Json.Scrivi(misure)); } catch (IOException) { }
        }
    }
}

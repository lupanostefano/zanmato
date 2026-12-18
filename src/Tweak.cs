// Scheda Tweak: i valori che cambiano davvero velocità e memoria, le prove fatte, la stima della memoria.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Zanmato
{
    /// Le due cose che servono dall'intestazione di un modello: contesto massimo e numero di strati.
    static class Gguf
    {
        public class Dati { public long Contesto; public int Strati; }
        static readonly Dictionary<string, Dati> letti = new Dictionary<string, Dati>();
        public static Dati Leggi(string file)
        {
            lock (letti)
            {
                Dati d;
                if (letti.TryGetValue(file, out d)) return d;
                d = new Dati();
                if (!File.Exists(file)) return d;                 // non lo ricordo: il file potrebbe arrivare dopo
                try { Scorri(file, d); } catch (IOException) { } catch (InvalidDataException) { }
                return letti[file] = d;
            }
        }

        /// Altre notizie dall'intestazione, lette una volta sola: servono alla scheda Harness.
        static readonly Dictionary<string, Dictionary<string, string>> notizie = new Dictionary<string, Dictionary<string, string>>();
        static Dictionary<string, string> Notizie(string file)
        {
            Dictionary<string, string> n;
            lock (letti)
            {
                if (notizie.TryGetValue(file, out n)) return n;
                n = new Dictionary<string, string>(); if (!File.Exists(file)) return n;
                try
                {
                    using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16))
                    using (var r = new BinaryReader(f))
                        if (r.ReadUInt32() == 0x46554747)
                        {
                            r.ReadUInt32(); r.ReadUInt64(); ulong quante = r.ReadUInt64();
                            if (quante > 100000) throw new InvalidDataException();
                            for (ulong i = 0; i < quante; i++)
                            {
                                string k = Testo(r); uint tipo = r.ReadUInt32();
                                if (tipo == 8 && (k == "general.type" || k == "general.name" || k == "general.architecture" || k == "tokenizer.chat_template")) n[k] = Testo(r, 1 << 22);
                                else if (k == "general.tags" && tipo == 9)
                                {
                                    uint t = r.ReadUInt32(); ulong q = r.ReadUInt64();
                                    if (t != 8 || q > 1000) { r.BaseStream.Seek(-12, SeekOrigin.Current); Salta(r, tipo); continue; }
                                    for (ulong j = 0; j < q; j++) { string tag = Testo(r); if (Regex.IsMatch(tag, @"\A(?:automatic-speech-recognition|text-to-speech|text-to-audio|feature-extraction|sentence-similarity|text-ranking|text-classification)\z")) n["altro"] = tag; }
                                }
                                else if (k.Contains(".vision.") && !k.StartsWith("clip.")) { n["dentro"] = "1"; Salta(r, tipo); }
                                else if (k.EndsWith(".projection_dim")) n["uscita"] = Numero(r, tipo).ToString();
                                else if (k.EndsWith(".embedding_length") && !k.StartsWith("clip.")) n["larghezza"] = Numero(r, tipo).ToString();
                                else Salta(r, tipo);
                            }
                        }
                }
                catch (IOException) { } catch (InvalidDataException) { }
                return notizie[file] = n;
            }
        }
        static string Notizia(string file, string k) { string t; return Notizie(file).TryGetValue(k, out t) ? t : ""; }

        /// È un modello con cui si parla? Esclude adattatori, modelli per immagini e modelli per cercare testi.
        public static bool Conversa(string file)
        {
            string tipo = Notizia(file, "general.type"), arte = Notizia(file, "general.architecture");
            // modelli per la voce, per cercare testi o per ordinarli: si capiscono dalle etichette o dal nome
            if (Notizia(file, "altro") != "" || Regex.IsMatch(Notizia(file, "general.name") + " " + Path.GetFileNameWithoutExtension(file), @"(?:^|[-_ .])(?:asr|whisper|voxtral|parakeet|tts|embed(?:ding)?s?|rerank(?:er)?)(?:$|[-_ .])", RegexOptions.IgnoreCase)) return false;
            return Leggi(file).Contesto > 0 && (tipo == "" || tipo == "model") && arte != "clip" && !arte.Contains("bert") && arte != "t5encoder";
        }

        public static bool Proiettore(string f) { return Notizia(f, "general.architecture") == "clip"; }
        public static bool SoloOllama(string file) { return Notizia(file, "dentro") != ""; }

        /// Il nome del valore che spegne il ragionamento di questo modello. Vuoto se non si può.
        public static string Ragiona(string file)
        {
            string t = Notizia(file, "tokenizer.chat_template");
            return t.Contains("enable_thinking") ? "enable_thinking" : t.Contains("reasoning_effort") && t.Contains("\"none\"") ? "reasoning_effort" : "";
        }

        /// Famiglia e taglia: "Qwen4 35B A3B" e "Qwen4-35B-A3B" sono lo stesso modello.
        static string Stirpe(string nome) { var p = nome.ToLowerInvariant().Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries); return p.Length < 2 ? "" : p[0] + " " + p[1]; }
        /// L'adattatore per le immagini adatto a questo modello, se è nella stessa cartella. La misura da sola non basta: due famiglie diverse possono averla uguale.
        public static string Adattatore(string file)
        {
            string d = Path.GetDirectoryName(file), mia = Stirpe(Notizia(file, "general.name")), larga = Notizia(file, "larghezza");
            if (mia == "" || larga == "" || !Directory.Exists(d)) return "";
            return Directory.GetFiles(d, "*mmproj*.gguf").FirstOrDefault(f => Notizia(f, "general.architecture") == "clip" && Notizia(f, "uscita") == larga && Stirpe(Notizia(f, "general.name")) == mia) ?? "";
        }
        static void Scorri(string file, Dati d)
        {
            using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16))
            using (var r = new BinaryReader(f))
            {
                if (r.ReadUInt32() != 0x46554747) return;         // "GGUF"
                r.ReadUInt32(); r.ReadUInt64();
                ulong n = r.ReadUInt64();
                if (n > 100000) throw new InvalidDataException();
                for (ulong i = 0; i < n && (d.Contesto == 0 || d.Strati == 0); i++)
                {
                    string k = Testo(r); uint tipo = r.ReadUInt32();
                    if (k.EndsWith(".context_length")) d.Contesto = (long)Numero(r, tipo);
                    else if (k.EndsWith(".block_count")) d.Strati = (int)Numero(r, tipo);
                    else Salta(r, tipo);
                }
            }
        }
        static string Testo(BinaryReader r, uint massimo = 1 << 16)
        {
            ulong l = r.ReadUInt64();
            if (l > massimo) throw new InvalidDataException();
            return Encoding.UTF8.GetString(r.ReadBytes((int)l));
        }
        static readonly int[] Misure = { 1, 1, 2, 2, 4, 4, 4, 1, 0, 0, 8, 8, 8 };
        static ulong Numero(BinaryReader r, uint tipo)
        {
            switch (tipo) { case 4: case 5: return r.ReadUInt32(); case 10: case 11: return r.ReadUInt64(); case 2: case 3: return r.ReadUInt16(); }
            Salta(r, tipo); return 0;
        }
        static void Salta(BinaryReader r, uint tipo)
        {
            if (tipo == 8)
            {
                ulong l = r.ReadUInt64();
                if (l > (ulong)(r.BaseStream.Length - r.BaseStream.Position)) throw new InvalidDataException();
                r.BaseStream.Seek((long)l, SeekOrigin.Current); return;
            }
            if (tipo == 9)
            {
                uint t = r.ReadUInt32(); ulong n = r.ReadUInt64();
                if (t == 9 || (t == 8 && n > 4000000) || n > (ulong)r.BaseStream.Length) throw new InvalidDataException();
                if (t == 8) for (ulong i = 0; i < n; i++) Salta(r, t);
                else if (t < 13) r.BaseStream.Seek((long)n * Misure[t], SeekOrigin.Current); else throw new InvalidDataException();
                return;
            }
            if (tipo >= 13) throw new InvalidDataException();
            r.BaseStream.Seek(Misure[tipo], SeekOrigin.Current);
        }
    }

    class Tweak
    {
        readonly Profilo p;
        readonly string fileIniziali, fileProve;
        readonly Dictionary<string, object> iniziali, prove;
        readonly object chiave = new object();
        volatile HashSet<string> fissi = new HashSet<string> { "ubatch-size" };   // valori decisi dallo script di avvio: qui non si possono cambiare

        public Tweak(Profilo profilo)
        {
            p = profilo;
            fileIniziali = Path.Combine(p.Dati, "valori-iniziali.json"); fileProve = Path.Combine(p.Dati, "prove.json");
            iniziali = Apri(fileIniziali); prove = Apri(fileProve);
        }
        static Dictionary<string, object> Apri(string f) { return File.Exists(f) ? Json.Ogg(Json.Leggi(File.ReadAllText(f))) : new Dictionary<string, object>(); }
        static void Salva(string f, object o) { File.WriteAllText(f, Json.Scrivi(o)); }

        // ---------- nomi delle righe di models.ini ----------

        static readonly Dictionary<string, string[]> Nomi = new Dictionary<string, string[]> {
            { "c", new[] { "c", "ctx-size" } },
            { "cache-type-k", new[] { "cache-type-k", "ctk" } },
            { "cache-type-v", new[] { "cache-type-v", "ctv" } },
            { "n-gpu-layers", new[] { "n-gpu-layers", "ngl", "gpu-layers" } },
            { "spec-type", new[] { "spec-type" } },
            { "spec-draft-n-max", new[] { "spec-draft-n-max" } },
            { "ubatch-size", new[] { "ubatch-size", "ub" } } };
        public static string[] NomiDi(string k) { string[] n; return Nomi.TryGetValue(k, out n) ? n : new[] { k }; }

        /// Quali valori sono già decisi nella riga di comando del server: lì vincono sempre loro.
        public void LeggiFissi(string riga)
        {
            var parole = new HashSet<string>(riga.Split(' '));
            fissi = new HashSet<string>(Nomi.Where(x => x.Value.Any(n => parole.Contains("-" + n) || parole.Contains("--" + n))).Select(x => x.Key));
        }

        internal static string Riga(Modello m, string k, Dictionary<string, object> al)
        {
            if (al != null && al.ContainsKey(k) && al[k] != null) return Convert.ToString(al[k]);
            foreach (var n in NomiDi(k)) { string t; if (al == null && m.Proprie.TryGetValue(n, out t) || m.Comuni.TryGetValue(n, out t)) return t; }
            return "";
        }
        static double Num(string t, double altrimenti) { double d; return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : altrimenti; }
        Dictionary<string, object> Iniziali(string id) { object o; lock (chiave) return iniziali.TryGetValue(id, out o) ? o as Dictionary<string, object> : null; }

        // ---------- dai file alla pagina ----------

        /// al = null: valori di adesso. Altrimenti valori iniziali salvati prima della prima modifica.
        Dictionary<string, object> Valori(Modello m, Dictionary<string, object> al)
        {
            var g = Gguf.Leggi(m.File); int tutti = g.Strati + 1; var f = fissi;
            var r = new Dictionary<string, object>();
            double c = Num(Riga(m, "c", al), 0);
            r["c"] = f.Contains("c") ? null : (object)(c > 0 ? c : g.Contesto);
            string kv = Riga(m, "cache-type-k", al);
            r["kv"] = f.Contains("cache-type-k") ? null : kv == "" ? "f16" : kv;
            double s = Num(Riga(m, "n-gpu-layers", al), -1);       // assente o "auto": decide llama.cpp
            r["strati"] = f.Contains("n-gpu-layers") || g.Strati == 0 ? null : (object)(s < 0 ? -1 : Math.Min(s, tutti));
            string tipo = Riga(m, "spec-type", al), prima = Riga(m, "spec-type", al ?? Iniziali(m.Id));
            r["anticipo"] = f.Contains("spec-type") || !(tipo.StartsWith("draft-") || prima.StartsWith("draft-")) ? null
                : (object)(tipo.StartsWith("draft-") ? Num(Riga(m, "spec-draft-n-max", al), 3) : 0);
            r["blocco"] = f.Contains("ubatch-size") ? null : (object)Num(Riga(m, "ubatch-size", al), 512);
            return r;
        }
        public Dictionary<string, object> Valori(Modello m) { return Valori(m, null); }

        public Dictionary<string, object> Pacco(Modello m)
        {
            var g = Gguf.Leggi(m.File); var ora = Valori(m); var i = Iniziali(m.Id); object fatte;
            lock (chiave) prove.TryGetValue(m.Id, out fatte);
            return new Dictionary<string, object> {
                { "ora", ora }, { "iniziali", i == null ? ora : Valori(m, i) },
                { "maxContesto", Math.Max(g.Contesto, (long)Json.Num(ora, "c")) }, { "maxStrati", g.Strati + 1 },
                { "prove", fatte ?? new object[0] } };
        }

        public static bool Uguali(Dictionary<string, object> a, object b)
        {
            foreach (var k in new[] { "c", "kv", "strati", "anticipo", "blocco" })
            {
                if (a.ContainsKey(k) && a[k] == null) continue;
                if (Json.Testo(a, k) != Json.Testo(b, k)) return false;
            }
            return true;
        }

        // ---------- dalla pagina ai file ----------

        /// Accetta solo valori sensati. Quello che manca resta com'è adesso.
        public Dictionary<string, object> Controlla(Modello m, Dictionary<string, object> chiesti)
        {
            var r = Valori(m); var g = Gguf.Leggi(m.File);
            double max = Math.Max(g.Contesto, Json.Num(r, "c"));
            Func<string, double, double, double> fra = (k, a, b) => Math.Min(b, Math.Max(a, Math.Round(Json.Num(chiesti, k))));
            if (r["c"] != null && Json.Num(chiesti, "c") > 0) { double c = fra("c", 1024, max > 0 ? max : 1 << 24); r["c"] = c == max ? c : Math.Max(1024, Math.Floor(c / 256) * 256); }
            if (r["kv"] != null && new[] { "f16", "q8_0", "q4_0" }.Contains(Json.Testo(chiesti, "kv"))) r["kv"] = Json.Testo(chiesti, "kv");
            if (r["strati"] != null && Json.Val(chiesti, "strati") != null) r["strati"] = fra("strati", -1, g.Strati + 1);
            if (r["anticipo"] != null && Json.Val(chiesti, "anticipo") != null) r["anticipo"] = fra("anticipo", 0, 16);
            if (r["blocco"] != null && Json.Num(chiesti, "blocco") > 0) r["blocco"] = fra("blocco", 64, 2048);
            return r;
        }

        /// Le righe del modello così come sono scritte adesso. null = riga assente.
        public Dictionary<string, string> Scritte(Modello m)
        {
            return Nomi.Keys.ToDictionary(k => k, k => NomiDi(k).Select(n => { string t; return m.Proprie.TryGetValue(n, out t) ? t : null; }).FirstOrDefault(t => t != null));
        }
        public string Rimetti(Modello m, Dictionary<string, string> scritte) { return Configurazione.Cambia(p.Modelli, m.Id, scritte); }

        /// Scrive i valori in models.ini. Restituisce la copia salvata prima, se era il caso di farla.
        public string Applica(Modello m, Dictionary<string, object> v)
        {
            var adesso = Valori(m); var i = Iniziali(m.Id);
            if (i == null)
            {
                i = Scritte(m).ToDictionary(x => x.Key, x => (object)x.Value);
                lock (chiave) { iniziali[m.Id] = i; Salva(fileIniziali, iniziali); }
            }
            var righe = new Dictionary<string, string>();
            if (Uguali(Valori(m, i), v)) foreach (var x in i) righe[x.Key] = x.Value as string;      // ritorno esatto all'inizio
            else
            {
                Func<string, bool> cambia = k => v[k] != null && Json.Testo(v, k) != Json.Testo(adesso, k);
                Func<string, string> testo = k => Json.Testo(v, k);
                if (cambia("c")) righe["c"] = testo("c");
                if (cambia("kv")) { righe["cache-type-k"] = testo("kv"); righe["cache-type-v"] = testo("kv"); }
                if (cambia("strati")) righe["n-gpu-layers"] = Json.Num(v, "strati") < 0 ? null : Json.Num(v, "strati") > Gguf.Leggi(m.File).Strati ? "999" : testo("strati");
                if (cambia("anticipo"))
                {
                    // zero scritto come numero fa chiudere llama.cpp: si spegne cambiando il tipo
                    if (Json.Num(v, "anticipo") == 0) righe["spec-type"] = "none";
                    else { righe["spec-draft-n-max"] = testo("anticipo"); righe["spec-type"] = Riga(m, "spec-type", null).StartsWith("draft-") ? Riga(m, "spec-type", null) : Riga(m, "spec-type", i); }
                }
                if (cambia("blocco")) righe["ubatch-size"] = testo("blocco");
            }
            return Configurazione.Cambia(p.Modelli, m.Id, righe);
        }

        // ---------- prove fatte ----------

        public object Misura(string id, Dictionary<string, object> v)
        {
            object o;
            lock (chiave) if (!prove.TryGetValue(id, out o)) return null;
            return Json.Lista(o).FirstOrDefault(x => Json.Testo(x, "errore") == "" && Uguali(v, Json.Val(x, "valori")));
        }
        /// Le misure con cui si può confrontare la prossima, in ordine: prima i valori iniziali, poi la misura precedente.
        /// Conta solo chi ha girato nello stesso posto (motore e scheda). Le misure vecchie, senza posto e lunghezza, restano fuori.
        public List<object> Riferimenti(Modello m, Dictionary<string, object> v, string posto)
        {
            object o; lock (chiave) prove.TryGetValue(m.Id, out o);
            var buone = Json.Lista(o).Where(x => Json.Testo(x, "errore") == "" && Json.Num(x, "scrive") > 0 && Json.Num(x, "righe") > 0 && posto != "" && Json.Testo(x, "posto") == posto).OrderByDescending(x => Json.Num(x, "t")).ToList();
            var inizio = DiPartenza(m);
            if (Uguali(inizio, v)) return buone;                    // sono già i valori iniziali: conta la misura precedente
            return buone.OrderByDescending(x => Uguali(inizio, Json.Val(x, "valori")) ? 1 : 0).ToList();
        }
        public Dictionary<string, object> DiPartenza(Modello m) { var i = Iniziali(m.Id); return i == null ? Valori(m) : Valori(m, i); }
        /// Un modello appena aggiunto parte da zero, anche se un altro con lo stesso nome c'era già stato.
        public void Dimentica(string id) { lock (chiave) { if (iniziali.Remove(id)) Salva(fileIniziali, iniziali); if (prove.Remove(id)) Salva(fileProve, prove); } }
        public bool HaMisure(string id) { object o; lock (chiave) prove.TryGetValue(id, out o); return Json.Lista(o).Any(x => Json.Testo(x, "errore") == ""); }

        public int QuanteSchede(string cartella) { return cartella == "" ? 0 : Motore.Dispositivi(cartella, StesseSchede).Count; }

        /// Dove gira il modello: motore, la sua versione (data del file) e schede che può usare. Se cambia, due velocità non si confrontano.
        public string Posto(string cartella, string scheda)
        {
            string exe = Path.Combine(cartella, "llama-server.exe"); if (cartella == "" || !File.Exists(exe)) return "";
            return Path.GetFileName(cartella.TrimEnd('\\', '/')) + " " + File.GetLastWriteTimeUtc(exe).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
                + " | " + string.Join(", ", Motore.Dispositivi(cartella, StesseSchede).Select(x => x.Nome).ToArray()) + " | " + scheda;
        }

        public void Segna(string id, Dictionary<string, object> v, Dictionary<string, object> esito, Dictionary<string, object> inizio = null)
        {
            esito["t"] = Tempo.Ms(DateTime.Now); esito["valori"] = v;
            lock (chiave)
            {
                object o; prove.TryGetValue(id, out o);
                // la stessa combinazione compare una volta sola, con l'ultimo risultato
                var altre = Json.Lista(o).Where(x => !Uguali(v, Json.Val(x, "valori"))).ToList();
                // la misura dei valori iniziali è il punto di partenza dei confronti: non esce mai dall'elenco
                var base0 = inizio == null ? null : altre.Skip(7).FirstOrDefault(x => Json.Testo(x, "errore") == "" && Uguali(inizio, Json.Val(x, "valori")));
                var restano = altre.Take(base0 == null ? 7 : 6).ToList(); if (base0 != null) restano.Add(base0);
                prove[id] = new object[] { esito }.Concat(restano).ToArray();
                Salva(fileProve, prove);
            }
        }

        // ---------- stima della memoria: la fa llama.cpp leggendo solo l'intestazione del modello ----------

        readonly Dictionary<string, Dictionary<string, double>> stime = new Dictionary<string, Dictionary<string, double>>();
        readonly object unaAllaVolta = new object();

        /// Chi avvia llama.cpp con uno script suo può aver scelto l'ordine delle schede: qui si ripete lo stesso.
        void StesseSchede(ProcessStartInfo i)
        {
            if (p.Schede == "") return;
            var id = Nvidia.Codici(p.Schede.Split(',')); if (id == null) return;
            i.EnvironmentVariables["CUDA_DEVICE_ORDER"] = "PCI_BUS_ID"; i.EnvironmentVariables["CUDA_VISIBLE_DEVICES"] = string.Join(",", id);
        }

        /// Il contesto più grande che entra nella scheda insieme al modello. Serve quando si aggiunge un modello nuovo.
        public long ContestoAdatto(Modello m, string cartella)
        {
            long max = Gguf.Leggi(m.File).Contesto; if (max <= 0) max = 8192;
            foreach (long c in new long[] { 65536, 32768, 16384, 8192 })
            {
                long prova = Math.Min(c, max); var v = Valori(m); v["c"] = (double)prova;
                var s = cartella == "" ? null : Stima(m, v, cartella); if (s == null || s.Count == 0) break;
                var schede = Motore.Dispositivi(cartella, StesseSchede);
                if (s.All(x => { var d = schede.Find(y => y.Nome == x.Key); return d == null || x.Value + 1.2 + (m.Vista ? 0.8 : 0) < d.Totale; })) return prova;
            }
            return Math.Min(8192, max);
        }

        /// GB per scheda: nome e quantità. null se non si riesce.
        public Dictionary<string, double> Stima(Modello m, Dictionary<string, object> v, string cartella)
        {
            Func<string, string> t = k => Riga(m, k, null);
            var a = new StringBuilder("-m \"" + m.File + "\" -fa on -b 2048 --parallel 1 -fitp on");
            double c = v["c"] == null ? Num(t("c"), 0) : Json.Num(v, "c");
            if (c > 0) a.Append(" -c " + c.ToString(CultureInfo.InvariantCulture));
            string kv = v["kv"] == null ? "f16" : Json.Testo(v, "kv"); a.Append(" -ctk " + kv + " -ctv " + kv);
            double s = v["strati"] == null ? -1 : Json.Num(v, "strati"); if (s >= 0) a.Append(" -ngl " + s);
            a.Append(" -ub " + (v["blocco"] == null ? "512" : Json.Testo(v, "blocco")));
            foreach (var k in new[] { "split-mode", "main-gpu", "tensor-split", "fit" }) if (t(k) != "" && !t(k).Contains("\"")) a.Append(" --" + k + " " + t(k));
            string riga = a.ToString();
            lock (unaAllaVolta)
            {
                Dictionary<string, double> r;
                if (stime.TryGetValue(cartella + riga, out r)) return r;
                var schede = Motore.Dispositivi(cartella, StesseSchede); if (schede.Count == 0) return null;
                string esce = Motore.Chiedi(cartella, riga, StesseSchede, 30000); if (esce == null) return null;
                r = new Dictionary<string, double>();
                foreach (var l in esce.Split('\n'))
                {
                    var x = l.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var d = schede.Find(y => y.Sigla == x.FirstOrDefault());
                    if (d != null && x.Length >= 4) r[d.Nome] = x.Skip(1).Sum(y => Num(y, 0)) / 1024;
                }
                return stime[cartella + riga] = r;
            }
        }

        /// Quello che la stima non conta (parte che anticipa, immagini, CUDA): preso dall'ultima misura vera con lo stesso uso dell'anticipo.
        public double Scarto(Modello m, Dictionary<string, object> v)
        {
            bool con = Json.Num(v, "anticipo") > 0; object o;
            lock (chiave) prove.TryGetValue(m.Id, out o);
            foreach (var x in Json.Lista(o)) if (Json.Num(x, "scarto") > 0 && Json.Num(Json.Val(x, "valori"), "anticipo") > 0 == con) return Json.Num(x, "scarto");
            return con ? 0.8 : 0.3;
        }

        // ---------- testo della misura: sempre uguale, così le prove si confrontano ----------

        /// Due compiti diversi sulle stesse note: il guadagno dei token anticipati cambia molto fra codice e prosa.
        public static int Righe(double contesto) { return (int)Math.Max(5, Math.Min(140, (contesto - 700) / 42)); }
        public static string Domanda(int righe, bool prosa)
        {
            string[] citta = { "Torino", "Bari", "Genova", "Lecce", "Trento", "Pisa", "Cagliari" }, cose = { "viti", "lampade", "libri", "tele", "motori", "semi", "piastrelle", "corde" }, verbi = { "ha ricevuto", "ha spedito", "ha perso", "ha ordinato", "ha contato" };
            uint h = 7; Func<int, int> caso = n => { unchecked { h = h * 1664525 + 1013904223; } return (int)(h / 4294967296.0 * n); };
            var t = new StringBuilder();
            for (int i = 1; i <= righe; i++) t.Append("Nota " + i + ": il magazzino di " + citta[caso(7)] + " " + verbi[caso(5)] + " " + (caso(900) + 20) + " casse di " + cose[caso(8)] + ", pratica " + caso(90000) + ".\n");
            return t + (prosa ? "\nIgnora le note. Spiega a una persona non tecnica come funziona una centrale idroelettrica, dalla diga alla presa di casa." : "\nIgnora le note. Scrivi una funzione Python che ordina un elenco di fatture per data e spiega ogni passaggio in italiano.");
        }
    }
}

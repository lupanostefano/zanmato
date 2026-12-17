// Da dove arrivano i modelli: file GGUF già sul PC, oppure uno consigliato da scaricare.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Zanmato
{
    static class Modelli
    {
        public class Trovato { public string File, Id, Occhi = ""; public double Gb; }

        public static void CreaFile(string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            System.IO.File.WriteAllText(file, "; Models for llama.cpp, written by Zanmato. You can edit it by hand: a copy is saved before every change.\r\n", new UTF8Encoding(false));
        }

        /// Cartelle dove altri programmi tengono i modelli, se ci sono.
        public static List<KeyValuePair<string, string>> Posti(Profilo p)
        {
            string casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), locale = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), dati = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var r = new[] {
                new KeyValuePair<string, string>("Zanmato", p.CartellaGguf),
                new KeyValuePair<string, string>("Ollama", Environment.GetEnvironmentVariable("OLLAMA_MODELS") ?? Path.Combine(casa, @".ollama\models")),
                new KeyValuePair<string, string>("LM Studio", Path.Combine(casa, @".lmstudio\models")),
                new KeyValuePair<string, string>("LM Studio", Path.Combine(casa, @".cache\lm-studio\models")),
                new KeyValuePair<string, string>("Hugging Face", Path.Combine(casa, @".cache\huggingface\hub")),
                new KeyValuePair<string, string>("llama.cpp", Path.Combine(locale, "llama.cpp")),
                new KeyValuePair<string, string>("Jan", Path.Combine(dati, @"Jan\data\llamacpp\models")) };
            return r.Where(x => Directory.Exists(x.Value)).ToList();
        }

        static readonly Regex Aiuto = new Regex(@"^(mmproj|mtp|dspark|dflash|draft|eagle)|mmproj|[-_.](draft|imatrix|assistant)[-_.]", RegexOptions.IgnoreCase);
        static readonly Regex Parti = new Regex(@"-(\d{5})-of-\d{5}$");
        static readonly Regex Peso = new Regex(@"[-_.](UD-|qat-)?(I?Q\d(_[A-Z0-9]+)*|BF16|F16|F32)$", RegexOptions.IgnoreCase);

        /// I modelli usabili in una cartella e nelle sue sottocartelle. Salta adattatori, bozze e file per altri programmi.
        public static List<Trovato> Cerca(string cartella)
        {
            var r = new List<Trovato>();
            if (Directory.Exists(Path.Combine(cartella, "manifests")) && Directory.Exists(Path.Combine(cartella, "blobs"))) DiOllama(cartella, r);
            foreach (var f in File_(cartella, 0))
            {
                string n = Path.GetFileNameWithoutExtension(f); var pezzo = Parti.Match(n);
                if (Aiuto.IsMatch(n) || pezzo.Success && pezzo.Groups[1].Value != "00001") continue;
                if (!Gguf.Conversa(f)) continue;
                double gb = !pezzo.Success ? Misura(f) : Directory.GetFiles(Path.GetDirectoryName(f), n.Substring(0, pezzo.Index) + "-*.gguf").Sum(x => Misura(x));
                r.Add(new Trovato { File = f, Id = Nome(Parti.Replace(n, ""), r), Occhi = Gguf.Adattatore(f), Gb = gb });
            }
            return r;
        }
        /// Ollama tiene gli stessi file GGUF sotto un altro nome: un manifesto per modello dice quali sono.
        static void DiOllama(string cartella, List<Trovato> r)
        {
            string elenchi = Path.Combine(cartella, "manifests");
            foreach (var f in Directory.GetFiles(elenchi, "*", SearchOption.AllDirectories).OrderBy(x => x))
            {
                string modello = "", occhi = "";
                try
                {
                    foreach (var l in Json.Lista(Json.Val(Json.Leggi(System.IO.File.ReadAllText(f)), "layers")))
                    {
                        string tipo = Json.Testo(l, "mediaType"), file = Path.Combine(cartella, "blobs", Json.Testo(l, "digest").Replace(':', '-'));
                        if (tipo == "application/vnd.ollama.image.model") modello = file; else if (tipo == "application/vnd.ollama.image.projector") occhi = file;
                    }
                }
                catch (IOException) { } catch (ArgumentException) { }
                // alcuni modelli Ollama li scrive in un formato solo suo, con la vista dentro: llama.cpp non li apre
                if (modello == "" || !System.IO.File.Exists(modello) || !Gguf.Conversa(modello) || Gguf.SoloOllama(modello) || r.Any(x => x.File == modello)) continue;
                string marca = Path.GetFileName(f), nome = Path.GetFileName(Path.GetDirectoryName(f)) + (marca == "latest" ? "" : "-" + marca);
                r.Add(new Trovato { File = modello, Id = Nome(nome, r), Occhi = System.IO.File.Exists(occhi) ? occhi : "", Gb = Misura(modello) });
            }
        }
        static double Misura(string f) { return new FileInfo(f).Length / Memoria.GB; }
        static string Nome(string n, List<Trovato> altri)
        {
            n = n.Replace("[", "(").Replace("]", ")"); string corto = Peso.Replace(n, "");
            return altri.Any(x => x.Id.Equals(corto, StringComparison.OrdinalIgnoreCase)) ? n : corto;
        }
        static IEnumerable<string> File_(string d, int livello)
        {
            string[] qui = new string[0], sotto = new string[0];
            try { qui = Directory.GetFiles(d, "*.gguf"); if (livello < 7) sotto = Directory.GetDirectories(d); }
            catch (UnauthorizedAccessException) { } catch (IOException) { }
            return qui.OrderBy(x => x).Concat(sotto.SelectMany(x => File_(x, livello + 1)));
        }
    }

    /// Scarica i file di un modello consigliato: riprende da dove era rimasto e alla fine controlla che siano integri.
    class Scarico
    {
        public string Id = "", Fase = "", Errore = "";            // fase: scarica, controlla, vuota = fermo
        public long Fatti, Totale; public double Velocita;
        volatile bool ferma;
        volatile HttpWebRequest richiesta;
        public void Ferma() { ferma = true; var q = richiesta; if (q != null) q.Abort(); }
        public bool InCorso { get { return Fase != ""; } }

        public Dictionary<string, object> Pacco()
        {
            return new Dictionary<string, object> { { "id", Id }, { "fase", Fase }, { "errore", Errore }, { "fatti", Fatti }, { "totale", Totale }, { "velocita", Math.Round(Velocita) } };
        }

        /// Restituisce i percorsi dei file, nell'ordine del catalogo. null se interrotto o non riuscito.
        public string[] Prendi(object voce, string cartella)
        {
            Id = Json.Testo(voce, "id"); Errore = ""; ferma = false; Fatti = 0; Velocita = 0; Fase = "scarica";
            var file = Json.Lista(Json.Val(voce, "file")); Totale = file.Sum(f => (long)Json.Num(f, "misura"));
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
                Directory.CreateDirectory(cartella); var r = new List<string>(); long prima = 0;
                long gia = file.Sum(f => { string d = Path.Combine(cartella, Path.GetFileName(new Uri(Json.Testo(f, "url")).LocalPath)); return File.Exists(d) ? new FileInfo(d).Length : File.Exists(d + ".parte") ? new FileInfo(d + ".parte").Length : 0; });
                if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(cartella))).AvailableFreeSpace < Totale - gia + 1000000000L) { Errore = "Sul disco non c'è abbastanza spazio: servono " + Giga(Totale) + " GB."; return null; }
                foreach (var f in file)
                {
                    string url = Json.Testo(f, "url"), dove = Path.Combine(cartella, Path.GetFileName(new Uri(url).LocalPath)); long misura = (long)Json.Num(f, "misura");
                    if (File.Exists(dove))
                    {
                        Fase = "controlla";
                        if (new FileInfo(dove).Length != misura || Impronta(dove) != Json.Testo(f, "sha256"))
                        {
                            if (!ferma) Errore = "Esiste già un file diverso con lo stesso nome. Spostalo e riprova.";
                            return null;
                        }
                    }
                    else
                    {
                        Fase = "scarica";
                        if (!Uno(url, dove + ".parte", misura, prima)) return null;
                        Fase = "controlla";
                        string hash = Impronta(dove + ".parte");
                        if (ferma) return null;
                        if (hash != Json.Testo(f, "sha256")) { File.Delete(dove + ".parte"); Errore = "Il file scaricato è rovinato. Riprova."; return null; }
                        File.Move(dove + ".parte", dove);
                    }
                    if (ferma) return null;
                    prima += misura; Fatti = prima; r.Add(dove);
                }
                return r.ToArray();
            }
            catch (WebException) { Errore = "La connessione si è interrotta. Riprova: riparte da dove era rimasto."; }
            catch (IOException) { Errore = "La connessione si è interrotta. Riprova: riparte da dove era rimasto."; }
            catch (UnauthorizedAccessException) { Errore = "Windows non mi lascia scrivere nella cartella dei modelli."; }
            finally { Fase = ""; Velocita = 0; }
            return null;
        }
        static string Giga(long b) { return (b / 1e9).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("it-IT")); }

        bool Uno(string url, string dove, long misura, long prima)
        {
            for (int prova = 0; ; prova++)
            {
                long gia = File.Exists(dove) ? new FileInfo(dove).Length : 0;
                if (gia > misura) { File.Delete(dove); gia = 0; }
                if (gia == misura) return true;
                try
                {
                    var q = (HttpWebRequest)WebRequest.Create(url);
                    q.UserAgent = "Zanmato"; q.Timeout = 30000; q.ReadWriteTimeout = 30000; q.AllowAutoRedirect = true;
                    if (gia > 0) q.AddRange(gia);
                    richiesta = q;
                    if (ferma) return false;
                    using (var r = (HttpWebResponse)q.GetResponse())
                    using (var da = r.GetResponseStream())
                    using (var a = new FileStream(dove, r.StatusCode == HttpStatusCode.PartialContent ? FileMode.Append : FileMode.Create, FileAccess.Write))
                    {
                        var b = new byte[1 << 18]; int n; var t = Stopwatch.StartNew(); long segno = a.Position;
                        while ((n = da.Read(b, 0, b.Length)) > 0)
                        {
                            if (ferma) return false;
                            if (n > misura - a.Position) { Errore = "Il file scaricato è rovinato. Riprova."; return false; }
                            a.Write(b, 0, n); Fatti = prima + a.Position;
                            if (t.ElapsedMilliseconds > 1500) { Velocita = (a.Position - segno) / t.Elapsed.TotalSeconds; segno = a.Position; t.Restart(); }
                        }
                    }
                    if (new FileInfo(dove).Length == misura) return true;
                }
                catch (WebException) { if (ferma) return false; if (prova >= 4) throw; }
                catch (IOException) { if (ferma) return false; if (prova >= 4) throw; }
                catch (ObjectDisposedException) { if (ferma) return false; throw; }
                finally { richiesta = null; }
                if (prova >= 4) throw new IOException();
                for (int i = 0; i < 20 * (prova + 1) && !ferma; i++) Thread.Sleep(100);      // linea caduta: riprovo da dove ero
                if (ferma) return false;
            }
        }
        string Impronta(string f)
        {
            using (var h = SHA256.Create()) using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                var b = new byte[1 << 20]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) { if (ferma) return ""; h.TransformBlock(b, 0, n, null, 0); }
                h.TransformFinalBlock(b, 0, 0); return BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}

// Ricerca pubblica. La finestra sceglie fra risultati già letti, mai un URL o un percorso.
using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Threading;

namespace Zanmato
{
    class HuggingFace
    {
        const string Api = "https://huggingface.co/api/models";
        internal class Repo
        {
            public string id, revisione, licenza, tipo;
            public bool immagini, codice, chat, ragionamento;
            public int varianti;
            public string[] lingue;
            public long download, piace;
        }
        internal class Variante
        {
            public string nome, sha256;
            public long misura;
            public bool adattatore;
        }
        internal class Scelta
        {
            public Repo repo;
            public Variante modello, occhi;
            public object Voce()
            {
                string pagina = "https://huggingface.co/" + repo.id;
                var file = new[] { modello, occhi }.Where(x => x != null).Select(x => new Dictionary<string, object> {
                    { "url", pagina + "/resolve/" + repo.revisione + "/" + x.nome }, { "misura", x.misura }, { "sha256", x.sha256 }
                }).ToArray();
                return new Dictionary<string, object> { { "id", "hub" }, { "file", file }, { "pagina", pagina } };
            }
        }

        static bool Pubblico(object o)
        {
            var gated = Json.Val(o, "gated");
            return !Json.Si(o, "private") && !Json.Si(o, "disabled") && (gated == null || gated is bool && !(bool)gated);
        }
        internal static Repo Descrivi(object o)
        {
            string id = Json.Testo(o, "id"), rev = Json.Testo(o, "sha");
            if (!Pubblico(o) || !Regex.IsMatch(id, @"\A[A-Za-z0-9_-][A-Za-z0-9_.-]{0,95}/[A-Za-z0-9_-][A-Za-z0-9_.-]{0,95}\z")
                || id.Contains("..") || !Regex.IsMatch(rev, @"\A[a-f0-9]{40}\z")) return null;
            var tags = Json.Lista(Json.Val(o, "tags")).OfType<string>().Select(t => t.ToLowerInvariant()).ToArray();
            // Categoria: chat (si accende e si collega a OpenCode) oppure voce, embedding, reranker (solo scaricati).
            string tipo = Tipo(Json.Testo(o, "pipeline_tag").ToLowerInvariant(), id);
            if (tipo == null) return null;
            string lic = tags.FirstOrDefault(t => Regex.IsMatch(t, @"\Alicense:[a-z0-9.+-]{1,60}\z"));
            var nomi = Json.Lista(Json.Val(o, "siblings")).Select(f => Json.Testo(f, "rfilename")).Where(Valido).ToArray();
            if (nomi.Length > 1024 || !nomi.Any(n => !Proiettore(n))) return null;
            return new Repo {
                id = id, revisione = rev, tipo = tipo, licenza = lic == null ? "" : lic.Substring(8),
                piace = (long)Json.Num(o, "likes"),
                chat = tags.Contains("conversational") || Regex.IsMatch(id, "chat|instruct", RegexOptions.IgnoreCase),
                ragionamento = tags.Contains("reasoning") || Regex.IsMatch(id, "reasoning|thinking|deepseek-r1", RegexOptions.IgnoreCase),
                varianti = nomi.Count(n => !Proiettore(n)), immagini = nomi.Any(Proiettore), codice = tags.Contains("code") || tags.Contains("coding") || Regex.IsMatch(id, @"(?:^|[-_./])(?:code|coder|coding|starcoder|codellama)", RegexOptions.IgnoreCase),
                lingue = tags.Where(t => Regex.IsMatch(t, @"\A[a-z]{2}\z")).ToArray(), download = (long)Json.Num(o, "downloads")
            };
        }
        static string Tipo(string compito, string id)
        {
            Func<string, bool> nome = p => Regex.IsMatch(id, @"(?:^|[-_./])(?:" + p + @")(?:$|[-_./])", RegexOptions.IgnoreCase);
            if (compito == "automatic-speech-recognition" || nome("asr|whisper|parakeet|voxtral")) return "voce";
            if (compito == "text-ranking" || nome("rerank(?:er)?")) return "reranker";
            if (compito == "feature-extraction" || compito == "sentence-similarity" || nome("embed(?:ding)?s?")) return "embedding";
            // sintesi vocale, classificatori e simili: Zanmato non sa ancora usarli
            if (Regex.IsMatch(compito, @"\A(?:text-to-speech|text-to-audio|audio-classification|text-classification|token-classification|fill-mask)\z") || nome("tts")) return null;
            return "chat";
        }
        static bool Proiettore(string nome) { return nome.IndexOf("mmproj", StringComparison.OrdinalIgnoreCase) >= 0; }
        static bool Valido(string nome)
        {
            // File singoli nella radice. Niente nomi riservati, sottocartelle o frammenti di un modello.
            return Regex.IsMatch(nome, @"\A[a-z0-9_][a-z0-9_.+-]{0,119}\.gguf\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                && !nome.Contains("..") && !Regex.IsMatch(nome, @"^(con|prn|aux|nul|com\d|lpt\d)\.|-\d+-of-\d+|(^|[._-])(imatrix|mtp|draft|lora|adapter|eagle|dflash)([._-]|$)", RegexOptions.IgnoreCase);
        }
        internal static Variante[] Varianti(object dati, Repo repo)
        {
            if (!Pubblico(dati) || Json.Testo(dati, "id") != repo.id || Json.Testo(dati, "sha") != repo.revisione) return new Variante[0];
            var r = new List<Variante>();
            foreach (var f in Json.Lista(Json.Val(dati, "siblings")))
            {
                string nome = Json.Testo(f, "rfilename"); object lfs = Json.Val(f, "lfs");
                string hash = Json.Testo(lfs, "sha256"); double peso = Json.Num(f, "size");
                if (!Valido(nome) || !Regex.IsMatch(hash, @"\A[a-f0-9]{64}\z") || peso <= 0 || peso > 1e12 || peso != Math.Truncate(peso) || Json.Num(lfs, "size") != peso) continue;
                if (r.Count >= 1024) return new Variante[0];
                r.Add(new Variante { nome = nome, sha256 = hash, misura = (long)peso, adattatore = Proiettore(nome) });
            }
            return r.GroupBy(x => x.nome, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() == 1).Select(g => g.First()).OrderBy(x => x.misura).ToArray();
        }

        readonly object chiave = new object();
        readonly Action sveglia;
        Repo[] risultati = new Repo[0];
        Repo selezione;
        readonly Dictionary<string, Variante[]> cache = new Dictionary<string, Variante[]>();
        Variante[] file = new Variante[0];
        HttpWebRequest richiesta;
        int giro;
        string errore = "", testo = "";
        public HuggingFace(Action aggiorna) { sveglia = aggiorna; }
        public object Pacco()
        {
            lock (chiave) return new { giro, testo, attesa = richiesta != null, errore, risultati, selezione, file };
        }
        public void Ferma()
        {
            lock (chiave) { giro++; if (richiesta != null) richiesta.Abort(); richiesta = null; }
        }
        public Scelta Scegli(string token, string nome, string occhi)
        {
            lock (chiave)
            {
                if (richiesta != null || selezione == null || token != giro.ToString()) return null;
                var m = file.FirstOrDefault(x => !x.adattatore && x.nome == nome);
                var a = file.FirstOrDefault(x => x.adattatore && x.nome == occhi);
                if (m == null || (occhi != "" && a == null)) return null;
                return new Scelta { repo = selezione, modello = m, occhi = a };
            }
        }
        public void Cerca(string query, string id, string ordine)
        {
            HttpWebRequest q; Repo repo;
            lock (chiave)
            {
                repo = risultati.FirstOrDefault(x => x.id == id);
                if (id != "" && repo == null) return;
                Ferma(); errore = ""; selezione = repo; file = new Variante[0];
                string via;
                if (repo == null)
                {
                    cache.Clear(); testo = query.Trim(); risultati = new Repo[0];
                    if (testo.Length > 193 || testo.Any(char.IsControl)) { errore = "Usa un nome più breve."; sveglia(); return; }
                    via = Api + "?filter=gguf&full=true&limit=40&sort=" + (ordine == "recenti" ? "lastModified" : ordine == "piace" ? "likes" : "downloads") + "&search=" + Uri.EscapeDataString(testo);
                }
                else if (cache.ContainsKey(id)) { file = cache[id]; sveglia(); return; }
                else via = Api + "/" + repo.id + "/revision/" + repo.revisione + "?blobs=true";
                q = (HttpWebRequest)WebRequest.Create(via);
                q.UserAgent = "Zanmato"; q.Timeout = q.ReadWriteTimeout = 20000; q.AllowAutoRedirect = false;
                q.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                richiesta = q;
            }
            sveglia();
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Repo[] elenco = null; Variante[] scelte = null; string problema = "";
                try
                {
                    object dati;
                    using (var r = (HttpWebResponse)q.GetResponse())
                    using (var s = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    {
                        if (r.StatusCode != HttpStatusCode.OK) throw new InvalidDataException();
                        var b = new char[16384]; int n; var t = new StringBuilder();
                        while ((n = s.Read(b, 0, b.Length)) > 0) { if (t.Length + n > 4194304) throw new InvalidDataException(); t.Append(b, 0, n); }
                        dati = Json.Leggi(t.ToString());
                    }
                    if (repo == null)
                    {
                        if (!(dati is object[])) throw new InvalidDataException();
                        elenco = Json.Lista(dati).Take(40).Select(Descrivi).Where(x => x != null).ToArray();
                    }
                    else
                    {
                        scelte = Varianti(dati, repo);
                        if (!scelte.Any(x => !x.adattatore)) problema = "Non trovo file singoli con impronta verificabile. Scegli un altro modello.";
                    }
                }
                catch (WebException e)
                {
                    using (var r = e.Response as HttpWebResponse)
                        problema = r != null && (int)r.StatusCode == 429 ? "Troppe richieste. Riprova tra poco." : "Hugging Face non risponde. Controlla la rete e riprova.";
                }
                catch (Exception) { problema = "Non riesco a leggere il catalogo. Ripeti la ricerca."; }
                lock (chiave)
                {
                    if (richiesta != q) return;
                    richiesta = null; errore = problema;
                    if (elenco != null) risultati = elenco;
                    if (scelte != null && problema == "") file = cache[repo.id] = scelte;
                }
                sveglia();
            });
        }
    }
}

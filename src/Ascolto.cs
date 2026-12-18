// La voce: tieni premuto Ctrl destro e parla, oppure microfono sempre aperto per i soli comandi.
// Tutto resta sul PC: il microfono si apre solo quando serve e la trascrizione la fa un llama.cpp a parte, con un modello voce.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Zanmato
{
    class Ascolto
    {
        const int Rate = 16000;
        readonly Profilo P; readonly Registro Log; readonly Action sveglia; readonly Action<Action> finestra;
        readonly object chiave = new object();
        string stato = "spenta", errore = "", sentito = "", fatto = "", dispositivo = "";
        int ms; DateTime quando;
        readonly Scarico scarico = new Scarico();
        Process motore; IntPtr lavoro; int porta; int giro;
        Microfono mic; Tasto tasto; List<short> registrato; DateTime premuto;
        BlockingCollection<short[]> coda;
        public Action<Comando> Esegui = Tastiera.Esegui;   // le prove la cambiano per non toccare la tastiera
        public int Sentiti;                                 // campioni ascoltati con il microfono sempre aperto

        public Ascolto(Profilo p, Registro log, Action aggiorna, Action<Action> nellaFinestra) { P = p; Log = log; sveglia = aggiorna; finestra = nellaFinestra; }

        // ---------- il modello voce ----------

        const string Rev = "b98bf4381df3b400b929dcaff0dc83b6dafe221b";
        static Dictionary<string, object> File1(string nome, long misura, string sha)
        {
            return new Dictionary<string, object> { { "url", "https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF/resolve/" + Rev + "/" + nome }, { "misura", misura }, { "sha256", sha } };
        }
        static readonly Dictionary<string, object> Consigliato = new Dictionary<string, object> {
            { "id", "voce" }, { "pagina", "https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF" },
            { "file", new object[] {
                File1("Qwen3-ASR-0.6B-Q8_0.gguf", 804749536, "05c9e10cecb37f6fc0cac0e786195dba82f12c15021f0b8a09473dbf3b6f090d"),
                File1("mmproj-Qwen3-ASR-0.6B-Q8_0.gguf", 214392544, "3b5e371a03e7d14bc1b5a66f38ff3c5eec3a99b3f96deb72b3814da9adafb16d") } } };
        string CartellaVoce { get { return Path.Combine(P.CartellaGguf, "voce"); } }

        /// Modelli voce sul disco: il consigliato e quelli presi dalla ricerca (categoria Voce). Ognuno con il suo adattatore audio.
        public List<string[]> Trovati()
        {
            var r = new List<string[]>();
            try
            {
                if (!Directory.Exists(P.CartellaGguf)) return r;
                var cartelle = new List<string> { P.CartellaGguf };
                cartelle.AddRange(Directory.GetDirectories(P.CartellaGguf));
                foreach (var d in cartelle)
                {
                    var tutti = Directory.GetFiles(d, "*.gguf");
                    string occhi = tutti.FirstOrDefault(f => Path.GetFileName(f).StartsWith("mmproj", StringComparison.OrdinalIgnoreCase));
                    if (occhi == null) continue;
                    foreach (var f in tutti)
                        if (f != occhi && Regex.IsMatch(Path.GetFileName(f), @"asr|voxtral|whisper", RegexOptions.IgnoreCase)) r.Add(new[] { f, occhi });
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            return r;
        }
        string[] Scelto()
        {
            var t = Trovati();
            return t.FirstOrDefault(x => string.Equals(x[0], P.VoceModello, StringComparison.OrdinalIgnoreCase)) ?? t.FirstOrDefault();
        }

        public void Scarica()
        {
            lock (chiave) { if (stato == "scarica") return; Stato("scarica", ""); }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var v = Log.Scrivi("modelli", "corso", "Scarico il modello voce da Hugging Face.", (string)Consigliato["pagina"]);
                string[] file = null;
                try { file = scarico.Prendi(Consigliato, CartellaVoce); }
                catch (Exception e) { Gestore.Guasto(P, e); }
                if (file == null)
                {
                    Log.Cambia(v, scarico.Errore == "" ? "info" : "errore", scarico.Errore == "" ? "Scaricamento del modello voce fermato." : "Il modello voce non è stato scaricato.", scarico.Errore);
                    lock (chiave) Stato(P.VoceModo == "" ? "spenta" : "errore", scarico.Errore);
                    return;
                }
                Log.Cambia(v, "ok", "Modello voce pronto.");
                P.Ricorda("VoceModello", file[0]);
                lock (chiave) Stato("spenta", "");
                if (P.VoceModo != "") finestra(Accendi);
            });
        }
        public void FermaScarico() { scarico.Ferma(); }

        /// Solo per le prove: avvia il motore della voce senza tastiera né microfono. Vuota se è partito.
        public string Prova() { int mio; lock (chiave) mio = ++giro; return AvviaMotore(mio); }
        public string Dove { get { return dispositivo; } }

        // ---------- accendere e spegnere ----------

        /// modo: "" spenta, "tasto" Ctrl destro tenuto premuto, "sempre" microfono aperto per i comandi (tutti; il testo libero non si scrive). Dal filo della finestra.
        public void Imposta(string modo, string scheda)
        {
            if (modo != "" && modo != "tasto" && modo != "sempre") return;
            bool cambia = modo != P.VoceModo || scheda != P.VoceScheda;
            if (scheda != P.VoceScheda) P.Ricorda("VoceScheda", scheda);
            if (modo != P.VoceModo) P.Ricorda("VoceModo", modo);
            if (!cambia && stato != "errore") return;
            Spegni();
            if (modo != "") Accendi();
        }
        public void ScegliModello(string file)
        {
            if (!Trovati().Any(x => x[0] == file)) return;
            P.Ricorda("VoceModello", file);
            if (P.VoceModo != "") { Spegni(); Accendi(); }
        }

        /// All'avvio di Zanmato e quando si cambia qualcosa. Il tasto si aggancia qui, nel filo della finestra.
        public void Accendi()
        {
            if (P.VoceModo == "" || stato == "scarica") return;
            if (Scelto() == null) { lock (chiave) Stato("manca", ""); return; }        // la prima volta: la pagina offre di scaricarlo, poi parte da sola
            if (P.VoceModo == "tasto" && tasto == null)
                try { tasto = new Tasto(Premuto, Lasciato); }
                catch (Win32Exception e) { lock (chiave) Stato("errore", "Non riesco a leggere la tastiera."); Log.Scrivi("sistema", "errore", "Non riesco a leggere la tastiera.", e.Message); return; }
            int mio;
            lock (chiave) { mio = ++giro; Stato("avvio", ""); }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string e = AvviaMotore(mio);
                    lock (chiave)
                    {
                        if (mio != giro) return;
                        if (e != "") { Stato("errore", e); return; }
                        Stato("pronta", "");
                    }
                    Log.Scrivi("sistema", "ok", P.VoceModo == "tasto" ? "Voce accesa: tieni premuto Ctrl destro e parla." : "Voce accesa: il microfono resta aperto per i comandi.", dispositivo);
                    if (P.VoceModo == "sempre") Sempre(mio);
                }
                catch (Exception x) { Gestore.Guasto(P, x); lock (chiave) Stato("errore", "La voce si è fermata. Controlla il registro."); }
            });
        }

        /// Chiude microfono, tasto e motore della voce. Dal filo della finestra.
        public void Spegni()
        {
            bool era;
            lock (chiave) { giro++; era = stato != "spenta" && stato != "scarica"; if (stato != "scarica") Stato("spenta", ""); }
            if (tasto != null) { tasto.Dispose(); tasto = null; }
            ChiudiMic();
            var c = coda; coda = null; if (c != null) c.CompleteAdding();
            FermaMotore();
            if (era) Log.Scrivi("sistema", "info", "Voce spenta.");
        }
        public void Chiudi() { scarico.Ferma(); Spegni(); }

        void Stato(string s, string e) { stato = s; errore = e ?? ""; sveglia(); }

        // ---------- il motore della voce: un llama-server a parte, chiuso insieme a Zanmato ----------

        string AvviaMotore(int mio)
        {
            string dir = Motore.Cartella(P);
            if (dir == "") return "Manca il motore llama.cpp. Reinstalla Zanmato.";
            var m = Scelto();
            if (m == null) return "Scarica prima il modello voce.";
            dispositivo = P.VoceScheda;
            var tutte = Motore.Dispositivi(dir, null);
            if (dispositivo != "cpu" && dispositivo != "" && !tutte.Any(x => x.Sigla == dispositivo)) dispositivo = "";
            if (dispositivo == "")
            {
                // la scheda con più memoria libera, se ne restano almeno 2,5 GB; altrimenti il processore
                var schede = Schede.Leggi(); double meglio = 2.5;
                foreach (var d in tutte)
                {
                    var s = schede.Find(x => x.Nome == d.Nome); double libera = s != null ? s.Totale - s.Usata : 0;
                    if (libera > meglio) { meglio = libera; dispositivo = d.Sigla; }
                }
                if (dispositivo == "") dispositivo = "cpu";
            }
            porta = Rete.Libera(P.Porta + 17);
            string dove = dispositivo == "cpu" ? "-dev none -ngl 0 --no-mmproj-offload" : "-dev " + dispositivo + " --mmproj-device " + dispositivo + " -ngl 999";
            var i = new ProcessStartInfo(Path.Combine(dir, "llama-server.exe"),
                "-m \"" + m[0] + "\" --mmproj \"" + m[1] + "\" " + dove + " --host 127.0.0.1 --port " + porta + " -c 4096 --parallel 1 --no-webui")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = dir };
            var ultime = new Queue<string>();
            DataReceivedEventHandler leggi = (s, e) => { if (e.Data == null) return; lock (ultime) { ultime.Enqueue(e.Data); if (ultime.Count > 30) ultime.Dequeue(); } };
            var q = new Process { StartInfo = i }; q.OutputDataReceived += leggi; q.ErrorDataReceived += leggi;
            q.Start(); q.BeginOutputReadLine(); q.BeginErrorReadLine();
            Lavoro.Lega(ref lavoro, q);
            lock (chiave) { if (mio != giro) { Uccidi(q); return ""; } motore = q; }
            var fine = DateTime.Now.AddSeconds(90);
            while (DateTime.Now < fine)
            {
                if (q.HasExited)
                {
                    string coda; lock (ultime) coda = string.Join("\n", ultime);
                    Log.Scrivi("sistema", "errore", "Il motore della voce non è partito.", coda);
                    return "Il motore della voce non è partito.";
                }
                lock (chiave) if (mio != giro) return "";
                try
                {
                    var h = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + porta + "/health"); h.Timeout = 1000; h.Proxy = null;
                    using (var r = (HttpWebResponse)h.GetResponse()) if (r.StatusCode == HttpStatusCode.OK) return "";
                }
                catch (WebException) { }
                Thread.Sleep(300);
            }
            return "Il motore della voce non è partito.";
        }
        void FermaMotore()
        {
            Process q; lock (chiave) { q = motore; motore = null; }
            if (q != null) Uccidi(q);
        }
        static void Uccidi(Process q) { try { if (!q.HasExited) { q.Kill(); q.WaitForExit(5000); } } catch (InvalidOperationException) { } catch (Win32Exception) { } q.Dispose(); }

        /// Il testo detto, oppure null se il motore non risponde.
        public string Trascrivi(short[] pcm)
        {
            var wav = new MemoryStream();
            using (var w = new BinaryWriter(wav, Encoding.ASCII, true))
            {
                int n = pcm.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n);
                foreach (var s in pcm) w.Write(s);
            }
            string confine = Guid.NewGuid().ToString("N");
            var corpo = new MemoryStream();
            Action<string> testo = s => { var b = Encoding.UTF8.GetBytes(s); corpo.Write(b, 0, b.Length); };
            testo("--" + confine + "\r\nContent-Disposition: form-data; name=\"model\"\r\n\r\nvoce\r\n");
            testo("--" + confine + "\r\nContent-Disposition: form-data; name=\"language\"\r\n\r\n" + Lingua.Ora + "\r\n");
            testo("--" + confine + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"voce.wav\"\r\nContent-Type: audio/wav\r\n\r\n");
            wav.WriteTo(corpo); testo("\r\n--" + confine + "--\r\n");
            try
            {
                var q = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + porta + "/v1/audio/transcriptions");
                q.Method = "POST"; q.ContentType = "multipart/form-data; boundary=" + confine; q.Timeout = q.ReadWriteTimeout = 30000; q.Proxy = null;
                var dati = corpo.ToArray(); q.ContentLength = dati.Length;
                using (var s = q.GetRequestStream()) s.Write(dati, 0, dati.Length);
                using (var r = (HttpWebResponse)q.GetResponse())
                using (var l = new StreamReader(r.GetResponseStream(), Encoding.UTF8))
                    return Json.Testo(Json.Leggi(l.ReadToEnd()), "text").Trim();
            }
            catch (WebException) { return null; }
            catch (IOException) { return null; }
        }

        // ---------- tieni premuto Ctrl destro ----------

        void Premuto()
        {
            lock (chiave) if (stato != "pronta") return;
            registrato = new List<short>(Rate * 10);
            premuto = DateTime.Now;
            if (!ApriMic(b => { var r = registrato; if (r != null) lock (r) r.AddRange(b); })) return;
            lock (chiave) Stato("ascolta", "");
        }
        void Lasciato(bool annulla)
        {
            if (stato != "ascolta") return;
            ChiudiMic();
            var r = registrato; registrato = null;
            if (annulla || r == null || (DateTime.Now - premuto).TotalMilliseconds < 300) { lock (chiave) Stato("pronta", ""); return; }
            short[] audio; lock (r) audio = r.ToArray();
            int mio = giro;
            lock (chiave) Stato("capisce", "");
            ThreadPool.QueueUserWorkItem(_ => Capisci(audio, true, mio));
        }

        void Capisci(short[] audio, bool detta, int mio)
        {
            var t = Stopwatch.StartNew();
            string testo = Trascrivi(audio);
            if (testo == null) { lock (chiave) if (mio == giro) Stato("errore", "Il motore della voce non risponde."); return; }
            var c = Comandi.Trova(testo);
            string fatto1 = "";
            try
            {
                if (c != null && (detta || c.Sicuro)) { Esegui(c); fatto1 = c.Descrizione; }
                else if (detta && testo != "") { Esegui(new Comando { Cosa = "scrivi", Bersaglio = testo }); fatto1 = testo; }
            }
            catch (Win32Exception) { fatto1 = ""; }
            lock (chiave)
            {
                if (mio != giro) return;
                sentito = testo; fatto = fatto1; ms = (int)t.ElapsedMilliseconds; quando = DateTime.Now;
                if (stato == "capisce" || stato == "errore") Stato("pronta", "");
                else sveglia();
            }
        }

        // ---------- microfono sempre aperto: tutti i comandi, niente dettatura ----------

        void Sempre(int mio)
        {
            var c = new BlockingCollection<short[]>(); coda = c;
            if (!ApriMic(b => { try { c.Add(b); } catch (InvalidOperationException) { } })) return;
            Segui(c.GetConsumingEnumerable(), mio);
            ChiudiMic();
        }
        /// Solo per le prove: l'audio arriva da un file invece che dal microfono, a pezzi da 20 ms.
        public void ProvaSempre(short[] audio)
        {
            int mio; lock (chiave) mio = giro; Sentiti = 0;
            var pezzi = new List<short[]>();
            for (int i = 0; i < audio.Length; i += 320) { var b = new short[Math.Min(320, audio.Length - i)]; Array.Copy(audio, i, b, 0, b.Length); pezzi.Add(b); }
            Segui(pezzi, mio);
        }
        void Segui(IEnumerable<short[]> pezzi, int mio)
        {
            double rumore = 300; bool parla = false; int silenzio = 0, campioni = 0, ultimoPezzo = 0; bool fatto2 = false;
            var buf = new List<short>();
            foreach (var b in pezzi)
            {
                if (mio != giro) break;
                campioni += b.Length; Sentiti = campioni;
                double livello = Math.Sqrt(b.Average(x => (double)x * x));
                bool forte = livello > Math.Max(400, rumore * 3);
                if (!parla)
                {
                    rumore = 0.95 * rumore + 0.05 * livello;
                    if (forte) { parla = true; buf.Clear(); buf.AddRange(b); silenzio = 0; fatto2 = false; ultimoPezzo = campioni; }
                    continue;
                }
                buf.AddRange(b);
                silenzio = forte ? 0 : silenzio + b.Length;
                bool fineFrase = silenzio >= Rate * 35 / 100 || buf.Count > Rate * 12;
                if (fineFrase) parla = false;
                if (fatto2 || (!fineFrase && campioni - ultimoPezzo < Rate * 3 / 10)) continue;
                ultimoPezzo = campioni;
                // un pezzo ogni 300 ms mentre si parla: il comando parte appena è chiaro, anche prima della fine della frase
                var t = Stopwatch.StartNew();
                string testo = Trascrivi(buf.ToArray());
                if (testo == null) { lock (chiave) if (mio == giro) Stato("errore", "Il motore della voce non risponde."); break; }
                var k = Comandi.Trova(testo);
                // i comandi che non cancellano nulla partono appena si capiscono; gli altri (invio, incolla, scrivi...) a frase finita,
                // così non parte un pezzo di frase
                if (k == null || (!k.Sicuro && !fineFrase)) { if (fineFrase && testo != "") lock (chiave) { sentito = testo; fatto = ""; ms = (int)t.ElapsedMilliseconds; quando = DateTime.Now; sveglia(); } continue; }
                try { Esegui(k); } catch (Win32Exception) { }
                fatto2 = true;
                lock (chiave) { sentito = testo; fatto = k.Descrizione; ms = (int)t.ElapsedMilliseconds; quando = DateTime.Now; sveglia(); }
            }
        }

        bool ApriMic(Action<short[]> arriva)
        {
            try { lock (chiave) mic = Microfono.Apri(arriva); return true; }
            catch (Win32Exception e)
            {
                Log.Scrivi("sistema", "errore", "Il microfono non risponde.", e.Message);
                lock (chiave) Stato("errore", "Il microfono non risponde. Controlla che sia collegato e permesso in Impostazioni di Windows, Privacy, Microfono.");
                return false;
            }
        }
        void ChiudiMic() { Microfono m; lock (chiave) { m = mic; mic = null; } if (m != null) m.Dispose(); }

        // ---------- per la pagina ----------

        public Dictionary<string, object> Pacco()
        {
            lock (chiave)
            {
                var t = Trovati(); var s = Scelto(); string dir = Motore.Cartella(P);
                var noti = dir == "" ? null : Motore.Noti(dir);
                return new Dictionary<string, object> {
                    { "modo", P.VoceModo }, { "scheda", P.VoceScheda }, { "stato", stato }, { "errore", errore }, { "dove", dispositivo },
                    { "sentito", sentito }, { "fatto", fatto }, { "ms", ms }, { "quando", quando == DateTime.MinValue ? 0 : Tempo.Ms(quando) },
                    { "modelli", t.Select(x => Path.GetFileName(x[0])).ToArray() }, { "file", t.Select(x => x[0]).ToArray() }, { "scelto", s == null ? "" : s[0] },
                    { "scarico", stato == "scarica" ? scarico.Pacco() : null }, { "peso", 1019142080 },
                    { "schede", noti == null ? new object[0] : noti.Select(x => (object)new[] { x.Sigla, x.Nome }).ToArray() } };
            }
        }
    }

    /// Microfono di Windows (winmm): 16 kHz, mono, 16 bit, a pezzi da 20 ms. Si apre solo quando serve.
    sealed class Microfono : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX { public short wFormatTag, nChannels; public int nSamplesPerSec, nAvgBytesPerSec; public short nBlockAlign, wBitsPerSample, cbSize; }
        [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr h, int dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveInStart(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveInReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveInClose(IntPtr h);
        const int Hdr = 48, Pezzo = 640, Quanti = 16;     // WAVEHDR a 64 bit; 20 ms; 320 ms di riserva
        IntPtr h; readonly IntPtr[] testa = new IntPtr[Quanti], dati = new IntPtr[Quanti];
        readonly AutoResetEvent pronto = new AutoResetEvent(false);
        Thread filo; volatile bool fine; Action<short[]> arriva;

        public static Microfono Apri(Action<short[]> arriva)
        {
            var m = new Microfono { arriva = arriva };
            var f = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = 16000, nAvgBytesPerSec = 32000, nBlockAlign = 2, wBitsPerSample = 16 };
            int e = waveInOpen(out m.h, -1, ref f, m.pronto.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x00050000);
            if (e != 0) throw new Win32Exception("waveInOpen " + e);
            for (int i = 0; i < Quanti; i++)
            {
                m.dati[i] = Marshal.AllocHGlobal(Pezzo); m.testa[i] = Marshal.AllocHGlobal(Hdr);
                for (int o = 0; o < Hdr; o += 4) Marshal.WriteInt32(m.testa[i], o, 0);
                Marshal.WriteIntPtr(m.testa[i], 0, m.dati[i]); Marshal.WriteInt32(m.testa[i], 8, Pezzo);
                waveInPrepareHeader(m.h, m.testa[i], Hdr); waveInAddBuffer(m.h, m.testa[i], Hdr);
            }
            m.filo = new Thread(m.Giro) { IsBackground = true, Name = "microfono" }; m.filo.Start();
            e = waveInStart(m.h);
            if (e != 0) { m.Dispose(); throw new Win32Exception("waveInStart " + e); }
            return m;
        }
        void Giro()
        {
            while (!fine)
            {
                pronto.WaitOne(100);
                for (int i = 0; i < Quanti && !fine; i++)
                {
                    if ((Marshal.ReadInt32(testa[i], 24) & 1) == 0) continue;      // WHDR_DONE
                    int n = Marshal.ReadInt32(testa[i], 12);
                    var b = new short[n / 2]; Marshal.Copy(dati[i], b, 0, b.Length);
                    Marshal.WriteInt32(testa[i], 24, Marshal.ReadInt32(testa[i], 24) & ~1);
                    waveInAddBuffer(h, testa[i], Hdr);
                    if (b.Length > 0) try { arriva(b); } catch (Exception) { }
                }
            }
        }
        public void Dispose()
        {
            if (fine) return;
            fine = true; pronto.Set();
            if (filo != null) filo.Join(2000);
            waveInReset(h);
            for (int i = 0; i < Quanti; i++) if (testa[i] != IntPtr.Zero) { waveInUnprepareHeader(h, testa[i], Hdr); Marshal.FreeHGlobal(testa[i]); Marshal.FreeHGlobal(dati[i]); }
            waveInClose(h); pronto.Dispose();
        }
    }

    /// Ctrl destro tenuto premuto. Se mentre lo tieni premi un altro tasto (una scorciatoia come Ctrl+C) non vale.
    sealed class Tasto : IDisposable
    {
        delegate IntPtr Gancio(int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Gancio f, IntPtr mod, uint filo);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string nome);
        readonly Gancio proc; readonly IntPtr h; readonly Action giu; readonly Action<bool> su;
        readonly BlockingCollection<Action> fila = new BlockingCollection<Action>();   // premere e lasciare, uno dopo l'altro
        bool tenuto, altro;

        public Tasto(Action giu, Action<bool> su)
        {
            this.giu = giu; this.su = su; proc = Chiamato;
            h = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);         // WH_KEYBOARD_LL, nel filo della finestra
            if (h == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            new Thread(() => { foreach (var a in fila.GetConsumingEnumerable()) try { a(); } catch (Exception) { } }) { IsBackground = true, Name = "tasto-voce" }.Start();
        }
        IntPtr Chiamato(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0)
            {
                int vk = Marshal.ReadInt32(l), flag = Marshal.ReadInt32(l, 8);
                // i tasti mandati da un programma non contano, tranne Ctrl destro: Zanmato non lo manda mai, e così funziona anche
                // con un tasto del mouse o della tastiera rimappato su Ctrl destro
                bool scritto = (flag & 0x10) != 0 && vk != 0xA3, giuTasto = w == (IntPtr)0x100 || w == (IntPtr)0x104;
                if (!scritto)
                {
                    if (vk == 0xA3)
                    {
                        if (giuTasto && !tenuto) { tenuto = true; altro = false; fila.Add(giu); }
                        else if (!giuTasto && tenuto) { tenuto = false; bool a = altro; fila.Add(() => su(a)); }
                    }
                    else if (giuTasto && tenuto) altro = true;
                }
            }
            return CallNextHookEx(h, code, w, l);
        }
        public void Dispose() { UnhookWindowsHookEx(h); fila.CompleteAdding(); }
    }

    /// Tasti, rotellina e testo mandati a Windows come se li usasse la persona. Non arrivano ai programmi aperti come amministratore.
    static class Tastiera
    {
        [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] struct UNIONE { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint tipo; public UNIONE u; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] i, int size);

        static void Manda(List<INPUT> l)
        {
            if (l.Count == 0) return;
            if (SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(INPUT))) != l.Count) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        static INPUT Tasto(ushort vk, bool su)
        {
            bool esteso = (vk >= 0x21 && vk <= 0x28) || vk == 0x2D || vk == 0x2E || vk == 0x5B;
            return new INPUT { tipo = 1, u = new UNIONE { ki = new KEYBDINPUT { vk = vk, flags = (su ? 2u : 0u) | (esteso ? 1u : 0u) } } };
        }
        public static void Premi(ushort[] tasti)
        {
            var l = new List<INPUT>();
            foreach (var k in tasti) l.Add(Tasto(k, false));
            for (int i = tasti.Length - 1; i >= 0; i--) l.Add(Tasto(tasti[i], true));
            Manda(l);
        }
        public static void Scrivi(string testo)
        {
            var l = new List<INPUT>();
            foreach (char c in testo)
                for (int su = 0; su < 2; su++)
                    l.Add(new INPUT { tipo = 1, u = new UNIONE { ki = new KEYBDINPUT { scan = c, flags = 4u | (su == 1 ? 2u : 0u) } } });   // KEYEVENTF_UNICODE
            Manda(l);
        }
        public static void Rotella(int scatti)
        {
            Manda(new List<INPUT> { new INPUT { tipo = 0, u = new UNIONE { mi = new MOUSEINPUT { data = unchecked((uint)(-scatti * 120)), flags = 0x0800 } } } });
        }
        public static void Esegui(Comando c)
        {
            switch (c.Cosa)
            {
                case "apri": if (Negozio.Dentro && File.Exists(c.Bersaglio)) Process.Start("explorer.exe", "\"" + c.Bersaglio + "\"");      // aperto da qui starebbe dentro il pacchetto, con una copia nascosta dei suoi dati
                    else Process.Start(new ProcessStartInfo(c.Bersaglio) { UseShellExecute = true }); break;
                case "scorri": Rotella(c.Scatti); break;
                case "tasti": Premi(c.Tasti); break;
                case "scrivi": Scrivi(c.Bersaglio); break;
            }
        }
    }

    /// Un lavoro di Windows: quando Zanmato si chiude, anche per un guasto, il motore della voce si chiude con lui.
    static class Lavoro
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr a, string nome);
        [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int classe, IntPtr info, int size);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr proc);
        public static void Lega(ref IntPtr job, Process q)
        {
            if (job == IntPtr.Zero)
            {
                job = CreateJobObject(IntPtr.Zero, null);
                // JOBOBJECT_EXTENDED_LIMIT_INFORMATION a 64 bit: 144 byte; LimitFlags a 16 = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                var info = Marshal.AllocHGlobal(144);
                for (int o = 0; o < 144; o += 4) Marshal.WriteInt32(info, o, 0);
                Marshal.WriteInt32(info, 16, 0x2000);
                SetInformationJobObject(job, 9, info, 144);
                Marshal.FreeHGlobal(info);
            }
            AssignProcessToJobObject(job, q.Handle);
        }
    }
}

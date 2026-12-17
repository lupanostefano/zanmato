// Un modello alla volta. Le prove sono richieste esplicitamente, senza eseguire strumenti.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Collections.Generic;

namespace Zanmato
{
    partial class Gestore
    {
        public readonly HuggingFace Hub;
        volatile object esitoHub;
        int stopHub;  // OFF durante il download annulla anche la prova ancora in attesa.

        void StatoHub(string fase, string messaggio, Modello m = null, bool immagini = false, bool strumenti = false)
        {
            esitoHub = new { fase, messaggio, id = m == null ? "" : m.Id, immagini, strumenti };
            sveglia.Set();
        }

        public void CercaHub(string q, string repo, string ordine)
        {
            if (Volatile.Read(ref scaricamento) != 0) return;
            esitoHub = null;
            Hub.Cerca(q, repo, ordine);
        }

        public void DaHub(object richiesta)
        {
            var scelta = Hub.Scegli(Json.Testo(richiesta, "giro"), Json.Testo(richiesta, "nome"), Json.Testo(richiesta, "occhi"));
            if (Volatile.Read(ref scaricamento) != 0) return;
            if (scelta == null) { StatoHub("errore", "La scelta è cambiata. Riapri i file del modello."); return; }
            if (Interlocked.CompareExchange(ref scaricamento, 1, 0) != 0) return;
            int iniziale = Volatile.Read(ref stopHub);
            bool collega = Json.Si(richiesta, "collega"), verifica = collega || Json.Si(richiesta, "verifica");
            StatoHub("download", "Preparo i file…");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                bool affidato = false;
                var voce = Log.Scrivi("modelli", "corso", "Scarico " + scelta.modello.nome + " da Hugging Face.", scelta.repo.id + " @ " + scelta.repo.revisione);
                try
                {
                    // Riutilizzo i download del catalogo solo dopo la verifica delle impronte.
                    string d = P.CartellaGguf;
                    if (!File.Exists(Path.Combine(d, scelta.modello.nome))) d = Path.Combine(d, "hf-" + scelta.repo.revisione.Substring(0, 16));
                    if (Directory.Exists(d) && (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) throw new IOException();
                    foreach (var x in new[] { scelta.modello, scelta.occhi }.Where(x => x != null))
                    {
                        string f = Path.Combine(d, x.nome);
                        foreach (var n in new[] { f, f + ".parte" })
                            if (File.Exists(n) && (File.GetAttributes(n) & FileAttributes.ReparsePoint) != 0) throw new IOException();
                    }
                    var percorsi = scarico.Prendi(scelta.Voce(), d);
                    if (percorsi == null)
                    {
                        bool stop = scarico.Errore == "";
                        string e = stop ? "Scaricamento fermato. Puoi riprenderlo." : scarico.Errore;
                        Log.Cambia(voce, stop ? "info" : "errore", e); StatoHub(stop ? "pausa" : "errore", e); return;
                    }
                    string file = percorsi[0], occhi = percorsi.Length == 2 ? percorsi[1] : "";
                    if (scelta.repo.tipo != "chat")
                    {
                        Log.Cambia(voce, "ok", "File verificati.", d);
                        StatoHub("fatto", "File verificati. Non è un modello di chat: resta nella cartella dei modelli, Zanmato non lo accende e non lo collega a OpenCode.");
                        return;
                    }
                    if (!Gguf.Conversa(file) || (occhi != "" && !Gguf.Proiettore(occhi)))
                    {
                        const string msg = "Formato non riconosciuto per la chat o le immagini. Scegli un altro file.";
                        Log.Cambia(voce, "errore", msg); StatoHub("errore", msg); return;
                    }
                    StatoHub("prepara", "Aggiungo il modello…");
                    for (int i = 0; i < 3000 && occupato != 0 && !fine; i++) Thread.Sleep(100);
                    if (fine) return;
                    affidato = Esegui("L'aggiunta del modello", () =>
                    {
                        try
                        {
                            LeggiElenco();
                            Func<Modello, bool> stesso = x => string.Equals(x.File.Replace('/', '\\'), file, StringComparison.OrdinalIgnoreCase);
                            var m = elenco.FirstOrDefault(stesso);
                            if (m == null)
                            {
                                var t = new Modelli.Trovato { File = file, Id = Path.GetFileNameWithoutExtension(file), Occhi = occhi };
                                Aggiungi(new List<Modelli.Trovato> { t }, voce);
                                m = elenco.FirstOrDefault(stesso);
                            }
                            else Log.Cambia(voce, "ok", "Il modello è già in elenco.");
                            if (m == null) throw new IOException();
                            if (occhi != "" && !string.Equals(Tweak.Riga(m, "mmproj", null), occhi, StringComparison.OrdinalIgnoreCase))
                            {
                                StatoHub("errore", "Questo modello ha una configurazione diversa. Controllala in Modelli."); return;
                            }
                            if (!verifica) { StatoHub("fatto", "File verificati. Il modello è in elenco.", m); return; }
                            if (annullato || inSpegnimento || iniziale != Volatile.Read(ref stopHub))
                            {
                                StatoHub("errore", "Prova interrotta. OpenCode è rimasto invariato."); return;
                            }
                            VerificaHub(m, collega);
                        }
                        catch (Exception e) { ErroreHub(voce, e); }
                        finally { Interlocked.Exchange(ref scaricamento, 0); sveglia.Set(); }
                    });
                    if (!affidato) throw new IOException();
                }
                catch (Exception e) { ErroreHub(voce, e); }
                finally { if (!affidato) { Interlocked.Exchange(ref scaricamento, 0); sveglia.Set(); } }
            });
        }

        void ErroreHub(Voce voce, Exception e)
        {
            const string msg = "Operazione interrotta. Controlla il registro e riprova.";
            Log.Cambia(voce, "errore", msg, e.Message); StatoHub("errore", msg);
        }

        object RispostaHub(Modello m, object contenuto, bool strumento)
        {
            if (fine || annullato || IdCaricato() != m.Id) return null;
            var dati = new Dictionary<string, object> {
                { "model", m.Id }, { "messages", new[] { new { role = "user", content = contenuto } } },
                { "temperature", 0 }, { "max_tokens", 128 }
            };
            if (strumento)
                dati["tools"] = new[] { new { type = "function", function = new { name = "test_zanmato", description = "Return the current test status", parameters = new { type = "object", properties = new object() } } } };
            int codice;
            string r = Chiama("POST", "/v1/chat/completions", Json.Scrivi(dati), 120000, out codice);
            lunga = null;
            return codice != 200 ? null : Json.Val(Json.Lista(Json.Val(Json.Leggi(r), "choices")).FirstOrDefault(), "message");
        }

        void VerificaHub(Modello m, bool collega)
        {
            string attivo = IdCaricato();
            if (!Diretto || (Stato != "acceso" && Stato != "spento") || (attivo != "" && attivo != m.Id) || StaRispondendo())
            {
                StatoHub("errore", "Modello in elenco. Per la prova libera il motore locale e riprova."); return;
            }
            StatoHub("prova", "Accendo e provo la chat…");
            if (Stato == "spento" && !annullato && !inSpegnimento) FaiAccendi(m.Id);
            if (Stato != "acceso" || !FaiCarica(m.Id) || string.IsNullOrWhiteSpace(Json.Testo(RispostaHub(m, "Reply with the word hello.", false), "content")))
            {
                StatoHub("errore", "Chat non verificata. Controlla il registro. OpenCode è rimasto invariato."); return;
            }
            bool immagini = false;
            if (m.Vista)
            {
                StatoHub("prova", "Provo una piccola immagine…");
                using (var foto = new Bitmap(224, 224))
                using (var s = new MemoryStream())
                {
                    using (var g = Graphics.FromImage(foto)) g.Clear(Color.Red);
                    foto.Save(s, System.Drawing.Imaging.ImageFormat.Png);
                    var parti = new object[] { new { type = "text", text = "Which color fills this image? One word." },
                        new { type = "image_url", image_url = new { url = "data:image/png;base64," + Convert.ToBase64String(s.ToArray()) } } };
                    immagini = System.Text.RegularExpressions.Regex.IsMatch(Json.Testo(RispostaHub(m, parti, false), "content"), @"(?i)\bred\b");
                }
            }
            StatoHub("prova", "Controllo la richiesta di strumenti…");
            var risposta = RispostaHub(m, "Call test_zanmato now to check the status. Do not write a message.", true);
            var funzione = Json.Val(Json.Lista(Json.Val(risposta, "tool_calls")).FirstOrDefault(), "function");
            bool strumenti = Json.Testo(funzione, "name") == "test_zanmato" && Json.Leggi(Json.Testo(funzione, "arguments")) is Dictionary<string, object>;
            if (fine || annullato || IdCaricato() != m.Id) { StatoHub("errore", "Prova interrotta. OpenCode è rimasto invariato."); return; }
            string messaggio = "La chat risponde.";
            if (collega)
            {
                string copia;
                var opzioni = new Dictionary<string, object> { { "immagini", immagini }, { "strumenti", strumenti } };
                string fatto = opencode.Cambia("daHub:" + m.Id, opzioni, elenco, out copia);
                if (fatto != "") messaggio = "Modello aggiunto a OpenCode.";
                else if (opencode.ChiaveDi(m.Id, elenco, true) != "") messaggio = "Modello già presente in OpenCode. Impostazioni conservate.";
                else { StatoHub("errore", "Chat verificata. Controlla la configurazione nella scheda Harness."); return; }
                Log.Scrivi("sistema", "ok", messaggio, copia);
            }
            StatoHub("verificato", messaggio, m, immagini, strumenti);
        }
    }
}

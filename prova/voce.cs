// Prove della voce. Senza argomenti: solo le frasi scritte, niente rete, niente microfono.
// Con -Modelli e -Wav (voce.ps1): avvia il motore della voce vero e gli fa ascoltare i file WAV, misurando i tempi.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Zanmato;

class ProvaVoce
{
    static int sbagli;
    static void Ok(bool va, string cosa)
    {
        Console.WriteLine((va ? "OK " : "NO ") + cosa);
        if (!va) sbagli++;
    }
    static string Esito(Comando c)
    {
        if (c == null) return "-";
        if (c.Cosa == "tasti") return "tasti:" + string.Join("+", c.Tasti.Select(x => x.ToString("X2")));
        if (c.Cosa == "scorri") return "scorri:" + c.Scatti;
        return c.Cosa + ":" + c.Bersaglio;
    }

    static readonly string[][] Frasi = {
        new[] { "Apri il blocco note.", "apri:notepad.exe" },
        new[] { "Ehi Zanmato, per favore apri YouTube.", "apri:https://www.youtube.com" },
        new[] { "apri la calcolatrice", "apri:calc.exe" },
        new[] { "Apri google punto it", "apri:https://google.it" },
        new[] { "Open Notepad", "apri:notepad.exe" },
        new[] { "Scorri giù.", "scorri:5" },
        new[] { "Scorri su di tre", "scorri:-3" },
        new[] { "scorri giù tanto", "scorri:15" },
        new[] { "Scroll down by two", "scorri:2" },
        new[] { "Scendi.", "scorri:5" },
        new[] { "Vai giù di tre", "scorri:3" },
        new[] { "Sali tanto", "scorri:-15" },
        new[] { "Più su", "scorri:-5" },
        new[] { "Sali sul treno", "-" },
        new[] { "Nuova scheda.", "tasti:11+54" },
        new[] { "New tab", "tasti:11+54" },
        new[] { "Premi invio.", "tasti:0D" },
        new[] { "Premiumvio.", "tasti:0D" },
        new[] { "Press enter", "tasti:0D" },
        new[] { "Copia.", "tasti:11+43" },
        new[] { "Abbassa il volume.", "tasti:AE" },
        new[] { "Torna indietro", "tasti:12+25" },
        new[] { "Chiudi finestra", "tasti:12+73" },
        new[] { "Scrivi ciao Stefano.", "scrivi:ciao Stefano" },
        new[] { "Per favore scrivi Ciao a tutti", "scrivi:Ciao a tutti" },
        new[] { "Type hello world", "scrivi:hello world" },
        new[] { "Per favore apri le impostazioni.", "apri:ms-settings:" },
        new[] { "Aggiungi un test per la funzione di login e controlla gli errori.", "-" },
        new[] { "Che bella giornata oggi.", "-" },
        new[] { "Salvo.", "-" },
        new[] { "Apri pippo", "-" },
        new[] { "Premi il tasto fantasma", "-" },
    };

    static int Main(string[] a)
    {
        Lingua.Scegli("it");
        foreach (var f in Frasi) { string e = Esito(Comandi.Trova(f[0])); Ok(e == f[1], f[0] + " -> " + e); }
        // con il microfono sempre aperto: solo i comandi che non cancellano nulla
        Ok(Comandi.Trova("scorri giù").Sicuro && Comandi.Trova("apri youtube").Sicuro && Comandi.Trova("copia").Sicuro, "sicuri: scorri, apri, copia");
        Ok(!Comandi.Trova("chiudi finestra").Sicuro && !Comandi.Trova("incolla").Sicuro && !Comandi.Trova("premi invio").Sicuro && !Comandi.Trova("scrivi ciao").Sicuro, "non sicuri: chiudi, incolla, invio, scrivi");
        Ok(Comandi.Trova("Premiumvio").Sentito == "premiumvio", "la frase corretta resta segnata");
        Ok(Comandi.Somiglianza("premiinvio", "premiinvio") == 1, "somiglianza 1 sulle frasi uguali");

        // un modello voce sul disco non va proposto come modello di chat
        string cartella = Path.Combine(Path.GetTempPath(), "zanmato-gguf-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(cartella);
        try
        {
            Ok(Gguf.Conversa(Finto(Path.Combine(cartella, "chat.gguf"), "Qwen3 0.6B", null)), "un modello di chat è di chat");
            Ok(!Gguf.Conversa(Finto(Path.Combine(cartella, "voce.gguf"), "Qualcosa 1B", "automatic-speech-recognition")), "etichetta voce: non è di chat");
            Ok(!Gguf.Conversa(Finto(Path.Combine(cartella, "e.gguf"), "Qualcosa 1B", "sentence-similarity")), "etichetta embedding: non è di chat");
            Ok(!Gguf.Conversa(Finto(Path.Combine(cartella, "Qwen3-ASR-1.7B-Q8_0.gguf"), "Qwen3 ASR 1.7B", null)), "nome ASR: non è di chat");
            Ok(!Gguf.Conversa(Finto(Path.Combine(cartella, "x.gguf"), "bge-reranker-v2", null)), "nome reranker: non è di chat");
            Ok(Modelli.Cerca(cartella).Select(x => Path.GetFileName(x.File)).SequenceEqual(new[] { "chat.gguf" }), "nella cartella trova solo il modello di chat");
        }
        finally { foreach (var f in Directory.GetFiles(cartella)) File.Delete(f); Directory.Delete(cartella); }

        if (a.Length >= 2) Motore(a[0], a[1], a.Length > 2 ? a[2] : "", a.Length > 3 ? a[3] : "");
        Console.WriteLine(sbagli == 0 ? "Tutto bene." : sbagli + " prove non riuscite.");
        return sbagli == 0 ? 0 : 1;
    }

    // nome del file -> esito atteso (i file li crea voce.ps1 con la voce di Windows)
    static readonly Dictionary<string, string> Attesi = new Dictionary<string, string> {
        { "01-blocco", "apri:notepad.exe" }, { "02-scorri", "scorri:5" }, { "03-scheda", "tasti:11+54" }, { "04-youtube", "apri:https://www.youtube.com" },
        { "05-invio", "tasti:0D" }, { "06-copia", "tasti:11+43" }, { "07-calc", "apri:calc.exe" }, { "08-volume", "tasti:AE" },
        { "09-detta", "-" }, { "10-scrivi", "scrivi:ciao Stefano" }, { "11-cortesia", "apri:ms-settings:" }, { "12-niente", "-" } };

    static string Frase(string nome)
    {
        switch (nome)
        {
            case "01-blocco": return "Apri il blocco note"; case "02-scorri": return "Scorri giù"; case "03-scheda": return "Nuova scheda";
            case "04-youtube": return "Apri YouTube"; case "05-invio": return "Premi invio"; case "06-copia": return "Copia";
            case "07-calc": return "Apri la calcolatrice"; case "08-volume": return "Abbassa il volume"; case "10-scrivi": return "Scrivi ciao Stefano";
            case "11-cortesia": return "Per favore apri le impostazioni"; default: return "";
        }
    }
    static void Motore(string modelli, string wav, string motore, string scheda)
    {
        string dati = Path.Combine(Path.GetTempPath(), "zanmato-voce-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dati);
        string profilo = Path.Combine(dati, "profilo.json");
        File.WriteAllText(profilo, Json.Scrivi(new Dictionary<string, object> { { "Dati", dati }, { "CartellaGguf", modelli }, { "Motore", motore }, { "VoceScheda", scheda }, { "Porta", 24900 } }));
        var p = Profilo.Carica(profilo);
        var log = new Registro(Path.Combine(dati, "err.log"), Path.Combine(dati, "out.log"));
        var v = new Ascolto(p, log, () => { }, x => x());
        try
        {
            var t = Stopwatch.StartNew();
            string e = v.Prova();
            Ok(e == "", "motore della voce acceso su " + v.Dove + " in " + t.ElapsedMilliseconds + " ms" + (e == "" ? "" : ": " + e));
            if (e != "") { foreach (var r in log.Tutte()) Console.WriteLine("  " + Json.Scrivi(r)); return; }
            int giusti = 0, totale = 0; var tempi = new List<long>();
            foreach (var f in Directory.GetFiles(wav, "*.wav").OrderBy(x => x))
            {
                var pcm = Leggi(f);
                t.Restart(); string testo = v.Trascrivi(pcm); long ms = t.ElapsedMilliseconds; tempi.Add(ms);
                string esito = Esito(Comandi.Trova(testo)), atteso, nome = Path.GetFileNameWithoutExtension(f);
                bool conta = Attesi.TryGetValue(nome, out atteso); if (conta) { totale++; if (esito == atteso) giusti++; }
                Console.WriteLine((conta ? (esito == atteso ? "  sì " : "  no ") : "  -- ") + nome + ": «" + testo + "» -> " + esito + " · " + ms + " ms");
            }
            tempi.Sort();
            Console.WriteLine("Capite " + giusti + " su " + totale + ". Tempo per frase: mediana " + tempi[tempi.Count / 2] + " ms, massimo " + tempi.Last() + " ms.");
            Ok(totale > 0 && giusti * 12 >= totale * 10, "almeno 10 frasi su 12 capite");

            // microfono sempre aperto: mezzo secondo di silenzio, la frase, un secondo di silenzio
            Console.WriteLine("Microfono sempre aperto (tutti i comandi):");
            int presto = 0, eseguiti = 0, attesi = 0;
            foreach (var f in Directory.GetFiles(wav, "*.wav").OrderBy(x => x))
            {
                var pcm = Leggi(f); string nome = Path.GetFileNameWithoutExtension(f), atteso;
                var audio = new short[8000 + pcm.Length + 16000]; Array.Copy(pcm, 0, audio, 8000, pcm.Length);
                var visti = new List<string>(); int quando = -1;
                int voceFine = 0;   // dove finisce la voce, a pezzi da 20 ms come la sente Zanmato, più i 350 ms di pausa che chiudono la frase
                for (int i = 0; i + 320 <= audio.Length; i += 320) { double en = 0; for (int j = i; j < i + 320; j++) en += (double)audio[j] * audio[j]; if (Math.Sqrt(en / 320) > 400) voceFine = i + 320; }
                voceFine += 5600 - 320;
                v.Esegui = c => { visti.Add(Esito(c)); if (quando < 0) quando = v.Sentiti; if (!c.Sicuro && v.Sentiti < voceFine) presto++; };
                v.ProvaSempre(audio);
                Attesi.TryGetValue(nome, out atteso); var k = Comandi.Trova(Frase(nome));
                bool deve = k != null; if (deve) attesi++;
                if (deve && visti.Count == 1 && visti[0] == atteso) eseguiti++;
                int fine = 8000 + pcm.Length;
                Console.WriteLine("  " + nome + ": " + (visti.Count == 0 ? "niente" : string.Join(", ", visti) + " a " + (quando - 8000) / 16 + " ms dall'inizio della frase (il file dura " + pcm.Length / 16 + " ms)") + (deve ? "" : " · non doveva eseguire nulla"));
            }
            Console.WriteLine("Eseguiti " + eseguiti + " comandi su " + attesi + ".");
            Ok(presto == 0, "invio, incolla, scrivi: solo a frase finita");
            Ok(attesi > 0 && eseguiti * 10 >= attesi * 8, "almeno l'80% dei comandi eseguiti");
        }
        finally { v.Spegni(); }
    }

    /// Un GGUF minimo, senza pesi: solo le notizie che Zanmato legge.
    static string Finto(string f, string nome, string tag)
    {
        using (var w = new BinaryWriter(File.Create(f)))
        {
            Action<string> s = x => { var b = System.Text.Encoding.UTF8.GetBytes(x); w.Write((ulong)b.Length); w.Write(b); };
            w.Write(0x46554747u); w.Write(3u); w.Write(0UL); w.Write((ulong)(tag == null ? 4 : 5));
            s("general.architecture"); w.Write(8u); s("qwen3");
            s("general.name"); w.Write(8u); s(nome);
            s("qwen3.context_length"); w.Write(4u); w.Write(4096u);
            s("qwen3.block_count"); w.Write(4u); w.Write(28u);
            if (tag != null) { s("general.tags"); w.Write(9u); w.Write(8u); w.Write(2UL); s("text-generation-inference"); s(tag); }
        }
        return f;
    }

    /// PCM 16 bit mono 16 kHz da un WAV semplice.
    static short[] Leggi(string f)
    {
        var b = File.ReadAllBytes(f); int i = 12;
        while (i + 8 <= b.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(b, i, 4); int n = BitConverter.ToInt32(b, i + 4);
            if (id == "data") { var r = new short[Math.Min(n, b.Length - i - 8) / 2]; Buffer.BlockCopy(b, i + 8, r, 0, r.Length * 2); return r; }
            i += 8 + n + (n & 1);
        }
        throw new InvalidDataException(f);
    }
}

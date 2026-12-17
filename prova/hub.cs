// Prove senza rete e senza modelli. Eseguire con hub.ps1.
using System;
using System.Linq;
using System.Collections.Generic;
using Zanmato;

class ProvaHub
{
    static string rev = new string('a', 40), hash = new string('b', 64);
    static string modello = "test-Q4_K_M.gguf", occhi = "mmproj-test.gguf";
    static object File(string nome, string impronta = null, long peso = 12)
    {
        return new { rfilename = nome, size = peso, lfs = new { size = 12, sha256 = impronta ?? hash } };
    }
    static object Dati(params object[] file)
    {
        return Json.Leggi(Json.Scrivi(new { id = "esempio/Code-Chat", sha = rev, likes = 88,
            tags = new[] { "license:apache-2.0", "it" }, siblings = file }));
    }
    static void Ok(bool va, string cosa)
    {
        if (!va) throw new Exception(cosa);
        Console.WriteLine("OK " + cosa);
    }
    static void Main()
    {
        var dati = Dati(File(occhi), File(modello));
        var r = HuggingFace.Descrivi(dati);
        Ok(r.piace == 88 && r.licenza == "apache-2.0" && r.lingue.Single() == "it" && r.chat && r.codice && r.immagini && r.varianti == 1, "filtri e numero di varianti");
        var v = HuggingFace.Varianti(dati, r);
        var s = new HuggingFace.Scelta { repo = r, modello = v.Single(x => !x.adattatore), occhi = v.Single(x => x.adattatore) };
        var file = Json.Lista(Json.Val(Json.Leggi(Json.Scrivi(s.Voce())), "file"));
        Ok(file.Length == 2 && file.Select(x => Json.Testo(x, "url")).SequenceEqual(new[] { modello, occhi }.Select(x => "https://huggingface.co/" + r.id + "/resolve/" + rev + "/" + x)), "modello e adattatore della stessa revisione");
        foreach (var nome in new[] { "../modello.gguf", @"a\b.gguf", "C:modello.gguf", "NUL.gguf", "COM1.x.gguf", "a-00001-of-00002.gguf", "a-lora.gguf", "a.gguf.exe", "a\n.gguf", occhi })
            Ok(HuggingFace.Descrivi(Dati(File(nome))) == null, "escluso " + nome.Replace("\n","LF"));
        Ok(!HuggingFace.Varianti(Dati(File(modello, "xxx"), File("x.gguf", hash, 14)), r).Any(), "impronta o dimensione errata");
        Ok(!HuggingFace.Varianti(Dati(File(modello), File(modello.ToUpperInvariant())), r).Any(), "collisione Windows");
        foreach (var campo in new[] { "private", "disabled", "gated", "id", "sha" })
        {
            var d = Json.Ogg(Dati(File(modello)));
            d[campo] = campo == "gated" ? (object)"auto" : campo == "id" ? (object)"../altro" : true;
            Ok(HuggingFace.Descrivi(d) == null && !HuggingFace.Varianti(d, r).Any(), "rifiuto " + campo);
        }
        foreach (var altro in new[] { "Qwen/Qwen3-Embedding-0.6B-GGUF", "ggml-org/Qwen3-Reranker-0.6B-Q8_0-GGUF", "handy-computer/Qwen3-ASR-0.6B-gguf" })
        {
            var d = Json.Ogg(Dati(File(modello))); d["id"] = altro;
            Ok(HuggingFace.Descrivi(d) == null, "non chatta: " + altro);
        }
        var voce = Json.Ogg(Dati(File(modello))); voce["pipeline_tag"] = "automatic-speech-recognition";
        Ok(HuggingFace.Descrivi(voce) == null, "non chatta: compito dichiarato");
        var chat = Json.Ogg(Dati(File(modello))); chat["pipeline_tag"] = "text-generation";
        Ok(HuggingFace.Descrivi(chat) != null, "chat con compito dichiarato");
        var hub = new HuggingFace(delegate {});
        hub.Cerca("test\nerrato", "", "");
        Ok(Json.Testo(Json.Leggi(Json.Scrivi(hub.Pacco())), "errore") != "" && hub.Scegli("0", modello, "") == null, "ricerca non valida e scelta scaduta");
    }
}

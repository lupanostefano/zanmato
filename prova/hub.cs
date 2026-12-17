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
        Ok(r.tipo == "chat", "categoria chat");
        var casi = new Dictionary<string, string> { { "Qwen/Qwen3-Embedding-0.6B-GGUF", "embedding" }, { "ggml-org/Qwen3-Reranker-0.6B-Q8_0-GGUF", "reranker" },
            { "handy-computer/Qwen3-ASR-0.6B-gguf", "voce" }, { "esempio/Coder-7B-GGUF", "chat" } };
        foreach (var c in casi)
        {
            var d = Json.Ogg(Dati(File(modello))); d["id"] = c.Key;
            var x = HuggingFace.Descrivi(d);
            Ok(x != null && x.tipo == c.Value, "categoria " + c.Value + ": " + c.Key);
        }
        foreach (var c in new Dictionary<string, string> { { "automatic-speech-recognition", "voce" }, { "feature-extraction", "embedding" }, { "text-ranking", "reranker" }, { "text-generation", "chat" } })
        {
            var d = Json.Ogg(Dati(File(modello))); d["pipeline_tag"] = c.Key;
            Ok(HuggingFace.Descrivi(d).tipo == c.Value, "compito dichiarato " + c.Key);
        }
        var tts = Json.Ogg(Dati(File(modello))); tts["pipeline_tag"] = "text-to-speech";
        Ok(HuggingFace.Descrivi(tts) == null, "sintesi vocale esclusa");
        var hub = new HuggingFace(delegate {});
        hub.Cerca("test\nerrato", "", "");
        Ok(Json.Testo(Json.Leggi(Json.Scrivi(hub.Pacco())), "errore") != "" && hub.Scegli("0", modello, "") == null, "ricerca non valida e scelta scaduta");
    }
}

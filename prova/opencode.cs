// Zanmato trova OpenCode installato davvero? Guarda soltanto. La prova completa, su una macchina pulita, è in .github/workflows/opencode.yml.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Zanmato;

class ProvaOpenCode
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false); string dati = a[0]; Directory.CreateDirectory(dati);
        File.WriteAllText(Path.Combine(dati, "p.json"), Json.Scrivi(new { Nome = "opencode", Dati = dati, OpenCode = Path.Combine(dati, "oc") }));
        var o = new OpenCode(Profilo.Carica(Path.Combine(dati, "p.json"))); Dictionary<string, object> r = null;
        for (int i = 0; i < 350 && r == null; i++) { r = o.Pacco(new List<Modello>()); if (r == null) Thread.Sleep(100); }
        Console.WriteLine(r == null ? "non trovato" : "trovato " + Json.Testo(r, "versione") + (Json.Si(r, "subito") ? " due" : ""));
        return 0;
    }
}

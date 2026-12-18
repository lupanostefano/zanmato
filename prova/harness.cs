// Prova vera con i programmi veri (Claude Code, Codex, Copilot CLI, Pi) e un llama.cpp acceso: si fa a mano, non nel CI.
// Comandi da tastiera: pacco K · cambia K VOCE VALORE · prova K · esegui K CARTELLA ARGOMENTI · fine
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Zanmato;

class ProvaHarness
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false); var p = Profilo.Carica(a[0]); var l = Configurazione.Leggi(p.Modelli); new OpenCode(p); var h = new Altri(p, () => l, e => Console.WriteLine("GUASTO " + e));
        for (int i = 0; i < 400 && (h.Trovati().Length == 0 || h.Mancano().Length + h.Trovati().Length == 0); i++) Thread.Sleep(50);
        while (h.Mancano().Length == 0 && h.Trovati().Length < 4) Thread.Sleep(50);
        Console.WriteLine("trovati " + string.Join(", ", h.Trovati().Select(x => x[1]).ToArray())); h.Cura(); string r;
        while ((r = Console.ReadLine()) != null && r != "fine")
        {
            var x = r.Split(new[] { ' ' }, 4); if (x.Length < 2) continue; var t = Stopwatch.StartNew(); Console.WriteLine("\n### " + r);
            if (x[0] == "pacco") Console.WriteLine(Json.Scrivi(h.Pacco(x[1])));
            else if (x[0] == "cambia") { object v = x[3] == "si" ? true : x[3] == "no" ? (object)false : x[3]; Console.WriteLine("=> " + h.Cambia(x[1], x[2], v) + " | " + Json.Testo(h.Pacco(x[1]), "guasto")); }
            else if (x[0] == "prova") { string no = h.Prova(x[1]); Console.WriteLine(no == "" ? "RIUSCITA" : "NON RIUSCITA: " + no); }
            else if (x[0] == "esegui")
            {
                h.Cura();
                var i = new ProcessStartInfo("cmd.exe", "/d /s /c \"\"" + h.Comando(x[1]) + "\" " + x[3] + "\"") { UseShellExecute = false, WorkingDirectory = x[2], RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
                using (var q = Process.Start(i)) { q.OutputDataReceived += (_, e) => { if (e.Data != null) Console.WriteLine(e.Data); }; q.ErrorDataReceived += (_, e) => { if (e.Data != null) Console.WriteLine("! " + e.Data); }; q.StandardInput.Close(); q.BeginOutputReadLine(); q.BeginErrorReadLine(); if (!q.WaitForExit(400000)) { Process.Start(new ProcessStartInfo("taskkill.exe", "/t /f /pid " + q.Id) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(); Console.WriteLine("TEMPO SCADUTO"); } else q.WaitForExit(); }
            }
            Console.WriteLine("(" + t.Elapsed.TotalSeconds.ToString("0.0") + " s)");
        }
        h.Ferma(); return 0;
    }
}

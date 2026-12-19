// Zanmato preso dal Microsoft Store: gli aggiornamenti li dà lo Store, i dati stanno nella cartella del pacchetto, l'apertura con Windows passa dalle sue regole.
// Le classi di Windows si cercano per nome: così il programma si compila senza l'SDK e gira uguale anche fuori dallo Store.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Zanmato
{
    static class Negozio
    {
        public const string Id = "9PDPFZQJMQQV", Compito = "ZanmatoAvvio";
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int GetCurrentPackageFamilyName(ref int lungo, StringBuilder nome);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern int RegisterApplicationRestart(string riga, int quando);

        static readonly string famiglia = Famiglia();
        static string Famiglia()
        {
            var t = new StringBuilder(260); int n = t.Capacity;
            return GetCurrentPackageFamilyName(ref n, t) == 0 ? t.ToString() : "";      // fuori da un pacchetto risponde 15700
        }
        public static bool Dentro { get { return famiglia != ""; } }

        /// La cartella dei dati che Windows dà al pacchetto. Scrivere altrove in AppData finirebbe in una copia nascosta.
        public static string Dati { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", famiglia, "LocalState"); } }

        /// Se lo Store chiude Zanmato per aggiornarlo, Windows lo riapre, senza mostrare la finestra.
        public static void RiapriDopoAggiornamento(bool zitto = true) { if (Dentro) RegisterApplicationRestart(zitto ? "--silenzioso" : "", 1 | 2 | 8); }      // non dopo un guasto, un blocco o un riavvio del PC

        // ---------- versioni nuove ----------
        // Windows non sostituisce un programma aperto, e Zanmato sta sempre accanto all'orologio: quindi è lui a chiedere allo Store.

        // solo per il collaudo: finge una versione nuova, e mentre «installa» aspetta che la metta la prova
        static readonly bool finta = Environment.GetEnvironmentVariable("ZANMATO_PROVA_NOVITA") == "store";

        static Type Bottega(string nome) { return Type.GetType("Windows.Services.Store." + nome + ", Windows.Services, ContentType=WindowsRuntime", true); }
        static object Cassa() { return Bottega("StoreContext").GetMethod("GetDefault").Invoke(null, null); }
        static Type Elenco { get { return typeof(IReadOnlyList<>).MakeGenericType(Bottega("StorePackageUpdate")); } }

        /// Le novità che lo Store ha per Zanmato, da ridare a Prendi. null = nessuna. «versione» resta vuota se lo Store non la dice.
        public static object Cerca(out string versione)
        {
            versione = ""; if (finta) return finta; var c = Cassa();
            var r = Attendi(c.GetType().GetMethod("GetAppAndOptionalStorePackageUpdatesAsync").Invoke(c, null), 120, "IAsyncOperation`1", Elenco);
            if (Convert.ToInt32(typeof(IReadOnlyCollection<>).MakeGenericType(Bottega("StorePackageUpdate")).GetProperty("Count").GetValue(r, null)) == 0) return null;
            var pacco = Bottega("StorePackageUpdate").GetProperty("Package").GetValue(Elenco.GetProperty("Item").GetValue(r, new object[] { 0 }), null);
            var id = pacco.GetType().GetProperty("Id").GetValue(pacco, null); var v = id.GetType().GetProperty("Version").GetValue(id, null); var t = v.GetType();
            versione = t.GetField("Major").GetValue(v) + "." + t.GetField("Minor").GetValue(v) + "." + t.GetField("Build").GetValue(v);
            return r;
        }
        /// false = l'utente ha spento gli aggiornamenti automatici dello Store, o la rete è a consumo.
        public static bool DaSolo { get { if (finta) return true; var c = Cassa(); return (bool)c.GetType().GetProperty("CanSilentlyDownloadStorePackageUpdates").GetValue(c, null); } }
        /// Scarica e installa. Se riesce, Windows chiude Zanmato: qui si torna solo quando non è andata.
        public static bool Prendi(object novita, string dati, bool zitto)
        {
            // Windows non sempre lo riapre: ci pensa un aiutante, che sta fuori dal pacchetto e quindi non viene chiuso
            File.WriteAllText(Path.Combine(dati, "riaperto.txt"), zitto ? "zitto" : ""); RiapriDopoAggiornamento(zitto); bool fatto = false;
            string fai = "Wait-Process -Id " + Process.GetCurrentProcess().Id + " -ErrorAction SilentlyContinue; for ($i = 0; $i -lt 60; $i++) { Start-Sleep 5; if (Get-Process Zanmato -ErrorAction SilentlyContinue) { break }; if ($i -ge 2) { Start-Process 'shell:AppsFolder\\" + famiglia + "!Zanmato' -ErrorAction SilentlyContinue } }";
            using (var aiuto = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -NonInteractive -Command \"" + fai + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory }))
                try { return fatto = Prendi(novita); }
                finally { if (!fatto) { if (!aiuto.HasExited) aiuto.Kill(); RiapriDopoAggiornamento(); File.Delete(Path.Combine(dati, "riaperto.txt")); } }
        }
        /// Riaperto dopo un aggiornamento fatto da solo: resto icona.
        public static bool Zitto(string dati)
        {
            string f = Path.Combine(dati, "riaperto.txt"); if (!Dentro || !File.Exists(f)) return false;
            bool si = File.ReadAllText(f) == "zitto" && (DateTime.Now - File.GetLastWriteTime(f)).TotalMinutes < 60; File.Delete(f); return si;
        }
        static bool Prendi(object novita)
        {
            if (finta) { Thread.Sleep(600000); return false; }
            var c = Cassa(); var esito = Bottega("StorePackageUpdateResult");
            var r = Attendi(c.GetType().GetMethod("TrySilentDownloadAndInstallStorePackageUpdatesAsync").Invoke(c, new[] { novita }), 3600, "IAsyncOperationWithProgress`2", esito, Bottega("StorePackageUpdateStatus"));
            return Convert.ToInt32(esito.GetProperty("OverallState").GetValue(r, null)) == 3;
        }

        // ---------- apertura con Windows ----------

        static Type Tipo(string nome) { return Type.GetType(nome + ", Windows.ApplicationModel, ContentType=WindowsRuntime", true); }
        /// Aspetta un'operazione di Windows e ne dà il risultato.
        static object Attendi(object op, Type esito) { return Attendi(op, 5, "IAsyncOperation`1", esito); }
        static object Attendi(object op, int secondi, string forma, params Type[] tipi)
        {
            var info = Type.GetType("Windows.Foundation.IAsyncInfo, Windows.Foundation, ContentType=WindowsRuntime", true); var stato = info.GetProperty("Status");
            for (int i = 0; i < secondi * 40 && Convert.ToInt32(stato.GetValue(op, null)) == 0; i++) Thread.Sleep(25);
            var t = Type.GetType("Windows.Foundation." + forma + ", Windows.Foundation, ContentType=WindowsRuntime", true).MakeGenericType(tipi);
            return t.GetMethod("GetResults").Invoke(op, null);
        }
        static object Avvio() { var t = Tipo("Windows.ApplicationModel.StartupTask"); return Attendi(t.GetMethod("GetAsync").Invoke(null, new object[] { Compito }), t); }
        static int StatoAvvio(object a) { return Convert.ToInt32(a.GetType().GetProperty("State").GetValue(a, null)); }      // 0 spento, 1 spento dall'utente, 2 acceso, 3 spento da una regola, 4 acceso da una regola

        public static bool AvvioAcceso { get { int s = StatoAvvio(Avvio()); return s == 2 || s == 4; } }
        /// false = Windows non lo permette: l'ha spento l'utente nelle Impostazioni e solo lì si riaccende.
        public static bool MettiAvvio(bool si)
        {
            var a = Avvio(); var t = a.GetType();
            if (!si) { t.GetMethod("Disable").Invoke(a, null); return true; }
            int s = Convert.ToInt32(Attendi(t.GetMethod("RequestEnableAsync").Invoke(a, null), Tipo("Windows.ApplicationModel.StartupTaskState"))); return s == 2 || s == 4;
        }
        /// Mi ha aperto Windows all'accesso? Allora resto solo icona.
        public static bool ApertoDaWindows()
        {
            if (!Dentro) return false;
            try { var e = Tipo("Windows.ApplicationModel.AppInstance").GetMethod("GetActivatedEventArgs").Invoke(null, null); if (e == null) return false;
                var i = Type.GetType("Windows.ApplicationModel.Activation.IActivatedEventArgs, Windows.ApplicationModel, ContentType=WindowsRuntime", true); return Convert.ToInt32(i.GetProperty("Kind").GetValue(e, null)) == 1020; }
            catch (TargetInvocationException) { return false; } catch (TypeLoadException) { return false; } catch (FileNotFoundException) { return false; }
        }
    }
}

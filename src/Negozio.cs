// Zanmato preso dal Microsoft Store: gli aggiornamenti li fa Windows, i dati stanno nella cartella del pacchetto, l'apertura con Windows passa dalle sue regole.
// Le classi di Windows si cercano per nome: così il programma si compila senza l'SDK e gira uguale anche fuori dallo Store.
using System;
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
        public static void RiapriDopoAggiornamento() { if (Dentro) RegisterApplicationRestart("--silenzioso", 1 | 2 | 8); }      // non dopo un guasto, un blocco o un riavvio del PC

        // ---------- apertura con Windows ----------

        static Type Tipo(string nome) { return Type.GetType(nome + ", Windows.ApplicationModel, ContentType=WindowsRuntime", true); }
        /// Aspetta un'operazione di Windows e ne dà il risultato.
        static object Attendi(object op, Type esito)
        {
            var info = Type.GetType("Windows.Foundation.IAsyncInfo, Windows.Foundation, ContentType=WindowsRuntime", true); var stato = info.GetProperty("Status");
            for (int i = 0; i < 200 && Convert.ToInt32(stato.GetValue(op, null)) == 0; i++) Thread.Sleep(25);
            var t = Type.GetType("Windows.Foundation.IAsyncOperation`1, Windows.Foundation, ContentType=WindowsRuntime", true).MakeGenericType(esito);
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

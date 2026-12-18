// Il motore: quale llama.cpp usare su questo PC e come avviarlo senza script.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Zanmato
{
    static class Motore
    {
        static readonly string Base = Path.Combine(Profilo.Radice, "motore");
        static bool? cuda;

        static bool Buona(string cartella) { return cartella != "" && File.Exists(Path.Combine(cartella, "llama-server.exe")); }
        public static string Di(string nome) { return Path.Combine(Base, nome); }
        public static bool CEgia(string nome) { return Buona(Di(nome)); }

        /// La cartella con llama-server.exe adatta a questo PC. Vuota se non ce n'è nessuna.
        public static string Cartella(Profilo p)
        {
            if (p.Motore == "cuda" || p.Motore == "vulkan") { if (CEgia(p.Motore)) return Di(p.Motore); }
            else if (Buona(p.Motore)) return p.Motore;
            if (CEgia("cuda") && (cuda ?? (cuda = Nvidia.VaConCuda())).Value) return Di("cuda");
            return CEgia("vulkan") ? Di("vulkan") : CEgia("cuda") ? Di("cuda") : "";
        }

        /// ffmpeg installato insieme a Zanmato: serve a llama.cpp per leggere i video.
        static string Ffmpeg { get { return Path.Combine(Profilo.Radice, "ffmpeg"); } }
        public static bool SenzaVideo;                        // vero quando llama.cpp lo avvia Zanmato e ffmpeg non c'è
        public static bool LeggeVideo()
        {
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
                try { if (d.Trim() != "" && File.Exists(Path.Combine(d.Trim().Trim('"'), "ffprobe.exe")) && File.Exists(Path.Combine(d.Trim().Trim('"'), "ffmpeg.exe"))) return true; } catch (ArgumentException) { }
            return false;
        }
        /// Quello che Zanmato porta con sé viene prima di quello che c'è nel PC. Vale per i programmi avviati da qui.
        public static void PreparaPercorsi()
        {
            string via = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var d in new[] { Path.Combine(Profilo.Radice, "node"), Ffmpeg }) if (Directory.Exists(d)) via = d + ";" + via;
            Environment.SetEnvironmentVariable("PATH", via);
            if (Environment.GetEnvironmentVariable("CUDA_DEVICE_ORDER") == null) Environment.SetEnvironmentVariable("CUDA_DEVICE_ORDER", "PCI_BUS_ID");   // stesso ordine in ogni programma
        }

        // ---------- schede viste dal motore ----------

        public class Dispositivo { public string Sigla, Nome; public double Totale; }
        static readonly Dictionary<string, List<Dispositivo>> visti = new Dictionary<string, List<Dispositivo>>();

        /// CUDA0, Vulkan1... -> nome della scheda come si vede nella pagina.
        public static List<Dispositivo> Dispositivi(string cartella, Action<ProcessStartInfo> prepara)
        {
            lock (visti)
            {
                List<Dispositivo> r;
                if (visti.TryGetValue(cartella, out r)) return r;
                r = new List<Dispositivo>();
                var schede = Schede.Leggi(); schede.Sort((a, b) => a.Bus.CompareTo(b.Bus));
                foreach (Match m in Regex.Matches(Chiedi(cartella, "--list-devices", prepara, 30000) ?? "", @"^\s*([A-Za-z]+\d+):\s+(.+?)\s+\((\d+) MiB", RegexOptions.Multiline))
                {
                    string nome = Nvidia.Corto(m.Groups[2].Value);
                    var s = schede.Find(x => x.Nome == nome && !r.Exists(y => y.Nome == x.Nome)) ?? schede.Find(x => (x.Nome == nome || x.Nome.StartsWith(nome + " #") || nome.StartsWith(x.Nome)) && !r.Exists(y => y.Nome == x.Nome));
                    r.Add(new Dispositivo { Sigla = m.Groups[1].Value, Nome = s != null ? s.Nome : nome, Totale = double.Parse(m.Groups[3].Value) / 1024 });
                }
                return visti[cartella] = r;
            }
        }
        /// Le schede già lette, senza aspettare llama-fit-params. null se non le ha ancora lette nessuno.
        public static List<Dispositivo> Noti(string cartella) { lock (visti) { List<Dispositivo> r; return visti.TryGetValue(cartella, out r) ? r : null; } }
        /// Una domanda a llama-fit-params, che non carica nulla. null se non risponde.
        public static string Chiedi(string cartella, string riga, Action<ProcessStartInfo> prepara, int attesa)
        {
            string exe = Path.Combine(cartella, "llama-fit-params.exe"); if (!File.Exists(exe)) return null;
            var i = new ProcessStartInfo(exe, riga) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = cartella };
            if (prepara != null) prepara(i);
            using (var q = Process.Start(i))
            {
                var uscita = q.StandardOutput.ReadToEndAsync(); q.ErrorDataReceived += (s, e) => { }; q.BeginErrorReadLine();
                if (!q.WaitForExit(attesa)) { try { q.Kill(); } catch (InvalidOperationException) { } return null; }
                return q.ExitCode == 0 ? uscita.Result : null;
            }
        }

        // ---------- avvio diretto ----------

        public static string Argomenti(Profilo p)
        {
            return "--host 127.0.0.1 --port " + p.Porta + " --models-preset \"" + p.Modelli + "\" --models-max 1 --parallel 1 --cache-ram 2048 --jinja";
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct STARTUPINFO
        {
            public int cb; public string lpReserved, lpDesktop, lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }
        [StructLayout(LayoutKind.Sequential)] struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CreateProcessW(string app, StringBuilder riga, IntPtr a, IntPtr b, bool eredita, uint modi, IntPtr ambiente, string cartella, ref STARTUPINFO s, out PROCESS_INFORMATION p);
        [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);

        /// Avvia llama-server con i log su file. Resta acceso anche se Zanmato si chiude.
        public static Process Avvia(Profilo p, string cartella)
        {
            if (!File.Exists(p.Modelli)) Modelli.CreaFile(p.Modelli);
            const FileShare tutti = FileShare.ReadWrite | FileShare.Delete | FileShare.Inheritable;
            using (var fuori = new FileStream(p.LogOut, FileMode.Create, FileAccess.Write, tutti))
            using (var err = new FileStream(p.LogErr, FileMode.Create, FileAccess.Write, tutti))
            {
                string exe = Path.Combine(cartella, "llama-server.exe");
                var s = new STARTUPINFO { dwFlags = 0x100, hStdOutput = fuori.SafeFileHandle.DangerousGetHandle(), hStdError = err.SafeFileHandle.DangerousGetHandle() };
                s.cb = Marshal.SizeOf(typeof(STARTUPINFO)); PROCESS_INFORMATION i;
                if (!CreateProcessW(exe, new StringBuilder("\"" + exe + "\" " + Argomenti(p)), IntPtr.Zero, IntPtr.Zero, true, 0x08000000, IntPtr.Zero, cartella, ref s, out i)) throw new Win32Exception();
                var q = Process.GetProcessById(i.dwProcessId); var tieni = q.Handle;      // con la maniglia aperta si legge il codice di uscita
                CloseHandle(i.hThread); CloseHandle(i.hProcess);
                return q;
            }
        }
        /// Chiude i llama.cpp che stanno nella cartella di Zanmato: i loro file vanno aggiornati o tolti.
        public static void ChiudiMiei()
        {
            foreach (var q in Process.GetProcessesByName("llama-server"))
                try { if (q.MainModule.FileName.StartsWith(Base + "\\", StringComparison.OrdinalIgnoreCase)) { q.Kill(); q.WaitForExit(10000); } }
                catch (Win32Exception) { } catch (InvalidOperationException) { } finally { q.Dispose(); }
        }
        /// Perché il programma non è nemmeno partito, quando lo dice il codice di uscita.
        public static string Spiega(int codice)
        {
            switch ((uint)codice)
            {
                case 0xC0000135: case 0xC0000139: return "manca un componente di Windows (Visual C++). Reinstalla Zanmato";
                case 0xC000001D: return "il processore di questo PC è troppo vecchio per questo llama.cpp";
                default: return "llama.cpp si è chiuso subito";
            }
        }
    }
}

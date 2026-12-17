// Letture dirette da Windows e dal driver video. Sola lettura, tranne Processi.Chiudi.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Zanmato
{
    class Proc
    {
        public int Pid, Padre;
        public string Nome, Percorso, Riga;
        public DateTime Avvio;
        public long Riservata, Fisica;   // byte
    }

    static class Processi
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct PROCESSENTRY32
        {
            public uint dwSize, cntUsage, th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID, cntThreads, th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct MEMORIA
        {
            public uint cb, PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage,
                QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage;
        }
        [DllImport("kernel32", SetLastError = true)] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
        [DllImport("kernel32", CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")] static extern bool Primo(IntPtr h, ref PROCESSENTRY32 e);
        [DllImport("kernel32", CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")] static extern bool Prossimo(IntPtr h, ref PROCESSENTRY32 e);
        [DllImport("kernel32", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, uint flags, StringBuilder s, ref uint len);
        [DllImport("kernel32")] static extern bool GetProcessTimes(IntPtr h, out long crea, out long esce, out long kernel, out long user);
        [DllImport("kernel32")] static extern bool K32GetProcessMemoryInfo(IntPtr h, out MEMORIA m, uint cb);
        [DllImport("ntdll")] static extern int NtQueryInformationProcess(IntPtr h, int classe, IntPtr buf, int len, out int ret);

        /// Tutti i processi con un certo nome, con riga di comando, avvio e memoria.
        public static List<Proc> ConNome(string nome)
        {
            var r = new List<Proc>();
            IntPtr s = CreateToolhelp32Snapshot(2, 0);
            if (s == new IntPtr(-1)) return r;
            try
            {
                var e = new PROCESSENTRY32();
                e.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32));
                if (!Primo(s, ref e)) return r;
                do
                {
                    if (string.Equals(e.szExeFile, nome, StringComparison.OrdinalIgnoreCase))
                    {
                        var p = new Proc { Pid = (int)e.th32ProcessID, Padre = (int)e.th32ParentProcessID, Nome = e.szExeFile };
                        if (Completa(p)) r.Add(p);
                    }
                } while (Prossimo(s, ref e));
            }
            finally { CloseHandle(s); }
            return r;
        }

        static bool Completa(Proc p)
        {
            IntPtr h = OpenProcess(0x1000, false, p.Pid);      // QUERY_LIMITED_INFORMATION
            if (h == IntPtr.Zero) return false;
            try
            {
                long c, x, k, u;
                if (GetProcessTimes(h, out c, out x, out k, out u))
                {
                    if (x != 0) return false;                  // già terminato
                    p.Avvio = DateTime.FromFileTime(c);
                }
                var sb = new StringBuilder(1024); uint n = 1024;
                p.Percorso = QueryFullProcessImageNameW(h, 0, sb, ref n) ? sb.ToString() : "";
                MEMORIA m;
                if (K32GetProcessMemoryInfo(h, out m, (uint)Marshal.SizeOf(typeof(MEMORIA))))
                {
                    p.Riservata = (long)m.PrivateUsage; p.Fisica = (long)m.WorkingSetSize;
                }
                p.Riga = RigaComando(h);
                return true;
            }
            finally { CloseHandle(h); }
        }

        static string RigaComando(IntPtr h)
        {
            int len;
            NtQueryInformationProcess(h, 60, IntPtr.Zero, 0, out len);
            if (len <= 0 || len > 200000) return "";
            IntPtr b = Marshal.AllocHGlobal(len);
            try
            {
                if (NtQueryInformationProcess(h, 60, b, len, out len) != 0) return "";
                int caratteri = (ushort)Marshal.ReadInt16(b) / 2;
                IntPtr testo = Marshal.ReadIntPtr(b, IntPtr.Size);
                return testo == IntPtr.Zero ? "" : Marshal.PtrToStringUni(testo, caratteri);
            }
            finally { Marshal.FreeHGlobal(b); }
        }

        /// Chiude un processo solo se è proprio quello visto prima (stesso numero, nome e ora di avvio).
        public static void Chiudi(Proc p)
        {
            Process q;
            try { q = Process.GetProcessById(p.Pid); } catch (ArgumentException) { return; }
            using (q)
            {
                try
                {
                    if (q.HasExited) return;
                    if (!string.Equals(q.ProcessName + ".exe", p.Nome, StringComparison.OrdinalIgnoreCase)) return;
                    if (Math.Abs((q.StartTime - p.Avvio).TotalSeconds) > 1) return;
                    q.Kill();
                    q.WaitForExit(10000);
                }
                catch (InvalidOperationException) { }
            }
        }

        public static string NomeDi(int pid)
        {
            try { using (var q = Process.GetProcessById(pid)) return q.ProcessName + ".exe"; } catch { return "un altro programma"; }
        }
    }

    static class Rete
    {
        [DllImport("iphlpapi")] static extern uint GetExtendedTcpTable(IntPtr t, ref int size, bool ordina, int af, int classe, uint res);

        public static int Libera(int prima)
        {
            prima = Math.Max(1024, prima);
            for (int i = 0; i < 65535 - 1023; i++)
            {
                int n = 1024 + (prima - 1024 + i) % (65535 - 1023);
                if (InAscolto(n) == 0) return n;
            }
            throw new InvalidOperationException("La porta è occupata da un altro programma.");
        }
        /// Numero del processo in ascolto su una porta locale, oppure 0.
        public static int InAscolto(int porta)
        {
            int n = 0;
            GetExtendedTcpTable(IntPtr.Zero, ref n, false, 2, 3, 0);
            if (n <= 0) return 0;
            n += 2048;
            IntPtr b = Marshal.AllocHGlobal(n);
            try
            {
                if (GetExtendedTcpTable(b, ref n, false, 2, 3, 0) != 0) return 0;
                int righe = Marshal.ReadInt32(b);
                for (int i = 0; i < righe; i++)
                {
                    int o = 4 + i * 24;
                    int grezza = Marshal.ReadInt32(b, o + 8);
                    int p = ((grezza & 0xFF) << 8) | ((grezza >> 8) & 0xFF);
                    if (p == porta) return Marshal.ReadInt32(b, o + 20);
                }
                return 0;
            }
            finally { Marshal.FreeHGlobal(b); }
        }
    }

    class MemoriaPc { public double RamUsata, RamTotale, RiservataUsata, RiservataTotale; }   // GB

    static class Memoria
    {
        [StructLayout(LayoutKind.Sequential)]
        struct PERF
        {
            public uint cb;
            public UIntPtr CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable, SystemCache,
                KernelTotal, KernelPaged, KernelNonpaged, PageSize;
            public uint HandleCount, ProcessCount, ThreadCount;
        }
        [DllImport("kernel32")] static extern bool K32GetPerformanceInfo(out PERF p, uint cb);
        public const double GB = 1073741824.0;

        public static MemoriaPc Leggi()
        {
            PERF p;
            if (!K32GetPerformanceInfo(out p, (uint)Marshal.SizeOf(typeof(PERF)))) return null;
            double g = (double)p.PageSize / GB;
            return new MemoriaPc
            {
                RamTotale = (double)p.PhysicalTotal * g,
                RamUsata = ((double)p.PhysicalTotal - (double)p.PhysicalAvailable) * g,
                RiservataUsata = (double)p.CommitTotal * g,
                RiservataTotale = (double)p.CommitLimit * g
            };
        }
    }

    class Scheda { public string Nome; public double Usata, Totale; public int Temp, Carico, Bus; public bool Integrata; }

    /// Stato delle schede NVIDIA dal driver. Le schede si riconoscono dal nome, mai dal numero d'ordine.
    static class Nvidia
    {
        [StructLayout(LayoutKind.Sequential)] struct MEM2 { public uint version; public ulong total, reserved, free, used; }
        [StructLayout(LayoutKind.Sequential)] struct UTIL { public uint gpu, memory; }
        const string D = "nvml.dll";
        [DllImport(D)] static extern int nvmlInit_v2();
        [DllImport(D)] static extern int nvmlDeviceGetCount_v2(out uint n);
        [DllImport(D)] static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out IntPtr h);
        [DllImport(D, CharSet = CharSet.Ansi)] static extern int nvmlDeviceGetName(IntPtr h, StringBuilder s, uint len);
        [DllImport(D)] static extern int nvmlDeviceGetMemoryInfo_v2(IntPtr h, ref MEM2 m);
        [DllImport(D)] static extern int nvmlDeviceGetUtilizationRates(IntPtr h, out UTIL u);
        [DllImport(D)] static extern int nvmlDeviceGetTemperature(IntPtr h, int sensore, out uint t);
        [DllImport(D, CharSet = CharSet.Ansi)] static extern int nvmlDeviceGetUUID(IntPtr h, StringBuilder s, uint len);
        [DllImport(D)] static extern int nvmlDeviceGetPciInfo_v3(IntPtr h, byte[] info);
        [DllImport(D)] static extern int nvmlDeviceGetArchitecture(IntPtr h, out uint a);
        [DllImport(D, CharSet = CharSet.Ansi)] static extern int nvmlSystemGetDriverVersion(StringBuilder s, uint len);
        static bool pronto, assente;

        /// Il motore CUDA 13 vuole un driver dal 580 in poi e una scheda dalla serie 16 o 20 in su. Per le altre c'è Vulkan.
        public static bool VaConCuda()
        {
            try
            {
                var s = new StringBuilder(80); uint n, a; int v;
                if (nvmlInit_v2() != 0 || nvmlSystemGetDriverVersion(s, 80) != 0 || nvmlDeviceGetCount_v2(out n) != 0) return false;
                if (!int.TryParse(s.ToString().Split('.')[0], out v) || v < 580) return false;
                for (uint i = 0; i < n; i++) { IntPtr h; if (nvmlDeviceGetHandleByIndex_v2(i, out h) == 0 && nvmlDeviceGetArchitecture(h, out a) == 0 && a >= 6 && a < 1000) return true; }
            }
            catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
            return false;
        }

        /// Codici univoci delle schede che contengono questi nomi, nello stesso ordine. null se ne manca una.
        public static string[] Codici(string[] nomi)
        {
            var r = new string[nomi.Length]; uint n;
            if (assente || !pronto && nvmlInit_v2() != 0 || nvmlDeviceGetCount_v2(out n) != 0) return null;
            for (uint i = 0; i < n; i++)
            {
                IntPtr h; var nome = new StringBuilder(96); var codice = new StringBuilder(96);
                if (nvmlDeviceGetHandleByIndex_v2(i, out h) != 0 || nvmlDeviceGetName(h, nome, 96) != 0 || nvmlDeviceGetUUID(h, codice, 96) != 0) continue;
                for (int k = 0; k < nomi.Length; k++) if (r[k] == null && nome.ToString().Contains(nomi[k].Trim())) { r[k] = codice.ToString(); break; }
            }
            return Array.IndexOf(r, null) >= 0 ? null : r;
        }

        public static List<Scheda> Leggi()
        {
            var r = new List<Scheda>();
            if (assente) return r;
            try
            {
                if (!pronto) { if (nvmlInit_v2() != 0) return r; pronto = true; }
                uint n;
                if (nvmlDeviceGetCount_v2(out n) != 0) { pronto = false; return r; }
                for (uint i = 0; i < n; i++)
                {
                    IntPtr h;
                    if (nvmlDeviceGetHandleByIndex_v2(i, out h) != 0) continue;
                    var sb = new StringBuilder(96);
                    nvmlDeviceGetName(h, sb, 96);
                    var m = new MEM2(); m.version = (uint)Marshal.SizeOf(typeof(MEM2)) | (2u << 24);
                    if (nvmlDeviceGetMemoryInfo_v2(h, ref m) != 0) continue;
                    UTIL u; uint t;
                    if (nvmlDeviceGetUtilizationRates(h, out u) != 0) u = new UTIL();
                    if (nvmlDeviceGetTemperature(h, 0, out t) != 0) t = 0;
                    var pci = new byte[128]; int bus = nvmlDeviceGetPciInfo_v3(h, pci) == 0 ? BitConverter.ToInt32(pci, 20) : -1;
                    r.Add(new Scheda { Bus = bus, Nome = Corto(sb.ToString()), Usata = m.used / Memoria.GB, Totale = m.total / Memoria.GB, Temp = (int)t, Carico = (int)u.gpu });
                }
            }
            catch (DllNotFoundException) { assente = true; }
            catch (EntryPointNotFoundException) { assente = true; }
            return r;
        }
        public static string Corto(string n) { return n.Replace("NVIDIA ", "").Replace("GeForce ", "").Replace("(TM)", "").Replace("(R)", "").Replace("AMD ", "").Replace("  ", " ").Trim(); }
    }

    class UsoScheda { public string Nome; public double Dentro, Impegnata, Condivisa; }   // GB

    /// Quanta memoria video usa un processo, scheda per scheda (contatori di Windows).
    class UsoVideo
    {
        [DllImport("pdh", CharSet = CharSet.Unicode)] static extern uint PdhOpenQueryW(string s, IntPtr u, out IntPtr q);
        [DllImport("pdh", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr q, string p, IntPtr u, out IntPtr c);
        [DllImport("pdh")] static extern uint PdhCollectQueryData(IntPtr q);
        [DllImport("pdh")] static extern uint PdhCloseQuery(IntPtr q);
        [DllImport("pdh", CharSet = CharSet.Unicode)] static extern uint PdhGetFormattedCounterArrayW(IntPtr c, uint f, ref uint size, ref uint n, IntPtr b);

        IntPtr query, cDentro, cImpegnata, cCondivisa;
        string chiave = "";

        public List<UsoScheda> Leggi(int pid) { return Leggi("GPU Process Memory(pid_" + pid + "_*)"); }
        /// Memoria usata da tutti i programmi, scheda per scheda.
        public List<UsoScheda> Leggi() { return Leggi("GPU Adapter Memory(*)"); }

        List<UsoScheda> Leggi(string cosa)
        {
            var r = new Dictionary<string, UsoScheda>();
            if (chiave != cosa) { Chiudi(); Apri(cosa); }
            if (query == IntPtr.Zero || PdhCollectQueryData(query) != 0) return new List<UsoScheda>();
            foreach (var x in Valori(cDentro)) Prendi(r, x.Key).Dentro += x.Value;
            foreach (var x in Valori(cImpegnata)) Prendi(r, x.Key).Impegnata += x.Value;
            foreach (var x in Valori(cCondivisa)) Prendi(r, x.Key).Condivisa += x.Value;
            return new List<UsoScheda>(r.Values);
        }

        static UsoScheda Prendi(Dictionary<string, UsoScheda> r, string istanza)
        {
            int a = istanza.IndexOf("luid_", StringComparison.OrdinalIgnoreCase), b = istanza.IndexOf("_phys", StringComparison.OrdinalIgnoreCase);
            string luid = a >= 0 && b > a ? istanza.Substring(a + 5, b - a - 5).ToLowerInvariant() : istanza;
            UsoScheda u;
            if (!r.TryGetValue(luid, out u)) r[luid] = u = new UsoScheda { Nome = Schede.NomeDi(luid) };
            return u;
        }

        void Apri(string cosa)
        {
            chiave = cosa;
            if (PdhOpenQueryW(null, IntPtr.Zero, out query) != 0) { query = IntPtr.Zero; return; }
            string p = "\\" + cosa + "\\";
            PdhAddEnglishCounterW(query, p + "Dedicated Usage", IntPtr.Zero, out cDentro);
            PdhAddEnglishCounterW(query, p + "Total Committed", IntPtr.Zero, out cImpegnata);
            PdhAddEnglishCounterW(query, p + "Shared Usage", IntPtr.Zero, out cCondivisa);
        }
        public void Chiudi()
        {
            if (query != IntPtr.Zero) PdhCloseQuery(query);
            query = cDentro = cImpegnata = cCondivisa = IntPtr.Zero; chiave = "";
        }

        static List<KeyValuePair<string, double>> Valori(IntPtr c)
        {
            var r = new List<KeyValuePair<string, double>>();
            if (c == IntPtr.Zero) return r;
            uint size = 0, n = 0;
            PdhGetFormattedCounterArrayW(c, 0x400, ref size, ref n, IntPtr.Zero);
            if (size == 0) return r;
            IntPtr b = Marshal.AllocHGlobal((int)size);
            try
            {
                if (PdhGetFormattedCounterArrayW(c, 0x400, ref size, ref n, b) != 0) return r;
                for (int i = 0; i < n; i++)
                {
                    int o = i * 24;
                    if (Marshal.ReadInt32(b, o + 8) > 1) continue;     // valore non valido
                    r.Add(new KeyValuePair<string, double>(Marshal.PtrToStringUni(Marshal.ReadIntPtr(b, o)), Marshal.ReadInt64(b, o + 16) / Memoria.GB));
                }
            }
            finally { Marshal.FreeHGlobal(b); }
            return r;
        }
    }

    class Adattatore { public string Nome, Luid; public uint Marca; public double Dedicata, Condivisa; public int Bus = -1; }

    /// Le schede video del PC, di qualunque marca. Due schede uguali restano distinte: si riconoscono dal posto in cui sono montate.
    static class Schede
    {
        const uint NV = 0x10DE, AMD = 0x1002, AMD2 = 0x1022, INTEL = 0x8086, QUALCOMM = 0x5143;
        static readonly object chiave = new object();
        static List<Adattatore> tutti;
        static readonly UsoVideo uso = new UsoVideo();
        public static volatile bool SoloIntegrata;             // nessuna scheda vera: si usa la grafica del processore
        public static double Maggiore;                         // GB della scheda più grande, 0 se non ce n'è una vera

        public static List<Adattatore> Adattatori() { lock (chiave) return tutti ?? (tutti = Elenca()); }
        public static string NomeDi(string luid)
        {
            lock (chiave)
            {
                var a = Adattatori().Find(x => x.Luid == luid);
                if (a == null) { tutti = Elenca(); a = tutti.Find(x => x.Luid == luid); }
                return a == null ? "" : a.Nome;
            }
        }

        public static List<Scheda> Leggi()
        {
            lock (chiave)
            {
                var r = Nvidia.Leggi(); var noti = Adattatori(); bool nv = r.Count > 0;
                foreach (var s in r) { var a = noti.Find(x => x.Marca == NV && x.Bus == s.Bus && s.Bus >= 0); if (a != null) s.Nome = a.Nome; }
                var altre = noti.FindAll(x => Seria(x.Marca) && !(nv && x.Marca == NV));
                var vere = altre.FindAll(x => x.Dedicata >= 1.5);
                bool integrata = SoloIntegrata = r.Count == 0 && vere.Count == 0;
                if (integrata) { altre.Sort((x, y) => (y.Dedicata + y.Condivisa).CompareTo(x.Dedicata + x.Condivisa)); vere = altre.GetRange(0, Math.Min(1, altre.Count)); }
                if (vere.Count > 0)
                {
                    var usi = uso.Leggi();
                    foreach (var a in vere)
                    {
                        var u = usi.Find(x => x.Nome == a.Nome) ?? new UsoScheda();
                        r.Add(new Scheda { Nome = a.Nome, Bus = a.Bus, Integrata = integrata, Totale = a.Dedicata + (integrata ? a.Condivisa : 0), Usata = u.Dentro + (integrata ? u.Condivisa : 0) });
                    }
                }
                r.Sort(Confronta);
                Maggiore = integrata || r.Count == 0 ? 0 : r[0].Totale;
                return r;
            }
        }
        internal static int Confronta(Scheda x, Scheda y) { return x.Totale != y.Totale ? y.Totale.CompareTo(x.Totale) : x.Bus.CompareTo(y.Bus); }
        static bool Seria(uint m) { return m == NV || m == AMD || m == AMD2 || m == INTEL || m == QUALCOMM; }

        [DllImport("dxgi")] static extern int CreateDXGIFactory1(ref Guid id, out IntPtr f);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int EnumF(IntPtr self, uint i, out IntPtr a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int DescF(IntPtr self, IntPtr d);
        [StructLayout(LayoutKind.Sequential)] struct APRI { public uint basso; public int alto; public uint h; }
        [StructLayout(LayoutKind.Sequential)] struct CHIEDI { public uint h, tipo; public IntPtr dati; public uint misura; }
        [DllImport("gdi32")] static extern int D3DKMTOpenAdapterFromLuid(ref APRI a);
        [DllImport("gdi32")] static extern int D3DKMTQueryAdapterInfo(ref CHIEDI c);
        [DllImport("gdi32")] static extern int D3DKMTCloseAdapter(ref uint h);

        static List<Adattatore> Elenca()
        {
            var r = new List<Adattatore>(); var id = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f;
            if (CreateDXGIFactory1(ref id, out f) != 0) return r;
            IntPtr d = Marshal.AllocHGlobal(512);
            try
            {
                var elenca = (EnumF)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(f), 7 * IntPtr.Size), typeof(EnumF));
                for (uint i = 0; i < 16; i++)
                {
                    IntPtr a;
                    if (elenca(f, i, out a) != 0) break;
                    var desc = (DescF)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(a), 8 * IntPtr.Size), typeof(DescF));
                    if (desc(a, d) == 0)
                    {
                        const int o = 256;                                        // prima c'è il nome, poi marca, modello, memorie e identificativo
                        uint basso = (uint)Marshal.ReadInt32(d, o + 40); int alto = Marshal.ReadInt32(d, o + 44);
                        r.Add(new Adattatore { Nome = Nvidia.Corto(Marshal.PtrToStringUni(d)), Marca = (uint)Marshal.ReadInt32(d, o), Luid = string.Format("0x{0:x8}_0x{1:x8}", alto, basso),
                            Dedicata = Marshal.ReadInt64(d, o + 16) / Memoria.GB, Condivisa = Marshal.ReadInt64(d, o + 32) / Memoria.GB, Bus = Posto(basso, alto) });
                    }
                    Marshal.Release(a);
                }
            }
            finally { Marshal.FreeHGlobal(d); Marshal.Release(f); }
            r.Sort((x, y) => x.Bus.CompareTo(y.Bus));
            var visti = new Dictionary<string, int>();
            foreach (var a in r) { int n; visti.TryGetValue(a.Nome, out n); visti[a.Nome] = ++n; if (n > 1) a.Nome += " #" + n; }
            return r;
        }
        static int Posto(uint basso, int alto)
        {
            var a = new APRI { basso = basso, alto = alto };
            if (D3DKMTOpenAdapterFromLuid(ref a) != 0) return -1;
            IntPtr b = Marshal.AllocHGlobal(12);
            try
            {
                var c = new CHIEDI { h = a.h, tipo = 6, dati = b, misura = 12 };  // posizione sul bus
                return D3DKMTQueryAdapterInfo(ref c) == 0 ? Marshal.ReadInt32(b) : -1;
            }
            finally { Marshal.FreeHGlobal(b); D3DKMTCloseAdapter(ref a.h); }
        }
    }
}

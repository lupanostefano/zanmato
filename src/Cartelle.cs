// La finestra di Windows per scegliere una cartella, quella moderna.
using System;
using System.Runtime.InteropServices;

namespace Zanmato
{
    static class Cartelle
    {
        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class Finestra { }
        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr padre);
            void SetFileTypes(uint n, IntPtr tipi); void SetFileTypeIndex(uint i); void GetFileTypeIndex(out uint i);
            void Advise(IntPtr e, out uint c); void Unadvise(uint c);
            void SetOptions(uint o); void GetOptions(out uint o);
            void SetDefaultFolder(IShellItem i); void SetFolder(IShellItem i); void GetFolder(out IShellItem i); void GetCurrentSelection(out IShellItem i);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string n); void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string n);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string t); void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string t); void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string t);
            void GetResult(out IShellItem i);
        }
        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr c, ref Guid b, ref Guid r, out IntPtr p); void GetParent(out IShellItem i);
            void GetDisplayName(uint forma, [MarshalAs(UnmanagedType.LPWStr)] out string nome);
        }

        /// Il percorso scelto, vuoto se si annulla.
        public static string Chiedi(IntPtr padre, string titolo)
        {
            var f = (IFileDialog)new Finestra();
            try
            {
                uint o; f.GetOptions(out o); f.SetOptions(o | 0x20 | 0x40 | 0x800);    // solo cartelle vere, che esistono
                f.SetTitle(titolo);
                if (f.Show(padre) != 0) return "";
                IShellItem i; f.GetResult(out i); string nome; i.GetDisplayName(0x80058000, out nome); return nome;
            }
            finally { Marshal.ReleaseComObject(f); }
        }
    }
}

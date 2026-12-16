using System;
using System.Runtime.InteropServices;

namespace GtaAcessivel
{
    /// <summary>
    /// Ponte direta pro Tolk.dll, a biblioteca que fala no leitor de tela
    /// (NVDA, JAWS, etc.) e usa a voz do Windows (SAPI) como reserva.
    /// O Tolk.dll e o nvdaControllerClient64.dll ficam na pasta do GTA5.exe.
    /// Não chame isto direto dos recursos: use a classe Fala.
    /// </summary>
    internal static class Tolk
    {
        private const string Dll = "Tolk.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Tolk_Load")]
        public static extern void Carregar();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Tolk_Unload")]
        public static extern void Descarregar();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Tolk_TrySAPI")]
        public static extern void TentarSapi([MarshalAs(UnmanagedType.I1)] bool tentar);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Tolk_DetectScreenReader")]
        private static extern IntPtr DetectarLeitorNativo();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, EntryPoint = "Tolk_Output")]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool Falar(string texto, [MarshalAs(UnmanagedType.I1)] bool interromper);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Tolk_IsSpeaking")]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool EstaFalando();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, EntryPoint = "Tolk_Silence")]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool Silenciar();

        /// <summary>Nome do leitor de tela em uso, ou null se nenhum.</summary>
        public static string DetectarLeitor()
        {
            IntPtr nome = DetectarLeitorNativo();
            return nome == IntPtr.Zero ? null : Marshal.PtrToStringUni(nome);
        }
    }
}

using System;
using System.Runtime.InteropServices;

namespace GtaAcessivel.Nucleo
{
    /// <summary>
    /// Fala pelo leitor de tela usando o Tolk (NVDA, JAWS etc., com SAPI de reserva).
    /// O Tolk.dll e o nvdaControllerClient64.dll precisam estar na pasta do GTA V.
    /// </summary>
    public static class Fala
    {
        private const string Dll = "Tolk.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void Tolk_Load();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void Tolk_Unload();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern void Tolk_TrySAPI([MarshalAs(UnmanagedType.I1)] bool tentarSapi);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr Tolk_DetectScreenReader();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool Tolk_Output(string texto, [MarshalAs(UnmanagedType.I1)] bool interromper);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool Tolk_Silence();

        public static bool Ativa { get; private set; }

        /// <summary>Nome do leitor de tela detectado, ou null se nenhum.</summary>
        public static string LeitorDetectado { get; private set; }

        public static void Iniciar(bool usarSapiSeNaoHouverLeitor)
        {
            if (Ativa)
                return;

            try
            {
                Tolk_TrySAPI(usarSapiSeNaoHouverLeitor);
                Tolk_Load();
                IntPtr nome = Tolk_DetectScreenReader();
                LeitorDetectado = nome == IntPtr.Zero ? null : Marshal.PtrToStringUni(nome);
                Ativa = true;
                Log.Info("Tolk carregado. Leitor detectado: " + (LeitorDetectado ?? "nenhum"));
            }
            catch (DllNotFoundException ex)
            {
                Ativa = false;
                Log.Erro("Tolk.dll não encontrado. Coloque o Tolk.dll na pasta do GTA V.", ex);
            }
            catch (Exception ex)
            {
                Ativa = false;
                Log.Erro("Falha ao iniciar o Tolk.", ex);
            }
        }

        public static void Falar(string texto, bool interromper = true)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return;

            Log.Info("Fala: " + texto);

            if (!Ativa)
                return;

            try
            {
                Tolk_Output(texto, interromper);
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao falar.", ex);
            }
        }

        public static void Silenciar()
        {
            if (!Ativa)
                return;

            try
            {
                Tolk_Silence();
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao silenciar.", ex);
            }
        }

        public static void Encerrar()
        {
            if (!Ativa)
                return;

            try
            {
                Tolk_Unload();
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao descarregar o Tolk.", ex);
            }
            finally
            {
                Ativa = false;
            }
        }
    }
}

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Ajuda pra ler a memória dos scripts do jogo. Os lugares mudam a cada versão,
    /// então quem lê sempre confere a versão e o tamanho da lista antes.
    /// </summary>
    internal static class MemoriaDoJogo
    {
        private static int _versao;
        private static IntPtr _comeco;

        /// <summary>O terceiro número da versão do GTA5.exe (ex.: 3889).</summary>
        public static int Versao
        {
            get
            {
                if (_versao == 0)
                {
                    using (Process jogo = Process.GetCurrentProcess())
                        _versao = jogo.MainModule.FileVersionInfo.FileBuildPart;
                }

                return _versao;
            }
        }

        /// <summary>Um número com vírgula guardado a esta distância, em bytes, do começo do GTA5.exe na memória.</summary>
        public static float Decimal(int lugar)
        {
            int cru = Marshal.ReadInt32(Comeco, lugar);
            return BitConverter.ToSingle(BitConverter.GetBytes(cru), 0);
        }

        private static IntPtr Comeco
        {
            get
            {
                if (_comeco == IntPtr.Zero)
                {
                    using (Process jogo = Process.GetCurrentProcess())
                        _comeco = jogo.MainModule.BaseAddress;
                }

                return _comeco;
            }
        }

        public static GlobalVariable Campo(this GlobalVariable global, int campo) => global.GetStructField(campo);

        public static int Inteiro(this GlobalVariable global) => global.Read<int>();

        public static string Texto(this GlobalVariable global) => global.Read<string>();

        /// <summary>O jogo guarda o total de itens logo antes do primeiro. Se não bate, o lugar está errado.</summary>
        public static bool ListaTem(this GlobalVariable lista, int total) => lista.Inteiro() == total;
    }
}

using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// No lugar de Core/MemoriaDoJogo.cs: o simulador diz que é a versão 3889, pra
    /// testar os leitores que dependem dela (como a tela de falha), e os globais
    /// vêm do mundo falso. O que lê a memória do GTA5.exe direto devolve zero.
    /// </summary>
    internal static class MemoriaDoJogo
    {
        public static int Versao => 3889;

        public static float Decimal(int lugar) => 0f;

        public static GlobalVariable Campo(this GlobalVariable global, int campo) => global.GetStructField(campo);

        public static int Inteiro(this GlobalVariable global) => global.Read<int>();

        public static string Texto(this GlobalVariable global) => global.Read<string>();

        public static bool ListaTem(this GlobalVariable lista, int total) => lista.Inteiro() == total;
    }
}

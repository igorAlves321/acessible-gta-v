using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Onde o jogo mostra um marcador. O jogo guarda isso num número (o mesmo do
    /// SET_BLIP_DISPLAY): alguns valores escondem o marcador de tudo, outros só o
    /// põem no minimapa. Um marcador que o jogador não veria não deve ser falado.
    /// </summary>
    public static class ExibicaoDoMarcador
    {
        // Valores que não aparecem em lugar nenhum.
        private const int Nenhum = 0;
        private const int NenhumTambem = 1;
        private const int NenhumAinda = 7;

        // Valores que só aparecem no minimapa, nunca no mapa do menu de pausa.
        private const int SoMinimapa = 5;
        private const int SoMinimapaTambem = 9;

        /// <summary>O jogo não mostra o marcador nem no mapa nem no minimapa.</summary>
        public static bool Escondido(Blip marcador)
        {
            int exibicao = Ler(marcador);
            return exibicao == Nenhum || exibicao == NenhumTambem || exibicao == NenhumAinda;
        }

        /// <summary>O marcador aparece no mapa grande, o do menu de pausa.</summary>
        public static bool NoMapaGrande(Blip marcador)
        {
            int exibicao = Ler(marcador);
            return exibicao != Nenhum && exibicao != NenhumTambem && exibicao != NenhumAinda
                && exibicao != SoMinimapa && exibicao != SoMinimapaTambem;
        }

        private static int Ler(Blip marcador) => Function.Call<int>(Hash.GET_BLIP_INFO_ID_DISPLAY, marcador.Handle);
    }
}

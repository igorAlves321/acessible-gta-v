using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Vibra o controle. O script não escolhe o motor da esquerda ou da direita:
    /// um aviso se diferencia do outro pela força, pela duração e pelo ritmo.
    /// </summary>
    public static class VibracaoDoControle
    {
        // Nos natives de controle, 0 é o do jogador.
        private const int ControleDoJogador = 0;

        // A força que o jogo aceita vai de 0 a 255.
        private const int ForcaMaximaDoJogo = 255;

        /// <summary>Vibra por um tempo, com força de 0 a 1. Um pulso novo toma o lugar do que ainda toca.</summary>
        public static void Pulsar(int duracaoMs, float forca)
        {
            int forcaDoJogo = (int)(Numeros.Limitar01(forca) * ForcaMaximaDoJogo);
            Function.Call(Hash.SET_CONTROL_SHAKE, ControleDoJogador, duracaoMs, forcaDoJogo);
        }

        public static void Parar() => Function.Call(Hash.STOP_CONTROL_SHAKE, ControleDoJogador);
    }
}

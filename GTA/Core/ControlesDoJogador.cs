using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O que o jogador está pedindo pelos controles do jogo, no teclado ou no controle.</summary>
    public static class ControlesDoJogador
    {
        // Abaixo disso é folga do analógico, não vontade de andar.
        private const float AlavancaMexida = 0.3f;

        /// <summary>WASD ou o analógico esquerdo empurrado pra algum lado.</summary>
        public static bool MexeuPraAndar()
        {
            return Math.Abs(Game.GetControlValueNormalized(Control.MoveLeftRight)) > AlavancaMexida
                || Math.Abs(Game.GetControlValueNormalized(Control.MoveUpDown)) > AlavancaMexida;
        }
    }
}

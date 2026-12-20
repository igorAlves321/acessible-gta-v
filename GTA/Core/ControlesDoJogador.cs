using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O que o jogador está pedindo pelos controles do jogo, no teclado ou no controle.</summary>
    public static class ControlesDoJogador
    {
        // Abaixo disso é folga do analógico, não vontade de andar.
        private const float AlavancaMexida = 0.3f;

        // Grupo dos menus: o jogo diz por ele se a última entrada foi de teclado.
        private const int GrupoDosMenus = 2;

        /// <summary>A última coisa que o jogador mexeu foi o teclado ou o mouse, e não o controle.</summary>
        public static bool NoTecladoEMouse() => Function.Call<bool>(Hash.IS_USING_KEYBOARD_AND_MOUSE, GrupoDosMenus);

        /// <summary>WASD ou o analógico esquerdo empurrado pra algum lado.</summary>
        public static bool MexeuPraAndar()
        {
            return Math.Abs(Game.GetControlValueNormalized(Control.MoveLeftRight)) > AlavancaMexida
                || Math.Abs(Game.GetControlValueNormalized(Control.MoveUpDown)) > AlavancaMexida;
        }
    }
}

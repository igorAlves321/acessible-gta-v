using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Os comandos de navegar no menu, como o jogo vê: vale pra seta, letra ou
    /// botão do controle, com o que o jogador tiver configurado.
    /// </summary>
    internal sealed class ControlesDoMenu
    {
        private const int GrupoDosMenus = 2;

        /// <summary>O menu precisa ver a tecla apertada por um tempo pra aceitar o toque.</summary>
        private const int ToqueMs = 100;

        private const int TempoDeMudarMs = 400;

        // Numa lista, o jogo ignora um segundo toque antes disto: medido, até uns 325 no Enter
        // e 275 nas setas. A folga é pra nunca cair no meio, quando não dá pra saber se ele
        // aceitou. Numa barra ele aceita todos.
        private const int EntreToquesMs = 380;

        private static readonly Control[] MudamOValor = { Control.FrontendLeft, Control.FrontendRight, Control.FrontendAccept };

        private int _valeuEm;
        private bool _toquePendente;
        private int _mudouEm = -TempoDeMudarMs;

        /// <summary>-1 pra esquerda, 1 pra direita, 0 sem toque novo.</summary>
        public static int Lado() => Apertou(Control.FrontendRight) ? 1 : Apertou(Control.FrontendLeft) ? -1 : 0;

        /// <summary>True enquanto uma tecla que muda valor está apertada, e mais um pouco. Chame a cada tick.</summary>
        public bool MudandoValor(int agora)
        {
            if (Array.Exists(MudamOValor, Segurando))
                _mudouEm = agora;

            return agora - _mudouEm < TempoDeMudarMs;
        }

        /// <summary>-1 pra cima, 1 pra baixo, 0 sem toque novo.</summary>
        public static int Vertical() => Apertou(Control.FrontendDown) ? 1 : Apertou(Control.FrontendUp) ? -1 : 0;

        public static bool Confirmou() => Apertou(Control.FrontendAccept);

        public static bool Voltou() => Apertou(Control.FrontendCancel);

        public static bool SegurandoVoltar() => Segurando(Control.FrontendCancel);

        /// <summary>False se o toque anterior ainda não acabou: aí o jogo também não recebe este.</summary>
        public bool ToqueVale(int agora)
        {
            if (_toquePendente)
                return false;

            _toquePendente = true;
            _valeuEm = agora;
            return true;
        }

        /// <summary>
        /// Com a tecla segurada, o menu muda o valor sozinho várias vezes, e a conta se
        /// perderia. Cada toque que vale passa a ser um passo só. O bloqueio já fica ligado
        /// antes do próximo toque, porque o jogo lê a tecla antes do mod. Chame a cada tick.
        /// </summary>
        public void UmPassoPorToque(bool ehBarra, int agora)
        {
            int passou = agora - _valeuEm;
            if (!_toquePendente || passou < ToqueMs)
                return;

            if (passou >= (ehBarra ? ToqueMs : EntreToquesMs) && !Array.Exists(MudamOValor, Segurando))
            {
                _toquePendente = false;
                return;
            }

            foreach (Control controle in MudamOValor)
                Function.Call(Hash.DISABLE_CONTROL_ACTION, GrupoDosMenus, (int)controle, true);
        }

        // Um controle desligado só responde à segunda pergunta.
        private static bool Apertou(Control controle) =>
            Perguntar(Hash.IS_CONTROL_JUST_PRESSED, controle)
            || Perguntar(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, controle);

        private static bool Segurando(Control controle) =>
            Perguntar(Hash.IS_CONTROL_PRESSED, controle) || Perguntar(Hash.IS_DISABLED_CONTROL_PRESSED, controle);

        private static bool Perguntar(Hash pergunta, Control controle) =>
            Function.Call<bool>(pergunta, GrupoDosMenus, (int)controle);
    }
}

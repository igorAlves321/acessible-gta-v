using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A formação do grupo do jogador, que é onde os seguranças que seguem ficam.
    /// Lembra se o mod mudou, pra devolver a do jogo quando a equipe acaba.
    /// </summary>
    internal sealed class FormacaoDaEquipe
    {
        // Números de SET_GROUP_FORMATION.
        private const int FormacaoDoJogo = 0;
        private const int FormacaoEmCirculo = 1;
        private const int FormacaoEmLinha = 3;

        private bool _mudou;

        public void Aplicar(FormacaoDosSegurancas formacao)
        {
            int numero = Numero(formacao);
            if (numero == FormacaoDoJogo && !_mudou)
                return;

            Mudar(numero);
            _mudou = numero != FormacaoDoJogo;
        }

        /// <summary>Volta pra formação do jogo, se o mod tinha mudado.</summary>
        public void Desfazer()
        {
            if (!_mudou)
                return;

            _mudou = false;
            Mudar(FormacaoDoJogo);
        }

        private static void Mudar(int numero)
        {
            int grupo = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player);
            Function.Call(Hash.SET_GROUP_FORMATION, grupo, numero);
        }

        private static int Numero(FormacaoDosSegurancas formacao)
        {
            switch (formacao)
            {
                case FormacaoDosSegurancas.Circulo: return FormacaoEmCirculo;
                case FormacaoDosSegurancas.Linha: return FormacaoEmLinha;
                default: return FormacaoDoJogo;
            }
        }
    }
}

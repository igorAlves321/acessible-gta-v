using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Pergunta à tela do menu em que linha de uma coluna o jogador está. A resposta
    /// vem alguns frames depois.
    /// </summary>
    internal sealed class ColunaDoMenu
    {
        /// <summary>A coluna do meio, do lado das categorias.</summary>
        public const int DoMeio = 1;

        private const int EsperaMaximaMs = 500;
        private const int SemPedido = 0;

        private int _pedido;
        private int _pediuEm;

        public bool Esperando { get; private set; }

        public void Pedir(int coluna, int agora)
        {
            _pedido = SemPedido;
            _pediuEm = agora;
            Esperando = true;
            if (!Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD_ON_FRONTEND, "GET_COLUMN_SELECTION"))
                return;

            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, coluna);
            _pedido = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
        }

        /// <summary>A linha, contando do zero. Null se ainda não chegou ou, com Esperando false, se não veio.</summary>
        public int? Ler(int agora)
        {
            if (!Esperando)
                return null;

            if (_pedido != SemPedido && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, _pedido))
            {
                Esperando = false;
                int linha = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, _pedido);
                return linha >= 0 ? linha : (int?)null;
            }

            Esperando = agora - _pediuEm < EsperaMaximaMs;
            return null;
        }
    }
}

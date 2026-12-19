namespace GtaAcessivel
{
    /// <summary>
    /// "Restaurar padrões" muda tudo de uma vez, mas o jogo pode perguntar antes. Só
    /// depois do sim os valores que o mod sabia deixam de valer.
    /// </summary>
    internal sealed class PedidoDeRestaurar
    {
        private const int EsperaDaPerguntaMs = 1000;

        private bool _pediu;
        private bool _perguntou;
        private int _pediuEm;

        /// <summary>Chame a cada tick. True uma vez, quando o jogo vai mesmo restaurar.</summary>
        public bool Aceitou(bool noComandoDeRestaurar, bool confirmou, int agora)
        {
            if (!_pediu)
            {
                _pediu = noComandoDeRestaurar && confirmou;
                _perguntou = false;
                _pediuEm = agora;
                return false;
            }

            if (_perguntou && confirmou)
                return Acabar(true);
            if (AvisoDoJogo.NaTela)
                _perguntou = true;
            else if (_perguntou)
                return Acabar(false);
            else if (agora - _pediuEm > EsperaDaPerguntaMs)
                return Acabar(true);

            return false;
        }

        private bool Acabar(bool aceitou)
        {
            _pediu = false;
            return aceitou;
        }
    }
}

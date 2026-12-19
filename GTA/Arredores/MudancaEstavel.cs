namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quando um sim ou não muda de verdade: a leitura nova precisa durar
    /// um tempo, pra quem está na soleira da porta não ouvir "entrou, saiu, entrou".
    /// </summary>
    internal sealed class MudancaEstavel
    {
        private readonly int _duracaoMinimaMs;
        private bool? _valor;
        private bool _diferente;
        private int _diferenteDesde;

        public MudancaEstavel(int duracaoMinimaMs)
        {
            _duracaoMinimaMs = duracaoMinimaMs;
        }

        /// <summary>True uma vez a cada mudança. A primeira leitura só é guardada.</summary>
        public bool Mudou(bool leitura, int agora)
        {
            if (_valor == null || leitura == _valor)
            {
                _valor = leitura;
                _diferente = false;
                return false;
            }

            if (!_diferente)
            {
                _diferente = true;
                _diferenteDesde = agora;
            }

            if (agora - _diferenteDesde < _duracaoMinimaMs)
                return false;

            _valor = leitura;
            _diferente = false;
            return true;
        }
    }
}

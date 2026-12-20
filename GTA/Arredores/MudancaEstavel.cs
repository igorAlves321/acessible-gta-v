using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quando uma leitura muda de verdade: a leitura nova precisa durar
    /// um tempo, pra quem está na soleira da porta não ouvir "entrou, saiu, entrou".
    /// </summary>
    internal sealed class MudancaEstavel<T>
    {
        private static readonly EqualityComparer<T> Iguais = EqualityComparer<T>.Default;

        private readonly int _duracaoMinimaMs;
        private bool _temValor;
        private T _valor;
        private bool _diferente;
        private T _nova;
        private int _diferenteDesde;

        public MudancaEstavel(int duracaoMinimaMs)
        {
            _duracaoMinimaMs = duracaoMinimaMs;
        }

        /// <summary>True uma vez a cada mudança. A primeira leitura só é guardada.</summary>
        public bool Mudou(T leitura, int agora)
        {
            if (!_temValor || Iguais.Equals(leitura, _valor))
            {
                _temValor = true;
                _valor = leitura;
                _diferente = false;
                return false;
            }

            // Uma terceira leitura no meio da espera começa a contagem de novo.
            if (!_diferente || !Iguais.Equals(leitura, _nova))
            {
                _diferente = true;
                _nova = leitura;
                _diferenteDesde = agora;
            }

            if (agora - _diferenteDesde < _duracaoMinimaMs)
                return false;

            _valor = leitura;
            _diferente = false;
            return true;
        }

        /// <summary>A próxima leitura volta a ser só guardada, sem contar como mudança.</summary>
        public void Esquecer()
        {
            _temValor = false;
            _diferente = false;
        }
    }
}

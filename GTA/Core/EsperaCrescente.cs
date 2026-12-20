using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Pra tentar de novo algo que falhou sem insistir todo frame: a espera até a
    /// próxima tentativa dobra a cada falha, até um teto. Um sucesso (Zerar) volta a
    /// espera pra primeira, mas não libera tentar antes de ela passar: entre duas
    /// tentativas sempre passa pelo menos a primeira espera.
    /// Uso: if (espera.PodeTentar(agora)) { espera.Falhou(agora); tentar(); } e Zerar() quando der certo.
    /// </summary>
    public sealed class EsperaCrescente
    {
        private readonly int _primeiraMs;
        private readonly int _maiorMs;
        private int _esperaMs;
        private int _proximaEm;
        private bool _falhando;

        public EsperaCrescente(int primeiraMs, int maiorMs)
        {
            _primeiraMs = primeiraMs;
            _maiorMs = maiorMs;
        }

        /// <summary>A primeira tentativa de todas sai na hora; as outras, depois da espera.</summary>
        public bool PodeTentar(int agora) => agora >= _proximaEm;

        public void Falhou(int agora)
        {
            _esperaMs = _falhando ? Math.Min(_esperaMs * 2, _maiorMs) : _primeiraMs;
            _falhando = true;
            _proximaEm = agora + _esperaMs;
        }

        /// <summary>Deu certo: a próxima falha volta a esperar só a primeira espera.</summary>
        public void Zerar() => _falhando = false;
    }
}

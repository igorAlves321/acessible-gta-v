using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Pra tentar de novo algo que falhou sem insistir todo frame: a primeira
    /// tentativa sai na hora, e a espera até a seguinte dobra a cada falha, até um teto.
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

        public bool PodeTentar(int agora) => !_falhando || agora >= _proximaEm;

        public void Falhou(int agora)
        {
            _esperaMs = _falhando ? Math.Min(_esperaMs * 2, _maiorMs) : _primeiraMs;
            _falhando = true;
            _proximaEm = agora + _esperaMs;
        }

        public void Zerar() => _falhando = false;
    }
}

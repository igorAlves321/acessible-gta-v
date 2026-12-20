using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Divide a inclinação da mira em faixas de alguns graus e percebe quando ela
    /// passa pra outra. A faixa 0 é o horizonte; positiva é pra cima.
    /// </summary>
    internal sealed class FaixaDaInclinacao
    {
        public const float LarguraGraus = 10f;

        // Além da metade da faixa, um pouco a mais: parada na beira, a mira tremendo biparia sem parar.
        private const float FolgaGraus = 2f;

        private int? _faixa;

        public int Faixa => _faixa ?? 0;

        /// <summary>True na primeira leitura depois de Esquecer, e quando a mira passa pra outra faixa.</summary>
        public bool Mudou(float graus)
        {
            if (_faixa != null && Math.Abs(graus - _faixa.Value * LarguraGraus) <= LarguraGraus / 2f + FolgaGraus)
                return false;

            _faixa = (int)Math.Round(graus / LarguraGraus);
            return true;
        }

        /// <summary>Ao parar de mirar: a próxima mira começa com um bipe da faixa dela.</summary>
        public void Esquecer() => _faixa = null;
    }
}

using GTA;

namespace GtaAcessivel
{
    /// <summary>Percebe o avião parado no chão: quase parado em leituras seguidas, e não num instante só.</summary>
    internal sealed class ParadaDoAviao
    {
        private const float VelocidadeDeParadoMs = 1f;
        private const int LeiturasParado = 2;

        private int _leituras;

        public void Reiniciar() => _leituras = 0;

        /// <summary>No chão e quase parado em leituras seguidas.</summary>
        public bool Parou(Vehicle aviao)
        {
            bool parado = !aviao.IsInAir && aviao.Speed < VelocidadeDeParadoMs;
            _leituras = parado ? _leituras + 1 : 0;
            return _leituras >= LeiturasParado;
        }
    }
}

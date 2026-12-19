namespace GtaAcessivel
{
    /// <summary>Percebe um veículo parado por tempo demais.</summary>
    internal sealed class DetectorDeParado
    {
        private const float VelocidadeDeParado = 0.5f;

        private readonly int _limiteMs;
        private int _paradoDesde;

        public DetectorDeParado(int limiteMs)
        {
            _limiteMs = limiteMs;
        }

        public void Reiniciar() => _paradoDesde = 0;

        /// <summary>True quando o limite passou. Nesse caso, começa a contar de novo.</summary>
        public bool Travou(float velocidade, int agora)
        {
            if (velocidade >= VelocidadeDeParado)
            {
                _paradoDesde = 0;
                return false;
            }

            if (_paradoDesde == 0)
            {
                _paradoDesde = agora;
                return false;
            }

            if (agora - _paradoDesde <= _limiteMs)
                return false;

            _paradoDesde = 0;
            return true;
        }
    }
}

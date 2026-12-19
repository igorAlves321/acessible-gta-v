namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quando uma medida para de crescer (a altura na subida, o que já foi
    /// andado até o destino). Quem quer vigiar algo que diminui passa o valor negativo.
    /// </summary>
    internal sealed class VigiaDeAvanco
    {
        private readonly int _limiteMs;
        private readonly float _avancoMinimo;
        private float _melhor;
        private int _melhorEm;

        public VigiaDeAvanco(int limiteMs, float avancoMinimo)
        {
            _limiteMs = limiteMs;
            _avancoMinimo = avancoMinimo;
        }

        public void Reiniciar(float valor, int agora)
        {
            _melhor = valor;
            _melhorEm = agora;
        }

        public bool Parou(float valor, int agora)
        {
            if (valor >= _melhor + _avancoMinimo)
                Reiniciar(valor, agora);

            return agora - _melhorEm > _limiteMs;
        }
    }
}

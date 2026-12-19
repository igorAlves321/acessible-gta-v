namespace GtaAcessivel
{
    public enum Gesto
    {
        Nenhum,
        Toque,
        ToqueDuplo,
        Segurar,
    }

    /// <summary>
    /// Reconhece, numa tecla só, um toque, dois toques ou segurar. O toque
    /// simples só sai depois da janela do toque duplo, pra não confundir os dois.
    ///
    /// Uso: chame Apertar() quando a tecla desce e Atualizar() a cada tick.
    /// </summary>
    public sealed class GestoDeTecla
    {
        private const int JanelaDoToqueDuploMs = 300;
        private const int TempoParaSegurarMs = 600;

        private bool _segurou;
        private int _apertadaEm;
        private bool _toquePendente;
        private int _toquePendenteEm;

        /// <summary>A tecla desceu e ainda não vimos ela subir.</summary>
        public bool Apertada { get; private set; }

        public void Apertar(int agora)
        {
            if (Apertada)
                return; // repetição do Windows enquanto a tecla está segurada

            Apertada = true;
            _segurou = false;
            _apertadaEm = agora;
        }

        /// <param name="continuaApertada">Se a tecla ainda está no fundo agora.</param>
        public Gesto Atualizar(bool continuaApertada, int agora)
        {
            if (Apertada && !continuaApertada)
            {
                Apertada = false;
                if (!_segurou && ContarToque(agora))
                    return Gesto.ToqueDuplo;
            }
            else if (Apertada && !_segurou && agora - _apertadaEm >= TempoParaSegurarMs)
            {
                _segurou = true;
                _toquePendente = false;
                return Gesto.Segurar;
            }

            if (_toquePendente && agora - _toquePendenteEm >= JanelaDoToqueDuploMs)
            {
                _toquePendente = false;
                return Gesto.Toque;
            }

            return Gesto.Nenhum;
        }

        /// <summary>Devolve true se este toque completou um toque duplo.</summary>
        private bool ContarToque(int agora)
        {
            if (_toquePendente && agora - _toquePendenteEm < JanelaDoToqueDuploMs)
            {
                _toquePendente = false;
                return true;
            }

            _toquePendente = true;
            _toquePendenteEm = agora;
            return false;
        }
    }
}

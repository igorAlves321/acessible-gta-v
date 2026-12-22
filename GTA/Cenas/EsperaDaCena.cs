namespace GtaAcessivel
{
    /// <summary>
    /// Faz a cena esperar a audiodescrição: enquanto um trecho é falado e nenhum
    /// personagem fala, o tempo do jogo anda bem devagar, e volta ao normal quando
    /// o trecho acaba ou alguém começa a falar. Assim a voz dos personagens nunca
    /// é tocada devagar. Quem usa diz a cada frame se é hora de esperar.
    /// </summary>
    internal sealed class EsperaDaCena
    {
        // Devagar, e não parada: a cena tem tempo próprio, e o jogo se perde se ele parar.
        // Assim, um trecho de 5 segundos gasta só meio segundo da cena.
        private const float Devagar = 0.1f;

        // Bem mais que o maior trecho. Se a voz nunca avisar que acabou, a cena segue mesmo assim.
        private const int EsperaMaximaMs = 15000;

        private readonly EscalaDoTempo _tempo = new EscalaDoTempo();
        private int _comecouEm;
        private int _tempoDaCenaNoComeco;
        private int _ultimoTempoDaCena;
        private int _gastoNesteTrecho;

        /// <summary>Chame quando um trecho novo começa a ser falado: a espera máxima conta de novo.</summary>
        public void TrechoNovo() => _gastoNesteTrecho = 0;

        /// <summary>Uma vez por frame.</summary>
        /// <returns>O que durou a espera que acabou agora, ou null.</returns>
        public EsperaFeita? Acompanhar(bool esperar, int agora, int tempoDaCena)
        {
            if (!_tempo.Mudada)
            {
                if (esperar && _gastoNesteTrecho < EsperaMaximaMs)
                {
                    _comecouEm = agora;
                    _tempoDaCenaNoComeco = _ultimoTempoDaCena = tempoDaCena;
                    _tempo.Mudar(Devagar);
                }

                return null;
            }

            _ultimoTempoDaCena = tempoDaCena;
            bool passouDoLimite = _gastoNesteTrecho + agora - _comecouEm >= EsperaMaximaMs;
            return esperar && !passouDoLimite ? null : Soltar(agora);
        }

        /// <summary>Devolve o tempo normal, se a cena estava esperando.</summary>
        /// <returns>O que durou a espera, ou null se não havia uma.</returns>
        public EsperaFeita? Soltar(int agora)
        {
            if (!_tempo.Mudada)
                return null;

            _tempo.Devolver();
            int durou = agora - _comecouEm;
            _gastoNesteTrecho += durou;
            return new EsperaFeita(durou, _ultimoTempoDaCena - _tempoDaCenaNoComeco);
        }
    }

    /// <summary>Quanto uma espera durou de verdade e quanto a cena andou nela, em milissegundos.</summary>
    internal readonly struct EsperaFeita
    {
        public EsperaFeita(int durouMs, int cenaAndouMs)
        {
            DurouMs = durouMs;
            CenaAndouMs = cenaAndouMs;
        }

        public int DurouMs { get; }

        public int CenaAndouMs { get; }
    }
}

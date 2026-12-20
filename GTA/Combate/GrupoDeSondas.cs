using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Várias sondas lançadas juntas, esperadas juntas. Diz quando todas
    /// responderam (ou a espera acabou) e quais bateram desde o lançamento.
    ///
    /// Uso: Comecar(), lançar cada uma de Sondas, e Terminou() a cada frame até dar true.
    /// </summary>
    internal sealed class GrupoDeSondas
    {
        private readonly int _esperaMaximaMs;
        private int _comecouEm;
        private int _comecouEmTempoDoJogo;

        public GrupoDeSondas(int quantidade, int esperaMaximaMs)
        {
            _esperaMaximaMs = esperaMaximaMs;
            Sondas = new Sonda[quantidade];
            for (int i = 0; i < quantidade; i++)
                Sondas[i] = new Sonda();
        }

        public Sonda[] Sondas { get; }

        /// <summary>Tem sondas lançadas esperando as respostas do jogo.</summary>
        public bool Ativo { get; private set; }

        /// <param name="agora">Relogio.Agora.</param>
        public void Comecar(int agora)
        {
            foreach (Sonda sonda in Sondas)
                sonda.Zerar();

            Ativo = true;
            _comecouEm = agora;
            _comecouEmTempoDoJogo = Game.GameTime;
        }

        /// <summary>Recolhe as respostas. Chame todo frame: o jogo descarta o pedido que passa um frame sem ser conferido.</summary>
        public bool Terminou(int agora)
        {
            bool faltando = false;
            foreach (Sonda sonda in Sondas)
            {
                sonda.Recolher();
                faltando |= sonda.Aguardando;
            }

            if (faltando && agora - _comecouEm < _esperaMaximaMs)
                return false;

            Ativo = false;
            return true;
        }

        /// <summary>A sonda respondeu depois do Comecar e bateu em algo que bloqueia o caminho.</summary>
        public bool Bateu(int indice, float alturaDosPes)
        {
            Sonda sonda = Sondas[indice];
            return sonda.LidaEm != 0 && sonda.LidaEm >= _comecouEmTempoDoJogo && sonda.BateuEmObstaculo(alturaDosPes);
        }
    }
}

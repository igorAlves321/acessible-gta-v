namespace GtaAcessivel
{
    public enum MudancaDeAtraso { Nenhuma, FicouPraTras, Alcancou }

    /// <summary>
    /// Percebe quando um segurança fica pra trás e quando ele alcança o jogador.
    /// As duas distâncias são diferentes pra não falar sem parar na fronteira.
    /// </summary>
    public sealed class VigiaDeAtraso
    {
        private const float DistanciaPraTras = 80f;
        private const float DistanciaDePerto = 30f;
        private const int LongePorMs = 4000;

        private readonly Persistencia _longe = new Persistencia();

        public bool PraTras { get; private set; }

        public MudancaDeAtraso Atualizar(float distancia, int agora)
        {
            if (PraTras)
            {
                if (distancia > DistanciaDePerto)
                    return MudancaDeAtraso.Nenhuma;

                Zerar();
                return MudancaDeAtraso.Alcancou;
            }

            if (!_longe.Durou(distancia > DistanciaPraTras, agora, LongePorMs))
                return MudancaDeAtraso.Nenhuma;

            PraTras = true;
            return MudancaDeAtraso.FicouPraTras;
        }

        public void Zerar()
        {
            PraTras = false;
            _longe.Zerar();
        }
    }
}

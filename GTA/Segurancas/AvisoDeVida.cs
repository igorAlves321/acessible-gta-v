namespace GtaAcessivel
{
    /// <summary>Percebe quando a vida de um segurança cai pra três quartos, metade ou um quarto, e diz isso.</summary>
    internal static class AvisoDeVida
    {
        // Frações da vida em que o aviso é dito.
        private static readonly float[] Limites = { 0.75f, 0.5f, 0.25f };

        // Quantos limites a vida cruzou, como FaixasDeDano conta.
        private const int TresQuartos = 1;
        private const int Metade = 2;

        /// <summary>As faixas de cada segurança: 75%, 50% e 25% da vida.</summary>
        public static FaixasDeDano NovasFaixas() => new FaixasDeDano(Limites);

        /// <summary>Lê a vida de agora. Chame de vez em quando, mesmo com o aviso desligado, pra não falar uma queda antiga.</summary>
        /// <param name="avisar">Falso só guarda a faixa.</param>
        public static void Conferir(Seguranca seguranca, bool avisar)
        {
            if (!seguranca.FaixasDaVida.Piorou(Pessoas.FracaoDaVida(seguranca.Pessoa)) || !avisar)
                return;

            switch (seguranca.FaixasDaVida.Faixa)
            {
                case TresQuartos:
                    Fala.Pedir(Texto.De("{0}, três quartos da vida.", seguranca.Nome));
                    break;
                case Metade:
                    Fala.Pedir(Texto.De("{0}, metade da vida.", seguranca.Nome));
                    break;
                default:
                    // O último aviso antes da morte: corta o que estiver sendo dito.
                    Fala.Pedir(Texto.De("{0}, um quarto da vida.", seguranca.Nome), PrioridadeDaFala.Critica);
                    break;
            }
        }
    }
}

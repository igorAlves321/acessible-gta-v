using System.Linq;

namespace GtaAcessivel
{
    /// <summary>Percebe quando a vida de um segurança cai pra três quartos, metade ou um quarto, e diz isso.</summary>
    internal static class AvisoDeVida
    {
        /// <summary>Uma faixa da vida: a fração em que ela começa e o que é dito ao cair nela.</summary>
        private sealed class FaixaDaVida
        {
            public FaixaDaVida(float limite, string frase, PrioridadeDaFala prioridade)
            {
                Limite = limite;
                Frase = frase;
                Prioridade = prioridade;
            }

            public float Limite { get; }

            /// <summary>Em português, com {0} no lugar do nome. É traduzida na hora de falar.</summary>
            public string Frase { get; }

            public PrioridadeDaFala Prioridade { get; }
        }

        // Da maior pra menor, como FaixasDeDano pede. O último aviso antes da morte corta o que estiver sendo dito.
        private static readonly FaixaDaVida[] Faixas =
        {
            new FaixaDaVida(0.75f, "{0}, três quartos da vida.", PrioridadeDaFala.Informativa),
            new FaixaDaVida(0.5f, "{0}, metade da vida.", PrioridadeDaFala.Informativa),
            new FaixaDaVida(0.25f, "{0}, um quarto da vida.", PrioridadeDaFala.Critica),
        };

        /// <summary>As faixas de cada segurança, com os limites da tabela.</summary>
        public static FaixasDeDano NovasFaixas() => new FaixasDeDano(Faixas.Select(f => f.Limite).ToArray());

        /// <summary>Lê a vida de agora. Chame de vez em quando, mesmo com o aviso desligado, pra não falar uma queda antiga.</summary>
        /// <param name="avisar">Falso só guarda a faixa.</param>
        public static void Conferir(Seguranca seguranca, bool avisar)
        {
            FaixaDaVida caiu = FaixaNova(seguranca, Ler(seguranca));
            if (caiu != null && avisar)
                Falar(seguranca, caiu);
        }

        private static float Ler(Seguranca seguranca) => Pessoas.FracaoDaVida(seguranca.Pessoa);

        /// <summary>A faixa em que a vida acabou de cair, ou null se não piorou.</summary>
        private static FaixaDaVida FaixaNova(Seguranca seguranca, float fracao)
        {
            if (!seguranca.FaixasDaVida.Piorou(fracao))
                return null;

            // A faixa conta quantos limites a vida já cruzou: o último cruzado é o da faixa de agora.
            return Faixas[seguranca.FaixasDaVida.Faixa - 1];
        }

        private static void Falar(Seguranca seguranca, FaixaDaVida faixa) =>
            Fala.Pedir(Texto.De(faixa.Frase, seguranca.Nome), faixa.Prioridade);
    }
}

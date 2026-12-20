using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Onde a gente acha que uma pista fica: as duas pontas no chão, sem altura.</summary>
    internal sealed class SementeDePista
    {
        public SementeDePista(string nome, Vector2 pontaA, Vector2 pontaB)
        {
            Nome = nome;
            PontaA = pontaA;
            PontaB = pontaB;
        }

        /// <summary>Em português. É traduzido na hora de falar.</summary>
        public string Nome { get; }

        public Vector2 PontaA { get; }

        public Vector2 PontaB { get; }
    }

    /// <summary>
    /// As pistas que os voos usam. Fort Zancudo fica de fora: é base militar, e
    /// pousar lá dá procurado.
    ///
    /// De onde vêm os números: estimativa nossa, feita de memória do mapa do jogo
    /// e arredondada pra dezenas de metros. NÃO foram medidos no jogo nem tirados
    /// de outro mod. Por isso a MedicaoDePista confere cada uma no mapa de
    /// alturas do próprio jogo (plana, seca, sem prédio) e ajusta um pouco a
    /// posição e o ângulo. Quando der pra medir no jogo (o log grava a linha que
    /// a medição escolheu e onde o avião pousou), troque estes números pelos medidos.
    /// </summary>
    internal static class PistasConhecidas
    {
        public static readonly SementeDePista[] Todas =
        {
            new SementeDePista("Aeroporto de Los Santos", new Vector2(-1700f, -2850f), new Vector2(-1000f, -3250f)),
            new SementeDePista("Sandy Shores", new Vector2(1060f, 3075f), new Vector2(1700f, 3250f)),
            new SementeDePista("Pista McKenzie", new Vector2(1720f, 4680f), new Vector2(2120f, 4800f)),
        };
    }
}

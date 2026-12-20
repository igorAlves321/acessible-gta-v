namespace GtaAcessivel
{
    /// <summary>
    /// O que cada estilo de combate pede ao jogo (movimento e distância do alvo),
    /// e o nome e o jeito de cada um. Quem aplica numa pessoa é o JeitoDeLutar.
    /// </summary>
    internal static class EstilosDeCombate
    {
        /// <summary>O equilibrado é o do próprio jogo: não muda nada.</summary>
        public static bool MudaOJogo(EstiloDeCombate estilo) => estilo != EstiloDeCombate.Equilibrado;

        /// <summary>Correr pra cima só no agressivo. Os outros ficam na cobertura ou na área deles.</summary>
        public static int Movimento(EstiloDeCombate estilo) => estilo == EstiloDeCombate.Agressivo
            ? AtributosDeCombate.MovimentoAvanca
            : AtributosDeCombate.MovimentoDefensivo;

        public static int Alcance(EstiloDeCombate estilo)
        {
            switch (estilo)
            {
                case EstiloDeCombate.Agressivo:
                case EstiloDeCombate.ColadoEmMim:
                    return AtributosDeCombate.AlcancePerto;
                case EstiloDeCombate.DeLonge:
                    return AtributosDeCombate.AlcanceLonge;
                default:
                    return AtributosDeCombate.AlcanceMedio;
            }
        }

        /// <summary>Luta sem sair de perto do jogador, enquanto o segue.</summary>
        public static bool PrendeAoJogador(EstiloDeCombate estilo) => estilo == EstiloDeCombate.ColadoEmMim;

        public static string Nome(EstiloDeCombate estilo)
        {
            switch (estilo)
            {
                case EstiloDeCombate.Agressivo: return Texto.De("agressivo");
                case EstiloDeCombate.Defensivo: return Texto.De("defensivo");
                case EstiloDeCombate.DeLonge: return Texto.De("de longe");
                case EstiloDeCombate.ColadoEmMim: return Texto.De("colado em mim");
                default: return Texto.De("equilibrado");
            }
        }

        /// <summary>Uma frase do que o jogador vai notar, dita ao escolher.</summary>
        public static string Explicar(EstiloDeCombate estilo)
        {
            switch (estilo)
            {
                case EstiloDeCombate.Agressivo: return Texto.De("Avançam e chegam perto do inimigo.");
                case EstiloDeCombate.Defensivo: return Texto.De("Ficam na cobertura e não correm atrás de ninguém.");
                case EstiloDeCombate.DeLonge: return Texto.De("Atiram de longe, sem se aproximar.");
                case EstiloDeCombate.ColadoEmMim: return Texto.De("Lutam sem se afastar de você.");
                default: return Texto.De("Avançam quando dá e usam cobertura.");
            }
        }
    }
}

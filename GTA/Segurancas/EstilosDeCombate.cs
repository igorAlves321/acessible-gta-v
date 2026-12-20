using GTA;
using GTA.Native;
using static GtaAcessivel.AtributosDeCombate;

namespace GtaAcessivel
{
    /// <summary>Traduz o estilo de combate escolhido pro que o jogo entende, e diz o nome e o jeito de cada um.</summary>
    internal static class EstilosDeCombate
    {
        // Raio, em metros, da área em volta do jogador de onde o segurança "colado" não sai pra lutar.
        private const float RaioColadoEmMim = 8f;

        /// <summary>Serve pra quem acabou de chegar e pra trocar o estilo de quem já está na equipe.</summary>
        public static void Aplicar(Ped pessoa, EstiloDeCombate estilo)
        {
            bool agressivo = estilo == EstiloDeCombate.Agressivo;

            // Correr atrás do alvo tira o segurança de perto: só quem avança faz isso.
            bool correAtras = agressivo || estilo == EstiloDeCombate.Equilibrado;

            Mudar(pessoa, Agressivo, agressivo);
            Mudar(pessoa, PodeAvancarDeVez, agressivo);
            Mudar(pessoa, CorreAtrasDoAlvo, correAtras);
            MudarMovimento(pessoa, correAtras ? MovimentoAvanca : MovimentoDefensivo);
            MudarAlcance(pessoa, Alcance(estilo));
            Prender(pessoa, estilo == EstiloDeCombate.ColadoEmMim);
        }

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

        private static int Alcance(EstiloDeCombate estilo)
        {
            switch (estilo)
            {
                case EstiloDeCombate.Agressivo:
                case EstiloDeCombate.ColadoEmMim:
                    return AlcancePerto;
                case EstiloDeCombate.DeLonge:
                    return AlcanceLonge;
                default:
                    return AlcanceMedio;
            }
        }

        /// <summary>Uma área presa ao jogador, que anda com ele: o segurança luta sem sair dela.</summary>
        private static void Prender(Ped pessoa, bool colado)
        {
            if (colado)
                Function.Call(Hash.SET_PED_DEFENSIVE_SPHERE_ATTACHED_TO_PED, pessoa, Game.Player.Character,
                    0f, 0f, 0f, RaioColadoEmMim, false);
            else
                Function.Call(Hash.REMOVE_PED_DEFENSIVE_AREA, pessoa, false);
        }
    }
}

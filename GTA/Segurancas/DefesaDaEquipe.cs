using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Manda os seguranças livres contra quem está atacando o jogador. O jogo já faz
    /// eles reagirem; isto cobre quem ele deixa passar, como um ataque por trás.
    /// </summary>
    internal static class DefesaDaEquipe
    {
        private const float AlcanceDaDefesa = 60f;

        /// <param name="inimigos">Do mais perto pro mais longe. Seguranças não podem estar aqui.</param>
        public static void Distribuir(IReadOnlyList<Seguranca> equipe, IReadOnlyList<Ped> inimigos, Ped jogador)
        {
            List<Ped> atacantes = Atacantes(inimigos, jogador);
            if (atacantes.Count == 0)
                return;

            int proximo = 0;
            foreach (Seguranca seguranca in equipe)
            {
                Ped alvo = atacantes[proximo % atacantes.Count];
                if (!PodeLutar(seguranca, alvo))
                    continue;

                seguranca.Pessoa.Task.FightAgainst(alvo);
                proximo++;
            }
        }

        /// <summary>Sem a polícia: mandar atirar nela só aumentaria o nível de procurado.</summary>
        private static List<Ped> Atacantes(IReadOnlyList<Ped> inimigos, Ped jogador)
        {
            var atacantes = new List<Ped>();
            foreach (Ped inimigo in inimigos)
            {
                if (inimigo.Exists() && !inimigo.IsDead && inimigo.IsInCombatAgainst(jogador) && !Pessoas.EhDaLei(inimigo))
                    atacantes.Add(inimigo);
            }

            return atacantes;
        }

        private static bool PodeLutar(Seguranca seguranca, Ped alvo)
        {
            return seguranca.Vivo
                && seguranca.Ordem != OrdemDoSeguranca.EmServico
                && !seguranca.SegurandoFogo
                && !seguranca.Pessoa.IsInCombat
                && seguranca.Pessoa.Position.DistanceTo(alvo.Position) <= AlcanceDaDefesa;
        }
    }
}

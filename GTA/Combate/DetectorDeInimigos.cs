using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quem é inimigo. Pedestre comum nunca é: precisa estar em combate
    /// com o jogador, ser de um grupo que odeia o dele, ou ser da polícia
    /// enquanto o jogador está procurado.
    /// </summary>
    public static class DetectorDeInimigos
    {
        /// <summary>Os inimigos vivos, do mais perto pro mais longe.</summary>
        public static List<Ped> Filtrar(IEnumerable<Ped> pessoas, Ped jogador)
        {
            bool procurado = Game.Player.WantedLevel > 0;
            var inimigos = new List<Ped>();
            foreach (Ped pessoa in pessoas)
            {
                if (EhInimigo(pessoa, jogador, procurado))
                    inimigos.Add(pessoa);
            }

            Vector3 origem = jogador.Position;
            inimigos.Sort((a, b) =>
                origem.DistanceToSquared(a.Position).CompareTo(origem.DistanceToSquared(b.Position)));
            return inimigos;
        }

        /// <param name="procurado">Se o jogador tem estrela de procurado agora: aí a polícia conta.</param>
        public static bool EhInimigo(Ped pessoa, Ped jogador, bool procurado)
        {
            if (!pessoa.Exists() || pessoa.IsDead || !pessoa.IsVisible)
                return false;
            if (pessoa.IsInCombatAgainst(jogador))
                return true;

            // Quem corre do jogador não é perigo, e bicho só conta quando ataca.
            if (!pessoa.IsHuman || pessoa.IsFleeing)
                return false;

            return pessoa.GetRelationshipWithPed(jogador) == Relationship.Hate
                || (procurado && Pessoas.EhDaLei(pessoa));
        }
    }
}

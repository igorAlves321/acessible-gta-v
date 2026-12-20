using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quem está com arma de fogo na mão por perto, antes de atirar. Ficam de
    /// fora quem já luta contra o jogador (o combate avisa como inimigo), os
    /// companheiros (o grupo dele e quem gosta dele, como o Lamar numa missão) e, com
    /// estrela, a polícia, que o aviso de inimigos já cobre.
    /// Cada pessoa é avisada uma vez enquanto segura a arma; guardou e sacou de
    /// novo, é avisada de novo.
    /// </summary>
    internal sealed class VigiaDeArmados
    {
        // Tipos de IS_PED_ARMED: 2 explosivo, 4 arma de fogo. Faca e taco ficam de fora.
        private const int ArmaDeFogoOuExplosivo = 2 | 4;

        private readonly HashSet<int> _armados = new HashSet<int>();
        private readonly HashSet<int> _avisados = new HashSet<int>();

        /// <summary>Os armados ainda não avisados, do mais perto pro mais longe.</summary>
        /// <param name="ignorar">Quem nunca conta, como os seguranças.</param>
        public List<Ped> NaoAvisados(IEnumerable<Ped> pessoas, Ped eu, Func<Ped, bool> ignorar)
        {
            int grupoDoJogador = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player);
            bool procurado = Game.Player.WantedLevel > 0;
            _armados.Clear();
            var novos = new List<Ped>();
            foreach (Ped pessoa in pessoas)
            {
                if (!Armado(pessoa, eu) || ignorar(pessoa) || Companheiro(pessoa, eu, grupoDoJogador)
                    || (procurado && Pessoas.EhDaLei(pessoa)))
                    continue;

                _armados.Add(pessoa.Handle);
                if (!_avisados.Contains(pessoa.Handle))
                    novos.Add(pessoa);
            }

            // Quem guardou a arma ou saiu do alcance pode ser avisado de novo depois.
            _avisados.IntersectWith(_armados);

            novos.Sort((a, b) => a.Position.DistanceToSquared(eu.Position)
                .CompareTo(b.Position.DistanceToSquared(eu.Position)));
            return novos;
        }

        public void Avisou(IEnumerable<Ped> pessoas)
        {
            foreach (Ped pessoa in pessoas)
                _avisados.Add(pessoa.Handle);
        }

        public void Esquecer()
        {
            _armados.Clear();
            _avisados.Clear();
        }

        private static bool Companheiro(Ped pessoa, Ped eu, int grupoDoJogador)
        {
            if (Function.Call<bool>(Hash.IS_PED_GROUP_MEMBER, pessoa, grupoDoJogador))
                return true;

            // No Script Hook V .NET os nomes estão deslocados: Companion é "respeita",
            // Respect é "gosta" e Like é "ignora" (veja Relationship.cs dele). Quem só
            // ignora o jogador não é companheiro e continua sendo avisado.
            Relationship relacao = pessoa.GetRelationshipWithPed(eu);
            return relacao == Relationship.Companion || relacao == Relationship.Respect;
        }

        private static bool Armado(Ped pessoa, Ped eu)
        {
            return pessoa.Exists() && !pessoa.IsDead && pessoa != eu && pessoa.IsHuman
                && Function.Call<bool>(Hash.IS_PED_ARMED, pessoa, ArmaDeFogoOuExplosivo)
                && !pessoa.IsInCombatAgainst(eu);
        }
    }
}

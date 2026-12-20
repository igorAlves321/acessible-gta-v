using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quem está com arma de fogo na mão por perto, antes de atirar. Quem
    /// já luta contra o jogador fica de fora: esse o combate já avisa como inimigo.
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
            _armados.Clear();
            var novos = new List<Ped>();
            foreach (Ped pessoa in pessoas)
            {
                if (!Armado(pessoa, eu) || ignorar(pessoa))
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

        private static bool Armado(Ped pessoa, Ped eu)
        {
            return pessoa.Exists() && !pessoa.IsDead && pessoa != eu && pessoa.IsHuman
                && Function.Call<bool>(Hash.IS_PED_ARMED, pessoa, ArmaDeFogoOuExplosivo)
                && !pessoa.IsInCombatAgainst(eu);
        }
    }
}

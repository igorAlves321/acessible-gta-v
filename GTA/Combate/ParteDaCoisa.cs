using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Um lugar de um veículo ou objeto onde a mira presa pode ficar, como o motorista ou um pneu.</summary>
    public sealed class ParteDaCoisa
    {
        private readonly Func<Entity, string> _nome;
        private readonly Func<Entity, Ped, IEnumerable<Vector3>> _pontos;

        /// <param name="chave">Fica igual em todo alvo: é o que guarda a escolha do jogador de um alvo pro outro.</param>
        /// <param name="nome">O que é falado, pela coisa ("piloto" num helicóptero, "motorista" num carro).</param>
        /// <param name="altura">De 0 (chão) a 1 (topo). Dá a nota do bipe da troca.</param>
        /// <param name="pontos">Onde mirar, na ordem de preferência. Vazio quando a coisa não tem essa parte agora.</param>
        public ParteDaCoisa(string chave, Func<Entity, string> nome, float altura, Func<Entity, Ped, IEnumerable<Vector3>> pontos)
        {
            Chave = chave;
            _nome = nome;
            Altura = altura;
            _pontos = pontos;
        }

        public string Chave { get; }

        public float Altura { get; }

        public string Nome(Entity coisa) => _nome(coisa);

        public IEnumerable<Vector3> Pontos(Entity coisa, Ped jogador) => _pontos(coisa, jogador);
    }
}

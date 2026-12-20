using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Um alvo da mira presa que não é pessoa a pé: um veículo, por enquanto.</summary>
    public sealed class CoisaNaMira
    {
        private readonly Func<string> _nome;

        private CoisaNaMira(Entity entidade, Func<string> nome, IReadOnlyList<ParteDaCoisa> partes, string chaveDoPadrao)
        {
            Entidade = entidade;
            _nome = nome;
            Partes = partes;
            ChaveDaPartePadrao = chaveDoPadrao;
        }

        public static CoisaNaMira DeVeiculo(Vehicle veiculo) =>
            new CoisaNaMira(veiculo, () => Veiculos.Nome(veiculo), PartesDoVeiculo.Todas, PartesDoVeiculo.ChaveDoMeio);

        public Entity Entidade { get; }

        public Vehicle Veiculo => Entidade as Vehicle;

        /// <summary>De onde contar a distância e o ângulo até o centro da tela.</summary>
        public Vector3 Centro => Entidade.Position;

        /// <summary>Todas as partes que esse tipo de coisa pode ter, de cima pra baixo. Algumas podem faltar agora.</summary>
        public IReadOnlyList<ParteDaCoisa> Partes { get; }

        /// <summary>Onde mirar quando o jogador não escolheu, ou a escolha dele não existe nesta coisa.</summary>
        public string ChaveDaPartePadrao { get; }

        public string Nome => _nome();

        public bool Existe => Entidade.Exists();

        /// <summary>Veículo destruído. O jogo trata como morto.</summary>
        public bool Destruida => Entidade.Exists() && Entidade.IsDead;

        public bool MesmaQue(CoisaNaMira outra) => outra != null && outra.Entidade.Handle == Entidade.Handle;
    }
}

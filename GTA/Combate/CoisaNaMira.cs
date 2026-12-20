using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Um alvo da mira presa que não é pessoa a pé: um veículo, um objeto ou um
    /// ponto marcado no mapa, sem nada em cima (como o fim de um rastro de gasolina).
    /// </summary>
    public sealed class CoisaNaMira
    {
        private readonly Func<string> _nome;

        private CoisaNaMira(Entity entidade, Blip marcador, Func<string> nome, IReadOnlyList<ParteDaCoisa> partes, string chaveDoPadrao)
        {
            Entidade = entidade;
            Marcador = marcador;
            _nome = nome;
            Partes = partes;
            ChaveDaPartePadrao = chaveDoPadrao;
        }

        public static CoisaNaMira DeVeiculo(Vehicle veiculo) =>
            new CoisaNaMira(veiculo, null, () => Veiculos.Nome(veiculo), PartesDoVeiculo.Todas, PartesDoVeiculo.ChaveDoMeio);

        /// <param name="nome">O que o objeto é, já pronto pra falar ("Vitrine").</param>
        public static CoisaNaMira DeObjeto(Prop objeto, string nome) =>
            new CoisaNaMira(objeto, null, () => nome, PartesDeObjetoEPonto.DoObjeto, PartesDeObjetoEPonto.ChaveDoCentro);

        public static CoisaNaMira DePonto(Blip marcador) =>
            new CoisaNaMira(null, marcador, () => Texto.De("Ponto marcado"), PartesDeObjetoEPonto.DoPonto, PartesDeObjetoEPonto.ChaveDoCentro);

        /// <summary>O veículo ou objeto. Null num ponto marcado.</summary>
        public Entity Entidade { get; }

        /// <summary>O marcador do ponto. Null em veículo e objeto.</summary>
        public Blip Marcador { get; }

        public Vehicle Veiculo => Entidade as Vehicle;

        /// <summary>De onde contar a distância e o ângulo até o centro da tela.</summary>
        public Vector3 Centro => Entidade != null ? Entidade.Position : Terreno.ComAlturaSeFaltar(Marcador.Position);

        /// <summary>Todas as partes que esse tipo de coisa pode ter, de cima pra baixo. Algumas podem faltar agora.</summary>
        public IReadOnlyList<ParteDaCoisa> Partes { get; }

        /// <summary>Onde mirar quando o jogador não escolheu, ou a escolha dele não existe nesta coisa.</summary>
        public string ChaveDaPartePadrao { get; }

        public string Nome => _nome();

        public bool Existe => Entidade != null ? Entidade.Exists() : Marcador.Exists();

        /// <summary>Veículo destruído. O jogo trata como morto. Objeto e ponto não contam.</summary>
        public bool Destruida => Entidade is Vehicle veiculo && veiculo.Exists() && veiculo.IsDead;

        public bool MesmaQue(CoisaNaMira outra)
        {
            if (outra == null)
                return false;
            if (Entidade != null)
                return outra.Entidade != null && outra.Entidade.Handle == Entidade.Handle;
            return outra.Marcador != null && outra.Marcador.Handle == Marcador.Handle;
        }
    }
}

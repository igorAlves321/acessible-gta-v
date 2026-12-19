using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Pra onde ir e o que se sabe do lugar.</summary>
    public sealed class DestinoDeTeleporte
    {
        public DestinoDeTeleporte(string nome, Vector3 posicao, bool alturaConhecida, bool pontoExato)
        {
            Nome = nome;
            Posicao = posicao;
            AlturaConhecida = alturaConhecida;
            PontoExato = pontoExato;
        }

        public string Nome { get; }

        public Vector3 Posicao { get; }

        /// <summary>O waypoint não tem altura confiável; os marcadores têm.</summary>
        public bool AlturaConhecida { get; }

        /// <summary>A pé, chega em cima do ponto (início de missão) em vez de num lugar livre ao lado.</summary>
        public bool PontoExato { get; }
    }
}

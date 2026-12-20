using System.Linq;

namespace GtaAcessivel
{
    /// <summary>
    /// Divide uma saúde (de uma parte do veículo, da vida de uma pessoa) em faixas
    /// e percebe quando ela cai pra uma faixa pior. Conserto ou cura sobe a faixa sem aviso.
    /// </summary>
    public sealed class FaixasDeDano
    {
        private static readonly float[] LimitesDoVeiculo = { 0.75f, 0.5f, 0.25f, 0.1f };

        private readonly float[] _limites;

        /// <summary>As faixas do veículo: 75%, 50%, 25% e 10%.</summary>
        public FaixasDeDano() : this(LimitesDoVeiculo)
        {
        }

        /// <param name="limites">Frações de 0 a 1, da maior pra menor.</param>
        public FaixasDeDano(params float[] limites)
        {
            _limites = limites;
        }

        /// <summary>Quantos limites a saúde já cruzou na última leitura: 0 com ela cheia.</summary>
        public int Faixa { get; private set; }

        /// <summary>Guarda a faixa de agora sem contar como piora, como ao entrar num veículo já batido.</summary>
        public void Comecar(float fracao) => Faixa = Contar(fracao);

        /// <summary>True se a saúde caiu pra uma faixa pior que a da última leitura.</summary>
        public bool Piorou(float fracao)
        {
            int nova = Contar(fracao);
            bool piorou = nova > Faixa;
            Faixa = nova;
            return piorou;
        }

        private int Contar(float fracao) => _limites.Count(limite => fracao <= limite);
    }
}

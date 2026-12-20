using System.Linq;

namespace GtaAcessivel
{
    /// <summary>
    /// Divide a saúde de uma parte do veículo em faixas (75%, 50%, 25% e 10%) e
    /// percebe quando ela cai pra uma faixa pior. Conserto sobe a faixa sem aviso.
    /// </summary>
    internal sealed class FaixasDeDano
    {
        private static readonly float[] Limites = { 0.75f, 0.5f, 0.25f, 0.1f };

        private int _faixa;

        /// <summary>Guarda a faixa de agora sem contar como piora, como ao entrar num veículo já batido.</summary>
        public void Comecar(float fracao) => _faixa = Faixa(fracao);

        /// <summary>True se a saúde caiu pra uma faixa pior que a da última leitura.</summary>
        public bool Piorou(float fracao)
        {
            int nova = Faixa(fracao);
            bool piorou = nova > _faixa;
            _faixa = nova;
            return piorou;
        }

        /// <summary>Quantos limites a saúde já cruzou: 0 com o veículo inteiro, 4 abaixo de 10%.</summary>
        private static int Faixa(float fracao) => Limites.Count(limite => fracao <= limite);
    }
}

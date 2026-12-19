using System;
using System.Collections.Generic;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Uma curva forte da rua e a velocidade que ela aguenta.</summary>
    public sealed class CurvaAFrente
    {
        /// <summary>Menos que isso a rua só entorta: não é curva forte.</summary>
        private const float ViradaMinima = 25f; // graus

        /// <summary>Nós mais perto que isso, virando pro mesmo lado, são a mesma curva.</summary>
        private const float DistanciaEntreNosDaCurva = 30f;

        /// <summary>O quanto de um trecho reto a curva de verdade usa, no máximo.</summary>
        private const float MetadeMaximaDoArco = 15f;

        /// <summary>Força lateral tranquila pra um carro comum, em m/s².</summary>
        private const float AceleracaoLateral = 5f;

        private CurvaAFrente(Vector3 ponto, float distancia, float graus, float arco)
        {
            Ponto = ponto;
            Distancia = Math.Max(0f, distancia);
            Graus = graus;
            float raio = arco / (Math.Abs(graus) * (float)Math.PI / 180f);
            VelocidadeSegura = (float)Math.Sqrt(AceleracaoLateral * raio);
        }

        public Vector3 Ponto { get; }

        /// <summary>Metros até o começo da curva.</summary>
        public float Distancia { get; }

        /// <summary>Quanto ela vira. Positivo = direita.</summary>
        public float Graus { get; }

        /// <summary>Em m/s.</summary>
        public float VelocidadeSegura { get; }

        public string Lado => Graus > 0f ? "direita" : "esquerda";

        /// <summary>O quanto é preciso frear, em m/s², pra chegar na curva na velocidade segura.</summary>
        public float FreadaNecessaria(float velocidade)
        {
            float sobra = velocidade * velocidade - VelocidadeSegura * VelocidadeSegura;
            return sobra <= 0f ? 0f : sobra / (2f * Math.Max(Distancia, 1f));
        }

        /// <summary>A maior velocidade de agora que ainda dá pra baixar com essa freada.</summary>
        public float VelocidadePermitida(float freada)
        {
            return (float)Math.Sqrt(VelocidadeSegura * VelocidadeSegura + 2f * freada * Distancia);
        }

        /// <summary>De todas as curvas do caminho, a que pede a freada mais forte agora. Null se nenhuma pede.</summary>
        public static CurvaAFrente MaisUrgente(CaminhoAFrente caminho, Vector3 posicao, float velocidade)
        {
            CurvaAFrente maisUrgente = null;
            float maiorFreada = 0f;
            foreach (CurvaAFrente curva in Achar(caminho, posicao))
            {
                float freada = curva.FreadaNecessaria(velocidade);
                if (freada > maiorFreada)
                {
                    maiorFreada = freada;
                    maisUrgente = curva;
                }
            }

            return maisUrgente;
        }

        private static IEnumerable<CurvaAFrente> Achar(CaminhoAFrente caminho, Vector3 posicao)
        {
            IReadOnlyList<TrechoDePista> trechos = caminho.Trechos;
            for (int i = 0; i + 1 < trechos.Count; i++)
            {
                float graus = ViradaDepoisDe(trechos, i);
                float entradaDaCurva = Math.Min(trechos[i].Comprimento / 2f, MetadeMaximaDoArco);
                float arco = entradaDaCurva;
                int ultimo = i;

                // Junta os nós seguintes que continuam a mesma curva.
                while (ultimo + 2 < trechos.Count && trechos[ultimo + 1].Comprimento < DistanciaEntreNosDaCurva
                    && ViradaDepoisDe(trechos, ultimo + 1) * graus > 0f)
                {
                    ultimo++;
                    graus += ViradaDepoisDe(trechos, ultimo);
                    arco += trechos[ultimo].Comprimento;
                }

                arco += Math.Min(trechos[ultimo + 1].Comprimento / 2f, MetadeMaximaDoArco);
                if (Math.Abs(graus) >= ViradaMinima)
                {
                    float distancia = caminho.DistanciaAteOFimDo(i, posicao) - entradaDaCurva;
                    yield return new CurvaAFrente(trechos[i].Fim, distancia, graus, arco);
                }

                i = ultimo;
            }
        }

        private static float ViradaDepoisDe(IReadOnlyList<TrechoDePista> trechos, int indice)
        {
            return Geometria.GrausPraDireita(trechos[indice].Rumo, trechos[indice + 1].Rumo);
        }
    }
}

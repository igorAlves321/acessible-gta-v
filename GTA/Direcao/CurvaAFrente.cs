using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Uma curva forte da rua, do primeiro ao último nó, e a velocidade que ela aguenta.</summary>
    public sealed class CurvaAFrente
    {
        /// <summary>Menos que isso a rua só entorta: não é curva forte.</summary>
        private const float ViradaMinima = 25f; // graus

        /// <summary>Um nó que vira menos que isso não começa, não continua nem acaba uma curva.</summary>
        private const float ViradaQueConta = 3f; // graus

        /// <summary>Nós mais perto que isso, virando pro mesmo lado, são a mesma curva.</summary>
        private const float DistanciaEntreNosDaCurva = 30f;

        /// <summary>O quanto de um trecho reto a curva de verdade usa, no máximo.</summary>
        private const float MetadeMaximaDoArco = 15f;

        /// <summary>Força lateral tranquila pra um carro comum, em m/s².</summary>
        private const float AceleracaoLateral = 5f;

        private readonly List<Vector3> _nos;

        private CurvaAFrente(List<Vector3> nos, float distancia, float graus, float velocidadeSegura)
        {
            _nos = nos;
            Distancia = Math.Max(0f, distancia);
            Graus = graus;
            VelocidadeSegura = velocidadeSegura;
        }

        /// <summary>Metros até o começo da curva. Zero = o carro já está nela.</summary>
        public float Distancia { get; }

        /// <summary>Quanto ela vira. Positivo = direita.</summary>
        public float Graus { get; }

        /// <summary>Em m/s.</summary>
        public float VelocidadeSegura { get; }

        public Vector3 UltimoNo => _nos[_nos.Count - 1];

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

        /// <summary>
        /// O mesmo pedaço de rua? Andando, os primeiros nós ficam pra trás e
        /// aparecem outros no fim, mas sempre sobra algum em comum.
        /// </summary>
        public bool MesmaCurva(CurvaAFrente outra) => _nos.Any(no => outra._nos.Any(o => CaminhoAFrente.MesmoPonto(no, o)));

        public static List<CurvaAFrente> Achar(CaminhoAFrente caminho, Vector3 posicao)
        {
            var curvas = new List<CurvaAFrente>();
            IReadOnlyList<TrechoDePista> trechos = caminho.Trechos;
            for (int i = 0; i + 1 < trechos.Count; i++)
            {
                float graus = ViradaDepoisDe(trechos, i);
                if (Math.Abs(graus) < ViradaQueConta)
                    continue;

                float entrada = Math.Min(trechos[i].Comprimento / 2f, MetadeMaximaDoArco);
                float arco = entrada;
                var nos = new List<Vector3> { trechos[i].Fim };
                int primeiro = i;
                for (int proximo = ProximoNoDaCurva(trechos, i, graus); proximo > 0; proximo = ProximoNoDaCurva(trechos, i, graus))
                {
                    for (int k = i + 1; k <= proximo; k++)
                        arco += trechos[k].Comprimento;
                    graus += ViradaDepoisDe(trechos, proximo);
                    nos.Add(trechos[proximo].Fim);
                    i = proximo;
                }

                arco += Math.Min(trechos[i + 1].Comprimento / 2f, MetadeMaximaDoArco);
                if (Math.Abs(graus) >= ViradaMinima)
                    curvas.Add(new CurvaAFrente(nos, caminho.DistanciaAteOFimDo(primeiro, posicao) - entrada,
                        graus, VelocidadeNoArco(arco, graus)));
            }

            return curvas;
        }

        /// <summary>
        /// O próximo nó que continua virando pro mesmo lado, ou -1. Nó quase reto
        /// no meio não acaba a curva: a rua do jogo treme um pouco.
        /// </summary>
        private static int ProximoNoDaCurva(IReadOnlyList<TrechoDePista> trechos, int indice, float graus)
        {
            float andou = 0f;
            for (int i = indice + 1; i + 1 < trechos.Count; i++)
            {
                andou += trechos[i].Comprimento;
                if (andou >= DistanciaEntreNosDaCurva)
                    return -1;

                float virada = ViradaDepoisDe(trechos, i) * Math.Sign(graus);
                if (virada >= ViradaQueConta)
                    return i;
                if (virada <= -ViradaQueConta)
                    return -1;
            }

            return -1;
        }

        private static float VelocidadeNoArco(float arco, float graus)
        {
            float raio = arco / (Math.Abs(graus) * (float)Math.PI / 180f);
            return (float)Math.Sqrt(AceleracaoLateral * raio);
        }

        private static float ViradaDepoisDe(IReadOnlyList<TrechoDePista> trechos, int indice)
        {
            return Geometria.GrausPraDireita(trechos[indice].Rumo, trechos[indice + 1].Rumo);
        }
    }
}

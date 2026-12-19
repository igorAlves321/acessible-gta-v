using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Quanto virar o volante pra passar por um ponto à frente: a roda segue o
    /// arco de círculo que sai do carro e passa pelo ponto.
    /// </summary>
    public static class CorrecaoDeFaixa
    {
        // Onde mirar: segundos de viagem à frente, entre um mínimo e um máximo em
        // metros. Perto demais o carro ziguezagueia; longe demais corta a curva.
        private const float SegundosDeMira = 0.9f;
        private const float MiraMinima = 7f;
        private const float MiraMaxima = 30f;

        private const float EntreEixosPorComprimento = 0.6f;

        // O quanto a roda vira com o volante todo virado vem do próprio veículo, em
        // radianos. A leitura depende da versão do jogo. Fora de 15 a 80 graus não é
        // roda de veículo nenhum: um número pequeno demais faria o mod virar tudo de
        // uma vez. Aí vale 45 graus, que erra pro lado de virar de menos.
        private const float MenorViradaTotal = 0.26f;
        private const float MaiorViradaTotal = 1.4f;
        private const float ViradaTotalSemLeitura = 0.785f;

        // Correção máxima: devagar dá pra fazer a curva; rápido, só um toque.
        private const float CorrecaoMaximaDevagar = 0.8f;
        private const float CorrecaoMaximaRapido = 0.35f;
        private const float VelocidadeRapida = 25f; // m/s, 90 km/h

        public static float DistanciaDaMira(float velocidade)
        {
            return Numeros.Limitar(velocidade * SegundosDeMira, MiraMinima, MiraMaxima);
        }

        /// <summary>De -1 (esquerda) a 1 (direita).</summary>
        public static float Calcular(Vehicle veiculo, Vector3 mira, float velocidade, float forca)
        {
            Geometria.LadoDoAlvo(veiculo, mira, out _, out float direita);
            var (tras, frente) = veiculo.Model.Dimensions;
            return Calcular(direita, Geometria.Distancia2D(veiculo.Position, mira), frente.Y - tras.Y,
                ViradaTotal(veiculo), velocidade, forca);
        }

        /// <summary>Em radianos.</summary>
        public static float ViradaTotal(Vehicle veiculo)
        {
            HandlingData dados = veiculo.HandlingData;
            return ViradaConfiavel(dados != null && dados.IsValid ? dados.SteeringLock : 0f);
        }

        public static float ViradaConfiavel(float lida)
        {
            return lida >= MenorViradaTotal && lida <= MaiorViradaTotal ? lida : ViradaTotalSemLeitura;
        }

        /// <param name="direita">O quanto a mira está à direita do rumo do carro, de -1 a 1.</param>
        /// <param name="distancia">Metros até a mira.</param>
        /// <param name="comprimento">Do carro, em metros.</param>
        /// <param name="viradaTotal">Ângulo da roda com o volante todo virado, em radianos.</param>
        /// <param name="velocidade">Em m/s.</param>
        /// <param name="forca">Multiplicador escolhido pelo jogador.</param>
        public static float Calcular(float direita, float distancia, float comprimento,
            float viradaTotal, float velocidade, float forca)
        {
            float curvatura = 2f * direita / Math.Max(1f, distancia);
            float entreEixos = comprimento * EntreEixosPorComprimento;
            float volante = (float)Math.Atan(entreEixos * curvatura) / viradaTotal * forca;

            float maxima = CorrecaoMaximaDevagar
                + (CorrecaoMaximaRapido - CorrecaoMaximaDevagar) * Numeros.Limitar01(velocidade / VelocidadeRapida);
            return Numeros.Limitar(volante, -maxima, maxima);
        }
    }
}

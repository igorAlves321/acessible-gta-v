using System;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Transforma direções em palavras: pontos cardeais e lados em relação ao jogador.</summary>
    public static class Bussola
    {
        // No sentido do relógio, a partir do norte, de 45 em 45 graus.
        private static readonly string[] Pontos =
        {
            "norte", "nordeste", "leste", "sudeste", "sul", "sudoeste", "oeste", "noroeste",
        };

        private static readonly string[] PontosComPreposicao =
        {
            "ao norte", "a nordeste", "a leste", "a sudeste", "ao sul", "a sudoeste", "a oeste", "a noroeste",
        };

        /// <summary>Pra onde uma direção aponta, sem preposição ("nordeste").</summary>
        public static string PontoCardeal(Vector3 direcao) => Pontos[Setor(Graus(direcao.X, direcao.Y))];

        /// <summary>
        /// Ponto cardeal do Heading do GTA, que começa no norte e cresce no
        /// sentido contrário ao do relógio (90 = oeste).
        /// </summary>
        public static string PontoCardealDoHeading(float heading) => Pontos[Setor(-heading)];

        /// <summary>Direção de um deslocamento no mapa, pronta pra frase ("a nordeste", "ao sul").</summary>
        public static string Direcao(float dx, float dy) => PontosComPreposicao[Setor(Graus(dx, dy))];

        /// <summary>Direção de um vetor no mapa, pronta pra frase ("a nordeste", "ao sul").</summary>
        public static string Direcao(Vector3 vetor) => Direcao(vetor.X, vetor.Y);

        /// <summary>Onde o alvo está em relação a quem anda: à frente, à direita, atrás...</summary>
        public static string LadoRelativo(float frente, float direita)
        {
            // Graus no sentido do relógio a partir da frente do jogador.
            double graus = Math.Atan2(direita, frente) * 180.0 / Math.PI;
            double absoluto = Math.Abs(graus);
            string lado = graus > 0 ? "direita" : "esquerda";

            if (absoluto <= 22.5)
                return "à frente";
            if (absoluto <= 67.5)
                return "à frente pela " + lado;
            if (absoluto <= 112.5)
                return "à " + lado;
            if (absoluto <= 157.5)
                return "atrás pela " + lado;
            return "atrás";
        }

        /// <summary>Graus no sentido do relógio a partir do norte (90 = leste).</summary>
        private static double Graus(float dx, float dy) => Math.Atan2(dx, dy) * 180.0 / Math.PI;

        /// <summary>Em qual das 8 fatias da bússola os graus caem. 0 é o norte.</summary>
        private static int Setor(double graus)
        {
            double positivo = (graus % 360.0 + 360.0) % 360.0;
            return (int)Math.Floor((positivo + 22.5) / 45.0) % 8;
        }
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Vira a câmera do jogo pra um ponto, pra mira presa. A pé, o giro do jogo é
    /// em relação ao corpo do jogador; sentado num veículo, em relação ao veículo.
    /// </summary>
    public static class CameraDaMira
    {
        // Vetor mais curto que isso não tem direção: o ponto está dentro da câmera.
        private const float TamanhoMinimo = 0.0001f;

        /// <summary>
        /// Graus entre o centro da tela e o ponto. A conta é feita aqui, com o
        /// cosseno limitado a [-1, 1]: com a mira bem em cima, o arredondamento passa
        /// de 1, o arco-cosseno dá NaN, e quem está na mira sairia da lista.
        /// </summary>
        public static float AnguloDoCentro(Vector3 ponto)
        {
            Vector3 centro = GameplayCamera.Direction;
            Vector3 ateOPonto = ponto - GameplayCamera.Position;
            float tamanhos = centro.Length() * ateOPonto.Length();
            if (tamanhos < TamanhoMinimo)
                return 0f;

            float cosseno = Numeros.Limitar(Vector3.Dot(centro, ateOPonto) / tamanhos, -1f, 1f);
            return Graus(Math.Acos(cosseno));
        }

        /// <summary>
        /// Chame a cada frame: a câmera anda quando gira, então a conta se acerta em alguns frames.
        /// </summary>
        public static void Apontar(Ped jogador, Vector3 ponto)
        {
            Vector3 rumo = ponto - GameplayCamera.Position;
            float noChao = Geometria.SemAltura(rumo).Length();

            // O heading do GTA começa no norte e cresce no sentido contrário ao do relógio.
            float heading = Graus(Math.Atan2(-rumo.X, rumo.Y));
            float pitch = Graus(Math.Atan2(rumo.Z, noChao));

            ReferenciaDoGiro(jogador, out float headingDaReferencia, out float pitchDaReferencia);
            GameplayCamera.RelativeHeading = PeloLadoMaisCurto(heading - headingDaReferencia);
            GameplayCamera.RelativePitch = pitch - pitchDaReferencia;
        }

        /// <summary>
        /// Em relação a quê o jogo conta o giro da câmera. A pé é o corpo, de pé no chão.
        /// No veículo, o jogo não diz: a diferença entre o giro de verdade e o relativo dá a referência.
        /// </summary>
        private static void ReferenciaDoGiro(Ped jogador, out float heading, out float pitch)
        {
            if (!jogador.IsInVehicle())
            {
                heading = jogador.Heading;
                pitch = 0f;
                return;
            }

            Vector3 giro = GameplayCamera.Rotation;
            heading = giro.Z - GameplayCamera.RelativeHeading;
            pitch = giro.X - GameplayCamera.RelativePitch;
        }

        private static float Graus(double radianos) => (float)(radianos * 180.0 / Math.PI);

        /// <summary>O mesmo giro, entre -180 e 180 graus.</summary>
        private static float PeloLadoMaisCurto(float graus)
        {
            float resto = graus % 360f;
            if (resto > 180f)
                return resto - 360f;
            return resto < -180f ? resto + 360f : resto;
        }
    }
}

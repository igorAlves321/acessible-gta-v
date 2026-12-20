using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Contas de posição no plano do chão (sem a altura), pra todo recurso
    /// medir distância e lado do mesmo jeito. No mapa do GTA, X cresce pro
    /// leste e Y cresce pro norte.
    /// </summary>
    public static class Geometria
    {
        private const float TamanhoMinimo = 0.0001f;

        public static float Distancia2D(Vector3 a, Vector3 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Tira a altura do vetor.</summary>
        public static Vector3 SemAltura(Vector3 v) => new Vector3(v.X, v.Y, 0f);

        /// <summary>Direção no plano do chão, com tamanho 1. Sem direção nenhuma, devolve o norte.</summary>
        public static Vector3 DirecaoNoChao(Vector3 v)
        {
            Vector3 plano = SemAltura(v);
            float tamanho = plano.Length();
            return tamanho > TamanhoMinimo ? plano / tamanho : new Vector3(0f, 1f, 0f);
        }

        /// <summary>A direita de quem olha pra "frente": 90 graus no sentido do relógio, visto de cima.</summary>
        public static Vector3 ADireitaDe(Vector3 frente) => new Vector3(frente.Y, -frente.X, 0f);

        /// <summary>Quantos graus virar de uma direção pra outra. Positivo = pra direita.</summary>
        public static float GrausPraDireita(Vector3 de, Vector3 para)
        {
            return (float)(Math.Atan2(Vector3.Dot(ADireitaDe(de), para), Vector3.Dot(de, para)) * 180.0 / Math.PI);
        }

        /// <summary>Heading do GTA: 0 = norte, cresce no sentido contrário ao do relógio (90 = oeste).</summary>
        public static float HeadingDe(Vector3 direcao)
        {
            return (float)((Math.Atan2(-direcao.X, direcao.Y) * 180.0 / Math.PI + 360.0) % 360.0);
        }

        /// <summary>Direção no chão pra onde um Heading do GTA aponta.</summary>
        public static Vector3 DirecaoDoHeading(float heading)
        {
            double radianos = heading * Math.PI / 180.0;
            return new Vector3((float)-Math.Sin(radianos), (float)Math.Cos(radianos), 0f);
        }

        /// <summary>
        /// Quanto o alvo está à frente e à direita de uma entidade, de -1 a 1.
        /// No carro, a frente do jogador é a frente do carro.
        /// </summary>
        public static void LadoDoAlvo(Entity quem, Vector3 alvo, out float frente, out float direita) =>
            LadoDoAlvo(quem.Position, quem.ForwardVector, alvo, out frente, out direita);

        /// <summary>
        /// Quanto o alvo está à frente e à direita de quem está em "de" olhando pra "adiante",
        /// de -1 a 1. Serve pra câmera, que a pé decide pra onde as teclas de andar levam.
        /// </summary>
        public static void LadoDoAlvo(Vector3 de, Vector3 adiante, Vector3 alvo, out float frente, out float direita)
        {
            Vector3 ateOAlvo = SemAltura(alvo - de);
            if (ateOAlvo.Length() < 0.001f)
            {
                // Em cima do alvo: não há lado.
                frente = 1f;
                direita = 0f;
                return;
            }

            Vector3 rumo = DirecaoNoChao(ateOAlvo);
            Vector3 olhando = DirecaoNoChao(adiante);
            frente = Vector3.Dot(olhando, rumo);
            direita = Vector3.Dot(ADireitaDe(olhando), rumo);
        }

        /// <summary>O próprio centro e, depois, anéis cada vez maiores em volta dele, na mesma altura.</summary>
        public static IEnumerable<Vector3> PontosEmVolta(Vector3 centro, float passo, float raioMaximo, int porAnel)
        {
            yield return centro;
            for (float raio = passo; raio <= raioMaximo; raio += passo)
            {
                for (int i = 0; i < porAnel; i++)
                {
                    double angulo = 2.0 * Math.PI * i / porAnel;
                    yield return centro + new Vector3(
                        (float)Math.Cos(angulo) * raio, (float)Math.Sin(angulo) * raio, 0f);
                }
            }
        }
    }
}

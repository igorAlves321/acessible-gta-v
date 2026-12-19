using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Alturas do terreno. O chão exato só existe perto do jogador, onde o jogo
    /// carregou o cenário. O mapa de alturas vale no mapa inteiro, mas é grosseiro:
    /// serve pra voar com folga, não pra pousar.
    /// </summary>
    public static class Relevo
    {
        /// <summary>De onde a busca do chão começa a descer. Passa do pico mais alto do mapa.</summary>
        private const float AlturaDaBusca = 1000f;

        private const float PassoDaRota = 100f;

        /// <summary>Chão exato debaixo do céu naquele ponto. False se o cenário de lá não está carregado.</summary>
        public static bool TentarChao(Vector3 ponto, out float altura)
        {
            var saida = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD,
                ponto.X, ponto.Y, AlturaDaBusca, saida, false, false);
            altura = achou ? saida.GetResult<float>() : 0f;
            return achou;
        }

        /// <summary>O mais alto do quadrado em volta do ponto, com prédios. Nunca abaixo do mar.</summary>
        public static float MaisAltoEmVolta(Vector3 centro, float raio)
        {
            float altura = Function.Call<float>(Hash.GET_APPROX_HEIGHT_FOR_AREA,
                centro.X - raio, centro.Y - raio, centro.X + raio, centro.Y + raio);
            return Math.Max(0f, altura);
        }

        /// <summary>O mais alto no mapa de alturas naquele ponto.</summary>
        public static float MaisAltoEm(Vector3 ponto)
        {
            return Function.Call<float>(Hash.GET_APPROX_HEIGHT_FOR_POINT, ponto.X, ponto.Y);
        }

        /// <summary>O mais baixo no mapa de alturas naquele ponto: o chão, sem os prédios.</summary>
        public static float MaisBaixoEm(Vector3 ponto)
        {
            return Function.Call<float>(Hash.GET_APPROX_FLOOR_FOR_POINT, ponto.X, ponto.Y);
        }

        /// <summary>O mais alto da linha reta entre dois pontos, olhando "folgaLateral" metros pra cada lado.</summary>
        public static float MaisAltoNaRota(Vector3 de, Vector3 ate, float folgaLateral)
        {
            int passos = (int)Math.Ceiling(Geometria.Distancia2D(de, ate) / PassoDaRota);
            float maior = MaisAltoEmVolta(de, folgaLateral);
            for (int i = 1; i <= passos; i++)
            {
                Vector3 ponto = de + (ate - de) * ((float)i / passos);
                maior = Math.Max(maior, MaisAltoEmVolta(ponto, folgaLateral));
            }

            return maior;
        }
    }
}

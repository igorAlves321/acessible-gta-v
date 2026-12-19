using System;
using System.Collections.Generic;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre chão, água e rua num ponto do mapa. Só respondem onde o jogo já carregou.</summary>
    public static class Terreno
    {
        private const float AlturaMaximaDoMapa = 850f;
        private const float PassoDaBusca = 25f;

        /// <summary>Duas leituras mais próximas que isso são a mesma superfície.</summary>
        private const float MesmaSuperficie = 0.5f;

        // Inclui ruas de terra e estacionamentos, que o trânsito não usa.
        private const int TodasAsRuas = 1;

        // Sobra acima do ponto pra achar a superfície da água, mesmo com o fundo bem abaixo.
        private const float BuscaDaAguaAcima = 100f;

        /// <summary>O primeiro chão abaixo do ponto. False se não há ou ainda não carregou.</summary>
        public static bool TentarChao(Vector3 ponto, out float altura)
        {
            var saida = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD,
                ponto.X, ponto.Y, ponto.Z, saida, false, false);
            altura = achou ? saida.GetResult<float>() : 0f;
            return achou;
        }

        /// <summary>Todas as superfícies na vertical do ponto (telhado, rua, túnel), da mais alta pra mais baixa.</summary>
        public static List<float> Superficies(Vector3 ponto)
        {
            var alturas = new List<float>();
            for (float z = AlturaMaximaDoMapa; z > 0f; z -= PassoDaBusca)
            {
                if (!TentarChao(new Vector3(ponto.X, ponto.Y, z), out float chao))
                    continue;
                if (alturas.Count == 0 || Math.Abs(alturas[alturas.Count - 1] - chao) > MesmaSuperficie)
                    alturas.Add(chao);
            }

            return alturas;
        }

        /// <summary>Altura da superfície da água no ponto. False se não há água ali.</summary>
        public static bool TentarAgua(Vector3 ponto, out float altura)
        {
            var saida = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES,
                ponto.X, ponto.Y, ponto.Z + BuscaDaAguaAcima, saida);
            altura = achou ? saida.GetResult<float>() : 0f;
            return achou;
        }

        /// <summary>Ponto de rua mais perto e o rumo dela.</summary>
        /// <param name="contarAltura">False quando a altura do ponto não é conhecida.</param>
        public static bool TentarRua(Vector3 ponto, bool contarAltura, out Vector3 rua, out float rumo)
        {
            var saidaDaRua = new OutputArgument();
            var saidaDoRumo = new OutputArgument();
            float pesoDaAltura = contarAltura ? 3f : 0f;
            bool achou = Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING,
                ponto.X, ponto.Y, ponto.Z, saidaDaRua, saidaDoRumo, TodasAsRuas, pesoDaAltura, 0f);

            rua = achou ? saidaDaRua.GetResult<Vector3>() : Vector3.Zero;
            rumo = achou ? saidaDoRumo.GetResult<float>() : 0f;
            return achou;
        }
    }
}

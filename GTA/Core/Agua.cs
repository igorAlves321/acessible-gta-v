using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre mar, lago e rio.</summary>
    public static class Agua
    {
        // Sobra acima do ponto pra achar a superfície, mesmo com o fundo bem abaixo.
        private const float BuscaAcima = 100f;

        /// <summary>Altura da água parada no ponto, sem as ondas. Serve mesmo partindo do fundo.</summary>
        public static bool TentarNivelSemOndas(Vector3 ponto, out float altura)
        {
            var saida = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES,
                ponto.X, ponto.Y, ponto.Z + BuscaAcima, saida);
            altura = achou ? saida.GetResult<float>() : 0f;
            return achou;
        }

        /// <summary>
        /// Altura da superfície da água naquele ponto. O mar também existe debaixo
        /// da terra perto da costa: quem chama compara com a altura do chão.
        /// </summary>
        public static bool TentarSuperficie(Vector3 ponto, out float altura)
        {
            var saida = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_WATER_HEIGHT, ponto.X, ponto.Y, ponto.Z, saida);
            altura = achou ? saida.GetResult<float>() : 0f;
            return achou;
        }
    }
}

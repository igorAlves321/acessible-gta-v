using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre mar, lago e rio.</summary>
    public static class Agua
    {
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

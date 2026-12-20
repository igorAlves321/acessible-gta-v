using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre mar, lago e rio.</summary>
    public static class Agua
    {
        // Sobra acima do ponto pra achar a superfície, mesmo com o fundo bem abaixo.
        private const float BuscaAcima = 100f;

        /// <summary>Água até esta altura abaixo do chão já conta, pela imprecisão do mapa de alturas.</summary>
        private const float MargemDoMapaDeAlturas = 0.5f;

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
        /// Se a água cobre o chão no ponto, pelo mapa de alturas. Vale no mapa inteiro,
        /// longe do jogador, mas é grosseiro: serve pra recusar um destino, não pra pousar.
        /// </summary>
        public static bool CobreOChao(Vector3 ponto) => CobreOChao(ponto, Relevo.MaisBaixoEm(ponto));

        /// <param name="chao">O chão do mapa de alturas no ponto, já lido por quem chama.</param>
        public static bool CobreOChao(Vector3 ponto, float chao)
        {
            return TentarNivelSemOndas(new Vector3(ponto.X, ponto.Y, chao), out float agua)
                && agua > chao - MargemDoMapaDeAlturas;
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

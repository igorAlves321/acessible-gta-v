using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Se um veículo cabe num lugar sem cair em cima de outro veículo (nem de uma
    /// pessoa, se pedido). Compara as distâncias com o tamanho dos dois: um
    /// caminhão parado ao lado ocupa mais que o ponto do meio dele.
    /// </summary>
    public static class EspacoParaVeiculo
    {
        /// <summary>Metade do maior veículo comum (caminhão com reboque), em metros: a busca vai além do raio até isso.</summary>
        private const float MaiorMeioComprimento = 12f;

        /// <param name="lugar">Onde o centro do veículo vai ficar.</param>
        /// <param name="veiculo">O veículo que vai pra lá. Ele e quem está nele não contam.</param>
        /// <param name="folga">Metros livres em volta, além do tamanho dos dois.</param>
        /// <param name="contarPessoas">Pessoa a pé no lugar também ocupa.</param>
        public static bool Livre(Vector3 lugar, Vehicle veiculo, float folga, bool contarPessoas)
        {
            float raio = MeioComprimento(veiculo) + folga;
            foreach (Vehicle outro in World.GetNearbyVehicles(lugar, raio + MaiorMeioComprimento))
            {
                if (outro.Handle != veiculo.Handle
                    && Geometria.Distancia2D(lugar, outro.Position) < raio + MeioComprimento(outro))
                    return false;
            }

            if (!contarPessoas)
                return true;

            foreach (Ped pessoa in World.GetNearbyPeds(lugar, raio))
            {
                if (!pessoa.IsInVehicle())
                    return false;
            }

            return true;
        }

        private static float MeioComprimento(Vehicle veiculo)
        {
            (Vector3 minimo, Vector3 maximo) = veiculo.Model.Dimensions;
            return (maximo.Y - minimo.Y) / 2f;
        }
    }
}

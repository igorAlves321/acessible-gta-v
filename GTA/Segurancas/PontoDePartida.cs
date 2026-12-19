using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Acha uma rua livre, nem perto nem longe demais, pro mordomo sair de carro.</summary>
    internal static class PontoDePartida
    {
        private const float RaioDaBusca = 90f;
        private const int Direcoes = 8;
        private const float DistanciaMinima = 50f;
        private const float DistanciaMaxima = 200f;
        private const float EspacoLivre = 6f;

        public static bool Tentar(Vector3 jogador, out Vector3 rua, out float rumo)
        {
            foreach (Vector3 ponto in Geometria.PontosEmVolta(jogador, RaioDaBusca, RaioDaBusca, Direcoes))
            {
                if (!Terreno.TentarRua(ponto, true, out rua, out rumo))
                    continue;

                float distancia = Geometria.Distancia2D(jogador, rua);
                if (distancia >= DistanciaMinima && distancia <= DistanciaMaxima
                    && World.GetNearbyVehicles(rua, EspacoLivre).Length == 0)
                    return true;
            }

            rua = Vector3.Zero;
            rumo = 0f;
            return false;
        }
    }
}

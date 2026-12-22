using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Os pontos da rua que o carro vai fazer, um a cada PassoM, começando nele. Vêm da
    /// rota do GPS, que sabe em que esquina virar. Sem rota, seguem a rua em frente até
    /// onde o mod sabe.
    /// </summary>
    internal sealed class RuaAFrente
    {
        public const float PassoM = 10f;

        /// <summary>Dá pra frear de uns 200 km/h nessa distância.</summary>
        private const float AlcanceM = 220f;

        /// <summary>Mais longe que isso do carro, a rota é de outro lugar, ou ainda está sendo calculada.</summary>
        private const float ComecoLongeM = 40f;

        /// <summary>Com um waypoint em outro lugar, a rota dele não é a do carro.</summary>
        private const float MesmoDestinoM = 50f;

        // O jogo guarda uma rota do waypoint e outra dos marcadores com rota, como os de missão.
        private const int RotaDoWaypoint = 0;
        private const int RotaDoMarcador = 1;

        private readonly CaminhoAFrente _caminho = new CaminhoAFrente();

        public void Limpar() => _caminho.Limpar();

        /// <param name="destinoDoMapa">Null quando o carro não vai pro destino do mapa, como na fuga.</param>
        /// <returns>Vazia quando não dá pra saber a rua.</returns>
        public List<Vector3> Ler(Vehicle veiculo, Vector3? destinoDoMapa, int agora)
        {
            if (destinoDoMapa != null)
            {
                List<Vector3> rota = LerRota(veiculo.Position, EhOWaypoint(destinoDoMapa.Value) ? RotaDoWaypoint : RotaDoMarcador);
                if (rota.Count > 0)
                    return rota;
            }

            return LerCaminho(veiculo, agora);
        }

        private static bool EhOWaypoint(Vector3 destino) =>
            Game.IsWaypointActive && Geometria.Distancia2D(World.WaypointPosition, destino) < MesmoDestinoM;

        private static List<Vector3> LerRota(Vector3 aqui, int qual)
        {
            var pontos = new List<Vector3>();
            var saida = new OutputArgument();
            for (float metros = 0f; metros <= AlcanceM; metros += PassoM)
            {
                if (!Function.Call<bool>(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, saida, true, metros, qual))
                    break;

                Vector3 ponto = saida.GetResult<Vector3>();
                if (pontos.Count == 0 && Geometria.Distancia2D(ponto, aqui) > ComecoLongeM)
                    break;

                // Depois do fim, o jogo repete o último ponto.
                if (pontos.Count > 0 && Geometria.Distancia2D(ponto, pontos[pontos.Count - 1]) < 1f)
                    break;
                pontos.Add(ponto);
            }

            return pontos;
        }

        private List<Vector3> LerCaminho(Vehicle veiculo, int agora)
        {
            var pontos = new List<Vector3>();
            _caminho.Atualizar(veiculo.Position, veiculo.ForwardVector, AlcanceM, agora);
            if (!_caminho.Confiavel)
                return pontos;

            for (float metros = 0f; metros <= AlcanceM; metros += PassoM)
            {
                if (!_caminho.TentarPontoAFrente(veiculo.Position, metros, trecho => 0f, out Vector3 ponto))
                    break;
                pontos.Add(ponto);
            }

            return pontos;
        }
    }
}

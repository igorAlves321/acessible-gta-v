using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Profundidade e fundo do mar debaixo de quem mergulha ou do submarino.</summary>
    internal static class LeituraDaAgua
    {
        /// <summary>Mais fundo que isso o raio não procura: o mar do mapa é mais raso.</summary>
        private const float BuscaDoFundoM = 300f;

        /// <summary>Metros abaixo da superfície, ou false se não há água ali.</summary>
        public static bool TentarProfundidade(Vector3 ponto, out float metros)
        {
            metros = 0f;
            if (!Agua.TentarNivelSemOndas(ponto, out float superficie))
                return false;

            metros = superficie - ponto.Z;
            return true;
        }

        /// <summary>Metros até o fundo, logo abaixo de quem mergulha. False se o raio não achou fundo.</summary>
        public static bool TentarDistanciaDoFundo(Entity quem, out float metros)
        {
            Vector3 de = quem.Position;
            RaycastResult raio = World.Raycast(de, de - Vector3.WorldUp * BuscaDoFundoM, IntersectFlags.Map, quem);
            metros = raio.DidHit ? de.Z - raio.HitPosition.Z : 0f;
            return raio.DidHit;
        }

        /// <summary>No submarino ou nadando debaixo d'água: quando o guia faz sentido.</summary>
        public static bool Mergulhando(Ped eu, out Vehicle submarino)
        {
            submarino = null;
            Vehicle veiculo = eu.IsInVehicle() ? eu.CurrentVehicle : null;
            if (veiculo != null && veiculo.Exists() && veiculo.IsSubmarine)
            {
                submarino = veiculo;
                return true;
            }

            return eu.IsSwimmingUnderWater;
        }
    }
}

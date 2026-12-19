using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Um fogo achado perto do jogador.</summary>
    public sealed class FogoAchado
    {
        public Vector3 Posicao;
        public float Distancia;

        /// <summary>É um veículo em chamas que ainda não explodiu.</summary>
        public bool EhVeiculo;

        public string Descrever()
        {
            return (EhVeiculo ? Texto.De("Veículo pegando fogo") : Texto.De("Fogo")) + ", "
                + TextoDePosicao.DoJogadorAte(Posicao);
        }
    }

    /// <summary>Pergunta ao jogo onde tem fogo.</summary>
    public static class LeitorDeFogo
    {
        /// <summary>
        /// O fogo que mais importa no raio, ou null. Veículo em chamas vem antes
        /// do fogo no chão, porque explode.
        /// </summary>
        public static FogoAchado Procurar(Entity eu, float raio)
        {
            return VeiculoEmChamas(eu, raio) ?? FogoMaisPerto(eu.Position, raio);
        }

        /// <summary>Motor ou tanque abaixo de zero é como o jogo marca o veículo que queima e vai explodir.</summary>
        public static bool EstaEmChamas(Vehicle veiculo)
        {
            return !veiculo.IsDead
                && (veiculo.IsOnFire || veiculo.EngineHealth < 0f || veiculo.PetrolTankHealth < 0f);
        }

        private static FogoAchado VeiculoEmChamas(Entity eu, float raio)
        {
            FogoAchado achado = null;
            float menor = raio;
            foreach (Vehicle veiculo in World.GetNearbyVehicles(eu.Position, raio))
            {
                if (!veiculo.Exists() || veiculo == eu || !EstaEmChamas(veiculo))
                    continue;

                float distancia = eu.Position.DistanceTo(veiculo.Position);
                if (distancia > menor)
                    continue;

                menor = distancia;
                achado = new FogoAchado { Posicao = veiculo.Position, Distancia = distancia, EhVeiculo = true };
            }

            return achado;
        }

        private static FogoAchado FogoMaisPerto(Vector3 aqui, float raio)
        {
            if (Function.Call<int>(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, aqui.X, aqui.Y, aqui.Z, raio) <= 0)
                return null;

            var saida = new OutputArgument();
            if (!Function.Call<bool>(Hash.GET_CLOSEST_FIRE_POS, saida, aqui.X, aqui.Y, aqui.Z))
                return null;

            Vector3 posicao = saida.GetResult<Vector3>();
            float distancia = aqui.DistanceTo(posicao);
            return distancia <= raio ? new FogoAchado { Posicao = posicao, Distancia = distancia } : null;
        }
    }
}

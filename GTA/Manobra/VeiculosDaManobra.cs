using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Veículos sem marcador que podem ser alvo do guia de manobra: o trem mais perto
    /// (pra pular nele andando) e o veículo andando mais perto à sua frente (pra
    /// entrar no baú de um caminhão em movimento). Só roda quando o jogador troca de
    /// alvo, nunca no tick.
    /// </summary>
    public static class VeiculosDaManobra
    {
        // Mais longe que isso, um trem não é manobra: é viagem.
        private const float AlcanceDoTremM = 150f;

        // O caminhão em que se entra andando está colado na frente.
        private const float AlcanceDoVeiculoAFrenteM = 60f;

        // Abaixo disso o veículo está parado ou estacionando.
        private const float AndandoMs = 2f;

        /// <summary>O vagão ou a locomotiva mais perto, ou null.</summary>
        public static Vehicle TremMaisPerto(Ped jogador)
        {
            Vehicle meu = Veiculos.AtualDe(jogador);
            Vector3 aqui = jogador.Position;
            Vehicle maisPerto = null;
            float menor = float.MaxValue;

            foreach (Vehicle veiculo in World.GetNearbyVehicles(jogador, AlcanceDoTremM))
            {
                if (!veiculo.Exists() || !veiculo.IsTrain || EhOMeu(veiculo, meu))
                    continue;

                float distancia = Geometria.Distancia2D(aqui, veiculo.Position);
                if (distancia < menor)
                {
                    menor = distancia;
                    maisPerto = veiculo;
                }
            }

            return maisPerto;
        }

        /// <summary>O veículo andando mais perto à sua frente (trem não conta: tem o dele), ou null.</summary>
        public static Vehicle AndandoAFrente(Ped jogador)
        {
            Vehicle meu = Veiculos.AtualDe(jogador);
            Entity eu = Corpo.De(jogador);
            Vehicle maisPerto = null;
            float menor = float.MaxValue;

            foreach (Vehicle veiculo in World.GetNearbyVehicles(jogador, AlcanceDoVeiculoAFrenteM))
            {
                if (!veiculo.Exists() || veiculo.IsTrain || veiculo.IsTrailer || EhOMeu(veiculo, meu) || veiculo.Speed < AndandoMs)
                    continue;

                Geometria.LadoDoAlvo(eu, veiculo.Position, out float frente, out _);
                if (frente <= 0f)
                    continue;

                float distancia = Geometria.Distancia2D(eu.Position, veiculo.Position);
                if (distancia < menor)
                {
                    menor = distancia;
                    maisPerto = veiculo;
                }
            }

            return maisPerto;
        }

        private static bool EhOMeu(Vehicle veiculo, Vehicle meu) => meu != null && veiculo.Handle == meu.Handle;
    }
}

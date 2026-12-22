using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O pé de quem joga: a cada instante, a velocidade que o piloto de carro deve pedir ao
    /// jogo. Na reta livre é o limite do carro; antes da esquina e do trânsito, menos. Quem
    /// vira o volante e desvia continua sendo o jogo.
    /// </summary>
    internal sealed class RitmoDoPiloto
    {
        private const int IntervaloMs = 200;

        /// <summary>Sem saber como é a rua, a mais rápida que já andou bem nos testes.</summary>
        private const float SemSaberARuaMs = 30f;

        private const float AlcanceDosCarrosM = 150f;

        /// <summary>A de um carro comum, se o jogo não disser.</summary>
        private const float AderenciaComum = 2f;

        private const int IntervaloDoRegistroMs = 5000;

        // O que o jogo estima fora disso não é de um carro andando na rua.
        private const int MenorLimiteKmh = 60;
        private const int MaiorLimiteKmh = 250;

        private readonly Intervalo _vez = new Intervalo(IntervaloMs);
        private readonly Intervalo _registro = new Intervalo(IntervaloDoRegistroMs);
        private readonly RuaAFrente _rua = new RuaAFrente();
        private readonly float _naEsquinaMs;

        /// <param name="naEsquinaMs">A velocidade pra chegar onde a rua conhecida acaba.</param>
        public RitmoDoPiloto(float naEsquinaMs)
        {
            _naEsquinaMs = naEsquinaMs;
        }

        /// <summary>O mais rápido que o jogo diz que este veículo anda, de 10 em 10.</summary>
        public static int LimiteDoCarroKmh(Vehicle veiculo)
        {
            float ms = Function.Call<float>(Hash.GET_VEHICLE_ESTIMATED_MAX_SPEED, veiculo);
            int kmh = (int)(ms * TextoDeVelocidade.KmhPorMetroPorSegundo / 10f) * 10;
            return Numeros.Limitar(kmh, MenorLimiteKmh, MaiorLimiteKmh);
        }

        public void Reiniciar() => _rua.Limpar();

        /// <summary>A velocidade pra pedir agora, em m/s, ou null se ainda não é hora de mudar.</summary>
        /// <param name="limiteMs">A mais alta permitida, com a rua livre.</param>
        /// <param name="destinoDoMapa">Pra onde o carro vai, se for o destino do mapa.</param>
        public float? Conferir(Vehicle veiculo, float limiteMs, Vector3? destinoDoMapa)
        {
            int agora = Game.GameTime;
            if (!_vez.Passou(agora))
                return null;

            List<Vector3> rua = _rua.Ler(veiculo, destinoDoMapa, agora);
            float curvas = SemSaberARuaMs, carros = float.MaxValue;
            if (rua.Count > 1)
            {
                curvas = Math.Min(VelocidadeSegura.NasCurvas(rua, RuaAFrente.PassoM, Aderencia(veiculo)),
                    VelocidadeSegura.NoFimDaRua(rua.Count, RuaAFrente.PassoM, _naEsquinaMs));
                carros = VelocidadeSegura.AtrasDosOutros(rua, RuaAFrente.PassoM, veiculo.Position,
                    Veiculos.Largura(veiculo) / 2f, Veiculos.Comprimento(veiculo) / 2f, Outros(veiculo));
            }

            float pedida = Math.Min(limiteMs, Math.Min(curvas, carros));
            if (_registro.Passou(agora))
                Registrar(veiculo, rua.Count, curvas, carros, pedida);
            return pedida;
        }

        private static float Aderencia(Vehicle veiculo)
        {
            float lida = Function.Call<float>(Hash.GET_VEHICLE_MAX_TRACTION, veiculo);
            return lida > 0f ? lida : AderenciaComum;
        }

        private static IEnumerable<Obstaculo> Outros(Vehicle veiculo)
        {
            foreach (Vehicle outro in World.GetNearbyVehicles(veiculo.Position, AlcanceDosCarrosM))
            {
                if (outro == null || !outro.Exists() || outro == veiculo)
                    continue;

                yield return new Obstaculo
                {
                    Posicao = outro.Position,
                    Velocidade = outro.Velocity,
                    MeioComprimento = Veiculos.Comprimento(outro) / 2f,
                };
            }
        }

        private static void Registrar(Vehicle veiculo, int pontos, float curvas, float carros, float pedida)
        {
            Log.Info("Ritmo do piloto: a " + Kmh(veiculo.Speed) + " km/h, pedi " + Kmh(pedida) + ". Curvas deixam "
                + Kmh(curvas) + ", carros " + Kmh(carros) + ". Rua conhecida: " + pontos + " pontos.");
        }

        private static string Kmh(float ms) =>
            ms > 100f ? "livre" : (ms * TextoDeVelocidade.KmhPorMetroPorSegundo).ToString("F0");
    }
}

using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Carro, moto e caminhão: o próprio jogo dirige até o waypoint do mapa, ou
    /// fica passeando pela cidade se não houver waypoint.
    /// </summary>
    internal sealed class PilotoDeCarro : JeitoDeVeiculo
    {
        /// <summary>A tarefa do jogo para a uns 20 m antes do destino.</summary>
        private const float DistanciaDeParadaDaTarefa = 20f;

        /// <summary>Perto assim do destino e quase parado, conta como chegada.</summary>
        private const float RaioDeChegada = 30f;

        private const int TempoParadoAteReplanejarMs = 8000;

        /// <summary>Respeita sinal, para pra carros e pedestres e contorna obstáculos.</summary>
        private const VehicleDrivingFlags Estilo = VehicleDrivingFlags.DrivingModeStopForVehicles;

        private readonly RotaDeCarro _rota = new RotaDeCarro(
            DistanciaDeParadaDaTarefa, RaioDeChegada, TempoParadoAteReplanejarMs, Estilo);
        private Vector3? _destino;

        public PilotoDeCarro() : base(minimaKmh: 10, inicialKmh: 50, maximaKmh: 200)
        {
        }

        protected override string NomeDoVeiculo => "O carro";

        public override bool Serve(Vehicle veiculo) => veiculo != null && Veiculos.EhDeRua(veiculo);

        public override void Partir(Vector3? destino)
        {
            _rota.Preparar(Jogador, Veiculo);

            if (destino == null)
            {
                Passear();
                Fala.Pedir("Piloto automático passeando a " + VelocidadeKmh
                    + " quilômetros por hora. Marque um waypoint pra ir a um lugar.");
                return;
            }

            IrPara(destino.Value);
            float distancia = Geometria.Distancia2D(Jogador.Position, destino.Value);
            Fala.Pedir("Piloto automático indo pro waypoint a " + VelocidadeKmh
                + " quilômetros por hora. " + TextoDeDistancia.MetrosOuQuilometros(distancia) + ".");
        }

        public override void IrPara(Vector3 destino)
        {
            _destino = destino;
            _rota.IrPara(destino, VelocidadeMs);
        }

        public override FimDoPiloto Conferir()
        {
            if (_destino == null)
                return null;

            switch (_rota.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return new FimDoPiloto("Chegou ao destino. Você está no controle.");
                case AndamentoDaRota.Refeita:
                    Fala.Pedir("Recalculando a rota.");
                    Log.Info("Piloto parado há muito tempo. Tarefa refeita a "
                        + _rota.DistanciaQueFalta.ToString("F0") + " m do destino.");
                    return null;
                default:
                    return null;
            }
        }

        public override bool TarefaAindaEhMinha()
        {
            return TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE")
                || TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_WANDER");
        }

        protected override void AplicarVelocidade() => _rota.MudarVelocidade(VelocidadeMs);

        private void Passear()
        {
            _destino = null;
            _rota.Passear(VelocidadeMs);
        }
    }
}

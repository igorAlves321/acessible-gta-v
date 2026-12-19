using GTA;
using GTA.Math;
using GTA.Native;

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

        private const float VelocidadeDeChegada = 1.5f;
        private const int TempoParadoAteReplanejarMs = 8000;

        /// <summary>Respeita sinal, para pra carros e pedestres e contorna obstáculos.</summary>
        private static readonly int Estilo = (int)VehicleDrivingFlags.DrivingModeStopForVehicles;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoAteReplanejarMs);
        private Vector3? _destino;

        public PilotoDeCarro() : base(minimaKmh: 10, inicialKmh: 50, maximaKmh: 200)
        {
        }

        protected override string NomeDoVeiculo => "O carro";

        public override bool Serve(Vehicle veiculo) => veiculo != null && Veiculos.EhDeRua(veiculo);

        public override void Partir(Vector3? destino)
        {
            // Deixa o motorista (o próprio jogador) dirigindo bem e sem afobação.
            Function.Call(Hash.SET_DRIVER_ABILITY, Jogador, 1f);
            Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, Jogador, 0.5f);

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
            _parado.Reiniciar();

            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE,
                Jogador, Veiculo, destino.X, destino.Y, destino.Z,
                VelocidadeMs, Estilo, DistanciaDeParadaDaTarefa);
        }

        public override FimDoPiloto Conferir()
        {
            if (_destino == null)
                return null;

            float distancia = Geometria.Distancia2D(Jogador.Position, _destino.Value);
            if (distancia <= RaioDeChegada && Veiculo.Speed < VelocidadeDeChegada)
                return new FimDoPiloto("Chegou ao destino. Você está no controle.");

            // Parado longe do destino por muito tempo: manda a tarefa de novo.
            if (_parado.Travou(Veiculo.Speed, Game.GameTime))
            {
                Jogador.Task.ClearAll();
                IrPara(_destino.Value);
                Fala.Pedir("Recalculando a rota.");
                Log.Info("Piloto parado há muito tempo. Tarefa refeita a " + distancia.ToString("F0") + " m do destino.");
            }

            return null;
        }

        public override bool TarefaAindaEhMinha()
        {
            return TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE")
                || TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_WANDER");
        }

        protected override void AplicarVelocidade()
        {
            Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, Jogador, VelocidadeMs);
        }

        private void Passear()
        {
            _destino = null;
            Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, Jogador, Veiculo, VelocidadeMs, Estilo);
        }
    }
}

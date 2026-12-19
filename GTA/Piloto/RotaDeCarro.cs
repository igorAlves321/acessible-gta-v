using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    internal enum AndamentoDaRota
    {
        Indo,
        Chegou,

        /// <summary>Ficou parado tempo demais, e a tarefa foi dada de novo.</summary>
        Refeita,
    }

    /// <summary>
    /// Faz uma pessoa dirigir até um ponto e percebe quando ela chega ou empaca.
    /// Não fala nada: quem usa decide o que dizer. Serve pro jogador no piloto
    /// automático e pra qualquer outro motorista.
    /// </summary>
    internal sealed class RotaDeCarro
    {
        private const float VelocidadeDeChegada = 1.5f; // m/s

        private readonly float _distanciaDeParada;
        private readonly float _raioDeChegada;
        private readonly int _estilo;
        private readonly DetectorDeParado _parado;
        private Ped _motorista;
        private Vehicle _veiculo;
        private Vector3 _destino;
        private float _velocidadeMs;

        /// <param name="distanciaDeParada">A quantos metros do destino a tarefa do jogo para.</param>
        /// <param name="raioDeChegada">Perto assim do destino e quase parado, conta como chegada.</param>
        /// <param name="paradoAteRefazerMs">Quanto tempo parado até dar a tarefa de novo.</param>
        public RotaDeCarro(float distanciaDeParada, float raioDeChegada, int paradoAteRefazerMs, VehicleDrivingFlags estilo)
        {
            _distanciaDeParada = distanciaDeParada;
            _raioDeChegada = raioDeChegada;
            _estilo = (int)estilo;
            _parado = new DetectorDeParado(paradoAteRefazerMs);
        }

        public float DistanciaQueFalta => Geometria.Distancia2D(_veiculo.Position, _destino);

        /// <summary>Guarda quem dirige e deixa a pessoa dirigindo bem e sem afobação.</summary>
        public void Preparar(Ped motorista, Vehicle veiculo)
        {
            _motorista = motorista;
            _veiculo = veiculo;
            Function.Call(Hash.SET_DRIVER_ABILITY, motorista, 1f);
            Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, motorista, 0.5f);
        }

        public void IrPara(Vector3 destino, float velocidadeMs)
        {
            _destino = destino;
            _velocidadeMs = velocidadeMs;
            _parado.Reiniciar();

            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE,
                _motorista, _veiculo, destino.X, destino.Y, destino.Z,
                velocidadeMs, _estilo, _distanciaDeParada);
        }

        public void Passear(float velocidadeMs)
        {
            _velocidadeMs = velocidadeMs;
            Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, _motorista, _veiculo, velocidadeMs, _estilo);
        }

        /// <summary>Muda a velocidade da tarefa que já está em andamento.</summary>
        public void MudarVelocidade(float velocidadeMs)
        {
            _velocidadeMs = velocidadeMs;
            Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, _motorista, velocidadeMs);
        }

        /// <summary>Chame a cada meio segundo, mais ou menos, depois de IrPara.</summary>
        public AndamentoDaRota Conferir()
        {
            if (DistanciaQueFalta <= _raioDeChegada && _veiculo.Speed < VelocidadeDeChegada)
                return AndamentoDaRota.Chegou;

            if (!_parado.Travou(_veiculo.Speed, Game.GameTime))
                return AndamentoDaRota.Indo;

            _motorista.Task.ClearAll();
            IrPara(_destino, _velocidadeMs);
            return AndamentoDaRota.Refeita;
        }
    }
}

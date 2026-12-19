using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Barco e jet ski: vão até a água mais perto do destino e dizem o que falta por terra.</summary>
    internal sealed class PilotoDeBarco : JeitoDeVeiculo
    {
        private const float RaioDaTarefa = 10f;
        private const float RaioDeChegada = 25f;

        /// <summary>Só devolve o controle quase parado, pra embalo não levar o barco até a margem.</summary>
        private const float VelocidadeDeChegadaMs = 2f;

        /// <summary>Waypoint mais perto que isso do ponto na água é na própria água.</summary>
        private const float DistanciaQueNaoContaComoTerra = 30f;

        /// <summary>Daqui pra perto, dá pra conferir o fundo e escolher um ponto melhor.</summary>
        private const float DistanciaPraConferirOFundo = 150f;

        private const int TempoParadoMs = 8000;
        private const int TentativasNoMesmoLugar = 3;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoMs);
        private readonly Tentativas _tentativas = new Tentativas(TentativasNoMesmoLugar);

        private Vector3 _waypoint;
        private Vector3 _pontoNaAgua;
        private float _nivel;
        private bool _conferiuOFundo;

        public PilotoDeBarco() : base(minimaKmh: 20, inicialKmh: 60, maximaKmh: 150)
        {
        }

        protected override string AvisoDeQuebra => Texto.De("O barco quebrou.");

        public override bool Serve(Vehicle veiculo) => veiculo != null && veiculo.Type == VehicleType.Boat;

        public override string RecusaParaLigar() => Veiculo.IsInWater ? null : Texto.De("O barco não está na água.");

        public override string RecusaDoDestino(Vector3? destino)
        {
            if (destino == null)
                return Texto.De("Marque um waypoint pra ir de barco até perto dele.");

            return AguaPertoDoDestino.EstimarDeLonge(destino.Value, NivelDaAgua(), out _)
                ? null
                : Texto.De("Não achei água perto do destino que este barco alcance.");
        }

        public override void Partir(Vector3? destino)
        {
            IrPara(destino.Value);
            Fala.Pedir(Texto.De("Piloto de barco a {0} quilômetros por hora. {1}.", VelocidadeKmh, AteLa(_pontoNaAgua))
                + " " + FaltaPorTerra());
        }

        public override void IrPara(Vector3 destino)
        {
            _waypoint = destino;
            _nivel = NivelDaAgua();
            _conferiuOFundo = false;
            if (!AguaPertoDoDestino.EstimarDeLonge(destino, _nivel, out _pontoNaAgua))
                _pontoNaAgua = destino;

            _parado.Reiniciar();
            _tentativas.Reiniciar(Veiculo.Position);
            MandarNavegar();
        }

        public override FimDoPiloto Conferir()
        {
            float distancia = Geometria.Distancia2D(Veiculo.Position, _pontoNaAgua);
            if (!_conferiuOFundo && distancia <= DistanciaPraConferirOFundo)
            {
                ConferirOFundo();
                return null;
            }

            if (distancia <= RaioDeChegada && Veiculo.Speed < VelocidadeDeChegadaMs)
                return Chegada();

            return _parado.Travou(Veiculo.Speed, Game.GameTime) ? TentarDeNovo() : null;
        }

        protected override void AplicarVelocidade() => MandarNavegar();

        private void MandarNavegar()
        {
            Missao = VehicleMissionType.GoTo;
            Jogador.Task.StartBoatMission(Veiculo, _pontoNaAgua, Missao, VelocidadeMs,
                VehicleDrivingFlags.DrivingModeAvoidVehicles, RaioDaTarefa, BoatMissionFlags.DefaultSettings);
        }

        private void ConferirOFundo()
        {
            _conferiuOFundo = true;
            if (!AguaPertoDoDestino.AcharDePerto(_waypoint, _nivel, out Vector3 melhor))
                return;

            _pontoNaAgua = melhor;
            MandarNavegar();
        }

        private FimDoPiloto TentarDeNovo()
        {
            if (!_tentativas.PodeTentar(Veiculo.Position))
                return new FimDoPiloto(Texto.De("O barco não consegue avançar mais. Waypoint a {0}. Você está no controle.",
                    AteLa(_waypoint)));

            MandarNavegar();
            Fala.Pedir(Texto.De("Recalculando a rota."));
            return null;
        }

        private FimDoPiloto Chegada()
        {
            bool naAgua = Geometria.Distancia2D(Veiculo.Position, _waypoint) <= DistanciaQueNaoContaComoTerra;
            return new FimDoPiloto(naAgua
                ? Texto.De("Chegou ao destino. Você está no controle.")
                : Texto.De("Chegou ao ponto de água mais perto. Waypoint a {0}, por terra. Você está no controle.",
                    AteLa(_waypoint)));
        }

        private string FaltaPorTerra()
        {
            float falta = Geometria.Distancia2D(_pontoNaAgua, _waypoint);
            return falta <= DistanciaQueNaoContaComoTerra
                ? Texto.De("O destino fica na água.")
                : Texto.De("De lá faltam uns {0} por terra.", TextoDeDistancia.MetrosOuQuilometros(falta));
        }

        private float NivelDaAgua()
        {
            Vector3 aqui = Veiculo.Position;
            return Agua.TentarSuperficie(aqui, out float superficie) ? superficie : aqui.Z;
        }
    }
}

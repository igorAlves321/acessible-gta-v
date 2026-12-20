using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Segue um carro de longe, como nas missões de seguir alguém sem ser notado:
    /// acelera quando fica pra trás e freia quando chega perto demais. Não ultrapassa.
    /// </summary>
    internal sealed class SeguirDeLongeDeCarro : JeitoDeVeiculo
    {
        /// <summary>
        /// Desvia em vez de esperar o trânsito (parar atrás de um carro é perder o alvo)
        /// e aceita contramão e estrada de terra, por onde o alvo for.
        /// </summary>
        private const VehicleDrivingFlags Estilo = VehicleDrivingFlags.SwerveAroundAllVehicles
            | VehicleDrivingFlags.SteerAroundStationaryVehicles
            | VehicleDrivingFlags.SteerAroundPeds
            | VehicleDrivingFlags.SteerAroundObjects
            | VehicleDrivingFlags.AllowGoingWrongWay
            | VehicleDrivingFlags.ChangeLanesAroundObstructions
            | VehicleDrivingFlags.UseSwitchedOffNodes;

        /// <summary>Perto assim, o jogo dirige direto pro alvo em vez de seguir as ruas.</summary>
        private const float DistanciaDeLinhaReta = 15f;

        /// <summary>Quanto acelera a mais que o alvo por metro fora da distância pedida.</summary>
        private const float GanhoPorMetro = 0.25f;

        /// <summary>Teto, mesmo com o alvo fugindo: 150 km/h.</summary>
        private const float VelocidadeMaximaMs = 42f;

        private const int IntervaloDoRegistroMs = 5000;
        private const int TempoSemMotoristaMs = 2000;

        // Preso numa parede com o alvo longe: ré curta, como o piloto de perseguição.
        private const int TempoEmpacadoMs = 3000;
        private const float RaioDoMesmoLugar = 3f;
        private const int AcaoDeRe = 22;
        private const int DuracaoDaReMs = 1500;

        private readonly Func<Entity> _lerAlvo;
        private readonly DistanciaDeSeguir _distancia = new DistanciaDeSeguir(20f, 60f, 150f, 10f);
        private readonly Persistencia _semMotorista = new Persistencia();
        private readonly DetectorDeEmpacado _empacado = new DetectorDeEmpacado(TempoEmpacadoMs, RaioDoMesmoLugar);
        private readonly Intervalo _registro = new Intervalo(IntervaloDoRegistroMs);
        private Vehicle _alvo;
        private int _deReAte;

        /// <param name="lerAlvo">Quem o jogador escolheu com o marcador, ou null.</param>
        public SeguirDeLongeDeCarro(Func<Entity> lerAlvo) : base(minimaKmh: 0, inicialKmh: 0, maximaKmh: 0)
        {
            _lerAlvo = lerAlvo;
        }

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        /// <summary>
        /// O próprio jeito troca de alvo quando o jogador escolhe outra pessoa ou veículo.
        /// Escolher um lugar não larga o alvo: seguir de longe só para na tecla.
        /// </summary>
        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool Serve(Vehicle veiculo) =>
            veiculo != null && Veiculos.EhDeRua(veiculo) && CarroDoAlvo(_lerAlvo()) != null;

        /// <summary>O carro do alvo: ele mesmo, ou aquele em que a pessoa está, com alguém dirigindo.</summary>
        public static Vehicle CarroDoAlvo(Entity alvo)
        {
            Vehicle carro = alvo is Ped pessoa && pessoa.Exists() ? Veiculos.AtualDe(pessoa) : alvo as Vehicle;
            return carro != null && carro.Exists() && Veiculos.TemOutroMotorista(carro) ? carro : null;
        }

        public override void Partir(Vector3? destino)
        {
            RotaDeCarro.PrepararMotorista(Jogador);
            Seguir(CarroDoAlvo(_lerAlvo()));
            Fala.Pedir(Texto.De("Seguindo {0} de longe, {1}. Mantendo {2}. Setas mudam a distância.",
                Veiculos.Nome(_alvo), AteLa(_alvo.Position), TextoDeDistancia.Metros(_distancia.DesejadaM)));
        }

        /// <summary>O alvo anda: quem manda é ele, não um ponto no mapa.</summary>
        public override void IrPara(Vector3 destino)
        {
        }

        public override void MudarVelocidade(int sentido)
        {
            _distancia.Mudar(sentido);
            Mandar();
        }

        public override FimDoPiloto Conferir()
        {
            Vehicle escolhido = CarroDoAlvo(_lerAlvo());
            if (escolhido != null && escolhido != _alvo)
            {
                Seguir(escolhido);
                Fala.Pedir(Texto.De("Agora {0}, {1}.", Veiculos.Nome(_alvo), AteLa(_alvo.Position)));
                return null;
            }

            int agora = Game.GameTime;
            if (!_alvo.Exists())
                return new FimDoPiloto(Texto.De("O carro que eu seguia sumiu. Você está no controle."));
            if (_semMotorista.Durou(!Veiculos.TemOutroMotorista(_alvo), agora, TempoSemMotoristaMs))
                return new FimDoPiloto(Texto.De("O motorista que eu seguia desceu do carro, a {0}. Você está no controle.",
                    AteLa(_alvo.Position)));

            float distancia = Distancia();
            string aviso = _distancia.Avisar(distancia, agora);
            if (aviso != null)
                Fala.Pedir(aviso);

            if (agora >= _deReAte)
                AcertarMissao(distancia, agora);
            if (_registro.Passou(agora))
                Log.Info("Seguir de longe: alvo a " + distancia.ToString("F0") + " m e " + _alvo.Speed.ToString("F0")
                    + " m/s, pedi " + VelocidadeAgora(distancia).ToString("F0") + " m/s.");
            return null;
        }

        protected override void AplicarVelocidade() => RotaDeCarro.MudarVelocidadeDe(Jogador, VelocidadeAgora(Distancia()));

        private void Seguir(Vehicle alvo)
        {
            _alvo = alvo;
            _deReAte = 0;
            _semMotorista.Zerar();
            _distancia.Reiniciar();
            _empacado.Reiniciar(Veiculo.Position, Game.GameTime);
            Mandar();
        }

        private void AcertarMissao(float distancia, int agora)
        {
            // Parado de propósito, perto do alvo, não é estar preso.
            if (_distancia.PertoDemais(distancia) || Veiculo.Speed > RaioDoMesmoLugar)
                _empacado.Reiniciar(Veiculo.Position, agora);
            else if (_empacado.Empacou(Veiculo.Position, agora))
            {
                _deReAte = agora + DuracaoDaReMs;
                _empacado.Reiniciar(Veiculo.Position, _deReAte);
                Missao = VehicleMissionType.None;
                Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, Jogador, Veiculo, AcaoDeRe, DuracaoDaReMs);
                Log.Info("Seguir de longe: carro preso, dando ré.");
                Fala.Pedir(Texto.De("Preso. Dando ré."));
                return;
            }

            if (TarefaAindaEhMinha())
                AplicarVelocidade();
            else
                Mandar();
        }

        /// <summary>
        /// A distância pedida vai também como "chegou" da tarefa: assim o próprio jogo
        /// já segura o carro antes de encostar.
        /// </summary>
        private void Mandar()
        {
            Missao = VehicleMissionType.Follow;
            Jogador.Task.StartVehicleMission(Veiculo, _alvo, Missao, VelocidadeAgora(Distancia()), Estilo,
                _distancia.DesejadaM, DistanciaDeLinhaReta, true);
        }

        /// <summary>A do alvo, mais ou menos conforme a distância. Perto demais, para.</summary>
        private float VelocidadeAgora(float distancia)
        {
            if (_distancia.PertoDemais(distancia))
                return 0f;
            float ajuste = (distancia - _distancia.DesejadaM) * GanhoPorMetro;
            return Numeros.Limitar(_alvo.Speed + ajuste, 0f, VelocidadeMaximaMs);
        }

        private float Distancia() => Geometria.Distancia2D(Veiculo.Position, _alvo.Position);
    }
}

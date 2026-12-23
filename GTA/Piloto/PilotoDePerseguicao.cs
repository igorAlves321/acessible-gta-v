using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Vai atrás de um carro em movimento, como nas missões de seguir alguém. Não
    /// espera sinal, anda na contramão se o alvo for por lá e acerta a velocidade
    /// pela dele. Numa corrida da missão, tenta passar na frente quando chega perto. Se a
    /// missão quer a moto de quem foge, bate nela pra derrubar.
    /// </summary>
    internal sealed class PilotoDePerseguicao : JeitoDeVeiculo
    {
        /// <summary>
        /// Pra passar, o carro mira um ponto adiante do alvo. A missão do jogo de andar
        /// na frente de alguém não serve: ela freia e o alvo foge.
        /// </summary>
        private const VehicleMissionType Passar = VehicleMissionType.GoTo;

        /// <summary>
        /// Desvia de tudo em vez de frear (parar atrás do trânsito é perder o alvo), e
        /// aceita contramão, atalhos e becos: o caminho do alvo quase nunca é o do GPS.
        /// </summary>
        private const VehicleDrivingFlags Estilo = VehicleDrivingFlags.SwerveAroundAllVehicles
            | VehicleDrivingFlags.SteerAroundStationaryVehicles
            | VehicleDrivingFlags.SteerAroundPeds
            | VehicleDrivingFlags.SteerAroundObjects
            | VehicleDrivingFlags.AllowGoingWrongWay
            | VehicleDrivingFlags.UseShortCutLinks
            | VehicleDrivingFlags.ChangeLanesAroundObstructions
            | VehicleDrivingFlags.UseSwitchedOffNodes;

        /// <summary>O mesmo, sem desviar de veículo andando nem de gente: o alvo é um deles.</summary>
        private const VehicleDrivingFlags EstiloDeBater = Estilo
            & ~(VehicleDrivingFlags.SwerveAroundAllVehicles | VehicleDrivingFlags.SteerAroundPeds);

        private const float DistanciaPraBater = 30f;
        private const float DistanciaPraDesistirDeBater = 50f;
        private const float SobraPraBaterMs = 8f;

        private const int AcaoDeFrear = 1; // do TASK_VEHICLE_TEMP_ACTION
        private const int FreandoMs = 3000;
        private const float ParadoMs = 1f;

        /// <summary>Longe do veículo largado, ainda falta dirigir até ele: não é hora de frear.</summary>
        private const float PertoPraFrear = 40f;

        private const float DistanciaAtras = 10f;

        /// <summary>Perto assim, dirige direto pro alvo em vez de seguir as ruas.</summary>
        private const float DistanciaDeLinhaReta = 25f;

        /// <summary>Só tenta passar perto do alvo. Longe, primeiro precisa alcançar.</summary>
        private const float DistanciaPraTentarPassar = 35f;
        private const float DistanciaPraDesistirDePassar = 60f;

        /// <summary>Se os dois não vão pro mesmo lado, alguém está numa curva: passar ali é errar a rua.</summary>
        private const float GrausDeMesmoRumo = 20f;
        private const float VelocidadeDeQuemAndaMs = 8f;
        private const float MetrosAdiante = 40f;
        private const float SegundosAdiante = 4f;

        /// <summary>Renovar o ponto toda hora faria o jogo recalcular o caminho sem parar.</summary>
        private const int IntervaloDoPontoMs = 2000;

        /// <summary>Já na frente assim, anda no passo do alvo pra não perder ele de vista.</summary>
        private const float VantagemBastante = 25f;

        private const int IntervaloDoRegistroMs = 5000;

        private const float VelocidadeMinimaMs = 8f;
        private const float SobraPraAlcancarMs = 2f;
        private const float SobraPraPassarMs = 6f;

        /// <summary>Quanto acelera a mais que o alvo por metro de atraso.</summary>
        private const float SobraPorMetro = 0.3f;

        private const int TempoEmpacadoMs = 2000;
        private const float RaioDoMesmoLugar = 3f;

        private const float DistanciaDeJuntoDoAlvo = 20f;
        private const int TempoSemMotoristaMs = 2000;

        /// <summary>Se é pra pegar o veículo, cada segundo conta: quem caiu pode subir de novo.</summary>
        private const int TempoSemMotoristaPraPegarMs = 500;

        private readonly Func<Vehicle> _lerAlvo;
        private readonly Func<bool> _ehCorrida;
        private readonly Func<Vehicle, bool> _deveDerrubar;
        private readonly Func<Vehicle, bool> _ehPraPegar;
        private readonly DetectorDeEmpacado _empacado = new DetectorDeEmpacado(TempoEmpacadoMs, RaioDoMesmoLugar);

        /// <summary>Encostado numa parede, dar a tarefa de novo só empurra a parede de novo: primeiro sai de ré.</summary>
        private readonly SaidaDeRe _re = new SaidaDeRe();
        private readonly Persistencia _semMotorista = new Persistencia();
        private readonly PosicaoNaPerseguicao _posicao = new PosicaoNaPerseguicao();
        private readonly Intervalo _pontoAdiante = new Intervalo(IntervaloDoPontoMs);
        private readonly Intervalo _registro = new Intervalo(IntervaloDoRegistroMs);
        private Vehicle _alvo;

        /// <summary>Freando do lado do veículo largado. Até quando esperar o carro parar (Game.GameTime), ou null.</summary>
        private int? _freandoAte;

        /// <param name="lerAlvo">O carro que o jogador escolheu seguir, com alguém dirigindo, ou null.</param>
        /// <param name="ehCorrida">A missão manda vencer uma corrida, e não só seguir.</param>
        /// <param name="deveDerrubar">A missão quer quem dirige este veículo fora dele, e uma batida resolve.</param>
        /// <param name="ehPraPegar">A missão manda o jogador entrar neste veículo.</param>
        public PilotoDePerseguicao(Func<Vehicle> lerAlvo, Func<bool> ehCorrida, Func<Vehicle, bool> deveDerrubar,
            Func<Vehicle, bool> ehPraPegar) : base(minimaKmh: 30, inicialKmh: 180, maximaKmh: 250)
        {
            _lerAlvo = lerAlvo;
            _ehCorrida = ehCorrida;
            _deveDerrubar = deveDerrubar;
            _ehPraPegar = ehPraPegar;
        }

        public Vehicle Alvo => _alvo;

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        public override DestinoDoJeito Destino => DestinoDoJeito.Alvo;

        public override ModoDoPiloto Modo => ModoDoPiloto.Perseguir;

        public override bool Serve(Vehicle veiculo) =>
            veiculo != null && Veiculos.EhDeRua(veiculo) && _lerAlvo() != null;

        public override void Partir(Vector3? destino)
        {
            RotaDeCarro.PrepararPiloto(Jogador);
            Seguir(_lerAlvo());
            Fala.Pedir(_deveDerrubar(_alvo)
                ? Texto.De("Perseguindo {0}, {1}. Vou bater pra derrubar quem dirige.", Veiculos.Nome(_alvo), AteLa(_alvo.Position))
                : _ehCorrida()
                ? Texto.De("Correndo contra {0}, {1}.", Veiculos.Nome(_alvo), AteLa(_alvo.Position))
                : Texto.De("Seguindo {0}, {1}.", Veiculos.Nome(_alvo), AteLa(_alvo.Position)));
        }

        /// <summary>O alvo anda: quem manda é ele, não um ponto no mapa.</summary>
        public override void IrPara(Vector3 destino)
        {
        }

        /// <summary>
        /// O jeito de corrida fica gravado no jogador: sem isso, a próxima tarefa de
        /// dirigir dada a ele (outro piloto, uma missão) sairia agressiva.
        /// </summary>
        public override void Encerrar()
        {
            if (Jogador.Exists())
                RotaDeCarro.PrepararMotorista(Jogador);
        }

        public override FimDoPiloto Conferir()
        {
            Vehicle escolhido = _lerAlvo();
            if (escolhido != null && escolhido != _alvo)
            {
                Seguir(escolhido);
                Fala.Pedir(Texto.De("Agora {0}, {1}.", Veiculos.Nome(_alvo), AteLa(_alvo.Position)));
                return null;
            }

            int agora = Game.GameTime;
            if (!_alvo.Exists())
                return new FimDoPiloto(Texto.De("O carro que eu seguia sumiu. Você está no controle."));
            if (_freandoAte != null)
                return Veiculo.Speed <= ParadoMs || agora >= _freandoAte ? AlvoLargado() : null;

            bool praPegar = _ehPraPegar(_alvo);
            if (_semMotorista.Durou(!Veiculos.TemOutroMotorista(_alvo), agora,
                praPegar ? TempoSemMotoristaPraPegarMs : TempoSemMotoristaMs))
            {
                Log.Info("Perseguição: o alvo ficou sem motorista, a " + Distancia().ToString("F0") + " m.");
                return praPegar && Distancia() <= PertoPraFrear ? Frear(agora) : AlvoLargado();
            }

            string mudanca = _posicao.Atualizar(Veiculo, _alvo, agora);
            if (mudanca != null)
                Fala.Pedir(mudanca);

            if (!AcertarMissao(agora))
                return SaidaDeRe.Desistir();
            if (_registro.Passou(agora))
                Registrar();
            return null;
        }

        protected override void AplicarVelocidade() => RotaDeCarro.MudarVelocidadeDe(Jogador, VelocidadeAgora());

        private FimDoPiloto AlvoLargado() =>
            new FimDoPiloto(Texto.De("O motorista que eu seguia desceu do carro, a {0}. Você está no controle.",
                AteLa(_alvo.Position)));

        /// <summary>Descer com o carro andando derrubaria o jogador: primeiro para.</summary>
        private FimDoPiloto Frear(int agora)
        {
            _freandoAte = agora + FreandoMs;
            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, Jogador, Veiculo, AcaoDeFrear, FreandoMs);
            return null;
        }

        private void Seguir(Vehicle alvo)
        {
            _alvo = alvo;
            _freandoAte = null;
            _empacado.Reiniciar(Veiculo.Position, Game.GameTime);
            _re.Reiniciar(Veiculo.Position);
            _semMotorista.Zerar();
            _posicao.Reiniciar();
            Mandar(VehicleMissionType.Follow);
        }

        /// <summary>False quando o carro empacou e nenhuma ré tirou ele dali.</summary>
        private bool AcertarMissao(int agora)
        {
            if (_re.DandoRe(agora))
                return true;

            if (Distancia() <= DistanciaDeJuntoDoAlvo)
                _empacado.Reiniciar(Veiculo.Position, agora);
            else if (_empacado.Empacou(Veiculo.Position, agora))
                return SairDeRe(agora);

            VehicleMissionType certa = MissaoCerta();
            bool pontoVelho = certa == Passar && _pontoAdiante.Passou(agora);
            if (certa != Missao || pontoVelho || !TarefaAindaEhMinha())
                Mandar(certa);
            else
                AplicarVelocidade();
            return true;
        }

        /// <summary>Depois da ré a missão já não é a ativa, e o AcertarMissao dá ela de novo.</summary>
        private bool SairDeRe(int agora)
        {
            Vector3 antes = Veiculo.Position;
            if (!_re.Tentar(Jogador, Veiculo, _alvo.Position, agora, "Perseguição"))
                return false;

            // Conta o empacado a partir do fim da ré, ainda medindo do lugar de antes dela.
            _empacado.Reiniciar(antes, _re.Ate);
            Missao = VehicleMissionType.None;
            return true;
        }

        private VehicleMissionType MissaoCerta()
        {
            float limiteDeBater = Missao == VehicleMissionType.Ram ? DistanciaPraDesistirDeBater : DistanciaPraBater;
            if (Distancia() <= limiteDeBater && _deveDerrubar(_alvo))
                return VehicleMissionType.Ram;

            float limite = Missao == Passar ? DistanciaPraDesistirDePassar : DistanciaPraTentarPassar;
            bool daPraPassar = _ehCorrida() && Distancia() <= limite
                && _alvo.Speed >= VelocidadeDeQuemAndaMs
                && Math.Abs(Geometria.GrausPraDireita(Rumo(Veiculo), Rumo(_alvo))) <= GrausDeMesmoRumo;
            return daPraPassar ? Passar : VehicleMissionType.Follow;
        }

        private static Vector3 Rumo(Vehicle veiculo) => Geometria.DirecaoNoChao(veiculo.ForwardVector);

        private void Mandar(VehicleMissionType missao)
        {
            if (missao != Missao)
                Log.Info("Perseguição: " + (missao == Passar ? "passando" : missao == VehicleMissionType.Ram ? "batendo" : "seguindo") + ", alvo a "
                    + Distancia().ToString("F0") + " m.");

            Missao = missao;
            if (missao == Passar)
                Jogador.Task.StartVehicleMission(Veiculo, PontoAdiante(), missao, VelocidadeAgora(), Estilo,
                    DistanciaAtras, DistanciaDeLinhaReta, true);
            else if (missao == VehicleMissionType.Ram)
                Jogador.Task.StartVehicleMission(Veiculo, _alvo, missao, VelocidadeAgora(), EstiloDeBater,
                    0f, DistanciaDeLinhaReta, true);
            else
                Jogador.Task.StartVehicleMission(Veiculo, _alvo, missao, VelocidadeAgora(), Estilo,
                    DistanciaAtras, DistanciaDeLinhaReta, true);
        }

        private Vector3 PontoAdiante() =>
            _alvo.Position + Rumo(_alvo) * (MetrosAdiante + _alvo.Speed * SegundosAdiante);

        /// <summary>A do alvo e mais um pouco, conforme o atraso. As setas mudam só o limite.</summary>
        private float VelocidadeAgora()
        {
            return Numeros.Limitar(_alvo.Speed + Sobra(), VelocidadeMinimaMs, VelocidadeMs);
        }

        private float Sobra()
        {
            if (Missao == VehicleMissionType.Ram)
                return SobraPraBaterMs;
            if (Missao != Passar)
                return SobraPraAlcancarMs + Math.Max(0f, Distancia() - DistanciaAtras) * SobraPorMetro;

            return _posicao.EstouNaFrente && Distancia() > VantagemBastante ? 0f : SobraPraPassarMs;
        }

        private void Registrar()
        {
            Log.Info("Perseguição: alvo a " + Distancia().ToString("F0") + " m e "
                + _alvo.Speed.ToString("F0") + " m/s, eu a " + Veiculo.Speed.ToString("F0")
                + " m/s, pedi " + VelocidadeAgora().ToString("F0") + " m/s.");
        }

        private float Distancia() => Geometria.Distancia2D(Veiculo.Position, _alvo.Position);
    }
}

using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Vai atrás de um carro em movimento, como nas missões de seguir alguém. Não
    /// espera sinal, anda na contramão se o alvo for por lá e acerta a velocidade
    /// pela dele. No estilo corrida, tenta passar na frente quando chega perto.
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

        /// <summary>Encostado numa parede, dar a tarefa de novo só empurra a parede de novo: primeiro sai de ré.</summary>
        private const int AcaoDeRe = 22;
        private const int DuracaoDaReMs = 1500;

        /// <summary>Se a ré curta não tirou o carro dali, vai mais longe.</summary>
        private const int DuracaoDaReLongaMs = 3000;

        private const float DistanciaDeJuntoDoAlvo = 20f;
        private const int TempoSemMotoristaMs = 2000;

        private readonly Func<Vehicle> _lerAlvo;
        private readonly DetectorDeEmpacado _empacado = new DetectorDeEmpacado(TempoEmpacadoMs, RaioDoMesmoLugar);
        private readonly Tentativas _res = new Tentativas(int.MaxValue);
        private readonly Persistencia _semMotorista = new Persistencia();
        private readonly PosicaoNaPerseguicao _posicao = new PosicaoNaPerseguicao();
        private readonly Intervalo _pontoAdiante = new Intervalo(IntervaloDoPontoMs);
        private readonly Intervalo _registro = new Intervalo(IntervaloDoRegistroMs);
        private Vehicle _alvo;
        private int _deReAte;

        /// <param name="lerAlvo">O carro que o jogador escolheu seguir, com alguém dirigindo, ou null.</param>
        public PilotoDePerseguicao(Func<Vehicle> lerAlvo) : base(minimaKmh: 30, inicialKmh: 180, maximaKmh: 250)
        {
            _lerAlvo = lerAlvo;
        }

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        public override DestinoDoJeito Destino => DestinoDoJeito.Alvo;

        public override bool Serve(Vehicle veiculo) =>
            veiculo != null && Veiculos.EhDeRua(veiculo) && _lerAlvo() != null;

        public override void Partir(Vector3? destino)
        {
            RotaDeCarro.PrepararPiloto(Jogador);
            Seguir(_lerAlvo());
            Fala.Pedir(QuerPassar()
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
            if (_semMotorista.Durou(!Veiculos.TemOutroMotorista(_alvo), agora, TempoSemMotoristaMs))
                return new FimDoPiloto(Texto.De("O motorista que eu seguia desceu do carro, a {0}. Você está no controle.",
                    AteLa(_alvo.Position)));

            string mudanca = _posicao.Atualizar(Veiculo, _alvo, agora);
            if (mudanca != null)
                Fala.Pedir(mudanca);

            AcertarMissao(agora);
            if (_registro.Passou(agora))
                Registrar();
            return null;
        }

        protected override void AplicarVelocidade() => RotaDeCarro.MudarVelocidadeDe(Jogador, VelocidadeAgora());

        private void Seguir(Vehicle alvo)
        {
            _alvo = alvo;
            _deReAte = 0;
            _empacado.Reiniciar(Veiculo.Position, Game.GameTime);
            _res.Reiniciar(Veiculo.Position);
            _semMotorista.Zerar();
            _posicao.Reiniciar();
            Mandar(VehicleMissionType.Follow);
        }

        private void AcertarMissao(int agora)
        {
            if (agora < _deReAte)
                return;

            if (Distancia() <= DistanciaDeJuntoDoAlvo)
                _empacado.Reiniciar(Veiculo.Position, agora);
            else if (_empacado.Empacou(Veiculo.Position, agora))
            {
                SairDeRe(agora);
                return;
            }

            VehicleMissionType certa = MissaoCerta();
            bool pontoVelho = certa == Passar && _pontoAdiante.Passou(agora);
            if (certa != Missao || pontoVelho || !TarefaAindaEhMinha())
                Mandar(certa);
            else
                AplicarVelocidade();
        }

        /// <summary>Depois da ré a missão já não é a ativa, e o AcertarMissao dá ela de novo.</summary>
        private void SairDeRe(int agora)
        {
            _res.PodeTentar(Veiculo.Position);
            int duracao = _res.Repetindo ? DuracaoDaReLongaMs : DuracaoDaReMs;
            _deReAte = agora + duracao;
            _empacado.Reiniciar(Veiculo.Position, _deReAte);
            Missao = VehicleMissionType.None;
            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, Jogador, Veiculo, AcaoDeRe, duracao);
            Log.Info("Perseguição: carro preso, dando ré.");
            Fala.Pedir(Texto.De("Preso. Dando ré."));
        }

        private VehicleMissionType MissaoCerta()
        {
            float limite = Missao == Passar ? DistanciaPraDesistirDePassar : DistanciaPraTentarPassar;
            bool daPraPassar = QuerPassar() && Distancia() <= limite
                && _alvo.Speed >= VelocidadeDeQuemAndaMs
                && Math.Abs(Geometria.GrausPraDireita(Rumo(Veiculo), Rumo(_alvo))) <= GrausDeMesmoRumo;
            return daPraPassar ? Passar : VehicleMissionType.Follow;
        }

        private static Vector3 Rumo(Vehicle veiculo) => Geometria.DirecaoNoChao(veiculo.ForwardVector);

        private void Mandar(VehicleMissionType missao)
        {
            if (missao != Missao)
                Log.Info("Perseguição: " + (missao == Passar ? "passando" : "seguindo") + ", alvo a "
                    + Distancia().ToString("F0") + " m.");

            Missao = missao;
            if (missao == Passar)
                Jogador.Task.StartVehicleMission(Veiculo, PontoAdiante(), missao, VelocidadeAgora(), Estilo,
                    DistanciaAtras, DistanciaDeLinhaReta, true);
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

        private static bool QuerPassar() => Configuracao.Atual.Direcao.EstiloDoPiloto == EstiloDoPiloto.Corrida;
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Segue de helicóptero, de longe e por cima, um veículo ou pessoa no chão,
    /// como o comboio de Surveying the Score. Fica atrás do alvo, na distância
    /// pedida, e acima dele. Se perder o alvo, para no ar: soltar o controle ali
    /// derrubaria o helicóptero.
    /// </summary>
    internal sealed class SeguirDeLongeDeHelicoptero : JeitoDeVeiculo
    {
        private const int IntervaloDaRotaMs = 1000;
        private const float RaioDoPonto = 10f;

        /// <summary>Acima do mais alto em volta do ponto, pra não bater em prédio nem morro.</summary>
        private const int FolgaDoRelevo = 30;
        private const float LarguraDoRelevo = 60f;
        private const int AlturaMinimaDoChao = 20;
        private const float SemDirecaoFinal = -1f;
        private const float FreadaDoJogo = -1f;

        private const float VelocidadeMinimaMs = 3f;
        private const float VelocidadeMaximaMs = 55f;

        /// <summary>Quanto acelera a mais que o alvo por metro até o ponto atrás dele.</summary>
        private const float GanhoPorMetro = 0.4f;

        private const int AlturaMinimaSobreAlvo = 20;
        private const int AlturaMaximaSobreAlvo = 150;
        private const int PassoDeAltura = 10;

        private readonly Func<Entity> _lerAlvo;
        private readonly DistanciaDeSeguir _distancia = new DistanciaDeSeguir(30f, 80f, 250f, 10f);
        private readonly Intervalo _rota = new Intervalo(IntervaloDaRotaMs);
        private Entity _alvo;
        private int _alturaSobreAlvo = 50;
        private bool _paradoNoAr;

        public SeguirDeLongeDeHelicoptero(Func<Entity> lerAlvo) : base(minimaKmh: 0, inicialKmh: 0, maximaKmh: 0)
        {
            _lerAlvo = lerAlvo;
        }

        protected override string AvisoDeQuebra => Texto.De("O helicóptero quebrou.");

        /// <summary>
        /// O próprio jeito troca de alvo quando o jogador escolhe outra pessoa ou veículo.
        /// Escolher um lugar não larga o alvo: seguir de longe só para na tecla.
        /// </summary>
        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool TemAltitude => true;

        public override bool EstaNoAr => Veiculo != null && Veiculo.Exists() && Veiculo.IsInAir;

        public override bool Serve(Vehicle veiculo) =>
            veiculo != null && veiculo.Type == VehicleType.Helicopter && AlvoValido(_lerAlvo());

        private static bool AlvoValido(Entity alvo) => alvo != null && alvo.Exists() && !alvo.IsDead;

        public override void Partir(Vector3? destino)
        {
            Seguir(_lerAlvo());
            Fala.Pedir(Texto.De("Seguindo {0} de longe pelo ar, {1}. Mantendo {2} atrás e {3} acima. Setas mudam a distância e a altura.",
                Nome(_alvo), AteLa(_alvo.Position), TextoDeDistancia.Metros(_distancia.DesejadaM),
                TextoDeDistancia.Metros(_alturaSobreAlvo)));
        }

        public override void IrPara(Vector3 destino)
        {
        }

        public override void MudarVelocidade(int sentido)
        {
            _distancia.Mudar(sentido);
            Mandar();
        }

        public override void MudarAltitude(int sentido)
        {
            int nova = Numeros.Limitar(_alturaSobreAlvo + sentido * PassoDeAltura, AlturaMinimaSobreAlvo, AlturaMaximaSobreAlvo);
            if (nova == _alturaSobreAlvo)
            {
                Fala.Pedir(sentido > 0 ? Texto.De("Altura máxima.") : Texto.De("Altura mínima."));
                return;
            }

            _alturaSobreAlvo = nova;
            Fala.Pedir(Texto.De("{0} acima do alvo.", TextoDeDistancia.Metros(nova)));
            Mandar();
        }

        public override FimDoPiloto Conferir()
        {
            Entity escolhido = _lerAlvo();
            if (AlvoValido(escolhido) && escolhido != _alvo)
            {
                Seguir(escolhido);
                Fala.Pedir(Texto.De("Agora {0}, {1}.", Nome(_alvo), AteLa(_alvo.Position)));
                return null;
            }

            if (!AlvoValido(_alvo))
            {
                if (!_paradoNoAr)
                    PararNoAr();
                return null;
            }

            int agora = Game.GameTime;
            string aviso = _distancia.Avisar(Geometria.Distancia2D(Veiculo.Position, _alvo.Position), agora);
            if (aviso != null)
                Fala.Pedir(aviso);
            if (_rota.Passou(agora) || !TarefaAindaEhMinha())
                Mandar();
            return null;
        }

        protected override void AplicarVelocidade() => Mandar();

        private void Seguir(Entity alvo)
        {
            _alvo = alvo;
            _paradoNoAr = false;
            _distancia.Reiniciar();
            Mandar();
        }

        private void PararNoAr()
        {
            _paradoNoAr = true;
            Vector3 aqui = Veiculo.Position;
            Ir(aqui, (int)Math.Max(aqui.Z, Relevo.MaisAltoEmVolta(aqui, LarguraDoRelevo) + FolgaDoRelevo), VelocidadeMinimaMs);
            Fala.Pedir(Texto.De("Perdi quem eu seguia. Parado no ar, ainda no piloto. Escolha outro marcador, "
                + "ou aperte a tecla do piloto duas vezes pra assumir."), PrioridadeDaFala.Critica);
        }

        /// <summary>Vai pra um ponto atrás do alvo, que anda junto com ele.</summary>
        private void Mandar()
        {
            if (_paradoNoAr || !AlvoValido(_alvo))
                return;

            Vector3 frente = Geometria.DirecaoNoChao(_alvo.ForwardVector);
            Vector3 ponto = _alvo.Position - frente * _distancia.DesejadaM;
            int altura = (int)Math.Ceiling(Math.Max(_alvo.Position.Z + _alturaSobreAlvo,
                Relevo.MaisAltoEmVolta(ponto, LarguraDoRelevo) + FolgaDoRelevo));
            float ateOPonto = Geometria.Distancia2D(Veiculo.Position, ponto);
            float velocidade = Numeros.Limitar(_alvo.Velocity.Length() + ateOPonto * GanhoPorMetro,
                VelocidadeMinimaMs, VelocidadeMaximaMs);
            Ir(ponto, altura, velocidade);
        }

        private void Ir(Vector3 ponto, int altura, float velocidade)
        {
            Missao = VehicleMissionType.GoTo;
            Jogador.Task.StartHeliMission(Veiculo, new Vector3(ponto.X, ponto.Y, altura), Missao, velocidade,
                RaioDoPonto, altura, AlturaMinimaDoChao, SemDirecaoFinal, FreadaDoJogo, HeliMissionFlags.StartEngineImmediately);
        }

        private static string Nome(Entity alvo)
        {
            if (alvo is Vehicle veiculo)
                return Veiculos.Nome(veiculo);
            Ped pessoa = alvo as Ped;
            Vehicle doAlvo = pessoa != null ? Veiculos.AtualDe(pessoa) : null;
            return doAlvo != null ? Veiculos.Nome(doAlvo) : NomeDePessoa.De(pessoa);
        }
    }
}

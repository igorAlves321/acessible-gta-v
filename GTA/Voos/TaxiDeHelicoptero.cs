using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Táxi de helicóptero até o waypoint. O helicóptero aparece pousado num chão
    /// livre perto do jogador, já com ele a bordo, voa e pousa perto do waypoint
    /// (o voo e o pouso são os mesmos do mordomo). Depois que o jogador desce, ele
    /// vai embora e some.
    /// </summary>
    internal sealed class TaxiDeHelicoptero : ViagemAerea
    {
        private enum Etapa { Preparando, Voando, ParadoNoAr, PousandoPraParar, Descendo, IndoEmbora, Fim }

        private static readonly Model ModeloDoHelicoptero = VehicleHash.Maverick;
        private static readonly Model ModeloDoPiloto = PedHash.Pilot01SMM;

        private const float MudancaDeWaypoint = 30f;
        private const int LimiteParaDescerMs = 10000;

        // Indo embora: some quando estiver longe do jogador, ou depois de um tempo.
        private const float DistanciaDaIda = 800f;
        private const int AlturaDaIda = 120;
        private const float VelocidadeDaIdaMs = 30f;
        private const float RaioDaIda = 50f;
        private const float LongeOBastante = 150f;
        private const int LimiteDaIdaMs = 30000;
        private const float SemDirecaoFinal = -1f;
        private const float FreadaDoJogo = -1f;

        private readonly VooDeHelicoptero _voo = new VooDeHelicoptero();
        private readonly Func<Vector3?> _waypoint;
        private CargaDeModelo _cargaDoHelicoptero;
        private CargaDeModelo _cargaDoPiloto;
        private LocalDePouso _busca;
        private Vector3? _lugar;
        private Vector3 _destino;
        private Vector3? _waypointNaAgua;
        private Etapa _etapa;

        public TaxiDeHelicoptero(Vector3 destino, Func<Vector3?> waypoint)
        {
            _destino = destino;
            _waypoint = waypoint;
        }

        public override string Situacao
        {
            get
            {
                switch (_etapa)
                {
                    case Etapa.Preparando:
                        return Texto.De("preparando o helicóptero");
                    case Etapa.Voando:
                        return Texto.De("táxi de helicóptero, faltam {0}", Falta());
                    case Etapa.ParadoNoAr:
                        return Texto.De("parado no ar, esperando outro waypoint");
                    case Etapa.PousandoPraParar:
                        return Texto.De("pousando pra parar");
                    default:
                        return Texto.De("em solo");
                }
            }
        }

        public override void Comecar()
        {
            Vector3 aqui = Game.Player.Character.Position;
            _cargaDoHelicoptero = new CargaDeModelo(ModeloDoHelicoptero);
            _cargaDoPiloto = new CargaDeModelo(ModeloDoPiloto);
            _busca = new LocalDePouso(aqui, aqui);
            MudarEtapa(Etapa.Preparando);
        }

        public override AndamentoDoVoo Conferir()
        {
            if (_etapa == Etapa.Preparando)
                return Preparar();
            if (_etapa == Etapa.IndoEmbora)
                return ConferirIda();

            string problema = Problema();
            if (problema != null)
                return Acabar(problema, PrioridadeDaFala.Critica);

            switch (_etapa)
            {
                case Etapa.Voando: return ConferirVoo();
                case Etapa.ParadoNoAr: return EsperarOutroWaypoint();
                case Etapa.PousandoPraParar: return ConferirPousoPraParar();
                case Etapa.Descendo: return ConferirDescida();
                case Etapa.Fim: return AndamentoDoVoo.Acabou;
                default: return AndamentoDoVoo.Seguindo;
            }
        }

        /// <summary>No chão para na hora. No ar, pousa ali perto antes.</summary>
        public override AndamentoDoVoo Cancelar(PistasDoMapa pistas)
        {
            if (!Tripulacao.NoAr || !Tripulacao.JogadorABordo)
                return Acabar(Texto.De("Táxi cancelado."), PrioridadeDaFala.Informativa);

            if (_etapa == Etapa.PousandoPraParar)
            {
                Fala.Pedir(Texto.De("O táxi já está pousando."));
                return AndamentoDoVoo.Seguindo;
            }

            MudarEtapa(Etapa.PousandoPraParar);
            Desviado = true;
            _voo.PousarPerto(Tripulacao.Aeronave.Position);
            Fala.Pedir(Texto.De("O táxi vai pousar aqui perto."), PrioridadeDaFala.Critica);
            return AndamentoDoVoo.Seguindo;
        }

        public override void Desembarcar()
        {
            MudarEtapa(Etapa.Descendo);
            Game.Player.Character.Task.LeaveVehicle();
        }

        public override void Largar()
        {
            _etapa = Etapa.Fim;
            _cargaDoHelicoptero?.Soltar();
            _cargaDoPiloto?.Soltar();
            Tripulacao.Desfazer();
        }

        // ------------------------------------------------------------------
        // Antes de voar
        // ------------------------------------------------------------------

        /// <summary>Procura o chão (um lugar por chamada) enquanto os modelos carregam.</summary>
        private AndamentoDoVoo Preparar()
        {
            if (_lugar == null)
            {
                if (_busca.TestarProximo(out Vector3 lugar))
                    _lugar = lugar;
                else if (_busca.Acabou)
                    return Acabar(Texto.De("Não achei lugar aberto pro helicóptero aqui. Vá pra um lugar mais aberto e peça de novo."),
                        PrioridadeDaFala.Critica);
                return AndamentoDoVoo.Seguindo;
            }

            EstadoDaCarga helicoptero = _cargaDoHelicoptero.Estado;
            EstadoDaCarga piloto = _cargaDoPiloto.Estado;
            if (helicoptero == EstadoDaCarga.Falhou || piloto == EstadoDaCarga.Falhou)
                return Acabar(Texto.De("O jogo não carregou o helicóptero."), PrioridadeDaFala.Critica);
            if (helicoptero != EstadoDaCarga.Pronto || piloto != EstadoDaCarga.Pronto)
                return AndamentoDoVoo.Seguindo;

            return Embarcar(_lugar.Value);
        }

        private AndamentoDoVoo Embarcar(Vector3 lugar)
        {
            float rumo = Geometria.HeadingDe(_destino - lugar);
            bool montou = Tripulacao.Montar(_cargaDoHelicoptero.Modelo, _cargaDoPiloto.Modelo, lugar, rumo);
            _cargaDoHelicoptero.Soltar();
            _cargaDoPiloto.Soltar();
            if (!montou)
                return Acabar(Texto.De("O jogo não deixou criar o helicóptero."), PrioridadeDaFala.Critica);

            Vehicle helicoptero = Tripulacao.Aeronave;
            helicoptero.PlaceOnGround();
            Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, helicoptero);
            _voo.Preparar(Tripulacao.Piloto, helicoptero);
            Voar();
            Fala.Pedir(Texto.De("Táxi de helicóptero. Você está a bordo. Indo pro waypoint, {0}, {1}.", Falta(),
                Bussola.Direcao(_destino - helicoptero.Position)), PrioridadeDaFala.Critica);
            return AndamentoDoVoo.Seguindo;
        }

        // ------------------------------------------------------------------
        // No ar
        // ------------------------------------------------------------------

        private string Problema()
        {
            if (!Tripulacao.Existe || Tripulacao.Aeronave.IsDead)
                return Texto.De("O helicóptero quebrou. Táxi encerrado.");
            if (_etapa == Etapa.Descendo)
                return null;
            if (!Tripulacao.JogadorABordo)
                return Texto.De("Você saiu do helicóptero. Táxi encerrado.");

            return Tripulacao.PilotoNoControle ? null : Texto.De("O piloto não está mais no controle. Táxi encerrado.");
        }

        private void Voar()
        {
            MudarEtapa(Etapa.Voando);
            _voo.IrPara(_destino);
        }

        private AndamentoDoVoo ConferirVoo()
        {
            if (TrocouDeWaypoint())
                return AndamentoDoVoo.Seguindo;

            switch (_voo.Conferir())
            {
                case FaseDoVoo.Pousou:
                    Fala.Pedir(Texto.De("Pousamos. Waypoint a {0}.", Falta()), PrioridadeDaFala.Critica);
                    Desembarcar();
                    break;
                case FaseDoVoo.SemPouso:
                    MudarEtapa(Etapa.ParadoNoAr);
                    Fala.Pedir(Texto.De("Não achei onde pousar perto do waypoint. Parado no ar. Marque outro waypoint."),
                        PrioridadeDaFala.Critica);
                    break;
            }

            return AndamentoDoVoo.Seguindo;
        }

        private AndamentoDoVoo EsperarOutroWaypoint()
        {
            TrocouDeWaypoint();
            return AndamentoDoVoo.Seguindo;
        }

        /// <summary>Waypoint novo: o táxi muda de rumo. Na água, recusa uma vez e continua pro de antes.</summary>
        private bool TrocouDeWaypoint()
        {
            Vector3? novo = _waypoint();
            if (novo == null || Geometria.Distancia2D(novo.Value, _destino) <= MudancaDeWaypoint)
                return false;
            if (_waypointNaAgua != null && Geometria.Distancia2D(novo.Value, _waypointNaAgua.Value) <= MudancaDeWaypoint)
                return false;

            if (Agua.CobreOChao(novo.Value))
            {
                _waypointNaAgua = novo;
                Fala.Pedir(Texto.De("O waypoint está na água. Marque um lugar em terra.") + " "
                    + Texto.De("Continuo pro destino anterior."));
                return false;
            }

            _destino = novo.Value;
            Voar();
            Fala.Pedir(Texto.De("Novo destino. {0}.", Falta()));
            return true;
        }

        private AndamentoDoVoo ConferirPousoPraParar()
        {
            switch (_voo.Conferir())
            {
                case FaseDoVoo.Pousou:
                    Fala.Pedir(Texto.De("Pousamos. Táxi encerrado."), PrioridadeDaFala.Critica);
                    Desembarcar();
                    break;
                case FaseDoVoo.SemPouso:
                    MudarEtapa(Etapa.ParadoNoAr);
                    Fala.Pedir(Texto.De("Não achei onde pousar aqui. Parado no ar. Marque um waypoint pra pousar lá."),
                        PrioridadeDaFala.Critica);
                    break;
            }

            return AndamentoDoVoo.Seguindo;
        }

        // ------------------------------------------------------------------
        // Depois do pouso
        // ------------------------------------------------------------------

        private AndamentoDoVoo ConferirDescida()
        {
            if (Tripulacao.JogadorABordo)
            {
                if (!PassouNaEtapa(LimiteParaDescerMs))
                    return AndamentoDoVoo.Seguindo;

                // A porta não abriu: o fim põe o jogador do lado de fora e apaga o helicóptero.
                Largar();
                return AndamentoDoVoo.Acabou;
            }

            IrEmbora();
            return AndamentoDoVoo.Seguindo;
        }

        /// <summary>Sai voando pra longe do jogador, pra ele ouvir o helicóptero partir antes de sumir.</summary>
        private void IrEmbora()
        {
            MudarEtapa(Etapa.IndoEmbora);
            Vehicle helicoptero = Tripulacao.Aeronave;
            if (!Tripulacao.PilotoNoControle)
                return;

            Vector3 longe = helicoptero.Position + Geometria.DirecaoNoChao(helicoptero.ForwardVector) * DistanciaDaIda;
            int altura = (int)Math.Ceiling(Relevo.MaisAltoNaRota(helicoptero.Position, longe, RaioDaIda)) + AlturaDaIda;
            Tripulacao.Piloto.Task.StartHeliMission(helicoptero, new Vector3(longe.X, longe.Y, altura),
                VehicleMissionType.GoTo, VelocidadeDaIdaMs, RaioDaIda, altura, AlturaDaIda, SemDirecaoFinal, FreadaDoJogo,
                HeliMissionFlags.StartEngineImmediately);
        }

        private AndamentoDoVoo ConferirIda()
        {
            bool longe = !Tripulacao.Existe
                || Geometria.Distancia2D(Tripulacao.Aeronave.Position, Game.Player.Character.Position) > LongeOBastante;
            if (!longe && !PassouNaEtapa(LimiteDaIdaMs))
                return AndamentoDoVoo.Seguindo;

            Largar();
            return AndamentoDoVoo.Acabou;
        }

        // ------------------------------------------------------------------

        private string Falta()
        {
            Vector3 aqui = Tripulacao.Existe ? Tripulacao.Aeronave.Position : Game.Player.Character.Position;
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, _destino));
        }

        private void MudarEtapa(Etapa etapa)
        {
            _etapa = etapa;
            ReiniciarEtapa();
        }
    }
}

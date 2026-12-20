using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum AndamentoDoResgate
    {
        Indo,
        Chegou,

        /// <summary>Não consegue chegar mais perto.</summary>
        Desistiu,
    }

    /// <summary>
    /// O mordomo vem buscar o jogador num veículo novo, espera ele embarcar de
    /// passageiro e, com um waypoint marcado, leva ele até lá. Aqui fica o que é
    /// igual em todos; cada veículo (carro, helicóptero, barco) é uma classe filha
    /// que sabe de onde sair, como chegar e como viajar.
    /// </summary>
    internal abstract class ResgateDoMordomo : ServicoDoMordomo
    {
        private enum Etapa { Carregando, Buscando, Esperando, Embarcando, ABordo, Levando }

        private const int LimiteDaBuscaMs = 240000;
        private const int EsperaPeloEmbarqueMs = 180000;
        private const int TempoPraEmbarcarMs = 10000;
        private const float VelocidadeDeEmbarque = 2f; // correndo
        private const float DesnivelPraEmbarcar = 3f;
        private const float MudancaDeWaypoint = 30f;
        private const int BuzinadaDeChegadaMs = 700;
        private const float AtrasDoJogador = 2f;

        private readonly VeiculoDoMordomo _guardado;
        private readonly Func<Vector3?> _waypoint;
        private CargaDeModelo _carga;
        private Etapa _etapa;
        private int _etapaDesde;
        private Vector3 _destino;
        private Vector3? _destinoQueFalhou;

        protected ResgateDoMordomo(VeiculoDoMordomo guardado, Func<Vector3?> waypoint)
        {
            _guardado = guardado;
            _waypoint = waypoint;
        }

        /// <summary>"de carro", "de helicóptero": completa "O mordomo vem buscar você...".</summary>
        protected abstract string ComoVem { get; }

        protected abstract Model Modelo { get; }

        /// <summary>Tão perto do veículo parado, o jogador entra sozinho.</summary>
        protected abstract float DistanciaPraEmbarcar { get; }

        protected Ped Jogador => Game.Player.Character;

        protected bool JogadorABordo => Veiculo != null && Veiculo.Exists() && Jogador.IsInVehicle(Veiculo);

        protected override string SituacaoDoTrabalho
        {
            get
            {
                switch (_etapa)
                {
                    case Etapa.Carregando:
                        return Texto.De("buscando o veículo");
                    case Etapa.Buscando:
                        return Texto.De("vindo buscar você, {0}", OndeEstaOVeiculo());
                    case Etapa.Esperando:
                    case Etapa.Embarcando:
                        return Texto.De("esperando você embarcar, {0}", OndeEstaOVeiculo());
                    case Etapa.ABordo:
                        return Texto.De("esperando um waypoint");
                    default:
                        return Texto.De("levando você, faltam {0}",
                            TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(Veiculo.Position, _destino)));
                }
            }
        }

        public void Pedir(Seguranca mordomo)
        {
            string motivo = MotivoPraNaoVir(Jogador);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            Comecar(mordomo, null);
            _carga = new CargaDeModelo(Modelo);
            _destinoQueFalhou = null;
            MudarEtapa(Etapa.Carregando);
            Fala.Pedir(Texto.De("O mordomo vem buscar você {0}.", ComoVem));
        }

        // ------------------------------------------------------------------
        // O que cada veículo faz do seu jeito
        // ------------------------------------------------------------------

        /// <summary>Por que não dá pra vir agora, pronto pra falar, ou null.</summary>
        protected abstract string MotivoPraNaoVir(Ped jogador);

        /// <summary>Onde o veículo novo aparece, longe o bastante pra não surgir na frente do jogador.</summary>
        protected abstract bool TentarPartida(Vector3 jogador, out Vector3 lugar, out float rumo);

        /// <summary>Chamado logo depois de criar o veículo e pôr o mordomo no volante.</summary>
        protected abstract void IrBuscar(Vector3 jogador);

        protected abstract AndamentoDoResgate ConferirBusca(Vector3 jogador);

        protected abstract void Levar(Vector3 destino);

        protected abstract AndamentoDoResgate ConferirViagem();

        /// <summary>Pra onde ir sem waypoint, ou false pra esperar o jogador marcar um.</summary>
        protected virtual bool TentarDestinoSemWaypoint(out Vector3 destino)
        {
            destino = Vector3.Zero;
            return false;
        }

        /// <summary>O que dizer ao chegar. Quem termina a frase é o resgate.</summary>
        protected virtual string AvisoDeChegada(Vector3 destino) => Texto.De("Chegamos ao destino.");

        /// <summary>Não deu pra chegar até o jogador. Por padrão, ele espera onde parou.</summary>
        protected virtual void AoDesistirDaBusca()
        {
            Fala.Pedir(Texto.De("O mordomo não consegue chegar mais perto. Esperando você embarcar, {0}.",
                OndeEstaOVeiculo()), PrioridadeDaFala.Critica);
            Esperar();
        }

        /// <summary>Não deu pra chegar ao destino. Por padrão, para e devolve o veículo.</summary>
        protected virtual void AoDesistirDaViagem()
        {
            Terminar(Texto.De("O mordomo não consegue passar daqui. Faltam {0}.",
                TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(Veiculo.Position, _destino))),
                PrioridadeDaFala.Critica);
        }

        /// <summary>
        /// Uma etapa própria do veículo (como pousar antes de parar) que passa na frente
        /// das etapas comuns. True enquanto ela está em andamento.
        /// </summary>
        protected virtual bool ContinuarEtapaPropria() => false;

        /// <summary>O jogador mandou parar. No ar, como em qualquer fim, ele pousa antes.</summary>
        public override void Parar() => Encerrar(Texto.De("O mordomo parou o serviço."));

        /// <summary>
        /// Termina o serviço sem deixar ninguém cair. No ar e sem o jogador, o veículo some
        /// e o mordomo volta; com o jogador a bordo, pousa antes.
        /// </summary>
        protected void Encerrar(string aviso, PrioridadeDaFala prioridade = PrioridadeDaFala.Informativa)
        {
            if (!Voando)
                Terminar(aviso, prioridade);
            else if (!JogadorABordo)
                DesistirEVoltar(aviso);
            else if (Veiculo.IsDead || !AoVolante)
                Terminar(aviso, prioridade); // sem piloto, não há como pousar
            else
                PousarAntesDeEncerrar(aviso);
        }

        /// <summary>Só quem voa sabe pousar. Quem anda no chão nunca chega aqui.</summary>
        protected virtual void PousarAntesDeEncerrar(string aviso) => Terminar(aviso);

        /// <summary>Helicóptero ou avião no ar. Carro saltando uma rampa não conta.</summary>
        private bool Voando => Veiculo != null && Veiculo.Exists() && Veiculo.IsInAir
            && (Veiculo.Model.IsHelicopter || Veiculo.Model.IsPlane);

        /// <summary>
        /// Larga o serviço sem descer do veículo (no ar ele cairia): o veículo some e o
        /// mordomo volta pra junto do jogador.
        /// </summary>
        protected void DesistirEVoltar(string aviso)
        {
            Seguranca mordomo = Mordomo;
            Largar();

            // Sai antes: apagar o veículo com ele dentro apagaria ele junto.
            if (mordomo.Vivo)
            {
                Ped eu = Jogador;
                mordomo.Pessoa.Task.ClearAllImmediately();
                mordomo.Pessoa.Position = eu.Position - eu.ForwardVector * AtrasDoJogador;
                mordomo.Seguir();
            }

            _guardado.Soltar();

            Fala.Pedir(aviso + " " + Texto.De("O mordomo voltou pra perto de você."), PrioridadeDaFala.Critica);
        }

        /// <summary>Fica parado onde está até o jogador marcar outro waypoint.</summary>
        protected void EsperarOutroWaypoint()
        {
            _destinoQueFalhou = _destino;
            MudarEtapa(Etapa.ABordo);
        }

        protected override void AoLargar()
        {
            _carga?.Soltar();
            _carga = null;
        }

        // ------------------------------------------------------------------
        // Etapas
        // ------------------------------------------------------------------

        protected sealed override void Continuar()
        {
            if (_etapa == Etapa.Carregando)
            {
                EsperarModelo();
                return;
            }

            if (!Veiculo.Exists() || Veiculo.IsDead)
                Encerrar(Texto.De("O veículo do mordomo quebrou."), PrioridadeDaFala.Critica);
            else if (!AoVolante)
                Encerrar(Texto.De("O mordomo perdeu o controle do veículo."), PrioridadeDaFala.Critica);
            else if (!ContinuarEtapaPropria())
                ContinuarEtapa();
        }

        private void ContinuarEtapa()
        {
            switch (_etapa)
            {
                case Etapa.Buscando: Buscar(); break;
                case Etapa.Esperando: EsperarEmbarque(); break;
                case Etapa.Embarcando: ConferirEmbarque(); break;
                case Etapa.ABordo: EsperarDestino(); break;
                case Etapa.Levando: ConferirLevada(); break;
            }
        }

        private void MudarEtapa(Etapa etapa)
        {
            _etapa = etapa;
            _etapaDesde = Game.GameTime;
        }

        private bool PassouNaEtapa(int milissegundos) => Game.GameTime - _etapaDesde > milissegundos;

        private void EsperarModelo()
        {
            if (_carga.Estado == EstadoDaCarga.Carregando)
                return;

            if (_carga.Estado == EstadoDaCarga.Falhou)
                Terminar(Texto.De("O jogo não carregou o veículo do mordomo."), PrioridadeDaFala.Critica);
            else if (!TentarPartida(Jogador.Position, out Vector3 partida, out float rumo))
                Terminar(Texto.De("Não achei de onde o mordomo pode sair pra chegar aqui."), PrioridadeDaFala.Critica);
            else
                CriarVeiculo(partida, rumo);
        }

        private void CriarVeiculo(Vector3 partida, float rumo)
        {
            Vehicle novo = World.CreateVehicle(_carga.Modelo, partida, rumo);
            _carga.Soltar();
            _carga = null;
            if (novo == null || !novo.Exists())
            {
                Terminar(Texto.De("O jogo não deixou criar o veículo do mordomo."), PrioridadeDaFala.Critica);
                return;
            }

            _guardado.Guardar(novo, true);
            Assumir(novo);
            Mordomo.EntrarEmServico();
            Mordomo.Pessoa.SetIntoVehicle(novo, VehicleSeat.Driver);
            novo.IsEngineRunning = true;

            MudarEtapa(Etapa.Buscando);
            IrBuscar(Jogador.Position);
            Fala.Pedir(Texto.De("Mordomo a caminho com {0}.", _guardado.Descrever()));
        }

        private void Buscar()
        {
            if (JogadorABordo)
            {
                Embarcou();
                return;
            }

            AndamentoDoResgate andamento = ConferirBusca(Jogador.Position);
            if (andamento == AndamentoDoResgate.Chegou)
            {
                Esperar();
                Veiculo.SoundHorn(BuzinadaDeChegadaMs);
                Fala.Pedir(Texto.De("Mordomo chegou, {0}. Chegue perto que você embarca.", OndeEstaOVeiculo()),
                    PrioridadeDaFala.Critica);
            }
            else if (andamento == AndamentoDoResgate.Desistiu || PassouNaEtapa(LimiteDaBuscaMs))
            {
                AoDesistirDaBusca();
            }
        }

        private void Esperar() => MudarEtapa(Etapa.Esperando);

        private void EsperarEmbarque()
        {
            if (JogadorABordo)
                Embarcou();
            else if (PassouNaEtapa(EsperaPeloEmbarqueMs))
                Encerrar(Texto.De("O mordomo cansou de esperar."));
            else if (PertoPraEmbarcar())
                MandarEmbarcar();
        }

        private bool PertoPraEmbarcar()
        {
            Ped eu = Jogador;
            return Veiculos.AtualDe(eu) == null
                && Geometria.Distancia2D(eu.Position, Veiculo.Position) <= DistanciaPraEmbarcar
                && Math.Abs(eu.Position.Z - Veiculo.Position.Z) <= DesnivelPraEmbarcar;
        }

        private void MandarEmbarcar()
        {
            VehicleSeat banco = Veiculos.BancoDePassageiroLivre(Veiculo);
            if (banco == VehicleSeat.None)
            {
                Encerrar(Texto.De("Não tem banco livre pra você. Mande um segurança embora."));
                return;
            }

            MudarEtapa(Etapa.Embarcando);
            Jogador.Task.EnterVehicle(Veiculo, banco, TempoPraEmbarcarMs, VelocidadeDeEmbarque);
        }

        /// <summary>Se a porta não abrir a tempo (parede, outro carro), põe o jogador lá dentro.</summary>
        private void ConferirEmbarque()
        {
            if (JogadorABordo)
            {
                Embarcou();
                return;
            }

            if (!PassouNaEtapa(TempoPraEmbarcarMs))
                return;

            VehicleSeat banco = Veiculos.BancoDePassageiroLivre(Veiculo);
            if (PertoPraEmbarcar() && banco != VehicleSeat.None)
                Jogador.SetIntoVehicle(Veiculo, banco);
            Esperar();
        }

        private void Embarcou()
        {
            if (TentarDestino(out Vector3 destino))
            {
                Fala.Pedir(Texto.De("Você está a bordo."), PrioridadeDaFala.Critica);
                Partir(destino);
                return;
            }

            MudarEtapa(Etapa.ABordo);
            Fala.Pedir(Texto.De("Você está a bordo. Marque um waypoint que o mordomo leva você."),
                PrioridadeDaFala.Critica);
        }

        private bool TentarDestino(out Vector3 destino)
        {
            Vector3? waypoint = _waypoint();
            if (waypoint != null)
            {
                destino = waypoint.Value;
                return _destinoQueFalhou == null
                    || Geometria.Distancia2D(destino, _destinoQueFalhou.Value) > MudancaDeWaypoint;
            }

            destino = Vector3.Zero;
            return _destinoQueFalhou == null && TentarDestinoSemWaypoint(out destino);
        }

        private void Partir(Vector3 destino)
        {
            _destino = destino;
            _destinoQueFalhou = null;
            MudarEtapa(Etapa.Levando);
            Levar(destino);
            Fala.Pedir(Texto.De("Indo pro destino. {0}, {1}.",
                TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(Veiculo.Position, destino)),
                Bussola.Direcao(destino - Veiculo.Position)));
        }

        private void EsperarDestino()
        {
            if (!JogadorABordo)
                Encerrar(Texto.De("Você desceu. O mordomo encerrou o resgate."));
            else if (TentarDestino(out Vector3 destino))
                Partir(destino);
        }

        private void ConferirLevada()
        {
            if (!JogadorABordo)
            {
                Encerrar(Texto.De("Você desceu. O mordomo encerrou o resgate."));
                return;
            }

            Vector3? waypoint = _waypoint();
            if (waypoint != null && Geometria.Distancia2D(waypoint.Value, _destino) > MudancaDeWaypoint)
            {
                Partir(waypoint.Value);
                return;
            }

            AndamentoDoResgate andamento = ConferirViagem();
            if (andamento == AndamentoDoResgate.Chegou)
                Terminar(AvisoDeChegada(_destino), PrioridadeDaFala.Critica);
            else if (andamento == AndamentoDoResgate.Desistiu)
                AoDesistirDaViagem();
        }

        private string OndeEstaOVeiculo() => TextoDePosicao.NoChaoAte(Veiculo.Position);
    }
}

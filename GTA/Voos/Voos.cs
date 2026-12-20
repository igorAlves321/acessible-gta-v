using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Liga os voos ao ciclo do mod: pedir, acompanhar, cancelar e desfazer
    /// quando o jogo interrompe. Os arquivos desta pasta:
    /// - PistasConhecidas, MedicaoDePista e PistasDoMapa: onde ficam as pistas, conferidas no mapa do jogo.
    /// - Pista: uma pista com sentido.
    /// - TripulacaoDoVoo: a aeronave e o piloto criados, e o fim deles.
    /// - VooDeAviao: o voo de uma pista pra outra.
    /// - ManobrasDeAviao e ParadaDoAviao: decolar, entrar no pouso e pousar, iguais no voo e no piloto automático.
    /// - SaidaDaPista e TremDePouso (com LeituraDoTrem e OrdemDoTrem): de onde o avião do jogador decola e o trem dele, só do piloto automático.
    /// - ViagemAerea: o que é igual no avião e no táxi.
    /// - TaxiDeHelicoptero: o táxi até o waypoint.
    /// - VooAteOWaypoint e CarroNaPista: o voo até a pista mais perto do waypoint, e o carro pro resto.
    /// O menu fica em GTA/Menu/MenuDeVoos.cs.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDosVoosMs = 500;

        // Estática pra o piloto de avião, criado junto com a lista de jeitos de ir, usar as mesmas pistas.
        private static readonly PistasDoMapa _pistas = new PistasDoMapa();
        private readonly Intervalo _checagemDoVoo = new Intervalo(IntervaloDosVoosMs);
        private readonly Interrupcao _interrupcaoDoVoo = new Interrupcao();
        private ViagemAerea _voo;

        private bool VooEmAndamento => _voo != null;

        private void TickVoos()
        {
            if (Game.IsPaused || Game.IsLoading)
                return;

            if (!_pistas.Pronto)
                Proteger("ao conferir as pistas", _pistas.Continuar, _pistas.Desistir);

            if (!_checagemDoVoo.Passou(Game.GameTime))
                return;

            if (VooEmAndamento)
                Proteger("no voo", ConferirVoo, LargarVooPorErro);
            else
                Proteger("no carro do voo", ConferirCarroDoVoo, SoltarCarroDoVoo);
        }

        private void ConferirVoo()
        {
            string motivo = _interrupcaoDoVoo.Motivo();
            if (motivo != null)
            {
                InterromperVoo(motivo);
                return;
            }

            if (ConduzirCarroNaPista())
                return;

            // O piloto automático do mod só assume avião no ar; no chão, o voo continua sendo do menu.
            TripulacaoDoVoo tripulacao = _voo.Tripulacao;
            if (tripulacao.JogadorPilota && tripulacao.NoAr && _pilotoLigado)
            {
                tripulacao.ManterTarefaDoJogador();
                _voo.Largar();
                _voo = null;
                Fala.Pedir(Texto.De("O piloto automático assumiu. O voo do menu terminou."));
                return;
            }

            switch (_voo.Conferir())
            {
                case AndamentoDoVoo.Pousou:
                    AoPousar();
                    break;
                case AndamentoDoVoo.Acabou:
                    _voo = null;
                    break;
            }
        }

        /// <summary>Voo de uma pista da lista pra outra. Os números são a ordem de PistasConhecidas.</summary>
        private void PedirVooEntrePistas(int origem, int destino)
        {
            string motivo = MotivoPraNaoVoar() ?? MotivoDaPista(origem) ?? MotivoDaPista(destino);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            Pista de = _pistas.Conferida(origem);
            Pista ate = _pistas.Conferida(destino);
            Fala.Pedir(Texto.De("Voo de {0} pra {1}.", de.NomeFalado, ate.NomeFalado));
            ComecarVoo(new VooDeAviao(de, ate, _config.Voos.JogadorPilota, TeleporteDoJogador));
        }

        /// <summary>Um helicóptero aparece pousado perto do jogador, já com ele a bordo, e leva até o waypoint.</summary>
        private void PedirTaxiDeHelicoptero()
        {
            Vector3? waypoint = LerWaypoint();
            string motivo = MotivoPraNaoVoar() ?? MotivoDoWaypoint(waypoint);
            if (motivo == null && Corpo.EmInterior(Game.Player.Character))
                motivo = Texto.De("Saia pra um lugar aberto pro helicóptero pousar.");
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            Fala.Pedir(Texto.De("Chamando o táxi de helicóptero."));
            ComecarVoo(new TaxiDeHelicoptero(waypoint.Value, LerWaypoint));
        }

        /// <param name="destinoPorTerra">Onde ir de carro depois do pouso, ou null pra descer na pista.</param>
        private void ComecarVoo(ViagemAerea voo, Vector3? destinoPorTerra = null)
        {
            SoltarCarroDoVoo();
            _destinoPorTerra = destinoPorTerra;
            _interrupcaoDoVoo.Comecar();
            _checagemDoVoo.Reiniciar(Game.GameTime);
            _voo = voo;
            voo.Comecar();
        }

        /// <summary>O que impede qualquer voo agora, pronto pra falar, ou null.</summary>
        private string MotivoPraNaoVoar()
        {
            if (VooEmAndamento)
                return Texto.De("Já tem um voo em andamento. Cancele antes de pedir outro.");

            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;
            if (Game.IsMissionActive)
                return Texto.De("Não dá pra pedir voo durante uma missão.");
            if (TeleporteDoJogador.EmAndamento)
                return Texto.De("Espere, o teleporte ainda não terminou.");

            Ped eu = Game.Player.Character;
            if (Veiculos.AtualDe(eu) != null)
                return Texto.De("Desça do veículo pra pedir o voo.");
            return Corpo.NoAr(eu) ? Texto.De("Você está no ar. Desça pra pedir o voo.") : null;
        }

        /// <summary>
        /// O voo do menu ainda no chão é dono do avião: dois pilotos dando tarefa
        /// ao mesmo avião brigam. No ar, o piloto automático pode assumir (ConferirVoo).
        /// </summary>
        private string MotivoDoVooDoMenu(Vehicle veiculo)
        {
            bool aviaoDoVoo = VooEmAndamento && veiculo != null && _voo.Tripulacao.Aeronave == veiculo;
            return aviaoDoVoo && !_voo.Tripulacao.NoAr
                ? Texto.De("O voo do menu ainda está no chão. Cancele o voo pra usar o piloto automático.")
                : null;
        }

        /// <summary>Por que não dá pra ir até o waypoint, pronto pra falar, ou null.</summary>
        private static string MotivoDoWaypoint(Vector3? waypoint)
        {
            if (waypoint == null)
                return Texto.De("Marque um waypoint no mapa primeiro.");

            return Agua.CobreOChao(waypoint.Value) ? Texto.De("O waypoint está na água. Marque um lugar em terra.") : null;
        }

        private string MotivoDaPista(int indice)
        {
            string motivo = _pistas.MotivoSeNaoPronto();
            if (motivo != null)
                return motivo;

            if (_pistas.Conferida(indice) != null)
                return null;

            return _pistas.MotivoDoErro()
                ?? Texto.De("{0} não confere com o mapa do jogo. Esse voo não está disponível.", Texto.De(_pistas.Nome(indice)));
        }

        private void CancelarVoo()
        {
            if (!VooEmAndamento)
            {
                Fala.Pedir(Texto.De("Nenhum voo em andamento."));
                return;
            }

            if (_voo.Cancelar(_pistas) == AndamentoDoVoo.Acabou)
                _voo = null;
        }

        private string SituacaoDoVoo() => VooEmAndamento ? _voo.Situacao : Texto.De("nenhum voo");

        /// <summary>No ar com o jogador a bordo, nada é apagado: o piloto segue a tarefa que tinha.</summary>
        private void InterromperVoo(string motivo)
        {
            TripulacaoDoVoo tripulacao = _voo.Tripulacao;
            bool noAr = tripulacao.NoAr && tripulacao.JogadorABordo;
            bool jogadorPilota = tripulacao.JogadorPilota;
            LargarVooPorErro();

            string aviso = Texto.De("Voo encerrado: {0}.", motivo);
            if (noAr)
                aviso += " " + (jogadorPilota ? Texto.De("Você está no controle.") : Texto.De("O piloto continua voando."));
            Fala.Pedir(aviso, PrioridadeDaFala.Critica);
            Log.Info("Voo interrompido: " + motivo);
        }

        private void LargarVooPorErro()
        {
            LargarCarroNaPista();
            _voo?.Largar();
            _voo = null;
        }

        private void EncerrarVoos()
        {
            Limpeza.Tentar("o voo", LargarVooPorErro);
            Limpeza.Tentar("o carro do voo", SoltarCarroDoVoo);
            Limpeza.Tentar("o pouso guiado de paraquedas", LargarPousoGuiado);
        }
    }
}

using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Avião do próprio jogador. No chão, vai pelo chão até a cabeceira e decola;
    /// no ar, voa até a pista conferida mais perto do destino e pousa com a
    /// tarefa de pouso do jogo, em até 3 tentativas; depois disso, circula sobre
    /// a pista. Há dois jeitos: até o waypoint (NumPad asterisco) e pousar na
    /// pista mais perto (menu Piloto). As pistas e as manobras são as dos voos,
    /// em GTA/Voos/.
    /// </summary>
    internal sealed class PilotoDeAviao : JeitoDeVoar
    {
        private enum Fase { Parado, IndoPraCabeceira, Decolando, Voando, Pousando, Circulando }

        // Avião faz curva larga: o relevo conta bem além da linha reta.
        private const float LarguraDaRota = 300f;
        private const float RaioDaManobra = 1000f;

        // Pelo chão até a cabeceira, devagar: no pátio tem hangar, cerca e outros aviões.
        private const float VelocidadeNoChaoMs = 8f;
        private const float ChegouNaCabeceira = 20f;
        private const int TempoSemAvancarNoChaoMs = 20000;
        private const float AvancoMinimoNoChao = 5f;

        /// <summary>Mais que todo o caminho no chão: o avião vai reto do começo ao fim.</summary>
        private const float DistanciaEmLinhaReta = 2000f;

        // No ar.
        private const float RaioDaTarefa = 150f;
        private const float RaioDoCirculo = 600f;
        private const float SemDirecaoFinal = -1f;

        private const string TarefaDePouso = "SCRIPT_TASK_PLANE_LAND";

        private readonly PistasDoMapa _pistas;
        private readonly bool _soPousar;
        private readonly TremDePouso _trem = new TremDePouso();
        private readonly ParadaDoAviao _parada = new ParadaDoAviao();
        private readonly VigiaDeAvanco _caminhoNoChao = new VigiaDeAvanco(TempoSemAvancarNoChaoMs, AvancoMinimoNoChao);

        private Fase _fase;
        private int _faseDesde;
        private Vector3? _waypoint;
        private Pista _destino;
        private Pista _pistaDoPouso;
        private SaidaDaPista _saida;
        private int _pousosTentados;

        /// <summary>
        /// Arremeteu e ainda não saiu da área da aproximação. Logo depois de falhar,
        /// o avião ainda está ali perto, e um pouso novo na hora repetiria o mesmo erro.
        /// </summary>
        private bool _arremetendo;

        /// <summary>As pistas escolhidas desde que o piloto ligou: "tentar outra" não volta pra nenhuma delas.</summary>
        private readonly HashSet<string> _pistasTentadas = new HashSet<string>();

        /// <param name="pistas">As pistas conferidas no mapa, as mesmas dos voos.</param>
        /// <param name="soPousar">True: pousa na pista mais perto do avião, sem olhar o waypoint.</param>
        public PilotoDeAviao(PistasDoMapa pistas, bool soPousar) : base(minimaKmh: 150, inicialKmh: 220, maximaKmh: 400,
            folgaMinima: 80, folgaInicial: 150, folgaMaxima: 600)
        {
            _pistas = pistas;
            _soPousar = soPousar;
        }

        protected override string AvisoDeQuebra => Texto.De("O avião quebrou.");

        protected override bool PodeMudarAltitude => NoCruzeiro;

        /// <summary>
        /// Só no voo e no círculo a velocidade e a altitude são do jogador; no chão,
        /// na decolagem e no pouso, quem manda é a manobra.
        /// </summary>
        private bool NoCruzeiro => _fase == Fase.Voando || _fase == Fase.Circulando;

        public override DestinoDoJeito Destino => _soPousar ? DestinoDoJeito.Proprio : DestinoDoJeito.Waypoint;

        /// <summary>Já tocou a pista no pouso: daqui, só parar.</summary>
        private bool RodandoNaPistaDoPouso => _fase == Fase.Pousando && !EstaNoAr;

        public override bool Serve(Vehicle veiculo) => veiculo != null && veiculo.Type == VehicleType.Plane;

        /// <summary>A fase e a saída da vez anterior não valem pra esta.</summary>
        public override void Preparar(Ped jogador, Vehicle veiculo)
        {
            base.Preparar(jogador, veiculo);
            _fase = Fase.Parado;
            _saida = null;
        }

        public override string RecusaParaLigar()
        {
            string semPista = _pistas.MotivoSemPista();
            if (semPista != null)
                return semPista;

            if (EstaNoAr)
                return Veiculo.IsEngineRunning ? null : Texto.De("O motor está parado. O piloto não consegue voar assim.");

            if (_soPousar)
                return Texto.De("O avião já está no chão.");

            Pista maisPerto = _pistas.MaisPerto(Veiculo.Position);
            _saida = SaidaDaPista.Escolher(maisPerto, Veiculo);
            return _saida != null ? null : Texto.De("O avião está longe das pistas. A mais perto é {0}, a {1}. "
                + "Leve o avião até lá e ligue de novo.", maisPerto.NomeFalado, AteLa(maisPerto.Meio));
        }

        public override string RecusaDoDestino(Vector3? destino)
        {
            if (_soPousar)
                return null;
            if (destino == null)
                return Texto.De("Marque um waypoint: o piloto voa até a pista mais perto dele e pousa.");

            // Mandar voar agora faria o avião decolar de novo no meio da corrida de pouso.
            if (RodandoNaPistaDoPouso)
                return Texto.De("O avião já tocou a pista e está parando.");

            bool aindaNoChao = _fase == Fase.IndoPraCabeceira || _fase == Fase.Decolando || !EstaNoAr;
            Pista praPousar = _pistas.MaisPerto(destino.Value);
            Pista daqui = _pistas.MaisPerto(Veiculo.Position);
            return aindaNoChao && praPousar.Nome == daqui.Nome
                ? Texto.De("A pista mais perto do waypoint é esta mesma, {0}. Marque um waypoint mais longe.", daqui.NomeFalado)
                : null;
        }

        public override void Partir(Vector3? destino)
        {
            _pousosTentados = 0;
            _pistasTentadas.Clear();
            _trem.Comecar(Veiculo);

            if (_soPousar)
            {
                _waypoint = null;
                MirarEm(_pistas.MaisPerto(Veiculo.Position));
                Voar();
                Fala.Pedir(Texto.De("Pousando na pista mais perto, {0}, a {1}.", _destino.NomeFalado, AteLa(_destino.Meio)));
                return;
            }

            _waypoint = destino;
            MirarEm(_pistas.MaisPerto(destino.Value));
            if (EstaNoAr)
            {
                Voar();
                Fala.Pedir(Texto.De("Piloto de avião, pouso em {0}. {1}. Voando a {2}.",
                    _destino.NomeFalado, AteLa(_destino.Meio), TextoDaAltitude()));
                return;
            }

            // Ninguém decola de motor desligado, e a tarefa do jogo não liga sozinha.
            Veiculo.IsEngineRunning = true;
            if (_saida.PrecisaIrAteACabeceira)
            {
                IrPraCabeceira();
                Fala.Pedir(Texto.De("Piloto de avião, pouso em {0}. Indo pelo chão até a cabeceira, {1}.",
                    _destino.NomeFalado, AteLa(_saida.PontoDePartida)));
            }
            else
            {
                Decolar();
                Fala.Pedir(Texto.De("Piloto de avião, pouso em {0}. Decolando.", _destino.NomeFalado));
            }
        }

        /// <summary>
        /// Waypoint novo: troca a pista de pouso, se outra ficou mais perto dele.
        /// Circulando, até a mesma pista vale como pedido de tentar o pouso de novo.
        /// </summary>
        public override void IrPara(Vector3 destino)
        {
            _waypoint = destino;
            if (RodandoNaPistaDoPouso)
                return;

            Pista nova = _pistas.MaisPerto(destino);
            if (nova.Nome == _destino.Nome)
            {
                if (_fase == Fase.Circulando)
                    TentarDeNovo();
                return;
            }

            MirarEm(nova);
            _pousosTentados = 0;
            Log.Info("Piloto de avião: pista de pouso agora é " + nova.Nome + ".");
            if (_fase == Fase.Voando || _fase == Fase.Pousando || _fase == Fase.Circulando)
                Voar();
            Fala.Pedir(Texto.De("Pouso agora em {0}.", nova.NomeFalado));
        }

        /// <summary>
        /// "Pousar o avião" de novo com este jeito já ligado: circulando, tenta
        /// outra pista; antes disso, ele já está indo pousar.
        /// </summary>
        public void TentarOutraPista()
        {
            if (_fase != Fase.Circulando)
            {
                Fala.Pedir(Texto.De("Já estou indo pousar em {0}.", _destino.NomeFalado));
                return;
            }

            Pista outra = _pistas.MaisPertoFora(Veiculo.Position, _pistasTentadas);
            if (outra == null)
            {
                Fala.Pedir(Texto.De("Não há outra pista conferida. Continuo circulando."));
                return;
            }

            MirarEm(outra);
            _pousosTentados = 0;
            Voar();
            Fala.Pedir(Texto.De("Tentando outra pista, {0}, a {1}.", outra.NomeFalado, AteLa(outra.Meio)));
        }

        private void MirarEm(Pista pista)
        {
            _destino = pista;
            _pistasTentadas.Add(pista.Nome);
        }

        private void TentarDeNovo()
        {
            _pousosTentados = 0;
            Voar();
            Fala.Pedir(Texto.De("Tentando de novo o pouso em {0}.", _destino.NomeFalado));
        }

        public override FimDoPiloto Conferir()
        {
            AvisarSeOMotorParou();
            _trem.Conferir();

            switch (_fase)
            {
                case Fase.IndoPraCabeceira: return ConferirCaminhoNoChao();
                case Fase.Decolando: return ConferirDecolagem();
                case Fase.Voando: ConferirVoo(); break;
                case Fase.Pousando: return ConferirPouso();
            }

            return null;
        }

        /// <summary>Pousando, a tarefa é a de pouso do jogo, que pode não aparecer como missão do veículo.</summary>
        public override bool TarefaAindaEhMinha()
        {
            return base.TarefaAindaEhMinha()
                || (_fase == Fase.Pousando && Jogador.Exists() && TarefaDoJogo.EstaAtiva(Jogador, TarefaDePouso));
        }

        /// <summary>O mais alto entre o avião, o ponto aonde ele vai e a pista de pouso.</summary>
        protected override float MedirRelevo(Vector3 alvo)
        {
            Vector3 aqui = Veiculo.Position;
            float nasPontas = Math.Max(Relevo.MaisAltoEmVolta(aqui, RaioDaManobra), Relevo.MaisAltoEmVolta(alvo, RaioDaManobra));
            float naRota = Math.Max(Relevo.MaisAltoNaRota(aqui, alvo, LarguraDaRota),
                Relevo.MaisAltoNaRota(alvo, _destino.Meio, LarguraDaRota));
            return Math.Max(nasPontas, naRota);
        }

        /// <summary>Fora do cruzeiro a velocidade nova não seria usada, e dizer o número enganaria.</summary>
        public override void MudarVelocidade(int sentido)
        {
            if (NoCruzeiro)
                base.MudarVelocidade(sentido);
            else
                Fala.Pedir(Texto.De("Agora não dá pra mudar a velocidade."));
        }

        protected override void AplicarVelocidade() => RefazerMissaoNoAr();

        protected override void AplicarAltitude() => RefazerMissaoNoAr();

        private void MudarDeFase(Fase fase)
        {
            _fase = fase;
            _faseDesde = Game.GameTime;
            Log.Info("Piloto de avião: " + fase + ", pista " + _destino.Nome + ", altitude "
                + Veiculo.Position.Z.ToString("F0") + " m.");
        }

        private bool PassouNaFase(int milissegundos) => Game.GameTime - _faseDesde > milissegundos;

        // No chão

        private void IrPraCabeceira()
        {
            MudarDeFase(Fase.IndoPraCabeceira);
            Vector3 alvo = _saida.PontoDePartida;
            _caminhoNoChao.Reiniciar(-Geometria.Distancia2D(Veiculo.Position, alvo), Game.GameTime);

            // O mod só aceita ir pelo chão até 1,5 km da cabeceira (SaidaDaPista): é um trecho curto, feito
            // rodando e reto até o ponto. Se algo travar o caminho, o vigia de avanço devolve o controle.
            const VehicleDrivingFlags noChao = VehicleDrivingFlags.PlaneTaxiMode | VehicleDrivingFlags.ForceStraightLine;
            Missao = VehicleMissionType.GoTo;
            Function.Call(Hash.TASK_VEHICLE_MISSION_COORS_TARGET, Jogador, Veiculo, alvo.X, alvo.Y, alvo.Z,
                (int)Missao, VelocidadeNoChaoMs, (int)noChao, ChegouNaCabeceira / 2f, DistanciaEmLinhaReta, false);
        }

        private FimDoPiloto ConferirCaminhoNoChao()
        {
            float falta = Geometria.Distancia2D(Veiculo.Position, _saida.PontoDePartida);
            if (falta <= ChegouNaCabeceira)
            {
                Decolar();
                Fala.Pedir(Texto.De("Na cabeceira. Decolando."));
                return null;
            }

            return _caminhoNoChao.Parou(-falta, Game.GameTime)
                ? new FimDoPiloto(Texto.De("Não consegui levar o avião até a cabeceira. Você está no controle."))
                : null;
        }

        private void Decolar()
        {
            MudarDeFase(Fase.Decolando);
            Vector3 subida = ManobrasDeAviao.PontoDeSubida(_saida.Sentido);
            CalcularAltitude(subida);
            MandarVoar(subida, VehicleMissionType.GoTo, RaioDaTarefa);
        }

        private FimDoPiloto ConferirDecolagem()
        {
            if (EstaNoAr && Veiculo.HeightAboveGround > ManobrasDeAviao.AlturaDeDecolado)
            {
                _trem.PedirEmCima();
                Voar();
                Fala.Pedir(Texto.De("Decolou. Pouso em {0}, {1}. Voando a {2}.",
                    _destino.NomeFalado, AteLa(_destino.Meio), TextoDaAltitude()));
                return null;
            }

            return PassouNaFase(ManobrasDeAviao.LimiteDaDecolagemMs) && !EstaNoAr
                ? new FimDoPiloto(Texto.De("O avião não decolou. Você está no controle."))
                : null;
        }

        // No ar

        /// <summary>Até o ponto alinhado com a pista, antes da cabeceira de quem chega.</summary>
        private void Voar()
        {
            MudarDeFase(Fase.Voando);
            _arremetendo = false;
            _pistaDoPouso = _destino.NoSentidoDe(Veiculo.Position);
            Vector3 aproximacao = ManobrasDeAviao.PontoDeAproximacao(_pistaDoPouso);
            CalcularAltitude(aproximacao);
            MandarVoar(aproximacao, VehicleMissionType.GoTo, RaioDaTarefa);
        }

        private void ConferirVoo()
        {
            bool perto = ManobrasDeAviao.HoraDePousar(Veiculo.Position, _pistaDoPouso);
            if (_arremetendo)
            {
                if (!perto)
                {
                    _arremetendo = false;
                    Log.Info("Piloto de avião: saiu da área da aproximação, o próximo pouso está liberado.");
                }

                return;
            }

            if (perto)
                Pousar();
        }

        private void Pousar()
        {
            MudarDeFase(Fase.Pousando);
            _parada.Reiniciar();
            Missao = VehicleMissionType.Land;
            ManobrasDeAviao.Pousar(Jogador, Veiculo, _pistaDoPouso);

            string aviso = _pousosTentados == 0
                ? Texto.De("Aproximação de {0}. Começando o pouso.", _destino.NomeFalado)
                : Texto.De("Aproximação de {0}. Tentativa {1} de {2}.", _destino.NomeFalado,
                    _pousosTentados + 1, ManobrasDeAviao.TentativasDePouso);
            if (_trem.PedirEmbaixo())
                aviso += " " + Texto.De("Baixando o trem de pouso.");
            Fala.Pedir(aviso);
        }

        private FimDoPiloto ConferirPouso()
        {
            if (_parada.Parou(Veiculo))
                return Pousou();

            if (!PassouNaFase(ManobrasDeAviao.LimiteDoPousoMs))
                return null;

            _pousosTentados++;
            Log.Info("Piloto de avião: pouso em " + _destino.Nome + " não terminou, tentativa " + _pousosTentados + ".");
            if (_pousosTentados < ManobrasDeAviao.TentativasDePouso)
            {
                Voar();
                _arremetendo = true;
                Fala.Pedir(Texto.De("O pouso não deu certo. Arremetendo pra tentar de novo."), PrioridadeDaFala.Critica);
            }
            else
            {
                Circular();
            }

            return null;
        }

        private FimDoPiloto Pousou()
        {
            Vector3 onde = Veiculo.Position;
            bool naPista = _pistaDoPouso.Cobre(onde);
            Log.Info("Piloto de avião: parou em " + onde + ", " + (naPista ? "na pista " : "fora da pista ") + _destino.Nome + ".");
            if (!naPista)
                return ParouForaDaPista(TextoDeDistancia.MetrosOuQuilometros(_pistaDoPouso.DistanciaDaLinha(onde)));

            return new FimDoPiloto(_waypoint == null
                ? Texto.De("Pousou em {0}. Você está no controle.", _destino.NomeFalado)
                : Texto.De("Pousou em {0}. Waypoint a {1}. Você está no controle.", _destino.NomeFalado, AteLa(_waypoint.Value)));
        }

        /// <summary>Parado na grama ou no pátio: dizer "pousou em" faria o jogador achar que está na pista.</summary>
        private FimDoPiloto ParouForaDaPista(string distancia)
        {
            return new FimDoPiloto(_waypoint == null
                ? Texto.De("Parou fora da pista, a {0} dela, em {1}. Você está no controle.", distancia, _destino.NomeFalado)
                : Texto.De("Parou fora da pista, a {0} dela, em {1}. Waypoint a {2}. Você está no controle.",
                    distancia, _destino.NomeFalado, AteLa(_waypoint.Value)));
        }

        private void Circular()
        {
            MudarDeFase(Fase.Circulando);
            CalcularAltitude(_destino.Meio);
            MandarVoar(_destino.Meio, VehicleMissionType.Circle, RaioDoCirculo);

            // No pouso pedido pelo menu, o waypoint não muda nada: quem tenta outra pista é o próprio menu.
            string saida = _soPousar
                ? Texto.De("Escolha Pousar o avião de novo pra tentar outra pista, ou aperte a tecla do piloto duas vezes pra assumir.")
                : Texto.De("Marque outro waypoint, ou aperte a tecla do piloto duas vezes pra assumir.");
            Fala.Pedir(Texto.De("Não consegui pousar em {0}. Circulando sobre a pista.", _destino.NomeFalado) + " " + saida,
                PrioridadeDaFala.Critica);
        }

        /// <summary>Velocidade ou altitude nova: só no voo e no círculo, que não estão presos à pista.</summary>
        private void RefazerMissaoNoAr()
        {
            if (_fase == Fase.Voando)
                MandarVoar(ManobrasDeAviao.PontoDeAproximacao(_pistaDoPouso), VehicleMissionType.GoTo, RaioDaTarefa);
            else if (_fase == Fase.Circulando)
                MandarVoar(_destino.Meio, VehicleMissionType.Circle, RaioDoCirculo);
        }

        private void MandarVoar(Vector3 alvo, VehicleMissionType tipo, float raio)
        {
            Missao = tipo;
            Jogador.Task.StartPlaneMission(Veiculo, new Vector3(alvo.X, alvo.Y, AltitudeDeVoo), tipo,
                VelocidadeMs, raio, AltitudeDeVoo, FolgaMinima, SemDirecaoFinal, false);
        }
    }
}

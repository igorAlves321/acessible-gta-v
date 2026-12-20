using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    internal enum AndamentoDoVoo
    {
        Seguindo,

        /// <summary>Parou na pista de destino com o jogador a bordo. Quem pediu decide o que vem depois.</summary>
        Pousou,

        /// <summary>Terminou, deu errado ou foi cancelado. O aviso já foi falado e tudo já foi desfeito.</summary>
        Acabou,
    }

    /// <summary>
    /// Um voo de avião de uma pista pra outra: leva o jogador até a pista de
    /// saída, cria o avião e o piloto, decola, voa acima do relevo da rota e
    /// pousa com a tarefa de pouso do jogo. Quem pilota pode ser uma pessoa
    /// criada pelo mod ou o próprio jogador, com as mesmas tarefas.
    /// </summary>
    internal sealed class VooDeAviao
    {
        private enum Etapa { IndoPraPista, Embarcando, Decolando, Voando, Pousando, Circulando, Pousado, Descendo, Fim }

        private static readonly Model ModeloDoAviao = VehicleHash.Velum;
        private static readonly Model ModeloDoPiloto = PedHash.Pilot01SMM;

        // Ida até a pista.
        private const float PertoDaPista = 250f;
        private const float AoLadoDaPista = 40f;

        // Onde o avião aparece: um pouco depois da cabeceira, e mais pra frente se tiver algo ali.
        private const float PartidaDepoisDaCabeceira = 30f;
        private const float PassoSeOcupado = 40f;
        private const int LugaresDePartida = 4;
        private const float RaioOcupado = 8f;
        private const float DiferencaDoChaoAceita = 5f;

        // O chão da corrida de decolagem, conferido de perto antes de criar o avião.
        private const float CorridaConferida = 400f;
        private const float PassoDaCorrida = 25f;
        private const float DesnivelDaCorrida = 2.5f;

        // Voo. O Velum é lento: velocidades em m/s.
        private const float VelocidadeDeCruzeiroMs = 55f;
        private const float LarguraDaRota = 300f;
        private const int FolgaDeCruzeiro = 200;
        private const int FolgaMinimaDoChao = 60;
        private const float DistanciaDaSubida = 2000f;
        private const float AlturaDeDecolado = 60f;
        private const int LimiteDaDecolagemMs = 60000;
        private const float DistanciaDaAproximacao = 4000f;
        private const float ComecaOPouso = 2000f;
        private const float RaioDaTarefa = 150f;
        private const float RaioDoCirculo = 600f;
        private const float SemDirecaoFinal = -1f;

        // Pouso.
        private const int LimiteDoPousoMs = 150000;
        private const int TentativasDePouso = 3;
        private const float VelocidadeDeParado = 1f;
        private const int LeiturasParado = 2;
        private const int LimiteParaDescerMs = 10000;

        private readonly TripulacaoDoVoo _tripulacao = new TripulacaoDoVoo();
        private readonly Action<DestinoDeTeleporte> _teleportar;
        private readonly Func<bool> _teleportando;
        private readonly bool _jogadorPilota;
        private readonly Pista _origem;
        private CargaDeModelo _cargaDoAviao;
        private CargaDeModelo _cargaDoPiloto;
        private Pista _destino;
        private Pista _pistaDoPouso;
        private Etapa _etapa;
        private int _etapaDesde;
        private int _altitude;
        private int _pousosTentados;
        private int _leiturasParado;

        public VooDeAviao(Pista origem, Pista destino, bool jogadorPilota,
            Action<DestinoDeTeleporte> teleportar, Func<bool> teleportando)
        {
            _origem = origem;
            _destino = destino;
            _jogadorPilota = jogadorPilota;
            _teleportar = teleportar;
            _teleportando = teleportando;
        }

        public TripulacaoDoVoo Tripulacao => _tripulacao;

        public Pista Destino => _destino;

        /// <summary>O jogador está a bordo e a pista de pouso mudou por causa de um cancelamento.</summary>
        public bool Desviado { get; private set; }

        /// <summary>Pra consulta no menu: "voando pra Sandy Shores, faltam 3 quilômetros".</summary>
        public string Situacao
        {
            get
            {
                switch (_etapa)
                {
                    case Etapa.IndoPraPista:
                    case Etapa.Embarcando:
                        return Texto.De("preparando o avião em {0}", _origem.NomeFalado);
                    case Etapa.Decolando:
                        return Texto.De("decolando de {0}", _origem.NomeFalado);
                    case Etapa.Voando:
                        return Texto.De("voando pra {0}, faltam {1}", _destino.NomeFalado, Falta());
                    case Etapa.Pousando:
                        return Texto.De("pousando em {0}", _destino.NomeFalado);
                    case Etapa.Circulando:
                        return Texto.De("circulando sobre {0}", _destino.NomeFalado);
                    default:
                        return Texto.De("em solo, em {0}", _destino.NomeFalado);
                }
            }
        }

        /// <summary>Começa a viagem até a pista de saída. A recusa (veículo, missão) é de quem chama.</summary>
        public void Comecar()
        {
            _cargaDoAviao = new CargaDeModelo(ModeloDoAviao);
            _cargaDoPiloto = _jogadorPilota ? null : new CargaDeModelo(ModeloDoPiloto);
            _altitude = (int)Math.Ceiling(Relevo.MaisAltoNaRota(_origem.Meio, _destino.Meio, LarguraDaRota)) + FolgaDeCruzeiro;
            Log.Info("Voo de " + _origem.Nome + " pra " + _destino.Nome + ", altitude " + _altitude + " m.");

            Vector3 partida = _origem.Ponto(PartidaDepoisDaCabeceira);
            if (Geometria.Distancia2D(Game.Player.Character.Position, partida) > PertoDaPista)
            {
                Vector3 lado = Geometria.ADireitaDe(_origem.Rumo) * AoLadoDaPista;
                _teleportar(new DestinoDeTeleporte(_origem.NomeFalado, partida + lado, true, false));
            }

            MudarEtapa(Etapa.IndoPraPista);
        }

        /// <summary>Chame a cada meio segundo, mais ou menos.</summary>
        public AndamentoDoVoo Conferir()
        {
            if (_etapa == Etapa.IndoPraPista)
                return EsperarChegarNaPista();
            if (_etapa == Etapa.Embarcando)
                return Embarcar();

            string problema = Problema();
            if (problema != null)
                return Acabar(problema, PrioridadeDaFala.Critica);

            switch (_etapa)
            {
                case Etapa.Decolando: return ConferirDecolagem();
                case Etapa.Voando: return ConferirVoo();
                case Etapa.Pousando: return ConferirPouso();
                case Etapa.Descendo: return ConferirDescida();
                case Etapa.Fim: return AndamentoDoVoo.Acabou;
                default: return AndamentoDoVoo.Seguindo;
            }
        }

        /// <summary>Depois de pousar: o jogador desce e o avião some.</summary>
        public void Desembarcar()
        {
            MudarEtapa(Etapa.Descendo);
            Game.Player.Character.Task.LeaveVehicle();
        }

        /// <summary>
        /// O jogador pediu pra parar. No chão, para na hora. No ar, se ele pilota,
        /// o controle é dele; se não, o piloto pousa na pista mais perto.
        /// </summary>
        public AndamentoDoVoo Cancelar(PistasDoMapa pistas)
        {
            if (!_tripulacao.Existe || !_tripulacao.NoAr || !_tripulacao.JogadorABordo)
                return Acabar(Texto.De("Voo cancelado."), PrioridadeDaFala.Informativa);

            if (_tripulacao.JogadorPilota)
            {
                Game.Player.Character.Task.ClearAll();
                return Acabar(Texto.De("Voo cancelado. Você está no controle."), PrioridadeDaFala.Critica);
            }

            Pista maisPerto = pistas.MaisPerto(_tripulacao.Aeronave.Position, _etapa == Etapa.Circulando ? _destino : null)
                ?? _destino;
            _destino = maisPerto;
            Desviado = true;
            _pousosTentados = 0;
            Voar();
            Fala.Pedir(Texto.De("No ar o piloto não para. Ele vai pousar em {0}, a {1}.", _destino.NomeFalado, Falta()),
                PrioridadeDaFala.Critica);
            return AndamentoDoVoo.Seguindo;
        }

        /// <summary>Morte, prisão, troca, cena, missão ou fim do mod: desfaz sem falar.</summary>
        public void Largar()
        {
            _etapa = Etapa.Fim;
            _cargaDoAviao?.Soltar();
            _cargaDoPiloto?.Soltar();
            _tripulacao.Desfazer();
        }

        // ------------------------------------------------------------------
        // Até a pista
        // ------------------------------------------------------------------

        private AndamentoDoVoo EsperarChegarNaPista()
        {
            if (_teleportando())
                return AndamentoDoVoo.Seguindo;

            // O teleporte já falou por que não deu.
            if (Geometria.Distancia2D(Game.Player.Character.Position, _origem.Ponto(PartidaDepoisDaCabeceira)) > PertoDaPista)
            {
                Largar();
                return AndamentoDoVoo.Acabou;
            }

            MudarEtapa(Etapa.Embarcando);
            return AndamentoDoVoo.Seguindo;
        }

        private AndamentoDoVoo Embarcar()
        {
            EstadoDaCarga aviao = _cargaDoAviao.Estado;
            EstadoDaCarga piloto = _cargaDoPiloto?.Estado ?? EstadoDaCarga.Pronto;
            if (aviao == EstadoDaCarga.Falhou || piloto == EstadoDaCarga.Falhou)
                return Acabar(Texto.De("O jogo não carregou o avião."), PrioridadeDaFala.Critica);
            if (aviao != EstadoDaCarga.Pronto || piloto != EstadoDaCarga.Pronto)
                return AndamentoDoVoo.Seguindo;

            if (!TentarLugarDePartida(out Vector3 lugar))
                return Acabar(Texto.De("{0}: a pista está ocupada ou com algo no caminho. Voo cancelado.",
                    _origem.NomeFalado), PrioridadeDaFala.Critica);

            bool montou = _tripulacao.Montar(_cargaDoAviao.Modelo, _jogadorPilota ? (Model?)null : _cargaDoPiloto.Modelo,
                lugar, _origem.Heading);
            _cargaDoAviao.Soltar();
            _cargaDoPiloto?.Soltar();
            if (!montou)
                return Acabar(Texto.De("O jogo não deixou criar o avião."), PrioridadeDaFala.Critica);

            _tripulacao.Aeronave.PlaceOnGround();
            Decolar();
            Fala.Pedir(_jogadorPilota
                ? Texto.De("Você está no banco do piloto. O avião decola sozinho de {0}. Cancele o voo pra assumir.",
                    _origem.NomeFalado)
                : Texto.De("A bordo. Decolando de {0} pra {1}.", _origem.NomeFalado, _destino.NomeFalado),
                PrioridadeDaFala.Critica);
            return AndamentoDoVoo.Seguindo;
        }

        /// <summary>Um lugar na linha da pista, sem veículo em cima, com chão plano pra correr à frente.</summary>
        private bool TentarLugarDePartida(out Vector3 lugar)
        {
            lugar = Vector3.Zero;
            for (int i = 0; i < LugaresDePartida; i++)
            {
                Vector3 ponto = _origem.Ponto(PartidaDepoisDaCabeceira + i * PassoSeOcupado);
                if (!Relevo.TentarChao(ponto, out float chao) || Math.Abs(chao - _origem.Inicio.Z) > DiferencaDoChaoAceita)
                    continue;

                ponto.Z = chao;
                if (Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, ponto.X, ponto.Y, ponto.Z, RaioOcupado)
                    || !CorridaLivre(ponto, i * PassoSeOcupado))
                    continue;

                lugar = ponto;
                return true;
            }

            Log.Info("Voo: nenhum lugar de partida livre em " + _origem.Nome + ".");
            return false;
        }

        /// <summary>O chão exato à frente, já carregado com o jogador perto: telhado ou barranco no caminho reprova.</summary>
        private bool CorridaLivre(Vector3 partida, float jaAndado)
        {
            float corrida = Math.Min(CorridaConferida, _origem.Comprimento - PartidaDepoisDaCabeceira - jaAndado);
            for (float metros = PassoDaCorrida; metros <= corrida; metros += PassoDaCorrida)
            {
                Vector3 ponto = partida + _origem.Rumo * metros;
                if (Relevo.TentarChao(ponto, out float chao) && Math.Abs(chao - partida.Z) > DesnivelDaCorrida)
                    return false;
            }

            return true;
        }

        // ------------------------------------------------------------------
        // No ar
        // ------------------------------------------------------------------

        /// <summary>O que impede de continuar, ou null.</summary>
        private string Problema()
        {
            if (!_tripulacao.Existe || _tripulacao.Aeronave.IsDead)
                return Texto.De("O avião quebrou. Voo encerrado.");
            if (_etapa == Etapa.Descendo)
                return null;
            if (!_tripulacao.JogadorABordo)
                return Texto.De("Você saiu do avião. Voo encerrado.");
            if (_tripulacao.PilotoNoControle)
                return null;

            return _tripulacao.JogadorPilota
                ? Texto.De("Você saiu do banco do piloto. Voo encerrado.")
                : Texto.De("O piloto não está mais no controle. Voo encerrado.");
        }

        private void Decolar()
        {
            MudarEtapa(Etapa.Decolando);
            Vector3 subida = _origem.Fim + _origem.Rumo * DistanciaDaSubida;
            Missao(subida, VehicleMissionType.GoTo, RaioDaTarefa);
        }

        private AndamentoDoVoo ConferirDecolagem()
        {
            if (_tripulacao.NoAr && _tripulacao.Aeronave.HeightAboveGround > AlturaDeDecolado)
            {
                Voar();
                Fala.Pedir(Texto.De("Decolamos. {0}, {1}, {2}.", _destino.NomeFalado, Falta(),
                    Bussola.Direcao(_destino.Meio - _tripulacao.Aeronave.Position)));
                return AndamentoDoVoo.Seguindo;
            }

            return PassouNaEtapa(LimiteDaDecolagemMs) && !_tripulacao.NoAr
                ? Acabar(Texto.De("O avião não decolou. Voo cancelado."), PrioridadeDaFala.Critica)
                : AndamentoDoVoo.Seguindo;
        }

        /// <summary>Vai pra um ponto bem antes da cabeceira, alinhado com a pista, pra entrar reto no pouso.</summary>
        private void Voar()
        {
            MudarEtapa(Etapa.Voando);
            _pistaDoPouso = _destino.NoSentidoDe(_tripulacao.Aeronave.Position);
            Missao(Aproximacao(), VehicleMissionType.GoTo, RaioDaTarefa);
        }

        private Vector3 Aproximacao() => _pistaDoPouso.Inicio - _pistaDoPouso.Rumo * DistanciaDaAproximacao;

        private AndamentoDoVoo ConferirVoo()
        {
            if (Geometria.Distancia2D(_tripulacao.Aeronave.Position, Aproximacao()) <= ComecaOPouso)
                Pousar();
            return AndamentoDoVoo.Seguindo;
        }

        private void Pousar()
        {
            MudarEtapa(Etapa.Pousando);
            _leiturasParado = 0;
            Vector3 inicio = _pistaDoPouso.Inicio;
            Vector3 fim = _pistaDoPouso.Fim;
            Function.Call(Hash.TASK_PLANE_LAND, _tripulacao.Piloto, _tripulacao.Aeronave,
                inicio.X, inicio.Y, inicio.Z, fim.X, fim.Y, fim.Z);
            Fala.Pedir(Texto.De("Começando o pouso em {0}.", _destino.NomeFalado));
        }

        private AndamentoDoVoo ConferirPouso()
        {
            if (Parado())
                return ChegouNoChao();

            if (!PassouNaEtapa(LimiteDoPousoMs))
                return AndamentoDoVoo.Seguindo;

            _pousosTentados++;
            Log.Info("Voo: pouso em " + _destino.Nome + " não terminou, tentativa " + _pousosTentados + ".");
            if (_pousosTentados < TentativasDePouso)
            {
                Voar();
                Fala.Pedir(Texto.De("O pouso não deu certo. Tentando de novo."), PrioridadeDaFala.Critica);
            }
            else
            {
                Circular();
            }

            return AndamentoDoVoo.Seguindo;
        }

        private void Circular()
        {
            MudarEtapa(Etapa.Circulando);
            Missao(_destino.Meio, VehicleMissionType.Circle, RaioDoCirculo);
            Fala.Pedir(Texto.De("Não consegui pousar em {0}. Circulando sobre a pista. Cancele o voo pra tentar outra pista.",
                _destino.NomeFalado), PrioridadeDaFala.Critica);
        }

        /// <summary>No chão e quase parado em duas leituras seguidas.</summary>
        private bool Parado()
        {
            bool parado = !_tripulacao.NoAr && _tripulacao.Aeronave.Speed < VelocidadeDeParado;
            _leiturasParado = parado ? _leiturasParado + 1 : 0;
            return _leiturasParado >= LeiturasParado;
        }

        private AndamentoDoVoo ChegouNoChao()
        {
            MudarEtapa(Etapa.Pousado);
            Vector3 onde = _tripulacao.Aeronave.Position;
            Log.Info("Voo: pousou em " + _destino.Nome + ", parado em " + onde + ".");
            Fala.Pedir(Texto.De("Pousamos em {0}.", _destino.NomeFalado), PrioridadeDaFala.Critica);
            return AndamentoDoVoo.Pousou;
        }

        private AndamentoDoVoo ConferirDescida()
        {
            if (!_tripulacao.JogadorABordo || PassouNaEtapa(LimiteParaDescerMs))
            {
                _etapa = Etapa.Fim;
                _tripulacao.Desfazer();
                return AndamentoDoVoo.Acabou;
            }

            return AndamentoDoVoo.Seguindo;
        }

        private void Missao(Vector3 alvo, VehicleMissionType tipo, float raio)
        {
            _tripulacao.Piloto.Task.StartPlaneMission(_tripulacao.Aeronave, new Vector3(alvo.X, alvo.Y, _altitude), tipo,
                VelocidadeDeCruzeiroMs, raio, _altitude, FolgaMinimaDoChao, SemDirecaoFinal, false);
        }

        // ------------------------------------------------------------------

        private AndamentoDoVoo Acabar(string aviso, PrioridadeDaFala prioridade)
        {
            bool ficouNoAr = _tripulacao.NoAr && _tripulacao.JogadorABordo;
            Largar();
            Fala.Pedir(ficouNoAr && !_jogadorPilota ? aviso + " " + Texto.De("Você está no ar.") : aviso, prioridade);
            Log.Info("Voo: " + aviso);
            return AndamentoDoVoo.Acabou;
        }

        private string Falta()
        {
            Vector3 aqui = _tripulacao.Existe ? _tripulacao.Aeronave.Position : Game.Player.Character.Position;
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, _destino.Meio));
        }

        private void MudarEtapa(Etapa etapa)
        {
            _etapa = etapa;
            _etapaDesde = Game.GameTime;
        }

        private bool PassouNaEtapa(int milissegundos) => Game.GameTime - _etapaDesde > milissegundos;
    }
}

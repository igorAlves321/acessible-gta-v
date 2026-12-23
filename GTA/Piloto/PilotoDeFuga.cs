using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Foge da polícia de carro: corre no limite do carro pra uma rua longe dos policiais, e
    /// troca de rua quando chega ou quando um deles fecha a frente. Quando as estrelas
    /// começam a piscar (a polícia perdeu de vista), vai com calma pra um canto quieto
    /// perto, para lá e espera as estrelas sumirem. Se a polícia achar de novo, volta a fugir.
    /// As trocas vêm dos eventos do leitor do piloto (AoEvento).
    /// </summary>
    internal sealed class PilotoDeFuga : JeitoDeVeiculo
    {
        private enum Fase
        {
            Fugindo,
            IndoProEsconderijo,
            Escondido,
        }

        /// <summary>Perto assim do canto quieto, já para: chegar no ponto exato não importa.</summary>
        private const float RaioDoEsconderijoM = 25f;

        /// <summary>Ação do TASK_VEHICLE_TEMP_ACTION: frear até parar, e segurar até o tempo acabar.</summary>
        private const int FrearAteParar = 27;

        /// <summary>Segura o freio parado; se a polícia achar antes, a fuga dá outra tarefa.</summary>
        private const int TempoParadoNoEsconderijoMs = 600000;

        private const float DistanciaDeParada = 10f;
        private const float RaioDeChegada = 40f;
        private const int ParadoAteRefazerMs = 8000;

        /// <summary>Perto assim, já escolhe a rua seguinte, pra não parar.</summary>
        private const float PertoDaRuaM = 90f;

        /// <summary>Sem ser visto, correr menos: bater ou cruzar outra viatura recomeça a busca.</summary>
        private const float SemSerVistoMs = 25f;

        /// <summary>Sem saber se vai virar, passa na esquina mais rápido do que na viagem: devagar, a polícia alcança.</summary>
        private const float NaEsquinaMs = 18f;

        private const float PolicialFechandoM = 80f;

        /// <summary>Trocar de rua sem parar faria o carro rodar no mesmo lugar.</summary>
        private const int EntreTrocasMs = 6000;

        private const int PresoMs = 2000;
        private const float RaioDePreso = 2f;

        private readonly Func<bool> _deveFugir;
        private readonly RotaDeCarro _rota = new RotaDeCarro(DistanciaDeParada, RaioDeChegada, ParadoAteRefazerMs,
            EstilosDoPiloto.Fugindo);
        private readonly RitmoDoPiloto _ritmo = new RitmoDoPiloto(NaEsquinaMs);
        private readonly DetectorDeEmpacado _empacado = new DetectorDeEmpacado(PresoMs, RaioDePreso);
        private readonly SaidaDeRe _re = new SaidaDeRe();
        private bool _saindoDeRe;
        private Fase _fase;
        private Vector3? _esconderijo;
        private Vector3? _rua;
        private int _escolheuEm;

        /// <param name="deveFugir">Se a polícia está atrás e a missão não quer outra coisa.</param>
        /// <param name="interrompeuViagem">O piloto já estava levando o jogador quando a polícia apareceu.</param>
        public PilotoDeFuga(Func<bool> deveFugir, bool interrompeuViagem = false) : base(minimaKmh: 30, inicialKmh: 160, maximaKmh: 250)
        {
            _deveFugir = deveFugir;
            InterrompeuViagem = interrompeuViagem;
        }

        public bool InterrompeuViagem { get; }

        /// <summary>O carro ficou preso e nenhuma ré resolveu: ligar o piloto de novo daria no mesmo.</summary>
        public bool FicouPreso { get; private set; }

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        /// <summary>O mapa não manda: o destino do jogador espera a fuga acabar.</summary>
        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override ModoDoPiloto Modo => ModoDoPiloto.FugirDaPolicia;

        public override bool Serve(Vehicle veiculo) => veiculo != null && Veiculos.EhDeRua(veiculo) && _deveFugir();

        public override void Partir(Vector3? destino)
        {
            ComecarNoLimite(RitmoDoPiloto.LimiteDoCarroKmh(Veiculo));
            _rota.Preparar(Jogador, Veiculo);
            RotaDeCarro.PrepararJogador(Jogador);
            _ritmo.Reiniciar();
            _empacado.Reiniciar(Veiculo.Position, Game.GameTime);
            _re.Reiniciar(Veiculo.Position);
            _saindoDeRe = false;
            _fase = Fase.Fugindo;
            TrocarDeRua(ContagemDaPolicia.Lugares(Jogador));
            Fala.Pedir(Texto.De("Fugindo da polícia, {0}.", MenuDoJogador.Procurado()), PrioridadeDaFala.Importante);
            if (PoliciaPerdeuDeVista())
                ProcurarEsconderijo();
        }

        public override void AoEvento(EventoDoPiloto evento)
        {
            switch (evento.Tipo)
            {
                case TipoDeEvento.EstrelasComecaramAPiscar:
                    if (_fase == Fase.Fugindo)
                        ProcurarEsconderijo();
                    break;

                case TipoDeEvento.EstrelasPararamDePiscar:
                case TipoDeEvento.GanhouEstrelas:
                    if (_fase != Fase.Fugindo)
                        VoltarAFugir();
                    break;
            }
        }

        /// <summary>Quem escolhe pra onde ir é a fuga.</summary>
        public override void IrPara(Vector3 destino)
        {
        }

        public override void Encerrar()
        {
            if (Jogador.Exists())
                RotaDeCarro.PrepararMotorista(Jogador);
        }

        public override FimDoPiloto ConferirTodoFrame()
        {
            if (_saindoDeRe || _fase == Fase.Escondido)
                return null;

            float limite = PoliciaPerdeuDeVista() ? Math.Min(VelocidadeMs, SemSerVistoMs) : VelocidadeMs;
            float? velocidade = _ritmo.Conferir(Veiculo, limite, destinoDoMapa: null);
            if (velocidade != null)
                _rota.MudarVelocidade(velocidade.Value);
            return null;
        }

        public override FimDoPiloto Conferir()
        {
            if (Game.Player.WantedLevel <= 0)
                return new FimDoPiloto(Texto.De("Despistei a polícia."));
            if (!_deveFugir())
                return new FimDoPiloto(Texto.De("Parei de fugir."), PrioridadeDaFala.Informativa);

            int agora = Game.GameTime;
            if (_fase == Fase.Escondido || _re.DandoRe(agora))
                return null;
            if (!_saindoDeRe && _empacado.Empacou(Veiculo.Position, agora))
            {
                Vector3 antes = Veiculo.Position;
                if (!_re.Tentar(Jogador, Veiculo, _rua ?? antes + Veiculo.ForwardVector, agora, "Fuga"))
                {
                    FicouPreso = true;
                    return SaidaDeRe.Desistir();
                }

                _saindoDeRe = true;
                _empacado.Reiniciar(antes, _re.Ate);
                return null;
            }

            if (_fase == Fase.IndoProEsconderijo)
                return ConferirIdaProEsconderijo();

            List<Vector3> policiais = ContagemDaPolicia.Lugares(Jogador);
            if (_saindoDeRe || PrecisaDeOutraRua(policiais, agora))
            {
                _saindoDeRe = false;
                TrocarDeRua(policiais);
            }
            else if (_rua != null)
                _rota.Conferir();
            return null;
        }

        public override bool TarefaAindaEhMinha() =>
            _saindoDeRe || _fase == Fase.Escondido || RotaDeCarro.TarefaAtiva(Jogador);

        private FimDoPiloto ConferirIdaProEsconderijo()
        {
            if (_saindoDeRe)
            {
                // Depois da ré, a tarefa de ir pro esconderijo tem que ser dada de novo.
                _saindoDeRe = false;
                _rota.IrPara(_esconderijo.Value, SemSerVistoMs);
                return null;
            }

            if (Geometria.Distancia2D(Veiculo.Position, _esconderijo.Value) > RaioDoEsconderijoM)
            {
                _rota.Conferir();
                return null;
            }

            _fase = Fase.Escondido;
            Jogador.Task.ClearAll();
            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, Jogador, Veiculo, FrearAteParar, TempoParadoNoEsconderijoMs);
            Log.Info("Fuga: parado no esconderijo, esperando as estrelas sumirem.");
            Fala.Pedir(Texto.De("Escondido. Esperando as estrelas sumirem."));
            return null;
        }

        private void ProcurarEsconderijo()
        {
            List<Vector3> policiais = ContagemDaPolicia.Lugares(Jogador);
            _esconderijo = RotaDeFuga.EscolherEsconderijo(Veiculo, policiais, Game.Player.WantedCenterPosition);
            if (_esconderijo == null)
            {
                Log.Info("Fuga: a polícia perdeu de vista, mas nenhuma rua quieta achada. Continuo me afastando.");
                Fala.Pedir(Texto.De("A polícia perdeu você de vista. Continuo me afastando."));
                return;
            }

            _fase = Fase.IndoProEsconderijo;
            _rota.IrPara(_esconderijo.Value, SemSerVistoMs);
            Log.Info("Fuga: a polícia perdeu de vista, indo pro esconderijo a " + AteLa(_esconderijo.Value) + ".");
            Fala.Pedir(Texto.De("A polícia perdeu você de vista. Indo pra um canto quieto, {0}.", AteLa(_esconderijo.Value)));
        }

        private void VoltarAFugir()
        {
            _fase = Fase.Fugindo;
            _esconderijo = null;
            _empacado.Reiniciar(Veiculo.Position, Game.GameTime);
            TrocarDeRua(ContagemDaPolicia.Lugares(Jogador));
            Log.Info("Fuga: a polícia achou de novo, fugindo.");
            Fala.Pedir(Texto.De("A polícia achou você. Fugindo de novo."), PrioridadeDaFala.Critica);
        }

        protected override void AplicarVelocidade() => _rota.MudarVelocidade(VelocidadeMs);

        private bool PrecisaDeOutraRua(List<Vector3> policiais, int agora)
        {
            if (_rua != null && Geometria.Distancia2D(Veiculo.Position, _rua.Value) <= PertoDaRuaM)
                return true;
            return agora - _escolheuEm >= EntreTrocasMs
                && (_rua == null || RotaDeFuga.PolicialNaFrente(Veiculo, policiais, PolicialFechandoM));
        }

        private void TrocarDeRua(List<Vector3> policiais)
        {
            _escolheuEm = Game.GameTime;
            _rua = RotaDeFuga.Escolher(Veiculo, policiais, Game.Player.WantedCenterPosition);
            Log.Info("Fuga: " + policiais.Count + " policiais por perto, "
                + (_rua == null ? "nenhuma rua achada, andando sem rumo." : "indo pra " + AteLa(_rua.Value) + "."));

            // A do momento: começar no máximo daria um arranco pra dentro da próxima esquina.
            float velocidade = Math.Max(Veiculo.Speed, SemSerVistoMs);
            if (_rua != null)
                _rota.IrPara(_rua.Value, velocidade);
            else
                _rota.Passear(velocidade);
        }

        private static bool PoliciaPerdeuDeVista() =>
            Function.Call<bool>(Hash.ARE_PLAYER_STARS_GREYED_OUT, Game.Player);
    }
}

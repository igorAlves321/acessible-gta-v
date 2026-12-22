using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Foge da polícia de carro: corre no limite do carro pra uma rua longe dos policiais, e
    /// troca de rua quando chega ou quando um deles fecha a frente. Depois que a polícia
    /// perde o jogador de vista, continua se afastando com mais calma até as estrelas sumirem.
    /// </summary>
    internal sealed class PilotoDeFuga : JeitoDeVeiculo
    {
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
        private readonly SaidaDeRe _re = new SaidaDeRe(PresoMs, RaioDePreso);
        private bool _saindoDeRe;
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

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        /// <summary>O mapa não manda: o destino do jogador espera a fuga acabar.</summary>
        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool Serve(Vehicle veiculo) => veiculo != null && Veiculos.EhDeRua(veiculo) && _deveFugir();

        public override void Partir(Vector3? destino)
        {
            ComecarNoLimite(RitmoDoPiloto.LimiteDoCarroKmh(Veiculo));
            _rota.Preparar(Jogador, Veiculo);
            RotaDeCarro.PrepararJogador(Jogador);
            _ritmo.Reiniciar();
            _re.Reiniciar(Veiculo.Position, Game.GameTime);
            _saindoDeRe = false;
            TrocarDeRua(ContagemDaPolicia.Lugares(Jogador));
            Fala.Pedir(Texto.De("Fugindo da polícia, {0}.", MenuDoJogador.Procurado()), PrioridadeDaFala.Importante);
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
            if (_saindoDeRe)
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
            if (_re.EmAndamento(agora))
                return null;
            if (!_saindoDeRe && _re.Tentar(Jogador, Veiculo, agora))
            {
                _saindoDeRe = true;
                Fala.Pedir(Texto.De("Preso. Dando ré."));
                return null;
            }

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

        public override bool TarefaAindaEhMinha() => _saindoDeRe || RotaDeCarro.TarefaAtiva(Jogador);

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

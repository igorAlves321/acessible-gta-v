using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Com o jogador nadando, o mordomo chega de bote, para do lado dele e leva ele
    /// até a água mais perto do waypoint ou, sem waypoint, da margem mais perto.
    /// Na chegada, o mordomo desce e o leme fica com o jogador.
    /// </summary>
    internal sealed class ResgateDeBarco : ResgateDoMordomo
    {
        // Onde o bote aparece: água funda, no mesmo nível da do jogador, a 60 a 180 metros.
        private const float PassoDaBusca = 20f;
        private const float RaioDaBusca = 180f;
        private const float DistanciaMinimaDaPartida = 60f;
        private const int PontosPorAnel = 12;
        private const float ProfundidadeMinima = 2f;
        private const float DiferencaDeNivel = 2f;

        private const float VelocidadeNoCaminhoMs = 12f;
        private const float VelocidadePertoMs = 5f;
        private const float VelocidadeDaViagemMs = 15f;
        private const float DistanciaPraIrDevagar = 40f;
        private const float RaioDaTarefa = 6f;
        private const float JogadorMudouDeLugar = 15f;

        private const float RaioDeChegadaAoJogador = 10f;
        private const float RaioDeChegadaAoDestino = 25f;
        private const float VelocidadeDeChegadaMs = 2f;

        private const int TempoParadoMs = 10000;
        private const int MaximoDeTentativas = 3;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoMs);
        private readonly Tentativas _tentativas = new Tentativas(MaximoDeTentativas);
        private Vector3 _alvo;
        private float _velocidadeMs;
        private float _raioDeChegada;

        public ResgateDeBarco(VeiculoDoMordomo guardado, Func<Vector3?> waypoint) : base(guardado, waypoint)
        {
        }

        protected override string ComoVem => Texto.De("de barco");

        protected override Model Modelo => VehicleHash.Dinghy;

        protected override float DistanciaPraEmbarcar => 8f;

        protected override string MotivoPraNaoVir(Ped jogador)
        {
            if (jogador.IsInVehicle())
                return Texto.De("Você já está num veículo. Desça primeiro.");
            return jogador.IsInWater ? null : Texto.De("O barco é pra quando você está na água.");
        }

        protected override bool TentarPartida(Vector3 jogador, out Vector3 lugar, out float rumo)
        {
            float nivel = NivelDaAgua(jogador);
            var centro = new Vector3(jogador.X, jogador.Y, nivel);
            foreach (Vector3 ponto in Geometria.PontosEmVolta(centro, PassoDaBusca, RaioDaBusca, PontosPorAnel))
            {
                if (Geometria.Distancia2D(ponto, jogador) >= DistanciaMinimaDaPartida && CabeOBote(ponto, nivel))
                {
                    lugar = ponto;
                    rumo = Geometria.HeadingDe(jogador - ponto);
                    return true;
                }
            }

            lugar = Vector3.Zero;
            rumo = 0f;
            return false;
        }

        protected override void IrBuscar(Vector3 jogador)
        {
            _tentativas.Reiniciar(Veiculo.Position);
            _raioDeChegada = RaioDeChegadaAoJogador;
            Navegar(jogador, VelocidadeNoCaminhoMs);
        }

        protected override AndamentoDoResgate ConferirBusca(Vector3 jogador)
        {
            if (Geometria.Distancia2D(jogador, _alvo) > JogadorMudouDeLugar)
                Navegar(jogador, _velocidadeMs);

            if (_velocidadeMs > VelocidadePertoMs
                && Geometria.Distancia2D(jogador, Veiculo.Position) <= DistanciaPraIrDevagar)
                Navegar(jogador, VelocidadePertoMs);

            AndamentoDoResgate andamento = Andamento();
            if (andamento == AndamentoDoResgate.Chegou)
                Ancorar();
            return andamento;
        }

        protected override void Levar(Vector3 destino)
        {
            SoltarAncora();
            _tentativas.Reiniciar(Veiculo.Position);
            _raioDeChegada = RaioDeChegadaAoDestino;
            float nivel = NivelDaAgua(Veiculo.Position);
            Navegar(AguaPertoDoDestino.EstimarDeLonge(destino, nivel, out Vector3 ponto) ? ponto : destino,
                VelocidadeDaViagemMs);
        }

        protected override AndamentoDoResgate ConferirViagem() => Andamento();

        /// <summary>Sem waypoint, a rua mais perto: é onde a margem tem chão firme.</summary>
        protected override bool TentarDestinoSemWaypoint(out Vector3 destino) =>
            Terreno.TentarRua(Veiculo.Position, false, out destino, out _);

        protected override string AvisoDeChegada(Vector3 destino)
        {
            return Texto.De("Chegamos à água mais perto do destino. Ele fica a {0}.", TextoDePosicao.NoChaoAte(destino));
        }

        protected override void AoDescer() => PassarOVolante(Jogador, Veiculo);

        /// <summary>Em qualquer fim, até sem embarque, o bote fica solto pra quem pegar o leme.</summary>
        protected override void AoLargar()
        {
            base.AoLargar();
            if (Veiculo != null && Veiculo.Exists())
                SoltarAncora();
        }

        private void Navegar(Vector3 alvo, float velocidadeMs)
        {
            _alvo = alvo;
            _velocidadeMs = velocidadeMs;
            _parado.Reiniciar();
            Mordomo.Pessoa.Task.StartBoatMission(Veiculo, alvo, VehicleMissionType.GoTo, velocidadeMs,
                VehicleDrivingFlags.DrivingModeAvoidVehicles, RaioDaTarefa, BoatMissionFlags.DefaultSettings);
        }

        private AndamentoDoResgate Andamento()
        {
            if (Geometria.Distancia2D(Veiculo.Position, _alvo) <= _raioDeChegada && Veiculo.Speed < VelocidadeDeChegadaMs)
                return AndamentoDoResgate.Chegou;
            if (!_parado.Travou(Veiculo.Speed, Game.GameTime))
                return AndamentoDoResgate.Indo;
            if (!_tentativas.PodeTentar(Veiculo.Position))
                return AndamentoDoResgate.Desistiu;

            Navegar(_alvo, _velocidadeMs);
            return AndamentoDoResgate.Indo;
        }

        /// <summary>
        /// Parado, o bote não vai embora com a correnteza enquanto o jogador sobe. O jogo
        /// só ancora onde permite: onde não deixa, o bote fica solto e o embarque segue.
        /// </summary>
        private void Ancorar()
        {
            if (Function.Call<bool>(Hash.CAN_ANCHOR_BOAT_HERE, Veiculo))
                Function.Call(Hash.SET_BOAT_ANCHOR, Veiculo, true);
            else
                Log.Info("Resgate de barco: o jogo não deixa ancorar aqui. O bote fica solto.");
        }

        private void SoltarAncora() => Function.Call(Hash.SET_BOAT_ANCHOR, Veiculo, false);

        private static bool CabeOBote(Vector3 ponto, float nivel)
        {
            return Agua.TentarSuperficie(ponto + new Vector3(0f, 0f, DiferencaDeNivel), out float superficie)
                && Math.Abs(superficie - nivel) <= DiferencaDeNivel
                && Relevo.TentarChao(ponto, out float fundo)
                && fundo <= nivel - ProfundidadeMinima;
        }

        private static float NivelDaAgua(Vector3 ponto)
        {
            return Agua.TentarSuperficie(ponto + new Vector3(0f, 0f, DiferencaDeNivel), out float superficie)
                ? superficie
                : ponto.Z;
        }
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>O mordomo chega de carro na rua mais perto do jogador e leva ele, de passageiro.</summary>
    internal sealed class ResgateDeCarro : ResgateDoMordomo
    {
        private const float DistanciaMaximaDaRua = 80f;
        private const float JogadorMudouDeLugar = 25f;

        private const float VelocidadeNoCaminho = 13f; // m/s, uns 47 km/h
        private const float VelocidadePerto = 6f;
        private const float DistanciaPraIrDevagar = 40f;

        private const float DistanciaDeParada = 5f;
        private const float RaioDeChegada = 12f;
        private const int ParadoAteRefazerMs = 8000;
        private const float DistanciaDeParadaNoDestino = 20f;
        private const float RaioDeChegadaNoDestino = 30f;
        private const int ParadoAteRefazerNoDestinoMs = 20000;
        private const int MaximoDeTentativas = 3;

        // Na busca não espera sinal: o jogador está esperando na rua.
        private readonly RotaDeCarro _busca = new RotaDeCarro(DistanciaDeParada, RaioDeChegada,
            ParadoAteRefazerMs, VehicleDrivingFlags.DrivingModeStopForVehiclesIgnoreLights);

        private readonly RotaDeCarro _viagem = new RotaDeCarro(DistanciaDeParadaNoDestino, RaioDeChegadaNoDestino,
            ParadoAteRefazerNoDestinoMs, VehicleDrivingFlags.DrivingModeStopForVehicles);

        private readonly Tentativas _tentativas = new Tentativas(MaximoDeTentativas);
        private Vector3 _jogadorEstava;
        private bool _devagar;

        public ResgateDeCarro(VeiculoDoMordomo guardado, Func<Vector3?> waypoint) : base(guardado, waypoint)
        {
        }

        protected override string ComoVem => Texto.De("de carro");

        protected override Model Modelo => VehicleHash.Schafter2;

        protected override float DistanciaPraEmbarcar => 6f;

        protected override string MotivoPraNaoVir(Ped jogador)
        {
            if (jogador.IsInVehicle())
                return Texto.De("Você já está num veículo. Desça primeiro.");
            if (jogador.IsInWater)
                return Texto.De("Saia da água pro mordomo buscar você de carro.");
            if (Corpo.EmInterior(jogador))
                return Texto.De("Vá pra rua pro mordomo buscar você.");

            return RuaPerto(jogador.Position, out _) ? null : Texto.De("Não tem rua perto de você. Vá pra perto de uma.");
        }

        protected override bool TentarPartida(Vector3 jogador, out Vector3 lugar, out float rumo) =>
            PontoDePartida.Tentar(jogador, out lugar, out rumo);

        protected override void IrBuscar(Vector3 jogador)
        {
            _devagar = false;
            _tentativas.Reiniciar(Veiculo.Position);
            _busca.Preparar(Mordomo.Pessoa, Veiculo);
            IrPraRuaDo(jogador);
        }

        protected override AndamentoDoResgate ConferirBusca(Vector3 jogador)
        {
            if (Geometria.Distancia2D(jogador, _jogadorEstava) > JogadorMudouDeLugar)
                IrPraRuaDo(jogador);

            if (!_devagar && Geometria.Distancia2D(jogador, Veiculo.Position) <= DistanciaPraIrDevagar)
            {
                _devagar = true;
                _busca.MudarVelocidade(VelocidadePerto);
            }

            return Andamento(_busca.Conferir());
        }

        protected override void Levar(Vector3 destino)
        {
            _tentativas.Reiniciar(Veiculo.Position);
            _viagem.Preparar(Mordomo.Pessoa, Veiculo);
            _viagem.IrPara(destino, Configuracao.Atual.Segurancas.VelocidadeDoMordomoMs);
        }

        protected override AndamentoDoResgate ConferirViagem() => Andamento(_viagem.Conferir());

        /// <summary>Parado no meio do caminho, o jogador pode assumir o carro.</summary>
        protected override void AoDescer() => PassarOVolante(Jogador, Veiculo);

        private AndamentoDoResgate Andamento(AndamentoDaRota rota)
        {
            if (rota == AndamentoDaRota.Chegou)
                return AndamentoDoResgate.Chegou;
            if (rota == AndamentoDaRota.Refeita && !_tentativas.PodeTentar(Veiculo.Position))
                return AndamentoDoResgate.Desistiu;
            return AndamentoDoResgate.Indo;
        }

        /// <summary>Se o jogador saiu de perto da rua, o mordomo continua indo pra última que serviu.</summary>
        private void IrPraRuaDo(Vector3 jogador)
        {
            _jogadorEstava = jogador;
            if (RuaPerto(jogador, out Vector3 rua))
                _busca.IrPara(rua, _devagar ? VelocidadePerto : VelocidadeNoCaminho);
        }

        private static bool RuaPerto(Vector3 ponto, out Vector3 rua)
        {
            return Terreno.TentarRua(ponto, true, out rua, out _)
                && Geometria.Distancia2D(ponto, rua) <= DistanciaMaximaDaRua;
        }
    }
}

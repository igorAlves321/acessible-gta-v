using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O mordomo chega de helicóptero, pousa num lugar livre perto do jogador e voa
    /// com ele até o waypoint. No ar ele nunca desce do helicóptero: pra parar, pousa antes.
    /// </summary>
    internal sealed class ResgateDeHelicoptero : ResgateDoMordomo
    {
        /// <summary>Longe o bastante pro jogador ouvir o helicóptero chegando.</summary>
        private const float DistanciaDaPartida = 500f;

        private const float LarguraDaRota = 100f;
        private const int FolgaDaPartida = 60;

        /// <summary>O jogador andou mais que isso: o helicóptero muda de rumo, se ainda não começou a pousar.</summary>
        private const float JogadorMudouDeLugar = 40f;

        private readonly VooDoMordomo _voo = new VooDoMordomo();
        private Vector3 _jogadorEstava;
        private bool _pousandoPraParar;

        public ResgateDeHelicoptero(VeiculoDoMordomo guardado, Func<Vector3?> waypoint) : base(guardado, waypoint)
        {
        }

        protected override string ComoVem => Texto.De("de helicóptero");

        protected override Model Modelo => VehicleHash.Maverick;

        // As hélices são largas: o jogador para mais longe e o jogo leva ele até a porta.
        protected override float DistanciaPraEmbarcar => 12f;

        public override void Parar()
        {
            if (!EmAndamento || Veiculo == null || !Veiculo.Exists() || !Veiculo.IsInAir)
            {
                base.Parar();
                return;
            }

            if (!JogadorABordo)
            {
                DesistirEVoltar(Texto.De("O mordomo parou o serviço e voltou pra perto de você."));
                return;
            }

            _pousandoPraParar = true;
            _voo.PousarPerto(Veiculo.Position);
            Fala.Pedir(Texto.De("O mordomo vai pousar aqui perto."));
        }

        protected override string MotivoPraNaoVir(Ped jogador)
        {
            if (jogador.IsInVehicle())
                return Texto.De("Você já está num veículo. Desça primeiro.");
            if (jogador.IsInWater)
                return Texto.De("Saia da água pro helicóptero pousar perto de você.");
            return Corpo.EmInterior(jogador) ? Texto.De("Saia pra um lugar aberto pro helicóptero pousar.") : null;
        }

        /// <summary>Atrás do jogador, já na altura de voo, virado pra ele.</summary>
        protected override bool TentarPartida(Vector3 jogador, out Vector3 lugar, out float rumo)
        {
            Vector3 atras = -Geometria.DirecaoNoChao(Jogador.ForwardVector);
            lugar = jogador + atras * DistanciaDaPartida;
            lugar.Z = (float)Math.Ceiling(Relevo.MaisAltoNaRota(lugar, jogador, LarguraDaRota)) + FolgaDaPartida;
            rumo = Geometria.HeadingDe(jogador - lugar);
            return true;
        }

        protected override void IrBuscar(Vector3 jogador)
        {
            _pousandoPraParar = false;

            // Criado no ar, ele cairia enquanto as hélices ganham velocidade.
            Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, Veiculo);
            _voo.Preparar(Mordomo.Pessoa, Veiculo);
            _jogadorEstava = jogador;
            _voo.IrPara(jogador, jogador);
        }

        protected override AndamentoDoResgate ConferirBusca(Vector3 jogador)
        {
            if (_voo.Fase == FaseDoVoo.Voando && Geometria.Distancia2D(jogador, _jogadorEstava) > JogadorMudouDeLugar)
            {
                _jogadorEstava = jogador;
                _voo.IrPara(jogador, jogador);
            }

            return Andamento(_voo.Conferir());
        }

        protected override void AoDesistirDaBusca()
        {
            DesistirEVoltar(Texto.De("Não achei onde pousar perto de você. O mordomo voltou. Vá pra um lugar aberto e peça de novo."));
        }

        protected override void Levar(Vector3 destino) => _voo.IrPara(destino);

        protected override AndamentoDoResgate ConferirViagem() => Andamento(_voo.Conferir());

        protected override string AvisoDeChegada(Vector3 destino)
        {
            return Texto.De("Pousamos. Waypoint a {0}.", TextoDeDistancia.MetrosOuQuilometros(
                Geometria.Distancia2D(Veiculo.Position, destino)));
        }

        /// <summary>Sem lugar no destino, fica parado no ar esperando outro waypoint.</summary>
        protected override void AoDesistirDaViagem()
        {
            Fala.Pedir(Texto.De("Não achei onde pousar perto do waypoint. Parado no ar. Marque outro waypoint."),
                PrioridadeDaFala.Critica);
            EsperarOutroWaypoint();
        }

        protected override bool ContinuarEtapaPropria()
        {
            if (!_pousandoPraParar)
                return false;

            FaseDoVoo fase = _voo.Conferir();
            if (fase == FaseDoVoo.Pousou)
            {
                _pousandoPraParar = false;
                Terminar(Texto.De("O mordomo pousou e parou o serviço."));
            }
            else if (fase == FaseDoVoo.SemPouso)
            {
                _pousandoPraParar = false;
                Fala.Pedir(Texto.De("Não achei onde pousar aqui. Parado no ar. Marque um waypoint pra pousar lá."),
                    PrioridadeDaFala.Critica);
                EsperarOutroWaypoint();
            }

            return true;
        }

        private static AndamentoDoResgate Andamento(FaseDoVoo fase)
        {
            if (fase == FaseDoVoo.Pousou)
                return AndamentoDoResgate.Chegou;
            return fase == FaseDoVoo.SemPouso ? AndamentoDoResgate.Desistiu : AndamentoDoResgate.Indo;
        }
    }
}

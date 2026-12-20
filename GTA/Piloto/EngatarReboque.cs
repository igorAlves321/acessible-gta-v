using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Leva o caminhão até a frente do reboque parado mais perto, virado pro mesmo
    /// lado que ele, e engata. O piloto do jogo não dá ré até um ponto, então o
    /// caminhão chega por trás do reboque, passa por ele e para logo à frente.
    /// Só pelo menu Piloto: a tecla do piloto nunca escolhe este jeito.
    /// </summary>
    internal sealed class EngatarReboque : JeitoDeVeiculo
    {
        private enum Fase
        {
            /// <summary>Contornando até atrás do reboque, pra depois chegar virado pro lado certo.</summary>
            IndoPraTras,

            IndoPraFrente,

            /// <summary>Pediu pro jogo engatar; confere na próxima vez.</summary>
            Engatando,
        }

        // Perto assim do ponto e quase parado, chegou.
        private const float DistanciaDeParada = 2f;
        private const float RaioDeChegada = 4f;
        private const int ParadoAteRefazerMs = 4000;
        private const int TentativasDeChegar = 3;

        /// <summary>Metros atrás da traseira do reboque por onde o caminhão passa antes.</summary>
        private const float AtrasDoReboque = 12f;

        /// <summary>Metros entre os dois engates quando o caminhão para à frente do reboque.</summary>
        private const float FolgaEntreEngates = 1f;

        /// <summary>Distância máxima entre os engates, em metros, pra pedir o engate ao jogo.</summary>
        private const float RaioDoEngate = 6f;

        /// <summary>Cosseno de uns 30 graus: mais torto que isso, engatar giraria o reboque.</summary>
        private const float AlinhamentoMinimo = 0.85f;

        /// <summary>Metros que o engate do caminhão pode ficar atrás do engate do reboque, já passando dele.</summary>
        private const float RecuoAceito = 0.5f;

        /// <summary>Metros de lado entre os dois engates: mais que isso, o caminhão está ao lado do reboque.</summary>
        private const float DesvioLateralMaximo = 1.5f;

        private const int TentativasDeEngatar = 2;

        private readonly RotaDeCarro _rota = new RotaDeCarro(
            DistanciaDeParada, RaioDeChegada, ParadoAteRefazerMs, EstilosDoPiloto.Manobrando);
        private readonly Tentativas _tentativas = new Tentativas(TentativasDeChegar);
        private Vehicle _reboque;

        /// <summary>Achado ao conferir se dá pra ligar; só vira o reboque de verdade ao partir.</summary>
        private Vehicle _reboqueAchado;
        private Fase _fase;
        private int _engatesPedidos;

        public EngatarReboque() : base(minimaKmh: 10, inicialKmh: 15, maximaKmh: 30)
        {
        }

        protected override string AvisoDeQuebra => Texto.De("O caminhão quebrou.");

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool Serve(Vehicle veiculo) => false;

        public override string RecusaParaLigar()
        {
            Vector3? engate = BuscaDeReboque.EngateDoCaminhao(Veiculo);
            if (engate == null)
                return Texto.De("Este veículo não puxa reboque.");
            if (BuscaDeReboque.TemReboque(Veiculo))
                return Texto.De("Já tem um reboque engatado.");

            _reboqueAchado = BuscaDeReboque.MaisPerto(Veiculo, engate.Value);
            return _reboqueAchado == null ? Texto.De("Não achei reboque parado por perto.") : null;
        }

        public override void Partir(Vector3? destino)
        {
            _reboque = _reboqueAchado;
            _rota.Preparar(Jogador, Veiculo);
            _engatesPedidos = 0;
            Vector3 engateDoReboque = BuscaDeReboque.EngateDoReboque(_reboque);
            Log.Info("Engatar: reboque " + Veiculos.Nome(_reboque) + ", " + Medidas() + ".");

            if (ProntoPraEngatar())
            {
                Fala.Pedir(Texto.De("Engatando {0}.", Veiculos.Nome(_reboque)));
                PedirEngate();
                return;
            }

            Fala.Pedir(Texto.De("Indo até {0}, {1}.", Veiculos.Nome(_reboque), TextoDePosicao.NoChaoAte(engateDoReboque)));
            if (JaEstaAtras())
                IrPraFrente();
            else
                Ir(Fase.IndoPraTras, AtrasDoReboquePonto());
        }

        /// <summary>O destino é o reboque, não o mapa.</summary>
        public override void IrPara(Vector3 destino)
        {
        }

        public override FimDoPiloto Conferir()
        {
            if (!_reboque.Exists())
                return new FimDoPiloto(Texto.De("O reboque sumiu. Você está no controle."));

            if (_fase == Fase.Engatando)
                return ConferirEngate();

            switch (_rota.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return Chegou();
                case AndamentoDaRota.Refeita:
                    return _tentativas.PodeTentar(Veiculo.Position) ? null : NaoChegou();
                default:
                    return null;
            }
        }

        private FimDoPiloto Chegou()
        {
            if (_fase == Fase.IndoPraTras)
            {
                IrPraFrente();
                return null;
            }

            Log.Info("Engatar: parei. " + Medidas() + ".");
            if (!ProntoPraEngatar())
                return NaoChegou();

            PedirEngate();
            return null;
        }

        private FimDoPiloto ConferirEngate()
        {
            if (BuscaDeReboque.TemReboque(Veiculo))
                return new FimDoPiloto(Texto.De("Reboque engatado. Você está no controle."));
            if (_engatesPedidos < TentativasDeEngatar && ProntoPraEngatar())
            {
                PedirEngate();
                return null;
            }

            Log.Info("Engatar: o jogo não engatou. Engates a " + DistanciaEntreEngates().ToString("F1") + " m.");
            return NaoChegou();
        }

        private FimDoPiloto NaoChegou()
        {
            return new FimDoPiloto(Texto.De("Não consegui engatar. O engate do reboque está a {0}. Você está no controle.",
                TextoDePosicao.NoChaoAte(BuscaDeReboque.EngateDoReboque(_reboque))));
        }

        private void PedirEngate()
        {
            _fase = Fase.Engatando;
            _engatesPedidos++;
            BuscaDeReboque.Engatar(Veiculo, _reboque, RaioDoEngate);
        }

        private void IrPraFrente()
        {
            // O engate do caminhão fica atrás do centro dele: o centro para tanto à frente do engate do reboque.
            Vector3 frente = Geometria.DirecaoNoChao(_reboque.ForwardVector);
            Vector3 engateDoCaminhao = BuscaDeReboque.EngateDoCaminhao(Veiculo) ?? Veiculo.Position;
            float centroAteOEngate = Geometria.Distancia2D(Veiculo.Position, engateDoCaminhao);
            Vector3 ponto = BuscaDeReboque.EngateDoReboque(_reboque) + frente * (FolgaEntreEngates + centroAteOEngate);
            Ir(Fase.IndoPraFrente, ponto);
        }

        private void Ir(Fase fase, Vector3 ponto)
        {
            _fase = fase;
            _tentativas.Reiniciar(Veiculo.Position);
            _rota.IrPara(ponto, VelocidadeMs);
            Log.Info("Engatar: " + fase + " até " + ponto + ".");
        }

        private Vector3 AtrasDoReboquePonto()
        {
            var (minimo, _) = _reboque.Model.Dimensions;
            Vector3 frente = Geometria.DirecaoNoChao(_reboque.ForwardVector);
            return _reboque.GetOffsetPosition(new Vector3(0f, minimo.Y, 0f)) - frente * AtrasDoReboque;
        }

        /// <summary>O caminhão está atrás da traseira do reboque: dali, ir pra frente já chega virado certo.</summary>
        private bool JaEstaAtras()
        {
            var (minimo, _) = _reboque.Model.Dimensions;
            Vector3 relativo = _reboque.GetPositionOffset(Veiculo.Position);
            return relativo.Y < minimo.Y;
        }

        private bool ProntoPraEngatar() =>
            DistanciaEntreEngates() <= RaioDoEngate && Alinhamento() >= AlinhamentoMinimo && EngateAFrente();

        /// <summary>O engate do caminhão está na frente do engate do reboque, na linha dele, e não ao lado.</summary>
        private bool EngateAFrente()
        {
            Vector3 engateDoCaminhao = BuscaDeReboque.EngateDoCaminhao(Veiculo) ?? Veiculo.Position;
            Vector3 relativo = _reboque.GetPositionOffset(engateDoCaminhao)
                - _reboque.GetPositionOffset(BuscaDeReboque.EngateDoReboque(_reboque));
            return relativo.Y >= -RecuoAceito && Math.Abs(relativo.X) <= DesvioLateralMaximo;
        }

        /// <summary>Pro log: o que decide se dá pra engatar.</summary>
        private string Medidas() => "engates a " + DistanciaEntreEngates().ToString("F1") + " m, alinhamento "
            + Alinhamento().ToString("F2") + ", engate à frente e centrado: " + EngateAFrente();

        private float DistanciaEntreEngates()
        {
            Vector3 engate = BuscaDeReboque.EngateDoCaminhao(Veiculo) ?? Veiculo.Position;
            return engate.DistanceTo(BuscaDeReboque.EngateDoReboque(_reboque));
        }

        /// <summary>1 = caminhão e reboque virados pro mesmo lado, -1 = de frente um pro outro.</summary>
        private float Alinhamento() => Vector3.Dot(
            Geometria.DirecaoNoChao(Veiculo.ForwardVector), Geometria.DirecaoNoChao(_reboque.ForwardVector));

        public override bool TarefaAindaEhMinha() =>
            TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE");

        protected override void AplicarVelocidade()
        {
            if (_fase != Fase.Engatando)
                _rota.MudarVelocidade(VelocidadeMs);
        }
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Avião já voando: vai até o destino acima de todo o relevo e fica circulando.
    /// Não decola nem pousa: isso depende de pista, e um erro ali mata o jogador.
    /// </summary>
    internal sealed class PilotoDeAviao : JeitoDeVoar
    {
        // Avião faz curva larga: o relevo conta bem além da linha reta.
        private const float LarguraDaRota = 300f;
        private const float RaioDaManobra = 1000f;

        /// <summary>Abaixo disso do chão, ele ainda está decolando ou pousando.</summary>
        private const float AlturaMinimaPraLigar = 40f;

        private const float DistanciaPraCircular = 500f;
        private const float RaioDoCirculo = 400f;
        private const float SaiuDoCirculo = 2500f;
        private const float RaioDaTarefa = 100f;
        private const float SemDirecaoFinal = -1f;

        private Vector3 _destino;
        private bool _circulando;
        private bool _avisouChegada;

        public PilotoDeAviao() : base(minimaKmh: 150, inicialKmh: 220, maximaKmh: 400,
            folgaMinima: 80, folgaInicial: 150, folgaMaxima: 600)
        {
        }

        protected override string AvisoDeQuebra => Texto.De("O avião quebrou.");

        protected override bool PodeMudarAltitude => true;

        public override bool Serve(Vehicle veiculo) => veiculo != null && veiculo.Type == VehicleType.Plane;

        public override string RecusaParaLigar()
        {
            if (!EstaNoAr || Veiculo.HeightAboveGround < AlturaMinimaPraLigar)
                return Texto.De("O piloto não decola nem pousa avião. Suba a mais de {0} do chão e ligue de novo.",
                    TextoDeDistancia.Metros(AlturaMinimaPraLigar));

            return Veiculo.IsEngineRunning ? null : Texto.De("O motor está parado. O piloto não consegue voar assim.");
        }

        public override void Partir(Vector3? destino)
        {
            if (destino == null)
            {
                _destino = Veiculo.Position;
                _avisouChegada = true;
                CalcularAltitude(_destino);
                Circular();
                Fala.Pedir(Texto.De("Piloto de avião sem waypoint. Circulando aqui a {0}.", TextoDaAltitude()));
                return;
            }

            IrPara(destino.Value);
            Fala.Pedir(Texto.De("Piloto de avião. {0}. Voando a {1}.", AteLa(destino.Value), TextoDaAltitude()));
        }

        public override void IrPara(Vector3 destino)
        {
            _destino = destino;
            _avisouChegada = false;
            CalcularAltitude(destino);
            Voar();
        }

        public override FimDoPiloto Conferir()
        {
            AvisarSeOMotorParou();

            float distancia = Geometria.Distancia2D(Veiculo.Position, _destino);
            if (!_circulando && distancia <= DistanciaPraCircular)
            {
                Circular();
                AvisarChegada();
            }
            else if (_circulando && distancia > SaiuDoCirculo)
            {
                Log.Info("Piloto de avião: saiu do círculo, voltando.");
                Voar();
            }

            return null;
        }

        protected override float MedirRelevo(Vector3 destino)
        {
            Vector3 aqui = Veiculo.Position;
            float nasPontas = Math.Max(Relevo.MaisAltoEmVolta(aqui, RaioDaManobra),
                Relevo.MaisAltoEmVolta(destino, RaioDaManobra));
            return Math.Max(nasPontas, Relevo.MaisAltoNaRota(aqui, destino, LarguraDaRota));
        }

        protected override void AplicarVelocidade() => RefazerMissao();

        protected override void AplicarAltitude() => RefazerMissao();

        private void AvisarChegada()
        {
            if (_avisouChegada)
                return;

            _avisouChegada = true;
            Fala.Pedir(Texto.De("Chegou. Circulando sobre o destino a {0}. O piloto não pousa avião: "
                + "marque outro waypoint, ou aperte a tecla do piloto duas vezes pra assumir.", TextoDaAltitude()), PrioridadeDaFala.Critica);
        }

        private void Voar()
        {
            _circulando = false;
            RefazerMissao();
        }

        private void Circular()
        {
            _circulando = true;
            RefazerMissao();
        }

        private void RefazerMissao()
        {
            Missao = _circulando ? VehicleMissionType.Circle : VehicleMissionType.GoTo;
            Jogador.Task.StartPlaneMission(Veiculo, new Vector3(_destino.X, _destino.Y, AltitudeDeVoo), Missao,
                VelocidadeMs, _circulando ? RaioDoCirculo : RaioDaTarefa, AltitudeDeVoo, FolgaMinima,
                SemDirecaoFinal, false);
        }
    }
}

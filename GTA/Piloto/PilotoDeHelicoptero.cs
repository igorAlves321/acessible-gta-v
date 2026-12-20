using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Helicóptero: sobe reto até passar de tudo na rota, voa até o destino,
    /// procura um chão livre e pousa (o pouso é o PousoDeHelicoptero). Se não
    /// conseguir seguir, fica parado no ar e avisa, em vez de devolver o controle
    /// com o jogador voando.
    /// </summary>
    internal sealed class PilotoDeHelicoptero : JeitoDeVoar
    {
        private enum Fase { Subindo, Voando, Pousando, ParadoNoAr }

        private const float LarguraDaRota = 100f;

        // Subida. O tempo inclui ligar o motor e girar a hélice.
        private const float FaltaPraTerminarASubida = 8f;
        private const int TempoSemSubirMs = 25000;
        private const float SubidaMinima = 3f;

        // Voo.
        private const float ChegouAoDestino = 60f;
        private const float RaioDaTarefaNoVoo = 20f;
        private const int TempoParadoNoVooMs = 8000;
        private const int TentativasNoMesmoLugar = 3;

        // Manobra: subida e parada no ar.
        private const int FolgaDeManobra = 30;
        private const float VelocidadeDeManobraMs = 10f;
        private const float RaioDaManobra = 3f;

        // -1 deixa o jogo escolher.
        private const float SemDirecaoFinal = -1f;
        private const float FreadaPadraoDoJogo = -1f;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoNoVooMs);
        private readonly Tentativas _tentativasDeVoo = new Tentativas(TentativasNoMesmoLugar);
        private readonly VigiaDeAvanco _subida = new VigiaDeAvanco(TempoSemSubirMs, SubidaMinima);
        private readonly PousoDeHelicoptero _pouso = new PousoDeHelicoptero();

        private Fase _fase;
        private bool _temWaypoint;
        private Vector3 _destino;

        public PilotoDeHelicoptero() : base(minimaKmh: 40, inicialKmh: 120, maximaKmh: 250,
            folgaMinima: 40, folgaInicial: 60, folgaMaxima: 300)
        {
        }

        protected override string AvisoDeQuebra => Texto.De("O helicóptero quebrou.");

        protected override bool PodeMudarAltitude => _fase == Fase.Subindo || _fase == Fase.Voando;

        private bool PrecisaSubir => Veiculo.Position.Z < AltitudeDeVoo - FaltaPraTerminarASubida;

        public override bool Serve(Vehicle veiculo) => veiculo != null && veiculo.Type == VehicleType.Helicopter;

        public override string RecusaDoDestino(Vector3? destino)
        {
            // No ar e sem waypoint, pousar aqui mesmo é a ajuda que faz falta.
            return destino == null && !EstaNoAr ? Texto.De("Marque um waypoint pra ir de helicóptero até ele.") : null;
        }

        public override void Partir(Vector3? destino)
        {
            if (destino == null)
            {
                _temWaypoint = false;
                _destino = Veiculo.Position;
                ProcurarPouso();
                Fala.Pedir(Texto.De("Piloto de helicóptero sem waypoint. Procurando onde pousar aqui perto."));
                return;
            }

            IrPara(destino.Value);
            Fala.Pedir(_fase == Fase.Subindo
                ? Texto.De("Piloto de helicóptero. {0}. Subindo até {1}.", AteLa(destino.Value), TextoDaAltitude())
                : Texto.De("Piloto de helicóptero. {0}. Voando a {1}.", AteLa(destino.Value), TextoDaAltitude()));
        }

        public override void IrPara(Vector3 destino)
        {
            _temWaypoint = true;
            _destino = destino;
            _pouso.Esquecer();
            CalcularAltitude(destino);

            if (PrecisaSubir)
                Subir();
            else
                Voar();
        }

        public override FimDoPiloto Conferir()
        {
            AvisarSeOMotorParou();

            switch (_fase)
            {
                case Fase.Subindo: return ConferirSubida();
                case Fase.Voando: ConferirVoo(); break;
                case Fase.Pousando: return ConferirPouso();
            }

            return null;
        }

        protected override float MedirRelevo(Vector3 destino)
        {
            return Relevo.MaisAltoNaRota(Veiculo.Position, destino, LarguraDaRota);
        }

        protected override void AplicarVelocidade()
        {
            if (_fase == Fase.Voando)
                MandarVoar();
        }

        protected override void AplicarAltitude()
        {
            if (PrecisaSubir)
                Subir();
            else
                MandarVoar();
        }

        private void MudarDeFase(Fase fase)
        {
            _fase = fase;
            Log.Info("Piloto de helicóptero: " + fase + ", altitude " + Veiculo.Position.Z.ToString("F0") + " m.");
        }

        // Subida

        private void Subir()
        {
            MudarDeFase(Fase.Subindo);
            Vector3 aqui = Veiculo.Position;
            _subida.Reiniciar(aqui.Z, Game.GameTime);
            MandarIr(aqui, AltitudeDeVoo, VelocidadeDeManobraMs, RaioDaManobra);
        }

        private FimDoPiloto ConferirSubida()
        {
            if (!PrecisaSubir)
            {
                Voar();
                Fala.Pedir(Texto.De("Voando até o destino a {0} quilômetros por hora.", VelocidadeKmh));
                return null;
            }

            if (!_subida.Parou(Veiculo.Position.Z, Game.GameTime))
                return null;

            if (!EstaNoAr)
                return new FimDoPiloto(Texto.De("O helicóptero não consegue subir daqui. Você está no controle."));

            // Seguir baixo demais pra rota podia acabar num morro.
            FicarParadoNoAr(Texto.De("Não consigo subir até a altitude da rota."));
            return null;
        }

        // Voo

        private void Voar()
        {
            MudarDeFase(Fase.Voando);
            _parado.Reiniciar();
            _tentativasDeVoo.Reiniciar(Veiculo.Position);
            MandarVoar();
        }

        private void MandarVoar() => MandarIr(_destino, AltitudeDeVoo, VelocidadeMs, RaioDaTarefaNoVoo);

        private void ConferirVoo()
        {
            if (Geometria.Distancia2D(Veiculo.Position, _destino) <= ChegouAoDestino)
            {
                ProcurarPouso();
                Fala.Pedir(Texto.De("Perto do destino. Procurando onde pousar."));
                return;
            }

            if (!_parado.Travou(Veiculo.Speed, Game.GameTime))
                return;

            if (!_tentativasDeVoo.PodeTentar(Veiculo.Position))
            {
                FicarParadoNoAr(Texto.De("O helicóptero não consegue avançar."));
                return;
            }

            MandarVoar();
            Fala.Pedir(Texto.De("Retomando o voo."));
        }

        // Pouso

        private void ProcurarPouso()
        {
            MudarDeFase(Fase.Pousando);
            _pouso.Comecar(Jogador, Veiculo, _destino);
            Missao = _pouso.Missao;
        }

        private FimDoPiloto ConferirPouso()
        {
            MudancaNoPouso mudanca = _pouso.Conferir();
            Missao = _pouso.Missao;
            switch (mudanca)
            {
                case MudancaNoPouso.AchouLugar:
                    FalarPouso();
                    break;
                case MudancaNoPouso.TentaOutroLugar:
                    Fala.Pedir(Texto.De("O pouso falhou. Tentando outro lugar."));
                    break;
                case MudancaNoPouso.SemLugar:
                    FicarParadoNoAr(Texto.De("Não achei lugar seguro pra pousar."));
                    break;
                case MudancaNoPouso.Desistiu:
                    FicarParadoNoAr(Texto.De("Não consegui pousar."));
                    break;
                case MudancaNoPouso.Pousou:
                    return Pousou();
            }

            return null;
        }

        private void FalarPouso()
        {
            float desvio = Geometria.Distancia2D(_pouso.Lugar, _destino);
            Fala.Pedir(_temWaypoint && desvio > 1f
                ? Texto.De("Pousando a {0} do waypoint.", TextoDeDistancia.Metros(desvio))
                : Texto.De("Pousando."));
        }

        private FimDoPiloto Pousou()
        {
            return new FimDoPiloto(_temWaypoint
                ? Texto.De("Pousou. Waypoint a {0}. Você está no controle.", AteLa(_destino))
                : Texto.De("Pousou. Você está no controle."));
        }

        private void FicarParadoNoAr(string motivo)
        {
            MudarDeFase(Fase.ParadoNoAr);
            int altura = Math.Max((int)Veiculo.Position.Z, _pouso.AlturaDeManobra);
            MandarIr(Veiculo.Position, altura, VelocidadeDeManobraMs, RaioDaManobra);
            Fala.Pedir(motivo + " " + Texto.De("Parado no ar, ainda no piloto. Marque outro waypoint, "
                + "ou aperte a tecla do piloto duas vezes pra assumir."), PrioridadeDaFala.Critica);
        }

        private void MandarIr(Vector3 ponto, int altura, float velocidadeMs, float raio)
        {
            Missao = VehicleMissionType.GoTo;
            Jogador.Task.StartHeliMission(Veiculo, new Vector3(ponto.X, ponto.Y, altura), Missao,
                velocidadeMs, raio, altura, FolgaDeManobra, SemDirecaoFinal, FreadaPadraoDoJogo,
                HeliMissionFlags.StartEngineImmediately);
        }
    }
}

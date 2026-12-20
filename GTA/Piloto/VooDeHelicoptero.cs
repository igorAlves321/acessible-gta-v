using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum FaseDoVoo { Voando, Pousando, Pousou, SemPouso }

    /// <summary>
    /// Uma pessoa pilotando um helicóptero (o mordomo, o táxi): voa alto até perto
    /// do ponto e pousa num chão livre em volta (o pouso é o PousoDeHelicoptero, o
    /// mesmo do piloto automático). Sem lugar, fica parado no ar. Não fala nada:
    /// quem usa decide o que dizer.
    /// </summary>
    internal sealed class VooDeHelicoptero
    {
        // Cruzeiro: acima do mais alto da rota, com folga pros lados.
        private const float LarguraDaRota = 100f;
        private const int FolgaDeCruzeiro = 60;
        private const float VelocidadeDeCruzeiroMs = 35f;
        private const float RaioNoVoo = 20f;
        private const int FolgaMinimaDoChao = 40;
        private const float PertoDoDestino = 80f;
        private const int TempoParadoNoVooMs = 10000;

        // -1 deixa o jogo escolher.
        private const float SemDirecaoFinal = -1f;
        private const float FreadaDoJogo = -1f;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoNoVooMs);
        private readonly PousoDeHelicoptero _pouso = new PousoDeHelicoptero();

        private Ped _piloto;
        private Vehicle _helicoptero;
        private Vector3 _destino;
        private Vector3? _longeDe;

        public FaseDoVoo Fase { get; private set; }

        public void Preparar(Ped piloto, Vehicle helicoptero)
        {
            _piloto = piloto;
            _helicoptero = helicoptero;
        }

        /// <summary>Voa até perto do ponto e pousa ali.</summary>
        /// <param name="longeDe">Quem espera o helicóptero: o pouso fica longe das hélices dele. Null se ninguém.</param>
        public void IrPara(Vector3 destino, Vector3? longeDe = null)
        {
            _destino = destino;
            _longeDe = longeDe;
            MudarDeFase(FaseDoVoo.Voando);
            _parado.Reiniciar();
            MandarVoar();
        }

        /// <summary>Voa até o ponto, na altura de cruzeiro, e não pousa: quem chama não confere a fase depois.</summary>
        public void IrSemPousar(Vector3 ponto)
        {
            _destino = ponto;
            _longeDe = null;
            MandarVoar();
        }

        /// <summary>Procura onde pousar em volta do ponto, sem o voo alto.</summary>
        public void PousarPerto(Vector3 ponto, Vector3? longeDe = null)
        {
            MudarDeFase(FaseDoVoo.Pousando);
            _pouso.Comecar(_piloto, _helicoptero, ponto, longeDe);
        }

        /// <summary>Chame a cada meio segundo.</summary>
        public FaseDoVoo Conferir()
        {
            if (Fase == FaseDoVoo.Voando)
                ConferirVoo();
            else if (Fase == FaseDoVoo.Pousando)
                ConferirPouso();

            return Fase;
        }

        private void MudarDeFase(FaseDoVoo fase)
        {
            Fase = fase;
            Log.Info("Voo de helicóptero: " + fase + ", altitude " + _helicoptero.Position.Z.ToString("F0") + " m.");
        }

        private void MandarVoar()
        {
            int altitude = (int)Math.Ceiling(Relevo.MaisAltoNaRota(_helicoptero.Position, _destino, LarguraDaRota))
                + FolgaDeCruzeiro;
            _piloto.Task.StartHeliMission(_helicoptero, new Vector3(_destino.X, _destino.Y, altitude),
                VehicleMissionType.GoTo, VelocidadeDeCruzeiroMs, RaioNoVoo, altitude, FolgaMinimaDoChao,
                SemDirecaoFinal, FreadaDoJogo, HeliMissionFlags.StartEngineImmediately);
        }

        private void ConferirVoo()
        {
            if (Geometria.Distancia2D(_helicoptero.Position, _destino) <= PertoDoDestino)
                PousarPerto(_destino, _longeDe);
            else if (_parado.Travou(_helicoptero.Speed, Game.GameTime))
                MandarVoar();
        }

        private void ConferirPouso()
        {
            switch (_pouso.Conferir())
            {
                case MudancaNoPouso.Pousou:
                    MudarDeFase(FaseDoVoo.Pousou);
                    break;
                case MudancaNoPouso.SemLugar:
                case MudancaNoPouso.Desistiu:
                    MudarDeFase(FaseDoVoo.SemPouso);
                    _pouso.FicarParado();
                    break;
            }
        }
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum FaseDoVoo { Voando, Procurando, IndoAoPouso, Pousando, Pousou, SemPouso }

    /// <summary>
    /// O mordomo pilotando um helicóptero: voa alto até perto do ponto, procura um
    /// chão livre em volta, fica em cima dele e desce reto. Sem lugar, fica parado
    /// no ar. Não fala nada: quem usa decide o que dizer.
    /// </summary>
    internal sealed class VooDoMordomo
    {
        // Cruzeiro: acima do mais alto da rota, com folga pros lados.
        private const float LarguraDaRota = 100f;
        private const int FolgaDeCruzeiro = 60;
        private const float VelocidadeDeCruzeiroMs = 35f;
        private const float RaioNoVoo = 20f;
        private const int FolgaMinimaDoChao = 40;
        private const float PertoDoDestino = 80f;
        private const int TempoParadoNoVooMs = 10000;

        // Manobra perto do chão: devagar e só um pouco acima do que tem em volta.
        private const float RaioDoRelevoDoPouso = 130f;
        private const int FolgaDeManobra = 30;
        private const float VelocidadeDeManobraMs = 10f;
        private const float RaioDaManobra = 3f;
        private const float EmCimaDoPonto = 8f;
        private const int EsperaPorPosicaoMs = 30000;

        // Descida.
        private const float VelocidadeDeDescidaMs = 8f;
        private const float RaioDoPouso = 1f;
        private const int TempoSemDescerMs = 15000;
        private const float DescidaMinima = 2f;
        private const float VelocidadeDeParado = 0.6f;
        private const int LeiturasParadoNoChao = 2;

        // -1 deixa o jogo escolher.
        private const int AlturaDoJogo = -1;
        private const float SemDirecaoFinal = -1f;
        private const float FreadaDoJogo = -1f;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoNoVooMs);
        private readonly VigiaDeAvanco _descida = new VigiaDeAvanco(TempoSemDescerMs, DescidaMinima);

        private Ped _piloto;
        private Vehicle _helicoptero;
        private Vector3 _destino;
        private Vector3? _longeDe;
        private int _faseDesde;
        private LocalDePouso _busca;
        private Vector3 _pouso;
        private int _alturaDeManobra;
        private int _leiturasNoChao;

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

        /// <summary>Procura onde pousar em volta do ponto, sem o voo alto.</summary>
        public void PousarPerto(Vector3 ponto, Vector3? longeDe = null)
        {
            _destino = ponto;
            _longeDe = longeDe;
            _busca = null;
            _alturaDeManobra = (int)Math.Ceiling(Relevo.MaisAltoEmVolta(ponto, RaioDoRelevoDoPouso)) + FolgaDeManobra;
            MudarDeFase(FaseDoVoo.Procurando);
            Manobrar(ponto);
        }

        /// <summary>Chame a cada meio segundo.</summary>
        public FaseDoVoo Conferir()
        {
            switch (Fase)
            {
                case FaseDoVoo.Voando: ConferirVoo(); break;
                case FaseDoVoo.Procurando: ConferirProcura(); break;
                case FaseDoVoo.IndoAoPouso: ConferirIdaAoPouso(); break;
                case FaseDoVoo.Pousando: ConferirPouso(); break;
            }

            return Fase;
        }

        private void MudarDeFase(FaseDoVoo fase)
        {
            Fase = fase;
            _faseDesde = Game.GameTime;
            Log.Info("Voo do mordomo: " + fase + ", altitude " + _helicoptero.Position.Z.ToString("F0") + " m.");
        }

        private bool PassouNaFase(int milissegundos) => Game.GameTime - _faseDesde > milissegundos;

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

        private void ConferirProcura()
        {
            if (_busca == null)
            {
                // A busca só enxerga o chão com o cenário de lá carregado.
                if (!EmCima(_destino) && !PassouNaFase(EsperaPorPosicaoMs))
                    return;

                _busca = new LocalDePouso(_destino, _longeDe);
            }

            if (_busca.TestarProximo(out Vector3 lugar))
            {
                _pouso = lugar;
                MudarDeFase(FaseDoVoo.IndoAoPouso);
                Manobrar(_pouso);
            }
            else if (_busca.Acabou)
            {
                MudarDeFase(FaseDoVoo.SemPouso);
                Manobrar(_helicoptero.Position);
            }
        }

        private void ConferirIdaAoPouso()
        {
            if (EmCima(_pouso) || PassouNaFase(EsperaPorPosicaoMs))
                Descer();
        }

        /// <summary>Desce reto, pra não atravessar fio e poste na diagonal.</summary>
        private void Descer()
        {
            MudarDeFase(FaseDoVoo.Pousando);
            _leiturasNoChao = 0;
            _descida.Reiniciar(-_helicoptero.Position.Z, Game.GameTime);
            _piloto.Task.StartHeliMission(_helicoptero, _pouso, VehicleMissionType.Land, VelocidadeDeDescidaMs,
                RaioDoPouso, AlturaDoJogo, AlturaDoJogo, SemDirecaoFinal, FreadaDoJogo, HeliMissionFlags.LandOnArrival);
        }

        private void ConferirPouso()
        {
            bool parado = !_helicoptero.IsInAir && _helicoptero.Speed < VelocidadeDeParado;
            _leiturasNoChao = parado ? _leiturasNoChao + 1 : 0;
            if (_leiturasNoChao >= LeiturasParadoNoChao)
            {
                MudarDeFase(FaseDoVoo.Pousou);
                return;
            }

            // Não desce: sobe de volta e tenta o próximo lugar da mesma busca.
            if (!parado && _descida.Parou(-_helicoptero.Position.Z, Game.GameTime))
            {
                MudarDeFase(FaseDoVoo.Procurando);
                Manobrar(_helicoptero.Position);
            }
        }

        private bool EmCima(Vector3 ponto) => Geometria.Distancia2D(_helicoptero.Position, ponto) <= EmCimaDoPonto;

        private void Manobrar(Vector3 ponto)
        {
            _piloto.Task.StartHeliMission(_helicoptero, new Vector3(ponto.X, ponto.Y, _alturaDeManobra),
                VehicleMissionType.GoTo, VelocidadeDeManobraMs, RaioDaManobra, _alturaDeManobra, FolgaDeManobra,
                SemDirecaoFinal, FreadaDoJogo, HeliMissionFlags.StartEngineImmediately);
        }
    }
}

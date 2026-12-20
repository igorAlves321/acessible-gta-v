using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum MudancaNoPouso
    {
        Nenhuma,

        /// <summary>Achou um chão livre e está indo pra cima dele.</summary>
        AchouLugar,

        /// <summary>O pouso falhou e ele voltou pra altura de manobra pra testar o próximo lugar.</summary>
        TentaOutroLugar,

        Pousou,

        /// <summary>Testou todos os lugares em volta e nenhum serve.</summary>
        SemLugar,

        /// <summary>Tentou pousar vezes demais.</summary>
        Desistiu,
    }

    /// <summary>
    /// Pouso de helicóptero perto de um ponto, igual pra quem pilota pelo jogador e
    /// pro mordomo: procura um chão livre em volta, fica em cima dele e desce reto,
    /// pra não atravessar fio e poste na diagonal. Não fala nada: quem usa decide o
    /// que dizer a cada mudança.
    /// </summary>
    internal sealed class PousoDeHelicoptero
    {
        private enum Fase { Procurando, IndoAoLugar, Descendo, Parado }

        // Procura: perto do chão o bastante pro cenário estar carregado.
        private const float RaioDoRelevoDoPouso = 130f;
        private const int FolgaDeManobra = 30;
        private const float VelocidadeDeManobraMs = 10f;
        private const float RaioDaManobra = 3f;
        private const float EmPosicao = 10f;
        private const int EsperaPorPosicaoMs = 30000;

        // Descida.
        private const float PrumoDoPouso = 6f;
        private const float PrumoAceitavel = 12f;
        private const float VelocidadeDeDescidaMs = 8f;
        private const float RaioDoPouso = 1f;
        private const int TempoSemDescerMs = 12000;
        private const float DescidaMinima = 2f;
        private const int TentativasDePouso = 4;
        private const float VelocidadeDeParado = 0.6f;
        private const int LeiturasParadoNoChao = 2;

        // -1 deixa o jogo escolher.
        private const int AlturaPadraoDoJogo = -1;
        private const float SemDirecaoFinal = -1f;
        private const float FreadaPadraoDoJogo = -1f;

        private readonly VigiaDeAvanco _descida = new VigiaDeAvanco(TempoSemDescerMs, DescidaMinima);

        private Ped _piloto;
        private Vehicle _helicoptero;
        private Vector3 _centro;
        private Vector3? _longeDe;
        private LocalDePouso _busca;
        private Fase _fase;
        private int _faseDesde;
        private int _pousosTentados;
        private int _leiturasNoChao;

        /// <summary>O chão escolhido. Vale depois de AchouLugar.</summary>
        public Vector3 Lugar { get; private set; }

        /// <summary>Altura acima do mar em que ele manobra perto do chão. Zero antes de começar.</summary>
        public int AlturaDeManobra { get; private set; }

        /// <summary>A última missão dada ao helicóptero, pra conferir se a tarefa ainda é esta.</summary>
        public VehicleMissionType Missao { get; private set; }

        /// <param name="longeDe">Quem espera o helicóptero: o pouso fica longe das hélices. Null se ninguém.</param>
        public void Comecar(Ped piloto, Vehicle helicoptero, Vector3 centro, Vector3? longeDe = null)
        {
            _piloto = piloto;
            _helicoptero = helicoptero;
            _centro = centro;
            _longeDe = longeDe;
            _busca = null;
            _pousosTentados = 0;
            AlturaDeManobra = (int)Math.Ceiling(Relevo.MaisAltoEmVolta(centro, RaioDoRelevoDoPouso)) + FolgaDeManobra;
            MudarDeFase(Fase.Procurando);
            Manobrar(centro);
        }

        /// <summary>Chame a cada meio segundo, mais ou menos.</summary>
        public MudancaNoPouso Conferir()
        {
            switch (_fase)
            {
                case Fase.Procurando: return ConferirProcura();
                case Fase.IndoAoLugar: return ConferirIda();
                case Fase.Descendo: return ConferirDescida();
                default: return MudancaNoPouso.Nenhuma;
            }
        }

        /// <summary>Esquece a altura de manobra do último pouso: o voo novo é em outro lugar.</summary>
        public void Esquecer() => AlturaDeManobra = 0;

        /// <summary>Fica parado no ar onde está, nunca abaixo da altura de manobra.</summary>
        public void FicarParado()
        {
            MudarDeFase(Fase.Parado);
            int altura = Math.Max((int)_helicoptero.Position.Z, AlturaDeManobra);
            Ir(_helicoptero.Position, altura);
        }

        private void MudarDeFase(Fase fase)
        {
            _fase = fase;
            _faseDesde = Game.GameTime;
            Log.Info("Pouso de helicóptero: " + fase + ", altitude " + _helicoptero.Position.Z.ToString("F0") + " m.");
        }

        private bool PassouNaFase(int milissegundos) => Game.GameTime - _faseDesde > milissegundos;

        private MudancaNoPouso ConferirProcura()
        {
            if (_busca == null)
            {
                if (!EstaSobre(_centro, EmPosicao) && !PassouNaFase(EsperaPorPosicaoMs))
                    return MudancaNoPouso.Nenhuma;

                _busca = new LocalDePouso(_centro, _longeDe);
            }

            if (_busca.TestarProximo(out Vector3 lugar))
            {
                Lugar = lugar;
                MudarDeFase(Fase.IndoAoLugar);
                Manobrar(Lugar);
                return MudancaNoPouso.AchouLugar;
            }

            if (!_busca.Acabou)
                return MudancaNoPouso.Nenhuma;

            MudarDeFase(Fase.Parado);
            return MudancaNoPouso.SemLugar;
        }

        private MudancaNoPouso ConferirIda()
        {
            if (EstaSobre(Lugar, PrumoDoPouso))
                return Descer();
            if (!PassouNaFase(EsperaPorPosicaoMs))
                return MudancaNoPouso.Nenhuma;

            return Geometria.Distancia2D(_helicoptero.Position, Lugar) <= PrumoAceitavel ? Descer() : TentarOutro();
        }

        private MudancaNoPouso Descer()
        {
            MudarDeFase(Fase.Descendo);
            _leiturasNoChao = 0;
            _descida.Reiniciar(-_helicoptero.Position.Z, Game.GameTime);

            // O jogo tem duas missões de pouso. Se uma não desce, a tentativa seguinte usa a outra.
            Missao = _pousosTentados % 2 == 0 ? VehicleMissionType.Land : VehicleMissionType.LandAndWait;
            _piloto.Task.StartHeliMission(_helicoptero, Lugar, Missao, VelocidadeDeDescidaMs, RaioDoPouso,
                AlturaPadraoDoJogo, AlturaPadraoDoJogo, SemDirecaoFinal, FreadaPadraoDoJogo,
                HeliMissionFlags.LandOnArrival);
            return MudancaNoPouso.Nenhuma;
        }

        private MudancaNoPouso ConferirDescida()
        {
            bool parado = !_helicoptero.IsInAir && _helicoptero.Speed < VelocidadeDeParado;
            _leiturasNoChao = parado ? _leiturasNoChao + 1 : 0;
            if (_leiturasNoChao >= LeiturasParadoNoChao)
            {
                MudarDeFase(Fase.Parado);
                return MudancaNoPouso.Pousou;
            }

            return !parado && _descida.Parou(-_helicoptero.Position.Z, Game.GameTime)
                ? TentarOutro()
                : MudancaNoPouso.Nenhuma;
        }

        /// <summary>Volta pra altura de manobra e continua a busca do lugar seguinte.</summary>
        private MudancaNoPouso TentarOutro()
        {
            _pousosTentados++;
            if (_pousosTentados >= TentativasDePouso)
            {
                MudarDeFase(Fase.Parado);
                return MudancaNoPouso.Desistiu;
            }

            MudarDeFase(Fase.Procurando);
            Manobrar(_helicoptero.Position);
            return MudancaNoPouso.TentaOutroLugar;
        }

        private bool EstaSobre(Vector3 ponto, float raio)
        {
            return Geometria.Distancia2D(_helicoptero.Position, ponto) <= raio
                && Math.Abs(_helicoptero.Position.Z - AlturaDeManobra) <= EmPosicao;
        }

        private void Manobrar(Vector3 ponto) => Ir(ponto, AlturaDeManobra);

        private void Ir(Vector3 ponto, int altura)
        {
            Missao = VehicleMissionType.GoTo;
            _piloto.Task.StartHeliMission(_helicoptero, new Vector3(ponto.X, ponto.Y, altura), Missao,
                VelocidadeDeManobraMs, RaioDaManobra, altura, FolgaDeManobra, SemDirecaoFinal, FreadaPadraoDoJogo,
                HeliMissionFlags.StartEngineImmediately);
        }
    }
}

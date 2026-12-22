using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Radar de bipes: olha à esquerda, à frente, à direita e atrás e bipa o
    /// que está no caminho ou, com SoNaFrente desligado, em todas elas. O ritmo é a distância (mais rápido = mais perto), a nota é
    /// o tipo da coisa, o lado do fone é o lado dela, e a nota desliza pra cima
    /// quando ela se aproxima e pra baixo quando se afasta. Atrás só bipa
    /// andando de ré, uma oitava abaixo e em dois toques.
    ///
    /// Este arquivo tem o ciclo do radar. O resto está separado por assunto:
    /// - RadarVarredura.cs: descobre o que tem em cada zona.
    /// - RadarBipes.cs: escolhe qual zona bipa, quando e com que som.
    /// - RadarConsulta.cs: NumPad Barra, que pergunta em vez de ouvir.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int ZonaEsquerda = 0, ZonaFrente = 1, ZonaDireita = 2, ZonaAtras = 3;

        /// <summary>
        /// Só o que está no caminho, em linha reta. Fica à parte da frente, que é um
        /// cone largo, pra NumPad Barra continuar falando tudo o que tem em volta.
        /// </summary>
        private const int ZonaCaminho = 4;

        private readonly ZonaDoRadar[] _zonas =
        {
            new ZonaDoRadar(), new ZonaDoRadar(), new ZonaDoRadar(), new ZonaDoRadar(), new ZonaDoRadar(),
        };

        private int _ultimaVarredura;
        private bool _temLeitura;       // a última varredura terminou e as zonas valem
        private bool _radarNoCarro;
        private bool _avisouErroDoRadar;

        /// <summary>Zona mais velha que isso não diz mais o que tem em volta.</summary>
        private const int ValidadeDaVarreduraMs = 1000;

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickRadar()
        {
            int agora = Relogio.Agora;

            try
            {
                TickConsultaDoRadar(agora);
                bool bipa = AvisoToca(AvisoCalavel.Radar, _config.Radar.Ligado);

                if (!_config.Radar.Ligado || !PodeUsarRadarAgora())
                    return;

                RecolherSondas();

                // Varre mesmo sem som: a consulta do NumPad Barra fala o que a
                // varredura achou, e sem varrer ela diria "livre" sem ter olhado.
                VarrerSeDeuOTempo(agora);

                // Se a saída de som não abrir, Tons já avisa por voz e no log.
                if (bipa && Tons.Iniciar())
                    TocarBipesDoRadar(agora);
            }
            catch (Exception ex)
            {
                Log.Erro("Erro no radar.", ex);
                if (!_avisouErroDoRadar)
                {
                    _avisouErroDoRadar = true;
                    Fala.Pedir(Texto.De("Erro no radar. Veja o log."), PrioridadeDaFala.Critica);
                }
            }
        }

        private void VarrerSeDeuOTempo(int agora)
        {
            int intervalo = _radarNoCarro ? 50 : 100;
            if (agora - _ultimaVarredura < intervalo)
                return;

            float segundos = _ultimaVarredura == 0 ? 0.1f : (agora - _ultimaVarredura) / 1000f;
            _ultimaVarredura = agora;

            // Se a varredura falhar no meio, as zonas ficam sem valer.
            _temLeitura = false;
            VarrerRadar(Numeros.Limitar(segundos, 0.03f, 0.5f));
            _temLeitura = true;
        }

        /// <summary>As zonas foram lidas há pouco e podem ser faladas.</summary>
        private bool RadarTemLeituraRecente(int agora)
        {
            return _temLeitura && agora - _ultimaVarredura <= ValidadeDaVarreduraMs;
        }

        private static bool PodeUsarRadarAgora()
        {
            Ped eu = Game.Player.Character;
            return !Game.IsPaused
                && !Game.IsLoading
                && eu.Exists()
                && !eu.IsDead
                && !TeleporteDoJogador.EmAndamento
                && !Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING)
                && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
        }

        private void LigarDesligarRadar()
        {
            _config.Radar.Ligado = !_config.Radar.Ligado;
            _config.Salvar();
            if (!_config.Radar.Ligado)
            {
                LimparZonas();
                _temLeitura = false;
            }

            Fala.Pedir(_config.Radar.Ligado ? Texto.De("Radar ligado.") : Texto.De("Radar desligado."));
        }

        private void LimparZonas()
        {
            foreach (ZonaDoRadar zona in _zonas)
                zona.Limpar();
        }
    }
}

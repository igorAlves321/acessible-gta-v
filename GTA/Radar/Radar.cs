using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Radar de bipes: olha à esquerda, à frente, à direita e atrás e bipa o
    /// que tem lá. O ritmo é a distância (mais rápido = mais perto), a nota é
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

        private readonly ZonaDoRadar[] _zonas =
        {
            new ZonaDoRadar(), new ZonaDoRadar(), new ZonaDoRadar(), new ZonaDoRadar(),
        };

        private int _ultimaVarredura;
        private bool _radarNoCarro;
        private bool _avisouErroDoRadar;

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickRadar()
        {
            int agora = Environment.TickCount;

            try
            {
                TickConsultaDoRadar(agora);

                if (!_config.Radar.Ligado || !PodeUsarRadarAgora())
                    return;

                // Se a saída de som não abrir, Tons já avisa por voz e no log.
                if (!Tons.Iniciar())
                    return;

                int intervalo = _radarNoCarro ? 50 : 100;
                if (agora - _ultimaVarredura >= intervalo)
                {
                    float segundos = _ultimaVarredura == 0 ? 0.1f : (agora - _ultimaVarredura) / 1000f;
                    _ultimaVarredura = agora;
                    VarrerRadar(Numeros.Limitar(segundos, 0.03f, 0.5f));
                }

                TocarBipesDoRadar(agora);
            }
            catch (Exception ex)
            {
                Log.Erro("Erro no radar.", ex);
                if (!_avisouErroDoRadar)
                {
                    _avisouErroDoRadar = true;
                    Fala.Pedir("Erro no radar. Veja o log.", PrioridadeDaFala.Critica);
                }
            }
        }

        private static bool PodeUsarRadarAgora()
        {
            Ped eu = Game.Player.Character;
            return !Game.IsPaused
                && !Game.IsLoading
                && eu.Exists()
                && !eu.IsDead
                && !Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING)
                && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
        }

        private void LigarDesligarRadar()
        {
            _config.Radar.Ligado = !_config.Radar.Ligado;
            _config.Salvar();
            if (!_config.Radar.Ligado)
                LimparZonas();

            Fala.Pedir(_config.Radar.Ligado ? "Radar ligado." : "Radar desligado.");
        }

        private void LimparZonas()
        {
            foreach (ZonaDoRadar zona in _zonas)
                zona.Limpar();
        }
    }
}

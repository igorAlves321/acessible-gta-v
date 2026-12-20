using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Mirando a pé, um bipe curto a cada faixa de inclinação da câmera: mais agudo pra cima, mais grave pra baixo.</summary>
    public partial class ModPrincipal
    {
        // Rápido o bastante pra seguir um movimento de mouse, sem ler a câmera todo frame.
        private const int IntervaloDaInclinacaoMs = 50;

        private readonly Intervalo _leituraDaInclinacao = new Intervalo(IntervaloDaInclinacaoMs);
        private readonly FaixaDaInclinacao _faixaDaMira = new FaixaDaInclinacao();

        private void TickInclinacaoDaMira()
        {
            if (!_config.Combate.TomDaInclinacao || !MirandoAPe())
            {
                _faixaDaMira.Esquecer();
                return;
            }

            int agora = Game.GameTime;
            if (!_leituraDaInclinacao.Passou(agora) || agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                return;

            // Lida só quando pode bipar: uma mudança de faixa nunca fica sem som.
            if (!_faixaDaMira.Mudou(InclinacaoDaCamera()))
                return;

            SonsDoCombate.Inclinacao(_faixaDaMira.Faixa, Numeros.Limitar01(_config.Combate.Volume));

            // O radar e os outros bipes esperam o fim deste.
            _ultimoBipe = agora + (int)(SonsDoCombate.DuracaoDaInclinacao * 1000f);
        }

        private static bool MirandoAPe() => GameplayCamera.IsAimCamActive && !Game.Player.Character.IsInVehicle();

        /// <summary>Em graus: 0 no horizonte, positivo pra cima.</summary>
        private static float InclinacaoDaCamera()
        {
            float subida = Numeros.Limitar(GameplayCamera.Direction.Z, -1f, 1f);
            return (float)(Math.Asin(subida) * 180.0 / Math.PI);
        }
    }
}

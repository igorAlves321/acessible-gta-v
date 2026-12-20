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

            if (_leituraDaInclinacao.Passou(Game.GameTime) && _faixaDaMira.Mudou(InclinacaoDaCamera()))
                SonsDoCombate.Inclinacao(_faixaDaMira.Faixa, Numeros.Limitar01(_config.Combate.Volume));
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

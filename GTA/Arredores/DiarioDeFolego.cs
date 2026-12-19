using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Anota no log o fôlego que o jogo informa, correndo ou debaixo d'água. Não
    /// se sabe em que unidade ele vem, então nada disto é falado: é pra comparar
    /// com o que acontece no jogo e descobrir.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoFolegoMs = 5000;
        private const int LimiteDeLinhasDeFolego = 60;

        private readonly Intervalo _anotacaoDeFolego = new Intervalo(IntervaloDoFolegoMs);
        private int _linhasDeFolego;

        private void TickDiarioDeFolego()
        {
            if (!_config.Arredores.AnotarFolegoNoLog || _linhasDeFolego >= LimiteDeLinhasDeFolego)
                return;

            Ped eu = Game.Player.Character;
            bool mergulhado = eu.IsSwimmingUnderWater;
            if ((!mergulhado && !eu.IsSprinting) || !_anotacaoDeFolego.Passou(Game.GameTime))
                return;

            _linhasDeFolego++;
            Player jogador = Game.Player;
            Log.Info("Fôlego, unidade a conferir. " + (mergulhado ? "Debaixo d'água" : "Correndo")
                + ": RemainingUnderwaterTime=" + jogador.RemainingUnderwaterTime
                + ", RemainingSprintTime=" + jogador.RemainingSprintTime
                + ", RemainingSprintStamina=" + jogador.RemainingSprintStamina
                + ", vida=" + eu.Health);
        }
    }
}

using GTA;

namespace GtaAcessivel
{
    /// <summary>As ajudas do menu Opções apelativas (munição infinita, invencível, polícia que ignora), postas de novo de tempos em tempos.</summary>
    public partial class ModPrincipal
    {
        // Curto pra estrela de procurado sumir antes de a polícia vir, e barato: são poucas chamadas ao jogo.
        private const int IntervaloDasAjudasDeCombateMs = 250;

        private readonly Intervalo _reaplicarAjudas = new Intervalo(IntervaloDasAjudasDeCombateMs);
        private readonly AjudasDoJogador _ajudas = new AjudasDoJogador();

        private void TickAjudas()
        {
            if (_reaplicarAjudas.Passou(Game.GameTime))
                AplicarAjudas();
        }

        /// <summary>Também chamado ao mudar uma opção, pra valer na hora. A configuração recarregada vale no tick seguinte.</summary>
        private void AplicarAjudas() => _ajudas.Atualizar(_config.Combate);

        private void EncerrarAjudas() => _ajudas.Desfazer();
    }
}

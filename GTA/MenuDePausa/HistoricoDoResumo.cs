using GTA;
using GTA.UI;

namespace GtaAcessivel
{
    /// <summary>Guarda, enquanto o jogo roda, os textos que o Resumo do menu de pausa vai ler.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoHistoricoMs = 200;

        private static readonly HistoricoDeTextos TextosDoJogoNaTela = new HistoricoDeTextos();

        private readonly Intervalo _lerTextosNaTela = new Intervalo(IntervaloDoHistoricoMs);
        private bool _avisouSemHistorico;

        private void TickHistoricoDoResumo()
        {
            if (!LeitorDeMenuLigado || MenuDePausaAberto || !_lerTextosNaTela.Passou(Relogio.Agora))
                return;

            if (!TextosNaTela.DaPraLer)
            {
                AvisarSemHistorico();
                return;
            }

            if (!Game.IsMissionActive)
                TextosDoJogoNaTela.AcabouAMissao();

            TextosDoJogoNaTela.GuardarLegenda(TextosNaTela.Legenda);

            // O jogo deixa o último texto na memória depois que a caixa some.
            if (Screen.IsHelpTextDisplayed)
                TextosDoJogoNaTela.GuardarAjuda(TextosNaTela.Ajuda);
        }

        private void AvisarSemHistorico()
        {
            if (_avisouSemHistorico)
                return;

            _avisouSemHistorico = true;
            Log.Erro("Resumo: esta versão do Script Hook V .NET não tem Screen.SubtitleMessage e HelpTextMessage. "
                + "Precisa da 3.7.0-nightly de dezembro de 2026 ou mais nova.");
            Fala.Pedir(Texto.De("O Resumo do menu vai ficar sem diálogos e ajudas: o Script Hook V .NET é antigo."),
                PrioridadeDaFala.Critica);
        }
    }
}

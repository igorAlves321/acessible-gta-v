using GTA.UI;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala a caixa de ajuda do jogo ("Aperte E pra entrar") assim que ela aparece.
    /// O texto da caixa fica na memória depois que ela some, então só vale o que
    /// está na tela agora, e a mesma ajuda não é dita de novo enquanto não sumir
    /// por um bom tempo: muitas voltam sozinhas a cada passo perto de uma porta.
    /// </summary>
    public partial class ModPrincipal
    {
        // A caixa fica na tela por segundos: 100 ms pega todas sem pesar o tick.
        private const int IntervaloDasAjudasMs = 100;

        // Ao abrir a caixa, o texto novo pode chegar um pouco depois dela: esperar evita dizer a anterior.
        private const int CaixaFirmeMs = 200;

        // Fora da tela por menos que isso, a mesma ajuda conta como a mesma vez.
        private const int AjudaForaDaTelaMs = 10000;

        private readonly Intervalo _lerAjudas = new Intervalo(IntervaloDasAjudasMs);
        private readonly NovaLegenda _novaAjuda = new NovaLegenda(AjudaForaDaTelaMs);
        private readonly Persistencia _caixaDeAjuda = new Persistencia();
        private bool _avisouSemLeituraDeAjudas;

        private void TickLeitorDeAjudas()
        {
            if (!Legendas.LerAjudas || MenuDePausaAberto || !_lerAjudas.Passou(Relogio.Agora))
                return;

            if (!TextosNaTela.DaPraLer)
            {
                AvisarSemLeituraDeAjudas();
                return;
            }

            bool naTela = _caixaDeAjuda.Durou(Screen.IsHelpTextDisplayed, Relogio.Agora, CaixaFirmeMs);

            // Sem caixa, o texto lido seria o da última que apareceu: nem é lido.
            string cru = naTela ? TextosNaTela.Ajuda : null;
            if (_novaAjuda.EhNova(cru, naTela, Relogio.Agora))
                FalarAjuda(cru);
        }

        private static void FalarAjuda(string cru)
        {
            string texto = TextoCruDoJogo.Limpar(cru);
            if (texto.Length > 0)
                Fala.Pedir(texto);
        }

        private void AvisarSemLeituraDeAjudas()
        {
            if (_avisouSemLeituraDeAjudas)
                return;

            _avisouSemLeituraDeAjudas = true;
            Log.Erro("Ajudas: esta versão do Script Hook V .NET não tem Screen.HelpTextMessage. "
                + "Precisa da 3.7.0-nightly de dezembro de 2026 ou mais nova.");
            Fala.Pedir(Texto.De("Não dá pra ler as ajudas do jogo: o Script Hook V .NET é antigo."),
                PrioridadeDaFala.Critica);
        }
    }
}

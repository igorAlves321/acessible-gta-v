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
        private const int IntervaloDasCaixasDeAjudaMs = 100;

        // Ao abrir a caixa, o texto novo pode chegar um pouco depois dela: esperar evita dizer a anterior.
        private const int CaixaFirmeMs = 200;

        // Fora da tela por menos que isso, a mesma ajuda conta como a mesma vez.
        private const int AjudaForaDaTelaMs = 10000;

        private readonly Intervalo _lerAjudas = new Intervalo(IntervaloDasCaixasDeAjudaMs);
        private readonly NovaLegenda _novaAjuda = new NovaLegenda(AjudaForaDaTelaMs);
        private readonly Persistencia _caixaDeAjuda = new Persistencia();

        private void TickLeitorDeAjudas()
        {
            if (!Legendas.LerAjudas || MenuDePausaAberto)
            {
                // Sem conferir a caixa por um tempo, a contagem de antes valeria como se ela nunca tivesse sumido.
                _caixaDeAjuda.Zerar();
                return;
            }

            if (!_lerAjudas.Passou(Relogio.Agora))
                return;

            // O mesmo aviso das legendas, uma vez só pras duas.
            if (!TextosNaTela.DaPraLer)
            {
                AvisarSemLeituraDeLegendas();
                return;
            }

            bool naTela = _caixaDeAjuda.Durou(Screen.IsHelpTextDisplayed, Relogio.Agora, CaixaFirmeMs);

            // Sem caixa, o texto lido seria o da última que apareceu: nem é lido.
            string cru = naTela ? TextosNaTela.Ajuda : null;
            if (_novaAjuda.EhNova(cru, naTela, Relogio.Agora))
                FalarAjuda(cru);
        }

        private void FalarAjuda(string cru)
        {
            _missaoPedeProtecao |= TextoCruDoJogo.MandaProteger(cru);
            string texto = TextoCruDoJogo.Limpar(cru);
            if (texto.Length > 0)
                Fala.Pedir(texto);
        }
    }
}

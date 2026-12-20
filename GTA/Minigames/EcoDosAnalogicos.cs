using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Eco dos analógicos: liga e desliga numa tecla. Ligado, diz pra onde cada
    /// analógico aponta sempre que a posição muda ("Esquerdo: cima e direita") e
    /// quando os dois gatilhos são apertados juntos ou soltos. Serve pros minigames
    /// que pedem posições dos analógicos (ioga, o alicate da tortura), que o jogo só
    /// desenha na tela.
    ///
    /// Lê os controles de script do jogo, os que os minigames usam, também quando a
    /// missão desliga os controles do jogador. No teclado, o jogo liga esses controles
    /// às teclas dele, e o eco segue o que o jogo entende.
    /// </summary>
    public partial class ModPrincipal
    {
        // Rápido o bastante pra acompanhar quem gira o analógico, sem falar a cada frame.
        private const int IntervaloDoEcoMs = 50;

        // Passando por uma direção no caminho pra outra, o analógico não fica nela: só a que dura é dita.
        private const int PosicaoFirmeMs = 150;

        private readonly Intervalo _lerEco = new Intervalo(IntervaloDoEcoMs);
        private bool _ecoLigado;
        private MudancaEstavel<DirecaoDaAlavanca> _ecoEsquerdo;
        private MudancaEstavel<DirecaoDaAlavanca> _ecoDireito;
        private MudancaEstavel<bool> _ecoGatilhos;

        private void AlternarEcoDosAnalogicos()
        {
            _ecoLigado = !_ecoLigado;
            if (_ecoLigado)
            {
                // Começa do zero: a posição de agora é guardada sem ser dita, e a resposta já diz qual é.
                _ecoEsquerdo = new MudancaEstavel<DirecaoDaAlavanca>(PosicaoFirmeMs);
                _ecoDireito = new MudancaEstavel<DirecaoDaAlavanca>(PosicaoFirmeMs);
                _ecoGatilhos = new MudancaEstavel<bool>(PosicaoFirmeMs);
                Fala.Pedir(Texto.De("Eco dos analógicos ligado. {0}", PosicaoDosAnalogicos()));
            }
            else
            {
                Fala.Pedir(Texto.De("Eco dos analógicos desligado."));
            }
        }

        private void TickEcoDosAnalogicos()
        {
            if (!_ecoLigado || MenuDePausaAberto || !_lerEco.Passou(Relogio.Agora))
                return;

            int agora = Relogio.Agora;
            DirecaoDaAlavanca esquerdo = AlavancaDoJogo.Esquerda();
            DirecaoDaAlavanca direito = AlavancaDoJogo.Direita();
            bool gatilhos = AlavancaDoJogo.DoisGatilhosApertados();

            // Os três mudam juntos no mesmo tick quando o jogador mexe tudo: uma fala só, a de agora.
            bool mudouEsquerdo = _ecoEsquerdo.Mudou(esquerdo, agora);
            bool mudouDireito = _ecoDireito.Mudou(direito, agora);
            bool mudouGatilhos = _ecoGatilhos.Mudou(gatilhos, agora);

            if (mudouEsquerdo && mudouDireito)
                Fala.Pedir(PosicaoDosAnalogicos());
            else if (mudouEsquerdo)
                Fala.Pedir(Texto.De("Esquerdo: {0}", AlavancaDoJogo.Nome(esquerdo)));
            else if (mudouDireito)
                Fala.Pedir(Texto.De("Direito: {0}", AlavancaDoJogo.Nome(direito)));

            if (mudouGatilhos)
                Fala.Pedir(gatilhos ? Texto.De("Gatilhos apertados.") : Texto.De("Gatilhos soltos."));
        }

        private static string PosicaoDosAnalogicos() =>
            Texto.De("Esquerdo: {0}. Direito: {1}.",
                AlavancaDoJogo.Nome(AlavancaDoJogo.Esquerda()), AlavancaDoJogo.Nome(AlavancaDoJogo.Direita()));
    }
}

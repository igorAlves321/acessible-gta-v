using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala as legendas do jogo assim que aparecem: diálogo de missão, cena e
    /// ligação. Lê o texto que o jogo já pôs na tela, sem tirar nada dos arquivos
    /// dele. Diálogo só aparece com as legendas ligadas nas configurações do jogo.
    /// </summary>
    public partial class ModPrincipal
    {
        // Uma linha de diálogo fica uns 2 segundos na tela: 100 ms pega todas sem pesar o tick.
        private const int IntervaloDasLegendasMs = 100;

        private readonly Intervalo _lerLegendas = new Intervalo(IntervaloDasLegendasMs);
        private readonly NovaLegenda _novaLegenda = new NovaLegenda();
        private bool _legendasComecadas;
        private bool _avisouSemLeituraDeLegendas;
        private bool _avisouLegendasDoJogoDesligadas;
        private string _ultimaLegendaFalada;

        private ConfiguracaoDasLegendas Legendas => _config.Legendas;

        private static bool LegendasDoJogoLigadas => Function.Call<bool>(Hash.IS_SUBTITLE_PREFERENCE_SWITCHED_ON);

        private void TickLeitorDeLegendas()
        {
            if (!Legendas.Ler)
            {
                // Ao ligar de novo, começa do que estiver na tela, e não do que mudou enquanto estava desligado.
                _legendasComecadas = false;
                return;
            }

            if (MenuDePausaAberto || !_lerLegendas.Passou(Relogio.Agora))
                return;

            if (!TextosNaTela.DaPraLer)
            {
                AvisarSemLeituraDeLegendas();
                return;
            }

            string cru = TextosNaTela.Legenda;
            if (!_legendasComecadas)
            {
                _novaLegenda.Comecar(cru);
                _legendasComecadas = true;
                return;
            }

            AvisarSeAsLegendasDoJogoEstaoDesligadas();

            bool naTela = Function.Call<bool>(Hash.IS_MESSAGE_BEING_DISPLAYED);
            if (_novaLegenda.EhNova(cru, naTela, Relogio.Agora))
                FalarLegenda(cru);
        }

        private void FalarLegenda(string cru)
        {
            bool objetivo = TextoCruDoJogo.EhObjetivo(cru);
            if (objetivo)
            {
                AnotarObjetivo(cru);
                AnotarOrdemDeProteger(cru);
            }
            if (objetivo && !Legendas.LerObjetivos)
                return;

            string texto = TextoCruDoJogo.Limpar(cru);
            if (texto.Length == 0)
                return;

            if (objetivo)
            {
                _textoDoObjetivo = texto;
                texto = Texto.De("Objetivo agora: {0}", texto);
            }

            _ultimaLegendaFalada = texto;
            // O objetivo diz o que fazer: a ajuda e o rumo que vêm logo depois esperam ele acabar.
            Fala.Pedir(texto, objetivo ? PrioridadeDaFala.Importante : PrioridadeDaFala.Informativa);
        }

        private void AlternarLeituraDeLegendas()
        {
            Legendas.Ler = !Legendas.Ler;
            _config.Salvar();
            string estado = Legendas.Ler ? Texto.De("Leitura das legendas ligada.") : Texto.De("Leitura das legendas desligada.");
            Fala.Pedir((estado + " " + LembreteDasLegendas()).Trim());
        }

        /// <summary>O que falta pra leitura funcionar, já traduzido, ou vazio.</summary>
        private string LembreteDasLegendas()
        {
            if (!Legendas.Ler)
                return "";
            if (!TextosNaTela.DaPraLer)
                return TextoSemLeituraDeLegendas();
            return LegendasDoJogoLigadas ? "" : TextoLegendasDoJogoDesligadas();
        }

        private void RepetirUltimaLegenda()
        {
            Fala.Pedir(_ultimaLegendaFalada ?? Texto.De("Nenhuma legenda lida ainda."));
        }

        private void AvisarSemLeituraDeLegendas()
        {
            if (_avisouSemLeituraDeLegendas)
                return;

            _avisouSemLeituraDeLegendas = true;
            Log.Erro("Legendas e ajudas: esta versão do Script Hook V .NET não tem Screen.SubtitleMessage e HelpTextMessage. "
                + "Precisa da 3.7.0-nightly de dezembro de 2026 ou mais nova.");
            Fala.Pedir(TextoSemLeituraDeLegendas(), PrioridadeDaFala.Critica);
        }

        // Só durante uma conversa: é quando faz falta, e o aviso não sai à toa ao carregar.
        private void AvisarSeAsLegendasDoJogoEstaoDesligadas()
        {
            if (_avisouLegendasDoJogoDesligadas || LegendasDoJogoLigadas
                || !Function.Call<bool>(Hash.IS_SCRIPTED_CONVERSATION_ONGOING))
                return;

            _avisouLegendasDoJogoDesligadas = true;
            Log.Info("Legendas: conversa com as legendas do jogo desligadas.");
            Fala.Pedir(TextoLegendasDoJogoDesligadas(), PrioridadeDaFala.Critica);
        }

        private static string TextoSemLeituraDeLegendas() =>
            Texto.De("Não dá pra ler as legendas e as ajudas: o Script Hook V .NET é antigo.");

        private static string TextoLegendasDoJogoDesligadas() =>
            Texto.De("As legendas do jogo estão desligadas, então os diálogos não são lidos. Ligue em Configurações, Tela, Legendas.");
    }
}

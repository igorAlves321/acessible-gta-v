using System.Text.RegularExpressions;

namespace GtaAcessivel
{
    /// <summary>
    /// O texto cru que o jogo põe na legenda e na caixa de ajuda, com os códigos de
    /// cor, quebra e botão no meio.
    ///
    /// Objetivo e diálogo saem no mesmo lugar da tela. A regra pra separar: fala de
    /// personagem vem marcada com "~z~" (é o que faz ela sumir com as legendas
    /// desligadas); objetivo vem com uma cor no meio, no nome do alvo ou do lugar.
    /// Sem marca nenhuma, é diálogo.
    /// </summary>
    internal static class TextoCruDoJogo
    {
        private const string MarcaDeDialogo = "~z~";

        // Amarelo, azul, verde, vermelho, laranja e roxo, ou uma cor em HTML.
        private static readonly Regex Cor =
            new Regex("~[ybgrop]~|~HUD_COLOUR_|<font[^>]*color", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex Botao = new Regex("~(INPUT[^~]*)~", RegexOptions.Compiled);
        private static readonly Regex Quebra = new Regex("~n~|<br\\s*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Codigo = new Regex("~[^~]*~|<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Espacos = new Regex("\\s+", RegexOptions.Compiled);

        public static bool EhObjetivo(string cru) => !cru.Contains(MarcaDeDialogo) && Cor.IsMatch(cru);

        /// <summary>
        /// Sem códigos, pronto pra falar. Cada botão vira a tecla que está nele ("Aperte E"),
        /// ou "(uma tecla)" no controle e quando o jogo não diz qual. Pode voltar vazio.
        /// </summary>
        public static string Limpar(string cru)
        {
            // No controle o jogo dá o código do botão, e o mod só conhece os do teclado e do mouse.
            bool noTeclado = ControlesDoJogador.NoTecladoEMouse();
            string comTeclas = Botao.Replace(cru, botao =>
                " " + ((noTeclado ? TeclaDoJogo.DoBotaoNoTexto(botao.Groups[1].Value) : null) ?? Texto.De("(uma tecla)")) + " ");
            return Espacos.Replace(Codigo.Replace(Quebra.Replace(comTeclas, " "), ""), " ").Trim();
        }
    }
}

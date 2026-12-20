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

        private static readonly Regex Botao = new Regex("~INPUT[^~]*~", RegexOptions.Compiled);
        private static readonly Regex Quebra = new Regex("~n~|<br\\s*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Codigo = new Regex("~[^~]*~|<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Espacos = new Regex("\\s+", RegexOptions.Compiled);

        public static bool EhObjetivo(string cru) => !cru.Contains(MarcaDeDialogo) && Cor.IsMatch(cru);

        /// <summary>Sem códigos, pronto pra falar. Cada botão vira "(uma tecla)". Pode voltar vazio.</summary>
        public static string Limpar(string cru)
        {
            string comTeclas = Botao.Replace(cru, " " + Texto.De("(uma tecla)") + " ");
            return Espacos.Replace(Codigo.Replace(Quebra.Replace(comTeclas, " "), ""), " ").Trim();
        }
    }
}

using System.Linq;

namespace GtaAcessivel
{
    /// <summary>Junta as partes do menu de loja na ordem de falar: o mais importante primeiro.</summary>
    internal static class TextoDoMenuDaLoja
    {
        /// <summary>O menu todo: título, linha com a posição, descrição e botões.</summary>
        public static string Tudo(FotoDoMenuDaLoja menu) => Juntar(
            Pontuado(menu.Titulo),
            Linha(menu, comDescricao: true),
            menu.Botoes);

        /// <summary>A linha escolhida e a posição ("Pistola, $500, 2 de 12."), e a descrição se pedir.</summary>
        public static string Linha(FotoDoMenuDaLoja menu, bool comDescricao)
        {
            string linha = menu.Total <= 0
                ? Texto.De("Menu vazio.")
                : Pontuado(string.IsNullOrWhiteSpace(menu.Linha)
                    ? Texto.De("{0} de {1}", menu.Posicao, menu.Total)
                    : Texto.De("{0}, {1} de {2}", menu.Linha, menu.Posicao, menu.Total));
            return comDescricao ? Juntar(linha, menu.Descricao) : linha;
        }

        // O leitor de tela faz a pausa certa entre frases só com ponto no fim.
        private static string Pontuado(string texto)
        {
            texto = (texto ?? "").Trim();
            return texto.Length == 0 || ".!?".IndexOf(texto[texto.Length - 1]) >= 0 ? texto : texto + ".";
        }

        private static string Juntar(params string[] partes) =>
            string.Join(" ", partes.Where(parte => !string.IsNullOrWhiteSpace(parte)));
    }
}

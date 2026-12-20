namespace GtaAcessivel
{
    /// <summary>
    /// "Áudio, 4 de 12". Só pras listas que o mod conhece inteiras, na ordem da tela
    /// (as categorias de cada aba e as das Estatísticas): numa lista que ele só
    /// conhece em parte, o total sairia errado.
    /// </summary>
    internal static class PosicaoNaLista
    {
        /// <param name="indice">Contando do zero.</param>
        public static string Junto(string nome, int indice, int total) =>
            nome == null ? null : nome + ", " + Texto.De("{0} de {1}", indice + 1, total);
    }
}

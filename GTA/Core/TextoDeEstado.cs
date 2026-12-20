namespace GtaAcessivel
{
    /// <summary>Estados em palavras, iguais em todos os menus e avisos.</summary>
    public static class TextoDeEstado
    {
        /// <summary>
        /// "ligado" ou "desligado". Sempre no masculino, porque fala do aviso ou
        /// da opção ("Queda: ligado" é o aviso de queda), e não da palavra do nome.
        /// </summary>
        public static string LigadoOuDesligado(bool ligado) => ligado ? Texto.De("ligado") : Texto.De("desligado");
    }
}

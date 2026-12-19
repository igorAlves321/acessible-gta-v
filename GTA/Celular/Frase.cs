namespace GtaAcessivel
{
    /// <summary>Juntar textos do jogo numa fala só, com a pausa entre eles.</summary>
    internal static class Frase
    {
        /// <summary>O texto com um ponto no fim, se ele já não termina numa pausa.</summary>
        public static string ComPonto(string texto) =>
            texto.EndsWith("?") || texto.EndsWith(".") || texto.EndsWith("!") || texto.EndsWith(":") ? texto : texto + ".";
    }
}

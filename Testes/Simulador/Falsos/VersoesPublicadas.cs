using System;

namespace GtaAcessivel
{
    internal sealed class VersaoPublicada
    {
        public Version Numero { get; set; }
        public string EnderecoDoPacote { get; set; }
    }

    /// <summary>
    /// No lugar de Atualizador/VersoesPublicadas.cs: o simulador não usa a internet. Nunca há
    /// versão nova, senão o resultado do teste mudaria com a rede e com o que foi publicado.
    /// </summary>
    internal static class VersoesPublicadas
    {
        public static Version Atual => new Version(0, 0, 0);

        public static VersaoPublicada MaisNova() => null;

        public static void Baixar(string endereco, string arquivo) =>
            throw new InvalidOperationException("O simulador não baixa nada.");
    }
}

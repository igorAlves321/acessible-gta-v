namespace GtaAcessivel
{
    /// <summary>Menu "Vista": o guia até o alvo nas câmeras de olhar, os tons dele, e o que está no centro e na tela.</summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDaVista() => new MenuFalado("Vista",
            OpcaoSalva.Criar("Guiar até o alvo nas câmeras", () => Vista.GuiarAteOAlvo, ligado => Vista.GuiarAteOAlvo = ligado),
            OpcaoSalva.Criar("Tons de guia", () => Vista.TonsDeGuia, ligado => Vista.TonsDeGuia = ligado),
            ItemDeMenu.Comando("O que está no centro da tela", FalarCentroDaCamera),
            ItemDeMenu.Comando("O que aparece na tela", FalarQuadroDaCamera));
    }
}

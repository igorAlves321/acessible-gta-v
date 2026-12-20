namespace GtaAcessivel
{
    /// <summary>Tumulto, fogo e bebidas.</summary>
    public static class MenuDosExtras
    {
        private static ConfiguracaoDosExtras Opcoes => Configuracao.Atual.Extras;

        public static MenuFalado Criar(Tumulto tumulto, Bebida bebida, ApagadorDeFogo apagador) => new MenuFalado("Extras",
            ItemDeMenu.Comando("Começar tumulto", tumulto.Comecar),
            ItemDeMenu.Comando("Parar tumulto", tumulto.Parar),
            new ItemDeMenu("Situação do tumulto", tumulto.Situacao),
            new ItemDeMenu("Briga mais perto", tumulto.BrigaMaisPerto),
            new ItemDeMenu("Fogo mais perto", ApagadorDeFogo.MaisPerto),
            ItemDeMenu.Comando("Apagar fogo em volta", apagador.Apagar),
            ItemDeMenu.Opcao("Aviso de fogo", () => Opcoes.AvisarFogo, MudarAvisoDeFogo),
            ItemDeMenu.Comando("Tomar refrigerante", bebida.TomarRefrigerante),
            ItemDeMenu.Comando("Tomar cerveja", bebida.TomarCerveja),
            new ItemDeMenu("Embriaguez", bebida.Embriaguez),
            ItemDeMenu.Comando("Cortar efeito da bebida", bebida.CortarEfeito));

        private static void MudarAvisoDeFogo(bool ligado)
        {
            Opcoes.AvisarFogo = ligado;
            Configuracao.Atual.Salvar();
        }
    }
}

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
            ItemDeMenu.Comando("Aviso de fogo", AlternarAvisoDeFogo, EstadoDoAvisoDeFogo),
            ItemDeMenu.Comando("Tomar refrigerante", bebida.TomarRefrigerante),
            ItemDeMenu.Comando("Tomar cerveja", bebida.TomarCerveja),
            new ItemDeMenu("Embriaguez", bebida.Embriaguez),
            ItemDeMenu.Comando("Cortar efeito da bebida", bebida.CortarEfeito));

        private static string EstadoDoAvisoDeFogo() => Opcoes.AvisarFogo ? Texto.De("ligado") : Texto.De("desligado");

        private static void AlternarAvisoDeFogo()
        {
            Opcoes.AvisarFogo = !Opcoes.AvisarFogo;
            Configuracao.Atual.Salvar();
            Fala.Pedir(Texto.De("Aviso de fogo") + ": " + EstadoDoAvisoDeFogo() + ".");
        }
    }
}

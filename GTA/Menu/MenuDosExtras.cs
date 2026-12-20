namespace GtaAcessivel
{
    /// <summary>Tumulto e fogo. Comer e beber ficam no MenuDeConsumo.</summary>
    public static class MenuDosExtras
    {
        private static ConfiguracaoDosExtras Opcoes => Configuracao.Atual.Extras;

        public static MenuFalado Criar(Tumulto tumulto, ApagadorDeFogo apagador) => new MenuFalado("Extras",
            ItemDeMenu.Comando("Começar tumulto", tumulto.Comecar),
            ItemDeMenu.Comando("Parar tumulto", tumulto.Parar),
            new ItemDeMenu("Situação do tumulto", tumulto.Situacao),
            new ItemDeMenu("Briga mais perto", tumulto.BrigaMaisPerto),
            new ItemDeMenu("Fogo mais perto", ApagadorDeFogo.MaisPerto),
            ItemDeMenu.Comando("Apagar fogo em volta", apagador.Apagar),
            ItemDeMenu.Comando("Aviso de fogo", AlternarAvisoDeFogo, EstadoDoAvisoDeFogo));

        private static string EstadoDoAvisoDeFogo() => Opcoes.AvisarFogo ? Texto.De("ligado") : Texto.De("desligado");

        private static void AlternarAvisoDeFogo()
        {
            Opcoes.AvisarFogo = !Opcoes.AvisarFogo;
            Configuracao.Atual.Salvar();
            Fala.Pedir(Texto.De("Aviso de fogo") + ": " + EstadoDoAvisoDeFogo() + ".");
        }
    }
}

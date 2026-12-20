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
            ItemDeMenu.Escolha("Quem briga", () => Opcoes.QuemBrigaNoTumulto, valor =>
            {
                Opcoes.QuemBrigaNoTumulto = valor;
                Configuracao.Atual.Salvar();
            }, OpcoesDoTumulto.Nome, tumulto.LembreteDeEscolha),
            ItemDeMenu.Escolha("Intensidade do tumulto", () => Opcoes.IntensidadeDoTumulto, valor =>
            {
                Opcoes.IntensidadeDoTumulto = valor;
                Configuracao.Atual.Salvar();
            }, OpcoesDoTumulto.Nome, () => (OpcoesDoTumulto.Explicacao(Opcoes.IntensidadeDoTumulto)
                + " " + tumulto.LembreteDeEscolha()).Trim()),
            ItemDeMenu.Escolha("Polícia no tumulto", () => Opcoes.PoliciaNoTumulto, valor =>
            {
                Opcoes.PoliciaNoTumulto = valor;
                Configuracao.Atual.Salvar();
            }, OpcoesDoTumulto.Nome),
            new ItemDeMenu("Fogo mais perto", ApagadorDeFogo.MaisPerto),
            ItemDeMenu.Comando("Apagar fogo em volta", apagador.Apagar),
            ItemDeMenu.Opcao("Aviso de fogo", () => Opcoes.AvisarFogo, MudarAvisoDeFogo));

        private static void MudarAvisoDeFogo(bool ligado)
        {
            Opcoes.AvisarFogo = ligado;
            Configuracao.Atual.Salvar();
        }
    }
}

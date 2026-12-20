namespace GtaAcessivel
{
    /// <summary>Tumulto, fogo e incêndios florestais. Comer e beber ficam no MenuDeConsumo.</summary>
    public static class MenuDosExtras
    {
        private static ConfiguracaoDosExtras Opcoes => Configuracao.Atual.Extras;

        public static MenuFalado Criar(Tumulto tumulto, ApagadorDeFogo apagador, IncendiosFlorestais incendios) => new MenuFalado("Extras",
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
            ItemDeMenu.Escolha("Comentário do tumulto", () => Opcoes.ComentarioDoTumulto, valor =>
            {
                Opcoes.ComentarioDoTumulto = valor;
                Configuracao.Atual.Salvar();
            }, OpcoesDoTumulto.Nome),
            ItemDeMenu.Opcao("Alarmes de carro no tumulto", () => Opcoes.AlarmesNoTumulto, ligado =>
            {
                Opcoes.AlarmesNoTumulto = ligado;
                Configuracao.Atual.Salvar();
            }),
            new ItemDeMenu("Fogo mais perto", ApagadorDeFogo.MaisPerto),
            ItemDeMenu.Comando("Apagar fogo em volta", apagador.Apagar),
            ItemDeMenu.Opcao("Aviso de fogo", () => Opcoes.AvisarFogo, MudarAvisoDeFogo),
            ItemDeMenu.Opcao("Incêndios florestais", () => Opcoes.IncendiosFlorestais, MudarIncendiosFlorestais,
                LembreteDosIncendios),
            ItemDeMenu.Opcao("Fogo perto vira incêndio", () => Opcoes.FogoPertoViraIncendio, ligado =>
            {
                Opcoes.FogoPertoViraIncendio = ligado;
                Configuracao.Atual.Salvar();
            }, LembreteDoFogoPerto),
            new ItemDeMenu("Incêndio mais perto", incendios.MaisPerto));

        private static void MudarAvisoDeFogo(bool ligado)
        {
            Opcoes.AvisarFogo = ligado;
            Configuracao.Atual.Salvar();
        }

        private static void MudarIncendiosFlorestais(bool ligado)
        {
            Opcoes.IncendiosFlorestais = ligado;
            Configuracao.Atual.Salvar();
        }

        private static string LembreteDoFogoPerto()
        {
            return Opcoes.FogoPertoViraIncendio ? Texto.De("Só no campo, onde tiver mato em volta do fogo.") : "";
        }

        private static string LembreteDosIncendios()
        {
            return Opcoes.IncendiosFlorestais ? Texto.De("O primeiro começa em meio minuto, se tiver mato por perto.") : "";
        }
    }
}

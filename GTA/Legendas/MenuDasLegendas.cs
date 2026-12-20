namespace GtaAcessivel
{
    /// <summary>Menu "Legendas": ligar a leitura, os objetivos, as ajudas, os avisos de fim e a descrição das cenas, repetir a última linha e dizer onde fica o objetivo.</summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDasLegendas() => new MenuFalado("Legendas",
            ItemDeMenu.Opcao("Ler legendas", () => Legendas.Ler, ligado =>
            {
                Legendas.Ler = ligado;
                _config.Salvar();
            }, LembreteDasLegendas),
            ItemDeMenu.Opcao("Ler objetivos", () => Legendas.LerObjetivos, ligado =>
            {
                Legendas.LerObjetivos = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Dizer onde fica o objetivo", () => Legendas.FalarOndeFicaOObjetivo, ligado =>
            {
                Legendas.FalarOndeFicaOObjetivo = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Ler ajuda", () => Legendas.LerAjudas, ligado =>
            {
                Legendas.LerAjudas = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Avisar fim de missão, morte e prisão", () => Legendas.AvisarFimDeMissao, ligado =>
            {
                Legendas.AvisarFimDeMissao = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Descrever cenas", () => Legendas.DescreverCenas, ligado =>
            {
                Legendas.DescreverCenas = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Comando("Repetir a última legenda", RepetirUltimaLegenda),
            ItemDeMenu.Comando("Onde fica o objetivo", FalarOndeFicaOObjetivo));
    }
}

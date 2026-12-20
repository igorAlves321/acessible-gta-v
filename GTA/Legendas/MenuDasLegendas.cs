namespace GtaAcessivel
{
    /// <summary>Menu "Legendas": ligar a leitura, os objetivos, as ajudas e os avisos de fim, e repetir a última linha.</summary>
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
            ItemDeMenu.Comando("Repetir a última legenda", RepetirUltimaLegenda));
    }
}

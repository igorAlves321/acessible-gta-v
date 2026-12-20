namespace GtaAcessivel
{
    /// <summary>Menu "Legendas": ligar a leitura, os objetivos e a descrição das cenas, e repetir a última linha.</summary>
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
            ItemDeMenu.Opcao("Descrever cenas", () => Legendas.DescreverCenas, ligado =>
            {
                Legendas.DescreverCenas = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Comando("Repetir a última legenda", RepetirUltimaLegenda));
    }
}

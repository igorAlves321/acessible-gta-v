namespace GtaAcessivel
{
    /// <summary>Menu "Legendas": ligar a leitura, os objetivos, as ajudas, os avisos de fim, a tela de falha, a descrição e a audiodescrição das cenas (a voz dela e a cena esperar por ela), repetir a última linha, dizer onde fica o objetivo e repetir a tela de falha.</summary>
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
            ItemDeMenu.Opcao("Bipe até o objetivo", () => Legendas.BipeAteOObjetivo, ligado =>
            {
                Legendas.BipeAteOObjetivo = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Marcar sozinho o destino do jogo", () => Legendas.MarcarDestinoDoJogo, ligado =>
            {
                Legendas.MarcarDestinoDoJogo = ligado;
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
            ItemDeMenu.Opcao("Ler a tela de falha", () => Legendas.LerTelaDeFalha, ligado =>
            {
                Legendas.LerTelaDeFalha = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Descrever cenas", () => Legendas.DescreverCenas, ligado =>
            {
                Legendas.DescreverCenas = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Opcao("Audiodescrição das cenas", () => Legendas.Audiodescrever, ligado =>
            {
                Legendas.Audiodescrever = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Escolha("Voz da audiodescrição", () => Legendas.VozDaAudiodescricao, voz =>
            {
                Legendas.VozDaAudiodescricao = voz;
                _config.Salvar();
            }, NomeDaVozDaAudiodescricao),
            ItemDeMenu.Opcao("Cena espera a audiodescrição", () => Legendas.CenaEsperaAudiodescricao, ligado =>
            {
                Legendas.CenaEsperaAudiodescricao = ligado;
                _config.Salvar();
            }),
            ItemDeMenu.Comando("Repetir a última legenda", RepetirUltimaLegenda),
            ItemDeMenu.Comando("Onde fica o objetivo", FalarOndeFicaOObjetivo),
            ItemDeMenu.Comando("Repetir a tela de falha", RepetirTelaDeFalha));

        private static string NomeDaVozDaAudiodescricao(VozDaAudiodescricao voz) =>
            voz == VozDaAudiodescricao.Gravada ? Texto.De("voz gravada") : Texto.De("leitor de tela");
    }
}

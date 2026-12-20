using System;

namespace GtaAcessivel
{
    /// <summary>Menu do assistente de direção: modo, encostar e o jeito de cada aviso.</summary>
    public static class MenuDaDirecao
    {
        /// <param name="config">Lida a cada uso, porque recarregar a configuração troca o objeto.</param>
        public static MenuFalado Criar(Func<Configuracao> config, Action trocarModo, Action encostar) => new MenuFalado("Direção",
            ItemDeMenu.Comando("Modo do assistente", trocarModo, () => Nome(config().ModoDoAssistenteDeDirecao)),
            ItemDeMenu.Comando("Encostar o carro", encostar),
            Aviso("Aviso de saída da pista", config, d => d.AvisoDeSaidaDaPista, (d, forma) => d.AvisoDeSaidaDaPista = forma),
            Aviso("Aviso de contramão", config, d => d.AvisoDeContramao, (d, forma) => d.AvisoDeContramao = forma),
            Aviso("Aviso de cruzamento", config, d => d.AvisoDeCruzamento, (d, forma) => d.AvisoDeCruzamento = forma),
            Aviso("Aviso de curva forte", config, d => d.AvisoDeCurvaForte, (d, forma) => d.AvisoDeCurvaForte = forma),
            ItemDeMenu.Opcao("Aviso de carro preso", () => config().Direcao.AvisarCarroPreso,
                ligado => MudarCarroPreso(config(), ligado)),
            ItemDeMenu.Opcao("Aviso de água à frente", () => config().Direcao.AvisarAguaAFrente,
                ligado => Gravar(config(), d => d.AvisarAguaAFrente = ligado)),
            ItemDeMenu.Opcao("Aviso de queda à frente", () => config().Direcao.AvisarQuedaAFrente,
                ligado => Gravar(config(), d => d.AvisarQuedaAFrente = ligado)),
            ItemDeMenu.Opcao("Vibração do controle", () => config().Direcao.VibracaoDoControle,
                ligado => MudarVibracao(config(), ligado), () => LembreteDaVibracao(config())));

        /// <summary>Escolher passa de fala pra tom, de tom pra desligado, e de volta.</summary>
        private static ItemDeMenu Aviso(string nome, Func<Configuracao> config,
            Func<ConfiguracaoDaDirecao, FormaDeAviso> ler, Action<ConfiguracaoDaDirecao, FormaDeAviso> gravar)
        {
            return ItemDeMenu.Comando(nome, () =>
            {
                FormaDeAviso nova = Seguinte(ler(config().Direcao));
                gravar(config().Direcao, nova);
                config().Salvar();
                Fala.Pedir(Texto.De(nome) + ": " + Nome(nova) + ".");
            }, () => Nome(ler(config().Direcao)));
        }

        private static void MudarCarroPreso(Configuracao config, bool ligado)
        {
            config.Direcao.AvisarCarroPreso = ligado;
            config.Salvar();
        }

        private static void Gravar(Configuracao config, Action<ConfiguracaoDaDirecao> mudar)
        {
            mudar(config.Direcao);
            config.Salvar();
        }

        private static void MudarVibracao(Configuracao config, bool ligado)
        {
            config.Direcao.VibracaoDoControle = ligado;
            config.Salvar();
        }

        /// <summary>Ligar pelo teclado não vibra nada até o controle ser usado: melhor dizer.</summary>
        private static string LembreteDaVibracao(Configuracao config) =>
            config.Direcao.VibracaoDoControle && ControlesDoJogador.NoTecladoEMouse()
                ? Texto.De("Só vibra quando você joga no controle.")
                : "";

        private static FormaDeAviso Seguinte(FormaDeAviso forma)
        {
            switch (forma)
            {
                case FormaDeAviso.Fala: return FormaDeAviso.Tom;
                case FormaDeAviso.Tom: return FormaDeAviso.Desligado;
                default: return FormaDeAviso.Fala;
            }
        }

        private static string Nome(FormaDeAviso forma)
        {
            switch (forma)
            {
                case FormaDeAviso.Fala: return Texto.De("fala");
                case FormaDeAviso.Tom: return Texto.De("tom");
                default: return Texto.De("desligado");
            }
        }

        private static string Nome(ModoDoAssistente modo)
        {
            switch (modo)
            {
                case ModoDoAssistente.Assistivo: return Texto.De("assistivo");
                case ModoDoAssistente.Completo: return Texto.De("completo");
                default: return Texto.De("desligado");
            }
        }
    }
}

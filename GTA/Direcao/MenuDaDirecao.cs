using System;

namespace GtaAcessivel
{
    /// <summary>Menu do assistente de direção: modo, encostar, os tons e o jeito de cada aviso.</summary>
    public static class MenuDaDirecao
    {
        /// <summary>Cada escolha do volume sobe um quarto; depois do máximo, volta pro mínimo.</summary>
        private const float PassoDoVolume = 0.25f;

        // O tom de exemplo é o do aviso de algo à frente, que o jogador mais ouve.
        private const float NotaDoExemplo = 900f;
        private const int DuracaoDoExemploMs = 120;

        /// <param name="config">Lida a cada uso, porque recarregar a configuração troca o objeto.</param>
        public static MenuFalado Criar(Func<Configuracao> config, Action trocarModo, Action encostar) => new MenuFalado("Direção",
            ItemDeMenu.Comando("Modo do assistente", trocarModo, () => Nome(config().ModoDoAssistenteDeDirecao)),
            ItemDeMenu.Comando("Encostar o carro", encostar),
            ItemDeMenu.Opcao("Tons do assistente", () => config().TonsDoAssistenteDeDirecao,
                ligado => MudarTons(config(), ligado), () => LembreteDosTons(config())),
            ItemDeMenu.Comando("Volume dos tons do assistente", () => SubirVolume(config()),
                () => Numeros.Porcentagem(config().VolumeDosTonsDoAssistente, 1f)),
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

        private static void MudarTons(Configuracao config, bool ligado)
        {
            config.TonsDoAssistenteDeDirecao = ligado;
            config.Salvar();
        }

        /// <summary>Sem os tons, os avisos de batida ainda falam e o controle ainda vibra, se a vibração estiver ligada.</summary>
        private static string LembreteDosTons(Configuracao config) => config.TonsDoAssistenteDeDirecao
            ? ""
            : Texto.De("As falas continuam.");

        /// <summary>Sobe um passo, dando a volta, e toca o tom de exemplo no volume novo.</summary>
        private static void SubirVolume(Configuracao config)
        {
            float atual = config.VolumeDosTonsDoAssistente;
            float novo = atual >= 1f - PassoDoVolume / 2f
                ? PassoDoVolume
                : (float)Math.Round(atual / PassoDoVolume + 1f) * PassoDoVolume;
            config.VolumeDosTonsDoAssistente = Numeros.Limitar(novo, PassoDoVolume, 1f);
            config.Salvar();

            Tons.Tocar(NotaDoExemplo, DuracaoDoExemploMs, FormaDeOnda.Seno, config.VolumeDosTonsDoAssistente);
            string aviso = config.TonsDoAssistenteDeDirecao ? "" : " " + Texto.De("Os tons estão desligados.");
            Fala.Pedir(Texto.De("Volume dos tons do assistente") + ": "
                + Numeros.Porcentagem(config.VolumeDosTonsDoAssistente, 1f) + "." + aviso);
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
                case ModoDoAssistente.Guiado: return Texto.De("guiado");
                default: return Texto.De("desligado");
            }
        }
    }
}

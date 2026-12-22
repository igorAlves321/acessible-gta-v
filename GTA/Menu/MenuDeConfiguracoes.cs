using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Configurações": as opções gerais do gtaAcessivel.json que não são de
    /// nenhum outro menu (fala, menus, listas, radar e curva a curva). Cada uma grava
    /// na hora. Opção nova é uma linha em Criar.
    /// </summary>
    public static class MenuDeConfiguracoes
    {
        // Do menor pro maior. Até 100 m a lista ainda é do lugar onde você está.
        private static readonly float[] RaiosDasListasEmMetros = { 10f, 15f, 25f, 40f, 60f, 100f };
        private static readonly int[] LimitesDasListas = { 5, 10, 15, 20, 30 };

        // O radar a pé serve pra não trombar: além de 15 m ele bipa o que nem está no caminho.
        private static readonly float[] AlcancesDoRadarEmMetros = { 4f, 6f, 8f, 10f, 12f, 15f };
        private static readonly int[] DetalhesDoRadar = { 1, 2, 3 };
        private static readonly float[] VolumesDoRadar = { 0.1f, 0.25f, 0.5f, 0.75f, 1f };

        // Passos finos perto do cheio: o pedido comum é "um pouco mais baixo", não metade.
        private static readonly float[] VolumesGeraisDosBipes = { 0.25f, 0.5f, 0.7f, 0.85f, 1f };

        private static Configuracao Opcoes => Configuracao.Atual;

        /// <param name="abertoPeloControle">Se o menu do mod está aberto pelo controle agora.</param>
        /// <param name="atualizar">Procura versão nova do mod e instala.</param>
        /// <param name="versaoAtual">A versão que está rodando, dita no foco do item de atualizar.</param>
        public static MenuFalado Criar(Func<bool> abertoPeloControle, Action atualizar, Func<string> versaoAtual) => new MenuFalado("Configurações",
            Ligar("Leitor do menu de pausa e do celular", () => Opcoes.LeitorDeMenuECelular,
                ligado => Opcoes.LeitorDeMenuECelular = ligado, LembreteDoLeitorDeMenu),
            Ligar("Posição no menu de pausa", () => Opcoes.PosicaoNoMenuDePausa,
                ligado => Opcoes.PosicaoNoMenuDePausa = ligado),
            Ligar("Ler os menus de loja", () => Opcoes.LerMenusDeLoja, ligado => Opcoes.LerMenusDeLoja = ligado),
            Ligar("Sons dos menus", () => Opcoes.SonsDosMenus, ligado => Opcoes.SonsDosMenus = ligado),
            Ligar("Anunciar ao carregar", () => Opcoes.AnunciarAoCarregar, ligado => Opcoes.AnunciarAoCarregar = ligado),
            Ligar("Voz do Windows sem leitor de tela", () => Opcoes.UsarSapiSeNaoHouverLeitor, ligado =>
            {
                Opcoes.UsarSapiSeNaoHouverLeitor = ligado;
                Fala.UsarVozDoWindows(ligado);
            }),
            OpcaoDoMenuPeloControle(abertoPeloControle),
            Passos("Raio das listas", () => Opcoes.RaioDasListasDeProximidade,
                valor => Opcoes.RaioDasListasDeProximidade = valor, RaiosDasListasEmMetros, TextoDeDistancia.Metros),
            Passos("Limite das listas", () => Opcoes.LimiteDeItensNasListas,
                valor => Opcoes.LimiteDeItensNasListas = valor, LimitesDasListas, TextoDoLimite),
            Ligar("Detalhes nas listas", () => Opcoes.DetalharListasDeProximidade,
                ligado => Opcoes.DetalharListasDeProximidade = ligado),
            Passos("Detalhe do radar", () => Opcoes.Radar.Detalhe,
                valor => Opcoes.Radar.Detalhe = valor, DetalhesDoRadar, TextoDoDetalhe),
            Ligar("Radar só no caminho à frente", () => Opcoes.Radar.SoNaFrente,
                ligado => Opcoes.Radar.SoNaFrente = ligado),
            Ligar("Bipe das paredes a pé", () => Opcoes.Radar.BiparParedesAPe,
                ligado => Opcoes.Radar.BiparParedesAPe = ligado),
            Passos("Alcance do radar a pé", () => Opcoes.Radar.AlcanceAPe,
                valor => Opcoes.Radar.AlcanceAPe = valor, AlcancesDoRadarEmMetros, TextoDeDistancia.Metros),
            Passos("Volume geral dos bipes", () => Opcoes.VolumeGeralDosTons, valor =>
            {
                Opcoes.VolumeGeralDosTons = valor;
                Tons.VolumeGeral = valor;
            }, VolumesGeraisDosBipes, volume => Numeros.Porcentagem(volume, 1f)),
            Passos("Volume do radar", () => Opcoes.Radar.Volume,
                valor => Opcoes.Radar.Volume = valor, VolumesDoRadar, volume => Numeros.Porcentagem(volume, 1f)),
            Ligar("Curva a curva", () => Opcoes.NavegacaoCurvaACurva,
                ligado => Opcoes.NavegacaoCurvaACurva = ligado),
            ItemDeMenu.Comando("Atualizar o mod", atualizar, versaoAtual),
            Ligar("Procurar versão nova ao carregar", () => Opcoes.ProcurarAtualizacao,
                ligado => Opcoes.ProcurarAtualizacao = ligado));

        private static ItemDeMenu Ligar(string nome, Func<bool> ler, Action<bool> mudar,
            Func<string> lembrete = null)
        {
            return ItemDeMenu.Opcao(nome, ler, ligado =>
            {
                mudar(ligado);
                Opcoes.Salvar();
            }, lembrete);
        }

        private static ItemDeMenu Passos<T>(string nome, Func<T> ler, Action<T> mudar, T[] passos,
            Func<T, string> falar) where T : struct, IComparable<T>
        {
            return ItemDeMenu.Escolha(nome, ler, valor =>
            {
                mudar(valor);
                Opcoes.Salvar();
            }, passos, falar);
        }

        /// <summary>
        /// Desligado pelo próprio controle, o menu fecharia e não abriria mais: aí
        /// recusa e diz o motivo. Desligado pelo teclado, diz como ligar de novo.
        /// </summary>
        private static ItemDeMenu OpcaoDoMenuPeloControle(Func<bool> abertoPeloControle)
        {
            bool recusou = false;
            return ItemDeMenu.Opcao("Menu pelo controle", () => Opcoes.Controle.Ligado, ligado =>
            {
                recusou = !ligado && abertoPeloControle();
                if (recusou)
                    return;

                Opcoes.Controle.Ligado = ligado;
                Opcoes.Salvar();
            }, () =>
            {
                if (recusou)
                    return Texto.De("Pelo controle não desligo, senão ele não abre mais o menu. Desligue pelo teclado.");
                return Opcoes.Controle.Ligado
                    ? ""
                    : Texto.De("Pra ligar de novo, use o menu do mod pelo teclado, em Configurações.");
            });
        }

        private static string LembreteDoLeitorDeMenu() =>
            Opcoes.LeitorDeMenuECelular ? "" : Texto.De("O Esc volta a pausar o jogo, sem leitura.");

        private static string TextoDoLimite(int limite) => Texto.De("{0} itens", limite);

        /// <summary>Os números são os do Radar.Detalhe no gtaAcessivel.json.</summary>
        private static string TextoDoDetalhe(int detalhe)
        {
            switch (detalhe)
            {
                case 1:
                    return Texto.De("só quase encostando");
                case 2:
                    return Texto.De("a coisa mais perto");
                case 3:
                    return Texto.De("todas as zonas");
                default:
                    return detalhe.ToString(Idioma.Cultura);
            }
        }
    }
}

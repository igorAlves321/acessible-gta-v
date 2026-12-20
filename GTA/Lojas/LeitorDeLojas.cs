using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Lê o menu das lojas (Ammu-Nation, roupas e máscaras, barbeiro, tatuagem e
    /// Los Santos Customs): ao abrir, o título, a linha escolhida com o preço e o resto
    /// das colunas, a posição, a descrição e os botões com a tecla; depois, cada linha
    /// nova que o jogador escolhe, e a descrição quando ela muda ("Sem dinheiro").
    /// Uma tecla repete tudo.
    /// </summary>
    public partial class ModPrincipal
    {
        // O jogador anda de linha em linha com as setas: 100 ms responde na hora sem pesar o tick.
        private const int IntervaloDoMenuDaLojaMs = 100;

        private readonly Intervalo _olharMenuDaLoja = new Intervalo(IntervaloDoMenuDaLojaMs);
        private FotoDoMenuDaLoja _menuDaLoja;

        /// <summary>True enquanto uma loja mostra o menu. Aí o Esc é dela, e não abre o menu de pausa.</summary>
        private bool MenuDaLojaNaTela => _menuDaLoja != null;

        private void TickLeitorDeLojas()
        {
            if (!MemoriaDoMenuDaLoja.VersaoConhecidaDoJogo || !_olharMenuDaLoja.Passou(Relogio.Agora))
                return;

            FotoDoMenuDaLoja antes = _menuDaLoja;
            _menuDaLoja = MenuDaLojaVisivel() ? LeituraDoMenuDaLoja.Ler() : null;
            if (_menuDaLoja == null)
            {
                if (antes != null)
                    Log.Info("Menu de loja fechou.");
                return;
            }

            if (antes == null)
                Log.Info("Menu de loja abriu: " + _menuDaLoja.Titulo + " (" + _menuDaLoja.Total + " linhas).");

            if (_config.LerMenusDeLoja)
                FalarMudancaDoMenuDaLoja(antes, _menuDaLoja);
        }

        private static bool MenuDaLojaVisivel() =>
            MemoriaDoMenuDaLoja.Aberto && !MenuDePausaAberto && !Game.IsCutsceneActive && !Game.IsPaused;

        /// <summary>Fala só o que mudou: o menu todo ao abrir ou trocar de título, a linha ao andar, a descrição ao mudar.</summary>
        private static void FalarMudancaDoMenuDaLoja(FotoDoMenuDaLoja antes, FotoDoMenuDaLoja agora)
        {
            if (antes == null || antes.Titulo != agora.Titulo)
            {
                Fala.Pedir(TextoDoMenuDaLoja.Tudo(agora), PrioridadeDaFala.Critica);
                return;
            }

            bool outraLinha = antes.IndiceDaLinha != agora.IndiceDaLinha || antes.Total != agora.Total;
            bool linhaMudou = outraLinha || antes.Linha != agora.Linha;
            bool descricaoMudou = antes.Descricao != agora.Descricao;
            if (!linhaMudou && !descricaoMudou)
                return;

            string texto = linhaMudou
                ? TextoDoMenuDaLoja.Linha(agora, descricaoMudou)
                : agora.Descricao;
            if (!string.IsNullOrWhiteSpace(texto))
                Fala.Pedir(texto, PrioridadeDaFala.Critica);
        }

        private void RepetirMenuDaLoja()
        {
            if (!MemoriaDoMenuDaLoja.VersaoConhecidaDoJogo)
            {
                Fala.Pedir(Texto.De("Não sei ler os menus de loja nesta versão do jogo."));
                return;
            }

            if (!MenuDaLojaVisivel())
            {
                Fala.Pedir(Texto.De("Nenhum menu de loja agora."));
                return;
            }

            Fala.Pedir(TextoDoMenuDaLoja.Tudo(LeituraDoMenuDaLoja.Ler()), PrioridadeDaFala.Critica);
        }
    }
}

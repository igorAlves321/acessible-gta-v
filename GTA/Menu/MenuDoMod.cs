using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu do mod: NumPad 7 e 9 trocam de menu, 1 e 3 andam nos itens, e 2
    /// escolhe: executa um comando, ou acompanha um valor, que passa a ser falado
    /// sozinho quando muda. Pelo controle, quem chama é o MenuPeloControle.cs.
    /// Menu novo é uma linha em CriarMenus.
    /// </summary>
    public partial class ModPrincipal
    {
        // Tempo entre as falas dos itens acompanhados, pra velocidade não falar sem parar.
        private const int IntervaloDoAcompanhamentoMs = 3000;

        private readonly MenuFalado[] _menus;

        private readonly Acompanhamento _acompanhamento = new Acompanhamento();
        private readonly Intervalo _checagemDoAcompanhamento = new Intervalo(IntervaloDoAcompanhamentoMs);
        private readonly FiltroDeRepeticao _repeticaoDoEscolher = new FiltroDeRepeticao();
        private int _indiceDoMenu;

        private MenuFalado MenuAtual => _menus[_indiceDoMenu];

        private MenuFalado[] CriarMenus() => new[]
        {
            CriarMenuDeComandos(),
            MenuDoJogador.Criar(),
            MenuDoVeiculo.Criar(),
            MenuDoMundo.Criar(),
            MenuDaNavegacao.Criar(DestinoOuNulo),
            MenuDaAeronave.Criar(DestinoOuNulo),
            CriarMenuDoCombate(),
            CriarMenuDaVista(),
            MenuDosArredores.Criar(),
            MenuDaDirecao.Criar(() => _config, AlternarAssistenteDeDirecao, AlternarEncostar),
            CriarMenuDoPiloto(),
            CriarMenuDeVoos(),
            CriarMenuDoVooDePrecisao(),
            MenuDeTeleporte.Criar(TeleporteDoJogador, MarcadorSeguidoOuMaisPerto),
            CriarVeiculo.Menu,
            MenuDeFuncoes.Criar(Segurancas.UsaOVeiculo, Segurancas.EhSeguranca,
                () => _avisoDeProcurado.MudouPeloMenu(Game.GameTime), LevarCarroPraRua),
            MenuDasApelativas.Criar(AplicarAjudas),
            MenuDosExtras.Criar(_tumulto, _apagador, _incendios),
            new MenuDeConsumo(_consumo).Menu,
            MenuDosSegurancas.Criar(Segurancas),
            CriarMenuDasLegendas(),
            MenuDeConfiguracoes.Criar(() => _menuPeloControle, AtualizarOMod, ValorDaAtualizacao),
            CriarMenuDoIdioma(),
        };

        private void TrocarDeMenu(int passo)
        {
            _indiceDoMenu = Numeros.AndarEmCirculo(_indiceDoMenu, passo, _menus.Length);
            SomDeMenu(SonsDoJogo.MudarDeLado);
            Fala.Pedir(DescreverMenuAtual());
        }

        private string DescreverMenuAtual() =>
            Texto.De("Menu {0}.", MenuAtual.Titulo) + " " + MenuAtual.DescreverItemAtual();

        private void SomDeMenu(Action som)
        {
            if (_config.SonsDosMenus)
                som();
        }

        private void AndarNoMenu(int passo)
        {
            MenuAtual.Andar(passo);
            SomDeMenu(SonsDoJogo.Andar);
            Fala.Pedir(MenuAtual.DescreverItemAtual());
        }

        /// <summary>Comando é executado; valor passa a ser acompanhado, ou deixa de ser.</summary>
        private void EscolherItemDoMenu()
        {
            // Tecla segurada não pode criar dois veículos nem entrar e sair de um submenu.
            if (_repeticaoDoEscolher.EhRepeticao(Relogio.Agora))
                return;

            SomDeMenu(SonsDoJogo.Escolher);
            ItemDeMenu item = MenuAtual.ItemAtual;
            if (item.EhComando)
                item.Escolher();
            else
                AlternarAcompanhamento(item);
        }

        private void AlternarAcompanhamento(ItemDeMenu item)
        {
            bool comecou = _acompanhamento.Alternar(item);
            Fala.Pedir(comecou
                ? Texto.De("Acompanhando {0}.", item.Descrever())
                : Texto.De("Parei de acompanhar {0}.", item.Nome));
        }

        private void TickAcompanhamento()
        {
            if (Game.IsPaused || Game.IsLoading || MenuDePausaAberto
                || !_checagemDoAcompanhamento.Passou(Game.GameTime))
                return;

            foreach (string novidade in _acompanhamento.Novidades())
                Fala.Pedir(novidade + ".");
        }
    }
}

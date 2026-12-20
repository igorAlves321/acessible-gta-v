using System;
using System.Windows.Forms;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Leitor do menu de pausa.
    ///
    /// O pause de verdade do GTA V congela todos os scripts do Script Hook V,
    /// então um leitor que roda dentro do mod não consegue falar nada nele. Por
    /// isso o Esc, o P e o Start do controle abrem o mesmo menu de pausa do modo
    /// história sem o pause: o mod continua rodando e lê, e quem para o tempo do
    /// jogo é o MundoParado.
    ///
    /// O que é dito: abrir e fechar, a aba, a categoria, a opção com o valor, a
    /// tecla de cada comando e os avisos do jogo. Quem sabe ler tudo isso é a
    /// LeituraDoMenuDePausa; aqui fica abrir, fechar, conferir e os erros.
    /// </summary>
    public partial class ModPrincipal
    {
        // Controles do jogo (eControl) que o leitor desliga em certos momentos.
        private const int ControleEscPausa = 200;      // Esc abrindo o pause que congela os scripts
        private const int ControlePausa = 199;         // P ou Start do controle, abrindo o mesmo pause
        private const int ControleVoltarNoMenu = 202;  // voltar/cancelar dentro dos menus

        private static readonly int[] FechamOMenu = { ControleEscPausa, ControlePausa, ControleVoltarNoMenu };

        private const int EsperaEntreAberturasMs = 500;
        private const int EsperaParaAnunciarAberturaMs = 250;
        private const int EsperaDaGravacaoMs = 600;
        private const int MaximoDeErrosDoLeitorDeMenu = 10;

        /// <summary>
        /// True enquanto o menu de pausa está aberto pelo leitor (sem pausar).
        /// Recursos que falam ou tocam som sozinhos (radar, avisos) devem ficar
        /// quietos enquanto isso for true, pra não falar por cima do menu.
        /// </summary>
        public static bool MenuDePausaAberto { get; private set; }

        private bool _conferiuMenuAoCarregar;
        private bool _menuVisto;
        private bool _menuAnunciado;
        private int _menuAbertoEm;
        private int _ultimaAberturaDoMenuEm = -EsperaEntreAberturasMs;

        // Segura o "voltar" e o "pausar" enquanto a tecla que abriu o menu ainda está
        // apertada, senão ela mesma fecha o menu um frame depois de abrir.
        private bool _segurandoVoltar;
        private int _liberarVoltarEm;

        private readonly LeituraDoMenuDePausa _leituraDoMenu = new LeituraDoMenuDePausa(TextosDoJogoNaTela);
        private readonly AvisoDoJogo _avisoDoJogo = new AvisoDoJogo();
        private readonly MundoParado _mundo = new MundoParado();
        private readonly MudancasNoPerfil _mudancasNoPerfil = new MudancasNoPerfil();
        private bool _faltaConferirMenu;
        private int _conferirMenuEm;

        private int _errosDoLeitorDeMenu;
        private bool _leitorDeMenuDesligadoPorErro;

        private bool LeitorDeMenuLigado =>
            _config.LeitorDeMenuECelular && !_leitorDeMenuDesligadoPorErro;

        /// <summary>Esc: abre o menu de pausa sem pausar o jogo.</summary>
        private void AbrirMenuPeloEsc()
        {
            // Com o celular na mão, o Esc é dele: volta uma tela ou guarda o celular.
            // Na tela de falha também: lá ele é a opção de sair ou de dizer não. E no menu de loja, onde ele volta.
            if (!_celularAberto && !TelaDeFalhaNaTela && !MenuDaLojaNaTela)
                AbrirMenuDePausaSemPausar();
        }

        private void AbrirMenuDePausaSemPausar()
        {
            if (!LeitorDeMenuLigado || Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
                return;

            // O Windows repete a tecla segurada, e mais de um aperto pode chegar
            // no mesmo frame antes do menu aparecer.
            int agora = Relogio.Agora;
            if (agora - _ultimaAberturaDoMenuEm < EsperaEntreAberturasMs)
                return;

            _ultimaAberturaDoMenuEm = agora;
            _segurandoVoltar = true;
            _liberarVoltarEm = int.MaxValue;

            Function.Call(Hash.ACTIVATE_FRONTEND_MENU,
                Game.GenerateHash("FE_MENU_VERSION_SP_PAUSE"), false, -1);
            Log.Info("Leitor de menu: menu de pausa aberto sem pausar.");
        }

        /// <summary>
        /// True se a tecla é do menu aberto e não deve disparar ação do mod (ex.: as
        /// setas, que também mudam a velocidade do piloto automático).
        /// </summary>
        private bool ObservarTeclaNoMenu(KeyEventArgs e)
        {
            if (!LeitorDeMenuLigado || !_menuVisto)
                return false;

            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.A:
                case Keys.D:
                case Keys.W:
                case Keys.S:
                case Keys.Enter:
                case Keys.Back:
                case Keys.Escape:
                    return true;
                default:
                    return false;
            }
        }

        private void TickLeitorDeMenu()
        {
            if (!LeitorDeMenuLigado)
            {
                if (_menuVisto)
                    ZerarEstadoDoMenu();
                return;
            }

            try
            {
                AtualizarLeitorDeMenu();
            }
            catch (Exception ex)
            {
                RegistrarErroDoLeitorDeMenu(ex);
            }
        }

        private void AtualizarLeitorDeMenu()
        {
            // Tempo real: o do jogo para com o menu aberto.
            int agora = Relogio.Agora;
            bool ativo = Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE);
            if (FechouMenuDeAntesDoMod(ativo))
                return;

            // Com o menu fechado, o Esc do jogo fica desligado: quem abre o menu
            // é o mod, sem pausar. Só se o Esc for a tecla do mod e as teclas do
            // mod estiverem ligadas; senão o Esc volta a pausar normalmente.
            if (!ativo && _teclasLigadas && EscAbreOMenuPeloMod())
                TrocarPausaDoJogoPelaDoMod();

            SegurarTeclaQueAbriu(agora);

            FalarDoMenu(_avisoDoJogo.Atualizar());
            ConferirValoresGravados(agora);

            if (ativo && !_menuVisto)
            {
                ZerarEstadoDoMenu();
                _leituraDoMenu.Reiniciar();
                _mudancasNoPerfil.AnotarAoAbrir();
                _faltaConferirMenu = false;
                _menuVisto = true;
                _menuAbertoEm = agora;
            }
            else if (!ativo && _menuVisto)
            {
                bool falarFechado = _menuAnunciado;
                ZerarEstadoDoMenu();
                _faltaConferirMenu = true;
                _conferirMenuEm = agora + EsperaDaGravacaoMs;
                if (falarFechado)
                    FalarDoMenu(Texto.De("Menu fechado"));
                return;
            }

            if (!_menuVisto)
                return;

            // Se o jogo pausou de verdade (Alt+Tab), o mod nem roda; aqui só chega o menu
            // aberto pelo mod. Game.IsPaused não separa os dois: é true com qualquer menu.
            MenuDePausaAberto = true;
            if (_leituraDoMenu.PrecisaDoTempo(agora))
                _mundo.Soltar();
            else
                _mundo.Parar();

            _leituraDoMenu.DizerPosicao = _config.PosicaoNoMenuDePausa;
            string lido = _leituraDoMenu.Atualizar(agora);
            if (_menuAnunciado)
            {
                FalarDoMenu(lido);
                return;
            }

            // Espera o menu ficar de pé antes de anunciar, pra não dizer "aberto"
            // de um menu que fechou no mesmo instante.
            if (agora - _menuAbertoEm < EsperaParaAnunciarAberturaMs)
                return;

            _menuAnunciado = true;
            FalarDoMenu(Texto.De("Menu de pausa. {0}", _leituraDoMenu.AbaAtual));
        }

        /// <summary>
        /// Recarregado com o menu aberto (F11), o mod não tem como saber em que aba o
        /// jogador está, e diria a errada. Fecha, e o jogador abre de novo.
        /// </summary>
        private bool FechouMenuDeAntesDoMod(bool ativo)
        {
            if (_conferiuMenuAoCarregar)
                return false;

            _conferiuMenuAoCarregar = true;
            if (!ativo)
                return false;

            Function.Call(Hash.SET_FRONTEND_ACTIVE, false);
            FalarDoMenu(Texto.De("Menu fechado"));
            return true;
        }

        /// <summary>Quem navega quer ouvir a linha nova na hora, então ela corta a anterior.</summary>
        private static void FalarDoMenu(string texto)
        {
            if (texto != null)
                Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        /// <summary>O jogo grava ao fechar o menu. Se algum valor falado estava errado, diz o certo.</summary>
        private void ConferirValoresGravados(int agora)
        {
            if (!_faltaConferirMenu || agora < _conferirMenuEm)
                return;

            _faltaConferirMenu = false;
            foreach (string mudanca in _mudancasNoPerfil.Comparar())
                Log.Info("Perfil do jogo: o número " + mudanca + ".");

            foreach (string certa in _leituraDoMenu.Conferir())
            {
                Log.Erro("Leitor de menu: o valor falado não bateu com o gravado. " + certa + ".");
                Fala.Pedir(Texto.De("Atenção, o jogo gravou {0}.", certa), PrioridadeDaFala.Critica);
            }
        }

        private void TrocarPausaDoJogoPelaDoMod()
        {
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, ControleEscPausa, true);
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, ControlePausa, true);
            // Com o celular na mão, P e Start não abrem nada, como o Esc.
            if (!_celularAberto && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, ControlePausa))
                AbrirMenuDePausaSemPausar();
        }

        private bool EscAbreOMenuPeloMod() => _teclas.TeclaDe(Acoes.AbrirMenuDePausa) == Keys.Escape;

        private void SegurarTeclaQueAbriu(int agora)
        {
            if (!_segurandoVoltar)
                return;

            if (Game.IsKeyPressed(Keys.Escape) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, ControlePausa))
            {
                // Solta 150 ms depois da tecla subir, e nunca antes de 350 ms da abertura.
                _liberarVoltarEm = Math.Max(agora + 150, _ultimaAberturaDoMenuEm + 350);
            }
            else if (_liberarVoltarEm == int.MaxValue)
            {
                _liberarVoltarEm = Math.Max(agora, _ultimaAberturaDoMenuEm + 350);
            }

            if (agora >= _liberarVoltarEm)
            {
                _segurandoVoltar = false;
                return;
            }

            foreach (int controle in FechamOMenu)
            {
                Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, controle, true);
                Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, controle, true);
            }
        }

        private void ZerarEstadoDoMenu()
        {
            _menuVisto = false;
            _menuAnunciado = false;
            MenuDePausaAberto = false;
            _mundo.Soltar();
        }

        private void RegistrarErroDoLeitorDeMenu(Exception ex)
        {
            _errosDoLeitorDeMenu++;
            Log.Erro("Erro no leitor de menu e celular.", ex);

            if (_errosDoLeitorDeMenu == 1)
                Fala.Pedir(Texto.De("Erro no leitor de menu."), PrioridadeDaFala.Critica);

            if (_errosDoLeitorDeMenu >= MaximoDeErrosDoLeitorDeMenu && !_leitorDeMenuDesligadoPorErro)
            {
                _leitorDeMenuDesligadoPorErro = true;
                ZerarEstadoDoMenu();
                Fala.Pedir(Texto.De("Leitor de menu e celular desligado por erro. Veja o log."), PrioridadeDaFala.Critica);
            }
        }
    }
}

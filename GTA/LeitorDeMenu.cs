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
    /// isso o Esc abre o mesmo menu de pausa do modo história sem pausar o jogo:
    /// o mod continua rodando e lê. O P continua abrindo o pause normal.
    ///
    /// O que é dito:
    /// - Abrir e fechar o menu.
    /// - O nome da aba, ao trocar de aba com as setas ou A e D na barra de abas.
    /// - "Item desconhecido" ao mudar de opção dentro de uma aba. O jogo não
    ///   entrega o texto da opção, e o nome de cada uma ainda não está mapeado.
    ///   Melhor dizer que não sabe do que chutar. Cada opção visitada vai pro
    ///   log com os números do jogo, pra montar essa tabela depois.
    /// </summary>
    public partial class ModPrincipal
    {
        // Abas do menu de pausa do modo história, na ordem em que aparecem na tela.
        // O menu sempre abre na primeira (Mapa). Cada aba tem a chave do texto do
        // jogo, pra o nome sair no idioma em que o jogo está, e um nome reserva
        // em português pra quando o jogo não tiver o texto.
        private static readonly string[,] AbasDoMenuDePausa =
        {
            { "PM_SCR_MAP", "Mapa" },
            { "PM_SCR_BRF", "Resumo" },
            { "PM_SCR_STA", "Estatísticas" },
            { "PM_SCR_SET", "Configurações" },
            { "PM_SCR_GAM", "Jogo" },
            { "PM_SCR_ONL", "Online" },
            { "PM_SCR_FRI", "Amigos" },
            { "PM_SCR_GAL", "Galeria" },
            { "PM_SCR_STO", "Loja" },
            { "PM_SCR_RPL", "Rockstar Editor" },
        };

        // Nomes já traduzidos pelo jogo, preenchidos na primeira vez que o menu abre.
        private static string[] _nomesDasAbas;

        // Controles do jogo (eControl) que o leitor desliga em certos momentos.
        private const int ControleEscPausa = 200;      // Esc abrindo o pause que congela os scripts
        private const int ControleVoltarNoMenu = 202;  // voltar/cancelar dentro dos menus

        private const int EsperaEntreAberturasMs = 500;
        private const int EsperaParaAnunciarAberturaMs = 250;
        private const int MaximoDeErrosDoLeitorDeMenu = 10;

        /// <summary>
        /// True enquanto o menu de pausa está aberto pelo leitor (sem pausar).
        /// Recursos que falam ou tocam som sozinhos (radar, avisos) devem ficar
        /// quietos enquanto isso for true, pra não falar por cima do menu.
        /// </summary>
        public static bool MenuDePausaAberto { get; private set; }

        private bool _menuVisto;
        private bool _menuAnunciado;
        private int _menuAbertoEm;
        private int _ultimaAberturaDoMenuEm = int.MinValue;

        // Segura o "voltar" enquanto o Esc que abriu o menu ainda está apertado,
        // senão o próprio Esc fecha o menu um frame depois de abrir.
        private bool _segurandoVoltar;
        private int _liberarVoltarEm;

        // Profundidade no menu: 0 = barra de abas. Contada pelas teclas, porque
        // o jogo não diz em que aba você está.
        private int _profundidadeNoMenu;
        private int _abaAtual;

        // Opção focada, como o jogo informa (menu e item). Só fala quando o par
        // fica igual por dois frames, pra não ler valores de transição.
        private int _menuFocado = int.MinValue;
        private int _itemFocado = int.MinValue;
        private int _menuCandidato = int.MinValue;
        private int _itemCandidato = int.MinValue;

        private int _errosDoLeitorDeMenu;
        private bool _leitorDeMenuDesligadoPorErro;

        private bool LeitorDeMenuLigado =>
            _config.LeitorDeMenuECelular && !_leitorDeMenuDesligadoPorErro;

        /// <summary>Esc: abre o menu de pausa sem pausar o jogo.</summary>
        private void AbrirMenuDePausaSemPausar()
        {
            if (!LeitorDeMenuLigado)
                return;

            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE))
                return;

            // O Windows repete a tecla segurada, e mais de um aperto pode chegar
            // no mesmo frame antes do menu aparecer.
            int agora = Game.GameTime;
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
        /// Chamado em toda tecla apertada, antes das ações do mod. Anota as
        /// teclas de navegação enquanto o menu está aberto. Devolve true se a
        /// tecla é do menu e não deve disparar ação do mod (ex.: as setas, que
        /// também mudam a velocidade do piloto automático).
        /// </summary>
        private bool ObservarTeclaNoMenu(KeyEventArgs e)
        {
            if (!LeitorDeMenuLigado || !_menuVisto)
                return false;

            try
            {
                switch (e.KeyCode)
                {
                    case Keys.Left:
                    case Keys.A:
                        MudarDeAba(-1);
                        return true;

                    case Keys.Right:
                    case Keys.D:
                        MudarDeAba(+1);
                        return true;

                    case Keys.Up:
                    case Keys.Down:
                    case Keys.W:
                    case Keys.S:
                        return true;

                    case Keys.Enter:
                        // Na dúvida, conta como se tivesse entrado: errar pra mais
                        // fundo deixa as setas quietas, errar pra cima faria o mod
                        // falar um nome de aba errado.
                        _profundidadeNoMenu++;
                        return true;

                    case Keys.Back:
                    case Keys.Escape:
                        if (_segurandoVoltar)
                            return true;
                        if (_profundidadeNoMenu > 0)
                        {
                            _profundidadeNoMenu--;
                            if (_profundidadeNoMenu == 0)
                                Fala.Pedir(NomeDaAba(_abaAtual) + ", aba");
                        }
                        return true;
                }
            }
            catch (Exception ex)
            {
                RegistrarErroDoLeitorDeMenu(ex);
            }

            return false;
        }

        private void MudarDeAba(int direcao)
        {
            if (_profundidadeNoMenu != 0)
                return;

            int total = AbasDoMenuDePausa.GetLength(0);
            _abaAtual = ((_abaAtual + direcao) % total + total) % total;
            Fala.Pedir(NomeDaAba(_abaAtual) + ", aba");
        }

        private static string NomeDaAba(int indice)
        {
            if (indice < 0 || indice >= AbasDoMenuDePausa.GetLength(0))
                return "Aba desconhecida";

            if (_nomesDasAbas == null)
                CarregarNomesDasAbas();

            return _nomesDasAbas[indice];
        }

        /// <summary>
        /// Pede ao jogo o nome de cada aba, no idioma do jogo. Se o jogo não
        /// tiver o texto, usa o nome reserva e anota no log qual chave faltou.
        /// </summary>
        private static void CarregarNomesDasAbas()
        {
            int total = AbasDoMenuDePausa.GetLength(0);
            var nomes = new string[total];
            for (int i = 0; i < total; i++)
            {
                string chave = AbasDoMenuDePausa[i, 0];
                string doJogo = TextoDoJogo(chave);
                if (doJogo == null)
                    Log.Info("Leitor de menu: o jogo não tem o texto " + chave + "; usando \"" + AbasDoMenuDePausa[i, 1] + "\".");
                nomes[i] = doJogo ?? AbasDoMenuDePausa[i, 1];
            }

            _nomesDasAbas = nomes;
        }

        /// <summary>Texto do jogo para uma chave, ou null se o jogo não tiver.</summary>
        private static string TextoDoJogo(string chave)
        {
            string texto = Game.GetLocalizedString(chave);
            if (string.IsNullOrWhiteSpace(texto) || texto == chave || texto == "NULL")
                return null;

            // Os textos do menu vêm em maiúsculas ("CONFIGURAÇÕES"); o leitor
            // de tela soletra ou grita. Deixa só a primeira letra maiúscula.
            texto = texto.Trim();
            if (texto == texto.ToUpper(PtBr))
                texto = texto.Substring(0, 1) + texto.Substring(1).ToLower(PtBr);

            return texto;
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
            int agora = Game.GameTime;
            bool ativo = Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE);

            // Com o menu fechado, o Esc do jogo fica desligado: quem abre o menu
            // é o mod, sem pausar. Só se o Esc for a tecla do mod e as teclas do
            // mod estiverem ligadas; senão o Esc volta a pausar normalmente.
            if (!ativo && _teclasLigadas && EscAbreOMenuPeloMod())
                Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, ControleEscPausa, true);

            SegurarVoltarDoEscQueAbriu(agora);

            if (ativo && !_menuVisto)
            {
                _menuVisto = true;
                _menuAnunciado = false;
                _menuAbertoEm = agora;
                _profundidadeNoMenu = 0;
                _abaAtual = 0;
                _menuFocado = _itemFocado = int.MinValue;
                _menuCandidato = _itemCandidato = int.MinValue;
            }
            else if (!ativo && _menuVisto)
            {
                bool falarFechado = _menuAnunciado;
                ZerarEstadoDoMenu();
                if (falarFechado)
                    Fala.Pedir("Menu fechado");
                return;
            }

            if (!_menuVisto)
                return;

            // Com o P o jogo pausa de verdade e o mod nem roda; aqui só chega o
            // menu aberto pelo Esc do mod.
            MenuDePausaAberto = !Game.IsPaused;

            // Espera o menu ficar de pé antes de anunciar, pra não dizer "aberto"
            // de um menu que fechou no mesmo instante.
            if (!_menuAnunciado && agora - _menuAbertoEm >= EsperaParaAnunciarAberturaMs)
            {
                _menuAnunciado = true;
                Fala.Pedir("Menu de pausa. " + NomeDaAba(0) + ", aba");
            }

            LerOpcaoFocada();
        }

        private void LerOpcaoFocada()
        {
            var ultimoMenu = new OutputArgument();
            var menuFocado = new OutputArgument();
            var itemFocado = new OutputArgument();
            Function.Call(Hash.GET_MENU_LAYOUT_CHANGED_EVENT_DETAILS, ultimoMenu, menuFocado, itemFocado);
            int menu = menuFocado.GetResult<int>();
            int item = itemFocado.GetResult<int>();

            if (menu == _menuFocado && item == _itemFocado)
                return;

            if (menu != _menuCandidato || item != _itemCandidato)
            {
                _menuCandidato = menu;
                _itemCandidato = item;
                return;
            }

            bool primeiraLeitura = _menuFocado == int.MinValue;
            _menuFocado = menu;
            _itemFocado = item;
            Log.Info($"Leitor de menu: foco em menu={menu} item={item} aba={_abaAtual} profundidade={_profundidadeNoMenu}");

            // O primeiro valor é o que já estava focado ao abrir, e menu -1 é
            // transição. Item negativo é um cabeçalho, não uma opção.
            if (primeiraLeitura || menu < 0 || item < 0)
                return;

            if (_profundidadeNoMenu > 0 && _menuAnunciado)
                Fala.Pedir("Item desconhecido");
        }

        private bool EscAbreOMenuPeloMod()
        {
            return _config.Teclas.TryGetValue(Acoes.AbrirMenuDePausa, out string texto)
                && Teclas.TentarLer(texto, out Keys tecla)
                && tecla == Keys.Escape;
        }

        private void SegurarVoltarDoEscQueAbriu(int agora)
        {
            if (!_segurandoVoltar)
                return;

            if (Game.IsKeyPressed(Keys.Escape))
            {
                // Solta 150 ms depois do Esc subir, e nunca antes de 350 ms da abertura.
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

            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, ControleVoltarNoMenu, true);
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 2, ControleVoltarNoMenu, true);
        }

        private void ZerarEstadoDoMenu()
        {
            _menuVisto = false;
            _menuAnunciado = false;
            _profundidadeNoMenu = 0;
            _abaAtual = 0;
            _menuFocado = _itemFocado = int.MinValue;
            _menuCandidato = _itemCandidato = int.MinValue;
            MenuDePausaAberto = false;
        }

        private void RegistrarErroDoLeitorDeMenu(Exception ex)
        {
            _errosDoLeitorDeMenu++;
            Log.Erro("Erro no leitor de menu e celular.", ex);

            if (_errosDoLeitorDeMenu == 1)
                Fala.Pedir("Erro no leitor de menu.", PrioridadeDaFala.Critica);

            if (_errosDoLeitorDeMenu >= MaximoDeErrosDoLeitorDeMenu && !_leitorDeMenuDesligadoPorErro)
            {
                _leitorDeMenuDesligadoPorErro = true;
                ZerarEstadoDoMenu();
                Fala.Pedir("Leitor de menu e celular desligado por erro. Veja o log.", PrioridadeDaFala.Critica);
            }
        }
    }
}

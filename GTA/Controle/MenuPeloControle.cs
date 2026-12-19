using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O menu do mod pelo controle. Segurar R3 e apertar R1 abre e fecha. Aberto, o
    /// direcional anda (cima e baixo nos itens, lados nos menus), A escolhe e B fecha.
    /// Quem chega a tudo por aqui é o menu "Comandos", que tem o que no teclado é tecla.
    ///
    /// Aberto, ele nunca pode ser esquecido: um A pra correr escolheria um item. Por isso
    /// fecha, falando, quando o jogador passa pro teclado ou quando o jogo assume.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int GrupoDosMenus = 2;

        // Um esbarrão no mouse conta como teclado por um instante, e não é pra fechar.
        private const int TecladoDeVerdadeMs = 1500;

        private const string MenuFechado = "Menu do mod fechado.";

        private readonly Persistencia _passouProTeclado = new Persistencia();
        private AtalhoDoControle _atalhoDoControle;
        private bool _menuPeloControle;
        private bool _explicouOControle;

        // Depois de fechar, o botão ainda apertado não pode chegar no jogo: o B daria um soco.
        private bool _esperandoSoltarOControle;

        /// <summary>Com um atalho que não dá pra entender, avisa e usa o padrão.</summary>
        private void LerAtalhoDoControle()
        {
            _atalhoDoControle = AtalhoDoControle.Ler(_config.Controle.Atalho);
            if (_atalhoDoControle != null)
                return;

            Log.Erro("Atalho do controle inválido: \"" + _config.Controle.Atalho + "\".");
            Fala.Pedir(Texto.De("Atalho do controle inválido. Usando {0}.", AtalhoDoControle.Padrao), PrioridadeDaFala.Critica);
            _atalhoDoControle = AtalhoDoControle.Ler(AtalhoDoControle.Padrao);
        }

        private void TickMenuPeloControle()
        {
            // Os botões do controle têm par no teclado, que já tem as teclas dele.
            bool noTeclado = Function.Call<bool>(Hash.IS_USING_KEYBOARD_AND_MOUSE, GrupoDosMenus);
            bool largou = _passouProTeclado.Durou(noTeclado, Relogio.Agora, TecladoDeVerdadeMs);
            if (_menuPeloControle && (largou || !_config.Controle.Ligado))
                FecharMenuPeloControle(Texto.De(MenuFechado));
            if (noTeclado || !_config.Controle.Ligado)
                return;

            bool atalho = _atalhoDoControle.Apertou();

            // No menu de pausa, o direcional é dele.
            if (_menuVisto)
            {
                _menuPeloControle = false;
                return;
            }

            if (_menuPeloControle)
                UsarMenuPeloControle(atalho);
            else if (atalho)
                AbrirMenuPeloControle();

            _esperandoSoltarOControle &= _atalhoDoControle.AlgumSegurado || ControlesDoMenu.SegurandoVoltar();
            if (_menuPeloControle || _esperandoSoltarOControle)
                SoMovimento.NesteFrame();
            _atalhoDoControle.ReservarOsOutros();
        }

        private void AbrirMenuPeloControle()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir()
                ?? (CelularNaMao() ? Texto.De("Guarde o celular primeiro.") : null);
            if (motivo != null)
            {
                FalarDoMenu(motivo);
                return;
            }

            _menuPeloControle = true;
            string ajuda = _explicouOControle ? string.Empty : " " + Texto.De("Direcional anda, A escolhe, B fecha.");
            _explicouOControle = true;
            SomDeMenu(SonsDoJogo.Escolher);
            FalarDoMenu(DescreverMenuAtual() + ajuda);
        }

        private void UsarMenuPeloControle(bool atalho)
        {
            // Uma ligação que chega usa os mesmos botões, e quem fala dela é o leitor do celular.
            if (CelularNaMao())
            {
                FecharMenuPeloControle(null);
                return;
            }

            // Numa cena, o A e o B são do jogo.
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                FecharMenuPeloControle(Texto.De(MenuFechado) + " " + motivo);
                return;
            }

            if (atalho || ControlesDoMenu.Voltou())
            {
                FecharMenuPeloControle(Texto.De(MenuFechado));
                return;
            }

            int lado = ControlesDoMenu.Lado();
            int vertical = ControlesDoMenu.Vertical();
            if (lado != 0)
                Responder(Acoes.ProximoMenu, () => TrocarDeMenu(lado));
            else if (vertical != 0)
                Responder(Acoes.ProximoItem, () => AndarNoMenu(vertical));
            else if (ControlesDoMenu.Confirmou())
                EscolherPeloControle();
        }

        private void EscolherPeloControle()
        {
            // O controle não repete botão segurado: cada aperto é um toque novo.
            SoltarTeclas();
            Responder(Acoes.EscolherItem, EscolherItemDoMenu);
        }

        private void FecharMenuPeloControle(string fala)
        {
            _menuPeloControle = false;
            _esperandoSoltarOControle = true;
            if (fala == null)
                return;

            SomDeMenu(SonsDoJogo.Voltar);
            FalarDoMenu(fala);
        }
    }
}

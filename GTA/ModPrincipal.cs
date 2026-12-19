using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O script do mod. O Script Hook V .NET cria esta classe sozinho quando o
    /// jogo carrega os scripts.
    ///
    /// É uma classe parcial: este arquivo tem só o ciclo de vida (iniciar, tick,
    /// teclas, encerrar), e cada recurso fica no seu próprio arquivo, como
    /// Localizacao.cs, continuando a mesma classe.
    /// </summary>
    public partial class ModPrincipal : Script
    {
        private readonly Dictionary<string, Action> _recursoPorAcao;
        private Configuracao _config;
        private Teclas _teclas;
        private bool _teclasLigadas = true;
        private bool _anunciado;

        public ModPrincipal()
        {
            Log.Limpar();
            Log.Info("Iniciando o GTA Acessível.");

            CarregarConfiguracao();
            _sondasDeParede = SondasDeParede();
            _recursoPorAcao = LigarAcoes();
            _menus = CriarMenus();
            Fala.Iniciar(_config.UsarSapiSeNaoHouverLeitor);

            Tick += AoTick;
            KeyDown += AoApertarTecla;
            KeyUp += (s, e) => _repeticaoDoEscolher.Soltou();
            Aborted += AoEncerrar;
        }

        private void AoTick(object sender, EventArgs e)
        {
            try
            {
                // Espera a tela de carregamento acabar antes de anunciar.
                if (!_anunciado && !Game.IsLoading && Game.Player.Character.Exists())
                {
                    _anunciado = true;
                    if (_config.AnunciarAoCarregar)
                        Fala.Pedir("GTA Acessível carregado. Modo história.");
                }

                // Recursos que rodam todo frame entram aqui.
                if (_anunciado)
                {
                    TickProtecaoOnline();
                    TickPilotoAutomatico();
                    TickMarcadores();
                    TickAssistenteDeDirecao();
                    TickCurvaACurva();
                    TickLeitorDeMenu();
                    TickLeitorDeCelular();
                    TickRadar();
                    // Antes do combate: quem virou contra o jogador sai do tumulto antes de contar como inimigo.
                    TickExtras();
                    TickCombate();
                    TickArredores();
                    TickAcompanhamento();
                    TickFuncoes();
                }
            }
            catch (Exception ex)
            {
                Log.Erro("Erro no tick.", ex);
            }
            finally
            {
                // Toda fala pedida neste frame sai de uma vez, aqui.
                Fala.Despachar();
            }
        }

        private void AoApertarTecla(object sender, KeyEventArgs e)
        {
            // Com o menu de pausa aberto, as teclas de navegação são do menu.
            if (ObservarTeclaNoMenu(e))
                return;

            string acao = _teclas.AcaoDe(e);
            if (acao == null)
                return;

            if (!_teclasLigadas && acao != Acoes.LigarDesligarTeclas)
                return;

            try
            {
                if (_recursoPorAcao.TryGetValue(acao, out Action executar))
                    executar();
            }
            catch (Exception ex)
            {
                Log.Erro("Erro na ação " + acao + ".", ex);
                Fala.Pedir("Erro ao executar " + acao + ".", PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Liga cada ação ao recurso que cuida dela. Ação nova é uma linha aqui.</summary>
        private Dictionary<string, Action> LigarAcoes() => new Dictionary<string, Action>
        {
            [Acoes.FalarLocalizacao] = FalarLocalizacao,
            [Acoes.FalarDataEHora] = FalarDataEHora,
            [Acoes.ListarVeiculos] = ListarVeiculosProximos,
            [Acoes.ListarPortas] = ListarPortasProximas,
            [Acoes.ListarPessoas] = ListarPessoasProximas,
            [Acoes.ListarObjetos] = ListarObjetosProximos,
            [Acoes.AlternarPilotoAutomatico] = AlternarPilotoAutomatico,
            [Acoes.AumentarVelocidadeDoPiloto] = AumentarVelocidadeDoPiloto,
            [Acoes.DiminuirVelocidadeDoPiloto] = DiminuirVelocidadeDoPiloto,
            [Acoes.AumentarAltitudeDoPiloto] = AumentarAltitudeDoPiloto,
            [Acoes.DiminuirAltitudeDoPiloto] = DiminuirAltitudeDoPiloto,
            [Acoes.ProximoMarcador] = () => PercorrerMarcadores(1),
            [Acoes.MarcadorAnterior] = () => PercorrerMarcadores(-1),
            [Acoes.DirecaoERastreamento] = DirecaoERastreamento,
            [Acoes.AlternarAssistenteDeDirecao] = AlternarAssistenteDeDirecao,
            [Acoes.AbrirMenuDePausa] = AbrirMenuDePausaSemPausar,
            [Acoes.ConsultarRadar] = ApertouConsultaDoRadar,
            [Acoes.LigarDesligarRadar] = LigarDesligarRadar,
            [Acoes.MenuAnterior] = () => TrocarDeMenu(-1),
            [Acoes.ProximoMenu] = () => TrocarDeMenu(1),
            [Acoes.ItemAnterior] = () => AndarNoMenu(-1),
            [Acoes.ProximoItem] = () => AndarNoMenu(1),
            [Acoes.EscolherItem] = EscolherItemDoMenu,
            [Acoes.LigarDesligarTeclas] = LigarDesligarTeclas,
            [Acoes.RecarregarConfiguracao] = RecarregarConfiguracao,
        };

        private void LigarDesligarTeclas()
        {
            _teclasLigadas = !_teclasLigadas;
            Fala.Pedir(_teclasLigadas ? "Teclas do mod ligadas." : "Teclas do mod desligadas.");
        }

        private void RecarregarConfiguracao()
        {
            CarregarConfiguracao();
            ReiniciarCurvaACurva();
            Fala.Pedir("Configuração recarregada.");
        }

        private void CarregarConfiguracao()
        {
            _config = Configuracao.Carregar();
            Configuracao.Atual = _config;
            _teclas = new Teclas(_config);
        }

        private void AoEncerrar(object sender, EventArgs e)
        {
            Log.Info("Encerrando o GTA Acessível.");
            EncerrarFuncoes();
            EncerrarExtras();
            Sons.PararTodos();
            Tons.Encerrar();
            Fala.Encerrar();
        }
    }
}

using System;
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
        private Configuracao _config;
        private Teclas _teclas;
        private bool _teclasLigadas = true;
        private bool _anunciado;

        public ModPrincipal()
        {
            Log.Limpar();
            Log.Info("Iniciando o GTA Acessível.");

            _config = Configuracao.Carregar();
            _teclas = new Teclas(_config);
            Fala.Iniciar(_config.UsarSapiSeNaoHouverLeitor);

            Tick += AoTick;
            KeyDown += AoApertarTecla;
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
                ExecutarAcao(acao);
            }
            catch (Exception ex)
            {
                Log.Erro("Erro na ação " + acao + ".", ex);
                Fala.Pedir("Erro ao executar " + acao + ".", PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Liga cada ação ao recurso que cuida dela.</summary>
        private void ExecutarAcao(string acao)
        {
            switch (acao)
            {
                case Acoes.FalarLocalizacao:
                    FalarLocalizacao();
                    break;

                case Acoes.FalarDataEHora:
                    FalarDataEHora();
                    break;

                case Acoes.ListarVeiculos:
                    ListarVeiculosProximos();
                    break;

                case Acoes.ListarPortas:
                    ListarPortasProximas();
                    break;

                case Acoes.ListarPessoas:
                    ListarPessoasProximas();
                    break;

                case Acoes.ListarObjetos:
                    ListarObjetosProximos();
                    break;

                case Acoes.AlternarPilotoAutomatico:
                    AlternarPilotoAutomatico();
                    break;

                case Acoes.AumentarVelocidadeDoPiloto:
                    AumentarVelocidadeDoPiloto();
                    break;

                case Acoes.DiminuirVelocidadeDoPiloto:
                    DiminuirVelocidadeDoPiloto();
                    break;

                case Acoes.ProximoMarcador:
                    PercorrerMarcadores(1);
                    break;

                case Acoes.MarcadorAnterior:
                    PercorrerMarcadores(-1);
                    break;

                case Acoes.DirecaoERastreamento:
                    DirecaoERastreamento();
                    break;

                case Acoes.AlternarAssistenteDeDirecao:
                    AlternarAssistenteDeDirecao();
                    break;

                case Acoes.AbrirMenuDePausa:
                    AbrirMenuDePausaSemPausar();
                    break;

                case Acoes.ConsultarRadar:
                    ApertouConsultaDoRadar();
                    break;

                case Acoes.LigarDesligarRadar:
                    LigarDesligarRadar();
                    break;

                case Acoes.LigarDesligarTeclas:
                    _teclasLigadas = !_teclasLigadas;
                    Fala.Pedir(_teclasLigadas ? "Teclas do mod ligadas." : "Teclas do mod desligadas.");
                    break;

                case Acoes.RecarregarConfiguracao:
                    _config = Configuracao.Carregar();
                    _teclas = new Teclas(_config);
                    ReiniciarCurvaACurva();
                    Fala.Pedir("Configuração recarregada.");
                    break;
            }
        }

        private void AoEncerrar(object sender, EventArgs e)
        {
            Log.Info("Encerrando o GTA Acessível.");
            Sons.PararTodos();
            EncerrarMarcadores();
            Tons.Encerrar();
            Fala.Encerrar();
        }
    }
}

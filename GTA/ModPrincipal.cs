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
        private readonly ParteDoTick[] _partesDoTick;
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
            _partesDoTick = CriarPartesDoTick();
            _menus = CriarMenus();
            Fala.Iniciar(_config.UsarSapiSeNaoHouverLeitor);

            Tick += AoTick;
            KeyDown += AoApertarTecla;
            KeyUp += AoSoltarTecla;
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

                if (_anunciado)
                {
                    foreach (ParteDoTick parte in _partesDoTick)
                        parte.Rodar();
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

        /// <summary>Recursos que rodam todo frame, na ordem. Recurso novo é uma linha aqui.</summary>
        private ParteDoTick[] CriarPartesDoTick() => new[]
        {
            new ParteDoTick("no aviso do Online", TickProtecaoOnline),
            new ParteDoTick("no piloto automático", TickPilotoAutomatico),
            new ParteDoTick("no bipe do alvo", TickMarcadores),
            new ParteDoTick("no assistente de direção", TickAssistenteDeDirecao),
            new ParteDoTick("na navegação curva a curva", TickCurvaACurva),
            new ParteDoTick("no leitor de menu", TickLeitorDeMenu),
            new ParteDoTick("no leitor de celular", TickLeitorDeCelular),
            new ParteDoTick("no radar", TickRadar),

            // Antes do combate: quem virou contra o jogador sai do tumulto antes de contar como inimigo.
            new ParteDoTick("nos extras", TickExtras),
            new ParteDoTick("no combate", TickCombate),
            new ParteDoTick("nos avisos a pé", TickArredores),
            new ParteDoTick("no acompanhamento do menu", TickAcompanhamento),
            new ParteDoTick("no teleporte ou ao criar veículo", TickFuncoes),
            new ParteDoTick("nos seguranças", TickSegurancas),
        };

        private void AoSoltarTecla(object sender, KeyEventArgs e)
        {
            _repeticaoDoEscolher.Soltou();
            _repeticaoDoPiloto.Soltou();
        }

        private void AoApertarTecla(object sender, KeyEventArgs e)
        {
            // Com o menu de pausa aberto, as teclas de navegação são do menu.
            if (ObservarTeclaNoMenu(e))
            {
                Fala.LiberarInterrupcao();
                return;
            }

            string acao = _teclas.AcaoDe(e);
            if (acao == null)
                return;

            if (!_teclasLigadas && acao != Acoes.LigarDesligarTeclas)
                return;

            try
            {
                if (_recursoPorAcao.TryGetValue(acao, out Action executar))
                    Fala.ResponderTecla(executar);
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
            if (!CarregarConfiguracao())
                return;

            ReiniciarCurvaACurva();
            Fala.Pedir("Configuração recarregada.");
        }

        /// <summary>False se o arquivo está com erro: fala, e fica com a configuração de antes ou com a padrão.</summary>
        private bool CarregarConfiguracao()
        {
            Configuracao lida = Configuracao.Carregar(out string erro);
            bool primeiraVez = _config == null;
            if (erro == null || primeiraVez)
            {
                _config = lida;
                Configuracao.Atual = _config;
                _teclas = new Teclas(_config);
            }

            if (erro != null)
                Fala.Pedir(erro + (primeiraVez ? " Usando os valores padrão." : " Continuo com a configuração de antes."),
                    PrioridadeDaFala.Critica);
            return erro == null;
        }

        private void AoEncerrar(object sender, EventArgs e)
        {
            Log.Info("Encerrando o GTA Acessível.");
            EncerrarPiloto();
            EncerrarFuncoes();
            EncerrarExtras();
            EncerrarSegurancas();
            Sons.PararTodos();
            Tons.Encerrar();
            Fala.Encerrar();
        }
    }
}

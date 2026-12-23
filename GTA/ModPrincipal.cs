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
            DiarioDoPiloto.Limpar();
            Log.Info("Iniciando o GTA Acessível.");

            Idioma.CodigoDoJogo = CodigoDoIdiomaDoJogo;
            CarregarConfiguracao();
            _sondasDeParede = SondasDeParede();
            _recursoPorAcao = LigarAcoes();
            _jeitosDeIr = CriarJeitosDeIr();
            CarregarFichasDeMissao();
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
                    ConferirIdiomaDoJogo();
                    if (_config.AnunciarAoCarregar)
                        Fala.Pedir(Texto.De("GTA Acessível carregado. Modo história."));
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
            new ParteDoTick("no atualizador", TickAtualizador),

            // Antes dos que desligam controles do jogo.
            new ParteDoTick("no menu pelo controle", TickMenuPeloControle),
            new ParteDoTick("no leitor do piloto", TickLeitorDoPiloto),
            new ParteDoTick("ao ver se o alvo foge", TickFugitivo),
            new ParteDoTick("no piloto automático", TickPilotoAutomatico),
            new ParteDoTick("na dica de fugir da polícia", TickDicaDeFuga),
            new ParteDoTick("ao descer do carro e seguir a pé", TickTerminarAPe),
            new ParteDoTick("ao esperar quem vai junto no carro", TickEsperarPassageiro),
            new ParteDoTick("ao se proteger", TickSeProteger),
            new ParteDoTick("ao destravar a proteção", TickDestravarProtecao),
            new ParteDoTick("ao se proteger sozinho", TickProtegerSozinho),
            new ParteDoTick("no bipe do alvo", TickMarcadores),
            new ParteDoTick("ao seguir o destino do mapa", TickDestinoDoMapa),
            new ParteDoTick("no guia de manobra", TickGuiaDeManobra),
            new ParteDoTick("no assistente de direção", TickAssistenteDeDirecao),
            new ParteDoTick("na gravação da direção", TickGravacaoDaDirecao),
            new ParteDoTick("no aviso de água e queda dirigindo", TickChaoNoCaminho),
            new ParteDoTick("na navegação curva a curva", TickCurvaACurva),
            new ParteDoTick("no leitor de menu", TickLeitorDeMenu),
            new ParteDoTick("ao guardar os textos do Resumo", TickHistoricoDoResumo),
            // Antes da descrição pelos dados: ela fica quieta quando a cena tem audiodescrição escrita.
            new ParteDoTick("na audiodescrição das cenas", TickAudiodescricao),
            // Antes das legendas: a descrição da cena sai antes da primeira fala dela.
            new ParteDoTick("na descrição das cenas", TickDescricaoDeCena),
            new ParteDoTick("na leitura das legendas", TickLeitorDeLegendas),
            new ParteDoTick("na leitura das ajudas", TickLeitorDeAjudas),
            new ParteDoTick("ao dizer onde fica o objetivo", TickRumoDoObjetivo),
            new ParteDoTick("ao procurar um destino novo da missão", TickDestinoNovo),
            new ParteDoTick("ao marcar o destino do jogo", TickDestinoDaHistoria),
            new ParteDoTick("nos avisos de fim de missão", TickAvisosDeFim),
            new ParteDoTick("no tempo que falta", TickCronometro),
            new ParteDoTick("na tela de falha", TickTelaDeFalha),
            new ParteDoTick("no menu de loja", TickLeitorDeLojas),
            new ParteDoTick("na roda de personagens", TickTrocaDePersonagem),
            new ParteDoTick("no leitor de celular", TickLeitorDeCelular),
            new ParteDoTick("no radar", TickRadar),
            new ParteDoTick("na vista da câmera", TickVista),
            new ParteDoTick("no eco dos analógicos", TickEcoDosAnalogicos),
            new ParteDoTick("no aviso de minigame", TickMinigames),

            // Antes do combate: quem virou contra o jogador sai do tumulto antes de contar como inimigo.
            new ParteDoTick("nos extras", TickExtras),
            new ParteDoTick("no combate", TickCombate),
            new ParteDoTick("no aviso de quem te vê", TickFurtividade),
            new ParteDoTick("no guia debaixo d'água", TickGuiaNaAgua),
            new ParteDoTick("nos avisos a pé", TickArredores),
            new ParteDoTick("nos avisos de rua, bairro e rumo", TickAvisosDoMundo),
            new ParteDoTick("no acompanhamento do menu", TickAcompanhamento),
            new ParteDoTick("no teleporte ou ao criar veículo", TickFuncoes),
            new ParteDoTick("nos seguranças", TickSegurancas),
            new ParteDoTick("nos voos", TickVoos),
            new ParteDoTick("no voo de precisão", TickVooDePrecisao),
        };

        private void AoSoltarTecla(object sender, KeyEventArgs e)
        {
            SoltarTeclas();
        }

        private void SoltarTeclas()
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

            if (_recursoPorAcao.TryGetValue(acao, out Action executar))
                Responder(acao, executar);
        }

        /// <summary>Roda o que o jogador pediu, por tecla ou pelo controle. Erro vira fala e log, toda vez.</summary>
        private static void Responder(string acao, Action executar)
        {
            try
            {
                Fala.ResponderTecla(executar);
            }
            catch (Exception ex)
            {
                Log.Erro("Erro na ação " + acao + ".", ex);
                Fala.Pedir(Texto.De("Erro ao executar {0}.", acao), PrioridadeDaFala.Critica);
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
            [Acoes.AbrirMenuDePausa] = AbrirMenuPeloEsc,
            [Acoes.ConsultarRadar] = ApertouConsultaDoRadar,
            [Acoes.LigarDesligarRadar] = LigarDesligarRadar,
            [Acoes.MenuAnterior] = () => TrocarDeMenu(-1),
            [Acoes.ProximoMenu] = () => TrocarDeMenu(1),
            [Acoes.ItemAnterior] = () => AndarNoMenu(-1),
            [Acoes.ProximoItem] = () => AndarNoMenu(1),
            [Acoes.EscolherItem] = EscolherItemDoMenu,
            [Acoes.LigarDesligarTeclas] = LigarDesligarTeclas,
            [Acoes.RecarregarConfiguracao] = RecarregarConfiguracao,
            [Acoes.AlternarLeituraDeLegendas] = AlternarLeituraDeLegendas,
            [Acoes.LevarCarroPraRua] = LevarCarroPraRua,
            [Acoes.OndeFicaOObjetivo] = FalarOndeFicaOObjetivo,
            [Acoes.RepetirTelaDeFalha] = TelaDeFalhaOuMinigame,
            [Acoes.QuemTeVe] = FurtividadeNaTecla,
            [Acoes.TempoQueFalta] = FalarTempoQueFalta,
            [Acoes.SeguirDeLonge] = AlternarSeguirDeLonge,
            [Acoes.GuiaDeManobra] = AlternarGuiaDeManobra,
            [Acoes.VistaOuSituacao] = VistaOuSituacao,
            [Acoes.ManobraDeVooOuAlvoDaMira] = ManobraDeVooOuAlvoDaMira,
            [Acoes.MenuDaLojaOuAlvoDaManobra] = MenuDaLojaOuAlvoDaManobra,
            [Acoes.OQueEstaNaVista] = ApertouTeclaDaVista,
            [Acoes.SituacaoOuTonsDeVoo] = SituacaoOuTonsDeVoo,
            [Acoes.GuiaNaAgua] = GuiaNaAguaNaTecla,
            [Acoes.ManobraDeVooDePrecisao] = ManobraDeVooDePrecisao,
            [Acoes.TrocarAlvoDaMira] = TrocarAlvoDaMira,
            [Acoes.RepetirMenuDaLoja] = RepetirMenuDaLoja,
            [Acoes.TrocarAlvoDaManobra] = TrocarAlvoDaManobra,
            [Acoes.ExplicarMinigame] = ExplicarMinigame,
            [Acoes.AlternarEcoDosAnalogicos] = AlternarEcoDosAnalogicos,
        };

        private void LigarDesligarTeclas()
        {
            _teclasLigadas = !_teclasLigadas;
            Fala.Pedir(_teclasLigadas ? Texto.De("Teclas do mod ligadas.") : Texto.De("Teclas do mod desligadas."));
        }

        private void RecarregarConfiguracao()
        {
            bool vozDoWindowsAntes = _config.UsarSapiSeNaoHouverLeitor;
            if (!CarregarConfiguracao())
                return;

            ReiniciarCurvaACurva();
            if (_config.UsarSapiSeNaoHouverLeitor != vozDoWindowsAntes)
                Fala.UsarVozDoWindows(_config.UsarSapiSeNaoHouverLeitor);
            Fala.Pedir(Texto.De("Configuração recarregada."));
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
                Tons.VolumeGeral = _config.VolumeGeralDosTons;
                if (!AplicarIdioma(_config.Idioma))
                    Fala.Pedir(Texto.De("Idioma {0} não encontrado.", _config.Idioma), PrioridadeDaFala.Critica);
                _teclas = new Teclas(_config);
                AvisarTeclasInvalidas();
                LerAtalhoDoControle();
            }

            if (erro != null)
                Fala.Pedir(Texto.De(erro) + " " + (primeiraVez
                    ? Texto.De("Usando os valores padrão.")
                    : Texto.De("Continuo com a configuração de antes.")), PrioridadeDaFala.Critica);
            return erro == null;
        }

        /// <summary>Uma ação sem tecla por erro no arquivo some calada: o jogador precisa saber.</summary>
        private void AvisarTeclasInvalidas()
        {
            if (_teclas.Recusadas.Count > 0)
                Fala.Pedir(Texto.De("Tecla inválida no gtaAcessivel.json: {0}. Veja o log.", string.Join(", ", _teclas.Recusadas)),
                    PrioridadeDaFala.Critica);
        }

        private void AoEncerrar(object sender, EventArgs e)
        {
            Log.Info("Encerrando o GTA Acessível.");
            Limpeza.Tentar("a pausa do mundo", _mundo.Soltar);
            Limpeza.Tentar("a espera da cena", SoltarCena);
            EncerrarPiloto();
            Limpeza.Tentar("a mira em amigo", DevolverMiraEmAmigo);
            Limpeza.Tentar("a tela do celular", SoltarTelaDoCelular);
            EncerrarFuncoes();
            EncerrarExtras();
            Limpeza.Tentar("os seguranças", EncerrarSegurancas);
            Limpeza.Tentar("as ajudas do combate", EncerrarAjudas);
            EncerrarVoos();
            Limpeza.Tentar("a vibração do controle", PararVibracaoDaDirecao);
            Limpeza.Tentar("os sons", Sons.PararTodos);
            Limpeza.Tentar("a voz gravada", VozGravada.Parar);
            Tons.Encerrar();
            Fala.Encerrar();
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GtaAcessivel
{
    /// <summary>
    /// Configuração do mod, em Documentos\Rockstar Games\GTA V\ModSettings\gtaAcessivel.json.
    /// Se o arquivo não existir, é criado com os valores padrão.
    /// </summary>
    public class Configuracao
    {
        /// <summary>A configuração em uso, pros menus, que são criados antes de ela ser lida.</summary>
        public static Configuracao Atual { get; set; }

        /// <summary>Idioma da fala: "Automatico" (o do jogo, ou o do Windows se o mod não tem o do jogo) ou o nome de um arquivo da pasta lang ("pt", "en", "es").</summary>
        public string Idioma { get; set; } = GtaAcessivel.Idioma.Automatico;

        /// <summary>Usa a voz do Windows (SAPI) se nenhum leitor de tela estiver aberto.</summary>
        public bool UsarSapiSeNaoHouverLeitor { get; set; } = true;

        /// <summary>Fala uma mensagem quando o mod termina de carregar.</summary>
        public bool AnunciarAoCarregar { get; set; } = true;

        /// <summary>Uns 30 segundos depois de carregar, procura versão nova no GitHub e avisa se tiver.</summary>
        public bool ProcurarAtualizacao { get; set; } = true;

        /// <summary>
        /// Volume de todos os bipes do mod juntos, de 0 a 1. Multiplica o volume
        /// de cada recurso, pra baixar tudo por igual sem mexer em um por um.
        /// </summary>
        public float VolumeGeralDosTons { get; set; } = 1f;

        /// <summary>Raio, em metros, das listas do que tem por perto (NumPad 4, 5, 6 e 8).</summary>
        public float RaioDasListasDeProximidade { get; set; } = 25f;

        /// <summary>Quantos itens cada lista lê no máximo. O resto é contado ("e mais 3").</summary>
        public int LimiteDeItensNasListas { get; set; } = 10;

        /// <summary>Nas listas, diz o que pessoas e veículos estão fazendo e se a porta está aberta.</summary>
        public bool DetalharListasDeProximidade { get; set; } = false;

        /// <summary>
        /// Assistente de direção: "Desligado", "Assistivo" (avisa e freia antes de bater) ou "Completo" (também segura a faixa e a velocidade).
        /// Vem no Completo pra quem chega dirigir sem ajustar nada; o volante continua respondendo ao jogador.
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public ModoDoAssistente ModoDoAssistenteDeDirecao { get; set; } = ModoDoAssistente.Completo;

        /// <summary>Toca os tons de aviso do assistente de direção. Não mexe na fala.</summary>
        public bool TonsDoAssistenteDeDirecao { get; set; } = true;

        /// <summary>Volume dos tons do assistente, de 0 a 1.</summary>
        public float VolumeDosTonsDoAssistente { get; set; } = 0.5f;

        /// <summary>Parado e colado num obstáculo à frente, o assistente não deixa acelerar.</summary>
        public bool SegurarAceleradorColadoEmObstaculo { get; set; } = true;

        /// <summary>Avisos sobre a rua e ajustes do modo Completo do assistente.</summary>
        public ConfiguracaoDaDirecao Direcao { get; set; } = new ConfiguracaoDaDirecao();

        /// <summary>Criar veículo e o veículo em que você está.</summary>
        public ConfiguracaoDosVeiculos Veiculo { get; set; } = new ConfiguracaoDosVeiculos();

        /// <summary>Dirigindo com o bipe do alvo ligado, fala as curvas da rota do GPS do jogo.</summary>
        public bool NavegacaoCurvaACurva { get; set; } = true;

        /// <summary>
        /// Leitor do menu de pausa e do celular: o Esc abre o menu de pausa sem
        /// pausar e o mod lê o menu e o celular. Desligado, o Esc volta a pausar.
        /// </summary>
        public bool LeitorDeMenuECelular { get; set; } = true;

        /// <summary>No menu de pausa, diz a posição da categoria na lista ("Áudio, 4 de 12").</summary>
        public bool PosicaoNoMenuDePausa { get; set; } = true;

        /// <summary>Lê o menu das lojas (armas, roupas, máscaras, barbeiro, tatuagem e oficina) ao abrir e a cada linha.</summary>
        public bool LerMenusDeLoja { get; set; } = true;

        /// <summary>Leitura das legendas do jogo.</summary>
        public ConfiguracaoDasLegendas Legendas { get; set; } = new ConfiguracaoDasLegendas();

        /// <summary>Toca os sons de navegar do jogo ao andar no menu do mod.</summary>
        public bool SonsDosMenus { get; set; } = true;

        /// <summary>O menu do mod pelo controle.</summary>
        public ConfiguracaoDoControle Controle { get; set; } = new ConfiguracaoDoControle();

        /// <summary>Radar de bipes (obstáculos em volta).</summary>
        public ConfiguracaoDoRadar Radar { get; set; } = new ConfiguracaoDoRadar();

        /// <summary>Inimigos por perto, mira, sons de acerto e munição.</summary>
        public ConfiguracaoDoCombate Combate { get; set; } = new ConfiguracaoDoCombate();

        /// <summary>Avisos de perigos e coisas úteis a pé.</summary>
        public ConfiguracaoDosArredores Arredores { get; set; } = new ConfiguracaoDosArredores();

        /// <summary>Avisos de rua, bairro e rumo novos, de área restrita e de procurado.</summary>
        public ConfiguracaoDosAvisosDoMundo AvisosDoMundo { get; set; } = new ConfiguracaoDosAvisosDoMundo();

        /// <summary>Aviso de fogo.</summary>
        public ConfiguracaoDosExtras Extras { get; set; } = new ConfiguracaoDosExtras();

        /// <summary>Seguranças e mordomo.</summary>
        public ConfiguracaoDosSegurancas Segurancas { get; set; } = new ConfiguracaoDosSegurancas();

        /// <summary>Achar coisas pela vista: o guia até o alvo nas câmeras de olhar.</summary>
        public ConfiguracaoDaVista Vista { get; set; } = new ConfiguracaoDaVista();

        /// <summary>Voos de avião e táxi de helicóptero.</summary>
        public ConfiguracaoDosVoos Voos { get; set; } = new ConfiguracaoDosVoos();

        /// <summary>
        /// Tecla de cada ação. O valor é o nome da tecla do Windows Forms
        /// (ex.: "NumPad0", "F9", "L"), com Ctrl, Shift ou Alt opcionais
        /// separados por "+" (ex.: "Ctrl+NumPad0").
        /// </summary>
        public Dictionary<string, string> Teclas { get; set; } = new Dictionary<string, string>
        {
            [Acoes.FalarLocalizacao] = "NumPad0",
            [Acoes.FalarDataEHora] = "Ctrl+NumPad0",
            [Acoes.LigarDesligarTeclas] = "Ctrl+NumPad2",
            [Acoes.RecarregarConfiguracao] = "Ctrl+Shift+NumPad0",
            [Acoes.ListarVeiculos] = "NumPad4",
            [Acoes.ListarPortas] = "NumPad5",
            [Acoes.ListarPessoas] = "NumPad6",
            [Acoes.ListarObjetos] = "NumPad8",
            [Acoes.AlternarPilotoAutomatico] = "Multiply",
            [Acoes.AumentarVelocidadeDoPiloto] = "Right",
            [Acoes.DiminuirVelocidadeDoPiloto] = "Left",
            [Acoes.AumentarAltitudeDoPiloto] = "Up",
            [Acoes.DiminuirAltitudeDoPiloto] = "Down",
            [Acoes.ProximoMarcador] = "Add",
            [Acoes.MarcadorAnterior] = "Subtract",
            [Acoes.DirecaoERastreamento] = "Decimal",
            [Acoes.AlternarAssistenteDeDirecao] = "Ctrl+Multiply",
            [Acoes.AbrirMenuDePausa] = "Escape",
            [Acoes.ConsultarRadar] = "Divide",
            [Acoes.LigarDesligarRadar] = "Ctrl+Divide",
            [Acoes.MenuAnterior] = "NumPad7",
            [Acoes.ProximoMenu] = "NumPad9",
            [Acoes.ItemAnterior] = "NumPad1",
            [Acoes.ProximoItem] = "NumPad3",
            [Acoes.EscolherItem] = "NumPad2",
            [Acoes.AlternarLeituraDeLegendas] = "Ctrl+NumPad5",
            [Acoes.LevarCarroPraRua] = "Ctrl+NumPad4",
            [Acoes.OndeFicaOObjetivo] = "Ctrl+Decimal",
            [Acoes.RepetirTelaDeFalha] = "Ctrl+NumPad1",
            [Acoes.VistaOuSituacao] = "Ctrl+NumPad8",
            [Acoes.ManobraDeVooOuAlvoDaMira] = "Ctrl+NumPad9",
            [Acoes.MenuDaLojaOuAlvoDaManobra] = "Ctrl+Subtract",
            [Acoes.QuemTeVe] = "Ctrl+NumPad6",
            [Acoes.TempoQueFalta] = "Ctrl+NumPad3",
            [Acoes.SeguirDeLonge] = "Ctrl+NumPad7",
            [Acoes.GuiaDeManobra] = "Ctrl+Add",
        };

        /// <param name="erro">
        /// O que falar se o arquivo existe mas não deu pra ler, ou null. Vem em português,
        /// porque o idioma só é conhecido depois de ler a configuração.
        /// </param>
        public static Configuracao Carregar(out string erro)
        {
            erro = null;
            var padrao = new Configuracao();
            string arquivo = Caminhos.ArquivoDeConfiguracao;

            try
            {
                if (!File.Exists(arquivo))
                {
                    padrao.Salvar();
                    Log.Info("Configuração criada com os valores padrão em " + arquivo);
                    return padrao;
                }

                var lida = JsonConvert.DeserializeObject<Configuracao>(File.ReadAllText(arquivo)) ?? padrao;
                if (lida.Radar == null)
                    lida.Radar = new ConfiguracaoDoRadar();
                if (lida.Combate == null)
                    lida.Combate = new ConfiguracaoDoCombate();
                if (lida.Arredores == null)
                    lida.Arredores = new ConfiguracaoDosArredores();
                if (lida.AvisosDoMundo == null)
                    lida.AvisosDoMundo = new ConfiguracaoDosAvisosDoMundo();
                if (lida.Extras == null)
                    lida.Extras = new ConfiguracaoDosExtras();
                if (lida.Direcao == null)
                    lida.Direcao = new ConfiguracaoDaDirecao();
                if (lida.Veiculo == null)
                    lida.Veiculo = new ConfiguracaoDosVeiculos();
                if (lida.Segurancas == null)
                    lida.Segurancas = new ConfiguracaoDosSegurancas();
                if (lida.Voos == null)
                    lida.Voos = new ConfiguracaoDosVoos();
                if (lida.Legendas == null)
                    lida.Legendas = new ConfiguracaoDasLegendas();
                if (lida.Vista == null)
                    lida.Vista = new ConfiguracaoDaVista();

                if (lida.Controle == null)
                    lida.Controle = new ConfiguracaoDoControle();

                if (lida.Teclas == null)
                    lida.Teclas = new Dictionary<string, string>();

                // Ações novas ganham a tecla padrão mesmo em arquivos antigos.
                foreach (var par in padrao.Teclas)
                {
                    if (!lida.Teclas.ContainsKey(par.Key))
                        lida.Teclas[par.Key] = par.Value;
                }

                return lida;
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra ler " + arquivo + ".", ex);
                erro = GuardarCopiaComErro(arquivo)
                    ? "Erro no arquivo de configuração. Guardei uma cópia dele."
                    : "Erro no arquivo de configuração.";
                return padrao;
            }
        }

        /// <summary>A próxima opção mudada no menu grava por cima do arquivo: sem a cópia, o jogador perderia os ajustes.</summary>
        private static bool GuardarCopiaComErro(string arquivo)
        {
            try
            {
                File.Copy(arquivo, arquivo + ".erro", true);
                Log.Info("Cópia do arquivo com erro em " + arquivo + ".erro");
                return true;
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra copiar o arquivo com erro.", ex);
                return false;
            }
        }

        public void Salvar()
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                File.WriteAllText(Caminhos.ArquivoDeConfiguracao,
                    JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra salvar a configuração.", ex);
                Fala.Pedir(Texto.De("Não deu pra salvar a configuração. Veja o log."), PrioridadeDaFala.Critica);
            }
        }
    }

    /// <summary>Nomes das ações, os mesmos usados no arquivo de configuração.</summary>
    public static class Acoes
    {
        public const string FalarLocalizacao = "FalarLocalizacao";
        public const string FalarDataEHora = "FalarDataEHora";
        public const string LigarDesligarTeclas = "LigarDesligarTeclas";
        public const string RecarregarConfiguracao = "RecarregarConfiguracao";
        public const string ListarVeiculos = "ListarVeiculos";
        public const string ListarPortas = "ListarPortas";
        public const string ListarPessoas = "ListarPessoas";
        public const string ListarObjetos = "ListarObjetos";
        public const string AlternarPilotoAutomatico = "AlternarPilotoAutomatico";
        public const string AumentarVelocidadeDoPiloto = "AumentarVelocidadeDoPiloto";
        public const string DiminuirVelocidadeDoPiloto = "DiminuirVelocidadeDoPiloto";
        public const string AumentarAltitudeDoPiloto = "AumentarAltitudeDoPiloto";
        public const string DiminuirAltitudeDoPiloto = "DiminuirAltitudeDoPiloto";
        public const string ProximoMarcador = "ProximoMarcador";
        public const string MarcadorAnterior = "MarcadorAnterior";
        public const string DirecaoERastreamento = "DirecaoERastreamento";
        public const string AlternarAssistenteDeDirecao = "AlternarAssistenteDeDirecao";
        public const string AbrirMenuDePausa = "AbrirMenuDePausa";
        public const string ConsultarRadar = "ConsultarRadar";
        public const string LigarDesligarRadar = "LigarDesligarRadar";
        public const string MenuAnterior = "MenuAnterior";
        public const string ProximoMenu = "ProximoMenu";
        public const string ItemAnterior = "ItemAnterior";
        public const string ProximoItem = "ProximoItem";
        public const string EscolherItem = "EscolherItem";
        public const string AlternarLeituraDeLegendas = "AlternarLeituraDeLegendas";
        public const string LevarCarroPraRua = "LevarCarroPraRua";
        public const string OndeFicaOObjetivo = "OndeFicaOObjetivo";
        /// <summary>Repete a tela de falha; numa missão com minigame, explica o minigame (TeclasPorSituacao).</summary>
        public const string RepetirTelaDeFalha = "RepetirTelaDeFalha";
        public const string QuemTeVe = "QuemTeVe";
        public const string TempoQueFalta = "TempoQueFalta";
        public const string SeguirDeLonge = "SeguirDeLonge";
        public const string GuiaDeManobra = "GuiaDeManobra";

        // Teclas que mudam com a situação (TeclasPorSituacao).
        public const string VistaOuSituacao = "VistaOuSituacao";
        public const string ManobraDeVooOuAlvoDaMira = "ManobraDeVooOuAlvoDaMira";
        public const string MenuDaLojaOuAlvoDaManobra = "MenuDaLojaOuAlvoDaManobra";

        // Sem tecla padrão: cada uma já está numa tecla que muda com a situação.
        // Servem pra quem quiser uma tecla só pra ela.
        public const string OQueEstaNaVista = "OQueEstaNaVista";
        public const string SituacaoOuTonsDeVoo = "SituacaoOuTonsDeVoo";
        public const string GuiaNaAgua = "GuiaNaAgua";
        public const string ManobraDeVooDePrecisao = "ManobraDeVooDePrecisao";
        public const string TrocarAlvoDaMira = "TrocarAlvoDaMira";
        public const string RepetirMenuDaLoja = "RepetirMenuDaLoja";
        public const string TrocarAlvoDaManobra = "TrocarAlvoDaManobra";
        public const string ExplicarMinigame = "ExplicarMinigame";
        public const string AlternarEcoDosAnalogicos = "AlternarEcoDosAnalogicos";
    }
}

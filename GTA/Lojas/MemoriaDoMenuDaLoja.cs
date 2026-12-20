using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O que um pedaço de texto do menu traz dentro de si: outro texto, um número, um ícone.</summary>
    internal enum TipoDaParte
    {
        Nada = 0,
        Chave = 1,
        Inteiro = 2,
        Decimal = 3,
        Icone = 4,
        Literal = 5,
        ChaveSolta = 6,
        LiteralDoJogador = 7,
        ChaveSubstituta = 8,
        LiteralDeGrupo = 9,
    }

    /// <summary>O que cada coluna do menu mostra.</summary>
    internal enum TipoDaColuna
    {
        Nada = 0,
        Texto = 1,
        Inteiro = 2,
        Decimal = 3,
        Icone = 4,
        Espaco = 5,
    }

    /// <summary>
    /// O menu comum das lojas do jogo (Ammu-Nation, roupas e máscaras, barbeiro,
    /// tatuagem e Los Santos Customs). Ele mora numa área só da memória, que as lojas
    /// preenchem linha por linha e desenham a cada frame. Os lugares vieram de
    /// github.com/calamity-inc/GTA-V-Decompiled-Scripts (gunclub_shop.c, clothes_shop_sp.c,
    /// carmod_shop.c, hairdo_shop_sp.c e tattoo_shop.c, 1.73-3889.0) e valem só pra essa versão.
    /// </summary>
    internal static class MemoriaDoMenuDaLoja
    {
        private const int VersaoConhecida = 3889;

        private const int Menu = 24569;

        // Textos soltos (nomes, ou textos já prontos) que o menu põe numa lista à parte.
        private const int Literais = 2697637;

        // Título: a chave, quantas partes ela tem, o tipo de cada uma e o valor delas por tipo.
        private const int CampoDoTitulo = 1;
        private const int CampoDosTiposDoTitulo = 5;
        private const int CampoDosInteirosDoTitulo = 10;
        private const int CampoDosDecimaisDoTitulo = 14;
        private const int CampoDasCasasDoTitulo = 18;
        private const int CampoDasChavesDoTitulo = 22;
        private const int CampoDosLiteraisDoTitulo = 41;
        private const int CampoDoTotalDePartesDoTitulo = 74;

        // As células: a chave, se está disponível, os tipos das partes e os valores por tipo.
        private const int CampoDasChaves = 79;
        private const int CampoDisponivel = 1616;
        private const int CampoDosTiposDasPartes = 2387;
        private const int CampoDosInteiros = 4469;
        private const int CampoDosDecimais = 4726;
        private const int CampoDasCasas = 4855;
        private const int CampoDosIcones = 4984;

        // A descrição embaixo do menu, igual ao título, e um segundo texto sem partes.
        private const int CampoDaDescricao = 5241;
        private const int CampoDaSegundaDescricao = 5247;
        private const int CampoDosTiposDaDescricao = 5253;
        private const int CampoDosInteirosDaDescricao = 5258;
        private const int CampoDosDecimaisDaDescricao = 5262;
        private const int CampoDasCasasDaDescricao = 5266;
        private const int CampoDosTextosDaDescricao = 5270;
        private const int CampoDoTotalDePartesDaDescricao = 5319;
        private const int CampoDoTempoDaDescricao = 5323;
        private const int DescricaoEscondida = -1;

        // Os botões de instrução: quantos, a chave, um número pra lacuna dela e o controle.
        private const int CampoDoTotalDeBotoes = 5326;
        private const int CampoDasChavesDosBotoes = 5553;
        private const int CampoDosNumerosDosBotoes = 5610;
        private const int CampoDosControlesDosBotoes = 5625;

        // As colunas: o tipo de cada uma e se a linha escolhida mostra setas pros lados nela.
        private const int CampoDosTiposDasColunas = 5659;
        private const int CampoDasSetasDaColuna = 5678;
        private const int CampoDasColunasDaLinha = 5692;

        private const int CampoDaUltimaLinha = 5821;
        private const int CampoDoTotalDeTextos = 5823;
        private const int CampoDoTotalDeColunas = 5829;

        // Os scripts que carregaram o menu pra desenhar. Vazio quando nenhuma loja está com ele aberto.
        private const int CampoDosDonos = 6324;
        private const int TotalDeDonos = 6;

        // Com a lista enxuta ligada, o jogo só guarda as linhas que aparecem, e onde começa cada célula.
        private const int CampoDaListaEnxuta = 6332;
        private const int CampoDasLinhasNaTela = 8865;
        private const int CampoDoComecoDosTextos = 8881;
        private const int CampoDoComecoDosInteiros = 8922;
        private const int CampoDoComecoDosDecimais = 8963;
        private const int CampoDoComecoDosIcones = 9004;
        private const int CampoDoComecoDosLiterais = 9045;
        private const int CampoDasLinhasVisiveis = 6335;

        private const int CampoDaLinhaEscolhida = 6342;

        // Sem a moldura, o jogo desenha só as linhas: sem título, descrição nem botões.
        private const int CampoDaMoldura = 6331;

        // A contagem que o jogo mostra no título ("3/12"): uma que a loja dá, ou a dele quando a lista não cabe na tela.
        private const int CampoDaContagemDaLoja = 6338;
        private const int CampoDaPosicaoDaLoja = 6339;
        private const int CampoDoTotalDaLoja = 6340;
        private const int CampoDoTotalDeLinhas = 6334;
        private const int CampoDoTotalMostrado = 6336;
        private const int CampoDaPosicaoMostrada = 6337;
        private const int CampoDasLinhasQueCabem = 5828;
        private const int CampoDasSetas = 6477;

        // Tamanho de cada item nas listas, em casas da memória do script.
        private const int TamanhoDaChaveCurta = 4;
        private const int TamanhoDaChave = 6;
        private const int TamanhoDoLiteral = 16;
        private const int TamanhoDosTiposDasPartes = 5;

        public const int MaximoDeLinhas = 128;
        public const int MaximoDeTextos = 256;
        public const int MaximoDeColunas = 5;
        public const int MaximoDePartes = 4;
        public const int MaximoDeBotoes = 14;
        public const int MaximoDeLinhasNaTela = 15;

        // O botão que usa um grupo de controles (setas, analógico) em vez de um controle só.
        public const int ControleDeGrupo = 402;

        // Um botão com essa chave é a segunda tecla do botão de antes ("Q ou E").
        public const string ChaveDoMesmoBotao = "PREV";

        public static bool VersaoConhecidaDoJogo => MemoriaDoJogo.Versao == VersaoConhecida;

        /// <summary>True se alguma loja carregou o menu pra desenhar e já pôs linhas nele.</summary>
        public static bool Aberto
        {
            get
            {
                if (TotalDeTextos <= 0 || TotalDeTextos > MaximoDeTextos)
                    return false;

                for (int i = 0; i < TotalDeDonos; i++)
                {
                    if (Campo(CampoDosDonos).GetArrayItem(i, 1).Inteiro() != 0)
                        return true;
                }

                return false;
            }
        }

        public static string ChaveDoTitulo => Campo(CampoDoTitulo).Texto() ?? "";

        public static int TotalDePartesDoTitulo => Campo(CampoDoTotalDePartesDoTitulo).Inteiro();

        public static TipoDaParte TipoDaParteDoTitulo(int i) => (TipoDaParte)Item(CampoDosTiposDoTitulo, i);

        public static int InteiroDoTitulo(int i) => Item(CampoDosInteirosDoTitulo, i);

        public static float DecimalDoTitulo(int i) => Campo(CampoDosDecimaisDoTitulo).GetArrayItem(i, 1).Read<float>();

        public static int CasasDoTitulo(int i) => Item(CampoDasCasasDoTitulo, i);

        public static string ChaveDoTituloNaParte(int i) => Campo(CampoDasChavesDoTitulo).GetArrayItem(i, TamanhoDaChave).Texto() ?? "";

        public static string LiteralDoTitulo(int i) => Campo(CampoDosLiteraisDoTitulo).GetArrayItem(i, TamanhoDoLiteral).Texto() ?? "";

        public static int UltimaLinha => Campo(CampoDaUltimaLinha).Inteiro();

        public static int TotalDeTextos => Campo(CampoDoTotalDeTextos).Inteiro();

        public static int TotalDeColunas => Campo(CampoDoTotalDeColunas).Inteiro();

        public static int LinhaEscolhida => Campo(CampoDaLinhaEscolhida).Inteiro();

        public static bool ComMoldura => Campo(CampoDaMoldura).Inteiro() != 0;

        /// <summary>
        /// A posição e o total que o jogo mostra no título, ou false se ele não mostra.
        /// Quando mostra, é melhor que contar as linhas: ele pula cabeçalhos e linhas escondidas.
        /// </summary>
        public static bool ContagemNaTela(out int posicao, out int total)
        {
            if (Campo(CampoDaContagemDaLoja).Inteiro() != 0)
            {
                posicao = Campo(CampoDaPosicaoDaLoja).Inteiro();
                total = Campo(CampoDoTotalDaLoja).Inteiro();
            }
            else if (Campo(CampoDoTotalDeLinhas).Inteiro() > Campo(CampoDasLinhasQueCabem).Inteiro()
                && Campo(CampoDaPosicaoMostrada).Inteiro() != 0)
            {
                posicao = Campo(CampoDaPosicaoMostrada).Inteiro();
                total = Campo(CampoDoTotalMostrado).Inteiro();
            }
            else
            {
                posicao = total = 0;
            }

            return posicao > 0 && total >= posicao;
        }

        public static bool ListaEnxuta => Campo(CampoDaListaEnxuta).Inteiro() != 0;

        public static int LinhasVisiveis => Campo(CampoDasLinhasVisiveis).Inteiro();

        public static int LinhaNaTela(int posicao) => Item(CampoDasLinhasNaTela, posicao);

        /// <summary>Onde começa cada tipo de valor da célula, na lista enxuta: textos, inteiros, decimais, ícones e literais.</summary>
        public static int[] ComecoNaTela(int posicao, int coluna)
        {
            int indice = posicao * TotalDeColunas + coluna;
            return new[]
            {
                Item(CampoDoComecoDosTextos, indice),
                Item(CampoDoComecoDosInteiros, indice),
                Item(CampoDoComecoDosDecimais, indice),
                Item(CampoDoComecoDosIcones, indice),
                Item(CampoDoComecoDosLiterais, indice),
            };
        }

        public static TipoDaColuna TipoDaColunaNoMenu(int coluna) => (TipoDaColuna)Item(CampoDosTiposDasColunas, coluna);

        /// <summary>True se a coluna mostra setas pros lados na linha escolhida: dá pra mudar o valor.</summary>
        public static bool ColunaComSetas(int coluna) =>
            Item(CampoDasSetasDaColuna, coluna) != 0 && Campo(CampoDasSetas).Inteiro() != 0;

        /// <summary>True se a linha tem algo nessa coluna.</summary>
        public static bool LinhaTemColuna(int linha, int coluna) => (Item(CampoDasColunasDaLinha, linha) & (1 << coluna)) != 0;

        public static string Chave(int texto) => Campo(CampoDasChaves).GetArrayItem(texto, TamanhoDaChave).Texto() ?? "";

        public static bool Disponivel(int texto) => Item(CampoDisponivel, texto) != 0;

        public static TipoDaParte TipoDaParte(int texto, int parte) =>
            (TipoDaParte)Campo(CampoDosTiposDasPartes).GetArrayItem(texto, TamanhoDosTiposDasPartes).GetArrayItem(parte, 1).Inteiro();

        public static int Inteiro(int indice) => Item(CampoDosInteiros, indice);

        public static float Decimal(int indice) => Campo(CampoDosDecimais).GetArrayItem(indice, 1).Read<float>();

        public static int Casas(int indice) => Item(CampoDasCasas, indice);

        public static int Icone(int indice) => Item(CampoDosIcones, indice);

        public static string Literal(int indice) => Global(Literais).GetArrayItem(indice, TamanhoDoLiteral).Texto() ?? "";

        /// <summary>A chave da descrição, ou vazio se ela não aparece agora.</summary>
        public static string ChaveDaDescricao =>
            Campo(CampoDoTempoDaDescricao).Inteiro() == DescricaoEscondida ? "" : Campo(CampoDaDescricao).Texto() ?? "";

        public static string ChaveDaSegundaDescricao => Campo(CampoDaSegundaDescricao).Texto() ?? "";

        public static int TotalDePartesDaDescricao => Campo(CampoDoTotalDePartesDaDescricao).Inteiro();

        public static TipoDaParte TipoDaParteDaDescricao(int i) => (TipoDaParte)Item(CampoDosTiposDaDescricao, i);

        public static int InteiroDaDescricao(int i) => Item(CampoDosInteirosDaDescricao, i);

        public static float DecimalDaDescricao(int i) => Campo(CampoDosDecimaisDaDescricao).GetArrayItem(i, 1).Read<float>();

        public static int CasasDaDescricao(int i) => Item(CampoDasCasasDaDescricao, i);

        public static string TextoDaDescricao(int i) => Campo(CampoDosTextosDaDescricao).GetArrayItem(i, TamanhoDoLiteral).Texto() ?? "";

        public static int TotalDeBotoes => Campo(CampoDoTotalDeBotoes).Inteiro();

        public static string ChaveDoBotao(int i) => Campo(CampoDasChavesDosBotoes).GetArrayItem(i, TamanhoDaChaveCurta).Texto() ?? "";

        /// <summary>O número que entra na lacuna da chave do botão, ou -1 se ela não tem.</summary>
        public static int NumeroDoBotao(int i) => Item(CampoDosNumerosDosBotoes, i);

        public static int ControleDoBotao(int i) => Item(CampoDosControlesDosBotoes, i);

        private static int Item(int campo, int indice) => Campo(campo).GetArrayItem(indice, 1).Inteiro();

        private static GlobalVariable Campo(int campo) => Global(Menu).Campo(campo);

        private static GlobalVariable Global(int indice) => GlobalVariable.Get(indice);
    }
}

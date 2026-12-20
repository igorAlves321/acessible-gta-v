using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O que o menu de loja mostra agora, já em texto pra falar.</summary>
    internal sealed class FotoDoMenuDaLoja
    {
        public string Titulo = "";
        public string Linha = "";
        public int Posicao;
        public int Total;
        public string Descricao = "";
        public string Botoes = "";

        /// <summary>Pra saber se o jogador mudou de linha, mesmo que duas linhas tenham o mesmo texto.</summary>
        public int IndiceDaLinha;
    }

    /// <summary>
    /// Monta o texto do menu de loja a partir da memória: o título, a linha escolhida
    /// com todas as colunas ("Pistola, $500, já tem"), a descrição e os botões com a tecla.
    ///
    /// As células não dizem de que linha são: o jogo guarda os valores em listas por tipo
    /// (textos, números, ícones), na ordem em que foram postos, linha por linha e coluna por
    /// coluna. Pra achar a linha escolhida, a leitura anda pelas linhas de antes contando
    /// quanto cada célula gastou de cada lista, do mesmo jeito que o jogo faz ao desenhar.
    /// </summary>
    internal static class LeituraDoMenuDaLoja
    {
        // A posição de cada lista enquanto a leitura anda pelas células.
        private const int Textos = 0;
        private const int Inteiros = 1;
        private const int Decimais = 2;
        private const int Icones = 3;
        private const int Literais = 4;

        // Ícones que dizem algo da linha. Os outros (de categoria, de personagem) só enfeitam.
        private static readonly Dictionary<int, string> SentidoDoIcone = new Dictionary<int, string>
        {
            [1] = "novo",
            [2] = "novo",
            [9] = "novo",
            [30] = "novo",
            [59] = "novo",
            [4] = "já tem",
            [17] = "já tem",
            [57] = "já tem",
            [5] = "marcado",
            [6] = "bloqueado",
            [7] = "bloqueado",
            [8] = "desmarcado",
            [16] = "bloqueado",
            [60] = "bloqueado",
            [29] = "atenção",
            [56] = "em promoção",
        };

        // Os controles dos menus (aceitar, voltar, setas) estão no grupo dos menus.
        private const int GrupoDosMenus = 2;

        private const string ChaveVazia = "";
        private const string ChaveEscondida = "HIDE";

        public static FotoDoMenuDaLoja Ler()
        {
            // Sem a moldura, o jogo não desenha título, descrição nem botões, e o que ficou na memória é velho.
            bool moldura = MemoriaDoMenuDaLoja.ComMoldura;
            var foto = new FotoDoMenuDaLoja
            {
                Titulo = moldura ? Titulo() : "",
                Descricao = moldura ? Descricao() : "",
                Botoes = moldura ? Botoes() : "",
            };

            int ultima = MemoriaDoMenuDaLoja.UltimaLinha;
            int escolhida = MemoriaDoMenuDaLoja.LinhaEscolhida;
            if (ultima < 0 || ultima >= MemoriaDoMenuDaLoja.MaximoDeLinhas || escolhida < 0 || escolhida > ultima)
                return foto;

            foto.IndiceDaLinha = escolhida;
            if (!MemoriaDoMenuDaLoja.ContagemNaTela(out foto.Posicao, out foto.Total))
            {
                foto.Posicao = escolhida + 1;
                foto.Total = ultima + 1;
            }

            foto.Linha = MemoriaDoMenuDaLoja.ListaEnxuta ? LinhaNaListaEnxuta(escolhida) : LinhaContando(escolhida);
            return foto;
        }

        /// <summary>Anda pelas linhas desde a primeira, somando o que cada célula gasta, até chegar na escolhida.</summary>
        private static string LinhaContando(int escolhida)
        {
            int colunas = Math.Min(MemoriaDoMenuDaLoja.TotalDeColunas, MemoriaDoMenuDaLoja.MaximoDeColunas);
            var tipos = new TipoDaColuna[colunas];
            for (int c = 0; c < colunas; c++)
                tipos[c] = MemoriaDoMenuDaLoja.TipoDaColunaNoMenu(c);

            int[] posicao = new int[5];
            for (int linha = 0; linha < escolhida; linha++)
            {
                for (int c = 0; c < colunas; c++)
                {
                    if (TemCelula(linha, c, tipos[c]))
                        Pular(tipos[c], posicao);
                }
            }

            return TextoDaLinha(escolhida, tipos, c => posicao);
        }

        /// <summary>Na lista enxuta, o jogo já guardou onde começa cada célula das linhas que estão na tela.</summary>
        private static string LinhaNaListaEnxuta(int escolhida)
        {
            int colunas = Math.Min(MemoriaDoMenuDaLoja.TotalDeColunas, MemoriaDoMenuDaLoja.MaximoDeColunas);
            var tipos = new TipoDaColuna[colunas];
            for (int c = 0; c < colunas; c++)
                tipos[c] = MemoriaDoMenuDaLoja.TipoDaColunaNoMenu(c);

            int naTela = Math.Min(MemoriaDoMenuDaLoja.LinhasVisiveis, MemoriaDoMenuDaLoja.MaximoDeLinhasNaTela);
            for (int i = 0; i < naTela; i++)
            {
                if (MemoriaDoMenuDaLoja.LinhaNaTela(i) == escolhida)
                    return TextoDaLinha(escolhida, tipos, c => MemoriaDoMenuDaLoja.ComecoNaTela(i, c));
            }

            return "";
        }

        private static bool TemCelula(int linha, int coluna, TipoDaColuna tipo) =>
            MemoriaDoMenuDaLoja.LinhaTemColuna(linha, coluna) || tipo == TipoDaColuna.Espaco;

        /// <param name="comecoDaCelula">
        /// Onde começam os valores da célula de cada coluna. Contando, é a mesma lista que
        /// anda célula a célula; na lista enxuta, cada célula tem a sua.
        /// </param>
        private static string TextoDaLinha(int linha, TipoDaColuna[] tipos, Func<int, int[]> comecoDaCelula)
        {
            var partes = new List<string>();
            bool disponivel = true;
            bool primeiroTexto = true;
            for (int c = 0; c < tipos.Length; c++)
            {
                if (!TemCelula(linha, c, tipos[c]))
                    continue;

                int[] posicao = comecoDaCelula(c);
                string celula = Celula(tipos[c], posicao, primeiroTexto, ref disponivel);
                primeiroTexto &= tipos[c] != TipoDaColuna.Texto;
                if (!string.IsNullOrWhiteSpace(celula))
                {
                    if (MemoriaDoMenuDaLoja.ColunaComSetas(c))
                        celula = Texto.De("{0}, muda com {1}", celula, Teclas(Control.FrontendLeft, Control.FrontendRight));
                    partes.Add(celula);
                }

                Pular(tipos[c], posicao);
            }

            if (!disponivel)
                partes.Add(Texto.De("indisponível"));

            return string.Join(", ", partes.Distinct());
        }

        /// <summary>O texto de uma célula, sem andar as listas. Só a primeira célula de texto diz se a linha está disponível.</summary>
        private static string Celula(TipoDaColuna tipo, int[] posicao, bool primeiroTexto, ref bool disponivel)
        {
            switch (tipo)
            {
                case TipoDaColuna.Texto:
                    int texto = posicao[Textos];
                    if (texto < 0 || texto >= MemoriaDoMenuDaLoja.MaximoDeTextos)
                        return null;
                    if (primeiroTexto)
                        disponivel = MemoriaDoMenuDaLoja.Disponivel(texto);
                    return TextoDaCelula(texto, posicao);

                case TipoDaColuna.Inteiro:
                    return MemoriaDoMenuDaLoja.Inteiro(posicao[Inteiros]).ToString(CultureInfo.InvariantCulture);

                case TipoDaColuna.Decimal:
                    return Numero(MemoriaDoMenuDaLoja.Decimal(posicao[Decimais]), MemoriaDoMenuDaLoja.Casas(posicao[Decimais]));

                case TipoDaColuna.Icone:
                    return Icone(MemoriaDoMenuDaLoja.Icone(posicao[Icones]));

                default:
                    return null;
            }
        }

        /// <summary>A chave da célula com as partes nas lacunas, e os ícones que vêm junto ("já tem").</summary>
        private static string TextoDaCelula(int texto, int[] posicao)
        {
            string chave = MemoriaDoMenuDaLoja.Chave(texto);
            if (chave == ChaveVazia)
                return null;

            var lacunas = new List<string>();
            var icones = new List<string>();
            int chaves = 0, inteiros = 0, decimais = 0, iconesUsados = 0, literais = 0;
            for (int p = 0; p < MemoriaDoMenuDaLoja.MaximoDePartes; p++)
            {
                switch (MemoriaDoMenuDaLoja.TipoDaParte(texto, p))
                {
                    case TipoDaParte.Chave:
                    case TipoDaParte.ChaveSubstituta:
                        chaves++;
                        lacunas.Add(DaChave(MemoriaDoMenuDaLoja.Chave(texto + chaves)));
                        break;
                    case TipoDaParte.Inteiro:
                        lacunas.Add(MemoriaDoMenuDaLoja.Inteiro(posicao[Inteiros] + inteiros++).ToString(CultureInfo.InvariantCulture));
                        break;
                    case TipoDaParte.Decimal:
                        int d = posicao[Decimais] + decimais++;
                        lacunas.Add(Numero(MemoriaDoMenuDaLoja.Decimal(d), MemoriaDoMenuDaLoja.Casas(d)));
                        break;
                    case TipoDaParte.Icone:
                        icones.Add(Icone(MemoriaDoMenuDaLoja.Icone(posicao[Icones] + iconesUsados++)));
                        break;
                    case TipoDaParte.ChaveSolta:
                        lacunas.Add(DaChave(MemoriaDoMenuDaLoja.Literal(posicao[Literais] + literais++)));
                        break;
                    case TipoDaParte.Literal:
                    case TipoDaParte.LiteralDoJogador:
                    case TipoDaParte.LiteralDeGrupo:
                        lacunas.Add(MemoriaDoMenuDaLoja.Literal(posicao[Literais] + literais++));
                        break;
                }
            }

            string principal = TextoDoJogo.ComPartes(chave, lacunas) ?? DaChave(chave);
            return string.Join(", ", new[] { principal }.Concat(icones).Where(t => !string.IsNullOrWhiteSpace(t)));
        }

        /// <summary>Anda as listas pelo que a célula gastou, como o jogo faz depois de desenhar cada uma.</summary>
        private static void Pular(TipoDaColuna tipo, int[] posicao)
        {
            switch (tipo)
            {
                case TipoDaColuna.Texto:
                    int texto = posicao[Textos];
                    posicao[Textos]++;
                    if (texto < 0 || texto >= MemoriaDoMenuDaLoja.MaximoDeTextos)
                        return;
                    for (int p = 0; p < MemoriaDoMenuDaLoja.MaximoDePartes; p++)
                        PularParte(MemoriaDoMenuDaLoja.TipoDaParte(texto, p), posicao);
                    return;

                case TipoDaColuna.Inteiro:
                    posicao[Inteiros]++;
                    return;

                case TipoDaColuna.Decimal:
                    posicao[Decimais]++;
                    return;

                case TipoDaColuna.Icone:
                    posicao[Icones]++;
                    return;
            }
        }

        private static void PularParte(TipoDaParte parte, int[] posicao)
        {
            switch (parte)
            {
                case TipoDaParte.Chave:
                case TipoDaParte.ChaveSubstituta:
                    posicao[Textos]++;
                    break;
                case TipoDaParte.Inteiro:
                    posicao[Inteiros]++;
                    break;
                case TipoDaParte.Decimal:
                    posicao[Decimais]++;
                    break;
                case TipoDaParte.Icone:
                    posicao[Icones]++;
                    break;
                case TipoDaParte.Literal:
                case TipoDaParte.ChaveSolta:
                case TipoDaParte.LiteralDoJogador:
                case TipoDaParte.LiteralDeGrupo:
                    posicao[Literais]++;
                    break;
            }
        }

        private static string Titulo()
        {
            string chave = MemoriaDoMenuDaLoja.ChaveDoTitulo;
            if (chave == ChaveVazia || chave == ChaveEscondida)
                return "";

            var lacunas = new List<string>();
            int inteiros = 0, decimais = 0, chaves = 0, literais = 0;
            int total = Math.Min(MemoriaDoMenuDaLoja.TotalDePartesDoTitulo, MemoriaDoMenuDaLoja.MaximoDePartes);
            for (int i = 0; i < total; i++)
            {
                switch (MemoriaDoMenuDaLoja.TipoDaParteDoTitulo(i))
                {
                    case TipoDaParte.Inteiro:
                        lacunas.Add(MemoriaDoMenuDaLoja.InteiroDoTitulo(inteiros++).ToString(CultureInfo.InvariantCulture));
                        break;
                    case TipoDaParte.Decimal:
                        lacunas.Add(Numero(MemoriaDoMenuDaLoja.DecimalDoTitulo(decimais), MemoriaDoMenuDaLoja.CasasDoTitulo(decimais)));
                        decimais++;
                        break;
                    case TipoDaParte.Chave:
                    case TipoDaParte.ChaveSubstituta:
                        lacunas.Add(DaChave(MemoriaDoMenuDaLoja.ChaveDoTituloNaParte(chaves++)));
                        break;
                    case TipoDaParte.ChaveSolta:
                        lacunas.Add(DaChave(MemoriaDoMenuDaLoja.LiteralDoTitulo(literais++)));
                        break;
                    case TipoDaParte.Literal:
                    case TipoDaParte.LiteralDoJogador:
                    case TipoDaParte.LiteralDeGrupo:
                        lacunas.Add(MemoriaDoMenuDaLoja.LiteralDoTitulo(literais++));
                        break;
                }
            }

            return TextoDoJogo.ComPartes(chave, lacunas) ?? DaChave(chave) ?? "";
        }

        private static string Descricao()
        {
            var textos = new List<string>();
            string chave = MemoriaDoMenuDaLoja.ChaveDaDescricao;
            if (chave != ChaveVazia)
            {
                var lacunas = new List<string>();
                int inteiros = 0, decimais = 0, outros = 0;
                int total = Math.Min(MemoriaDoMenuDaLoja.TotalDePartesDaDescricao, MemoriaDoMenuDaLoja.MaximoDePartes);
                for (int i = 0; i < total; i++)
                {
                    switch (MemoriaDoMenuDaLoja.TipoDaParteDaDescricao(i))
                    {
                        case TipoDaParte.Inteiro:
                            lacunas.Add(MemoriaDoMenuDaLoja.InteiroDaDescricao(inteiros++).ToString(CultureInfo.InvariantCulture));
                            break;
                        case TipoDaParte.Decimal:
                            lacunas.Add(Numero(MemoriaDoMenuDaLoja.DecimalDaDescricao(decimais), MemoriaDoMenuDaLoja.CasasDaDescricao(decimais)));
                            decimais++;
                            break;
                        case TipoDaParte.Chave:
                        case TipoDaParte.ChaveSolta:
                        case TipoDaParte.ChaveSubstituta:
                            lacunas.Add(DaChave(MemoriaDoMenuDaLoja.TextoDaDescricao(outros++)));
                            break;
                        case TipoDaParte.Literal:
                        case TipoDaParte.LiteralDoJogador:
                        case TipoDaParte.LiteralDeGrupo:
                            lacunas.Add(MemoriaDoMenuDaLoja.TextoDaDescricao(outros++));
                            break;
                    }
                }

                textos.Add(TextoDoJogo.ComPartes(chave, lacunas) ?? DaChave(chave));
            }

            string segunda = MemoriaDoMenuDaLoja.ChaveDaSegundaDescricao;
            if (segunda != ChaveVazia)
                textos.Add(DaChave(segunda));

            return string.Join(" ", textos.Where(t => !string.IsNullOrWhiteSpace(t)).Select(Pontuado));
        }

        /// <summary>Cada botão com a tecla dele ("Comprar: Enter."). No controle, só o nome do botão.</summary>
        private static string Botoes()
        {
            int total = Math.Min(MemoriaDoMenuDaLoja.TotalDeBotoes, MemoriaDoMenuDaLoja.MaximoDeBotoes);
            bool noTeclado = ControlesDoJogador.NoTecladoEMouse();
            var botoes = new List<string>();
            for (int i = 0; i < total; i++)
            {
                string chave = MemoriaDoMenuDaLoja.ChaveDoBotao(i);
                if (chave == ChaveVazia || chave == MemoriaDoMenuDaLoja.ChaveDoMesmoBotao)
                    continue;

                int numero = MemoriaDoMenuDaLoja.NumeroDoBotao(i);
                string nome = numero == -1
                    ? DaChave(chave)
                    : TextoDoJogo.ComPartes(chave, new[] { numero.ToString(CultureInfo.InvariantCulture) });
                if (string.IsNullOrWhiteSpace(nome))
                    continue;

                var teclas = new List<string>();
                for (int j = i; j < total && (j == i || MemoriaDoMenuDaLoja.ChaveDoBotao(j) == MemoriaDoMenuDaLoja.ChaveDoMesmoBotao); j++)
                {
                    int controle = MemoriaDoMenuDaLoja.ControleDoBotao(j);
                    if (noTeclado && controle != MemoriaDoMenuDaLoja.ControleDeGrupo)
                        teclas.Add(TeclaDoJogo.De((Control)controle, GrupoDosMenus));
                }

                botoes.Add(teclas.Count == 0
                    ? Pontuado(nome)
                    : Texto.De("{0}: {1}.", nome, teclas.Distinct().Aggregate((uma, outra) => Texto.De("{0} ou {1}", uma, outra))));
            }

            return string.Join(" ", botoes);
        }

        private static string Teclas(Control uma, Control outra) => ControlesDoJogador.NoTecladoEMouse()
            ? Texto.De("{0} e {1}", TeclaDoJogo.De(uma, GrupoDosMenus), TeclaDoJogo.De(outra, GrupoDosMenus))
            : Texto.De("os direcionais");

        private static string Icone(int icone) =>
            SentidoDoIcone.TryGetValue(icone, out string sentido) ? Texto.De(sentido) : null;

        private static string DaChave(string chave)
        {
            if (string.IsNullOrEmpty(chave))
                return null;

            string texto = TextoDoJogo.DaChave(chave);
            return texto != null && texto.IndexOf('~') >= 0
                ? TextoDoJogo.ComPartes(chave, Array.Empty<string>())
                : texto;
        }

        private static string Numero(float valor, int casas) =>
            valor.ToString("F" + Numeros.Limitar(casas, 0, 4), Idioma.Cultura);

        // O leitor de tela faz a pausa certa entre frases só com ponto no fim.
        private static string Pontuado(string texto)
        {
            texto = texto.Trim();
            return texto.Length == 0 || ".!?".IndexOf(texto[texto.Length - 1]) >= 0 ? texto : texto + ".";
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace GtaAcessivel
{
    /// <summary>
    /// O idioma em que o mod fala. O código é escrito em português; os outros
    /// idiomas vêm de scripts\GtaAcessivel\idiomas\, um arquivo por idioma, com
    /// uma linha "texto em português=tradução" por texto. Idioma novo é um
    /// arquivo novo, com o código dele no nome ("fr.txt").
    /// </summary>
    public static class Idioma
    {
        /// <summary>Na configuração: usa o idioma do Windows.</summary>
        public const string Automatico = "Automatico";

        public const string Portugues = "pt";

        // Pra quem usa o Windows num idioma que o mod ainda não tem.
        private const string Reserva = "en";
        private const string PrefixoDoJogo = "jogo:";
        private const string PrefixoDoMarcador = "marcador:";

        private static readonly Dictionary<string, string> CulturaPorCodigo = new Dictionary<string, string>
        {
            [Portugues] = "pt-BR",
            ["en"] = "en-US",
            ["es"] = "es-ES",
        };

        private static readonly HashSet<string> JaAvisados = new HashSet<string>();
        private static Dictionary<string, string> _traducoes = new Dictionary<string, string>();

        /// <summary>
        /// O idioma do jogo, como código ("pt", "en"), ou null se não dá pra saber.
        /// O mod preenche; o iniciador, que roda antes do jogo, deixa vazio e fica com o do Windows.
        /// </summary>
        public static Func<string> CodigoDoJogo { get; set; }

        /// <summary>Código do idioma em uso ("pt", "en").</summary>
        public static string Atual { get; private set; } = Portugues;

        /// <summary>Como escrever números e datas no idioma em uso.</summary>
        public static CultureInfo Cultura { get; private set; } = new CultureInfo("pt-BR");

        /// <summary>O nome do idioma em uso, nele mesmo ("português", "English").</summary>
        public static string Nome => Cultura.IsNeutralCulture ? Cultura.NativeName : Cultura.Parent.NativeName;

        /// <summary>Se a escolha da configuração é seguir o Windows. Vazia também é.</summary>
        public static bool EhAutomatico(string escolha) => string.IsNullOrWhiteSpace(escolha)
            || string.Equals(escolha.Trim(), Automatico, StringComparison.OrdinalIgnoreCase);

        /// <summary>Os códigos que dá pra escolher, com o português primeiro.</summary>
        public static IReadOnlyList<string> Disponiveis()
        {
            var codigos = new List<string> { Portugues };
            if (Directory.Exists(Caminhos.PastaDeIdiomas))
            {
                codigos.AddRange(Directory.GetFiles(Caminhos.PastaDeIdiomas, "*.txt")
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(codigo => codigo != Portugues && CulturaDe(codigo) != null)
                    .OrderBy(codigo => codigo, StringComparer.Ordinal));
            }

            return codigos;
        }

        /// <summary>Troca o idioma. Aceita um código ou "Automatico". False se o arquivo do idioma não existe.</summary>
        public static bool Definir(string escolha)
        {
            bool automatico = EhAutomatico(escolha);
            IReadOnlyList<string> disponiveis = Disponiveis();
            string origem = "";
            string pedido;
            if (automatico)
            {
                // O jogo primeiro: com ele em português e o Windows em inglês, o mod
                // falava inglês no meio das falas do jogo em português.
                string doJogo = DoJogoSePossivel();
                bool usaOJogo = doJogo != null && disponiveis.Contains(doJogo);
                pedido = usaOJogo ? doJogo : DoWindows();
                origem = usaOJogo ? " (do jogo)" : " (do Windows)";
            }
            else
            {
                pedido = escolha.Trim().ToLowerInvariant();
            }

            bool existe = disponiveis.Contains(pedido);
            string codigo = existe ? pedido : disponiveis.Contains(Reserva) ? Reserva : Portugues;

            _traducoes = Ler(codigo);
            JaAvisados.Clear();
            Atual = codigo;
            Cultura = CulturaDe(codigo);
            Log.Info("Idioma do mod: " + codigo + origem + ", " + _traducoes.Count + " traduções.");

            // Sem a pasta, o automático também falhou: não é só um idioma que o mod não tem.
            return existe || (automatico && disponiveis.Count > 1);
        }

        /// <summary>A tradução de um texto do mod. Sem tradução, devolve o próprio texto e anota no log uma vez.</summary>
        internal static string Traduzir(string texto)
        {
            if (Atual == Portugues || string.IsNullOrEmpty(texto))
                return texto;

            if (_traducoes.TryGetValue(texto, out string traducao))
                return traducao;

            if (JaAvisados.Add(texto))
                Log.Info("Idioma: falta traduzir pra " + Atual + ": " + texto);

            return texto;
        }

        /// <summary>
        /// A tradução do mod pra um texto do jogo, pela chave dele, ou null. Serve
        /// pra quem joga com o jogo num idioma e o mod em outro.
        /// No arquivo, a linha é "jogo:CHAVE=texto".
        /// </summary>
        internal static string DoJogo(string chave) =>
            _traducoes.TryGetValue(PrefixoDoJogo + chave, out string traducao) ? traducao : null;

        /// <summary>
        /// O nome de um marcador do mapa, que o jogo já dá escrito, sem a chave. Sem
        /// tradução (um nome próprio, por exemplo), devolve o nome como veio.
        /// No arquivo, a linha é "marcador:Nome em inglês=texto".
        /// </summary>
        internal static string DoMarcador(string nome) =>
            _traducoes.TryGetValue(PrefixoDoMarcador + nome, out string traducao) ? traducao : nome;

        /// <summary>O idioma do jogo, ou null se o mod não disse como saber ou a leitura falhou.</summary>
        private static string DoJogoSePossivel()
        {
            try
            {
                return CodigoDoJogo?.Invoke();
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra ler o idioma do jogo. O mod usa o do Windows.", ex);
                return null;
            }
        }

        private static string DoWindows()
        {
            CultureInfo cultura = CultureInfo.GetCultureInfo(GetUserDefaultUILanguage());
            return cultura.TwoLetterISOLanguageName;
        }

        private static CultureInfo CulturaDe(string codigo)
        {
            try
            {
                return new CultureInfo(CulturaPorCodigo.TryGetValue(codigo, out string nome)
                    ? nome
                    : CultureInfo.CreateSpecificCulture(codigo).Name);
            }
            catch (CultureNotFoundException)
            {
                return null;
            }
        }

        private static Dictionary<string, string> Ler(string codigo)
        {
            var traducoes = new Dictionary<string, string>();
            string arquivo = Path.Combine(Caminhos.PastaDeIdiomas, codigo + ".txt");
            if (!File.Exists(arquivo))
                return traducoes;

            foreach (string linha in LerLinhas(arquivo))
            {
                int separador = linha.IndexOf('=');
                if (linha.StartsWith("#", StringComparison.Ordinal) || separador <= 0 || separador == linha.Length - 1)
                    continue;

                traducoes[linha.Substring(0, separador)] = linha.Substring(separador + 1);
            }

            return traducoes;
        }

        /// <summary>Um arquivo preso por outro programa não pode impedir o mod de carregar.</summary>
        private static string[] LerLinhas(string arquivo)
        {
            try
            {
                return File.ReadAllLines(arquivo);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.Erro("Não deu pra ler " + arquivo + ". O mod vai falar em português.", ex);
                return new string[0];
            }
        }

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultUILanguage();
    }
}

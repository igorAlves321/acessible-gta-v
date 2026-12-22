using System;
using System.IO;

namespace GtaAcessivel.Iniciador
{
    /// <summary>
    /// A tela de escolher entre a história e o Online não é lida por nenhum leitor, e escolher
    /// o Online fecha o jogo. O próprio jogo tem a opção de pular essa tela ("Salvamento e
    /// início"), e o iniciador desliga ela antes de abrir: aí ele vai direto pra história.
    /// </summary>
    internal static class TelaInicialDoJogo
    {
        private const string NomeDoArquivo = "pc_settings.bin";
        private const string SufixoDaCopia = ".gtaAcessivel";

        // O arquivo é uma lista: o número da opção (2 bytes), 2 bytes sem uso e o valor (4 bytes).
        private const int TamanhoDaOpcao = 8;
        private const int LugarDoValor = 4;

        /// <summary>Achado comparando na versão 3889: 1 mostra a tela, 0 abre direto na história.</summary>
        private const int OpcaoDaTelaInicial = 811;
        private const int Desligada = 0;

        /// <summary>True se todos os perfis deste computador vão abrir direto na história.</summary>
        public static bool Pular()
        {
            try
            {
                string perfis = Path.Combine(Path.GetDirectoryName(Caminhos.PastaDeConfiguracao), "Profiles");
                string[] arquivos = Directory.Exists(perfis)
                    ? Directory.GetFiles(perfis, NomeDoArquivo, SearchOption.AllDirectories)
                    : new string[0];

                bool todos = arquivos.Length > 0;
                foreach (string arquivo in arquivos)
                    todos &= Desligar(arquivo);
                return todos;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Sem isso o jogo abre como sempre abriu, e a fala diz pra escolher a história.
                Log.Erro("Não deu pra desligar a tela inicial do jogo.", ex);
                return false;
            }
        }

        private static bool Desligar(string arquivo)
        {
            byte[] opcoes = File.ReadAllBytes(arquivo);
            // Outro formato: melhor não mexer do que estragar as configurações do jogo.
            if (opcoes.Length == 0 || opcoes.Length % TamanhoDaOpcao != 0)
                return false;

            for (int i = 0; i < opcoes.Length; i += TamanhoDaOpcao)
            {
                if (BitConverter.ToInt32(opcoes, i) != OpcaoDaTelaInicial)
                    continue;
                if (BitConverter.ToInt32(opcoes, i + LugarDoValor) == Desligada)
                    return true;

                BitConverter.GetBytes(Desligada).CopyTo(opcoes, i + LugarDoValor);
                Gravar(arquivo, opcoes);
                return true;
            }

            return false;
        }

        /// <summary>Troca o arquivo de uma vez e guarda o de antes: uma queda no meio não perde as configurações.</summary>
        private static void Gravar(string arquivo, byte[] opcoes)
        {
            string novo = arquivo + SufixoDaCopia + ".novo";
            File.WriteAllBytes(novo, opcoes);
            File.Replace(novo, arquivo, arquivo + SufixoDaCopia);
        }
    }
}

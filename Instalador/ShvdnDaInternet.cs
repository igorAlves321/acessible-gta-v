using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// Baixa e instala o Script Hook V .NET, quando o instalador foi montado sem ele
    /// (veja ShvdnEmbutido). A licença dele (zlib) deixa distribuir,
    /// mas ele muda a cada atualização do jogo: por isso vem da internet na hora,
    /// da versão nightly mais nova, que é a que acompanha o jogo (a 3.6.0 fecha o
    /// jogo nas versões novas ao recarregar os scripts).
    /// </summary>
    internal static class ShvdnDaInternet
    {
        private const string UltimaVersao =
            "https://api.github.com/repos/scripthookvdotnet/scripthookvdotnet-nightly/releases/latest";

        /// <summary>Só o que o jogo usa: sem documentação, sem símbolos de depuração.</summary>
        private static readonly string[] ArquivosQueServem =
        {
            "ScriptHookVDotNet-Loader.asi",
            "ScriptHookVDotNet.dll",
            "ScriptHookVDotNet2.dll",
            "ScriptHookVDotNet3.dll",
        };

        private const string ArquivoDeConfiguracao = "ScriptHookVDotNet.ini";

        // O mod e o atualizador dele pedem pra apertar F11 pra recarregar: de fábrica, o SHVDN vem sem tecla.
        private const string TeclaDeRecarregar = "F11";

        /// <summary>Devolve null se instalou; senão, o motivo.</summary>
        public static string Instalar(string pastaDoJogo)
        {
            string zip = Path.Combine(Path.GetTempPath(), "GtaAcessivel-shvdn.zip");
            try
            {
                string endereco = EnderecoDoZip(Internet.LerTexto(UltimaVersao));
                if (endereco == null)
                    return "a página de versões do Script Hook V .NET não tem o arquivo zip.";

                Internet.Baixar(endereco, zip);
                using (ZipArchive pacote = ZipFile.OpenRead(zip))
                {
                    foreach (string nome in ArquivosQueServem)
                    {
                        ZipArchiveEntry arquivo = Achar(pacote, nome);
                        if (arquivo == null)
                            return "o pacote do Script Hook V .NET veio sem o " + nome + ".";
                        arquivo.ExtractToFile(Path.Combine(pastaDoJogo, nome), overwrite: true);
                    }

                    CriarConfiguracao(pacote, pastaDoJogo);
                }
                Directory.CreateDirectory(Path.Combine(pastaDoJogo, "scripts"));
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
            finally
            {
                try { File.Delete(zip); } catch (Exception) { }
            }
        }

        private static string EnderecoDoZip(string respostaDaApi)
        {
            Match zip = Regex.Match(respostaDaApi, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
            return zip.Success ? zip.Groups[1].Value : null;
        }

        private static ZipArchiveEntry Achar(ZipArchive pacote, string nome) =>
            pacote.Entries.FirstOrDefault(e => string.Equals(e.Name, nome, StringComparison.OrdinalIgnoreCase));

        /// <summary>A configuração de quem já tinha o SHVDN fica como está; a nova já vem com o F11.</summary>
        private static void CriarConfiguracao(ZipArchive pacote, string pastaDoJogo)
        {
            string destino = Path.Combine(pastaDoJogo, ArquivoDeConfiguracao);
            ZipArchiveEntry modelo = Achar(pacote, ArquivoDeConfiguracao);
            if (File.Exists(destino) || modelo == null)
                return;

            string texto;
            using (var leitor = new StreamReader(modelo.Open()))
                texto = leitor.ReadToEnd();
            texto = Regex.Replace(texto, @"(?m)^ReloadKeyBinding=.*$", "ReloadKeyBinding=" + TeclaDeRecarregar);
            File.WriteAllText(destino, texto);
        }
    }
}

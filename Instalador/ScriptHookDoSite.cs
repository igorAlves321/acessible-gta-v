using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using Microsoft.Win32;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// O Script Hook V não pode vir junto: o leia-me dele proíbe redistribuir e
    /// manda baixar no site do autor. Então o instalador abre a página, a pessoa
    /// baixa, e ele acha o zip na pasta Downloads e instala sozinho.
    /// </summary>
    internal static class ScriptHookDoSite
    {
        private const string PadraoDoZip = "ScriptHookV_*.zip";
        private const string DllDoHook = "ScriptHookV.dll";
        private const string CarregadorDeAsi = "dinput8.dll";

        // Downloads ainda em andamento não abrem como zip: tenta de novo nesse intervalo.
        private const int EsperaEntreOlhadasMs = 1000;

        // Valor da pasta Downloads no registro do Windows.
        private const string ChaveDasPastas = @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders";
        private const string IdDaPastaDownloads = "{374DE290-123F-4565-9164-39C4925E467B}";

        /// <summary>
        /// Instala a partir de um zip que já está nos Downloads ou que a pessoa
        /// baixar agora. Devolve null se instalou; senão, o motivo.
        /// </summary>
        public static string Instalar(string pastaDoJogo, Action<string> dizer)
        {
            string downloads = PastaDownloads();
            string zip = ZipMaisNovo(downloads, DateTime.MinValue);
            if (zip != null)
            {
                dizer("Achei o " + Path.GetFileName(zip) + " na pasta Downloads. Vou usar ele.");
                return Extrair(zip, pastaDoJogo);
            }

            if (Console.IsInputRedirected)
                return "não achei o zip do Script Hook V na pasta Downloads.";

            dizer("Vou abrir a página do Script Hook V no navegador. Lá, procure o link Download, perto do começo da página, e aperte Enter nele.");
            dizer("Quando o download terminar, eu instalo sozinho. Pra pular essa parte, volte pra esta janela e aperte Enter.");
            DateTime inicio = DateTime.Now.AddSeconds(-5);
            AbrirPagina();

            while (true)
            {
                zip = ZipMaisNovo(downloads, inicio);
                if (zip != null && PodeAbrir(zip))
                {
                    dizer("Download do Script Hook V achado.");
                    return Extrair(zip, pastaDoJogo);
                }

                if (Console.KeyAvailable && Console.ReadKey(intercept: true).Key == ConsoleKey.Enter)
                    return "a instalação do Script Hook V foi pulada.";

                Thread.Sleep(EsperaEntreOlhadasMs);
            }
        }

        private static string Extrair(string zip, string pastaDoJogo)
        {
            try
            {
                using (ZipArchive pacote = ZipFile.OpenRead(zip))
                {
                    foreach (string nome in new[] { DllDoHook, CarregadorDeAsi })
                    {
                        ZipArchiveEntry arquivo = pacote.Entries.FirstOrDefault(
                            e => string.Equals(e.Name, nome, StringComparison.OrdinalIgnoreCase));
                        if (arquivo == null)
                            return "o zip " + Path.GetFileName(zip) + " não tem o " + nome + ".";
                        arquivo.ExtractToFile(Path.Combine(pastaDoJogo, nome), overwrite: true);
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private static string ZipMaisNovo(string pasta, DateTime depoisDe)
        {
            if (pasta == null || !Directory.Exists(pasta))
                return null;

            return new DirectoryInfo(pasta).GetFiles(PadraoDoZip)
                .Where(f => f.LastWriteTime >= depoisDe)
                .OrderByDescending(f => f.LastWriteTime)
                .Select(f => f.FullName)
                .FirstOrDefault();
        }

        /// <summary>O navegador cria o arquivo antes de terminar de escrever: só vale quando abre como zip.</summary>
        private static bool PodeAbrir(string zip)
        {
            try
            {
                using (ZipFile.OpenRead(zip))
                    return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void AbrirPagina()
        {
            try
            {
                Process.Start(new ProcessStartInfo(Requisitos.SiteDoScriptHook) { UseShellExecute = true });
            }
            catch (Exception)
            {
                // Sem navegador padrão, a pessoa ainda tem o endereço, dito logo depois.
            }
        }

        private static string PastaDownloads()
        {
            try
            {
                using (RegistryKey pastas = Registry.CurrentUser.OpenSubKey(ChaveDasPastas))
                {
                    if (pastas?.GetValue(IdDaPastaDownloads) is string caminho)
                        return Environment.ExpandEnvironmentVariables(caminho);
                }
            }
            catch (Exception)
            {
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
    }
}

using System;
using System.IO;
using System.IO.Compression;

namespace GtaAcessivel
{
    /// <summary>
    /// Põe os arquivos de um pacote do mod na pasta do jogo, com o jogo aberto.
    /// Roda fora da thread do script: aqui não pode ter native nem Fala.
    ///
    /// O jogo prende alguns arquivos (o Tolk, as DLLs que o mod usa, o iniciador
    /// aberto). O Windows não deixa escrever por cima deles, mas deixa renomear:
    /// o velho vira ".antigo" e o novo entra no lugar. Na próxima vez que o mod
    /// carrega, LimparAntigos apaga os ".antigo". O Tolk só se solta quando o jogo
    /// fecha: atualizando duas vezes com o mesmo jogo aberto, o primeiro ".antigo"
    /// ainda está preso, e o segundo ganha outro nome (".2.antigo").
    /// </summary>
    internal static class InstalacaoDoPacote
    {
        public const string SufixoDoAntigo = ".antigo";

        // O leia-me do pacote é pra quem instala à mão: não vai pra pasta do jogo.
        private const string LeiaMe = "LEIA-ME.txt";

        /// <summary>Instala e devolve null; ou devolve o motivo de não ter instalado tudo.</summary>
        public static string Instalar(string pacote, string pastaDoJogo)
        {
            string raiz = Path.GetFullPath(pastaDoJogo).TrimEnd('\\') + "\\";
            using (ZipArchive zip = ZipFile.OpenRead(pacote))
            {
                foreach (ZipArchiveEntry arquivo in zip.Entries)
                {
                    if (arquivo.Name.Length == 0 || string.Equals(arquivo.FullName, LeiaMe, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string destino = Path.GetFullPath(Path.Combine(raiz, arquivo.FullName.Replace('/', '\\')));
                    // Um nome com ".." no pacote não pode escrever fora da pasta do jogo.
                    if (!destino.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                        return Texto.De("o pacote tem um arquivo fora da pasta do jogo: {0}", arquivo.FullName);

                    string motivo = Escrever(arquivo, destino);
                    if (motivo != null)
                        return arquivo.FullName + ": " + motivo;
                }
            }
            return null;
        }

        /// <summary>
        /// Apaga o que sobrou da última atualização. O que ainda estiver preso fica
        /// pra próxima. Só olha onde o pacote escreve: a pasta do jogo é enorme.
        /// </summary>
        public static void LimparAntigos(string pastaDoJogo, string pastaScripts, string pastaDoMod)
        {
            foreach (string pasta in new[] { pastaDoJogo, pastaScripts })
                Apagar(Directory.EnumerateFiles(pasta, "*" + SufixoDoAntigo, SearchOption.TopDirectoryOnly));
            if (Directory.Exists(pastaDoMod))
                Apagar(Directory.EnumerateFiles(pastaDoMod, "*" + SufixoDoAntigo, SearchOption.AllDirectories));
        }

        private static void Apagar(System.Collections.Generic.IEnumerable<string> arquivos)
        {
            foreach (string antigo in arquivos)
            {
                try
                {
                    File.Delete(antigo);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                }
            }
        }

        private static string Escrever(ZipArchiveEntry arquivo, string destino)
        {
            try
            {
                if (JaEstaInstalado(arquivo, destino))
                    return null;

                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                arquivo.ExtractToFile(destino, overwrite: true);
                return null;
            }
            catch (IOException) when (File.Exists(destino))
            {
                return TrocarArquivoPreso(arquivo, destino);
            }
            catch (UnauthorizedAccessException) when (File.Exists(destino))
            {
                return TrocarArquivoPreso(arquivo, destino);
            }
            catch (UnauthorizedAccessException)
            {
                return Texto.De("sem permissão pra escrever na pasta do jogo.");
            }
        }

        /// <summary>O Tolk e as bibliotecas quase nunca mudam entre versões: igual, nem mexe.</summary>
        private static bool JaEstaInstalado(ZipArchiveEntry arquivo, string destino)
        {
            if (!File.Exists(destino) || new FileInfo(destino).Length != arquivo.Length)
                return false;

            using (var instalado = new BufferedStream(new FileStream(destino, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete)))
            using (var novo = new BufferedStream(arquivo.Open()))
            {
                int doNovo;
                do
                {
                    doNovo = novo.ReadByte();
                    if (instalado.ReadByte() != doNovo)
                        return false;
                }
                while (doNovo >= 0);
                return true;
            }
        }

        private static string TrocarArquivoPreso(ZipArchiveEntry arquivo, string destino)
        {
            try
            {
                string antigo = NomeLivrePraOAntigo(destino);
                File.Move(destino, antigo);
                try
                {
                    arquivo.ExtractToFile(destino, overwrite: true);
                }
                catch (Exception)
                {
                    // Sem o arquivo, o mod pode não abrir mais: melhor o velho que nenhum.
                    File.Delete(destino);
                    File.Move(antigo, destino);
                    throw;
                }
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return Texto.De("sem permissão pra escrever na pasta do jogo.");
            }
            catch (IOException ex)
            {
                return ex.Message;
            }
        }

        /// <summary>Um nome terminado em ".antigo" que não existe, ou que deu pra apagar.</summary>
        private static string NomeLivrePraOAntigo(string destino)
        {
            string antigo = destino + SufixoDoAntigo;
            for (int numero = 2; ; numero++)
            {
                Apagar(new[] { antigo });
                if (!File.Exists(antigo))
                    return antigo;
                antigo = destino + "." + numero + SufixoDoAntigo;
            }
        }
    }
}

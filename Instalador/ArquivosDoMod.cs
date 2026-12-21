using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// Os arquivos do mod que vêm dentro do instalador. Cada um tem o nome do
    /// lugar onde vai ficar, a partir da pasta do GTA V ("mod/scripts/...").
    /// </summary>
    internal static class ArquivosDoMod
    {
        private const string Prefixo = "mod/";

        /// <summary>O caminho de cada arquivo a partir da pasta do jogo, com barras do Windows.</summary>
        public static List<string> Lista() => Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(nome => nome.StartsWith(Prefixo, StringComparison.Ordinal))
            .Select(nome => nome.Substring(Prefixo.Length).Replace('/', Path.DirectorySeparatorChar))
            .OrderBy(nome => nome, StringComparer.OrdinalIgnoreCase)
            .ToList();

        /// <summary>
        /// Copia um arquivo pra pasta do jogo, por cima do que estiver lá.
        /// Devolve null se deu certo; senão, o motivo pra falar.
        /// </summary>
        public static string Copiar(string relativo, string pastaDoJogo)
        {
            string destino = Path.Combine(pastaDoJogo, relativo);
            string nome = Prefixo + relativo.Replace(Path.DirectorySeparatorChar, '/');
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                using (Stream origem = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome))
                using (FileStream arquivo = File.Create(destino))
                    origem.CopyTo(arquivo);
                return null;
            }
            catch (IOException)
            {
                return "o arquivo está em uso. Feche o jogo e o iniciador e rode o instalador de novo.";
            }
            catch (UnauthorizedAccessException)
            {
                return "sem permissão pra escrever na pasta do jogo.";
            }
        }

        /// <summary>O instalador foi montado sem o Tolk? Sem ele, o mod instalado fica mudo.</summary>
        public static bool TemOTolk(IEnumerable<string> lista) =>
            lista.Any(nome => string.Equals(nome, "Tolk.dll", StringComparison.OrdinalIgnoreCase));
    }
}

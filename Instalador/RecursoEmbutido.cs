using System;
using System.IO;
using System.Reflection;

namespace GtaAcessivel.Instalador
{
    /// <summary>Copia pro disco um arquivo que vem dentro do instalador.</summary>
    internal static class RecursoEmbutido
    {
        /// <summary>Copia por cima do que estiver lá. Devolve null se deu certo; senão, o motivo pra falar.</summary>
        public static string Copiar(string recurso, string destino)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                using (Stream origem = Assembly.GetExecutingAssembly().GetManifestResourceStream(recurso))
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
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// O Script Hook V .NET que vem dentro do instalador, na versão testada com o
    /// mod. A licença dele (zlib) deixa distribuir. Assim a instalação não depende da internet.
    /// </summary>
    internal static class ShvdnEmbutido
    {
        private const string Prefixo = "shvdn/";
        private const string ArquivoDeConfiguracao = "ScriptHookVDotNet.ini";

        /// <summary>Quem compila sem as DLLs dele gera um instalador que ainda precisa baixar.</summary>
        public static bool Existe => Arquivos().Any();

        /// <summary>Devolve null se instalou; senão, o motivo.</summary>
        public static string Instalar(string pastaDoJogo)
        {
            foreach (string arquivo in Arquivos())
            {
                string destino = Path.Combine(pastaDoJogo, arquivo);
                // A configuração de quem já tinha o SHVDN fica como está.
                if (arquivo == ArquivoDeConfiguracao && File.Exists(destino))
                    continue;

                string motivo = RecursoEmbutido.Copiar(Prefixo + arquivo, destino);
                if (motivo != null)
                    return arquivo + ": " + motivo;
            }
            return null;
        }

        private static IEnumerable<string> Arquivos() => Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(nome => nome.StartsWith(Prefixo, StringComparison.Ordinal))
            .Select(nome => nome.Substring(Prefixo.Length));
    }
}

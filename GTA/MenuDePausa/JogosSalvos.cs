using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GtaAcessivel
{
    internal sealed class JogoSalvo
    {
        public string Nome;
        public DateTime Quando;
        public bool Automatico;
    }

    /// <summary>
    /// Os jogos salvos do modo história, pelos arquivos SGTA5 da pasta do jogo. O
    /// começo do arquivo tem o nome que o jogo mostra; o resto não é lido.
    /// </summary>
    internal static class JogosSalvos
    {
        private const int InicioDoNome = 4;      // bytes
        private const int TamanhoDoNome = 256;   // bytes
        private const string FinalDoAutomatico = "15";

        /// <summary>Do mais novo pro mais velho. Lança IOException se a pasta ou um arquivo não abre.</summary>
        public static List<JogoSalvo> Listar()
        {
            string perfis = Path.Combine(Path.GetDirectoryName(Caminhos.PastaDeConfiguracao), "Profiles");
            if (!Directory.Exists(perfis))
                return new List<JogoSalvo>();

            // Mais de uma conta usa o mesmo computador: vale a que salvou por último.
            IEnumerable<FileInfo> daConta = new DirectoryInfo(perfis).GetDirectories()
                .Select(conta => conta.GetFiles("SGTA5*").Where(arquivo => arquivo.Extension == "").ToArray())
                .Where(arquivos => arquivos.Length > 0)
                .OrderByDescending(arquivos => arquivos.Max(arquivo => arquivo.LastWriteTime))
                .FirstOrDefault() ?? Enumerable.Empty<FileInfo>();

            return daConta.OrderByDescending(arquivo => arquivo.LastWriteTime).Select(Ler).ToList();
        }

        private static JogoSalvo Ler(FileInfo arquivo)
        {
            var inicio = new byte[InicioDoNome + TamanhoDoNome];
            int lidos;
            using (FileStream dados = arquivo.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                lidos = dados.Read(inicio, 0, inicio.Length);

            string nome = lidos <= InicioDoNome
                ? ""
                : Encoding.Unicode.GetString(inicio, InicioDoNome, lidos - InicioDoNome).Split('\0')[0];

            return new JogoSalvo
            {
                Nome = SemEnfeite(nome),
                Quando = arquivo.LastWriteTime,
                Automatico = arquivo.Name.EndsWith(FinalDoAutomatico, StringComparison.Ordinal),
            };
        }

        /// <summary>De "(Autosave) Franklin and Lamar (1.6%) - 12/19/26 16:48:02" fica "Franklin and Lamar (1.6%)".</summary>
        private static string SemEnfeite(string nome)
        {
            int data = nome.LastIndexOf(" - ", StringComparison.Ordinal);
            if (data > 0)
                nome = nome.Substring(0, data);

            int fimDoAviso = nome.IndexOf(')');
            if (nome.StartsWith("(", StringComparison.Ordinal) && fimDoAviso < nome.Length - 1)
                nome = nome.Substring(fimDoAviso + 1);

            return nome.Trim();
        }
    }
}

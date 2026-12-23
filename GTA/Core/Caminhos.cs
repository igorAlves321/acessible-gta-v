using System;
using System.IO;
using System.Reflection;

namespace GtaAcessivel
{
    /// <summary>Pastas e arquivos do mod. O iniciador também compila este arquivo.</summary>
    public static class Caminhos
    {
        /// <summary>Pasta "scripts" do GTA V, onde fica o GtaAcessivel.dll.</summary>
        public static string PastaScripts { get; } = AcharPastaScripts();

        /// <summary>A pasta do GTA5.exe, um nível acima da "scripts".</summary>
        public static string PastaDoJogo => Path.GetDirectoryName(PastaScripts);

        /// <summary>Dados e sons do mod: scripts\GtaAcessivel.</summary>
        public static string PastaDoMod => Path.Combine(PastaScripts, "GtaAcessivel");

        /// <summary>
        /// As traduções do mod, um arquivo por idioma: scripts\GtaAcessivel\lang. Quem
        /// atualizou só a DLL ainda tem a pasta antiga, "idiomas", e ela vale até a nova chegar.
        /// </summary>
        public static string PastaDeIdiomas
        {
            get
            {
                string nova = Path.Combine(PastaDoMod, "lang");
                string antiga = Path.Combine(PastaDoMod, "idiomas");
                return !Directory.Exists(nova) && Directory.Exists(antiga) ? antiga : nova;
            }
        }

        /// <summary>
        /// Configuração e log ficam em Documentos\Rockstar Games\GTA V\ModSettings,
        /// fora da pasta do jogo, pra não se perderem ao atualizar o mod.
        /// </summary>
        public static string PastaDeConfiguracao => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Rockstar Games", "GTA V", "ModSettings");

        public static string ArquivoDeConfiguracao => Path.Combine(PastaDeConfiguracao, "gtaAcessivel.json");

        public static string ArquivoDeLog => Path.Combine(PastaDeConfiguracao, "gtaAcessivel.log");

        /// <summary>O diário do piloto: o que ele viu, o modo que escolheu e por quê.</summary>
        public static string ArquivoDoDiarioDoPiloto => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-piloto.log");

        /// <summary>Onde o gravador de direção guarda as amostras, pra ajustar o piloto.</summary>
        public static string ArquivoDaGravacaoDeDirecao => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-direcao.csv");

        /// <summary>Marca que o mod grava ao perceber a troca pro Online e o iniciador lê.</summary>
        public static string ArquivoMarcaOnline => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-online.txt");

        /// <summary>O mod já roda de dentro dela; o iniciador fica um nível acima, junto do GTA5.exe.</summary>
        private static string AcharPastaScripts()
        {
            // CodeBase, e não Location: o Script Hook V .NET roda uma cópia da DLL em outra pasta.
            string aqui = Path.GetDirectoryName(new Uri(Assembly.GetExecutingAssembly().CodeBase).LocalPath);
            string scripts = Path.Combine(aqui, "scripts");
            return Directory.Exists(scripts) ? scripts : aqui;
        }
    }
}

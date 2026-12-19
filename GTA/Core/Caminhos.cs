using System;
using System.IO;
using System.Reflection;

namespace GtaAcessivel
{
    /// <summary>Pastas e arquivos do mod. O iniciador também compila este arquivo.</summary>
    public static class Caminhos
    {
        /// <summary>Pasta "scripts" do GTA V, onde fica o GtaAcessivel.dll.</summary>
        public static string PastaScripts =>
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        /// <summary>Dados e sons do mod: scripts\GtaAcessivel.</summary>
        public static string PastaDoMod => Path.Combine(PastaScripts, "GtaAcessivel");

        /// <summary>
        /// Configuração e log ficam em Documentos\Rockstar Games\GTA V\ModSettings,
        /// fora da pasta do jogo, pra não se perderem ao atualizar o mod.
        /// </summary>
        public static string PastaDeConfiguracao => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Rockstar Games", "GTA V", "ModSettings");

        public static string ArquivoDeConfiguracao => Path.Combine(PastaDeConfiguracao, "gtaAcessivel.json");

        public static string ArquivoDeLog => Path.Combine(PastaDeConfiguracao, "gtaAcessivel.log");

        /// <summary>Marca que o mod grava ao perceber a troca pro Online e o iniciador lê.</summary>
        public static string ArquivoMarcaOnline => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-online.txt");
    }
}

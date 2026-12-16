using System.IO;
using System.Reflection;

namespace GtaAcessivel.Nucleo
{
    public static class Caminhos
    {
        /// <summary>Pasta "scripts" do GTA V, onde fica o GtaAcessivel.dll.</summary>
        public static string PastaScripts =>
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        /// <summary>Pasta própria do mod: scripts/GtaAcessivel.</summary>
        public static string PastaDoMod => Path.Combine(PastaScripts, "GtaAcessivel");

        public static string ArquivoDeConfiguracao => Path.Combine(PastaDoMod, "config.json");
    }
}

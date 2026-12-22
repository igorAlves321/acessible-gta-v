using System.IO;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// O que precisa estar na pasta do jogo além do mod: o Script Hook V e o
    /// Script Hook V .NET. Só confere; quem instala são ScriptHookEmbutido e ShvdnEmbutido.
    /// </summary>
    internal static class Requisitos
    {
        public const string SiteDoScriptHook = "https://www.dev-c.com/gtav/scripthookv/";
        public const string SiteDoShvdn = "https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases";

        public static bool TemScriptHook(string pastaDoJogo) =>
            Existe(pastaDoJogo, "ScriptHookV.dll") && Existe(pastaDoJogo, "dinput8.dll");

        /// <summary>As versões novas trazem o ScriptHookVDotNet-Loader.asi; as antigas, o ScriptHookVDotNet.asi.</summary>
        public static bool TemShvdn(string pastaDoJogo) =>
            Existe(pastaDoJogo, "ScriptHookVDotNet3.dll")
            && (Existe(pastaDoJogo, "ScriptHookVDotNet.asi") || Existe(pastaDoJogo, "ScriptHookVDotNet-Loader.asi"));

        private static bool Existe(string pasta, string arquivo) => File.Exists(Path.Combine(pasta, arquivo));
    }
}

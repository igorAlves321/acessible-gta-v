using System.Collections.Generic;
using System.IO;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// O que precisa estar na pasta do jogo e não pode vir junto do mod: o Script
    /// Hook V (não pode ser distribuído por outros) e o Script Hook V .NET.
    /// </summary>
    internal static class Requisitos
    {
        public const string SiteDoScriptHook = "https://www.dev-c.com/gtav/scripthookv/";
        public const string SiteDoShvdn = "https://github.com/scripthookvdotnet/scripthookvdotnet/releases";

        /// <summary>O nome de cada requisito que falta, já com onde baixar.</summary>
        public static List<string> QueFaltam(string pastaDoJogo)
        {
            var faltam = new List<string>();
            bool temScriptHook = Existe(pastaDoJogo, "ScriptHookV.dll") && Existe(pastaDoJogo, "dinput8.dll");
            if (!temScriptHook)
                faltam.Add("Script Hook V (ScriptHookV.dll e dinput8.dll). Baixe em " + SiteDoScriptHook);

            bool temShvdn = Existe(pastaDoJogo, "ScriptHookVDotNet3.dll")
                && (Existe(pastaDoJogo, "ScriptHookVDotNet.asi") || Existe(pastaDoJogo, "ScriptHookVDotNet-Loader.asi"));
            if (!temShvdn)
                faltam.Add("Script Hook V .NET versão 3. Baixe em " + SiteDoShvdn);

            return faltam;
        }

        private static bool Existe(string pasta, string arquivo) => File.Exists(Path.Combine(pasta, arquivo));
    }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// O Script Hook V que vem dentro do instalador, com autorização do autor
    /// (veja RecursosExternos/scripthook/LEIA-ME.md).
    /// </summary>
    internal static class ScriptHookEmbutido
    {
        private const string Prefixo = "scripthook/";
        private const string DllDoHook = "ScriptHookV.dll";
        private const string CarregadorDeAsi = "dinput8.dll";

        /// <summary>Quem compila sem as DLLs dele gera um instalador que só diz onde baixar.</summary>
        public static bool Existe => new[] { DllDoHook, CarregadorDeAsi }
            .All(nome => Assembly.GetExecutingAssembly().GetManifestResourceInfo(Prefixo + nome) != null);

        /// <summary>Devolve null se instalou; senão, o motivo.</summary>
        public static string Instalar(string pastaDoJogo)
        {
            // Quem já tem um carregador de .asi fica com o dele: pode ser de outro mod.
            string carregador = Path.Combine(pastaDoJogo, CarregadorDeAsi);
            string motivo = File.Exists(carregador) ? null : Copiar(CarregadorDeAsi, carregador);
            return motivo ?? Copiar(DllDoHook, Path.Combine(pastaDoJogo, DllDoHook));
        }

        /// <summary>O da pasta do jogo é mais antigo que o daqui? Antigo demais, ele não abre o jogo atualizado.</summary>
        public static bool EhMaisNovoQueO(string pastaDoJogo)
        {
            string temporario = Path.Combine(Path.GetTempPath(), "GtaAcessivel-" + Guid.NewGuid().ToString("N") + ".dll");
            try
            {
                return RecursoEmbutido.Copiar(Prefixo + DllDoHook, temporario) == null
                    && Versao(temporario) > Versao(Path.Combine(pastaDoJogo, DllDoHook));
            }
            finally
            {
                try { File.Delete(temporario); } catch (Exception) { }
            }
        }

        private static string Copiar(string nome, string destino)
        {
            string motivo = RecursoEmbutido.Copiar(Prefixo + nome, destino);
            return motivo == null ? null : nome + ": " + motivo;
        }

        private static Version Versao(string dll)
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(dll);
            return new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
        }
    }
}

using System;
using System.IO;
using System.Reflection;

namespace GtaAcessivel.Instalador
{
    /// <summary>Atalho na área de trabalho pro iniciador, pra abrir o jogo já falando.</summary>
    internal static class Atalho
    {
        public const string Nome = "GTA Acessível.lnk";

        /// <summary>Cria ou atualiza o atalho. Devolve null se deu certo; senão, o motivo.</summary>
        public static string CriarNaAreaDeTrabalho(string alvo)
        {
            try
            {
                string caminho = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Nome);

                // O Windows só cria .lnk pelo objeto COM do WScript; por reflexão, sem referência extra.
                Type tipo = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(tipo);
                object atalho = tipo.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { caminho });
                Type tipoDoAtalho = atalho.GetType();
                tipoDoAtalho.InvokeMember("TargetPath", BindingFlags.SetProperty, null, atalho, new object[] { alvo });
                tipoDoAtalho.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, atalho, new object[] { Path.GetDirectoryName(alvo) });
                tipoDoAtalho.InvokeMember("Description", BindingFlags.SetProperty, null, atalho, new object[] { "Abre o GTA V com o GTA Acessível falando." });
                tipoDoAtalho.InvokeMember("Save", BindingFlags.InvokeMethod, null, atalho, null);
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }
}

using System;
using System.IO;

namespace GtaAcessivel.Nucleo
{
    /// <summary>
    /// Log simples em scripts/GtaAcessivel/log.txt, pra investigar problemas
    /// sem precisar de tela.
    /// </summary>
    public static class Log
    {
        private static readonly object Trava = new object();

        public static string Arquivo => Path.Combine(Caminhos.PastaDoMod, "log.txt");

        public static void Limpar()
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDoMod);
                File.WriteAllText(Arquivo, string.Empty);
            }
            catch
            {
                // Log nunca pode derrubar o mod.
            }
        }

        public static void Info(string mensagem) => Escrever("INFO", mensagem);

        public static void Erro(string mensagem, Exception ex = null) =>
            Escrever("ERRO", ex == null ? mensagem : mensagem + " " + ex);

        private static void Escrever(string nivel, string mensagem)
        {
            try
            {
                lock (Trava)
                {
                    Directory.CreateDirectory(Caminhos.PastaDoMod);
                    File.AppendAllText(Arquivo,
                        $"[{DateTime.Now:HH:mm:ss}] {nivel}: {mensagem}{Environment.NewLine}");
                }
            }
            catch
            {
                // Log nunca pode derrubar o mod.
            }
        }
    }
}

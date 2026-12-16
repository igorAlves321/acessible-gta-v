using System;
using System.IO;

namespace GtaAcessivel
{
    /// <summary>
    /// Log em Documentos\Rockstar Games\GTA V\ModSettings\gtaAcessivel.log.
    /// Recomeça a cada vez que o jogo abre.
    /// </summary>
    public static class Log
    {
        private static readonly object Trava = new object();

        public static void Limpar()
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                File.WriteAllText(Caminhos.ArquivoDeLog, string.Empty);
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
                    Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                    File.AppendAllText(Caminhos.ArquivoDeLog,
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

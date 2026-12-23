using System;
using System.IO;

namespace GtaAcessivel
{
    /// <summary>
    /// Diário do piloto, em ModSettings\gtaAcessivel-piloto.log: o que ele viu mudar
    /// no jogo, o modo que escolheu e por quê. Quando der errado numa missão, é aqui
    /// que se lê o motivo, sem precisar ver a tela. Recomeça a cada vez que o jogo abre.
    /// </summary>
    internal static class DiarioDoPiloto
    {
        public static void Limpar()
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                File.WriteAllText(Caminhos.ArquivoDoDiarioDoPiloto, string.Empty);
            }
            catch
            {
                // O diário nunca pode derrubar o mod.
            }
        }

        public static void Viu(EventoDoPiloto evento) => Escrever("viu: " + evento.Texto);

        public static void Situacao(string retrato) => Escrever("situação: " + retrato);

        public static void Decidiu(Decisao antes, Decisao agora)
        {
            string de = antes == null ? "" : NomeDoModo.NoDiario(antes.Modo) + " -> ";
            Escrever("modo: " + de + NomeDoModo.NoDiario(agora.Modo) + ", porque " + agora.Motivo);
        }

        public static void Anotar(string texto) => Escrever(texto);

        private static void Escrever(string texto)
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                File.AppendAllText(Caminhos.ArquivoDoDiarioDoPiloto,
                    $"[{DateTime.Now:HH:mm:ss}] {texto}{Environment.NewLine}");
            }
            catch
            {
                // O diário nunca pode derrubar o mod.
            }
        }
    }
}

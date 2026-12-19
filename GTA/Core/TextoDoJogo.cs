using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Textos que vêm do próprio jogo, no idioma em que ele está. Devolve null
    /// quando o texto não serve pra ser falado, pra cada recurso usar a sua reserva.
    /// </summary>
    public static class TextoDoJogo
    {
        /// <summary>Texto de uma chave do jogo (ex.: "PM_SCR_MAP"), ou null se o jogo não tiver.</summary>
        public static string DaChave(string chave)
        {
            string texto = Game.GetLocalizedString(chave);
            if (string.IsNullOrWhiteSpace(texto) || texto == chave || texto == "NULL")
                return null;

            return SemGritar(texto.Trim());
        }

        /// <summary>
        /// Lê um texto do jogo, ou devolve null quando ele falha, vem vazio,
        /// "NULL", "CARNOTFOUND" ou com códigos de formatação "~".
        /// </summary>
        public static string Ler(Func<string> ler)
        {
            string texto;
            try
            {
                texto = ler();
            }
            catch
            {
                // O chamador sempre tem um texto reserva, então não some nada da fala.
                return null;
            }

            if (string.IsNullOrWhiteSpace(texto))
                return null;

            texto = texto.Trim();
            bool invalido = texto == "NULL" || texto == "CARNOTFOUND" || texto.IndexOf('~') >= 0;
            return invalido ? null : texto;
        }

        /// <summary>
        /// Texto todo em maiúsculas ("CONFIGURAÇÕES") é soletrado ou gritado
        /// pelo leitor de tela. Deixa só a primeira letra maiúscula.
        /// </summary>
        private static string SemGritar(string texto)
        {
            return texto == texto.ToUpper(Idioma.PtBr)
                ? texto.Substring(0, 1) + texto.Substring(1).ToLower(Idioma.PtBr)
                : texto;
        }
    }
}

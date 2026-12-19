using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Textos que vêm do próprio jogo, no idioma em que ele está. Devolve null
    /// quando o texto não serve pra ser falado, pra cada recurso usar a sua reserva.
    /// </summary>
    public static class TextoDoJogo
    {
        private static readonly Regex CodigoDeFormatacao = new Regex("~[^~]*~", RegexOptions.Compiled);
        private static readonly Regex Lacuna = new Regex("~(a|1)~", RegexOptions.Compiled);
        private static readonly Regex Marcacao = new Regex("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Espacos = new Regex("\\s+", RegexOptions.Compiled);

        private static bool JogoNoIdiomaDoMod
        {
            get
            {
                switch (Game.Language)
                {
                    case Language.Portuguese: return Idioma.Atual == Idioma.Portugues;
                    case Language.American: return Idioma.Atual == "en";
                    case Language.Spanish:
                    case Language.Mexican: return Idioma.Atual == "es";
                    default: return false;
                }
            }
        }

        /// <summary>Texto de uma chave do jogo (ex.: "PM_SCR_MAP"), ou null se o jogo não tiver.</summary>
        public static string DaChave(string chave)
        {
            string texto = Game.GetLocalizedString(chave);
            if (string.IsNullOrWhiteSpace(texto) || texto == chave || texto == "NULL")
                return null;

            return (JogoNoIdiomaDoMod ? null : Idioma.DoJogo(chave)) ?? SemGritar(texto.Trim());
        }

        /// <summary>Texto pelo hash da chave, sem os códigos de cor e de botão, ou null se o jogo não tiver.</summary>
        public static string DoHash(int hash)
        {
            string texto = Game.GetLocalizedString(hash);
            if (string.IsNullOrWhiteSpace(texto) || texto == "NULL")
                return null;

            return CodigoDeFormatacao.Replace(texto, " ").Trim();
        }

        /// <summary>
        /// Texto de uma chave com as lacunas preenchidas na ordem, como o jogo faz
        /// (ex.: "Você ganhou ~1~"). Null se não existe ou se faltou uma parte.
        /// </summary>
        public static string ComPartes(string chave, IReadOnlyList<string> partes)
        {
            string texto = Game.GetLocalizedString(chave);
            if (string.IsNullOrWhiteSpace(texto) || texto == chave || texto == "NULL")
                return null;

            int usadas = 0;
            bool faltou = false;
            texto = Lacuna.Replace(texto, _ =>
            {
                string parte = usadas < partes.Count ? partes[usadas] : null;
                usadas++;
                faltou |= parte == null;
                return parte ?? "";
            });
            if (faltou)
                return null;

            texto = CodigoDeFormatacao.Replace(Marcacao.Replace(texto, " "), " ");
            return Espacos.Replace(texto, " ").Trim();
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
            return texto == texto.ToUpper(Idioma.Cultura)
                ? texto.Substring(0, 1) + texto.Substring(1).ToLower(Idioma.Cultura)
                : texto;
        }
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace GtaAcessivel
{
    /// <summary>
    /// Acha um prazo escrito num texto do jogo, em português, inglês ou espanhol:
    /// "1:30", "2 minutos", "30 seconds", "un minuto y 20 segundos". Devolve em segundos.
    /// </summary>
    internal static class TempoNoTexto
    {
        /// <summary>Menos que isso não é prazo de missão (é "2 segundos de cena").</summary>
        private const int MinimoS = 5;

        /// <summary>Mais que isso é hora do dia ou conversa, não cronômetro.</summary>
        private const int MaximoS = 30 * 60;

        private const int SegundosPorMinuto = 60;

        private static readonly Regex Relogio = new Regex(@"(?<!\d)(\d{1,2}):([0-5]\d)(?!\d)", RegexOptions.Compiled);

        /// <summary>"às 10:30", "at 6:00": hora do dia, não prazo.</summary>
        private static readonly Regex HoraDoDia = new Regex(
            @"\b(?:às|as|at|a las|a la|until|hasta|até)\s+\d{1,2}:\d{2}",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex Minutos = new Regex(
            @"(?<n>\d+|" + Numerais() + @")\s*(minutos?|minutes?|mins?)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex Segundos = new Regex(
            @"(?<n>\d+|" + Numerais() + @")\s*(segundos?|seconds?|secs?)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Números por extenso que aparecem em prazo. Só os que se usam pra tempo.
        private static readonly Dictionary<string, int> PorExtenso = new Dictionary<string, int>
        {
            ["um"] = 1, ["uma"] = 1, ["one"] = 1, ["un"] = 1, ["una"] = 1, ["a"] = 1, ["an"] = 1,
            ["dois"] = 2, ["duas"] = 2, ["two"] = 2, ["dos"] = 2,
            ["três"] = 3, ["tres"] = 3, ["three"] = 3,
            ["quatro"] = 4, ["four"] = 4, ["cuatro"] = 4,
            ["cinco"] = 5, ["five"] = 5,
            ["dez"] = 10, ["ten"] = 10, ["diez"] = 10,
            ["quinze"] = 15, ["fifteen"] = 15, ["quince"] = 15,
            ["vinte"] = 20, ["twenty"] = 20, ["veinte"] = 20,
            ["trinta"] = 30, ["thirty"] = 30, ["treinta"] = 30,
        };

        private static string Numerais() => @"\b(?:um|uma|one|un|una|an?|dois|duas|two|dos|três|tres|three|quatro|four|cuatro|cinco|five|dez|ten|diez|quinze|fifteen|quince|vinte|twenty|veinte|trinta|thirty|treinta)";

        /// <summary>O prazo em segundos, ou false se o texto não traz um que pareça de cronômetro.</summary>
        public static bool TentarLer(string texto, out int segundos)
        {
            segundos = 0;
            if (string.IsNullOrEmpty(texto))
                return false;

            Match relogio = Relogio.Match(texto);
            if (relogio.Success && !HoraDoDia.IsMatch(texto))
                segundos = int.Parse(relogio.Groups[1].Value, CultureInfo.InvariantCulture) * SegundosPorMinuto
                    + int.Parse(relogio.Groups[2].Value, CultureInfo.InvariantCulture);
            else
                segundos = Somar(Minutos, texto) * SegundosPorMinuto + Somar(Segundos, texto);

            return segundos >= MinimoS && segundos <= MaximoS;
        }

        /// <summary>"1 minuto e 30 segundos" soma as duas partes; aqui, só a primeira de cada unidade.</summary>
        private static int Somar(Regex unidade, string texto)
        {
            Match achou = unidade.Match(texto);
            if (!achou.Success)
                return 0;

            string numero = achou.Groups["n"].Value.ToLowerInvariant();
            if (int.TryParse(numero, NumberStyles.None, CultureInfo.InvariantCulture, out int valor))
                return valor;
            return PorExtenso.TryGetValue(numero, out valor) ? valor : 0;
        }
    }
}

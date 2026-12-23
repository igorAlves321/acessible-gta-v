using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GtaAcessivel
{
    /// <summary>
    /// Nomes que uma cena ainda sem roteiro pode ter, montados pelo jeito que o jogo
    /// dá nome às cenas de uma missão: o começo do nome ("armenian_3") seguido de
    /// "_int", "_ext" ou "_mcs_N", com ou sem "_concat". Os começos vêm das cenas
    /// que já estão no arquivo de audiodescrição. Serve só pra anotar no log o nome
    /// de uma cena nova, pra depois escrever o roteiro dela.
    /// </summary>
    internal static class NomesProvaveis
    {
        // As missões da história têm no máximo uns 10 trechos de cena com número.
        private const int MaiorNumeroDeCena = 12;

        private static readonly Regex Comeco = new Regex(@"^(.+?)_(int|ext|mcs)(_|$)", RegexOptions.IgnoreCase);

        public static IEnumerable<string> Montar(IEnumerable<string> conhecidos)
        {
            var vistos = new HashSet<string>(conhecidos.Select(nome => nome.ToLowerInvariant()));
            foreach (string comeco in Comecos(vistos))
            {
                foreach (string nome in DoComeco(comeco))
                {
                    if (vistos.Add(nome))
                        yield return nome;
                }
            }
        }

        private static IEnumerable<string> Comecos(IEnumerable<string> nomes) =>
            nomes.Select(nome => Comeco.Match(nome))
                .Where(achado => achado.Success)
                .Select(achado => achado.Groups[1].Value)
                .Distinct();

        private static IEnumerable<string> DoComeco(string comeco)
        {
            yield return comeco + "_int";
            yield return comeco + "_ext";
            for (int numero = 1; numero <= MaiorNumeroDeCena; numero++)
            {
                yield return comeco + "_mcs_" + numero;
                yield return comeco + "_mcs_" + numero + "_concat";
            }
        }
    }
}

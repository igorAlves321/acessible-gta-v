using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace GtaAcessivel
{
    /// <summary>
    /// O settings.xml, onde o jogo grava as opções de gráficos. Só é lido quando o
    /// jogador para numa delas, e de novo só se o arquivo mudou.
    /// </summary>
    internal static class ArquivoDeGraficos
    {
        private static readonly Regex Linha = new Regex("<(\\w+)\\s+value=\"([^\"]*)\"", RegexOptions.Compiled);

        private static Dictionary<string, string> _valores = new Dictionary<string, string>();
        private static DateTime _gravadoEm;
        private static bool _avisouErro;

        private static string Arquivo =>
            Path.Combine(Path.GetDirectoryName(Caminhos.PastaDeConfiguracao), "settings.xml");

        /// <summary>O valor como está no arquivo, ou null se ele não tem essa linha.</summary>
        public static string Valor(string chave)
        {
            try
            {
                AtualizarSeMudou();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Quem pede o valor recebe null e diz que não consegue ler.
                _valores.Clear();
                if (!_avisouErro)
                {
                    // Só o tipo: a mensagem do erro traz a pasta, com o nome do usuário.
                    Log.Erro("Menu de pausa: não deu pra ler o settings.xml. " + ex.GetType().Name + ".");
                }

                _avisouErro = true;
            }

            return _valores.TryGetValue(chave, out string valor) ? valor : null;
        }

        private static void AtualizarSeMudou()
        {
            DateTime gravadoEm = File.GetLastWriteTimeUtc(Arquivo);
            if (gravadoEm == _gravadoEm)
                return;

            var valores = new Dictionary<string, string>();
            foreach (Match linha in Linha.Matches(File.ReadAllText(Arquivo)))
                valores[linha.Groups[1].Value] = linha.Groups[2].Value;

            _valores = valores;
            _gravadoEm = gravadoEm;
        }
    }
}

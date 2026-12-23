using System;
using System.Collections.Generic;
using System.IO;

namespace GtaAcessivel
{
    /// <summary>
    /// Lê as fichas de missão de scripts\GtaAcessivel\fichas-de-missao.txt:
    ///
    ///   [armenian1]
    ///   policia=ignorar
    ///
    /// Cada bloco começa com o nome do script da missão entre colchetes, e as linhas
    /// embaixo são as opções dela. Linha com # é comentário. Uma opção errada vira
    /// linha no log e é pulada: o resto da ficha continua valendo.
    /// </summary>
    internal static class FichasDeMissao
    {
        public const string NomeDoArquivo = "fichas-de-missao.txt";

        public static List<FichaDaMissao> Carregar(string arquivo)
        {
            var fichas = new List<FichaDaMissao>();
            if (!File.Exists(arquivo))
            {
                Log.Info("Fichas de missão: " + arquivo + " não existe. Todas as missões seguem a regra padrão.");
                return fichas;
            }

            try
            {
                Ler(File.ReadAllLines(arquivo), fichas);
                Log.Info("Fichas de missão: " + fichas.Count + " carregadas.");
            }
            catch (Exception ex)
            {
                Log.Erro("Fichas de missão: não deu pra ler " + arquivo + ".", ex);
            }

            return fichas;
        }

        /// <summary>Separada do arquivo pra dar pra testar com texto.</summary>
        public static void Ler(IEnumerable<string> linhas, List<FichaDaMissao> fichas)
        {
            FichaDaMissao atual = null;
            int numero = 0;
            foreach (string bruta in linhas)
            {
                numero++;
                string linha = SemComentario(bruta);
                if (linha.Length == 0)
                    continue;

                if (linha.StartsWith("[") && linha.EndsWith("]"))
                {
                    atual = new FichaDaMissao(linha.Substring(1, linha.Length - 2).Trim().ToLowerInvariant());
                    fichas.Add(atual);
                    continue;
                }

                int igual = linha.IndexOf('=');
                if (atual == null || igual <= 0)
                {
                    Log.Erro("Fichas de missão, linha " + numero + ": esperava [script] ou opção=valor. Pulei: " + linha);
                    continue;
                }

                string opcao = linha.Substring(0, igual).Trim().ToLowerInvariant();
                string valor = linha.Substring(igual + 1).Trim().ToLowerInvariant();
                if (!Aplicar(atual, opcao, valor))
                    Log.Erro("Fichas de missão, linha " + numero + ": opção ou valor que não conheço. Pulei: " + linha);
            }
        }

        private static bool Aplicar(FichaDaMissao ficha, string opcao, string valor)
        {
            switch (opcao)
            {
                case "policia":
                    switch (valor)
                    {
                        case "padrao": ficha.Policia = PoliciaNaFicha.Padrao; return true;
                        case "ignorar": ficha.Policia = PoliciaNaFicha.Ignorar; return true;
                        case "fugir": ficha.Policia = PoliciaNaFicha.Fugir; return true;
                        default: return false;
                    }
                default:
                    return false;
            }
        }

        private static string SemComentario(string linha)
        {
            int cerquilha = linha.IndexOf('#');
            return (cerquilha >= 0 ? linha.Substring(0, cerquilha) : linha).Trim();
        }
    }
}

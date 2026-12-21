using System;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace GtaAcessivel
{
    /// <summary>Uma versão publicada do mod: o número e de onde baixar o pacote.</summary>
    internal sealed class VersaoPublicada
    {
        public VersaoPublicada(Version numero, string enderecoDoPacote)
        {
            Numero = numero;
            EnderecoDoPacote = enderecoDoPacote;
        }

        public Version Numero { get; }
        public string EnderecoDoPacote { get; }
    }

    /// <summary>
    /// Pergunta ao GitHub qual é a versão mais nova do mod. Roda fora da thread
    /// do script: aqui não pode ter native nem Fala. Não manda nada do jogador,
    /// só um nome genérico de programa, que a API do GitHub exige.
    /// </summary>
    internal static class VersoesPublicadas
    {
        private const string Versoes = "https://api.github.com/repos/igorAlves321/acessible-gta-v/releases?per_page=20";
        private const string NomeDoPrograma = "GtaAcessivel";

        // O pacote de cada versão se chama assim, e é ele que o atualizador instala.
        private static readonly Regex NomeDoPacote = new Regex(@"^GtaAcessivel-v[\d.]+\.zip$", RegexOptions.IgnoreCase);

        /// <summary>A versão que está rodando, tirada da própria DLL.</summary>
        public static Version Atual
        {
            get
            {
                Version v = typeof(VersoesPublicadas).Assembly.GetName().Version;
                return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
            }
        }

        /// <summary>A mais nova publicada com pacote, ou null se não há nenhuma.</summary>
        public static VersaoPublicada MaisNova()
        {
            JArray versoes = JArray.Parse(LerTexto(Versoes));
            return versoes
                .Where(v => !(bool)v["draft"])
                .Select(Ler)
                .Where(v => v != null)
                .OrderByDescending(v => v.Numero)
                .FirstOrDefault();
        }

        public static void Baixar(string endereco, string arquivo)
        {
            using (WebClient cliente = Cliente())
                cliente.DownloadFile(endereco, arquivo);
        }

        private static VersaoPublicada Ler(JToken versao)
        {
            Version numero = Numero((string)versao["tag_name"]);
            JToken pacote = versao["assets"]?.FirstOrDefault(a => NomeDoPacote.IsMatch((string)a["name"] ?? ""));
            if (numero == null || pacote == null)
                return null;
            return new VersaoPublicada(numero, (string)pacote["browser_download_url"]);
        }

        /// <summary>"v0.2.0" ou "v0.2.0-teste" viram 0.2.0. Etiqueta fora disso é ignorada.</summary>
        private static Version Numero(string etiqueta)
        {
            Match numero = Regex.Match(etiqueta ?? "", @"^v?(\d+)\.(\d+)(?:\.(\d+))?");
            if (!numero.Success)
                return null;
            int build = numero.Groups[3].Success ? int.Parse(numero.Groups[3].Value) : 0;
            return new Version(int.Parse(numero.Groups[1].Value), int.Parse(numero.Groups[2].Value), build);
        }

        private static string LerTexto(string endereco)
        {
            using (WebClient cliente = Cliente())
                return cliente.DownloadString(endereco);
        }

        private static WebClient Cliente()
        {
            // O .NET Framework 4.8 nem sempre liga o TLS 1.2 sozinho, e o GitHub só aceita ele pra cima.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var cliente = new WebClient();
            cliente.Headers[HttpRequestHeader.UserAgent] = NomeDoPrograma;
            return cliente;
        }
    }
}

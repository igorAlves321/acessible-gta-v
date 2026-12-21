using System.Net;

namespace GtaAcessivel.Instalador
{
    /// <summary>Downloads do instalador. Sem dado nenhum do jogador: só um nome genérico de programa.</summary>
    internal static class Internet
    {
        private const string NomeDoPrograma = "GtaAcessivel-Instalador";

        static Internet()
        {
            // O .NET Framework 4.8 nem sempre liga o TLS 1.2 sozinho, e o GitHub só aceita ele pra cima.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public static string LerTexto(string endereco)
        {
            using (WebClient cliente = Cliente())
                return cliente.DownloadString(endereco);
        }

        public static void Baixar(string endereco, string arquivo)
        {
            using (WebClient cliente = Cliente())
                cliente.DownloadFile(endereco, arquivo);
        }

        private static WebClient Cliente()
        {
            var cliente = new WebClient();
            // A API do GitHub recusa pedido sem nome de programa.
            cliente.Headers[HttpRequestHeader.UserAgent] = NomeDoPrograma;
            return cliente;
        }
    }
}

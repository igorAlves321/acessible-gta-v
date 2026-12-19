using System.Collections.Generic;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Os nove lugares da tela inicial, com o app de cada um.</summary>
    internal sealed class TelaInicialDoCelular : ListaDoCelular
    {
        private const int TotalDeLugares = 9;
        private const int TotalDeApps = 36;
        private const int TamanhoDoApp = 15;

        private const string ChaveDeMensagens = "CELL_1";
        private const string ChaveDeEmail = "CELL_5";

        // A chave do texto que o jogo mostra e o nome que o mod fala. Salvar e as
        // configurações são o mesmo script, então só a chave separa os dois.
        private static readonly Dictionary<string, string> Nomes = new Dictionary<string, string>
        {
            ["CELL_0"] = "Contatos",
            [ChaveDeMensagens] = "Mensagens",
            ["CELL_2"] = "Internet",
            [ChaveDeEmail] = "E-mail",
            ["CELL_7"] = "Câmera",
            ["CELL_16"] = "Configurações do celular",
            ["CELL_23"] = "Checklist",
            ["CELL_28"] = "Trackify",
            ["CELL_32"] = "Salvar o jogo",
        };

        public override bool DaPraLer =>
            MemoriaDoCelular.Global(MemoriaDoCelular.AppDoLugar).Inteiro() >= TotalDeLugares
            && MemoriaDoCelular.Global(MemoriaDoCelular.Apps).ListaTem(TotalDeApps);

        public override string Linha(int linha)
        {
            if (linha >= TotalDeLugares)
                return null;
            if (MemoriaDoCelular.Global(MemoriaDoCelular.LugarOcupado).GetArrayItem(linha, 1).Inteiro() == 0)
                return Texto.De("Vazio");

            int indice = MemoriaDoCelular.Global(MemoriaDoCelular.AppDoLugar).GetArrayItem(linha, 1).Inteiro();
            if (indice < 0 || indice >= TotalDeApps)
                return null;

            GlobalVariable app = MemoriaDoCelular.Global(MemoriaDoCelular.Apps).GetArrayItem(indice, TamanhoDoApp);
            string chave = app.Texto();
            string nome = Nomes.TryGetValue(chave, out string falado) ? Texto.De(falado) : TextoDoJogo.DaChave(chave);
            return nome == null ? null : nome + Novidades(chave);
        }

        private static string Novidades(string chave)
        {
            if (chave == ChaveDeMensagens)
                return Quantas(MensagensDoCelular.NaoLidas(), "{0} nova", "{0} novas");
            return chave == ChaveDeEmail ? Quantas(EmailsDoCelular.NaoLidos(), "{0} novo", "{0} novos") : "";
        }

        private static string Quantas(int total, string uma, string varias) =>
            total <= 0 ? "" : ", " + Texto.De(total == 1 ? uma : varias, total);
    }
}

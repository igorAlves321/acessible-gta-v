using System.Collections.Generic;
using System.Linq;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>As mensagens de texto, da mais nova pra mais velha, como o jogo mostra.</summary>
    internal sealed class MensagensDoCelular : ListaDoCelular
    {
        private const int TotalDeMensagens = 35;
        private const int TamanhoDaMensagem = 104;

        private const int CampoDoRemetente = 17;
        private const int CampoDaData = 18;
        private const int CampoExiste = 24;
        private const int CampoLida = 28;
        private const int CampoPedeResposta = 29;
        private const int CampoDaPraLigar = 30;
        private const int CampoDoTipo = 32;
        private const int CampoDaParte = 33;
        private const int CampoDoNumero = 49;
        private const int CampoDoRemetenteEscrito = 50;
        private const int CampoDasPartesAMais = 66;
        private const int CampoDaSegundaParte = 67;
        private const int CampoDaTerceiraParte = 83;
        private const int CampoDosDonos = 99;

        private const int RemetenteEscrito = 145;
        private const string ChaveDoConviteSemRecusa = "CELL_FINV";

        private enum Tipo { SoTexto = 0, ComParte = 1, ComNumero = 2, ComParteENumero = 3 }

        public override bool DaPraLer => MemoriaDoCelular.Mensagens.ListaTem(TotalDeMensagens);

        public static int NaoLidas()
        {
            return MemoriaDoCelular.Mensagens.ListaTem(TotalDeMensagens)
                ? DoDono().Count(m => m.Campo(CampoLida).Inteiro() == 0)
                : 0;
        }

        public override string Linha(int linha)
        {
            GlobalVariable? mensagem = NaLinha(linha);
            if (mensagem == null)
                return DoDono().Any() ? null : Texto.De("Nenhuma mensagem");

            string remetente = Remetente(mensagem.Value);
            if (remetente == null)
                return null;

            bool nova = mensagem.Value.Campo(CampoLida).Inteiro() == 0;
            return nova ? Texto.De("{0}, nova", remetente) : remetente;
        }

        public override string Conteudo(int linha)
        {
            GlobalVariable? mensagem = NaLinha(linha);
            return mensagem == null
                ? null
                : ComoResponder(mensagem.Value, Corpo(mensagem.Value) ?? Texto.De(TextoSemLeitura));
        }

        /// <summary>Em algumas mensagens o Esc não volta, e sim recusa: sem avisar, o jogador recusaria sem querer.</summary>
        private static string ComoResponder(GlobalVariable mensagem, string corpo)
        {
            if (mensagem.Campo(CampoPedeResposta).Inteiro() > 0)
            {
                return mensagem.Texto() == ChaveDoConviteSemRecusa
                    ? Frase.ComPonto(corpo) + " " + Texto.De("Enter aceita.")
                    : ChamadaDoCelular.ComSimENao(corpo);
            }

            return mensagem.Campo(CampoDaPraLigar).Inteiro() == 1
                ? Frase.ComPonto(corpo) + " " + Texto.De("Enter faz uma ligação.")
                : corpo;
        }

        private static GlobalVariable? NaLinha(int linha)
        {
            // Empate na data: o jogo fica com a última da memória.
            List<GlobalVariable> emOrdem = DoDono().Reverse().OrderByDescending(Data).ToList();
            return linha < emOrdem.Count ? emOrdem[linha] : (GlobalVariable?)null;
        }

        private static IEnumerable<GlobalVariable> DoDono()
        {
            int dono = MemoriaDoCelular.Dono;
            return Enumerable.Range(0, TotalDeMensagens)
                .Select(i => MemoriaDoCelular.Mensagens.GetArrayItem(i, TamanhoDaMensagem))
                .Where(m => m.Campo(CampoExiste).Inteiro() != 0
                    && m.Campo(CampoDosDonos).GetArrayItem(dono, 1).Inteiro() == 1);
        }

        /// <summary>Segundo, minuto, hora, dia, mês e ano viram um número só, que cresce com o tempo.</summary>
        private static long Data(GlobalVariable mensagem)
        {
            GlobalVariable data = mensagem.Campo(CampoDaData);
            long meses = data.Campo(5).Inteiro() * 12L + data.Campo(4).Inteiro();
            long dias = meses * 32 + data.Campo(3).Inteiro();
            return ((dias * 24 + data.Campo(2).Inteiro()) * 60 + data.Campo(1).Inteiro()) * 60 + data.Inteiro();
        }

        private static string Remetente(GlobalVariable mensagem)
        {
            int contato = mensagem.Campo(CampoDoRemetente).Inteiro();
            return contato == RemetenteEscrito
                ? mensagem.Campo(CampoDoRemetenteEscrito).Texto()
                : ContatosDoCelular.Nome(contato);
        }

        private static string Corpo(GlobalVariable mensagem)
        {
            var partes = new List<string>();
            var tipo = (Tipo)mensagem.Campo(CampoDoTipo).Inteiro();
            switch (tipo)
            {
                case Tipo.SoTexto:
                    break;
                case Tipo.ComParte:
                    partes.Add(mensagem.Campo(CampoDaParte).Texto());
                    break;
                case Tipo.ComNumero:
                    partes.Add(mensagem.Campo(CampoDoNumero).Inteiro().ToString());
                    break;
                case Tipo.ComParteENumero:
                    partes.Add(mensagem.Campo(CampoDaParte).Texto());
                    partes.Add(mensagem.Campo(CampoDoNumero).Inteiro().ToString());
                    break;
                default:
                    return null;
            }

            int aMais = tipo == Tipo.ComParte || tipo == Tipo.ComParteENumero
                ? mensagem.Campo(CampoDasPartesAMais).Inteiro()
                : 0;
            if (aMais >= 1)
                partes.Add(TextoOuChave(mensagem.Campo(CampoDaSegundaParte).Texto()));
            if (aMais >= 2)
                partes.Add(TextoOuChave(mensagem.Campo(CampoDaTerceiraParte).Texto()));

            return TextoDoJogo.ComPartes(mensagem.Texto(), partes);
        }

        private static string TextoOuChave(string texto) => TextoDoJogo.DaChave(texto) ?? texto;
    }
}

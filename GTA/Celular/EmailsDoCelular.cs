using System.Collections.Generic;
using System.Linq;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>A caixa de entrada: o jogo guarda os 16 últimos e-mails numa roda, e mostra do mais novo pro mais velho.</summary>
    internal sealed class EmailsDoCelular : ListaDoCelular
    {
        private const int EmailsNaRoda = 16;
        private const int TamanhoDaCaixa = 120;
        private const int CampoDaPosicao = 1;
        private const int CampoDaConversa = 18;
        private const int CampoLido = 69;
        private const int CampoMontado = 86;

        private const int TamanhoDaConversa = 46;
        private const int CampoDosEmailsDaConversa = 32;

        private const int TamanhoDoEmail = 12;
        private const int CampoDoCorpo = 1;
        private const int CampoDoRemetente = 2;

        // E-mail com nome ou número trocado na hora fica numa lista à parte.
        private const int TotalDeMontados = 7;
        private const int TamanhoDoMontado = 203;
        private const int CampoDaConversaMontada = 1;
        private const int CampoDosEmailsMontados = 10;
        private const int TamanhoDoEmailMontado = 48;
        private const int CampoTemOutroCorpo = 1;
        private const int CampoDoOutroCorpo = 2;
        private const int CampoDoTotalDePartes = 6;
        private const int CampoDasPartes = 7;
        private const int TamanhoDaParte = 4;
        private const int MaximoDePartes = 10;
        private const int PrimeiroEmailDeRenda = 72;
        private const int UltimoEmailDeRenda = 74;

        // O número do texto com o nome de cada remetente, na ordem do jogo (appemail.c).
        private static readonly int[] TextoDoRemetente =
        {
            1, 7, 10, 4, 13, 30, 37, 40, 53, 56, 59, 79, 82, 85, 88, 107, 115, 143, 146, 153, 158, 164,
            183, 188, 191, 207, 220, 227, 234, 243, 250, 263, 270, 320, 341, 349, 353, 358, 361, 370,
            377, 380, 383, 385, 388, 391, 394, 397, 400, 403, 406, 409, 412, 415, 466, 469, 490, 493,
            496, 499, 502, 505, 508, 641, 644, 653,
        };

        public override bool DaPraLer =>
            MemoriaDoCelular.DonoConhecido && Caixa().Campo(CampoLido).ListaTem(EmailsNaRoda);

        public static int NaoLidos() => MemoriaDoCelular.DonoConhecido
            ? MemoriaDoCelular.Global(MemoriaDoCelular.EmailsNaoLidos).Campo(MemoriaDoCelular.Dono).Inteiro()
            : 0;

        public override string Linha(int linha)
        {
            if (Total() == 0)
                return Texto.De("Nenhum e-mail");

            int? lugar = LugarNaRoda(linha);
            if (lugar == null)
                return null;

            GlobalVariable? ficha = Email(lugar.Value, out _);
            if (ficha == null)
                return null;

            string remetente = Remetente(ficha.Value);
            string assunto = TextoNumero(ficha.Value.Inteiro());
            if (assunto == null)
                return null;

            bool novo = Caixa().Campo(CampoLido).GetArrayItem(lugar.Value, 1).Inteiro() == 0;
            string email = (remetente == null ? "" : remetente + ": ") + assunto;
            return novo ? Texto.De("{0}, novo", email) : email;
        }

        public override string Conteudo(int linha)
        {
            int? lugar = LugarNaRoda(linha);
            if (lugar == null)
                return null;

            GlobalVariable? email = Email(lugar.Value, out GlobalVariable? montado);
            if (email == null)
                return null;

            return Corpo(email.Value, montado) ?? Texto.De(TextoSemLeitura);
        }

        private static string Corpo(GlobalVariable email, GlobalVariable? montado)
        {
            string chave = Chave(email.Campo(CampoDoCorpo).Inteiro());
            var partes = new List<string>();
            if (montado != null)
            {
                // O jogo troca o corpo destes por uma tabela de valores que o mod não lê.
                int numero = montado.Value.Inteiro();
                if (numero >= PrimeiroEmailDeRenda && numero <= UltimoEmailDeRenda)
                    return null;

                if (montado.Value.Campo(CampoTemOutroCorpo).Inteiro() != 0)
                    chave = montado.Value.Campo(CampoDoOutroCorpo).Texto();

                int total = montado.Value.Campo(CampoDoTotalDePartes).Inteiro();
                if (total < 0 || total > MaximoDePartes)
                    return null;
                partes.AddRange(Enumerable.Range(0, total).Select(i => TextoDoJogo.DaChave(
                    montado.Value.Campo(CampoDasPartes).GetArrayItem(i, TamanhoDaParte).Texto())));
            }

            return TextoDoJogo.ComPartes(chave, partes);
        }

        private static GlobalVariable Caixa() =>
            MemoriaDoCelular.Global(MemoriaDoCelular.CaixasDeEmail).GetArrayItem(MemoriaDoCelular.Dono, TamanhoDaCaixa);

        private static int Total() => Caixa().Inteiro();

        private static int? LugarNaRoda(int linha)
        {
            int total = Total();
            if (linha >= total || linha >= EmailsNaRoda)
                return null;
            return (total - 1 - linha) % EmailsNaRoda;
        }

        private static GlobalVariable? Email(int lugar, out GlobalVariable? montado)
        {
            montado = null;
            GlobalVariable caixa = Caixa();
            int conversa = caixa.Campo(CampoDaConversa).GetArrayItem(lugar, 1).Inteiro();
            int posicao = caixa.Campo(CampoDaPosicao).GetArrayItem(lugar, 1).Inteiro();

            int numero;
            if (caixa.Campo(CampoMontado).GetArrayItem(lugar, 1).Inteiro() == 0)
            {
                numero = MemoriaDoCelular.Global(MemoriaDoCelular.ConversasDeEmail)
                    .GetArrayItem(conversa, TamanhoDaConversa)
                    .Campo(CampoDosEmailsDaConversa).GetArrayItem(posicao, 1).Inteiro();
            }
            else
            {
                GlobalVariable[] achadas = Enumerable.Range(0, TotalDeMontados)
                    .Select(i => MemoriaDoCelular.Global(MemoriaDoCelular.EmailsMontados).GetArrayItem(i, TamanhoDoMontado))
                    .Where(c => c.Campo(CampoDaConversaMontada).Inteiro() == conversa).ToArray();
                if (achadas.Length == 0)
                    return null;

                // Com mais de uma, o jogo fica com a última.
                montado = achadas.Last().Campo(CampoDosEmailsMontados).GetArrayItem(posicao, TamanhoDoEmailMontado);
                numero = montado.Value.Inteiro();
            }

            return MemoriaDoCelular.Global(MemoriaDoCelular.Emails).GetArrayItem(numero, TamanhoDoEmail);
        }

        private static string Remetente(GlobalVariable email)
        {
            int remetente = email.Campo(CampoDoRemetente).Inteiro();
            return remetente < 0 || remetente >= TextoDoRemetente.Length
                ? null
                : TextoNumero(TextoDoRemetente[remetente]);
        }

        private static string Chave(int numero) => "EMSTR_" + numero;

        private static string TextoNumero(int numero) =>
            numero < 0 ? null : TextoDoJogo.ComPartes(Chave(numero), new string[0]);
    }
}

using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O que a tela de chamada espera do jogador agora.</summary>
    internal enum SituacaoDaChamada
    {
        SemChamada,
        Ligando,
        Recebendo,
        Conversando,
        SimOuNao,
        EscolhendoServico,
    }

    /// <summary>
    /// A chamada em andamento e a pergunta que o contato faz nela. Quem desenha
    /// essa tela no jogo é o dialogue_handler.c, e as condições são as dele.
    /// </summary>
    internal static class ChamadaDoCelular
    {
        private const int EtapaDaConversa = 23023;
        private const int ConversaPeloCelular = 23029;
        private const int PerguntaDuranteAFala = 23031;
        private const int Conferencia = 23036;
        private const int SemRecusar = 23070;
        private const int EsperandoResposta = 23076;
        private const int PerguntaDeServico = 23078;
        private const int ChaveDaPergunta = 23165;
        private const int EtapaDoToque = 21648;

        private const int EtapaConversando = 4;
        private const int Tocando = 1;

        private const string ChaveDeQualServico = "CELL_601";
        private const string ChaveDoSim = "CELL_212";
        private const string ChaveDoNao = "CELL_213";

        // Na ordem da tela: bombeiros, ambulância e polícia.
        private static readonly string[] Servicos = { "CELL_603", "CELL_602", "CELL_604" };

        public static SituacaoDaChamada Situacao
        {
            get
            {
                EstadoDoCelular estado = MemoriaDoCelular.Estado;
                if (estado == EstadoDoCelular.Ligando)
                    return SituacaoDaChamada.Ligando;
                if (estado != EstadoDoCelular.EmChamada)
                    return SituacaoDaChamada.SemChamada;
                if (Valor(EtapaDoToque) == Tocando)
                    return SituacaoDaChamada.Recebendo;

                bool temPergunta = Valor(EtapaDaConversa) == EtapaConversando && Ligado(ConversaPeloCelular)
                    && Ligado(EsperandoResposta) && !Ligado(Conferencia);
                if (!temPergunta)
                    return SituacaoDaChamada.Conversando;
                if (Ligado(PerguntaDuranteAFala))
                    return SituacaoDaChamada.SimOuNao;

                // O jogo só mostra as respostas quando o contato termina de falar.
                if (Function.Call<bool>(Hash.IS_MOBILE_PHONE_CALL_ONGOING))
                    return SituacaoDaChamada.Conversando;
                return Ligado(PerguntaDeServico) ? SituacaoDaChamada.EscolhendoServico : SituacaoDaChamada.SimOuNao;
            }
        }

        public static string PerguntaDosServicos =>
            TextoDoJogo.DaChave(ChaveDeQualServico) ?? Texto.De("Qual serviço?");

        public static string Servico(int linha) =>
            linha >= 0 && linha < Servicos.Length ? TextoDoJogo.DaChave(Servicos[linha]) : null;

        public static string TextoDeQuemLiga()
        {
            string contato = Contato();
            string quem = contato == null ? Texto.De("Chamada recebida") : Texto.De("{0} está ligando", contato);
            return quem + ". " + (Ligado(SemRecusar) ? Texto.De("Enter atende.") : Texto.De("Enter atende, Esc recusa."));
        }

        public static string TextoDeLigando()
        {
            string contato = Contato();
            return contato == null ? Texto.De("Em chamada") : Texto.De("Em chamada com {0}", contato);
        }

        public static string TextoDoSimOuNao()
        {
            string chave = MemoriaDoCelular.Global(ChaveDaPergunta).Texto();
            string pergunta = TextoDoJogo.DaChave(chave);
            if (pergunta != null && pergunta.IndexOf('~') >= 0)
                pergunta = TextoDoJogo.ComPartes(chave, new string[0]);

            return ComSimENao(pergunta ?? Texto.De("O contato espera uma resposta."));
        }

        /// <summary>A pergunta seguida das duas teclas que respondem.</summary>
        public static string ComSimENao(string pergunta) =>
            Texto.De("{0} Enter: {1}. Esc: {2}.", Frase.ComPonto(pergunta),
                TextoDoJogo.DaChave(ChaveDoSim) ?? Texto.De("sim"), TextoDoJogo.DaChave(ChaveDoNao) ?? Texto.De("não"));

        private static string Contato() => ContatosDoCelular.Nome(MemoriaDoCelular.ContatoEscolhido);

        private static int Valor(int global) => MemoriaDoCelular.Global(global).Inteiro();

        private static bool Ligado(int global) => Valor(global) != 0;
    }
}

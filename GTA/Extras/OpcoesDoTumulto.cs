using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GtaAcessivel
{
    /// <summary>Quem pode entrar nas brigas do tumulto. Gente comum desarmada sempre pode.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum QuemBriga
    {
        SoCivis,
        CivisEGangues,
        CivisEPolicia,
        Todos,
    }

    /// <summary>O quanto cada um se empenha na briga.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum IntensidadeDoTumulto
    {
        /// <summary>Como o jogo faz: cada um briga do jeito dele, e às vezes fica só no empurra-empurra.</summary>
        Calma,

        /// <summary>Mais brigas ao mesmo tempo, e cada um vai pra cima do outro.</summary>
        Empenhada,
    }

    /// <summary>O que a polícia faz com o tumulto. A que vem atrás de você, se tiver estrela, é outra história.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum PoliciaNoTumulto
    {
        Nenhuma,

        /// <summary>Viaturas chamadas pra perto das brigas, nunca em cima do jogador.</summary>
        VemAoLocal,

        /// <summary>Vem ao local, e os policiais a pé prendem brigões, um de cada vez.</summary>
        PrendeBrigoes,
    }

    /// <summary>O quanto o mod comenta o andamento do tumulto. Perigo pra você é falado em qualquer um.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ComentarioDoTumulto
    {
        /// <summary>Só o que é perigo pra você: tiros, arma sacada perto, quem se vira contra você.</summary>
        Desligado,

        /// <summary>Fases, brigas novas e um boletim curto (brigando e caídos) quando muda.</summary>
        Breve,

        /// <summary>O breve, e o boletim diz também quantos estão armados e onde está a briga mais perto.</summary>
        Detalhado,
    }

    /// <summary>As escolhas do tumulto em palavras, e o que cada uma deixa entrar.</summary>
    public static class OpcoesDoTumulto
    {
        public static string Nome(QuemBriga quem)
        {
            switch (quem)
            {
                case QuemBriga.CivisEGangues: return Texto.De("civis e gangues");
                case QuemBriga.CivisEPolicia: return Texto.De("civis e polícia");
                case QuemBriga.Todos: return Texto.De("todos");
                default: return Texto.De("só civis");
            }
        }

        public static string Nome(IntensidadeDoTumulto intensidade)
        {
            return intensidade == IntensidadeDoTumulto.Empenhada ? Texto.De("multidão empenhada") : Texto.De("mais calma");
        }

        public static string Explicacao(IntensidadeDoTumulto intensidade)
        {
            return intensidade == IntensidadeDoTumulto.Empenhada
                ? Texto.De("Mais brigas ao mesmo tempo, e cada um vai pra cima do outro.")
                : Texto.De("Menos brigas, cada um do seu jeito.");
        }

        public static string Nome(PoliciaNoTumulto policia)
        {
            switch (policia)
            {
                case PoliciaNoTumulto.VemAoLocal: return Texto.De("vem ao local");
                case PoliciaNoTumulto.PrendeBrigoes: return Texto.De("prende brigões");
                default: return Texto.De("nenhuma");
            }
        }

        public static string Nome(ComentarioDoTumulto comentario)
        {
            switch (comentario)
            {
                case ComentarioDoTumulto.Desligado: return Texto.De("desligado");
                case ComentarioDoTumulto.Detalhado: return Texto.De("detalhado");
                default: return Texto.De("breve");
            }
        }

        public static bool AceitaGangues(QuemBriga quem) => quem == QuemBriga.CivisEGangues || quem == QuemBriga.Todos;

        public static bool AceitaPolicia(QuemBriga quem) => quem == QuemBriga.CivisEPolicia || quem == QuemBriga.Todos;

        /// <summary>A mesma escolha, sem a polícia: com o jogador procurado, ela é dele.</summary>
        public static QuemBriga SemPolicia(QuemBriga quem)
        {
            switch (quem)
            {
                case QuemBriga.CivisEPolicia: return QuemBriga.SoCivis;
                case QuemBriga.Todos: return QuemBriga.CivisEGangues;
                default: return quem;
            }
        }
    }
}

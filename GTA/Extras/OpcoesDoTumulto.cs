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

        public static bool AceitaGangues(QuemBriga quem) => quem == QuemBriga.CivisEGangues || quem == QuemBriga.Todos;

        public static bool AceitaPolicia(QuemBriga quem) => quem == QuemBriga.CivisEPolicia || quem == QuemBriga.Todos;
    }
}

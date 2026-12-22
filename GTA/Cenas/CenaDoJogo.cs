using System.Collections.Generic;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O que o jogo diz da cena que está tocando: qual é, em que ponto está e qual
    /// parte toca. O jogo não conta o nome da cena: dá pra perguntar se uma cena
    /// com certo nome é a que está carregada, e só.
    /// </summary>
    internal static class CenaDoJogo
    {
        public static bool Tocando => Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING);

        /// <summary>Milissegundos desde o começo da cena.</summary>
        public static int Tempo => Function.Call<int>(Hash.GET_CUTSCENE_TIME);

        /// <summary>Duração da cena inteira, em milissegundos.</summary>
        public static int Duracao => Function.Call<int>(Hash.GET_CUTSCENE_TOTAL_DURATION);

        /// <summary>Numa cena de partes emendadas, a parte que toca (a primeira é 0).</summary>
        public static int Parte => Function.Call<int>(Hash.GET_CUTSCENE_CONCAT_SECTION_PLAYING);

        /// <summary>O nome da lista que é a cena carregada agora, ou null se nenhum é.</summary>
        public static string QualDestas(IEnumerable<string> nomes)
        {
            foreach (string nome in nomes)
            {
                if (Function.Call<bool>(Hash.HAS_THIS_CUTSCENE_LOADED, nome))
                    return nome;
            }

            return null;
        }
    }
}

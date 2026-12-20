using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O que a pessoa está fazendo com as mãos, que quem enxerga usa pra
    /// reconhecer alguém de longe: fumando, bebendo, no celular, tirando foto.
    ///
    /// Vem dos "cenários" do jogo, as cenas prontas que os pedestres fazem
    /// (nomes dos cenários do próprio jogo). Quem faz isso por animação de missão,
    /// e não por cenário, não aparece aqui.
    /// </summary>
    internal static class HabitoDaPessoa
    {
        private static readonly string[] Fumando = { "WORLD_HUMAN_SMOKING", "WORLD_HUMAN_AA_SMOKE", "WORLD_HUMAN_SMOKING_POT" };
        private static readonly string[] Bebendo = { "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_AA_COFFEE", "WORLD_HUMAN_PARTYING" };
        private static readonly string[] TirandoFoto = { "WORLD_HUMAN_PAPARAZZI", "WORLD_HUMAN_TOURIST_MOBILE", "WORLD_HUMAN_MOBILE_FILM_SHOCKING" };
        private static readonly string[] NoCelular = { "WORLD_HUMAN_STAND_MOBILE", "WORLD_HUMAN_STAND_MOBILE_UPRIGHT" };

        /// <summary>"fumando", "bebendo", "tirando foto", "no celular", ou null.</summary>
        public static string De(Ped pessoa)
        {
            if (Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO, pessoa))
            {
                if (UsaAlgum(pessoa, Fumando))
                    return Texto.De("fumando");
                if (UsaAlgum(pessoa, Bebendo))
                    return Texto.De("bebendo");
                if (UsaAlgum(pessoa, TirandoFoto))
                    return Texto.De("tirando foto");
                if (UsaAlgum(pessoa, NoCelular))
                    return Texto.De("no celular");
            }

            return Function.Call<bool>(Hash.IS_PED_RUNNING_MOBILE_PHONE_TASK, pessoa) ? Texto.De("no celular") : null;
        }

        private static bool UsaAlgum(Ped pessoa, string[] cenarios)
        {
            foreach (string cenario in cenarios)
            {
                if (Function.Call<bool>(Hash.IS_PED_USING_SCENARIO, pessoa, cenario))
                    return true;
            }

            return false;
        }
    }
}

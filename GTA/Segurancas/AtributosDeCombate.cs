using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Os números que SET_PED_COMBAT_ATTRIBUTES, SET_PED_COMBAT_MOVEMENT e
    /// SET_PED_COMBAT_RANGE entendem, com nome, e o jeito de ler e mudar cada um.
    /// </summary>
    internal static class AtributosDeCombate
    {
        // Atributos (SET_PED_COMBAT_ATTRIBUTES).
        public const int PodeUsarCobertura = 0;
        public const int PodeAtirarDoVeiculo = 2;
        public const int PodeSairDoVeiculo = 3;
        public const int SempreLuta = 5;
        public const int LutaDesarmadoContraArmado = 46;

        // Movimento na luta (SET_PED_COMBAT_MOVEMENT).
        public const int MovimentoDefensivo = 1;
        public const int MovimentoAvanca = 2;

        // Distância que ele tenta manter do alvo (SET_PED_COMBAT_RANGE).
        public const int AlcancePerto = 0;
        public const int AlcanceMedio = 1;
        public const int AlcanceLonge = 2;

        public static void Mudar(Ped pessoa, int atributo, bool ligado) =>
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, pessoa, atributo, ligado);

        public static int LerMovimento(Ped pessoa) => Function.Call<int>(Hash.GET_PED_COMBAT_MOVEMENT, pessoa);

        public static void MudarMovimento(Ped pessoa, int movimento) =>
            Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, pessoa, movimento);

        public static int LerAlcance(Ped pessoa) => Function.Call<int>(Hash.GET_PED_COMBAT_RANGE, pessoa);

        public static void MudarAlcance(Ped pessoa, int alcance) =>
            Function.Call(Hash.SET_PED_COMBAT_RANGE, pessoa, alcance);
    }
}

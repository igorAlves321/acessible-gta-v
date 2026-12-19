using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre pessoas que vários recursos fazem.</summary>
    public static class Pessoas
    {
        // Valores de GET_PED_TYPE.
        private const int TipoPolicial = 6;
        private const int TipoSwat = 27;
        private const int TipoSoldado = 29;

        /// <summary>Policial, SWAT ou soldado: quem vem atrás do jogador procurado.</summary>
        public static bool EhDaLei(Ped pessoa)
        {
            int tipo = Function.Call<int>(Hash.GET_PED_TYPE, pessoa);
            return tipo == TipoPolicial || tipo == TipoSwat || tipo == TipoSoldado;
        }

        /// <summary>Uma pessoa enxerga a outra, sem parede nem objeto no meio.</summary>
        public static bool TemLinhaDeVisao(Ped de, Ped ate)
        {
            const int mundoEObjetos = (int)(IntersectFlags.Map | IntersectFlags.Objects);
            return Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, de, ate, mundoEObjetos);
        }
    }
}

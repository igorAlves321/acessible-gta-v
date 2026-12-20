using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O trem de pouso como o jogo diz que ele está.</summary>
    internal enum EstadoDoTrem { Fixo, Embaixo, Descendo, EmCima, Subindo, Quebrado, Desconhecido }

    /// <summary>Lê o trem de pouso do jogo num valor só, pra quem decide não precisar de native.</summary>
    internal static class LeituraDoTrem
    {
        /// <summary>
        /// O estado 2 do GET_LANDING_GEAR_STATE, que o SHVDN não nomeia: o trem subindo
        /// de uma vez, sem animação. A documentação do citizenfx diz que o jogo não usa,
        /// mas, se aparecer, o trem está indo pra cima, e é isso que quem decide precisa saber.
        /// </summary>
        private const VehicleLandingGearState RecolhendoNaHora = (VehicleLandingGearState)2;

        public static EstadoDoTrem De(Vehicle aviao)
        {
            if (!Function.Call<bool>(Hash.GET_VEHICLE_HAS_LANDING_GEAR, aviao))
                return EstadoDoTrem.Fixo;
            if (!Function.Call<bool>(Hash.IS_PLANE_LANDING_GEAR_INTACT, aviao))
                return EstadoDoTrem.Quebrado;

            switch (aviao.LandingGearState)
            {
                case VehicleLandingGearState.Deployed: return EstadoDoTrem.Embaixo;
                case VehicleLandingGearState.Deploying: return EstadoDoTrem.Descendo;
                case VehicleLandingGearState.Retracted: return EstadoDoTrem.EmCima;
                case VehicleLandingGearState.Retracting: return EstadoDoTrem.Subindo;
                case RecolhendoNaHora: return EstadoDoTrem.Subindo;
                case VehicleLandingGearState.Broken: return EstadoDoTrem.Quebrado;
                default: return EstadoDoTrem.Desconhecido;
            }
        }

        /// <summary>
        /// O trem está parado ou indo pro lado contrário do pedido. Fixo, quebrado
        /// ou desconhecido nunca contam: mandar ordem aí não muda nada.
        /// </summary>
        public static bool LongeDe(EstadoDoTrem estado, bool embaixo)
        {
            return embaixo
                ? estado == EstadoDoTrem.EmCima || estado == EstadoDoTrem.Subindo
                : estado == EstadoDoTrem.Embaixo || estado == EstadoDoTrem.Descendo;
        }
    }
}

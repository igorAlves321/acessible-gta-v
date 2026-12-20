using GTA;

namespace GtaAcessivel
{
    /// <summary>Se o jogador está voando ou caindo de paraquedas, e a que altura do que está embaixo.</summary>
    internal static class AlturaDeVoo
    {
        /// <summary>
        /// True voando de avião ou helicóptero (no ar, em qualquer banco) ou de
        /// paraquedas, fechado ou aberto. No chão, taxiando, não conta.
        /// </summary>
        public static bool Medir(Ped eu, out float metros)
        {
            metros = 0f;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            if (veiculo != null)
            {
                if (!veiculo.IsAircraft || !veiculo.IsInAir)
                    return false;

                metros = Veiculos.AlturaDoQueEstaEmbaixo(veiculo, out _);
                return true;
            }

            if (!DeParaquedas(eu))
                return false;

            metros = System.Math.Max(0f, eu.HeightAboveGround);
            return true;
        }

        /// <summary>Caindo com o paraquedas nas costas, abrindo ou planando.</summary>
        public static bool DeParaquedas(Ped eu) => eu.IsInParachuteFreeFall || ParaquedasAberto(eu);

        public static bool ParaquedasAberto(Ped eu) =>
            eu.ParachuteState == ParachuteState.Deploying || eu.ParachuteState == ParachuteState.Gliding;
    }
}

using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>A única parte que mexe no trem.</summary>
    internal static class OrdemDoTrem
    {
        // Valores aceitos pelo CONTROL_LANDING_GEAR.
        private const int Descer = 0;
        private const int Subir = 1;

        public static void Dar(Vehicle aviao, bool embaixo) =>
            Function.Call(Hash.CONTROL_LANDING_GEAR, aviao, embaixo ? Descer : Subir);
    }
}

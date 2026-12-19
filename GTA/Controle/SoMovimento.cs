using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Tira do jogo os botões que o menu do mod usa, pra escolher um item não abrir o
    /// celular nem dar um soco. Andar, olhar, mirar, atirar e dirigir continuam.
    /// </summary>
    internal static class SoMovimento
    {
        private const int GrupoDoJogador = 0;

        private static readonly Control[] Continuam =
        {
            Control.LookLeftRight, Control.LookUpDown, Control.LookBehind,
            Control.MoveLeftRight, Control.MoveUpDown,
            Control.MoveUpOnly, Control.MoveDownOnly, Control.MoveLeftOnly, Control.MoveRightOnly,
            Control.Aim, Control.Attack, Control.Attack2,
            Control.VehicleMoveLeftRight, Control.VehicleMoveUpDown,
            Control.VehicleMoveLeftOnly, Control.VehicleMoveRightOnly,
            Control.VehicleAccelerate, Control.VehicleBrake, Control.VehicleLookBehind,
            Control.VehicleAim, Control.VehicleAttack,
            Control.VehicleFlyThrottleUp, Control.VehicleFlyThrottleDown,
            Control.VehicleFlyYawLeft, Control.VehicleFlyYawRight,
            Control.VehicleFlyRollLeftRight, Control.VehicleFlyPitchUpDown,
            Control.VehicleSubTurnLeftRight, Control.VehicleSubPitchUpDown,
            Control.VehicleSubThrottleUp, Control.VehicleSubThrottleDown,
            Control.ParachuteTurnLeftRight, Control.ParachutePitchUpDown,
            Control.ParachuteBrakeLeft, Control.ParachuteBrakeRight,

            // Pausar sempre pode. O leitor de menu roda depois e troca pelo menu dele.
            Control.FrontendPause, Control.FrontendPauseAlternate,
        };

        /// <summary>
        /// Vale por um frame. Chame antes dos recursos que desligam controles, como o
        /// freio do assistente: senão isto ligaria de volta o que eles desligaram.
        /// </summary>
        public static void NesteFrame()
        {
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, GrupoDoJogador);
            foreach (Control controle in Continuam)
                Function.Call(Hash.ENABLE_CONTROL_ACTION, GrupoDoJogador, (int)controle, true);
        }
    }
}

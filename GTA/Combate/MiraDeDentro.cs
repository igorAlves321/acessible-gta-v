using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    public enum SituacaoDaMiraDeDentro
    {
        /// <summary>O jogador não está mirando de dentro do veículo.</summary>
        NaoMira,

        /// <summary>Mirando pela janela ou numa arma fixa, com a câmera comum do jogo.</summary>
        Mira,

        /// <summary>Mirando, mas a arma tem uma câmera própria, que o mod não sabe virar.</summary>
        CameraPropria,
    }

    /// <summary>
    /// Mirar sentado num veículo: arma de fogo pela janela (do motorista ou do passageiro)
    /// ou uma arma fixa, como a metralhadora de um helicóptero ou a antiaérea.
    /// </summary>
    public static class MiraDeDentro
    {
        public static SituacaoDaMiraDeDentro Situacao(Ped jogador)
        {
            Vehicle veiculo = Veiculos.AtualDe(jogador);
            if (veiculo == null || !BotaoDeMirar())
                return SituacaoDaMiraDeDentro.NaoMira;

            // Quem pilota aeronave mira com ela inteira: virar a câmera não muda pra onde a arma aponta.
            bool pilotando = veiculo.Driver == jogador;
            if (pilotando && veiculo.IsAircraft)
                return SituacaoDaMiraDeDentro.NaoMira;

            bool armaFixa = !pilotando && TemArmaDoVeiculo(jogador);
            if (!armaFixa && !Armas.EhDeFogo(jogador.Weapons.Current))
                return SituacaoDaMiraDeDentro.NaoMira;

            return GameplayCamera.IsRendering ? SituacaoDaMiraDeDentro.Mira : SituacaoDaMiraDeDentro.CameraPropria;
        }

        // O jogo tem um botão de mirar do motorista e outro do passageiro.
        private static bool BotaoDeMirar() =>
            Game.IsControlPressed(Control.VehicleAim) || Game.IsControlPressed(Control.VehiclePassengerAim);

        /// <summary>Está sentado no lugar de uma arma do veículo (torre, metralhadora da porta).</summary>
        private static bool TemArmaDoVeiculo(Ped jogador)
        {
            var arma = new OutputArgument();
            return Function.Call<bool>(Hash.GET_CURRENT_PED_VEHICLE_WEAPON, jogador, arma);
        }
    }
}

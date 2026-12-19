using System;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Estado do veículo em que você está. A pé, todo item diz "sem veículo".</summary>
    public static class MenuDoVeiculo
    {
        // Motor, lataria e tanque vão até 1000 no jogo. Motor abaixo de 0 pega fogo.
        private const float SaudeCheia = 1000f;
        private const float KmhPorMetroPorSegundo = 3.6f;

        // Números do native pra cada roda. Uma roda que o veículo não tem nunca está furada.
        private static readonly int[] Rodas = { 0, 1, 2, 3, 4, 5 };

        public static MenuFalado Criar() => new MenuFalado("Veículo",
            Item("Velocidade", v => (int)Math.Round(v.Speed * KmhPorMetroPorSegundo) + " quilômetros por hora"),
            Item("Veículo", Veiculos.Nome),
            Item("Motor", Motor),
            Item("Lataria", v => Numeros.Porcentagem(v.BodyHealth, SaudeCheia)),
            Item("Tanque", v => Numeros.Porcentagem(v.PetrolTankHealth, SaudeCheia)),
            Item("Pneus", Pneus),
            Item("Posição", Posicao),
            Item("Faróis", v => v.AreLightsOn ? "ligados" : "desligados"),
            Item("Passageiros", Passageiros),
            Item("Altura do chão", v => TextoDeDistancia.Metros(Math.Max(0f, v.HeightAboveGround))),
            Item("Trem de pouso", TremDePouso));

        private static ItemDeMenu Item(string nome, Func<Vehicle, string> ler)
        {
            return new ItemDeMenu(nome, () =>
            {
                Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
                return veiculo == null ? "sem veículo" : ler(veiculo);
            });
        }

        private static string Motor(Vehicle veiculo)
        {
            if (veiculo.IsDead)
                return "destruído";
            if (veiculo.EngineHealth < 0f)
                return "pegando fogo";

            string saude = Numeros.Porcentagem(veiculo.EngineHealth, SaudeCheia);
            return (veiculo.IsEngineRunning ? "ligado, " : "desligado, ") + saude;
        }

        private static string Pneus(Vehicle veiculo)
        {
            int furados = Rodas.Count(roda => Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, veiculo, roda, false));
            if (furados == 0)
                return "nenhum furado";
            return furados == 1 ? "1 furado" : furados + " furados";
        }

        private static string Posicao(Vehicle veiculo)
        {
            if (veiculo.IsUpsideDown)
                return "de cabeça pra baixo";
            if (veiculo.IsInWater)
                return "na água";
            if (veiculo.IsInAir)
                return "no ar";
            return veiculo.IsOnAllWheels ? "com todas as rodas no chão" : "inclinado, com roda fora do chão";
        }

        private static string Passageiros(Vehicle veiculo)
        {
            // PassengerCount não conta quem dirige.
            return veiculo.PassengerCount == 0 ? "nenhum" : veiculo.PassengerCount.ToString();
        }

        private static string TremDePouso(Vehicle veiculo)
        {
            if (veiculo.ClassType != VehicleClass.Planes)
                return "só avião tem";

            switch (veiculo.LandingGearState)
            {
                case VehicleLandingGearState.Deployed: return "abaixado";
                case VehicleLandingGearState.Deploying: return "abaixando";
                case VehicleLandingGearState.Retracting: return "recolhendo";
                case VehicleLandingGearState.Retracted: return "recolhido";
                case VehicleLandingGearState.Broken: return "quebrado";
                default: return "desconhecido";
            }
        }
    }
}

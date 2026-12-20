using System;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Estado do veículo em que você está. A pé, todo item diz "sem veículo".</summary>
    public static class MenuDoVeiculo
    {
        // Números do native pra cada roda. Uma roda que o veículo não tem nunca está furada.
        private static readonly int[] Rodas = { 0, 1, 2, 3, 4, 5 };

        public static MenuFalado Criar() => new MenuFalado("Veículo",
            Item("Velocidade", v => TextoDeVelocidade.Kmh(v.Speed)),
            Item("Veículo", Veiculos.Nome),
            Item("Motor", Motor),
            Item("Lataria", v => Numeros.Porcentagem(v.BodyHealth, Veiculos.SaudeCheia)),
            Item("Tanque", v => Numeros.Porcentagem(v.PetrolTankHealth, Veiculos.SaudeCheia)),
            Item("Pneus", Pneus),
            Item("Posição", Posicao),
            Item("Faróis", v => v.AreLightsOn ? Texto.De("ligados") : Texto.De("desligados")),
            Item("Passageiros", Passageiros),
            Item("Altura do chão", AlturaDoChao),
            Item("Trem de pouso", TremDePouso));

        private static ItemDeMenu Item(string nome, Func<Vehicle, string> ler)
        {
            return new ItemDeMenu(nome, () =>
            {
                Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
                return veiculo == null ? Texto.De("sem veículo") : ler(veiculo);
            });
        }

        /// <summary>"12 metros" ou, sobre a água, "12 metros acima da água".</summary>
        internal static string AlturaDoChao(Vehicle veiculo)
        {
            string altura = TextoDeDistancia.Metros(Veiculos.AlturaDoQueEstaEmbaixo(veiculo, out bool sobreAgua));
            return sobreAgua ? Texto.De("{0} acima da água", altura) : altura;
        }

        internal static string Motor(Vehicle veiculo)
        {
            if (veiculo.IsDead)
                return Texto.De("destruído");
            if (veiculo.EngineHealth < 0f)
                return Texto.De("pegando fogo");

            string saude = Numeros.Porcentagem(veiculo.EngineHealth, Veiculos.SaudeCheia);
            return TextoDeEstado.LigadoOuDesligado(veiculo.IsEngineRunning) + ", " + saude;
        }

        private static string Pneus(Vehicle veiculo)
        {
            int furados = Rodas.Count(roda => Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, veiculo, roda, false));
            if (furados == 0)
                return Texto.De("nenhum furado");
            return furados == 1 ? Texto.De("1 furado") : Texto.De("{0} furados", furados);
        }

        private static string Posicao(Vehicle veiculo)
        {
            if (veiculo.IsUpsideDown)
                return Texto.De("de cabeça pra baixo");
            if (veiculo.IsInWater)
                return Texto.De("na água");
            if (veiculo.IsInAir)
                return Texto.De("no ar");
            return veiculo.IsOnAllWheels ? Texto.De("com todas as rodas no chão") : Texto.De("inclinado, com roda fora do chão");
        }

        private static string Passageiros(Vehicle veiculo)
        {
            // Não conta quem dirige nem os mortos.
            int passageiros = Veiculos.PassageirosVivos(veiculo);
            return passageiros == 0 ? Texto.De("nenhum") : passageiros.ToString();
        }

        internal static string TremDePouso(Vehicle veiculo)
        {
            if (veiculo.ClassType != VehicleClass.Planes)
                return Texto.De("só avião tem");

            switch (veiculo.LandingGearState)
            {
                case VehicleLandingGearState.Deployed: return Texto.De("abaixado");
                case VehicleLandingGearState.Deploying: return Texto.De("abaixando");
                case VehicleLandingGearState.Retracting: return Texto.De("recolhendo");
                case VehicleLandingGearState.Retracted: return Texto.De("recolhido");
                case VehicleLandingGearState.Broken: return Texto.De("quebrado");
                default: return Texto.De("desconhecido");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Estado do veículo em que você está. A pé, todo item diz "sem veículo".</summary>
    public static class MenuDoVeiculo
    {
        // Números que IS_VEHICLE_TYRE_BURST aceita, pela roda (NativeDB e o próprio
        // SHVDN): frente, meio e trás, esquerda e direita. Moto e bicicleta usam
        // os da esquerda. As rodas do meio extras (wheel_lm2, wheel_rm2 e as de
        // número 3) ficam de fora: o SHVDN diz que nenhum native chega nelas, e
        // os 45 e 47 que o NativeDB cita pra elas não são números da tabela do
        // jogo. Sem conferir no jogo, perguntar por eles é arriscar ler lixo.
        private static readonly Dictionary<VehicleWheelBoneId, int> NumeroDaRoda = new Dictionary<VehicleWheelBoneId, int>
        {
            { VehicleWheelBoneId.WheelLeftFront, 0 },
            { VehicleWheelBoneId.WheelRightFront, 1 },
            { VehicleWheelBoneId.WheelLeftMiddle1, 2 },
            { VehicleWheelBoneId.WheelRightMiddle1, 3 },
            { VehicleWheelBoneId.WheelLeftRear, 4 },
            { VehicleWheelBoneId.WheelRightRear, 5 },
        };

        // Sem a lista de rodas do veículo (versão do jogo que o SHVDN não lê),
        // pergunta por todos os números: roda que não existe não conta como furada.
        private static readonly int[] TodosOsNumeros = { 0, 1, 2, 3, 4, 5 };

        // GET_PLAYER_RADIO_STATION_INDEX devolve isso com o rádio desligado.
        private const int RadioDesligado = 255;

        public static MenuFalado Criar() => new MenuFalado("Veículo",
            Item("Velocidade", v => TextoDeVelocidade.Kmh(v.Speed)),
            Item("Veículo", Veiculos.Nome),
            Item("Tipo", Tipo),
            Item("Classe", Classe),
            Item("Motor", Motor),
            Item("Lataria", v => Numeros.Porcentagem(v.BodyHealth, Veiculos.SaudeCheia)),
            Item("Tanque", v => Numeros.Porcentagem(v.PetrolTankHealth, Veiculos.SaudeCheia)),
            Item("Pneus", Pneus),
            Item("Posição", Posicao),
            Item("Faróis", v => v.AreLightsOn ? Texto.De("ligados") : Texto.De("desligados")),
            Item("Sirene", Sirene),
            Item("Rádio", _ => Radio()),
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

        private static string Tipo(Vehicle veiculo)
        {
            switch (veiculo.Type)
            {
                case VehicleType.Automobile: return Texto.De("carro");
                case VehicleType.AmphibiousAutomobile: return Texto.De("carro anfíbio");
                case VehicleType.SubmarineCar: return Texto.De("carro submarino");
                case VehicleType.Motorcycle: return Texto.De("moto");
                case VehicleType.QuadBike: return Texto.De("quadriciclo");
                case VehicleType.AmphibiousQuadBike: return Texto.De("quadriciclo anfíbio");
                case VehicleType.Bicycle: return Texto.De("bicicleta");
                case VehicleType.Boat: return Texto.De("barco");
                case VehicleType.Submarine: return Texto.De("submarino");
                case VehicleType.Plane: return Texto.De("avião");
                case VehicleType.Helicopter: return Texto.De("helicóptero");
                case VehicleType.Blimp: return Texto.De("dirigível");
                case VehicleType.Autogyro: return Texto.De("autogiro");
                case VehicleType.Train: return Texto.De("trem");
                case VehicleType.Trailer: return Texto.De("reboque");
                default: return Texto.De("desconhecido");
            }
        }

        /// <summary>A classe com o nome que o próprio jogo dá ("Esportivos", "Utilitários").</summary>
        private static string Classe(Vehicle veiculo)
        {
            // ClassDisplayName é a chave do texto, VEH_CLASS_ e o número de GET_VEHICLE_CLASS.
            return TextoDoJogo.DaChave(veiculo.ClassDisplayName) ?? Texto.De("sem nome no jogo");
        }

        private static string Sirene(Vehicle veiculo)
        {
            if (!veiculo.HasSiren)
                return Texto.De("este veículo não tem");
            return veiculo.IsSirenActive ? Texto.De("ligada") : Texto.De("desligada");
        }

        /// <summary>A estação que toca no veículo em que você está, com o nome que o jogo mostra.</summary>
        private static string Radio()
        {
            if (Function.Call<int>(Hash.GET_PLAYER_RADIO_STATION_INDEX) == RadioDesligado)
                return Texto.De("desligado");

            // O native devolve uma chave ("RADIO_01_CLASS_ROCK"); o nome vem da tabela de textos do jogo.
            // Sem chave nenhuma, não há estação tocando: é o rádio desligado por outro caminho.
            string chave = Function.Call<string>(Hash.GET_PLAYER_RADIO_STATION_NAME);
            if (string.IsNullOrEmpty(chave))
                return Texto.De("desligado");
            return TextoDoJogo.DaChave(chave) ?? Texto.De("estação sem nome no jogo");
        }

        private static string Pneus(Vehicle veiculo)
        {
            VehicleWheel[] rodas = veiculo.Wheels.GetAllWheels();
            IEnumerable<int> numeros = rodas.Length == 0
                ? TodosOsNumeros
                : rodas.Where(roda => NumeroDaRoda.ContainsKey(roda.BoneId)).Select(roda => NumeroDaRoda[roda.BoneId]);
            int furados = numeros.Count(numero => Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, veiculo, numero, false));
            int semResposta = rodas.Count(roda => !NumeroDaRoda.ContainsKey(roda.BoneId));

            string texto;
            if (furados == 0)
                texto = Texto.De("nenhum furado");
            else
                texto = furados == 1 ? Texto.De("1 furado") : Texto.De("{0} furados", furados);

            // Melhor dizer que faltou conferir do que dizer "nenhum" sem saber.
            if (semResposta == 0)
                return texto;
            return texto + ", " + (semResposta == 1
                ? Texto.De("fora 1 roda que o jogo não informa")
                : Texto.De("fora {0} rodas que o jogo não informa", semResposta));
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

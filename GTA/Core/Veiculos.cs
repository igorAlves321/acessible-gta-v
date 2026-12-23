using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre veículos que vários recursos fazem.</summary>
    public static class Veiculos
    {
        /// <summary>Lataria, motor e tanque vão até isso no jogo. Motor e tanque abaixo de zero estão pegando fogo.</summary>
        public const float SaudeCheia = 1000f;

        /// <summary>
        /// Passageiros vivos, sem contar quem dirige. O PassengerCount do Script Hook V
        /// .NET conta também os mortos (GET_VEHICLE_NUMBER_OF_PASSENGERS com
        /// includeDeadOccupants ligado), o que não serve pra dizer "com 2 pessoas".
        /// </summary>
        public static int PassageirosVivos(Vehicle veiculo) =>
            Function.Call<int>(Hash.GET_VEHICLE_NUMBER_OF_PASSENGERS, veiculo, false, false);

        /// <summary>O veículo em que a pessoa está, ou null se ela está a pé.</summary>
        public static Vehicle AtualDe(Ped pessoa)
        {
            Vehicle veiculo = pessoa.CurrentVehicle;
            return veiculo != null && veiculo.Exists() ? veiculo : null;
        }

        /// <summary>O handle do reboque que o veículo puxa, ou 0 se ele não puxa nenhum.</summary>
        public static int ReboqueDe(Vehicle veiculo)
        {
            if (!Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_TRAILER, veiculo))
                return 0;

            var reboque = new OutputArgument();
            return Function.Call<bool>(Hash.GET_VEHICLE_TRAILER_VEHICLE, veiculo, reboque) ? reboque.GetResult<int>() : 0;
        }

        /// <summary>
        /// Nome do veículo vindo do próprio jogo, no idioma dele. Se o jogo não
        /// tiver nome pro modelo, cai pra classe ("Sedã") e, no fim, pra "Veículo",
        /// pra nenhum veículo sumir da fala por falta de nome.
        /// </summary>
        public static string Nome(Vehicle veiculo)
        {
            return TextoDoJogo.Ler(() => veiculo.LocalizedName)
                ?? TextoDoJogo.Ler(() => veiculo.ClassLocalizedName)
                ?? Texto.De("Veículo");
        }

        /// <summary>Nome de um modelo, no idioma do jogo, sem precisar criar o veículo. Null se o jogo não tiver.</summary>
        public static string NomeDoModelo(Model modelo)
        {
            return TextoDoJogo.Ler(() => Game.GetLocalizedString(Vehicle.GetModelDisplayName(modelo)));
        }

        /// <summary>
        /// Do ponto mais baixo do veículo até o que está embaixo dele: o chão ou,
        /// se estiver mais alta, a água. A altura do jogo conta do centro do modelo
        /// e, sobre o mar, vai até o fundo; as duas coisas são descontadas aqui.
        /// </summary>
        public static float AlturaDoQueEstaEmbaixo(Vehicle veiculo, out bool sobreAgua)
        {
            Vector3 centro = veiculo.Position;
            var (minimo, _) = veiculo.Model.Dimensions;
            float baseDoVeiculo = centro.Z + minimo.Z;

            float embaixo = centro.Z - veiculo.HeightAboveGround;
            sobreAgua = Agua.TentarSuperficie(centro, out float agua) && agua > embaixo;
            if (sobreAgua)
                embaixo = agua;

            return Math.Max(0f, baseDoVeiculo - embaixo);
        }

        /// <summary>De um lado ao outro do modelo, em metros.</summary>
        public static float Largura(Vehicle veiculo)
        {
            var (minimo, maximo) = veiculo.Model.Dimensions;
            return maximo.X - minimo.X;
        }

        /// <summary>Da frente à traseira do modelo, em metros.</summary>
        public static float Comprimento(Vehicle veiculo)
        {
            var (minimo, maximo) = veiculo.Model.Dimensions;
            return maximo.Y - minimo.Y;
        }

        /// <summary>O primeiro banco livre sem ser o do motorista, ou None.</summary>
        public static VehicleSeat BancoDePassageiroLivre(Vehicle veiculo)
        {
            for (int banco = 0; banco < veiculo.PassengerCapacity; banco++)
            {
                if (veiculo.IsSeatFree((VehicleSeat)banco))
                    return (VehicleSeat)banco;
            }

            return VehicleSeat.None;
        }

        /// <summary>Se alguém vivo, que não é o jogador, está dirigindo.</summary>
        public static bool TemOutroMotorista(Vehicle veiculo)
        {
            Ped motorista = veiculo.Driver;
            return motorista != null && motorista.Exists() && !motorista.IsDead
                && motorista != Game.Player.Character;
        }

        /// <summary>Moto ou bicicleta: quem dirige cai numa batida.</summary>
        public static bool EhDeDuasRodas(Vehicle veiculo) => veiculo.Model.IsMotorcycle || veiculo.Model.IsBicycle;

        /// <summary>Carro, moto, caminhão e afins: o que anda na rua.</summary>
        public static bool EhDeRua(Vehicle veiculo) => EhDeRua(veiculo.ClassType);

        /// <summary>O mesmo, pela classe, pra um modelo que ainda não virou veículo.</summary>
        public static bool EhDeRua(VehicleClass classe)
        {
            switch (classe)
            {
                case VehicleClass.Boats:
                case VehicleClass.Helicopters:
                case VehicleClass.Planes:
                case VehicleClass.Trains:
                    return false;
                default:
                    return true;
            }
        }
    }
}

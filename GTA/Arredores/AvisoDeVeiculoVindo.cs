using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisa o veículo que vem pra cima do jogador a pé, com o lado. O radar bipa
    /// o que já está perto; este avisa antes, pelo tempo que falta pra chegar.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoVeiculoVindoMs = 200;

        private readonly DetectorDeVeiculoVindo _detectorDeVeiculo = new DetectorDeVeiculoVindo();
        private readonly Intervalo _buscaDeVeiculoVindo = new Intervalo(IntervaloDoVeiculoVindoMs);

        private void TickVeiculoVindo()
        {
            if (!_config.Arredores.AvisarVeiculoVindo || !_buscaDeVeiculoVindo.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            Vehicle veiculo = _detectorDeVeiculo.AcharNovo(eu, Game.GameTime);
            if (veiculo == null)
                return;

            Geometria.LadoDoAlvo(eu, veiculo.Position, out float frente, out float direita);
            TocarTomDeVeiculoVindo(direita);
            Fala.Pedir(NomeCurto(veiculo) + " vindo, " + Bussola.LadoRelativo(frente, direita) + ".",
                PrioridadeDaFala.Critica);
        }

        /// <summary>Uma palavra só: num atropelamento não dá tempo de ouvir o modelo.</summary>
        private static string NomeCurto(Vehicle veiculo)
        {
            switch (veiculo.ClassType)
            {
                case VehicleClass.Motorcycles: return "Moto";
                case VehicleClass.Cycles: return "Bicicleta";
                case VehicleClass.Trains: return "Trem";
                default: return "Veículo";
            }
        }
    }
}

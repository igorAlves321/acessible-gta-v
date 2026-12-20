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
        private const float VelocidadeDeQuemAtropela = 6f; // m/s, uns 22 km/h
        private const float SegundosAteAtropelar = 2.5f;
        private const float FolgaDoCorpo = 0.6f;

        private readonly DetectorDeVeiculoVindo _detectorDeVeiculo =
            new DetectorDeVeiculoVindo(VelocidadeDeQuemAtropela, SegundosAteAtropelar, FolgaDoCorpo);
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
            Fala.Pedir(Texto.De("{0} vindo, {1}.", NomeCurto(veiculo), Bussola.LadoRelativo(frente, direita)),
                PrioridadeDaFala.Critica);
        }

        /// <summary>Uma palavra só: numa batida não dá tempo de ouvir o modelo.</summary>
        private static string NomeCurto(Vehicle veiculo)
        {
            switch (veiculo.ClassType)
            {
                case VehicleClass.Motorcycles: return Texto.De("Moto");
                case VehicleClass.Cycles: return Texto.De("Bicicleta");
                case VehicleClass.Trains: return Texto.De("Trem");
                default: return Texto.De("Veículo");
            }
        }
    }
}

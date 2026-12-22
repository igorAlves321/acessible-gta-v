using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Quando o piloto a pé vai até um veículo: ele é o destino, ou o destino é longe e o
    /// carro do jogador está perto. No segundo caso, segue dirigindo pro destino.
    /// </summary>
    public partial class ModPrincipal
    {
        // Mais perto que isso, ir a pé é mais rápido do que pegar o carro.
        private const float LongePraIrDeCarroM = 200f;
        private const float CarroPertoM = 100f;

        private PilotoAteOVeiculo _ateOVeiculo;
        private bool _seguirDepoisDeEntrar;

        /// <summary>True se tinha um veículo pra pegar: quem chama não precisa ligar outro jeito.</summary>
        private bool PegarVeiculo(Ped eu)
        {
            if (!_config.Direcao.PilotoEntraNoVeiculo)
                return false;

            Vehicle veiculo = VeiculoDoDestino();
            bool ehODestino = veiculo != null;
            veiculo = veiculo ?? MeuCarroPraIrLonge(eu);
            if (veiculo == null)
                return false;

            _ateOVeiculo = _ateOVeiculo ?? new PilotoAteOVeiculo(CriarCombateDoPiloto(), MissaoTemPressa);
            LigarPilotoCom(_ateOVeiculo.Com(veiculo), eu, null, veiculo.Position);
            _seguirDepoisDeEntrar = _pilotoLigado && !ehODestino;
            return true;
        }

        /// <summary>O veículo de vermelho é um alvo, e o que tem motorista não é pra entrar no volante.</summary>
        private static Vehicle VeiculoDoDestino()
        {
            if (!SeguindoMarcador() || CorDoMarcador(_marcadorSeguido) == CorDoObjetivo.Vermelho)
                return null;
            return DaPraEntrar(_marcadorSeguido.Entity as Vehicle);
        }

        /// <summary>Em missão, ela diz qual carro usar.</summary>
        private static Vehicle MeuCarroPraIrLonge(Ped eu)
        {
            Vector3? destino = LerDestino();
            if (Game.IsMissionActive || destino == null
                || Geometria.Distancia2D(eu.Position, destino.Value) <= LongePraIrDeCarroM)
                return null;

            return World.GetAllBlips(BlipSprite.PersonalVehicleCar, BlipSprite.PersonalVehicleBike)
                .Select(marcador => DaPraEntrar(marcador.Entity as Vehicle))
                .Where(veiculo => veiculo != null && veiculo.Position.DistanceTo(eu.Position) <= CarroPertoM)
                .OrderBy(veiculo => veiculo.Position.DistanceTo(eu.Position))
                .FirstOrDefault();
        }

        private static Vehicle DaPraEntrar(Vehicle veiculo) =>
            veiculo != null && veiculo.Exists() && veiculo.IsDriveable && veiculo.IsSeatFree(VehicleSeat.Driver)
                ? veiculo
                : null;

        /// <summary>Depois que o piloto até o veículo termina: já sentado, continua pro destino que era longe.</summary>
        private void SeguirDeCarroSePreciso(PilotoAteOVeiculo jeito)
        {
            bool seguir = _seguirDepoisDeEntrar && jeito.Entrou;
            _seguirDepoisDeEntrar = false;
            if (seguir && LerDestino() != null)
                LigarPiloto();
        }
    }
}

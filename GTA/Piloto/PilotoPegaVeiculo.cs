using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Quando o piloto a pé vai até um veículo: ele é o destino, ou o destino é longe e o
    /// carro em que o jogador chegou (ou o dele) está perto, ou o alvo foge num veículo
    /// (PilotoPegaFugitivo.cs). Nesses dois casos, segue dirigindo pro destino.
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

            Vehicle veiculo = VeiculoDoDestino() ?? VeiculoPraTomar();
            bool ehODestino = veiculo != null;
            if (!ehODestino && Foge(_marcadorSeguido))
                veiculo = CarroPraPerseguir(eu, CarroDoMarcadorSeguido());
            veiculo = veiculo ?? CarroPraIrLonge(eu);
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

        /// <summary>O carro em que o jogador chegou, como depois de falar com o Simeon; senão, o carro dele.</summary>
        private Vehicle CarroPraIrLonge(Ped eu)
        {
            Vector3? destino = LerDestino();
            if (destino == null || Geometria.Distancia2D(eu.Position, destino.Value) <= LongePraIrDeCarroM
                || DesceuPraIrAPeAte(destino.Value))
                return null;

            Vehicle ultimo = DaPraEntrar(Game.Player.LastVehicle);
            if (ultimo != null && Veiculos.EhDeRua(ultimo) && ultimo.Position.DistanceTo(eu.Position) <= CarroPertoM)
                return ultimo;

            // Em missão, o carro parado na casa do personagem não é o que ela espera.
            return Game.IsMissionActive ? null : MeuCarroPerto(eu);
        }

        private static Vehicle MeuCarroPerto(Ped eu)
        {
            return World.GetAllBlips(BlipSprite.PersonalVehicleCar, BlipSprite.PersonalVehicleBike)
                .Select(marcador => DaPraEntrar(marcador.Entity as Vehicle))
                .Where(veiculo => veiculo != null && veiculo.Position.DistanceTo(eu.Position) <= CarroPertoM)
                .OrderBy(veiculo => veiculo.Position.DistanceTo(eu.Position))
                .FirstOrDefault();
        }

        /// <summary>Quem morreu no volante continua no banco, mas o jogador tira ele ao entrar.</summary>
        private static Vehicle DaPraEntrar(Vehicle veiculo) =>
            veiculo != null && veiculo.Exists() && veiculo.IsDriveable && !Veiculos.TemOutroMotorista(veiculo)
                ? veiculo
                : null;

        /// <summary>Depois que o piloto até o veículo termina: já sentado, continua pro destino que era longe.</summary>
        private void SeguirDeCarroSePreciso(PilotoAteOVeiculo jeito)
        {
            bool seguir = _seguirDepoisDeEntrar && jeito.Entrou;
            _seguirDepoisDeEntrar = false;
            if (seguir && LerDestino() != null)
                SairDeCarro();
        }
    }
}

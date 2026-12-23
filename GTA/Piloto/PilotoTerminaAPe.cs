using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O carro não chega no ponto exato: ele fica dentro de um prédio, ou atrás de uma parede.
    /// Quem enxerga desce e anda até lá. Aqui o mod diz o motivo, tira o jogador do carro e
    /// liga o piloto a pé pro mesmo destino.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Se a missão mandar voltar pro carro, descer de novo no mesmo lugar não acabaria nunca.</summary>
        private const float MesmoLugarDeDescerM = 40f;

        // A porta pode estar travada num muro: sem isto, o mod esperaria calado.
        private const int TempoPraDescerMs = 6000;

        private bool _descendoDoCarro;
        private int _descendoDesde;
        private Vector3? _desceuNaMissaoEm;

        /// <summary>O destino em que o carro não chegava: voltar pro carro por ele não acabaria nunca.</summary>
        private Vector3? _destinoSoAPe;

        /// <summary>O piloto de carro parou antes do ponto: true se ele vai descer e continuar.</summary>
        private bool VaiTerminarAPe(FimDoPiloto fim)
        {
            if (!fim.FaltaIrAPe || !_config.Direcao.PilotoTerminaAPe)
                return false;

            Vector3 aqui = Game.Player.Character.Position;
            return !Game.IsMissionActive || _desceuNaMissaoEm == null
                || Geometria.Distancia2D(aqui, _desceuNaMissaoEm.Value) > MesmoLugarDeDescerM;
        }

        private void DescerDoCarro()
        {
            Ped eu = Game.Player.Character;
            _desceuNaMissaoEm = Game.IsMissionActive ? eu.Position : (Vector3?)null;
            _destinoSoAPe = LerDestino();
            _descendoDoCarro = true;
            _descendoDesde = Game.GameTime;
            eu.Task.LeaveVehicle();
        }

        private bool DesceuPraIrAPeAte(Vector3 destino) =>
            _destinoSoAPe != null && Geometria.Distancia2D(destino, _destinoSoAPe.Value) <= MesmoLugarDeDescerM;

        private void TickTerminarAPe()
        {
            if (!Game.IsMissionActive)
                _desceuNaMissaoEm = null;

            Ped eu = Game.Player.Character;
            if (!_descendoDoCarro)
            {
                // De volta ao volante, é outra viagem: o mesmo destino pode estar longe de novo.
                if (eu.IsInVehicle())
                    _destinoSoAPe = null;
                return;
            }

            if (_pilotoLigado || eu.IsDead || MomentoDoJogo.JogoNoControle)
            {
                _descendoDoCarro = false;
                return;
            }

            bool demorou = Game.GameTime - _descendoDesde > TempoPraDescerMs;
            if (eu.IsInVehicle() || eu.IsGettingIntoVehicle)
            {
                if (!demorou)
                    return;

                _descendoDoCarro = false;
                Fala.Pedir(Texto.De("Não consegui descer do carro. Desça e ligue o piloto de novo."), PrioridadeDaFala.Critica);
                return;
            }

            // Saindo do banco, ele ainda não está firme no chão, e o piloto a pé recusaria.
            bool firme = !eu.IsInAir && !eu.IsRagdoll && !eu.IsFalling;
            if (!firme && !demorou)
                return;

            _descendoDoCarro = false;
            // O bipe pode ter chegado no alvo e largado ele enquanto o carro parava.
            if (_pilotoEsperaObjetivo)
                SeguirObjetivoSePreciso();
            LigarPiloto();
        }
    }
}

using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Na missão, o piloto que acabou de entrar no carro espera quem vai junto (o Lamar) antes
    /// de sair: largando a pessoa pra trás, a missão mandaria voltar. Se ela não vem, sai assim mesmo.
    /// </summary>
    public partial class ModPrincipal
    {
        private const float PassageiroPertoM = 25f;
        private const int EsperaPorPassageiroMs = 10000;

        private bool _esperandoPassageiro;
        private int _esperandoPassageiroDesde;

        /// <summary>Sai dirigindo, ou espera antes quem ainda está vindo a pé.</summary>
        private void SairDeCarro()
        {
            Ped quem = PassageiroVindo();
            if (quem == null || PerseguicaoNaoEspera())
            {
                LigarPiloto();
                return;
            }

            _esperandoPassageiro = true;
            _esperandoPassageiroDesde = Game.GameTime;
            Fala.Pedir(Texto.De("Esperando {0} entrar.", NomeDePessoa.De(quem)));
        }

        private void TickEsperarPassageiro()
        {
            if (!_esperandoPassageiro)
                return;

            // Acelerando ou fora do carro, o jogador já decidiu outra coisa.
            bool desistiu = _pilotoLigado || Veiculos.AtualDe(Game.Player.Character) == null
                || Game.IsControlPressed(Control.VehicleAccelerate) || MomentoDoJogo.JogoNoControle;
            if (desistiu)
            {
                _esperandoPassageiro = false;
                return;
            }

            if (Game.GameTime - _esperandoPassageiroDesde < EsperaPorPassageiroMs && PassageiroVindo() != null
                && !PerseguicaoNaoEspera())
                return;

            _esperandoPassageiro = false;
            LigarPiloto();
        }

        /// <param name="foraDeste">Quem já está neste veículo não conta.</param>
        private static Ped CompanheiroPerto(Ped eu, Vehicle foraDeste = null)
        {
            int grupo = Pessoas.GrupoDoJogador();
            return World.GetNearbyPeds(eu, PassageiroPertoM)
                .FirstOrDefault(pessoa => !pessoa.IsDead && (foraDeste == null || !pessoa.IsInVehicle(foraDeste))
                    && Pessoas.EhCompanheiro(pessoa, eu, grupo));
        }

        /// <summary>O companheiro de missão a pé aqui perto, se ainda cabe alguém no carro, ou null.</summary>
        private static Ped PassageiroVindo()
        {
            Ped eu = Game.Player.Character;
            Vehicle carro = Veiculos.AtualDe(eu);
            if (!Game.IsMissionActive || carro == null || Veiculos.BancoDePassageiroLivre(carro) == VehicleSeat.None)
                return null;

            return CompanheiroPerto(eu, carro);
        }
    }
}

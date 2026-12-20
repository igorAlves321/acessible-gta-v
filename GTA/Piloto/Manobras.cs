using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Manobras do menu Piloto: o piloto leva o carro até um ponto que ele mesmo
    /// acha (uma vaga, um reboque) e devolve o controle. Usam o mesmo ciclo do piloto
    /// automático, então NumPad asterisco cancela e os motivos pra parar são os
    /// mesmos. Com o piloto já ligado, a manobra toma o lugar dele; escolher de
    /// novo a manobra que está em andamento cancela ela.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly EstacionarNaVaga _estacionar = new EstacionarNaVaga();
        private readonly EngatarReboque _engatar = new EngatarReboque();

        private void EstacionarNaVagaMaisPerto() => LigarManobra(_estacionar);

        private void EngatarReboqueMaisPerto() => LigarManobra(_engatar);

        private void LigarManobra(JeitoDeIr manobra)
        {
            if (_jeitoDoPiloto == manobra)
            {
                DesligarPiloto(new FimDoPiloto(Texto.De("Manobra cancelada. Você está no controle."),
                    PrioridadeDaFala.Informativa), false);
                return;
            }

            Ped jogador = Game.Player.Character;
            Vehicle veiculo = jogador.IsInVehicle() ? jogador.CurrentVehicle : null;
            if (veiculo == null || veiculo.Driver != jogador)
            {
                Fala.Pedir(Texto.De("Sente no banco do motorista primeiro."));
                return;
            }

            LigarPilotoCom(manobra, jogador, veiculo);
        }
    }
}

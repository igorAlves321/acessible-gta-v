using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// "Pousar o avião", no menu Piloto: o piloto de avião assume e pousa na
    /// pista conferida mais perto do avião, sem precisar de waypoint. Com ele já
    /// ligado e circulando depois de 3 tentativas, escolher de novo tenta outra pista.
    /// </summary>
    public partial class ModPrincipal
    {
        // Fica fora de _jeitosDeIr: o NumPad asterisco nunca escolhe ele, só este comando.
        private readonly PilotoDeAviao _pousoDoAviao = new PilotoDeAviao(_pistas, soPousar: true);

        private void PousarOAviao()
        {
            if (_jeitoDoPiloto == _pousoDoAviao)
            {
                _pousoDoAviao.TentarOutraPista();
                return;
            }

            Ped jogador = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(jogador);
            if (!_pousoDoAviao.Serve(veiculo))
            {
                Fala.Pedir(Texto.De("Você não está num avião."));
                return;
            }

            if (veiculo.Driver != jogador)
            {
                Fala.Pedir(Texto.De("Sente no banco do motorista pra usar o piloto automático."));
                return;
            }

            // Se o piloto até o waypoint estava ligado, o pouso toma o lugar dele; se recusar, ele continua.
            LigarPilotoCom(_pousoDoAviao, jogador, veiculo);
        }
    }
}

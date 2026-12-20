using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Seguir de longe: o piloto automático vai atrás de quem o jogador escolheu
    /// com NumPad Mais e Menos, sem chegar perto demais nem perder. Serve pras
    /// missões de seguir alguém sem ser notado.
    ///
    /// - Ctrl+NumPad 7: liga ou desliga. De carro, a pé ou de helicóptero.
    /// - Setas direita e esquerda: mais perto ou mais longe. Pra cima e pra baixo,
    ///   de helicóptero: mais alto ou mais baixo.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly JeitoDeIr[] _jeitosDeSeguirDeLonge =
        {
            new SeguirDeLongeDeCarro(AlvoDoMarcadorSeguido),
            new SeguirDeLongeDeHelicoptero(AlvoDoMarcadorSeguido),
            new SeguirDeLongeAPe(AlvoDoMarcadorSeguido),
        };

        private bool SeguindoDeLonge => _pilotoLigado && Array.IndexOf(_jeitosDeSeguirDeLonge, _jeitoDoPiloto) >= 0;

        /// <summary>Ctrl+NumPad 7.</summary>
        private void AlternarSeguirDeLonge()
        {
            if (_repeticaoDoPiloto.EhRepeticao(Relogio.Agora))
                return;

            if (SeguindoDeLonge)
            {
                PedirPraDesligarPiloto();
                return;
            }

            Entity alvo = AlvoDoMarcadorSeguido();
            if (alvo == null)
            {
                Fala.Pedir(Texto.De("Escolha quem seguir com NumPad Mais primeiro. Tem que ser uma pessoa ou um veículo."));
                return;
            }

            Ped jogador = Game.Player.Character;
            Vehicle veiculo = jogador.IsInVehicle() ? jogador.CurrentVehicle : null;
            if (veiculo != null && veiculo.Driver != jogador)
            {
                Fala.Pedir(Texto.De("Sente no banco do motorista pra usar o piloto automático."));
                return;
            }

            JeitoDeIr jeito = Array.Find(_jeitosDeSeguirDeLonge, j => j.Serve(veiculo));
            if (jeito != null)
                LigarPilotoCom(jeito, jogador, veiculo);
            else
                Fala.Pedir(veiculo == null
                    ? Texto.De("Quem você escolheu está num veículo. Entre num carro pra seguir de longe.")
                    : Texto.De("Não dá pra seguir de longe com este veículo."));
        }

        /// <summary>A pessoa ou o veículo do marcador seguido, ou null se ele é um lugar.</summary>
        private static Entity AlvoDoMarcadorSeguido()
        {
            if (_marcadorSeguido == null || !_marcadorSeguido.Exists())
                return null;

            Entity dono = _marcadorSeguido.Entity;
            return dono != null && dono.Exists() && !dono.IsDead ? dono : null;
        }
    }
}

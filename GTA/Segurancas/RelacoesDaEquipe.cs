using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O grupo de relações dos seguranças: companheiros entre si e do jogador, pra
    /// um nunca atirar no outro. Existe só enquanto há segurança.
    /// </summary>
    internal sealed class RelacoesDaEquipe
    {
        private const string NomeDoGrupo = "GTA_ACESSIVEL_SEGURANCAS";

        private RelationshipGroup? _segurancas;
        private RelationshipGroup _doJogador;

        public void Incluir(Ped pessoa)
        {
            if (_segurancas == null)
                Criar();

            pessoa.RelationshipGroup = _segurancas.Value;
        }

        /// <summary>Chame depois de apagar as pessoas.</summary>
        public void Apagar()
        {
            if (_segurancas == null)
                return;

            RelationshipGroup grupo = _segurancas.Value;
            _segurancas = null;
            grupo.ClearRelationshipBetweenGroups(_doJogador, Relationship.Companion, true);
            grupo.ClearRelationshipBetweenGroups(grupo, Relationship.Companion, false);
            grupo.Remove();
        }

        private void Criar()
        {
            RelationshipGroup grupo = World.AddRelationshipGroup(NomeDoGrupo);
            _segurancas = grupo;
            _doJogador = Game.Player.Character.RelationshipGroup;
            grupo.SetRelationshipBetweenGroups(_doJogador, Relationship.Companion, true);
            grupo.SetRelationshipBetweenGroups(grupo, Relationship.Companion, false);
        }
    }
}

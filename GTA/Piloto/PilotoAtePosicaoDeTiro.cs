using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O piloto a pé indo pra um lugar de onde dá pra acertar o inimigo. Quem para ele antes, com o alvo à vista, é o combate.</summary>
    internal sealed class PilotoAtePosicaoDeTiro : PilotoAPe
    {
        public PilotoAtePosicaoDeTiro(CombateDoPiloto combate, Func<bool> temPressa) : base(() => true, combate, temPressa)
        {
        }

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        /// <summary>Só o combate liga este jeito.</summary>
        public override bool Serve(Vehicle veiculo) => false;

        protected override string FalaDaPartida(string ateLa) => Texto.De("Daqui não acerto. Mudando de lugar, {0}.", ateLa);

        protected override FimDoPiloto Chegada() => new FimDoPiloto(Texto.De("Mudei de lugar."));

        protected override FimDoPiloto SemCaminho() => new FimDoPiloto(Texto.De("Não achei caminho até o inimigo."));
    }
}

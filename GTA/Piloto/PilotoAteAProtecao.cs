using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O piloto a pé indo até uma proteção no meio da luta: o mapa não muda o destino, e as falas são curtas.</summary>
    internal sealed class PilotoAteAProtecao : PilotoAPe
    {
        public PilotoAteAProtecao(CombateDoPiloto combate, Func<bool> temPressa) : base(() => true, combate, temPressa)
        {
        }

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        /// <summary>Só o combate liga este jeito.</summary>
        public override bool Serve(Vehicle veiculo) => false;

        protected override string FalaDaPartida(string ateLa) => Texto.De("Indo pra proteção. {0}.", ateLa);

        protected override FimDoPiloto Chegada() => new FimDoPiloto(Texto.De("Cheguei na proteção."));

        protected override FimDoPiloto SemCaminho() => new FimDoPiloto(Texto.De("Não achei caminho até a proteção."));
    }
}

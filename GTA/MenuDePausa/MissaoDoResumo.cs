using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>A linha Missão do Resumo: o objetivo de agora.</summary>
    internal sealed class MissaoDoResumo : ConteudoDoMenu
    {
        private const int TipoObjetivo = 2;

        private readonly HistoricoDeTextos _historico;

        public MissaoDoResumo(HistoricoDeTextos historico)
        {
            _historico = historico;
        }

        public override string AoFocar()
        {
            if (!Game.IsMissionActive)
                return Texto.De("Você não está em uma missão agora.");

            if (_historico.Objetivo != null)
                return Texto.De("Objetivo: {0}", _historico.Objetivo);

            return Function.Call<bool>(Hash.DOES_LATEST_BRIEF_STRING_EXIST, TipoObjetivo)
                ? Texto.De("A missão tem um objetivo, mas ele apareceu antes do mod começar a guardar.")
                : Texto.De("Você está em uma missão, ainda sem objetivo na tela.");
        }
    }
}

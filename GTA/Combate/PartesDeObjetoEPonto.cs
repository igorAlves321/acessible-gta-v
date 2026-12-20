using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Objeto e ponto marcado têm uma parte só: o meio do objeto, ou o próprio ponto.</summary>
    public static class PartesDeObjetoEPonto
    {
        public const string ChaveDoCentro = "centro";

        public static readonly ParteDaCoisa[] DoObjeto =
        {
            new ParteDaCoisa(ChaveDoCentro, _ => Texto.De("meio do objeto"), 0.5f, MeioDoObjeto),
        };

        public static readonly ParteDaCoisa[] DoPonto =
        {
            new ParteDaCoisa(ChaveDoCentro, _ => Texto.De("ponto no chão"), 0f, (coisa, _) => new[] { coisa.Centro }),
        };

        /// <summary>A posição do objeto é a base do modelo; o meio dele é mais fácil de acertar.</summary>
        private static IEnumerable<Vector3> MeioDoObjeto(CoisaNaMira coisa, Ped jogador)
        {
            Entity objeto = coisa.Entidade;
            var (minimo, maximo) = objeto.Model.Dimensions;
            yield return objeto.GetOffsetPosition((minimo + maximo) * 0.5f);
        }
    }
}

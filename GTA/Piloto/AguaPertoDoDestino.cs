using System;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Acha a água mais perto de um lugar, na mesma altura da água do barco: assim
    /// ele não tenta ir do mar pro lago.
    /// </summary>
    internal static class AguaPertoDoDestino
    {
        // De longe: passos largos no mapa de alturas, que é o que existe lá.
        private const float PassoDeLonge = 50f;
        private const float RaioDeLonge = 3000f;

        // De perto: o fundo de verdade.
        private const float PassoDePerto = 10f;
        private const float RaioDePerto = 200f;
        private const float ProfundidadeMinima = 1.5f;

        private const int PontosPorAnel = 16;
        private const float DiferencaDeNivel = 2f;

        /// <summary>Erro do mapa de alturas, que é grosseiro.</summary>
        private const float MargemDoMapaDeAlturas = 4f;

        /// <summary>Estimativa que vale no mapa inteiro.</summary>
        public static bool EstimarDeLonge(Vector3 destino, float nivel, out Vector3 ponto)
        {
            return Procurar(destino, nivel, PassoDeLonge, RaioDeLonge,
                p => Relevo.MaisAltoEm(p) <= nivel + MargemDoMapaDeAlturas, out ponto);
        }

        /// <summary>Água funda conferida. Só acha algo com o cenário do destino já carregado.</summary>
        public static bool AcharDePerto(Vector3 destino, float nivel, out Vector3 ponto)
        {
            return Procurar(destino, nivel, PassoDePerto, RaioDePerto,
                p => Relevo.TentarChao(p, out float fundo) && fundo <= nivel - ProfundidadeMinima, out ponto);
        }

        private static bool Procurar(Vector3 destino, float nivel, float passo, float raio,
            Func<Vector3, bool> cabeOBarco, out Vector3 ponto)
        {
            var centro = new Vector3(destino.X, destino.Y, nivel);
            foreach (Vector3 candidato in Geometria.PontosEmVolta(centro, passo, raio, PontosPorAnel))
            {
                if (TemAguaNoNivel(candidato, nivel) && cabeOBarco(candidato))
                {
                    ponto = candidato;
                    return true;
                }
            }

            ponto = Vector3.Zero;
            return false;
        }

        private static bool TemAguaNoNivel(Vector3 ponto, float nivel)
        {
            return Agua.TentarSuperficie(ponto + new Vector3(0f, 0f, DiferencaDeNivel), out float superficie)
                && Math.Abs(superficie - nivel) <= DiferencaDeNivel;
        }
    }
}

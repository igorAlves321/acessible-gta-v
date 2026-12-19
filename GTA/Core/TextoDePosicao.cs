using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Onde algo está pra quem anda, em palavras, igual em todos os recursos.</summary>
    public static class TextoDePosicao
    {
        // Menos que isso de altura é o mesmo andar; não vale a fala.
        private const float DesnivelQueImporta = 3f;

        /// <summary>"12 metros, à direita" ou "2,4 quilômetros, atrás", sem contar a altura.</summary>
        public static string NoChaoAte(Vector3 alvo)
        {
            Entity eu = Corpo.De(Game.Player.Character);
            Geometria.LadoDoAlvo(eu, alvo, out float frente, out float direita);
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(eu.Position, alvo))
                + ", " + Bussola.LadoRelativo(frente, direita);
        }

        /// <summary>"12 metros, à direita, acima", a partir do jogador ou do veículo dele.</summary>
        public static string DoJogadorAte(Vector3 alvo)
        {
            Entity eu = Corpo.De(Game.Player.Character);
            Geometria.LadoDoAlvo(eu, alvo, out float frente, out float direita);

            float desnivel = alvo.Z - eu.Position.Z;
            string altura = Math.Abs(desnivel) < DesnivelQueImporta
                ? ""
                : ", " + (desnivel > 0f ? Texto.De("acima") : Texto.De("abaixo"));
            return TextoDeDistancia.Metros(eu.Position.DistanceTo(alvo))
                + ", " + Bussola.LadoRelativo(frente, direita) + altura;
        }
    }
}

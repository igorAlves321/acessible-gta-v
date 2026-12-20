using System;

namespace GtaAcessivel
{
    /// <summary>Velocidades em palavras, iguais em todos os recursos. O jogo dá tudo em metros por segundo.</summary>
    public static class TextoDeVelocidade
    {
        public const float KmhPorMetroPorSegundo = 3.6f;

        /// <summary>"80 quilômetros por hora".</summary>
        public static string Kmh(float metrosPorSegundo)
        {
            return Texto.De("{0} quilômetros por hora", (int)Math.Round(metrosPorSegundo * KmhPorMetroPorSegundo));
        }
    }
}

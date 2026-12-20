using System;

namespace GtaAcessivel
{
    /// <summary>Quanto tempo falta, em palavras, arredondado pra não parecer mais exato do que é.</summary>
    public static class TextoDeTempo
    {
        private const int SegundosPorMinuto = 60;
        private const int MinutosPorHora = 60;

        // Abaixo de um minuto, de 10 em 10 segundos: menos que isso não muda a decisão de quem joga.
        private const int PassoDosSegundos = 10;

        /// <summary>"cerca de 40 segundos", "cerca de 3 minutos", "cerca de 1 hora e 20 minutos".</summary>
        public static string Aproximado(float segundos)
        {
            if (segundos < SegundosPorMinuto - PassoDosSegundos / 2f)
            {
                int arredondado = Math.Max(PassoDosSegundos, (int)Math.Round(segundos / PassoDosSegundos) * PassoDosSegundos);
                return Texto.De("cerca de {0} segundos", arredondado);
            }

            int minutos = Math.Max(1, (int)Math.Round(segundos / SegundosPorMinuto));
            if (minutos < MinutosPorHora)
                return minutos == 1 ? Texto.De("cerca de 1 minuto") : Texto.De("cerca de {0} minutos", minutos);

            int horas = minutos / MinutosPorHora;
            int resto = minutos % MinutosPorHora;
            string textoDasHoras = horas == 1 ? Texto.De("1 hora") : Texto.De("{0} horas", horas);
            if (resto == 0)
                return Texto.De("cerca de {0}", textoDasHoras);
            return resto == 1
                ? Texto.De("cerca de {0} e 1 minuto", textoDasHoras)
                : Texto.De("cerca de {0} e {1} minutos", textoDasHoras, resto);
        }
    }
}

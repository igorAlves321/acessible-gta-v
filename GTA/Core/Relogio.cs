using System.Diagnostics;

namespace GtaAcessivel
{
    /// <summary>
    /// Tempo real em milissegundos desde que o mod carregou. Sempre começa em
    /// zero e só cresce, ao contrário do Environment.TickCount, que fica
    /// negativo depois de uns 25 dias com o Windows ligado.
    /// </summary>
    public static class Relogio
    {
        private static readonly Stopwatch Cronometro = Stopwatch.StartNew();

        public static int Agora => (int)Cronometro.ElapsedMilliseconds;
    }
}

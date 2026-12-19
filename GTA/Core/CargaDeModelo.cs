using GTA;

namespace GtaAcessivel
{
    public enum EstadoDaCarga { Carregando, Pronto, Falhou }

    /// <summary>
    /// Pede um modelo ao jogo e diz, a cada tick, se já chegou, sem travar o jogo.
    /// Quem pediu chama Soltar quando não precisa mais dele.
    /// </summary>
    public sealed class CargaDeModelo
    {
        private const int LimiteMs = 10000;

        private readonly int _pedidoEm;

        public CargaDeModelo(Model modelo)
        {
            Modelo = modelo;
            _pedidoEm = Game.GameTime;
            modelo.Request();
        }

        public Model Modelo { get; }

        public EstadoDaCarga Estado
        {
            get
            {
                if (Modelo.IsLoaded)
                    return EstadoDaCarga.Pronto;

                return Game.GameTime - _pedidoEm > LimiteMs ? EstadoDaCarga.Falhou : EstadoDaCarga.Carregando;
            }
        }

        public void Soltar() => Modelo.MarkAsNoLongerNeeded();
    }
}

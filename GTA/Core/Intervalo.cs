namespace GtaAcessivel
{
    /// <summary>
    /// Deixa uma tarefa do tick rodar só a cada N milissegundos.
    /// Uso: if (!_intervalo.Passou(Game.GameTime)) return;
    /// </summary>
    public sealed class Intervalo
    {
        private readonly int _milissegundos;
        private int _ultimaVez;

        public Intervalo(int milissegundos)
        {
            _milissegundos = milissegundos;
        }

        /// <summary>True se já deu o tempo. Nesse caso, começa a contar de novo.</summary>
        public bool Passou(int agora)
        {
            if (agora - _ultimaVez < _milissegundos)
                return false;

            _ultimaVez = agora;
            return true;
        }

        /// <summary>Começa a contar a partir de agora.</summary>
        public void Reiniciar(int agora) => _ultimaVez = agora;
    }
}

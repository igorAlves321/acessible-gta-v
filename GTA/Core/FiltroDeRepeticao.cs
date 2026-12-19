namespace GtaAcessivel
{
    /// <summary>
    /// Separa o toque de verdade das repetições que o Windows manda enquanto a
    /// tecla fica segurada, pra um comando não ser executado várias vezes.
    /// Uso: EhRepeticao() a cada KeyDown e Soltou() no KeyUp.
    /// </summary>
    public sealed class FiltroDeRepeticao
    {
        // A primeira repetição do Windows demora até 1 s. Passou disso, é toque
        // novo, mesmo que o KeyUp tenha se perdido (Alt+Tab com a tecla no fundo).
        private const int EsperaMaximaDaRepeticaoMs = 1100;

        private bool _segurada;
        private int _ultimaVez;

        public bool EhRepeticao(int agora)
        {
            bool repeticao = _segurada && agora - _ultimaVez < EsperaMaximaDaRepeticaoMs;
            _segurada = true;
            _ultimaVez = agora;
            return repeticao;
        }

        public void Soltou() => _segurada = false;
    }
}
